using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Diagnostics;
using System.Security.Principal;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

partial class MenuApp
{
    readonly ShellIcons icons = new ShellIcons();
    Window w;
    List<Group> groups = new List<Group>();
    ListBox folders;
    CheckBox show, showSystem, discard;
    static readonly HashSet<string> SystemFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Windows PowerShell",
        "Accessories",
        "Windows Accessories",
        "Windows 附件",
        "Administrative Tools",
        "Windows Tools",
        "Windows Administrative Tools",
        "Windows 工具",
        "Windows 管理工具",
        "System Tools",
        "Windows System",
        "Windows 系统",
        "Accessibility",
        "Windows Ease of Access",
        "辅助功能",
        "Startup",
        "启动"
    };
    bool VisibleGroup(Group g)
    {
        return g.Direct ? show.IsChecked == true : showSystem.IsChecked == true || !SystemFolders.Contains(g.Name);
    }

    Group current;
    bool admin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
    string sid = WindowsIdentity.GetCurrent().User.Value;
    T Part<T>(string name)
        where T : class
    {
        return (T)w.FindName(name);
    }

    Button Btn(string name)
    {
        return Part<Button>(name);
    }

    TextBlock Label(string name)
    {
        return Part<TextBlock>(name);
    }

    Setup setup = new Setup();
    bool backup = true;
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            var a = new MenuApp();
            if (args.Length > 0 && args[0] != a.sid)
            {
                MessageBox.Show("管理员账户与原账户不同，已停止，避免整理错误的用户目录。");
                return;
            }

            if (args.Length == 2 && args[1] == "install")
            {
                if (!a.admin)
                    throw new UnauthorizedAccessException("安装需要管理员权限。");
                a.setup.Install();
                return;
            }

            a.Init();
            a.w.ContentRendered += a.Start;
            new Application().Run(a.w);
        }
        catch (Exception e)
        {
            Environment.ExitCode = 1;
            MessageBox.Show(e.Message, Setup.Name);
        }
    }

    void Start(object sender, EventArgs args)
    {
        w.ContentRendered -= Start;
        w.Topmost = true;
        w.Activate();
        w.Topmost = false;
        w.Focus();
        if (!admin && MessageBox.Show(w, "当前没有管理员权限，整理所有用户的开始菜单可能失败。\n\n是否以管理员身份重新打开？\n选择“否”可继续使用普通权限。", Setup.Name, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes && Elevate())
        {
            w.Close();
            return;
        }

        Load();
    }

    void InstallState()
    {
        Btn("Install").Visibility = setup.Installed() ? Visibility.Collapsed : Visibility.Visible;
        Btn("Install").ToolTip = "复制到 " + setup.Target + "，并为所有用户添加开始菜单快捷方式。";
    }

    async void Install(object sender, RoutedEventArgs args)
    {
        if (!CanReset())
            return;
        Btn("Install").IsEnabled = false;
        try
        {
            if (admin)
                setup.Install();
            else
            {
                using (var child = Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, sid + " install") { Verb = "runas", UseShellExecute = true }))
                {
                    if (child == null)
                        return;
                    ((Grid)w.Content).IsEnabled = false;
                    await Task.Run(() => child.WaitForExit());
                    if (child.ExitCode != 0)
                        return;
                }
            }

            Load();
            Label("Status").Text = "已安装，可在开始菜单搜索 Aster。";
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            if (e.NativeErrorCode != 1223)
                MessageBox.Show(w, e.Message, "安装失败");
        }
        catch (Exception e)
        {
            MessageBox.Show(w, e.Message, "安装失败");
        }
        finally
        {
            ((Grid)w.Content).IsEnabled = true;
            Btn("Install").IsEnabled = true;
        }
    }

    bool Elevate()
    {
        try
        {
            return Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, sid) { Verb = "runas", UseShellExecute = true }) != null;
        }
        catch (Exception e)
        {
            MessageBox.Show("未能提升权限，将继续以普通权限运行。\n" + e.Message);
            return false;
        }
    }

    bool CanReset()
    {
        return !groups.Any(g => g.Active) || MessageBox.Show(w, "将清空当前勾选，继续吗？", "开始菜单整理器", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public void Init()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            w = (Window)XamlReader.Load(s);
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Aster.ico"))
        {
            var frames = new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames;
            w.Icon = frames.First(x => x.PixelWidth == 32);
            Part<Image>("Brand").Source = frames.First(x => x.PixelWidth == 64);
        }

        Btn("Install").Click += Install;
        InstallState();
        Btn("About").Click += delegate
        {
            MessageBox.Show(w, Setup.Name + "\n版本 0.1.0 Beta  ·  Windows x64\n\n整理开始菜单并保留常用快捷方式。\n\n安装位置\n" + setup.Target + "\n\n操作日志与可选 ZIP 备份\n" + History.Folder + "\n\n恢复时请按备份内的用户范围，将文件复制回对应的 Programs 目录。\n\n卸载时退出程序，删除上述安装文件及开始菜单中的 Aster 快捷方式即可。", "关于 Aster");
        };
        w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width);
        w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height);
        folders = Part<ListBox>("Folders");
        show = Part<CheckBox>("ShowRoot");
        showSystem = Part<CheckBox>("ShowSystem");
        discard = Part<CheckBox>("Discard");
        Btn("Admin").Content = admin ? "管理员模式" : "以管理员身份打开";
        Btn("Admin").IsEnabled = !admin;
        Btn("Admin").Click += delegate
        {
            if (CanReset() && Elevate())
                w.Close();
        };
        Btn("Refresh").Click += delegate
        {
            if (CanReset())
                Load();
        };
        Btn("Reset").Click += delegate
        {
            foreach (var g in groups)
            {
                g.Picks.Clear();
                g.Discard = false;
            }

            Render();
        };
        show.Click += delegate
        {
            ListGroups();
        };
        showSystem.Click += delegate
        {
            ListGroups();
        };
        folders.SelectionChanged += delegate
        {
            current = folders.SelectedItem == null ? null : (Group)((ListBoxItem)folders.SelectedItem).Tag;
            Render();
        };
        discard.Click += delegate
        {
            current.Discard = discard.IsChecked == true;
            current.Picks.Clear();
            Render();
        };
        Btn("Clear").Click += delegate
        {
            current.Picks.Clear();
            current.Discard = false;
            Render();
        };
        Btn("All").Click += delegate
        {
            current.Picks.UnionWith(current.Links);
            current.Discard = false;
            Render();
        };
        Btn("Run").Click += delegate
        {
            try
            {
                Execute();
            }
            catch (Exception e)
            {
                MessageBox.Show(w, e.Message);
            }
        };
    }

    public List<string> Scan()
    {
        icons.Clear();
        var errors = new List<string>();
        groups.Clear();
        foreach (bool common in new[]
        {
            true,
            false
        }

        )
        {
            string scope = common ? "所有用户" : "当前用户";
            string root = Environment.GetFolderPath(common ? Environment.SpecialFolder.CommonPrograms : Environment.SpecialFolder.Programs);
            try
            {
                Group.Check(root);
                foreach (string d in Directory.GetDirectories(root).OrderBy(x => x).Concat(new[] { root }))
                {
                    try
                    {
                        groups.Add(Group.Read(root, scope, d));
                    }
                    catch (Exception e)
                    {
                        errors.Add(d + "\n" + e.Message);
                    }
                }
            }
            catch (Exception e)
            {
                errors.Add(scope + " " + e.Message);
            }
        }

        return errors;
    }

    void Load()
    {
        InstallState();
        var errors = Scan();
        ListGroups();
        if (errors.Count > 0)
            MessageBox.Show(w, string.Join("\n", errors), "以下位置已跳过");
    }

    public void ListGroups()
    {
        foreach (var g in groups.Where(x => !VisibleGroup(x)))
        {
            g.Picks.Clear();
            g.Discard = false;
        }

        var visible = groups.Where(VisibleGroup).ToList();
        var old = current;
        folders.Items.Clear();
        int i = 0;
        foreach (var g in visible)
        {
            if (g == old)
                i = folders.Items.Count;
            folders.Items.Add(new ListBoxItem { Tag = g, ToolTip = g.PathName });
        }

        if (folders.Items.Count > 0)
            folders.SelectedIndex = i;
        else
        {
            current = null;
            Render();
        }

        Label("Stats").Text = visible.Count(x => !x.Direct) + " 个文件夹    ·    " + visible.Sum(x => x.Links.Count) + " 个快捷方式";
    }

    void Update()
    {
        foreach (ListBoxItem item in folders.Items)
        {
            var g = (Group)item.Tag;
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = g.Name, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.Medium });
            panel.Children.Add(new TextBlock { FontSize = 12, Margin = new Thickness(0, 3, 0, 0), Foreground = g.Active ? Brushes.RoyalBlue : Brushes.SlateGray, Text = g.Scope + "   ·   " + g.Links.Count + " 项" + (g.Discard ? "   ·   整夹回收" : g.Active ? (g.Direct ? "   ·   回收 " : "   ·   保留 ") + g.Picks.Count : "") });
            item.Content = icons.Row(g.PathName, panel, true);
        }

        int n = groups.Count(g => !g.Direct && g.Active), k = groups.Where(g => !g.Direct).Sum(g => g.Picks.Count), r = groups.Where(g => g.Direct).Sum(g => g.Picks.Count);
        Btn("Run").IsEnabled = Btn("Reset").IsEnabled = n + r > 0;
        Label("Status").Text = n + r == 0 ? "未选择的文件夹保持原样，运行前可预览。" : "复制 " + k + " 项    ·    回收 " + n + " 个文件夹、" + r + " 个直属快捷方式";
        Label("Count").Text = current == null ? "" : (current.Direct ? "待回收 " : "保留 ") + current.Picks.Count + " / " + current.Links.Count;
    }

    void Render()
    {
        var g = current;
        var rows = Part<StackPanel>("Rows");
        rows.Children.Clear();
        Part<ScrollViewer>("Scroll").ScrollToTop();
        discard.Visibility = Btn("All").Visibility = g == null || g.Direct ? Visibility.Collapsed : Visibility.Visible;
        Btn("Clear").Visibility = g == null ? Visibility.Collapsed : Visibility.Visible;
        Label("Heading").Text = g == null ? "当前没有可显示的文件夹" : g.Name + "  ·  " + g.Scope;
        Label("Location").Text = g == null ? "" : g.PathName;
        int hidden = groups.Count(x => !x.Direct && !VisibleGroup(x));
        Label("Tip").Text = g == null ? (hidden > 0 ? "已隐藏 " + hidden + " 个系统文件夹。勾选上方“显示系统文件夹”即可查看。也可以打开右侧开关查看 Programs 直属快捷方式。" : "可打开直属快捷方式开关，或点击“重新读取”。") : g.Direct ? "勾选要回收的直属快捷方式。关闭显示开关会清空这类选择。" : "勾选要保留的快捷方式。同名旧版会移入回收站并由新版本替换。复制到 Programs 后，原文件夹整体回收。";
        if (g != null)
        {
            discard.IsChecked = g.Discard;
            foreach (string p in g.Links)
            {
                string file = p;
                var box = new CheckBox
                {
                    Content = icons.Row(p, new TextBlock { Text = g.Relative(p), TextWrapping = TextWrapping.Wrap }, false),
                    ToolTip = p,
                    IsChecked = g.Picks.Contains(p),
                    Margin = new Thickness(2, 6, 2, 6),
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                box.Click += delegate
                {
                    if (box.IsChecked == true)
                    {
                        g.Picks.Add(file);
                        g.Discard = false;
                        discard.IsChecked = false;
                    }
                    else
                        g.Picks.Remove(file);
                    Update();
                };
                rows.Children.Add(box);
            }

            if (g.Links.Count == 0)
                rows.Children.Add(new TextBlock { Text = "没有快捷方式", Margin = new Thickness(0, 14, 0, 0) });
            foreach (string p in g.Other)
                rows.Children.Add(new TextBlock { Text = "随文件夹回收  ·  " + g.Relative(p), Foreground = Brushes.Sienna, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        }

        Update();
    }

    bool Dialog(string title, string message, bool confirm)
    {
        var d = new Window
        {
            Owner = w,
            Title = title,
            Width = Math.Min(750, w.Width),
            Height = Math.Min(540, w.Height),
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FontFamily = w.FontFamily,
            FontSize = 14
        };
        var panel = new DockPanel
        {
            Margin = new Thickness(18)
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(buttons);
        var cancel = new Button
        {
            Content = confirm ? "取消" : "关闭",
            IsCancel = true,
            Padding = new Thickness(20, 7, 20, 7),
            Margin = new Thickness(8, 12, 0, 0)
        };
        buttons.Children.Add(cancel);
        if (confirm)
        {
            var save = new CheckBox
            {
                Content = "备份原文件为 ZIP",
                IsChecked = backup,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = History.Folder
            };
            buttons.Children.Insert(0, save);
            var ok = new Button
            {
                Content = "确认运行",
                Padding = cancel.Padding,
                Margin = cancel.Margin,
                Background = Brushes.RoyalBlue,
                Foreground = Brushes.White
            };
            ok.Click += delegate
            {
                backup = save.IsChecked == true;
                d.DialogResult = true;
            };
            buttons.Children.Add(ok);
        }

        panel.Children.Add(new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Text = message, Padding = new Thickness(10) });
        d.Content = panel;
        return d.ShowDialog() == true;
    }

    void Execute()
    {
        var jobs = Job.Plan(groups.Where(VisibleGroup));
        var b = new StringBuilder("写入 " + jobs.Sum(j => j.Copies.Count) + " 项，其中替换 " + jobs.Sum(j => j.Old.Count) + " 项。回收 " + jobs.Count(j => !j.G.Direct) + " 个文件夹，另回收 " + jobs.Where(j => j.G.Direct).Sum(j => j.Trash.Count) + " 个直属快捷方式。\n\n");
        foreach (var j in jobs)
        {
            var g = j.G;
            b.AppendLine("【" + g.Scope + "】" + g.PathName);
            if (g.Name.Equals("Startup", StringComparison.OrdinalIgnoreCase))
                b.AppendLine("注意！整理启动文件夹会影响登录时自动运行的程序。");
            if (!g.Direct)
            {
                if (g.Other.Count > 0)
                    b.AppendLine("注意！还包含 " + g.Other.Count + " 个非快捷方式文件，将一起回收。");
                foreach (var c in j.Copies)
                    b.AppendLine((j.Old.ContainsKey(c.Value) ? "  替换（旧版移入回收站）  " : "  复制  ") + g.Relative(c.Key) + " → " + c.Value);
                b.AppendLine("  回收整个原文件夹（含子目录及上述原件）");
                foreach (var p in g.Links.Except(g.Picks).Concat(g.Other))
                    b.AppendLine("  仅回收  " + g.Relative(p));
            }
            else
                foreach (var p in j.Trash)
                    b.AppendLine("  回收  " + g.Relative(p));
            b.AppendLine();
        }

        if (!Dialog("运行前确认", b.ToString(), true))
            return;
        var log = new List<string>();
        Directory.CreateDirectory(History.Folder);
        string path = Path.Combine(History.Folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6));
        if (backup)
        {
            try
            {
                History.Backup(jobs, path + ".zip");
            }
            catch (Exception e)
            {
                MessageBox.Show(w, "未执行整理。" + e.Message, "备份失败");
                return;
            }
        }

        Job.Run(jobs, Bin.Recycle, log);
        if (backup)
            log.Add("备份  " + path + ".zip");
        try
        {
            File.WriteAllLines(path + ".txt", log);
            log.Add("日志  " + path + ".txt");
        }
        catch (Exception e)
        {
            log.Add("日志保存失败  " + e.Message);
        }

        Load();
        Dialog(log.Any(x => x.StartsWith("未完成")) ? "部分操作未完成，请检查已复制的文件" : "整理完成", string.Join("\n", log), false);
    }
}
