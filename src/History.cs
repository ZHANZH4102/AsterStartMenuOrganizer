using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

static class History
{
    public static string Folder
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aster Start Menu Organizer", "History"); }
    }

    public static string NewPath(string folder)
    {
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
    }

    public static IEnumerable<FileInfo> List(string folder)
    {
        if (!Directory.Exists(folder)) return Enumerable.Empty<FileInfo>();
        return new DirectoryInfo(folder).GetFiles("*.zip").Where(f => f.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.LastWriteTimeUtc);
    }

    internal static void RecycleBackup(string folder, FileInfo selected, Action<string> recycle)
    {
        var current = new FileInfo(selected.FullName);
        Group.Check(folder);
        Group.Check(current.FullName);
        if (!string.Equals(current.DirectoryName, new DirectoryInfo(folder).FullName, StringComparison.OrdinalIgnoreCase)
            || !current.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase)
            || !current.Exists || current.Length != selected.Length || current.LastWriteTimeUtc != selected.LastWriteTimeUtc)
            throw new IOException(Lang.Text("TargetChanged"));
        recycle(current.FullName);
    }

    public const string Manifest = "Aster-v1.tsv";

    public static string Hash(Stream stream)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }

    public static string HashFile(string path)
    {
        Group.Check(path);
        using (var input = File.OpenRead(path)) return Hash(input);
    }

    // + stores the original, - identifies an absent file by the exact content to undo.
    public static void Save(string path, Action<ZipArchive, List<string>> fill)
    {
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
            using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
            {
                var lines = new List<string>();
                fill(zip, lines);
                using (var writer = new StreamWriter(zip.CreateEntry(Manifest).Open(), Encoding.UTF8))
                    foreach (string line in lines) writer.WriteLine(line);
            }
            // Check the stored bytes before allowing any permanent deletion.
            using (var zip = new ZipArchive(File.OpenRead(temp), ZipArchiveMode.Read))
            using (var reader = new StreamReader(zip.GetEntry(Manifest).Open()))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (!line.StartsWith("+", StringComparison.Ordinal)) continue;
                    using (var input = zip.GetEntry(line.Substring(66)).Open())
                        if (Hash(input) != line.Substring(1, 64)) throw new InvalidDataException(Lang.Text("InvalidBackup"));
                }
            }
            File.Move(temp, path);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static string Add(ZipArchive zip, List<string> lines, string name, string path, string expected)
    {
        Group.Check(path);
        using (var input = File.OpenRead(path))
        {
            string hash = Hash(input);
            if (expected != null && expected != hash) throw new IOException(Lang.Text("TargetChanged"));
            input.Position = 0;
            using (var output = zip.CreateEntry(name).Open()) input.CopyTo(output);
            lines.Add("+" + hash + "\t" + name);
            return hash;
        }
    }

    public static Dictionary<string,string> Backup(List<Job> jobs, string path)
    {
        var originals = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        Save(path, (zip, lines) =>
        {
            foreach (var j in jobs)
            {
                var g = j.G;
                g.Verify();
                Func<string,string> name = p => g.Scope + "/Programs/" + p.Substring(g.Root.Length + 1).Replace('\\', '/');
                if (!g.Direct)
                    foreach (var dir in g.Directories)
                        zip.CreateEntry(name(dir) + "/");
                var files = g.Direct ? j.Trash.AsEnumerable() : g.Links.Concat(g.Other).Concat(j.Old.Keys);
                foreach (var p in files) originals.Add(p, Add(zip, lines, name(p), p, null));
                foreach (var c in j.Copies.Where(c => !j.Old.ContainsKey(c.Value)))
                    lines.Add("-" + originals[c.Key] + "\t" + name(c.Value));
            }
        });
        return originals;
    }
}

class RestorePlan
{
    internal class Item
    {
        public string Root, PathName, Name, Before, After;
        public bool DirectoryEntry, RemoveDirectory, Skip;
        public bool Changed { get { return !Skip && (DirectoryEntry ? Directory.Exists(PathName) == RemoveDirectory : Before != After); } }
    }

    internal readonly List<Item> Items = new List<Item>();
    internal bool Legacy;
    internal string Archive;
    string archiveHash;

