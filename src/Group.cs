using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

class Group
{
    public string Root, PathName, Scope;
    // Keep Scope stable in ZIP paths even if the user changes language.
    public string ScopeName
    {
        get { return Scope == "所有用户" ? Lang.Text("Common") : Scope == "当前用户" ? Lang.Text("Personal") : Scope; }
    }
    public bool Direct, Discard;
    public List<string> Links = new List<string>(), Other = new List<string>();
    public HashSet<string> Picks = new HashSet<string>();
    public List<string> Directories = new List<string>();
    public List<string> Stamp = new List<string>();
    public string Name
    {
        get
        {
            return Direct ? Lang.Text("TopLevel") : Path.GetFileName(PathName);
        }
    }

    public bool Active
    {
        get
        {
            return Discard || Picks.Count > 0;
        }
    }

    public string Relative(string p)
    {
        return p.Substring(PathName.Length + 1);
    }

    public static bool IsLink(string p)
    {
        return new[]
        {
            ".lnk",
            ".url",
            ".appref-ms",
            ".website"
        }.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase);
    }

    public static void Check(string p)
    {
        if ((File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0)
            throw new IOException(Lang.Text("SkipLink") + p);
    }

    public static Group Read(string root, string scope, string path)
    {
        Check(root);
        var g = new Group
        {
            Root = root,
            Scope = scope,
            PathName = path,
            Direct = root == path
        };
        g.Scan(path);
        g.Stamp.Sort(StringComparer.Ordinal);
        g.Links.Sort(StringComparer.CurrentCultureIgnoreCase);
        return g;
    }

    void Scan(string dir)
    {
        Check(dir);
        if (!Direct)
        {
            Directories.Add(dir);
            Stamp.Add("D" + dir);
        }
        foreach (string p in Directory.GetFiles(dir))
        {
            bool link = IsLink(p);
            if (Direct && !link)
                continue;
            Check(p);
            FileInfo f = new FileInfo(p);
            Stamp.Add(p + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks);
            (link ? Links : Other).Add(p);
        }

        if (!Direct)
            foreach (string d in Directory.GetDirectories(dir))
                Scan(d);
    }

    // Reject changes between the preview and the operation.
    public void Verify()
    {
        if (!Stamp.SequenceEqual(Read(Root, Scope, PathName).Stamp) || !Picks.IsSubsetOf(Links))
            throw new IOException(Lang.Text("FolderChanged"));
    }
}
