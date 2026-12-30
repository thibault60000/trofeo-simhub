// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TrofeoSimHub;

// Holds the panel and feeds it, on its own thread
sealed class Show
{
    readonly Config config;
    readonly Reader reader;
    readonly Thread thread;
    readonly Stopwatch clock = Stopwatch.StartNew();
    volatile bool stop;
    bool tookFromTrcc;

    // the game whose made-up drive is shown, "" for none
    public volatile string Demo = "";
    public volatile string State = "";
    public volatile string Event = ""; // for the tests
    public volatile bool Ending; // Windows is closing: nothing to give back

    public Show(Config c, Reader r, bool panel = true)
    {
        config = c; reader = r; State = I18n.T("status.starting");
        thread = new Thread(Loop) { Name = "panel", IsBackground = true };
        if (panel) thread.Start();
    }

    public void Stop() { stop = true; if (thread.IsAlive) thread.Join(8000); }

    public string Status => !reader.Online ? I18n.T("status.noSimHub") : reader.Game == "" ? I18n.T("status.ready") : I18n.T("status.ready") + " · " + Game.Of(reader.Game) switch { { Key: "autre" } => reader.Game, var g => g.DisplayTitle };

    string played = "";
    double from;

    (Telemetry?, Screen) Now()
    {
        if (Demo is { Length: > 0 } d)
        {
            if (d != played) { played = d; from = clock.Elapsed.TotalSeconds; }
            var key = d.Split(':')[0];
            var sc = config.Screens.TryGetValue(key, out var found) ? found : config.Screens["autre"];
            if (d.EndsWith(":radar")) { sc = sc.Copy(); sc.DuelStyle = "spotter"; }
            return (Telemetry.Demo(d, clock.Elapsed.TotalSeconds - from), sc);
        }
        var t = reader.Last;
        var g = Game.Of(t?.Game ?? reader.Game);
        var s = config.Screens[g.Key];
        // a game without lap times leaves the chronos empty: the road screen says more
        if (g.Key == "autre" && t is { HasLaps: false }) s = Bare;
        return (t, s);
    }
    static readonly Screen Bare = Game.All.First(g => g.Key == "beamng").Default.Copy();

    bool Wanted => !config.OnlyInGame || Demo != "" || reader.Last is not null;

    void Loop()
    {
        using var board = new Board();
        int tries = 0;
        while (!stop)
        {
            if (!Wanted) { State = I18n.T("status.waitingGame"); GiveBack(); Rest(500); tries = 0; continue; }
            using (var panel = Take(ref tries, out var why))
            {
                if (panel is null) { State = why; Rest(2000); continue; }
                tries = 0;
                try { Play(panel, board); }
                catch (Exception e) when (e is Win32Exception or IOException) { State = I18n.T("status.panelLost"); }
                finally { Fine(false); }
            }
            Rest(300);
        }
        if (!Ending) GiveBack();
    }

    Panel? Take(ref int tries, out string why)
    {
        if (Trcc.Running)
        {
            State = I18n.T("status.closingTrcc");
            // permission is asked once, then only the gentle way: no window popping up again and again
            if (Trcc.Close(tries++ == 0)) tookFromTrcc = true;
            else { why = I18n.T("status.trccBusy"); return null; }
        }
        return Panel.Open(out why);
    }

    void GiveBack()
    {
        if (tookFromTrcc && config.GiveBack) Trcc.Start();
        tookFromTrcc = false;
    }

    void Rest(int ms) { for (int i = 0; i < ms && !stop; i += 100) Thread.Sleep(100); }

    // Windows counts time by steps of 15 ms, too coarse for 30 pictures a second. Finer only while a car is shown: it costs power
    bool fine;
    void Fine(bool on)
    {
        if (on == fine) return;
        fine = on;
        if (!on) { timeEndPeriod(1); return; }
        // Windows 11 leaves the finer step aside for an app without a visible window, unless told not to
        var p = new Throttling { Version = 1, Control = 4, State = 0 };
        SetProcessInformation(GetCurrentProcess(), 4, ref p, Marshal.SizeOf(p));
        timeBeginPeriod(1);
    }
    struct Throttling { public uint Version, Control, State; }
    [DllImport("kernel32")] static extern bool SetProcessInformation(IntPtr process, int what, ref Throttling value, int size);
    [DllImport("kernel32")] static extern IntPtr GetCurrentProcess();
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm")] static extern uint timeEndPeriod(uint ms);

