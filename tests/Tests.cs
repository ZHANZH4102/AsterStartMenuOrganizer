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

    static void TestDeletion(string root)
    {
        string menu = Directory.CreateDirectory(Path.Combine(root, "delete-menu")).FullName;
        string dir = Directory.CreateDirectory(Path.Combine(menu, "Vendor")).FullName;
        string copy = Path.Combine(menu, "Example.lnk");
        string removed = Path.Combine(menu, "Remove.url");
        string source = Path.Combine(dir, "Example.lnk");
        File.WriteAllText(copy, "old");
        File.WriteAllText(removed, "remove");
        File.WriteAllText(source, "new");
        File.WriteAllText(Path.Combine(dir, "Uninstall.lnk"), "uninstall");
        var group = Group.Read(menu, "当前用户", dir);
        group.Picks.Add(source);
        var direct = Group.Read(menu, "当前用户", menu);
        direct.Picks.Add(removed);
        var jobs = Job.Plan(new[] { direct, group });
        string backup = Path.Combine(root, "delete.zip");
        var log = new List<string>();
        Action<string> unexpected = p => { throw new Exception("Unexpected recycle " + p); };
        File.WriteAllText(backup, "existing");
        try { Job.BackupAndRun(jobs, backup, unexpected, log); throw new Exception("Expected backup failure"); }
        catch (IOException) { Check(File.Exists(removed) && File.Exists(source) && File.ReadAllText(copy) == "old"); }
        backup = Path.Combine(root, "success.zip");
        Job.BackupAndRun(jobs, backup, unexpected, log);
        Check(!File.Exists(removed) && !Directory.Exists(dir) && File.ReadAllText(copy) == "new");
        RestorePlan.Read(backup, menu, root).Apply(root, unexpected);
        Check(File.Exists(removed) && File.Exists(source) && File.ReadAllText(copy) == "old");
        string note = Path.Combine(dir, "note.txt");
        File.WriteAllText(note, "keep");
        var mixed = Group.Read(menu, "当前用户", dir);
        mixed.Discard = true;
        bool preserved = false;
        Job.BackupAndRun(Job.Plan(new[] { mixed }), Path.Combine(root, "mixed.zip"), p =>
        {
            preserved = p == dir && File.Exists(note) && !File.Exists(source);
            Directory.Move(p, Path.Combine(root, "recycled-folder"));
        }, log);
        Check(preserved && !Directory.Exists(dir));
        Console.WriteLine("PASS permanent shortcut deletion, backup failure, restore and mixed folders");
    }

    static void TestRestart(string root)
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, "restart")).FullName;
        string path = Path.Combine(dir, "Aster download.exe");
        string marker = Path.Combine(dir, "started.txt");
        File.Copy(System.Reflection.Assembly.GetExecutingAssembly().Location, path);
        using (var child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path, "test-portable")
            { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir }))
            Check(child.WaitForExit(40000) && child.ExitCode == 0);
        for (int i = 0; i < 100 && (!File.Exists(marker) || new FileInfo(marker).Length == 0); i++)
            System.Threading.Thread.Sleep(100);
        Check(!File.Exists(path) && File.Exists(marker) && File.Exists(File.ReadAllText(marker)));
        Console.WriteLine("PASS restart from installed path and cleanup after process exit");
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "test-portable")
            {
                string home = AppDomain.CurrentDomain.BaseDirectory;
                var testSource = new Setup(home, home, System.Reflection.Assembly.GetExecutingAssembly().Location);
                testSource.Install();
                MenuApp.LaunchInstalled(testSource, "test-restart").GetAwaiter().GetResult();
                return 0;
            }
            if (args.Length == 4 && args[0] == "test-restart" && args[1] == "installed")
            {
                string home = Directory.GetParent(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)).FullName;
                var local = new Setup(home, home, System.Reflection.Assembly.GetExecutingAssembly().Location);
                MenuApp.CompleteInstall(local, args).GetAwaiter().GetResult();
                File.WriteAllText(Path.Combine(home, "started.txt"), local.Target);
                return 0;
            }
            string root = Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-" + Guid.NewGuid())).FullName;
            TestRestart(root);
            MenuApp.TestView(root, args);
            RestoreTests.Run(root);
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
            File.WriteAllText(setup.Target, "previous version");
            Check(!setup.Installed());
            setup.Install();
            Check(setup.Installed());
            string desktop = Directory.CreateDirectory(Path.Combine(root, "desktop")).FullName;
            setup.DesktopShortcut(desktop);
            setup.DesktopShortcut(desktop);
            Check(File.Exists(Path.Combine(desktop, Setup.Name + ".lnk")));
            string portable = Path.Combine(desktop, "Aster (1).exe");
            File.Copy(setup.Target, portable);
            setup.RemovePortable(portable);
            Check(!File.Exists(portable) && setup.Installed());
            File.WriteAllText(portable, "changed");
            foreach (var protectedPath in new[] { setup.Target, portable })
            {
                try { setup.RemovePortable(protectedPath); throw new Exception("Unsafe cleanup"); }
                catch (IOException) { Check(File.Exists(protectedPath)); }
            }
            Console.WriteLine("PASS install, upgrade, desktop shortcut and verified portable cleanup");
            TestDeletion(root);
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
                Check(zip.Entries.Count(e => !e.FullName.EndsWith("/") && e.FullName != History.Manifest) == 5 && zip.GetEntry("test/Programs/Tool.lnk") != null);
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
