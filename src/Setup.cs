using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

class Setup
{
    public const string Name = "Aster Start Menu Organizer";
    public readonly string Target, Link;
    readonly string source;
    public Setup() : this(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), Assembly.GetExecutingAssembly().Location)
    {
    }

    public Setup(string programs, string menu, string exe)
    {
        if (string.IsNullOrEmpty(programs) || string.IsNullOrEmpty(menu))
            throw new IOException(Lang.Text("NoPath"));
        Target = Path.Combine(programs, Name, "Aster.exe");
        Link = Path.Combine(menu, Name + ".lnk");
        source = exe;
    }

    bool Shortcut(string path, bool create)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        try
        {
            dynamic link = shell.CreateShortcut(path);
            try
            {
                if (create)
                {
                    link.TargetPath = Target;
                    link.WorkingDirectory = Path.GetDirectoryName(Target);
                    link.Description = Lang.Text("Title");
                    link.IconLocation = Target + ",0";
                    link.Save();
                }

                return string.Equals((string)link.TargetPath, Target, StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty((string)link.Arguments);
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }

    public bool Installed()
    {
        try
        {
            return File.Exists(Target) && File.Exists(Link) && Shortcut(Link, false) && SameExecutable(source, Target);
        }
        catch
        {
            return false;
        }
    }

    internal static bool SameExecutable(string first, string second)
    {
        return new FileInfo(first).Length == new FileInfo(second).Length &&
            History.HashFile(first) == History.HashFile(second);
    }

    internal void RemovePortable(string path)
    {
        if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(Target), StringComparison.OrdinalIgnoreCase) ||
            !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
            !Installed() || !SameExecutable(path, Target))
            throw new IOException(Lang.Text("TargetChanged"));
        File.Delete(path);
    }

    public void Install()
    {
        string dir = Path.GetDirectoryName(Target);
        Group.Check(Path.GetDirectoryName(dir));
        Group.Check(Path.GetDirectoryName(Link));
        Directory.CreateDirectory(dir);
        Group.Check(dir);
        if (File.Exists(Link))
        {
            Group.Check(Link);
            if (!Shortcut(Link, false))
                throw new IOException(Lang.Text("LinkConflict"));
        }

        bool replace = File.Exists(Target);
        if (replace) Group.Check(Target);
        if (!replace || !SameExecutable(Target, source))
        {
            string tmp = Path.Combine(dir, Guid.NewGuid() + ".tmp");
            File.Copy(source, tmp, false);
            try
            {
                if (!File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(tmp)))
                    throw new IOException(Lang.Text("ExeError"));
                if (replace) File.Replace(tmp, Target, null);
                else File.Move(tmp, Target);
            }
            finally
            {
                if (File.Exists(tmp))
                    File.Delete(tmp);
            }
        }

        EnsureShortcut(Link);
        if (!Installed())
            throw new IOException(Lang.Text("LinkFailed"));
    }

    public void DesktopShortcut(string desktop)
    {
        if (string.IsNullOrEmpty(desktop)) throw new IOException(Lang.Text("NoPath"));
        Group.Check(desktop);
        EnsureShortcut(Path.Combine(desktop, Name + ".lnk"));
    }

    void EnsureShortcut(string path)
    {
        if (File.Exists(path))
        {
            Group.Check(path);
            if (!Shortcut(path, false)) throw new IOException(Lang.Text("LinkConflict"));
            return;
        }
        string tmp = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid() + ".lnk");
        try
        {
            if (!Shortcut(tmp, true) || !Shortcut(tmp, false))
                throw new IOException(Lang.Text("LinkError"));
            File.Move(tmp, path);
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }
}
