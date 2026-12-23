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
                    throw new IOException("多个勾选项要写入同一位置，请只保留其中一个。\n" + dest);
                if (Directory.Exists(dest))
                    throw new IOException("目标处存在同名文件夹，无法替换。\n" + dest);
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

    public static void Run(List<Job> jobs, Action<string> recycle, List<string> log)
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
                            throw new IOException("目标文件已变化，请刷新后重选。");
                        // Stage on the same volume before recycling the old shortcut.
                        string stage = Path.Combine(g.Root, Guid.NewGuid() + ".tmp");
                        File.Copy(c.Key, stage, false);
                        try
                        {
                            if (!File.ReadAllBytes(stage).SequenceEqual(File.ReadAllBytes(c.Key)))
                                throw new IOException("新文件校验失败。");
                            try
                            {
                                recycle(c.Value);
                                log.Add("已回收旧版  " + c.Value);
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

                                    log.Add("已恢复旧版  " + c.Value);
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

                    log.Add((j.Old.ContainsKey(c.Value) ? "已替换  " : "已复制  ") + c.Value);
                }

                if (!g.Direct)
                    g.Verify();
                foreach (var c in j.Copies)
                    if (!File.ReadAllBytes(c.Key).SequenceEqual(File.ReadAllBytes(c.Value)))
                        throw new IOException("复制校验失败");
                foreach (string p in j.Trash)
                {
                    Group.Check(p);
                    recycle(p);
                    log.Add("已回收  " + p);
                }
            }
            catch (Exception e)
            {
                log.Add("未完成  " + g.PathName + "\n" + e.Message);
            }
        }
    }
}
