using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

partial class MenuApp
{
    string[] restart;

    async Task RestartInstalled()
    {
        string source = Assembly.GetExecutingAssembly().Location;
        if (!setup.Installed()) throw new IOException(Lang.Text("ExeError"));
        if (string.Equals(source, setup.Target, StringComparison.OrdinalIgnoreCase))
        {
            Load();
            Label("Status").Text = Lang.Text("Installed");
            return;
        }

        await LaunchInstalled(setup, sid);
        w.Close();
    }

    internal static async Task LaunchInstalled(Setup setup, string sid)
    {
        string token = Guid.NewGuid().ToString("N");
        using (var ready = new EventWaitHandle(false, EventResetMode.AutoReset, "Local\\Aster-" + token))
        using (var self = Process.GetCurrentProcess())
        using (var installed = Process.Start(new ProcessStartInfo(setup.Target,
            sid + " installed " + self.Id + " " + token) {
            UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(setup.Target)
        }))
        {
            if (installed == null || !await Task.Run(() => ready.WaitOne(30000)))
                throw new IOException(Lang.Text("ExeError"));
        }
    }

    // Accept only a running copy of this exact executable, never a path from the command line.
    async void FinishRestart()
    {
        try
        {
            await CompleteInstall(setup, restart);
            Label("Status").Text = Lang.Text("Installed");
        }
        catch (Exception ex) { MessageBox.Show(w, ex.Message, Lang.Text("Install")); }
    }

    internal static async Task CompleteInstall(Setup setup, string[] restart)
    {
        int pid;
        Guid token;
        if (!int.TryParse(restart[2], out pid) || !Guid.TryParseExact(restart[3], "N", out token) ||
            !string.Equals(Assembly.GetExecutingAssembly().Location, setup.Target, StringComparison.OrdinalIgnoreCase)
            || !setup.Installed()) throw new IOException(Lang.Text("ExeError"));
        using (var old = Process.GetProcessById(pid))
        using (var ready = EventWaitHandle.OpenExisting("Local\\Aster-" + token.ToString("N")))
        {
            string path = old.MainModule.FileName;
            if (!Setup.SameExecutable(path, setup.Target)) throw new IOException(Lang.Text("ExeError"));
            ready.Set();
            if (!await Task.Run(() => old.WaitForExit(30000))) throw new IOException(path);
            for (int attempt = 0; ; attempt++)
            {
                try { setup.RemovePortable(path); break; }
                catch (IOException) { if (attempt >= 8) throw; }
                await Task.Delay(250);
            }
        }
    }
}
