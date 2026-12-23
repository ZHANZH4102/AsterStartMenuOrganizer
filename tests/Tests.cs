using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

class Tests
{
    static void Check(bool b, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!b)
            throw new Exception("Assertion failed at line " + line);
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            string root = Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid())).FullName;
            MenuApp.TestView(root, args);
            var setup = new Setup(root, root, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aster.exe"));
            Check(!setup.Installed());
            setup.Install();
            Check(setup.Installed());
            setup.Install();
            Check(setup.Installed());
            File.Move(setup.Link, setup.Link + ".saved");
            Check(!setup.Installed());
            setup.Install();
            Check(setup.Installed());
            Console.WriteLine("PASS install, detection and repair");
            string dir = root + "\\Example", top = root + "\\Tool.lnk";
            Directory.CreateDirectory(dir + "\\Sub");
            File.WriteAllText(top, "original");
            File.WriteAllText(dir + "\\Tool.lnk", "first");
            File.WriteAllText(dir + "\\Sub\\Tool.lnk", "second");
            File.WriteAllText(dir + "\\Remove.url", "remove");
            var g = Group.Read(root, "test", dir);
            Check(Job.Plan(new[] { g }).Count == 0);
            g.Picks.UnionWith(g.Links.Where(x => x.EndsWith(".lnk")));
            bool duplicate = false;
            try
            {
                Job.Plan(new[] { g });
            }
            catch (IOException)
            {
                duplicate = true;
            }

            Check(duplicate);
            g.Picks.Clear();
            g.Picks.Add(dir + "\\Tool.lnk");
            var jobs = Job.Plan(new[] { g });
            var log = new List<string>();
            File.WriteAllText(dir + "\\New.txt", "change");
            Job.Run(jobs, x =>
            {
                throw new Exception("unexpected");
            }, log);
            Check(log.Count == 1 && log[0].Contains("变化"));
            g = Group.Read(root, "test", dir);
            g.Picks.Add(dir + "\\Tool.lnk");
            jobs = Job.Plan(new[] { g });
            log.Clear();
            File.WriteAllText(top, "collision");
            Job.Run(jobs, x =>
            {
                throw new Exception("unexpected");
            }, log);
            Check(log.Count == 1 && log[0].Contains("变化") && File.ReadAllText(top) == "collision");
            var direct = Group.Read(root, "test", root);
            direct.Picks.Add(top);
            Check(Job.Plan(new[] { direct }).Single().Trash.Single() == top);
            log.Clear();
            jobs = Job.Plan(new[] { g, direct });
            Check(jobs.Count == 1);
            History.Backup(jobs, root + "\\snapshot.zip");
            using (var zip = new System.IO.Compression.ZipArchive(File.OpenRead(root + "\\snapshot.zip")))
            {
                Check(zip.Entries.Count == 5 && zip.GetEntry("test/Programs/Tool.lnk") != null);
            }

            Job.Run(jobs, x =>
            {
                File.Move(x, root + "\\previous");
                throw new IOException("test");
            }, log);
            Check(File.ReadAllText(top) == "collision" && log.Any(x => x.Contains("已恢复")) && Directory.Exists(dir));
            Console.WriteLine("PASS backup and rollback");
            log.Clear();
            Job.Run(jobs, x =>
            {
                throw new IOException("blocked");
            }, log);
            Check(log.Count == 1 && log[0].Contains("blocked") && File.ReadAllText(top) == "collision" && Directory.Exists(dir));
            log.Clear();
            Job.Run(jobs, x =>
            {
                if (x == top)
                    File.Move(top, Path.Combine(root, "old"));
                else
                    Check(x == dir);
            }, log);
            Check(File.ReadAllText(top) == "first" && File.ReadAllText(Path.Combine(root, "old")) == "collision");
            Check(new Guard().PreDeleteItem(0, IntPtr.Zero) < 0);
            Console.WriteLine("PASS replacement, conflicts, changes and recycle guard");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }
}
