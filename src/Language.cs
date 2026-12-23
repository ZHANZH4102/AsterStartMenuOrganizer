using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Windows.Markup;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

static partial class Lang
{
    internal static string Current { get; private set; }
    internal static bool Rtl { get { return Current == "ar" || Current == "ur"; } }
    static readonly Dictionary<string, string> english = Read("en");
    static Dictionary<string, string> active = english;

    static Dictionary<string, string> Read(string code)
    {
        var stream = typeof(Lang).Assembly.GetManifestResourceStream("Aster." + code + ".txt");
        if (stream == null) return null;
        var entries = new Dictionary<string, string>();
        using (var reader = new StreamReader(stream))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                int separator = line.IndexOf('=');
                entries.Add(line.Substring(0, separator),
                    line.Substring(separator + 1).Replace("\\n", "\n").Replace("\\s", " "));
            }
        }
        return entries;
    }

    internal static void Load()
    {
        string code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        active = code == "en" ? english : Read(code) ?? english;
        Current = active == english ? "en" : code;
    }

    internal static string Text(string key)
    {
        string value;
        return active.TryGetValue(key, out value) ? value : english[key];
    }
}

partial class MenuApp
{
    void ApplyLanguage()
    {
        w.Language = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.IetfLanguageTag);
        w.FlowDirection = Lang.Rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        w.Title = Lang.Text("Title");
        w.FontFamily = new FontFamily(Lang.Text("Font"));
        Label("AppName").Text = Lang.Text("Title");

        Btn("Admin").Content = admin ? Lang.Text("Administrator") : Lang.Text("Elevate");
        Btn("History").Content = Lang.Text("History");
        Btn("Refresh").Content = Lang.Text("Refresh");
        Btn("Install").Content = Lang.Text("Install");
        Btn("About").Content = Lang.Text("About");
        Btn("Clear").Content = Lang.Text("Clear");
        Btn("All").Content = Lang.Text("KeepAll");
        Btn("Run").Content = Lang.Text("Run");
        Btn("Reset").Content = Lang.Text("Reset");
        show.Content = Lang.Text("ShowRoot");
        showSystem.Content = Lang.Text("ShowSystem");
        showSystem.ToolTip = Lang.Text("SystemTip");
        discard.Content = Lang.Text("Discard");
        InstallState();
        ListGroups();
    }

    bool Ask(string message, string yes, string no)
    {
        var dialog = new Window { Owner=w, Title=w.Title, FlowDirection=w.FlowDirection, Language=w.Language, WindowStartupLocation=WindowStartupLocation.CenterOwner,
            SizeToContent=SizeToContent.Height, Width=510, ShowInTaskbar=false, ResizeMode=ResizeMode.NoResize,
            FontFamily=w.FontFamily, FontSize=14, Background=Brushes.White };
        dialog.Resources = w.Resources;
        var body = new StackPanel { Margin=new Thickness(24) };
        body.Children.Add(new TextBlock { Text=message, TextWrapping=TextWrapping.Wrap });
        var buttons = new WrapPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right, Margin=new Thickness(0,22,0,0) };
        var cancel = new Button { Content=no, IsCancel=true, IsDefault=true };
        var ok = new Button { Content=yes, Background=Brushes.RoyalBlue, Foreground=Brushes.White, Margin=new Thickness(10,0,0,0) };
        ok.Click += delegate { dialog.DialogResult=true; };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        body.Children.Add(buttons);
        dialog.Content=body;
        return dialog.ShowDialog()==true;
    }
}
