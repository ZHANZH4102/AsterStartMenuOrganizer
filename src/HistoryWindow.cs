using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class MenuApp
{
    static string Describe(RestorePlan plan)
    {
        var b = new StringBuilder();
        if (plan.Legacy) b.AppendLine(Lang.Text("Legacy")).AppendLine();
        foreach (var item in plan.Items.OrderByDescending(i => i.Changed))
        {
            string action = item.Skip ? Lang.Text("Protected") : !item.Changed ? "=" :
                item.RemoveDirectory ? "−" : item.After == null && !item.DirectoryEntry ? Lang.Text(Group.IsLink(item.PathName) ? "Recycle" : "WithFolder").Trim() :
                item.Before == null ? "+" : Lang.Text("Overwrite");
            b.Append(action).Append("   ").Append(item.Name.StartsWith("所有用户/", StringComparison.Ordinal)
                ? Lang.Text("Common") : Lang.Text("Personal")).Append("   ·   ")
                .AppendLine(item.Name.Substring(item.Name.IndexOf("/Programs/", StringComparison.Ordinal) + 10));
        }
        return b.ToString();
    }

    void OpenHistory(object sender, RoutedEventArgs args)
    {
        try { HistoryWindow(History.Folder, Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), ConfirmDeletion, Bin.Recycle).ShowDialog(); }
        catch (Exception ex) { MessageBox.Show(w, ex.Message, Lang.Text("History")); }
    }

    static bool ConfirmDeletion(Window owner, FileInfo file)
    {
        string prompt = Lang.Text("DeletePrompt") + "\n\n" + file.LastWriteTime.ToString("yyyy-MM-dd  HH:mm:ss") + "\n" + file.Name;
        return MessageBox.Show(owner, prompt, Lang.Text("DeleteBackup"), MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No, Lang.Rtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None)
            == MessageBoxResult.Yes;
    }

    Window HistoryWindow(string folder, string personal, string common,
        Func<Window, FileInfo, bool> confirmDeletion, Action<string> recycleBackup)
    {
        var dialog = new Window {
            Owner = w.IsLoaded ? w : null, Title = Lang.Text("History"), Icon = w.Icon, FontFamily = w.FontFamily,
            Language = w.Language, FlowDirection = w.FlowDirection, FontSize = 14,
            Background = w.Background, Foreground = w.Foreground, Resources = w.Resources,
            Width = Math.Min(870, w.Width), Height = Math.Min(565, w.Height), MinWidth = 640, MinHeight = 400,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false
        };
        var body = new DockPanel { Margin = new Thickness(22) };
        dialog.Content = body;
        var title = new TextBlock { Text = dialog.Title, FontSize = 21, FontWeight = FontWeights.Bold };
        DockPanel.SetDock(title, Dock.Top);
        body.Children.Add(title);
        var hint = new TextBlock { Text = Lang.Text("RestoreHint"), TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.SlateGray, Margin = new Thickness(0,8,0,16) };
        DockPanel.SetDock(hint, Dock.Top);
        body.Children.Add(hint);
        var footer = new DockPanel { Margin = new Thickness(0,16,0,0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        body.Children.Add(footer);
        var run = new Button { Content = Lang.Text("Restore"), IsEnabled = false, MinWidth = 110,
            Background = Brushes.RoyalBlue, Foreground = Brushes.White, Margin = new Thickness(10,0,0,0) };
        var close = new Button { Content = Lang.Text("Close"), IsCancel = true };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        foreach (var button in new[] { run, close })
        {
            DockPanel.SetDock(button, Dock.Right);
            footer.Children.Add(button);
        }
        var remove = new Button { Content = Lang.Text("DeleteBackup"), IsEnabled = false,
            Foreground = Brushes.Firebrick, Margin = new Thickness(0,0,14,0) };
        DockPanel.SetDock(remove, Dock.Left);
        footer.Children.Add(remove);
        footer.Children.Add(status);
        var list = new ListBox { Width = 235, BorderThickness = new Thickness(0), Padding = new Thickness(6),
            Margin = new Thickness(0,0,12,0) };
        ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
        DockPanel.SetDock(list, Dock.Left);
        body.Children.Add(list);
        var details = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0),
            Padding = new Thickness(14), VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Text = Lang.Text("EmptyHistory"), Foreground = w.Foreground };
        body.Children.Add(details);
        foreach (var file in History.List(folder))
        {
            var row = new StackPanel();
            row.Children.Add(new TextBlock { Text = file.LastWriteTime.ToString("yyyy-MM-dd  HH:mm:ss"), FontWeight = FontWeights.SemiBold });
            bool undo = file.Name.EndsWith("-undo.zip", StringComparison.OrdinalIgnoreCase);
            row.Children.Add(new TextBlock { Text = (undo ? Lang.Text("BeforeRestore") : Lang.Text("Backup").Trim()) +
                "  ·  " + Math.Ceiling(file.Length / 1024.0) + " KB", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.SlateGray });
            list.Items.Add(new ListBoxItem { Content = row, Tag = file, ToolTip = file.Name });
        }
        RestorePlan selected = null;
        bool writing = false;
        dialog.Closing += (s,e) => e.Cancel = writing;
        list.SelectionChanged += async delegate
        {
            var row = list.SelectedItem as ListBoxItem;
            run.IsEnabled = false;
            selected = null;
            status.Text = "";
            remove.IsEnabled = false;
            run.Content = Lang.Text("Restore");
            details.Text = row == null ? Lang.Text("EmptyHistory") : "…";
            if (row == null) return;
            string path = ((FileInfo)row.Tag).FullName;
            try
            {
                var plan = await Task.Run(() => RestorePlan.Read(path, personal, common));
                if (row != list.SelectedItem) return;
                details.Text = Describe(plan);
                details.ScrollToHome();
                int changes = plan.Items.Count(i => i.Changed);
                bool elevated = !admin && plan.Items.Any(i => i.Changed && i.Root == common);
                status.Text = elevated ? Lang.Text("Elevate") : Lang.Text("Restore") + "  " + changes + " / " + plan.Items.Count +
                    "   ·   " + Lang.Text("Overwrite") + "  " + plan.Items.Count(i => i.Changed && i.Before != null && i.After != null);
                run.Content = Lang.Text(elevated ? "Elevate" : "Restore");
                run.IsEnabled = changes > 0;
                selected = plan;
            }
            catch (Exception ex)
            {
                if (row == list.SelectedItem) details.Text = ex is InvalidDataException ? Lang.Text("InvalidBackup") : Lang.Text("InvalidBackup") + "\n\n" + ex.Message;
            }
            finally
            {
                if (list.SelectedItem == row) remove.IsEnabled = true;
            }
        };
        remove.Click += delegate
        {
            var row = list.SelectedItem as ListBoxItem;
            if (row == null || writing || !remove.IsEnabled) return;
            var file = (FileInfo)row.Tag;
            if (!confirmDeletion(dialog, file)) return;
            int index = list.SelectedIndex;
            writing = true;
            body.IsEnabled = false;
            try
            {
                History.RecycleBackup(folder, file, recycleBackup);
                list.Items.Remove(row);
                if (list.Items.Count > 0)
                {
                    list.SelectedIndex = Math.Min(index, list.Items.Count - 1);
                    list.ScrollIntoView(list.SelectedItem);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(dialog, ex.Message, Lang.Text("DeleteBackup"));
            }
            finally
            {
                writing = false;
                body.IsEnabled = true;
            }
        };
        run.Click += delegate
        {
            var plan = selected;
            if (plan == null || !CanReset()) return;
            if (!admin && plan.Items.Any(i => i.Changed && i.Root == common))
            {
                if (Elevate()) { dialog.Close(); w.Close(); }
                return;
            }
            writing = true;
            body.IsEnabled = false;
            string result = Lang.Text("Restored");
            try { plan.Apply(folder, p => { if (Group.IsLink(p)) File.Delete(p); else Bin.Recycle(p); }); }
            catch (Exception ex) { result = Lang.Text("RestoreError") + "\n\n" + ex.Message; }
            finally { writing = false; }
            dialog.Close();
            Load();
            MessageBox.Show(w, result, Lang.Text("History"));
        };
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        return dialog;
    }
}
