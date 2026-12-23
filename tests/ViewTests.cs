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
            if (file.Contains("帮助"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",23";
            if (file.Contains("设置"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",21";
            if (file.Contains("卸载"))
                shortcut.IconLocation = Path.Combine(Environment.SystemDirectory, "shell32.dll") + ",131";
            shortcut.Save();
            File.Move(temporary, path);
            Require(File.Exists(path), "Unicode shortcut name was not preserved");
        }

        return Group.Read(root, "所有用户", dir);
    }

    internal static void TestView(string root, string[] args)
    {
        string menu = Directory.CreateDirectory(Path.Combine(root, "Programs")).FullName;
        var app = new MenuApp();
        app.setup = new Setup(root, menu, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aster.exe"));
        app.admin = false;
        app.Init();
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
        Toggle(box);
        Toggle(app.show);
        app.folders.SelectedIndex = app.folders.Items.Count - 1;
        Require(app.current == direct, "Direct shortcuts");
        Toggle((CheckBox)app.Part<StackPanel>("Rows").Children[2]);
        app.Capture(args, "direct");
        Toggle(app.show);
        Require(!direct.Active && !first.Active, "Independent selection");
        Console.WriteLine("PASS WPF filters and selection");
    }

    void Capture(string[] args, string name)
    {
        if (args.Length != 1)
            return;
        // Only the display label changes. All files stay in the isolated test directory.
        Label("Location").Text = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs" + (current.Direct ? "" : "\\" + current.Name);
        var end = DateTime.UtcNow.AddSeconds(14);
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
            ctx.DrawRectangle(new VisualBrush(grid), null, new Rect(24, 20, 932, 610));
        }

        var bitmap = new RenderTargetBitmap(980, 650, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(args[0], name + ".png")))
            encoder.Save(stream);
    }
}
