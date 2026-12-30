// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace TrofeoSimHub;

// Draws a screen: four columns of blocks around the middle. Laid out for 1920 x 440 and scaled to the panel's own size.
sealed partial class Board : IDisposable
{
    const float W = 1920, H = 440, Col = 312;
    static readonly float[] Cols = [32, 380, 1228, 1576];
    static readonly Color Back = Color.FromArgb(7, 9, 12), Line = Color.FromArgb(34, 39, 47), Off = Color.FromArgb(22, 26, 32), Card = Color.FromArgb(17, 21, 27),
        Dim = Color.FromArgb(128, 138, 152), Ink = Color.FromArgb(240, 244, 248), Good = Color.FromArgb(48, 214, 120), Warn = Color.FromArgb(255, 184, 40),
        Bad = Color.FromArgb(255, 66, 66), Cold = Color.FromArgb(80, 170, 255), Best = Color.FromArgb(186, 120, 255);
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    readonly Dictionary<(float, bool), Font> fonts = [];
    readonly SolidBrush brush = new(Color.Black);
    readonly StringFormat flat = new(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces };
    readonly FontFamily light = Family("Bahnschrift", "Segoe UI"), bold = Family("Bahnschrift SemiBold", "Bahnschrift", "Segoe UI");
    Graphics g = null!;
    Screen look = new();
    Color accent = Dim;
    bool mph, disposed;

    static FontFamily Family(params string[] names)
    {
        foreach (var n in names)
            try { return new FontFamily(n); } catch (ArgumentException) { }
        return FontFamily.GenericSansSerif;
    }

    // blinks whatever the data: to be drawn again without a new reading
    public static bool Alive(Telemetry t) => t.Rpm >= t.RedLine * .985 || t.Flag is "Yellow" or "Blue" or "Orange" || t.AbsOn || t.TcOn;

    static string PageName(int i) => I18n.T(i switch { 1 => "page.2", 2 => "page.3", _ => "page.1" });

