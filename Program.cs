// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime;
using Microsoft.Win32;

namespace TrofeoSimHub;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        string? Arg(string k) => Array.IndexOf(args, k) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;
        var url = Arg("--url") ?? "http://127.0.0.1:8888";
        var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TrofeoSimHub", "reglages.json");
        var config = Config.Load(Arg("--reglages") ?? home);
        if (Arg("--lang") is { Length: > 0 } cliLang) { I18n.Set(cliLang); config.Language = I18n.Configured; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (Arg("--image") is { } file) { Picture(file, Arg("--demo"), url, config, Arg("--secondes"), Arg("--carte")); return; }

        if (Arg("--essai") is { } trial) { Trial(trial, url, config, double.Parse(Arg("--duree") ?? "20")); return; }

        if (Arg("--apercu") is { } shots) { Window(shots, url, config); return; }

        using var one = new Mutex(true, "TrofeoSimHub", out var first);
        using var open = new EventWaitHandle(false, EventResetMode.AutoReset, "TrofeoSimHub.ouvrir");
        using var leave = new EventWaitHandle(false, EventResetMode.AutoReset, "TrofeoSimHub.quitter");
        if (args.Contains("--quitter")) // for the installer: waits for the app to be gone
        {
            if (first) return;
            leave.Set();
            try { one.WaitOne(12000); } catch (AbandonedMutexException) { }
            return;
        }
        // launched again: the one running opens its window
        if (!first) { open.Set(); return; }
        leave.Reset();

        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
        if (config.StartSimHub) StartSimHub();
        var reader = new Reader(url);
        var watcher = new GameWatcher(config, reader);
        var show = new Show(config, reader) { Demo = Arg("--demo") ?? "" };
        SessionEndingEventHandler onSessionEnding = (_, _) => show.Ending = true;
        SystemEvents.SessionEnding += onSessionEnding;

        Settings? window = null;
        void Open()
        {
            window ??= new Settings(config, show);
            window.Show();
            if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
            window.Activate();
        }
        var line = new ToolStripMenuItem("…") { Enabled = false };
        var openItem = new ToolStripMenuItem(I18n.T("tray.settings"), null, (_, _) => Open());
        var quitItem = new ToolStripMenuItem(I18n.T("tray.quit"), null, (_, _) => Application.Exit());
        var menu = new ContextMenuStrip();
        menu.Items.AddRange([line, new ToolStripSeparator(), openItem, quitItem]);
        menu.Opening += (_, _) => { openItem.Text = I18n.T("tray.settings"); quitItem.Text = I18n.T("tray.quit"); };
        using var icon = new NotifyIcon { Icon = Logo(), Text = "Trofeo SimHub", ContextMenuStrip = menu, Visible = true };
        icon.DoubleClick += (_, _) => Open();

        // for the tests: what happens goes to a file, and the app quits by itself
        var log = Arg("--journal");
        var life = Stopwatch.StartNew();
        double end = double.TryParse(Arg("--duree"), out var n) ? n : double.MaxValue;
        double next = 0;
        using var tick = new System.Windows.Forms.Timer { Interval = 300, Enabled = true };
        tick.Tick += (_, _) =>
        {
            line.Text = show.State;
            var s = "Trofeo SimHub\n" + show.State;
            icon.Text = s.Length > 63 ? s.Substring(0, 63) : s;
            if (open.WaitOne(0)) Open();
            if (leave.WaitOne(0) || life.Elapsed.TotalSeconds > end) { Application.Exit(); return; }
            if (log is not null && life.Elapsed.TotalSeconds >= next)
            {
                next += 1;
                using var p = Process.GetCurrentProcess();
                File.AppendAllText(log, $"{life.Elapsed.TotalSeconds:0} s : {show.State} | {show.Event} | processeur {p.TotalProcessorTime.TotalMilliseconds:0} ms, mémoire {p.PrivateMemorySize64 >> 20} Mo\n");
            }
        };
        if (!args.Contains("--fond") && log is null) Open();
        Application.Run();

        icon.Visible = false;
        SystemEvents.SessionEnding -= onSessionEnding;
        window?.Dispose();
        watcher.Stop();
        show.Stop();
    }

    // pictures of the settings window as it is on the screen, one by page, without the panel and beside a running app
    static void Window(string prefix, string url, Config config)
    {
        using var window = new Settings(config, new Show(config, new Reader(url), false));
        var secondary = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => !s.Primary);
        if (secondary is not null) { window.StartPosition = FormStartPosition.Manual; window.Location = new Point(secondary.WorkingArea.Left + 40, secondary.WorkingArea.Top + 40); }
        string[] pages = ["", "*", "iracing", "acc"];
        int page = 0;
        using var each = new System.Windows.Forms.Timer { Interval = 900, Enabled = true };
        each.Tick += (_, _) =>
        {
            window.Snap($"{prefix}-{page}.png");
            if (++page == pages.Length) Application.Exit(); else window.Pick(pages[page]);
        };
        window.Show();
        Application.Run();
    }

    // follows SimHub without the panel, beside a running app: what the events do goes to a file
    static void Trial(string file, string url, Config config, double seconds)
    {
        var reader = new Reader(url);
        var dir = new Director(config.Sides);
        var w = Stopwatch.StartNew();
        string was = "";
        using var to = new StreamWriter(file);
        while (w.Elapsed.TotalSeconds < seconds)
        {
            double now = w.Elapsed.TotalSeconds;
            if (reader.Last is { } t)
            {
                dir.Update(t, now, config.Views, config.Screens[Game.Of(t.Game).Key].FuelLaps);
                var f = dir.Focus;
                var is_ = dir.DuelIn > .5 ? $"{dir.DuelTitle}" : dir.Left?.Title ?? dir.Right?.Title ?? "-";
                if (is_ != was) to.WriteLine($"{now:0.0} s : {was = is_}" + (dir.DuelIn > .5 && f is not null ? $" | {f.Long:0} m, côté {f.Lat:0.0}, {f.Closing * 3.6:+0;-0} km/h" : ""));
            }
            Thread.Sleep(20);
        }
        lock (config.Sides) to.WriteLine("sens appris : " + string.Join(", ", config.Sides.Select(p => p.Key + " " + p.Value)));
    }

    static void StartSimHub()
    {
        if (Process.GetProcessesByName("SimHubWPF").Length > 0) return;
        var exe = GameWatcher.FindSimHubExe();
        try { if (exe is not null) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)!, UseShellExecute = true })?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    // one picture in a file, without the panel
    static void Picture(string file, string? demo, string url, Config config, string? seconds, string? mapFile = null)
    {
        Telemetry? t = null;
        double demoAt = seconds is { Length: > 0 } && !seconds.Contains(',') ? double.Parse(seconds, System.Globalization.CultureInfo.InvariantCulture) : 13;
        if (demo is not null) t = demo == "" ? null : Telemetry.Demo(demo, demoAt);
        else { var r = new Reader(url); Thread.Sleep(2500); t = r.Last; }
        var screenKey = demo is { Length: > 0 } ? demo.Split(':')[0] : Game.Of(t?.Game ?? "").Key;
        var screen = config.Screens.TryGetValue(screenKey, out var foundScreen) ? foundScreen : config.Screens["autre"];
        if (demo?.EndsWith(":radar") == true) { screen = screen.Copy(); screen.DuelStyle = "spotter"; }
        using var bmp = new Bitmap(1920, 440, PixelFormat.Format24bppRgb);
        using var board = new Board();
        if (mapFile is { Length: > 0 }) board.SetOverrideCircuit(TrackMapStore.LoadShtl(mapFile));
        if (screen.DuelStyle == "3d" && (demo?.Contains(":duel") == true || demo?.Contains(":libre") == true || demo?.Contains(":devant") == true)) { var w0 = Stopwatch.StartNew(); board.Prepare(Environment.GetEnvironmentVariable("TROFEO_CARTE") ?? ""); board.WaitScene(); File.WriteAllText(file + ".prep.txt", $"{w0.ElapsedMilliseconds} ms"); }
        if (demo?.Contains(':') == true) // an event: pictures at the seconds asked, "2,5,8"
        {
            var dir = Director.ForDemo();
            var views = demo.EndsWith(":libre") ? new Views { Always = true } : Views.All;
            var asked = seconds!.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToList();
            for (double s = 0; asked.Count > 0; s += 1 / 30.0)
            {
                t = Telemetry.Demo(demo, s);
                dir.Update(t, s, views, 2);
                if (s < asked[0]) { if (s > asked[0] - 3) board.Draw(bmp, t, "", s, screen, config, dir); continue; } // the camera moves on
                board.Draw(bmp, t, "", s, screen, config, dir);
                bmp.Save(file.Replace(".png", $"-{asked[0]}.png"), ImageFormat.Png);
                var spent = Stopwatch.StartNew();
                using var jpg = new MemoryStream();
                for (int i = 0; i < 60; i++) { board.Draw(bmp, t, "", s, screen, config, dir); Show.Encode(bmp, jpg); }
                File.WriteAllText(file + ".txt", $"{spent.Elapsed.TotalMilliseconds / 60:0.0} ms par image avec la compression, {jpg.Length} octets, {board.SceneCard}");
                asked.RemoveAt(0);
            }
            return;
        }
        board.Draw(bmp, t, I18n.T("status.ready"), demoAt, screen, config);
        bmp.Save(file, ImageFormat.Png);
        using var mem = new MemoryStream();
        var w = Stopwatch.StartNew();
        for (int i = 0; i < 50; i++) { board.Draw(bmp, t, "", 13, screen, config); Show.Encode(bmp, mem); }
        File.WriteAllText(file + ".txt", $"{w.ElapsedMilliseconds / 50.0} ms, {mem.Length} octets\n");
    }

    public static Icon Logo() => Icon.ExtractAssociatedIcon(Application.ExecutablePath)!;

    public static string Version
    {
        get
        {
            var v = typeof(Program).Assembly.GetName().Version;
            return v is null ? "" : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}
