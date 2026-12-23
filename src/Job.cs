using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

class Job
{
    public Group G;
    public Dictionary<string, string> Copies = new Dictionary<string, string>();
    public Dictionary<string, byte[]> Old = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
    public List<string> Trash = new List<string>();
    public static List<Job> Plan(IEnumerable<Group> groups)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var jobs = new List<Job>();
        foreach (var g in groups.Where(x => x.Active))
        {
            var j = new Job
            {
                G = g
            };
            jobs.Add(j);
            if (g.Direct)
            {
                j.Trash.AddRange(g.Links.Where(g.Picks.Contains));
                continue;
            }

            j.Trash.Add(g.PathName);
            foreach (string p in g.Links.Where(g.Picks.Contains))
            {
                string dest = Path.Combine(g.Root, Path.GetFileName(p));
                if (!used.Add(dest))
                    throw new IOException(Lang.Text("Duplicate") + dest);
                if (Directory.Exists(dest))
                    throw new IOException(Lang.Text("FolderExists") + dest);
                if (File.Exists(dest))
                {
                    Group.Check(dest);
                    j.Old.Add(dest, File.ReadAllBytes(dest));
                }

                j.Copies.Add(p, dest);
            }
        }

        foreach (var j in jobs.Where(x => x.G.Direct))
            j.Trash.RemoveAll(used.Contains);
        return jobs.Where(j => j.Trash.Count > 0).OrderByDescending(j => j.G.Direct).ToList();
    }

    public static void BackupAndRun(List<Job> jobs, string archive, Action<string> recycleOther, List<string> log)
    {
        var originals = History.Backup(jobs, archive);
        Action<string> deleteLink = path =>
        {
            if (!Group.IsLink(path) || History.HashFile(path) != originals[path])
                throw new IOException(Lang.Text("TargetChanged"));
            File.Delete(path);
        };
        using (File.OpenRead(archive))
        {
            foreach (var j in jobs)
            {
                Run(new List<Job> { j }, path =>
                {
                    if (j.G.Direct || path != j.G.PathName)
                    {
                        deleteLink(path);
                        return;
                    }

                    foreach (string link in j.G.Links) deleteLink(link);
                    if (j.G.Other.Count > 0)
                    {
                        // Preserve non-shortcut files in the Recycle Bin.
                        recycleOther(path);
                        return;
                    }
                    foreach (string dir in j.G.Directories.OrderByDescending(d => d.Length))
                    {
                        Group.Check(dir);
                        Directory.Delete(dir, false);
                    }
                }, log);
            }
        }
    }

    public static void Run(List<Job> jobs, Action<string> remove, List<string> log)
    {
        foreach (var j in jobs)
        {
            var g = j.G;
            try
            {
                g.Verify();
                foreach (var c in j.Copies)
                {
                    if (j.Old.ContainsKey(c.Value))
                    {
                        Group.Check(c.Value);
                        if (!j.Old[c.Value].SequenceEqual(File.ReadAllBytes(c.Value)))
                            throw new IOException(Lang.Text("TargetChanged"));
                        // Stage on the same volume before removing the old shortcut.
                        string stage = Path.Combine(g.Root, Guid.NewGuid() + ".tmp");
                        File.Copy(c.Key, stage, false);
                        try
                        {
                            if (!File.ReadAllBytes(stage).SequenceEqual(File.ReadAllBytes(c.Key)))
                                throw new IOException(Lang.Text("StageError"));
                            try
                            {
                                remove(c.Value);
                                log.Add(Lang.Text("OldRecycled") + c.Value);
                                File.Move(stage, c.Value);
                            }
                            catch
                            {
                                if (!File.Exists(c.Value))
                                {
                                    using (var output = new FileStream(c.Value, FileMode.CreateNew, FileAccess.Write))
                                    {
                                        var bytes = j.Old[c.Value];
                                        output.Write(bytes, 0, bytes.Length);
                                    }

                                    log.Add(Lang.Text("OldRestored") + c.Value);
                                }

                                throw;
                            }
                        }
                        finally
                        {
                            if (File.Exists(stage))
                                File.Delete(stage);
                        }
                    }
                    else
                    {
                        File.Copy(c.Key, c.Value, false);
                    }

                    log.Add((j.Old.ContainsKey(c.Value) ? Lang.Text("Replaced") : Lang.Text("Copied")) + c.Value);
                }

                if (!g.Direct)
                    g.Verify();
                foreach (var c in j.Copies)
                    if (!File.ReadAllBytes(c.Key).SequenceEqual(File.ReadAllBytes(c.Value)))
                        throw new IOException(Lang.Text("CopyError"));
                foreach (string p in j.Trash)
                {
                    Group.Check(p);
                    remove(p);
                    log.Add(Lang.Text("Recycled") + p);
                }
            }
            catch (Exception e)
            {
                log.Add(Lang.Text("FailedEntry") + g.PathName + "\n" + e.Message);
            }
        }
    }
}
