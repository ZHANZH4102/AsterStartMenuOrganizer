using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class MenuApp
{
    void TestHistory(string root, string[] args)
    {
        string folder = Path.Combine(root, "demo");
        string programs = Directory.CreateDirectory(Path.Combine(root, "demoPrograms")).FullName;
        bool english = Lang.Current == "en";
        var group = english ? Example(programs, "Aster Studio", "Aster Studio", "Help", "Settings", "Uninstall") :
            Example(programs, "Aster Studio", "Aster Studio", "帮助", "设置", "卸载");
        group.Scope = "当前用户";
        group.Picks.Add(group.Links.Single(p => Path.GetFileName(p) == "Aster Studio.lnk"));
        var jobs = Job.Plan(new[] { group });
        for (int i = 0; i < 3; i++)
        {
            string file = History.NewPath(folder) + (i == 1 ? "-undo.zip" : ".zip");
            History.Backup(jobs, file);
            File.SetLastWriteTime(file, new DateTime(2026, 12, 23).AddDays(-i).AddHours(15-i).AddMinutes(27+i));
        }
        File.Copy(group.Picks.First(), Path.Combine(programs, "Aster Studio.lnk"));
        Directory.Move(group.PathName, Path.Combine(root, "demoOriginal"));

        var previous = System.Threading.SynchronizationContext.Current;
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        bool consent = false;
        string moved = null;
        Window dialog;
        try { dialog = HistoryWindow(folder, programs, root, (owner, file) => consent, path => {
            moved = path;
            File.Move(path, Path.Combine(root, Guid.NewGuid().ToString()));
        }); }
        finally { System.Threading.SynchronizationContext.SetSynchronizationContext(previous); }
        var body = (DockPanel)dialog.Content;
        var text = body.Children.OfType<TextBox>().Single();
        var button = body.Children.OfType<DockPanel>().Single().Children.OfType<Button>().First();
        var end = DateTime.UtcNow.AddSeconds(5);
        while (text.Text == "…" && DateTime.UtcNow < end)
        {
            System.Threading.Thread.Sleep(20);
            w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => {}));
        }
        Require(button.IsEnabled && text.Text.Contains("Aster Studio.lnk") && text.Text.Contains(Lang.Text("Recycle").Trim()), "Restore preview: " + text.Text);
        if (args.Length == 1)
        {
            body.Background = dialog.Background;
            body.Margin = new Thickness(0);
            var size = new Size(826, 485);
            body.Measure(size);
            body.Arrange(new Rect(size));
            body.UpdateLayout();
            var visual = new DrawingVisual();
            using (var ctx = visual.RenderOpen())
            {
                ctx.DrawRectangle(dialog.Background, null, new Rect(0, 0, 870, 529));
                ctx.DrawRectangle(new VisualBrush(body), null, new Rect(22, 22, 826, 485));
            }
            var bitmap = new RenderTargetBitmap(870, 529, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(Path.Combine(args[0], english ? "history-en.png" : "history.png"))) encoder.Save(stream);
        }
        var list = body.Children.OfType<ListBox>().Single();
        var remove = body.Children.OfType<DockPanel>().Single().Children.OfType<Button>().Last();
        var original = (FileInfo)((ListBoxItem)list.SelectedItem).Tag;
        string log = Path.ChangeExtension(original.FullName, ".txt");
        File.WriteAllText(log, "keep");
        Require(remove.IsEnabled && remove.Content.ToString() == Lang.Text("DeleteBackup"), "Delete enabled");
        remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(moved == null && list.Items.Count == 3, "Cancel backup deletion");
        consent = true;
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        try
        {
            for (int count = 3; count > 0; count--)
            {
                var selected = (FileInfo)((ListBoxItem)list.SelectedItem).Tag;
                remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(moved == selected.FullName && list.Items.Count == count - 1, "Recycle only selected ZIP");
                end = DateTime.UtcNow.AddSeconds(5);
                while (text.Text == "…" && DateTime.UtcNow < end)
                {
                    System.Threading.Thread.Sleep(20);
                    w.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => {}));
                }
            }
        }
        finally { System.Threading.SynchronizationContext.SetSynchronizationContext(previous); }
        Require(!button.IsEnabled && !remove.IsEnabled && text.Text == Lang.Text("EmptyHistory"), "Empty history");
        Require(File.Exists(log) && File.Exists(Path.Combine(programs, "Aster Studio.lnk")), "Keep logs and menu");
        dialog.Close();
        Console.WriteLine("PASS backup deletion, cancellation, next selection and empty history");
        Console.WriteLine("PASS history window and restore preview");
    }
}
