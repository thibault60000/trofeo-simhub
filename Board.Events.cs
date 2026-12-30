// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;

namespace TrofeoSimHub;

// What takes the screen for a moment. Gear and speed stay readable in all of them
sealed partial class Board
{
    void Events(Telemetry t, Director d, double now, Config c, int page)
    {
        if (d.PitIn > 0) Wipe(d.PitIn, () => Pits(t, d, now));
        if (d.LaunchIn > 0) Wipe(d.LaunchIn, () => Launch(t), 0);
        if (d.DuelIn > 0 && page == 0)
        {
            if (look.DuelStyle == "spotter") Wipe(d.DuelIn, () => Spotter(t, d, now, c.Views.DuelMeters), 0);
            else if (look.DuelStyle == "3d") Wipe(d.DuelIn, () => Duel(t, d, now), 0);
            else
            {
                // "aucune": keep dashboard, still draw subtle peripheral side glow when spotter fires
                double pulse = .74 + .26 * Math.Sin(now * 14);
                if (t.SpotLeft || d.Side is -1 or 2) EdgeGlow(0, true, pulse);
                if (t.SpotRight || d.Side is 1 or 2) EdgeGlow(W, false, pulse);
            }
        }
        bool fullOverlay = d.PitIn >= 1 || d.LaunchIn >= 1 || (page == 0 && d.DuelIn >= 1 && look.DuelStyle != "aucune" && (d.Focus is not null || d.Side != 0));
        if (!fullOverlay)
        {
            // Peripheral flag edge glow (Yellow / Blue) & ABS/TC tactile flashes
            if (c.Views.Flags) FlagEdges(t, now);
            if (c.Views.AidsFlash && t.Speed > 25) AidsEdges(t);
            if (d.Left is { } l) Slide(l, 0, l.In(now), true);
            if (d.Right is { } r) Slide(r, 1212, r.In(now), false);
        }
    }

    void FlagEdges(Telemetry t, double now)
    {
        Color? fc = t.Flag switch
        {
            "Yellow" => Warn,
            "Blue" => Color.FromArgb(40, 120, 255),
            "Orange" => Color.FromArgb(255, 110, 20),
            _ => null,
        };
        if (fc is not { } col) return;
        double pulse = .55 + .45 * Math.Sin(now * 9);
        ColorEdge(0, true, col, pulse, 84, 12);
        ColorEdge(W, false, col, pulse, 84, 12);
    }

    void AidsEdges(Telemetry t)
    {
        if (look.Center == "compteur")
        {
            // Round dial mode: Brake is vertical on the left (x=730), Throttle is vertical on the right (x=1166)
            if (t.AbsOn)
            {
                using var p = new Pen(Cold, 3f);
                using var rr = RoundedRect(726, 88, 30, 332, 8);
                g.DrawPath(p, rr);
                Box(722, 236, 54, 28, Cold, 6);
                Say("ABS", 20, true, Back, 749, 257, .5f);
            }
            if (t.TcOn)
            {
                using var p = new Pen(Warn, 3f);
                using var rr = RoundedRect(1162, 88, 30, 332, 8);
                g.DrawPath(p, rr);
                Box(1144, 236, 52, 28, Warn, 6);
                Say("TC", 20, true, Back, 1170, 257, .5f);
            }
            return;
        }
        if (t.AbsOn)
        {
            using var p = new Pen(Cold, 3f);
            using var rr = RoundedRect(738, 380, 446, 34, 8);
            g.DrawPath(p, rr);
            Box(928, 384, 66, 26, Cold, 6);
            Say("ABS", 20, true, Back, 961, 404, .5f);
        }
        if (t.TcOn)
        {
            using var p = new Pen(Warn, 3f);
            using var rr = RoundedRect(738, 340, 446, 34, 8);
            g.DrawPath(p, rr);
            Box(936, 344, 50, 26, Warn, 6);
            Say("TC", 20, true, Back, 961, 364, .5f);
        }
    }