    public void Draw(Bitmap to, Telemetry? t, string status, double now, Screen screen, Config c, Director? dir = null, int page = 0, double pageChangedAt = -10)
    {
        using var gr = Graphics.FromImage(to);
        g = gr; look = screen; mph = c.Mph;
        try { accent = ColorTranslator.FromHtml(screen.Accent); } catch (Exception) { accent = Dim; }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Back);
        g.ScaleTransform(to.Width / W, to.Height / H);
        if (t is null) Idle(status);
        else
        {
            if (page == 1 && dir is not null)
            {
                Spotter(t, dir, now, c.Views.DuelMeters);
                Events(t, dir, now, c, page);
            }
            else
            {
                Revs(t, now);
                foreach (var x in new[] { 361f, 709, 1209, 1557 }) Box(x, 92, 2, 324, Line);
                Middle(t);
                string[] blocks = page == 2
                    ? (Game.Of(t.Game).Key == "iracing" ? ["carburant", "session", "meteo", "moteur"] : ["carburant", "pneus", "freins", "meteo"])
                    : screen.Blocks;
                for (int i = 0; i < 4; i++) Block(blocks[i], t, Cols[i], now);
                if (dir is not null) Events(t, dir, now, c, page);
            }
            Banner(t);
            if (now - pageChangedAt is >= 0 and < 1.6 && page is >= 0 and < 3)
            {
                Box(W / 2 - 210, H - 56, 420, 44, Color.FromArgb(225, 16, 20, 27), 10);
                using var p = new Pen(accent, 2f);
                using var rr = RoundedRect(W / 2 - 210, H - 56, 420, 44, 10);
                g.DrawPath(p, rr);
                Say(PageName(page), 22, true, Ink, W / 2, H - 27, .5f);
            }
        }
        int effectiveLight = c.Light;
        if (c.NightDim && (DateTime.Now.Hour >= 21 || DateTime.Now.Hour < 7)) effectiveLight = Math.Min(effectiveLight, 45);
        if (effectiveLight < 100) { using var veil = new SolidBrush(Color.FromArgb((100 - effectiveLight) * 255 / 100, 0, 0, 0)); g.FillRectangle(veil, 0, 0, W, H); }
    }

    void Idle(string status)
    {
        var d = DateTime.Now;
        Say(d.ToString("HH:mm"), 200, true, Ink, W / 2, 268, .5f);
        Say(d.ToString("dddd d MMMM", I18n.Culture), 40, false, Dim, W / 2, 328, .5f);
        Say(status, 28, false, Dim, W / 2, 396, .5f);
    }

    void Block(string key, Telemetry t, float x, double now)
    {
        switch (key)
        {
            case "carte": Map(t, x, now); break;
            case "chrono": Laps(t, x); break;
            case "course": Race(t, x); break;
            case "relatif": Near(t, x); break;
            case "pneus": Tyres(t, x); break;
            case "freins": Brakes(t, x); break;
            case "carburant": Fuel(t, x); break;
            case "electronique": Aids(t, x); break;
            case "energie": Energy(t, x); break;
            case "session": Session(t, x); break;
            case "meteo": Weather(t, x); break;
            case "moteur": Engine(t, x); break;
            case "trajet": Road(t, x); break;
            case "force": Forces(t, x); break;
            case "voyants": Lights(t, x); break;
        }
    }

    // ---------------------------------------------------------------- the top and the middle

    static bool Shift(Telemetry t) => t.Rpm >= t.RedLine * .985;

    void Revs(Telemetry t, double now)
    {
        if (look.Bar == "aucune")
        {
            Say(Fit(t.Car, 32, 640), 32, false, Dim, 32, 60);
            Say(DateTime.Now.ToString("HH:mm"), 32, true, Ink, 1888, 60, 1);
            Say(Fit(t.Track, 32, 500), 32, false, Dim, 1780, 60, 1);
            return;
        }
        // the bar starts near half the revs: below, nothing is worth reading
        double from = t.RedLine * .45, at = Clamp((t.Rpm - from) / (t.RedLine - from));
        bool shift = Shift(t), dark = shift && (int)(now * 14) % 2 == 0, dots = look.Bar == "points", mid = look.Bar == "centre";
        int n = dots ? 24 : 40;
        float gap = dots ? 32 : 6, w = (W - 64 + gap) / n - gap;
        for (int i = 0; i < n; i++)
        {
            double k = mid ? (Math.Min(i, n - 1 - i) + 1.0) / (n / 2) : (i + 1.0) / n;
            var c = shift ? Cold : k > .9 ? Bad : k > .7 ? Warn : Good;
            if (!(at >= k - .5 / n && !dark)) c = Off;
            float x = 32 + i * (w + gap);
            if (dots) g.FillEllipse(Brush(c), x + w / 2 - 23, 21, 46, 46); else Box(x, 20, w, 48, c, 5);
        }
    }

    void Middle(Telemetry t)
    {
        var gear = t.Gear is "0" ? "N" : t.Gear is "-1" ? "R" : t.Gear;
        var hot = Shift(t) ? Cold : Ink;
        var speed = (mph ? t.Speed / 1.609344 : t.Speed).ToString("0");
        var unit = mph ? "mph" : "km/h";
        if (look.Center == "compteur") { Dial(t, gear, speed, unit); return; }
        if (look.Center == "vitesse")
        {
            Say(speed, 190, true, Ink, 1180, 248, 1);
            Say(unit, 28, false, Dim, 1180, 290, 1);
            Say(gear, 150, true, hot, 742, 224);
            Say(t.Rpm.ToString("0"), 40, true, Dim, 742, 290);
        }
        else
        {
            Say(gear, 270, true, hot, 862, 302, .5f);
            Say(speed, 116, true, Ink, 1180, 194, 1);
            Say(unit, 28, false, Dim, 1180, 230, 1);
            Say(t.Rpm.ToString("0"), 44, true, Dim, 1180, 296, 1);
        }
        Bar(742, 344, 438, 26, t.Throttle, Good);
        Bar(742, 384, 438, 26, t.Brake, Bad);
    }

    void Dial(Telemetry t, string gear, string speed, string unit)
    {
        const float cx = 959, cy = 236, r = 172;
        double top = Math.Max(1000, Math.Ceiling(t.MaxRpm / 1000) * 1000);
        float Sweep(double rpm) => (float)(270 * Clamp(rpm / top));
        void Arc(Color c, float width, float from, float sweep) { using var p = new Pen(c, width); if (sweep > .5f) g.DrawArc(p, cx - r, cy - r, 2 * r, 2 * r, 135 + from, sweep); }
        Arc(Off, 30, 0, 270);
        Arc(Color.FromArgb(120, 30, 34), 30, Sweep(t.RedLine), 270 - Sweep(t.RedLine));
        Arc(Shift(t) ? Bad : accent, 30, 0, Sweep(t.Rpm));
        int step = top > 12000 ? 2 : 1;
        for (int k = 0; k <= top / 1000; k += step)
        {
            double a = (135 + Sweep(k * 1000)) * Math.PI / 180;
            Say(k.ToString(), 24, false, Dim, cx + (float)Math.Cos(a) * (r - 36), cy + 8 + (float)Math.Sin(a) * (r - 36), .5f);
        }
        Say(speed, 104, true, Ink, cx, cy + 34, .5f);
        Say(unit, 24, false, Dim, cx, cy + 66, .5f);
        Say(gear, 84, true, Shift(t) ? Cold : Ink, cx, cy + 172, .5f);
        Rise(730, t.Brake, Bad);
        Rise(1166, t.Throttle, Good);
    }

    void Rise(float x, double v, Color c)
    {
        Box(x, 92, 22, 324, Off, 6);
        float h = (float)Clamp(v) * 324;
        if (h > 1) Box(x, 92 + 324 - h, 22, h, c, 6);
    }

    void Banner(Telemetry t)
    {
        var (text, back, ink) = t.Limiter ? (I18n.T("banner.limiter"), Cold, Back) : t.Flag switch
        {
            "Yellow" => (I18n.T("banner.yellow"), Warn, Back),
            "Blue" => (I18n.T("banner.blue"), Color.FromArgb(40, 110, 255), Ink),
            "Black" => (I18n.T("banner.black"), Ink, Back),
            "Orange" => (I18n.T("banner.orange"), Color.FromArgb(255, 120, 20), Back),
            "Checkered" => (I18n.T("banner.checkered"), Ink, Back),
            "White" => (I18n.T("banner.white"), Ink, Back),
            _ => ("", Back, Back),
        };
        if (text == "") return;
        Box(W / 2 - 230, 12, 460, 64, Back);
        Box(W / 2 - 222, 14, 444, 60, back, 10);
        Say(text, 40, true, ink, W / 2, 58, .5f);
    }

    // ---------------------------------------------------------------- the blocks

    void Laps(Telemetry t, float x)
    {
        Title(I18n.T("hud.delta"), x);
        if (t.Position > 0 && !look.Blocks.Contains("course") && !look.Blocks.Contains("relatif")) Say("P" + t.Position, 34, true, Ink, x + Col, 118, 1);
        var d = t.Delta;
        bool no = d is null || t.Best == TimeSpan.Zero || Math.Abs(d.Value) >= 100;
        Say(no ? "–" : d!.Value.ToString("+0.00;-0.00;0.00", Inv), 92, true, no ? Dim : d <= 0 ? Good : Bad, x, 200);
        Pair(I18n.T("hud.lap"), Clock(t.Current, 1), t.Invalid ? Bad : Ink, x, 270, 50);
        Pair(I18n.T("hud.last"), Clock(t.Last, 3), t.Last > TimeSpan.Zero && t.Last <= t.Best ? Best : Ink, x, 338, 44);
        Pair(I18n.T("hud.best"), Clock(t.Best, 3), Best, x, 404, 44);
    }

    void Race(Telemetry t, float x)
    {
        Title(I18n.T("hud.position"), x);
        float w = Say(t.Position > 0 ? t.Position.ToString() : "–", 92, true, Ink, x, 200);
        if (t.Cars > 1 && t.Position > 0) Say($"/{t.Cars}", 40, false, Dim, x + w + 8, 200);
        bool timed = Timed(t);
        Say(timed ? I18n.T("hud.left") : I18n.T("hud.lap"), 22, false, Dim, x + Col, 116, 1);
        Say(timed ? Left(t.TimeLeft) : t.TotalLaps > 0 ? $"{t.Lap}/{t.TotalLaps}" : t.Lap.ToString(), 40, true, Ink, x + Col, 162, 1);
        Gap(I18n.T("hud.ahead"), t.Ahead, x, 262);
        Gap(I18n.T("hud.behind"), t.Behind, x, 362);
    }

    static bool Timed(Telemetry t) => t.TotalLaps <= 0 && t.TimeLeft > TimeSpan.Zero && t.TimeLeft < TimeSpan.FromDays(1);
    static string Left(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");

    void Gap(string label, Rival? r, float x, float y)
    {
        Say(label, 22, false, Dim, x, y - 12);
        Say(r is null ? "–" : Fit(r.Name, 28, 210), 28, false, r is null ? Dim : Ink, x, y + 30);
        if (r?.Gap is { } s) Say(Seconds(s), 46, true, s < 1 ? Warn : Ink, x + Col, y + 32, 1);
    }

    static string Seconds(double s) => s < 100 ? s.ToString("0.0", Inv) : ((int)s / 60) + ":" + ((int)s % 60).ToString("00");

    void Near(Telemetry t, float x)
    {
        Title(I18n.T("hud.relative"), x);
        Rival?[] rows = [t.Before.ElementAtOrDefault(1), t.Before.ElementAtOrDefault(0), t.Me, t.After.ElementAtOrDefault(0), t.After.ElementAtOrDefault(1)];
        for (int i = 0; i < 5; i++)
        {
            float y = 130 + i * 58;
            if (i == 2) Box(x - 10, y, Col + 20, 54, Card, 8);
            if (rows[i] is not { } r) { Say("–", 26, false, Line, x, y + 37); continue; }
            var c = r.Pit ? Dim : Ink;
            Say(r.Position > 0 ? r.Position.ToString() : "–", 28, true, i == 2 ? accent : Dim, x, y + 37);
            bool rated = r.Rating > 0;
            Say(Fit(r.Name, 26, 180), 26, i == 2, c, x + 42, y + (rated ? 27 : 37));
            if (rated) Say((r.Rating / 1000).ToString("0.0", Inv) + "k", 18, false, Dim, x + 42, y + 48);
            if (r.Pit) Say(I18n.T("hud.pit"), 22, false, Dim, x + Col, y + 37, 1);
            else if (r.Gap is { } s) Say(Seconds(s), 34, true, s < 1 ? Warn : Ink, x + Col, y + 39, 1);
        }
    }

    void Tyres(Telemetry t, float x)
    {
        bool bar = t.PressureUnit.Contains("bar"), psi = t.PressureUnit.Contains("psi");
        Title(I18n.T("hud.tyres"), x);
        Say("°C" + (t.TyrePressure.Any(p => p > 0) && t.PressureUnit != "" ? " · " + t.PressureUnit : ""), 22, false, Dim, x + Col, 116, 1);
        bool wear = t.TyreWear.Any(v => v is > 1 and <= 100);
        for (int i = 0; i < 4; i++)
        {
            float bx = x + i % 2 * 161, by = 134 + i / 2 * 145;
            var c = Tyre(t.TyreTemp[i]);
            Box(bx, by, 151, 135, Card, 12);
            Box(bx, by, 10, 135, c, 5);
            Say(t.TyreTemp[i] > 0 ? t.TyreTemp[i].ToString("0") : "–", 60, true, c, bx + 80, by + 60, .5f);
            double p = t.TyrePressure[i], inPsi = psi ? p : bar ? p * 14.5038 : p * .145038;
            bool aim = look.PressureLow > 0 && look.PressureHigh > 0 && p > 0;
            Say(p > 0 ? p.ToString(p < 10 ? "0.00" : p < 100 ? "0.0" : "0", Inv) : "–", 32, true,
                !aim ? Ink : inPsi < look.PressureLow ? Cold : inPsi > look.PressureHigh ? Bad : Good, bx + 80, by + 98, .5f);
            if (wear) Bar(bx + 26, by + 115, 108, 8, t.TyreWear[i] / 100, t.TyreWear[i] < 60 ? Warn : Dim);
        }
    }

    Color Tyre(double c) => c <= 0 ? Dim : c < look.TyreCold ? Cold : c <= look.TyreHot ? Good : c <= look.TyreHot + 12 ? Warn : Bad;

    void Brakes(Telemetry t, float x)
    {
        Title(I18n.T("hud.brakes"), x);
        Say("°C", 22, false, Dim, x + Col, 116, 1);
        for (int i = 0; i < 4; i++)
        {
            float bx = x + i % 2 * 161, by = 134 + i / 2 * 145;
            double b = t.BrakeTemp[i];
            var c = b <= 0 ? Dim : b < 150 ? Cold : b < 650 ? Good : b < 800 ? Warn : Bad;
            Box(bx, by, 151, 135, Card, 12);
            Box(bx, by, 10, 135, c, 5);
            var pad = t.X("pad" + i);
            Say(b > 0 ? b.ToString("0") : "–", 60, true, c, bx + 80, by + (pad > 0 ? 64 : 88), .5f);
            if (pad > 0) Say(pad.Value.ToString("0.0", Inv) + " mm", 28, true, Ink, bx + 80, by + 108, .5f);
        }
    }

    void Fuel(Telemetry t, float x)
    {
        bool low = Low(t);
        Title(I18n.T("hud.fuel"), x);
        float w = Say(Unit(t.Fuel, "0.0", ""), 92, true, low ? Bad : Ink, x, 200);
        if (t.Fuel is not null) Say(t.FuelUnit, 34, false, Dim, x + w + 10, 200);
        Bar(x, 220, Col, 12, (t.FuelPercent ?? 0) / 100, low ? Bad : Dim);
        Pair(I18n.T("hud.range"), t.FuelLaps is { } l ? l.ToString("0.0", Inv) + " " + I18n.T("hud.lapUnit") : "–", low ? Bad : Ink, x, 290, 44);
        Pair(I18n.T("hud.perLap"), Unit(t.FuelPerLap, "0.00", ""), Ink, x, 348, 44);
        var add = t.ToFinish;
        Pair(I18n.T("hud.toFinish"), add is null ? "–" : add <= 0 ? "OK" : "+" + Math.Ceiling(add.Value).ToString("0"), add is null ? Dim : add <= 0 ? Good : Warn, x, 406, 44);
    }

    bool Low(Telemetry t) => t.FuelLaps is { } l ? l < look.FuelLaps : t.FuelPercent is < 10;

    void Aids(Telemetry t, float x)
    {
        Title(I18n.T("hud.electronics"), x);
        Cell("TC", Level(t.Tc, t.TcOn), t.TcOn, x, 0, 0);
        Cell(I18n.T("hud.tcCut"), t.X("tcCut") is > 0 and var c ? c.ToString("0") : "–", false, x, 1, 0);
        Cell("ABS", Level(t.Abs, t.AbsOn), t.AbsOn, x, 0, 1);
        Cell(I18n.T("hud.map"), t.Map > 0 ? t.Map.ToString() : "–", false, x, 1, 1);
        Cell(I18n.T("hud.brakeBias"), Unit(t.BrakeBias, "0.0", ""), false, x, 0, 2);
        Cell(I18n.T("hud.water"), Unit(t.Water, "0", "°"), false, x, 1, 2, Heat(t.Water, 105, 115));
    }

    static string Level(int v, bool on) => v > 0 ? v.ToString() : on ? "ON" : "–";

    void Cell(string label, string value, bool on, float x, int col, int row, Color? c = null)
    {
        float bx = x + col * 161, by = 134 + row * 96;
        Box(bx, by, 151, 88, on ? Warn : Card, 10);
        Say(label, 18, false, on ? Back : Dim, bx + 12, by + 25);
        Say(value, 50, true, on ? Back : c ?? Ink, bx + 139, by + 76, 1);
    }

    void Energy(Telemetry t, float x)
    {
        // some cars have no energy limit: their fuel takes the place
        double? ve = Share(t.X("ve")), soc = Share(t.X("soc"));
        bool low = Low(t);
        Title(ve is null ? I18n.T("hud.fuel") : I18n.T("hud.virtualEnergy"), x);
        if (ve is { } v)
        {
            float w = Say((v * 100).ToString("0"), 92, true, v < .1 ? Bad : Ink, x, 200);
            Say("%", 34, false, Dim, x + w + 10, 200);
            Bar(x, 220, Col, 12, v, v < .1 ? Bad : accent);
        }
        else
        {
            float w = Say(Unit(t.Fuel, "0.0", ""), 92, true, low ? Bad : Ink, x, 200);
            if (t.Fuel is not null) Say(t.FuelUnit, 34, false, Dim, x + w + 10, 200);
            Bar(x, 220, Col, 12, (t.FuelPercent ?? 0) / 100, low ? Bad : Dim);
        }
        Pair(I18n.T("hud.battery"), soc is { } s ? (s * 100).ToString("0") + " %" : "–", soc is null ? Dim : Ink, x, 284, 40);
        Bar(x, 298, Col, 10, soc ?? 0, Good);
        Pair(ve is null ? I18n.T("hud.perLap") : I18n.T("hud.fuel"), ve is null ? Unit(t.FuelPerLap, "0.00", "") : Unit(t.Fuel, "0.0", " " + t.FuelUnit), Ink, x, 356, 40);
        Pair(I18n.T("hud.range"), t.FuelLaps is { } l ? l.ToString("0.0", Inv) + " " + I18n.T("hud.lapUnit") : "–", low ? Bad : Ink, x, 408, 40);
    }

    // a share is said from 0 to 1, or from 0 to 100
    static double? Share(double? v) => v is not > 0 ? null : v > 1.001 ? v / 100 : v;

    void Session(Telemetry t, float x)
    {
        Title(I18n.T("hud.incidents"), x);
        var n = t.X("incidents") ?? 0;
        double max = double.TryParse(t.Word("incidentMax"), NumberStyles.Any, Inv, out var m) ? m : 0;
        float w = Say(n.ToString("0") + "x", 92, true, max > 0 && n >= max * .75 ? Bad : n > 0 ? Warn : Ink, x, 200);
        if (max > 0) Say("/" + max.ToString("0"), 40, false, Dim, x + w + 8, 200);
        bool timed = Timed(t);
        Pair(timed ? I18n.T("hud.left") : I18n.T("hud.lap"), timed ? Left(t.TimeLeft) : t.TotalLaps > 0 ? $"{t.Lap}/{t.TotalLaps}" : t.Lap.ToString(), Ink, x, 262, 44);
        Pair("SOF", t.Strength is { } s ? s.ToString("0") : "–", Ink, x, 312, 40);
        Pair(I18n.T("hud.track"), Unit(t.Road, "0", "°"), Ink, x, 360, 40);
        Pair(I18n.T("hud.brakeBias"), Unit(t.BrakeBias, "0.0", ""), Ink, x, 408, 40);
    }

    static string Among(string[] words, string? v) => v is null ? "–" : int.TryParse(v, out var i) && i >= 0 && i < words.Length ? words[i] : "–";

    void Weather(Telemetry t, float x)
    {
        Title(I18n.T("hud.weather"), x);
        Pair(I18n.T("hud.track"), Unit(t.Road, "0", "°"), Ink, x, 170, 50);
        Pair(I18n.T("hud.air"), Unit(t.Air, "0", "°"), Ink, x, 222, 44);
        Pair(I18n.T("hud.grip"), Among(I18n.GripWords, t.Word("grip")), Ink, x, 270, 34);
        var labels = new[] { (I18n.T("hud.rain"), "rain"), (I18n.T("hud.rain10"), "rain10"), (I18n.T("hud.rain30"), "rain30") };
        var rainWords = I18n.RainWords;
        for (int i = 0; i < 3; i++)
        {
            var v = t.Word(labels[i].Item2);
            Pair(labels[i].Item1, Among(rainWords, v), v is null or "0" ? Dim : Cold, x, 318 + i * 45, 34);
        }
    }

    void Engine(Telemetry t, float x)
    {
        Title(I18n.T("hud.engine"), x);
        Pair(I18n.T("hud.water"), Unit(t.Water, "0", "°"), Heat(t.Water, 105, 115), x, 184, 60);
        Pair(I18n.T("hud.oil"), Unit(t.Oil, "0", "°"), Heat(t.Oil, 125, 140), x, 256, 60);
        Pair("TURBO", Unit(t.Turbo, "0.0", " bar"), Ink, x, 328, 60);
        Pair(I18n.T("hud.rpm"), t.Rpm.ToString("0"), Ink, x, 400, 60);
    }

    void Road(Telemetry t, float x)
    {
        double k = mph ? 1.609344 : 1;
        Title(I18n.T("hud.trip"), x);
        float w = Say(Unit(t.Distance / 1000 / k, "0.0", ""), 92, true, Ink, x, 200);
        Say(mph ? "mi" : "km", 30, false, Dim, x + w + 12, 200);
        Say(I18n.T("hud.topSpeed"), 22, false, Dim, x, 272);
        w = Say(Unit(t.TopSpeed / k, "0", ""), 92, true, Ink, x, 356);
        Say(mph ? "mph" : "km/h", 30, false, Dim, x + w + 12, 356);
    }

    void Forces(Telemetry t, float x)
    {
        float cx = x + Col / 2, cy = 274;
        const float r = 134;
        Title(I18n.T("hud.gforce"), x);
        using var pen = new Pen(Line, 3);
        foreach (var k in new[] { 1f, .5f }) g.DrawEllipse(pen, cx - r * k, cy - r * k, 2 * r * k, 2 * r * k);
        g.DrawLine(pen, cx - r, cy, cx + r, cy);
        g.DrawLine(pen, cx, cy - r, cx, cy + r);
        double a = t.GLat ?? 0, b = t.GLong ?? 0, len = Math.Sqrt(a * a + b * b), full = len > 2 ? 2 / len : 1;
        float px = cx + (float)(a * full / 2 * r), py = cy + (float)(b * full / 2 * r);
        g.FillEllipse(Brush(accent), px - 13, py - 13, 26, 26);
        Say(len.ToString("0.0", Inv), 34, true, Ink, x + Col, 118, 1);
    }

    void Lights(Telemetry t, float x)
    {
        // BeamNG's bits, as in Live for Speed: 2 beam, 4 handbrake, 16 TC, 32 and 64 indicators, 256 oil, 1024 ABS
        int bits = (int)(t.X("lights") ?? 0);
        bool On(string k, int bit) => t.X(k) > 0 || (bits & bit) != 0;
        bool low = Low(t);
        Title(I18n.T("hud.lights"), x);
        (string, bool, Color)[] all =
        [
            ("", t.Left || On("l_left", 32), Good), ("", t.Right || On("l_right", 64), Good),
            (I18n.T("hud.beams"), On("l_beam", 2), Cold), (I18n.T("hud.handbrake"), t.Handbrake || On("l_brake", 4), Bad),
            ("ABS", t.AbsOn || On("l_abs", 1024), Warn), ("TC", t.TcOn || On("l_tc", 16), Warn),
        ];
        for (int i = 0; i < 6; i++)
        {
            var (s, on, c) = all[i];
            float bx = x + i % 2 * 161, by = 134 + i / 2 * 60;
            Box(bx, by, 151, 52, on ? c : Card, 10);
            if (i < 2)
            {
                float m = bx + 75, d = i == 0 ? -1 : 1;
                g.FillPolygon(Brush(on ? Back : Dim), [new PointF(m + 22 * d, by + 26), new PointF(m - 14 * d, by + 8), new PointF(m - 14 * d, by + 44)]);
            }
            else Say(s, 28, true, on ? Back : Dim, bx + 75, by + 36, .5f);
        }
        Pair(I18n.T("hud.fuel"), t.FuelPercent is { } p ? p.ToString("0") + " %" : Unit(t.Fuel, "0.0", " " + t.FuelUnit), low ? Bad : Ink, x, 374, 50);
        Bar(x, 394, Col, 14, (t.FuelPercent ?? 0) / 100, low ? Bad : Dim);
    }

    // ---------------------------------------------------------------- the tools

    static double Clamp(double v) => v < 0 || double.IsNaN(v) ? 0 : v > 1 ? 1 : v;
    static string Unit(double? v, string f, string unit) => v is { } x ? x.ToString(f, Inv) + unit : "–";
    static Color Heat(double? v, double warm, double hot) => v is null ? Dim : v >= hot ? Bad : v >= warm ? Warn : Ink;
    public static string Clock(TimeSpan t, int digits) => t <= TimeSpan.Zero ? "–"
        : $"{(int)t.TotalMinutes}:{t.Seconds:00}.{(digits == 1 ? (t.Milliseconds / 100).ToString() : t.Milliseconds.ToString("000"))}";

    void Title(string s, float x) => Say(s, 22, true, accent, x, 116);

    void Pair(string label, string value, Color c, float x, float y, float size)
    {
        Say(label, 22, false, Dim, x, y - 4);
        Say(value, size, true, c, x + Col, y, 1);
    }

    void Bar(float x, float y, float w, float h, double v, Color c)
    {
        Box(x, y, w, h, Off, 6);
        if (Clamp(v) * w > 1) Box(x, y, (float)Clamp(v) * w, h, c, 6);
    }

    string Fit(string s, float size, float width)
    {
        float Wide(string v) => g.MeasureString(v, Font(size, false), PointF.Empty, flat).Width;
        if (Wide(s) <= width) return s;
        while (s.Length > 1 && Wide(s + "…") > width) s = s.Substring(0, s.Length - 1);
        return s.TrimEnd() + "…";
    }

    // y is the baseline; align: 0 left, .5 middle, 1 right. Returns the width
    float Say(string s, float size, bool heavy, Color c, float x, float y, float align = 0)
    {
        if (s == "") return 0;
        var f = Font(size, heavy);
        float w = g.MeasureString(s, f, PointF.Empty, flat).Width;
        float up = size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style);
        g.DrawString(s, f, Brush(c), x - w * align, y - up, flat);
        return w;
    }

    Font Font(float size, bool heavy)
    {
        if (!fonts.TryGetValue((size, heavy), out var f))
            fonts[(size, heavy)] = f = new Font(heavy ? bold : light, size, heavy && bold.Name == "Segoe UI" ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        return f;
    }

    // Single reusable SolidBrush: zero per-frame allocations and zero GDI+ handle leak on pulsing/animated colors
    SolidBrush Brush(Color c) { brush.Color = c; return brush; }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        DisposeChase();
        foreach (var f in fonts.Values) f.Dispose();
        fonts.Clear();
        brush.Dispose();
        flat.Dispose();
        light.Dispose();
        bold.Dispose();
    }

    void Box(float x, float y, float w, float h, Color c, float r = 0)
    {
        r = Math.Min(r, Math.Min(w, h) / 2);
        if (r <= 0) { g.FillRectangle(Brush(c), x, y, w, h); return; }
        using var p = new GraphicsPath();
        p.AddArc(x, y, 2 * r, 2 * r, 180, 90);
        p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
        p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        p.CloseFigure();
        g.FillPath(Brush(c), p);
    }
}
