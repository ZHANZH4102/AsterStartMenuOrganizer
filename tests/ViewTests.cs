using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

// Compiled only into the test runner. No desktop folders are enumerated.
partial class MenuApp
{
    static void Require(bool ok, string reason)
    {
        if (!ok)
            throw new Exception(reason);
    }

    static void Toggle(CheckBox box)
    {
        box.IsChecked = box.IsChecked != true;
        box.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    static Group Example(string root, string name, params string[] files)
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
        foreach (string file in files)
        {
            var path = Path.Combine(dir, file + ".lnk");
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            // WScript.Shell may replace Chinese characters with '?' on English runners.
            // Save under an ASCII name and let .NET apply the Unicode fixture name.
            string temporary = Path.Combine(root, Guid.NewGuid().ToString("N") + ".lnk");
            dynamic shortcut = shell.CreateShortcut(temporary);
            shortcut.TargetPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aster.exe");
            if (file.Contains("帮助") || file.Contains("Help"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",23";
            if (file.Contains("设置") || file.Contains("Settings"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",21";
            if (file.Contains("卸载") || file.Contains("Uninstall"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",131";
            shortcut.Save();
            File.Move(temporary, path);
            Require(File.Exists(path), "Unicode shortcut name was not preserved");
        }

        return Group.Read(root, "所有用户", dir);
    }

    internal static void TestView(string root, string[] args)
    {
        var thread = System.Threading.Thread.CurrentThread;
        thread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
        Lang.Load();
        string menu = Directory.CreateDirectory(Path.Combine(root, "Programs")).FullName;
        var app = new MenuApp();
        app.setup = new Setup(root, menu, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aster.exe"));
        app.admin = false;
        app.Init();
        app.TestHistory(root, args);
        var first = Example(menu, "Aster Studio", "Aster Studio", "Aster Studio 帮助", "卸载 Aster Studio", "设置");
        var system = Example(menu, "Windows PowerShell", "System example");
        var direct = Example(menu, "", "Aster Notes", "Aster Reader", "Aster Tools");
        app.groups.Add(first);
        app.groups.Add(Example(menu, "Aster Writer", "Aster Writer", "卸载"));
        app.groups.Add(Example(menu, "Canvas Lab", "Canvas Lab", "帮助", "更新"));
        app.groups.Add(system);
        app.groups.Add(direct);
        app.ListGroups();
        Require(app.folders.Items.Count == 3 && app.current == first, "Default filter");
        Toggle(app.showSystem);
        Require(app.folders.Items.Count == 4, "System folders");
        system.Discard = true;
        Toggle(app.showSystem);
        Require(!system.Active && !app.Btn("Run").IsEnabled, "Hidden selection");
        var box = (CheckBox)app.Part<StackPanel>("Rows").Children[first.Links.FindIndex(f => Path.GetFileName(f) == "Aster Studio.lnk")];
        Toggle(box);
        Require(first.Picks.Count == 1 && app.Btn("Run").IsEnabled, "Keep selection");
        app.Capture(args, "organize");
        Require(app.w.FindName("Language") == null, "Language selector removed");
        foreach (string name in new[] { "en-US", "zh-TW", "de-DE", "pt-PT", "pt-BR", "ja-JP", "ko-KR",
            "ru-RU", "es-MX", "fr-CA", "ar-SA", "hi-IN", "bn-BD", "ur-PK", "id-ID", "it-IT", "pl-PL", "zh-CN" })
        {
            thread.CurrentUICulture = new System.Globalization.CultureInfo(name);
            Lang.Load();
            string code = name == "pl-PL" ? "en" : name.Substring(0, 2);
            Require(Lang.Current == code, name);
            Lang.CheckTranslations();
            app.ApplyLanguage();
            Require((app.w.FlowDirection == FlowDirection.RightToLeft) == (code == "ar" || code == "ur"), name);
            Require(app.current == first && first.Picks.Count == 1 && app.Btn("Run").IsEnabled, name);
            Require(app.Btn("Run").Content.ToString() == Lang.Text("Run"), name);
            if (code == "en") Require(app.Label("Tip").Text.Contains("keep") && app.Label("Status").Text.Contains("Copy"), name);
            if (name == "en-US" && args.Length == 1) CaptureEnglish(root, args);
        }
        Require(app.Btn("Run").Content.ToString() == "运行", "Restore Chinese");
        box = (CheckBox)app.Part<StackPanel>("Rows").Children[first.Links.FindIndex(f => Path.GetFileName(f) == "Aster Studio.lnk")];
        Require(box.IsChecked == true, "Preserve visual selection");
        Toggle(box);
        Toggle(app.show);
        app.folders.SelectedIndex = app.folders.Items.Count - 1;
        Require(app.current == direct, "Direct shortcuts");
        Toggle((CheckBox)app.Part<StackPanel>("Rows").Children[2]);
        app.Capture(args, "direct");
        thread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");
        Lang.Load();
        app.ApplyLanguage();
        Require(app.show.IsChecked == true && app.current == direct && direct.Picks.Count == 1, "Top-level filter and picks");
        Require(direct.Name == "Top-level shortcuts" && app.Label("Count").Text.Contains("Delete"), "English deletion mode");
        app.Capture(args, "direct-en");
        thread.CurrentUICulture = new System.Globalization.CultureInfo("zh-CN");
        Lang.Load();
        app.ApplyLanguage();
        Console.WriteLine("PASS 15 UI languages, regional variants, RTL and fallback");
        Toggle(app.show);
        Require(!direct.Active && !first.Active, "Independent selection");
        Console.WriteLine("PASS WPF filters and selection");
    }

    static void CaptureEnglish(string root, string[] args)
    {
        string demo = Directory.CreateDirectory(Path.Combine(root, "english")).FullName;
        string menu = Directory.CreateDirectory(Path.Combine(demo, "Programs")).FullName;
        var app = new MenuApp { admin = false, setup = new Setup(demo, menu, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aster.exe")) };
        app.Init();
        app.TestHistory(demo, args);
        var studio = Example(menu, "Aster Studio", "Aster Studio", "Aster Studio Help", "Settings", "Uninstall Aster Studio");
        studio.Picks.Add(studio.Links.Single(p => Path.GetFileName(p) == "Aster Studio.lnk"));
        app.groups.Add(studio);
        app.groups.Add(Example(menu, "Aster Writer", "Aster Writer", "Uninstall"));
        app.groups.Add(Example(menu, "Canvas Lab", "Canvas Lab", "Help", "Update"));
        app.ListGroups();
        app.Capture(args, "organize-en");
    }

    void Capture(string[] args, string name)
    {
        if (args.Length != 1)
            return;
        // Only the display label changes. All files stay in the isolated test directory.
        Label("Location").Text = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs" + (current.Direct ? "" : "\\" + current.Name);
        var end = DateTime.UtcNow.AddSeconds(2);
        while (DateTime.UtcNow < end)
        {
            System.Threading.Thread.Sleep(50);
            w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
            }));
            if (Part<StackPanel>("Rows").Children.OfType<CheckBox>().All(x => ((Image)((Grid)((DockPanel)x.Content).Children[0]).Children[1]).Source != null))
                break;
        }

        var grid = (Grid)w.Content;
        grid.Background = w.Background;
        grid.Margin = new Thickness(0);
        var size = new Size(932, 610);
        grid.Measure(size);
        grid.Arrange(new Rect(size));
        grid.UpdateLayout();
        var visual = new DrawingVisual();
        using (var ctx = visual.RenderOpen())
        {
            ctx.DrawRectangle(w.Background, null, new Rect(0, 0, 980, 650));
            ctx.DrawRectangle(new VisualBrush(grid) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(size) }, null, new Rect(24, 20, 932, 610));
        }

        var bitmap = new RenderTargetBitmap(980, 650, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(args[0], name + ".png")))
            encoder.Save(stream);
    }
}

static partial class Lang
{
    internal static void CheckTranslations()
    {
        if (active.Count != english.Count) throw new InvalidDataException(Current + " key count");
        foreach (string key in english.Keys)
        {
            if (string.IsNullOrWhiteSpace(active[key])) throw new InvalidDataException(Current + "/" + key);
            for (int i = 0; i < 4; i++)
            {
                string token = "{" + i + "}";
                if (active[key].Contains(token) != english[key].Contains(token))
                    throw new InvalidDataException(Current + "/" + key + " " + token);
            }
            string.Format(active[key], 1, 2, 3, 4);
        }
    }
}