    void ColorEdge(float edgeX, bool left, Color col, double pulse, float spread, float solid)
    {
        float x0 = left ? 0 : edgeX - spread;
        using var lg = new LinearGradientBrush(
            new PointF(left ? 0 : edgeX, 0),
            new PointF(left ? spread + 2 : edgeX - spread - 2, 0),
            Color.FromArgb((int)(165 * pulse), col),
            Color.FromArgb(0, col)) { WrapMode = WrapMode.TileFlipXY };
        g.FillRectangle(lg, x0, 10, spread, H - 10);
        Box(left ? 0 : W - solid, 10, solid, H - 10, ScaleColor(col, (float)pulse));
    }

    void Launch(Telemetry t)
    {
        g.FillRectangle(Brush(Back), 0, 0, W, H);
        // Top RPM bar
        double from = t.RedLine * .35, at = Clamp((t.Rpm - from) / (t.RedLine - from));
        bool inZone = t.Rpm >= t.RedLine * .55 && t.Rpm <= t.RedLine * .78;
        Box(0, 0, W, 14, Color.FromArgb(16, 20, 26));
        Box(W / 2 - (float)(at * W / 2), 0, (float)(at * W), 14, inZone ? Good : at > .85 ? Bad : Warn);

        // Left: Grid info
        Say(I18n.T("launch.title"), 32, true, accent, 56, 86);
        if (t.Position > 0)
        {
            Say("P" + t.Position, 132, true, Ink, 56, 226);
            if (t.Cars > 1) Say(I18n.T("launch.of") + t.Cars, 30, false, Dim, 58, 266);
        }
        Pair(I18n.T("hud.track"), Unit(t.Road, "0", "°"), Ink, 56, 356, 36);
        Pair(I18n.T("hud.fuel"), Unit(t.Fuel, "0.0", " " + t.FuelUnit), Ink, 56, 404, 34);

        // Center: Giant Gear + RPM target gauge
        var gear = t.Gear is "0" ? "N" : t.Gear is "-1" ? "R" : t.Gear;
        Say(gear, 240, true, inZone ? Good : Ink, 670, 268, .5f);
        Say(t.Rpm.ToString("0"), 118, true, inZone ? Good : Ink, 1080, 198, .5f);
        Say(I18n.T("launch.rpmUnit"), 26, false, Dim, 1080, 236, .5f);

        // Optimal launch RPM horizontal band (green sweet spot at 55..78% redline)
        const float gx = 800, gy = 278, gw = 560, gh = 40;
        Box(gx, gy, gw, gh, Off, 10);
        Box(gx + gw * .55f, gy, gw * .23f, gh, Color.FromArgb(30, 90, 56), 6);
        float fill = (float)Clamp(t.Rpm / t.RedLine) * gw;
        if (fill > 2) Box(gx, gy + 6, fill, gh - 12, inZone ? Good : t.Rpm > t.RedLine * .78 ? Bad : Warn, 6);
        Say(inZone ? I18n.T("launch.optimal") : t.Rpm > t.RedLine * .78 ? I18n.T("launch.tooHigh") : I18n.T("launch.revUp"), 28, true, inZone ? Good : Dim, gx + gw / 2, 364, .5f);

        // Right: 3 tall pedal bars (Clutch / Brake / Throttle)
        void PedalBar(string label, double val, Color c, float x)
        {
            Box(x, 76, 68, 286, Off, 10);
            float h = (float)Clamp(val) * 286;
            if (h > 2) Box(x, 76 + 286 - h, 68, h, c, 10);
            Say(label, 22, true, Dim, x + 34, 396, .5f);
            Say((val * 100).ToString("0") + "%", 22, true, Ink, x + 34, 62, .5f);
        }
        PedalBar(I18n.T("launch.clutch"), t.Clutch, Cold, 1510);
        PedalBar(I18n.T("launch.brake"), t.Brake, Bad, 1624);
        PedalBar(I18n.T("launch.throttle"), t.Throttle, Good, 1738);
    }

    // opens from the middle
    void Wipe(double k, Action draw, float top = 82)
    {
        var s = g.Save();
        float half = (float)(W / 2 * k);
        if (look.Center == "compteur" || look.Bar == "aucune") g.FillRectangle(Brush(Back), W / 2 - Math.Min(half, 240), 0, 2 * Math.Min(half, 240), 83); // the round dial goes higher
        g.SetClip(new RectangleF(W / 2 - half, top, 2 * half, H - top));
        g.FillRectangle(Brush(Back), 0, top, W, H - top);
        draw();
        g.Restore(s);
        if (k < 1) foreach (var x in new[] { W / 2 - half, W / 2 + half }) Box(x - 3, top, 6, H - top, accent);
    }

