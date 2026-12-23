using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.IO.Compression;

static class History
{
    public static string Folder
    {
        get
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aster Start Menu Organizer", "History");
        }
    }

    public static void Backup(List<Job> jobs, string path)
    {
        using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        {
            foreach (var j in jobs)
            {
                var g = j.G;
                g.Verify();
                var files = g.Direct ? j.Trash.AsEnumerable() : g.Links.Concat(g.Other).Concat(j.Old.Keys);
                foreach (var p in files)
                {
                    Group.Check(p);
                    string name = g.Scope + "/Programs/" + p.Substring(g.Root.Length + 1).Replace('\\', '/');
                    using (var input = File.OpenRead(p))
                    using (var output = zip.CreateEntry(name).Open())
                        input.CopyTo(output);
                }
            }
        }
    }
}
