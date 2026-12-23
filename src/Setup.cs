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
            throw new IOException("找不到系统安装目录。");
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
                    link.Description = "Aster 开始菜单整理器";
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
            return File.Exists(Target) && File.Exists(Link) && Shortcut(Link, false);
        }
        catch
        {
            return false;
        }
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
                throw new IOException("已有同名快捷方式指向其他程序，已停止安装。");
        }

        if (File.Exists(Target))
        {
            Group.Check(Target);
            if (!File.ReadAllBytes(Target).SequenceEqual(File.ReadAllBytes(source)))
                throw new IOException("安装目录中已有不同版本，请先检查 " + Target);
        }
        else
        {
            string tmp = Path.Combine(dir, Guid.NewGuid() + ".tmp");
            File.Copy(source, tmp, false);
            try
            {
                if (!File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(tmp)))
                    throw new IOException("程序复制校验失败。");
                File.Move(tmp, Target);
            }
            finally
            {
                if (File.Exists(tmp))
                    File.Delete(tmp);
            }
        }

        if (!File.Exists(Link))
        {
            string tmp = Path.Combine(Path.GetDirectoryName(Link), Guid.NewGuid() + ".lnk");
            try
            {
                if (!Shortcut(tmp, true) || !Shortcut(tmp, false))
                    throw new IOException("快捷方式校验失败。");
                File.Move(tmp, Link);
            }
            finally
            {
                if (File.Exists(tmp))
                    File.Delete(tmp);
            }
        }

        if (!Installed())
            throw new IOException("快捷方式创建失败，请检查开始菜单。");
    }
}
