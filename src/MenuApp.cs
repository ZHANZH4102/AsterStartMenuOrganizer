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
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            Lang.Load();
            var a = new MenuApp();
            if (args.Length > 0 && args[0] != a.sid)
            {
                MessageBox.Show(Lang.Text("AccountError"));
                return;
            }

            if (args.Length == 2 && args[1] == "install")
            {
                if (!a.admin)
                    throw new UnauthorizedAccessException(Lang.Text("NeedAdmin"));
                a.setup.Install();
                return;
            }

            if (args.Length == 4 && args[1] == "installed") a.restart = args;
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
        if (restart != null)
        {
            Load();
            FinishRestart();
            return;
        }
        if (!admin && Ask(Lang.Text("AdminPrompt"),
            Lang.Text("Elevate"), Lang.Text("Standard")) && Elevate())
        {
            w.Close();
            return;
        }

        Load();
    }

    void InstallState()
    {
        Btn("Install").Visibility = setup.Installed() ? Visibility.Collapsed : Visibility.Visible;
        Btn("Install").ToolTip = Lang.Text("InstallPrefix") + setup.Target + Lang.Text("InstallSuffix");
    }

    async void Install(object sender, RoutedEventArgs args)
    {
        if (!CanReset())
            return;
        var choice = MessageBox.Show(w, Lang.Text("DesktopPrompt") + "\n\n" +
            Assembly.GetExecutingAssembly().Location, Lang.Text("Install"), MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question, MessageBoxResult.No);
        if (choice == MessageBoxResult.Cancel) return;
        ((Grid)w.Content).IsEnabled = false;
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
                    await Task.Run(() => child.WaitForExit());
                    if (child.ExitCode != 0)
                        return;
                }
            }

            if (choice == MessageBoxResult.Yes)
                setup.DesktopShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            await RestartInstalled();
        }
        catch (System.ComponentModel.Win32Exception e)
        {
            if (e.NativeErrorCode != 1223)
                MessageBox.Show(w, e.Message, Lang.Text("InstallFailed"));
        }
        catch (Exception e)
        {
            MessageBox.Show(w, e.Message, Lang.Text("InstallFailed"));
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
            MessageBox.Show(Lang.Text("ElevateError") + e.Message);
            return false;
        }
    }

    bool CanReset()
    {
        return !groups.Any(g => g.Active) || Ask(Lang.Text("ResetQuestion"),
            Lang.Text("Continue"), Lang.Text("Cancel"));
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
        Btn("History").Click += OpenHistory;
        Btn("About").Click += delegate
        {
            var version = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
            MessageBox.Show(w, Setup.Name + "\n" + version + "  ·  Windows x64\n\n" +
                Lang.Text("InstallPath") + "\n" + setup.Target + "\n\n" +
                Lang.Text("HistoryPath") + "\n" + History.Folder + "\n\n" +
                Lang.Text("Recovery"), Lang.Text("AboutTitle"));
        };
        w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width);
        w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height);
        folders = Part<ListBox>("Folders");
        show = Part<CheckBox>("ShowRoot");
        showSystem = Part<CheckBox>("ShowSystem");
        discard = Part<CheckBox>("Discard");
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
        ApplyLanguage();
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
                errors.Add((common ? Lang.Text("Common") : Lang.Text("Personal")) + " " + e.Message);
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
            MessageBox.Show(w, string.Join("\n", errors), Lang.Text("Skipped"));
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

        Label("Stats").Text = string.Format(Lang.Text("Stats"),
            visible.Count(x => !x.Direct), visible.Sum(x => x.Links.Count));
    }

    void Update()
    {
        foreach (ListBoxItem item in folders.Items)
        {
            var g = (Group)item.Tag;
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = g.Name, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.Medium });
            panel.Children.Add(new TextBlock { FontSize = 12, Margin = new Thickness(0, 3, 0, 0), Foreground = g.Active ? Brushes.RoyalBlue : Brushes.SlateGray, TextWrapping = TextWrapping.Wrap, Text = g.ScopeName + "   ·   " + g.Links.Count + Lang.Text("Total") + (g.Discard ? Lang.Text("Whole") : g.Active ? (g.Direct ? Lang.Text("BinMark") : Lang.Text("KeepMark")) + g.Picks.Count : "") });
            item.Content = icons.Row(g.PathName, panel, true);
        }

        int n = groups.Count(g => !g.Direct && g.Active), k = groups.Where(g => !g.Direct).Sum(g => g.Picks.Count), r = groups.Where(g => g.Direct).Sum(g => g.Picks.Count);
        Btn("Run").IsEnabled = Btn("Reset").IsEnabled = n + r > 0;
        Label("Status").Text = n + r == 0 ? Lang.Text("Idle") :
            string.Format(Lang.Text("Status"), k, n, r);
        Label("Count").Text = current == null ? "" : (current.Direct ? Lang.Text("BinCount") : Lang.Text("KeepCount")) + current.Picks.Count + " / " + current.Links.Count;
    }

    void Render()
    {
        var g = current;
        var rows = Part<StackPanel>("Rows");
        rows.Children.Clear();
        Part<ScrollViewer>("Scroll").ScrollToTop();
        discard.Visibility = Btn("All").Visibility = g == null || g.Direct ? Visibility.Collapsed : Visibility.Visible;
        Btn("Clear").Visibility = g == null ? Visibility.Collapsed : Visibility.Visible;
        Label("Heading").Text = g == null ? Lang.Text("Empty") : g.Name + "  ·  " + g.ScopeName;
        Label("Location").Text = g == null ? "" : g.PathName;
        int hidden = groups.Count(x => !x.Direct && !VisibleGroup(x));
        Label("Tip").Text = g == null ? (hidden > 0 ?
            string.Format(Lang.Text("Hidden"), hidden) :
            Lang.Text("EmptyHint")) :
            g.Direct ? Lang.Text("RootHint") :
            Lang.Text("KeepHint");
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
                rows.Children.Add(new TextBlock { Text = Lang.Text("NoShortcuts"), Margin = new Thickness(0, 14, 0, 0) });
            foreach (string p in g.Other)
                rows.Children.Add(new TextBlock { Text = Lang.Text("WithFolder") + g.Relative(p), Foreground = Brushes.Sienna, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });
        }

        Update();
    }

    bool Dialog(string title, string message, bool confirm)
    {
        var d = new Window
        {
            Owner = w,
            FlowDirection = w.FlowDirection,
            Language = w.Language,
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
        var buttons = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(buttons);
        var cancel = new Button
        {
            Content = confirm ? Lang.Text("Cancel") : Lang.Text("Close"),
            IsCancel = true,
            Padding = new Thickness(20, 7, 20, 7),
            Margin = new Thickness(8, 12, 0, 0)
        };
        buttons.Children.Add(cancel);
        if (confirm)
        {
            var save = new TextBlock
            {
                Text = Lang.Text("BackupZip"),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = History.Folder
            };
            buttons.Children.Insert(0, save);
            var ok = new Button
            {
                Content = Lang.Text("Confirm"),
                Padding = cancel.Padding,
                Margin = cancel.Margin,
                Background = Brushes.RoyalBlue,
                Foreground = Brushes.White
            };
            ok.Click += delegate
            {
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
        var b = new StringBuilder(string.Format(Lang.Text("Summary"),
            jobs.Sum(j => j.Copies.Count), jobs.Sum(j => j.Old.Count), jobs.Count(j => !j.G.Direct), jobs.Where(j => j.G.Direct).Sum(j => j.Trash.Count))).AppendLine().AppendLine();
        foreach (var j in jobs)
        {
            var g = j.G;
            b.AppendLine("【" + g.ScopeName + "】" + g.PathName);
            if (g.Name.Equals("Startup", StringComparison.OrdinalIgnoreCase) || g.Name == "启动")
                b.AppendLine(Lang.Text("StartupWarning"));
            if (!g.Direct)
            {
                if (g.Other.Count > 0)
                    b.AppendLine(Lang.Text("OtherPrefix") + g.Other.Count + Lang.Text("OtherSuffix"));
                foreach (var c in j.Copies)
                    b.AppendLine((j.Old.ContainsKey(c.Value) ? Lang.Text("Replace") : Lang.Text("Copy")) + g.Relative(c.Key) + " → " + c.Value);
                b.AppendLine(Lang.Text("RecycleAll"));
                foreach (var p in g.Links.Except(g.Picks))
                    b.AppendLine(Lang.Text("Only") + g.Relative(p));
                foreach (var p in g.Other)
                    b.AppendLine(Lang.Text("WithFolder") + g.Relative(p));
            }
            else
                foreach (var p in j.Trash)
                    b.AppendLine(Lang.Text("Recycle") + g.Relative(p));
            b.AppendLine();
        }

        if (!Dialog(Lang.Text("Review"), b.ToString(), true))
            return;
        var log = new List<string>();
        string path = History.NewPath(History.Folder);
        try
        {
            Job.BackupAndRun(jobs, path + ".zip", Bin.Recycle, log);
        }
        catch (Exception e)
        {
            MessageBox.Show(w, Lang.Text("NoChanges") + e.Message, Lang.Text("BackupError"));
            return;
        }
        log.Add(Lang.Text("Backup") + path + ".zip");
        try
        {
            File.WriteAllLines(path + ".txt", log);
            log.Add(Lang.Text("Log") + path + ".txt");
        }
        catch (Exception e)
        {
            log.Add(Lang.Text("LogError") + e.Message);
        }

        Load();
        Dialog(log.Any(x => x.StartsWith(Lang.Text("FailedEntry"), StringComparison.Ordinal)) ? Lang.Text("Partial") : Lang.Text("Finished"), string.Join("\n", log), false);
    }
}