    static void Invalid()
    {
        throw new InvalidDataException(Lang.Text("InvalidBackup"));
    }

    static void CheckPath(Item item)
    {
        string current = item.Root;
        Group.Check(current);
        foreach (string part in item.Name.TrimEnd('/').Split('/').Skip(2))
        {
            current = Path.Combine(current, part);
            FileAttributes attr;
            try { attr = File.GetAttributes(current); }
            catch (FileNotFoundException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            if ((attr & FileAttributes.ReparsePoint) != 0 ||
                ((attr & FileAttributes.Directory) != 0) != (current != item.PathName || item.DirectoryEntry)) Invalid();
        }
    }

    static readonly Regex Device = new Regex(@"^(CON|NUL|PRN|AUX|COM[0-9¹²³]|LPT[0-9¹²³]|CONIN\$|CONOUT\$) *(\.|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    static Item Resolve(string name, string personal, string common)
    {
        bool dir = name.EndsWith("/", StringComparison.Ordinal);
        string[] parts = (dir ? name.Substring(0, name.Length - 1) : name).Split('/');
        if (parts.Length < 3 || parts[1] != "Programs") Invalid();
        string root = parts[0] == "当前用户" ? personal : parts[0] == "所有用户" ? common : null;
        if (string.IsNullOrEmpty(root)) Invalid();
        root = Path.GetFullPath(root).TrimEnd('\\');
        string path = root;
        foreach (string part in parts.Skip(2))
        {
            if (part.Length == 0 || part.TrimEnd(' ', '.') != part || Device.IsMatch(part) ||
                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) Invalid();
            path = Path.Combine(path, part);
        }
        if (Path.GetFullPath(path) != path || (!dir && parts.Length == 3 && !Group.IsLink(path))) Invalid();
        var item = new Item { Name = name, Root = root, PathName = path, DirectoryEntry = dir };
        CheckPath(item);
        if (!dir && File.Exists(path)) item.Before = History.HashFile(path);
        return item;
    }

    internal static RestorePlan Read(string path, string personal, string common)
    {
        Group.Check(path);
        var plan = new RestorePlan { Archive = path };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var hashes = new Dictionary<string,string>();
        using (var file = File.OpenRead(path))
        {
            plan.archiveHash = History.Hash(file);
            file.Position = 0;
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
            {
                var manifest = zip.GetEntry(History.Manifest);
                plan.Legacy = manifest == null;
                if (manifest != null)
                {
                    if (manifest.Length > 8388608) Invalid();
                    using (var reader = new StreamReader(manifest.Open()))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            if (line.StartsWith("~\t", StringComparison.Ordinal))
                            {
                                var dir = Resolve(line.Substring(2), personal, common);
                                if (!dir.DirectoryEntry || !seen.Add(dir.PathName)) Invalid();
                                dir.RemoveDirectory = true;
                                plan.Items.Add(dir);
                                continue;
                            }
                            if (!Regex.IsMatch(line, @"^[+-][A-F0-9]{64}\t.")) Invalid();
                            string name = line.Substring(66), hash = line.Substring(1, 64);
                            if (line[0] == '+') hashes.Add(name, hash);
                            else
                            {
                                var item = Resolve(name, personal, common);
                                if (item.DirectoryEntry || !seen.Add(item.PathName)) Invalid();
                                item.Skip = item.Before != null && item.Before != hash;
                                plan.Items.Add(item);
                            }
                        }
                    }
                }
                foreach (var entry in zip.Entries)
                {
                    if (entry == manifest) continue;
                    var item = Resolve(entry.FullName, personal, common);
                    if (!seen.Add(item.PathName)) Invalid();
                    if (!item.DirectoryEntry)
                    {
                        using (var input = entry.Open()) item.After = History.Hash(input);
                        string expected;
                        if (!plan.Legacy && (!hashes.TryGetValue(item.Name, out expected) || expected != item.After)) Invalid();
                        hashes.Remove(item.Name);
                    }
                    else if (entry.Length != 0) Invalid();
                    plan.Items.Add(item);
                }
                if (hashes.Count != 0 || plan.Items.Count == 0) Invalid();
            }
        }
        // Old archives have no explicit folders. Record missing parents for undo.
        foreach (var entry in plan.Items.Where(i => i.After != null || (i.DirectoryEntry && !i.RemoveDirectory)).ToArray())
        {
            string name = entry.Name.TrimEnd('/');
            while ((name = name.Substring(0, name.LastIndexOf('/'))).Count(c => c == '/') >= 2)
            {
                var parent = Resolve(name + "/", personal, common);
                if (!Directory.Exists(parent.PathName) && seen.Add(parent.PathName)) plan.Items.Add(parent);
            }
        }
        var files = new HashSet<string>(plan.Items.Where(i => !i.DirectoryEntry).Select(i => i.PathName), StringComparer.OrdinalIgnoreCase);
        foreach (var item in plan.Items)
            for (string parent = Path.GetDirectoryName(item.PathName); parent != item.Root; parent = Path.GetDirectoryName(parent))
                if (files.Contains(parent)) Invalid();
        // Only offer to remove folders whose contents are all scheduled for removal.
        var removable = new HashSet<string>(plan.Items.Where(i => !i.DirectoryEntry && i.After == null && i.Changed)
            .Select(i => i.PathName), StringComparer.OrdinalIgnoreCase);
        foreach (var dir in plan.Items.Where(i => i.RemoveDirectory && i.Changed).OrderByDescending(i => i.PathName.Length))
        {
            dir.Skip = Directory.EnumerateFileSystemEntries(dir.PathName).Any(p => !removable.Contains(p));
            if (!dir.Skip) removable.Add(dir.PathName);
        }
        return plan;
    }