    void Play(Panel panel, Board board)
    {
        using var bmp = new Bitmap(panel.Width, panel.Height, PixelFormat.Format24bppRgb);
        using var mem = new MemoryStream(256 * 1024);
        var director = new Director(config.Sides);
        var wheel = new WheelInput();
        int page = 0;
        double pageChangedAt = -10;
        int known = config.Sides.Count;
        string demo = "";
        double since = clock.Elapsed.TotalSeconds, shown = -1, wanted = since;
        int sent = 0;
        Telemetry? before = null;
        while (!stop)
        {
            double at = clock.Elapsed.TotalSeconds;
            // some seconds of grace: a loading screen does not bring TRCC back
            if (Wanted) wanted = at; else if (at - wanted > 15) return;

            var (t, screen) = Now();
            Fine(t is not null);
            if (t is not null && wheel.PollPressed(config.PageJoy, config.PageButton, at))
            {
                page = (page + 1) % 3;
                pageChangedAt = at;
            }
            if (t is not null && screen.DuelStyle == "3d" && (config.Views.Duel || Demo != "")) board.Prepare("");
            if (demo != Demo) { demo = Demo; page = 0; director = demo == "" ? new Director(config.Sides) : Director.ForDemo(); }
            if (t is not null) director.Update(t, at, demo == "" ? config.Views : demo.EndsWith(":libre") ? Views.AllAlways : Views.All, demo == "" ? screen.FuelLaps : 2);
            Event = director.LaunchIn > .9 ? "DÉPART" : director.DuelIn > .9 ? director.DuelTitle : director.PitIn > .9 ? "STANDS" : director.Left?.Title ?? director.Right?.Title ?? "";
            bool alive = t is not null && (Board.Alive(t) || director.Moving(at) || at - pageChangedAt < 1.7);
            if (config.Sides.Count != known) { known = config.Sides.Count; try { config.Save(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            // nothing new to show: the panel only needs a picture now and then to stay on
            bool same = ReferenceEquals(t, before) && !alive;
            if (same && at - shown < .4) reader.Awake.WaitOne(t is null ? 100 : 40);
            else
            {
                board.Draw(bmp, t, Status, at, screen, config, director, page, pageChangedAt);
                if (panel.Turned) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone);
                Encode(bmp, mem);
                panel.Show(mem.GetBuffer().AsSpan(0, (int)mem.Length));
                before = t; shown = at; sent++;
                // nothing says when a demo or a blink moves: 30 a second
                if (Demo != "" || alive)
                {
                    int left = 33 - (int)((clock.Elapsed.TotalSeconds - at) * 1000);
                    if (left > 0) Thread.Sleep(left);
                }
            }
            double done = clock.Elapsed.TotalSeconds;
            if (done - since >= 2)
            {
                State = Demo != "" ? $"{I18n.T("status.demo")} · {sent / (done - since):0} {I18n.T("status.fps")}" : t is null ? Status : $"{Game.Of(t.Game).DisplayTitle} · {sent / (done - since):0} {I18n.T("status.fps")}";
                since = done; sent = 0;
            }
        }
    }

    static readonly ImageCodecInfo Jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
    static readonly EncoderParameters[] JpegQualities =
    [
        new(1) { Param = [new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L)] },
        new(1) { Param = [new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 70L)] },
        new(1) { Param = [new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 50L)] },
    ];

    public static void Encode(Bitmap bmp, MemoryStream to)
    {
        foreach (var p in JpegQualities)
        {
            to.SetLength(0);
            bmp.Save(to, Jpeg, p);
            if (to.Length <= Panel.MaxJpeg) return;
        }
    }
}