    static Color Mood(int m) => m switch { -1 => Bad, 1 => Good, 2 => Best, _ => Ink };

    void Slide(Card c, float x, double k, bool left)
    {
        k = k * k * (3 - 2 * k);
        var s = g.Save();
        g.SetClip(new RectangleF(x, 82, 706, H - 82));
        g.TranslateTransform((float)((left ? -1 : 1) * 706 * (1 - k)), 0);
        g.FillRectangle(Brush(Card), x, 82, 706, H - 82);
        var m = Mood(c.Mood);
        Box(left ? x + 700 : x, 82, 6, H - 82, m);
        float ix = x + 40;
        if (c.Kind == "sprint")
        {
            var p = c.Small.Split('|');
            Say(c.Title, 34, true, accent, ix, 134);
            Say(p[2], 34, true, Dim, x + 660, 134, 1);
            string[] names = ["0 – 100", "0 – 200", "400 m"], times = [c.Big, p[0], p[1]];
            for (int i = 0; i < 3; i++)
            {
                bool done = times[i] != "";
                Say(names[i], 40, false, done ? Ink : Dim, ix, 224 + i * 86);
                Say(done ? times[i] + " s" : "–", 76, true, done ? Good : Line, x + 660, 232 + i * 86, 1);
            }
        }
        else
        {
            Say(c.Title, 40, true, m, ix, 140);
            float size = 190;
            while (size > 90 && g.MeasureString(c.Big, Font(size, true), PointF.Empty, flat).Width > 620) size -= 10;
            Say(c.Big, size, true, Ink, ix, 324);
            Say(c.Small, 40, false, c.Kind is "tour" or "reglage" ? m : Dim, ix, 398);
            // which way it went, seen without reading
            if (c.Kind is "place" or "reglage")
            {
                float ax = x + 580, ay = 256, h = c.Mood > 0 ? -1 : 1;
                g.FillPolygon(Brush(m), [new PointF(ax, ay + 62 * h), new PointF(ax - 62, ay - 34 * h), new PointF(ax + 62, ay - 34 * h)]);
            }
        }
        g.Restore(s);
    }

    void Pits(Telemetry t, Director d, double now)
    {
        foreach (var x in new[] { 361f, 709, 1209, 1557 }) Box(x, 92, 2, 324, Line);
        Title(I18n.T("pits.title"), Cols[0]);
        Box(Cols[0], 132, Col, 74, t.Limiter ? Cold : Card, 12);
        Say(t.Limiter ? I18n.T("banner.limiter") : I18n.T("pits.noLimiter"), t.Limiter ? 42 : 32, true, t.Limiter ? Back : Warn, Cols[0] + Col / 2, t.Limiter ? 185 : 182, .5f);
        // Clear fuel-to-add callout box right in the pit view
        var add = t.ToFinish;
        bool needAdd = add is > 0;
        Box(Cols[0], 216, Col, 62, needAdd ? Color.FromArgb(52, 36, 12) : Card, 10);
        Say(I18n.T("pits.refuel"), 17, true, Dim, Cols[0] + 12, 238);
        string refuel = add is null ? "–" : add <= 0 ? "OK" : $"+{Math.Ceiling(add.Value):0} {t.FuelUnit}";
        Say(refuel, 36, true, add is null ? Dim : needAdd ? Warn : Good, Cols[0] + Col - 12, 266, 1);
        Pair(I18n.T("pits.duration"), Seconds(Math.Max(0, now - d.PitSince)), Ink, Cols[0], 332, 48);
        Pair(I18n.T("hud.position"), t.Position > 0 ? "P" + t.Position : "–", Ink, Cols[0], 376, 36);
        Pair(I18n.T("hud.track"), Unit(t.Road, "0", "°"), Ink, Cols[0], 412, 34);
        Fuel(t, Cols[1]);
        Middle(t);
        Tyres(t, Cols[2]);
        Brakes(t, Cols[3]);
    }
}