    static void Verify(Item item)
    {
        CheckPath(item);
        if (!item.DirectoryEntry && (File.Exists(item.PathName) ? History.HashFile(item.PathName) : null) != item.Before)
            throw new IOException(Lang.Text("TargetChanged"));
    }

    internal void Apply(string folder, Action<string> recycle)
    {
        var changes = Items.Where(i => i.Changed).OrderBy(i => i.RemoveDirectory ? 3 : i.DirectoryEntry ? 0 : i.After == null ? 2 : 1)
            .ThenBy(i => i.RemoveDirectory ? -i.PathName.Length : i.PathName.Length).ToList();
        if (changes.Count == 0) return;
        using (var file = File.OpenRead(Archive))
        {
            if (History.Hash(file) != archiveHash) throw new IOException(Lang.Text("TargetChanged"));
            file.Position = 0;
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read))
            {
                foreach (var item in changes) Verify(item);
                History.Save(History.NewPath(folder) + "-undo.zip", (undo, lines) =>
                {
                    foreach (var i in changes)
                        if (i.RemoveDirectory) undo.CreateEntry(i.Name);
                        else if (i.DirectoryEntry) lines.Add("~\t" + i.Name);
                        else if (i.Before == null) lines.Add("-" + i.After + "\t" + i.Name);
                        else History.Add(undo, lines, i.Name, i.PathName, i.Before);
                });

                foreach (var i in changes)
                {
                    Verify(i);
                    if (i.RemoveDirectory)
                    {
                        // Never recursively remove a directory, even if new content arrives after preview.
                        if (Directory.Exists(i.PathName) && !Directory.EnumerateFileSystemEntries(i.PathName).Any())
                            Directory.Delete(i.PathName, false);
                        continue;
                    }
                    if (i.DirectoryEntry) { Directory.CreateDirectory(i.PathName); continue; }
                    if (i.After == null) { recycle(i.PathName); continue; }
                    string parent = Directory.CreateDirectory(Path.GetDirectoryName(i.PathName)).FullName;
                    string stage = Path.Combine(parent, Guid.NewGuid() + ".tmp");
                    try
                    {
                        using (var input = zip.GetEntry(i.Name).Open())
                        using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write))
                            input.CopyTo(output);
                        if (History.HashFile(stage) != i.After) throw new IOException(Lang.Text("StageError"));
                        Verify(i);
                        if (i.Before == null) File.Move(stage, i.PathName);
                        else File.Replace(stage, i.PathName, null);
                    }
                    finally { if (File.Exists(stage)) File.Delete(stage); }
                }
            }
        }
    }
}
