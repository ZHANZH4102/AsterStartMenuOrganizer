using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;

static class RestoreTests
{
    static void Check(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!ok) throw new Exception("Restore test failed at " + line);
    }

    static void Reject(Action action)
    {
        try { action(); }
        catch (InvalidDataException) { return; }
        catch (IOException) { return; }
        throw new Exception("Unsafe restore accepted");
    }

    static void WriteZip(string path, string entry)
    {
        using (var zip = new ZipArchive(File.Create(path), ZipArchiveMode.Create))
        using (var output = new StreamWriter(zip.CreateEntry(entry).Open()))
            output.Write("legacy");
    }

    public static void Run(string root)
    {
        string personal = Directory.CreateDirectory(Path.Combine(root, "personal")).FullName;
        string common = Directory.CreateDirectory(Path.Combine(root, "common")).FullName;
        string history = Path.Combine(root, "history");
        Check(!History.List(history).Any());
        string dir = Directory.CreateDirectory(Path.Combine(personal, "工具")).FullName;
        string empty = Directory.CreateDirectory(Path.Combine(dir, "empty")).FullName;
        string top = Path.Combine(personal, "Tool.lnk");
        string added = Path.Combine(personal, "New.lnk");
        string other = Path.Combine(dir, "readme.txt");
        string shared = Path.Combine(common, "Tool.lnk");
        File.WriteAllText(top, "old");
        File.WriteAllText(shared, "common");
        File.WriteAllText(other, "info");
        File.WriteAllText(Path.Combine(dir, "Tool.lnk"), "update");
        File.WriteAllText(Path.Combine(dir, "New.lnk"), "new");
        var g = Group.Read(personal, "当前用户", dir);
        g.Picks.UnionWith(g.Links);
        var direct = Group.Read(common, "所有用户", common);
        direct.Picks.Add(shared);
        var jobs = Job.Plan(new[] { g, direct });
        string path = History.NewPath(history) + ".zip";
        History.Backup(jobs, path);
        Action<string> recycle = p => {
            string target = Path.Combine(root, Guid.NewGuid().ToString());
            if (File.Exists(p)) File.Move(p, target);
            else Directory.Move(p, target);
        };
        Job.Run(jobs, recycle, new List<string>());
        Check(!Directory.Exists(dir) && File.Exists(added) && !File.Exists(shared));
        var plan = RestorePlan.Read(path, personal, common);
        File.WriteAllText(top, "unexpected");
        Reject(() => plan.Apply(history, recycle));
        Check(!Directory.Exists(dir) && History.List(history).Count() == 1);
        File.WriteAllText(top, "update");
        plan.Apply(history, recycle);
        Check(File.ReadAllText(top) == "old" && File.ReadAllText(shared) == "common");
        Check(File.ReadAllText(other) == "info" && Directory.Exists(empty) && !File.Exists(added));
        Check(!RestorePlan.Read(path, personal, common).Items.Any(i => i.Changed));
        var undo = History.List(history).Single(f => f.Name.EndsWith("-undo.zip"));
        RestorePlan.Read(undo.FullName, personal, common).Apply(history, recycle);
        Check(File.ReadAllText(top) == "update" && File.Exists(added) && !File.Exists(shared) && !File.Exists(other) && !Directory.Exists(dir));
        var previous = History.List(history).Select(f => f.FullName).ToArray();
        File.WriteAllText(added, "user change");
        RestorePlan.Read(path, personal, common).Apply(history, recycle);
        Check(File.ReadAllText(added) == "user change");
        string extra = Path.Combine(dir, "keep.txt");
        File.WriteAllText(extra, "keep");
        undo = History.List(history).Single(f => !previous.Contains(f.FullName));
        RestorePlan.Read(undo.FullName, personal, common).Apply(history, recycle);
        Check(File.Exists(extra) && File.ReadAllText(added) == "user change");
        string legacy = Path.Combine(history, "old.zip");
        WriteZip(legacy, "当前用户/Programs/ABC/old.url");
        var old = RestorePlan.Read(legacy, personal, common);
        Check(old.Legacy);
        old.Apply(history, recycle);
        Check(File.ReadAllText(Path.Combine(personal, "ABC", "old.url")) == "legacy");
        foreach (string name in new[] { "../escape.lnk", "所有用户/Programs/../escape.lnk",
            "当前用户/Programs/test.lnk:stream", "当前用户/Programs/CON.lnk", "当前用户/Programs/C:\\test.lnk" })
        {
            WriteZip(legacy, name);
            Reject(() => RestorePlan.Read(legacy, personal, common));
        }
        File.WriteAllText(legacy, "broken");
        Reject(() => RestorePlan.Read(legacy, personal, common));
        Console.WriteLine("PASS restore, undo, scope, legacy, changed files, malformed archives");
    }
}
