using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

// Read icons on STA workers. Freeze each bitmap before handing it to WPF.
class ShellIcons
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public IntPtr handle;
        public int index;
        public uint attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string type;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attr, out Info info, uint size, uint flags);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);
    static ImageSource Read(string path)
    {
        Info info;
        SHGetFileInfo(path, 0, out info, (uint)Marshal.SizeOf(typeof(Info)), 0x100);
        if (info.handle == IntPtr.Zero)
            return null;
        try
        {
            var bitmap = Imaging.CreateBitmapSourceFromHIcon(info.handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        finally
        {
            DestroyIcon(info.handle);
        }
    }

    readonly System.Collections.Concurrent.BlockingCollection<Action> queue = new System.Collections.Concurrent.BlockingCollection<Action>();
    readonly Dictionary<string, Task<ImageSource>> cache = new Dictionary<string, Task<ImageSource>>();
    public void Clear()
    {
        cache.Clear();
    }

    public ShellIcons()
    {
        for (int i = 0; i < 3; i++)
        {
            var thread = new System.Threading.Thread(() =>
            {
                foreach (var work in queue.GetConsumingEnumerable())
                    work();
            });
            thread.IsBackground = true;
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
        }
    }

    async void Load(Image image, string path, TextBlock fallback)
    {
        Task<ImageSource> task;
        if (!cache.TryGetValue(path, out task))
        {
            var result = new TaskCompletionSource<ImageSource>();
            task = cache[path] = result.Task;
            queue.Add(() =>
            {
                try
                {
                    result.SetResult(Read(path));
                }
                catch (Exception)
                {
                    result.TrySetResult(null);
                }
            });
        }

        var source = await task.ConfigureAwait(false);
        try
        {
            if (source != null && !image.Dispatcher.HasShutdownStarted)
                await image.Dispatcher.InvokeAsync(new Action(() =>
                {
                    image.Source = source;
                    fallback.Visibility = Visibility.Collapsed;
                })).Task.ConfigureAwait(false);
        }
        catch (TaskCanceledException)
        {
        }
    }

    public DockPanel Row(string path, FrameworkElement text, bool folder)
    {
        var row = new DockPanel();
        var image = new Image
        {
            Width = 26,
            Height = 26,
            Margin = new Thickness(folder ? 0 : 6, 0, 10, 0)
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var slot = new Grid();
        var fallback = new TextBlock
        {
            FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = 21,
            Text = folder ? "\uE8B7" : "\uE8A5",
            Foreground = Brushes.SlateGray,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        slot.Children.Add(fallback);
        slot.Children.Add(image);
        row.Children.Add(slot);
        text.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(text);
        Load(image, path, fallback);
        return row;
    }
}
