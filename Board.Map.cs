// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;

namespace TrofeoSimHub;

// Heading-up upcoming track map: always faces straight up in the direction of travel,
// dynamically framing the next 2 corners so circuits are intuitive to learn.
sealed partial class Board
{
    readonly TrackMapStore trackMap = new();
    TrackCircuit? overrideCircuit;
    string mapCircuitName = "";
    float mapLastW, mapLastH;
    double mapAt = -1, lastPct = -1, lastPctAt = -1;
    double mapLook = 360, mapScale = .65, mapCenterLat = 0, mapCarOffset = 185;

    public void SetOverrideCircuit(TrackCircuit? c) => overrideCircuit = c;

    // Full dashboard column block (312 x 324)
    void Map(Telemetry t, float x, double now)
    {
        var circuit = overrideCircuit ?? trackMap.Update(t);
        Title(I18n.T("map.title"), x);

        if (circuit is null)
        {
            Box(x, 134, Col, 282, Card, 12);
            if (trackMap.IsRecording)
            {
                int pct = trackMap.RecordProgress;
                Say(I18n.T("map.learning"), 24, true, accent, x + Col / 2, 232, .5f);
                Say(pct + " %", 64, true, Ink, x + Col / 2, 304, .5f);
                Bar(x + 36, 326, Col - 72, 12, pct / 100.0, accent);
                Say(I18n.T("map.lap1Hint"), 22, false, Dim, x + Col / 2, 376, .5f);
            }
            else
            {
                Say(I18n.T("map.waiting"), 26, true, Dim, x + Col / 2, 266, .5f);
                Say(I18n.T("map.waitLine1"), 22, false, Dim, x + Col / 2, 314, .5f);
                Say(I18n.T("map.waitLine2"), 22, false, Dim, x + Col / 2, 344, .5f);
            }
            return;
        }

        trackMap.LearnGears(t, circuit);
        var (c1, d1, c2, d2) = RenderTrackBox(t, circuit, x, 176, Col, 240, now, compact: false);
        bool brakeNow = BrakingAlert(t, c1, d1);

        if (brakeNow)
        {
            double pulse = .65 + .35 * Math.Sin(now * 18);
            Say(I18n.T("map.brake"), 30, true, ScaleColor(Bad, (float)pulse), x + Col, 118, 1);
            using var bp = new Pen(ScaleColor(Bad, (float)pulse), 3f);
            using var br = RoundedRect(x + 1, 177, Col - 2, 238, 12);
            g.DrawPath(bp, br);
        }
        else if (c1 is { } next)
        {
            var cCol = d1 < 120 ? SeverityColor(next.Severity) : Ink;
            string head = d1 <= 6 ? I18n.T("map.corner") : $"{Round5(d1)} m";
            Say(head, 30, true, cCol, x + Col, 118, 1);
        }

        int g1 = c1 is { } f1 ? trackMap.CornerGear(circuit, f1) : 0;
        int g2 = c2 is { } f2 ? trackMap.CornerGear(circuit, f2) : 0;
        CornerPill(c1, d1, g1, x, 128, true, brakeNow);
        CornerPill(c2, d2, g2, x + 161, 128, false, false);
    }

    // Compact heading-up mini-map kept visible during the full-screen 3D / Spotter view
    void MiniMap(Telemetry t, float x, float y, float w, float h, double now)
    {
        var circuit = overrideCircuit ?? trackMap.Update(t);
        if (circuit is null) return;

        trackMap.LearnGears(t, circuit);
        const float headerH = 34, gap = 6;
        float vpY = y + headerH + gap, vpH = h - headerH - gap;
        var (c1, d1, c2, _) = RenderTrackBox(t, circuit, x, vpY, w, vpH, now, compact: true);
        bool brakeNow = BrakingAlert(t, c1, d1);

        if (brakeNow)
        {
            double pulse = .65 + .35 * Math.Sin(now * 18);
            using var bp = new Pen(ScaleColor(Bad, (float)pulse), 2.5f);
            using var br = RoundedRect(x + 1, vpY + 1, w - 2, vpH - 2, 12);
            g.DrawPath(bp, br);
        }

        // Compact next-2-turns bar directly above the mini-map (with auto-learned corner gear badge)
        Box(x, y, w, headerH, brakeNow ? Color.FromArgb(62, 18, 20) : Color.FromArgb(22, 27, 35), 8);
        if (c1 is { } first)
        {
            var col1 = brakeNow ? Bad : SeverityColor(first.Severity);
            Box(x, y, 5, headerH, col1, 3);
            DrawTurnIcon(x + 20, y + headerH / 2, first.Right, first.Severity, col1);
            Say(first.Right ? I18n.T("map.right") : I18n.T("map.left"), 21, true, Ink, x + 36, y + 24);
            string dTxt = brakeNow ? I18n.T("map.brake") : d1 <= 6 ? I18n.T("map.inside") : $"{Round5(d1)}m";
            Say(dTxt, 20, true, brakeNow ? Bad : d1 < 110 ? col1 : Ink, x + 56, y + 24);
            int g1 = trackMap.CornerGear(circuit, first);
            if (g1 > 0 && !brakeNow)
            {
                Box(x + 126, y + 6, 24, 22, Color.FromArgb(34, 42, 54), 5);
                Say(g1.ToString(), 18, true, accent, x + 138, y + 23, .5f);
            }
        }
        if (c2 is { } second)
        {
            var col2 = Color.FromArgb(190, SeverityColor(second.Severity));
            Say("›", 20, false, Dim, x + w - 82, y + 23);
            DrawTurnIcon(x + w - 58, y + headerH / 2, second.Right, second.Severity, col2);
            Say(second.Right ? I18n.T("map.right") : I18n.T("map.left"), 19, true, Dim, x + w - 40, y + 24);
            int g2 = trackMap.CornerGear(circuit, second);
            if (g2 > 0) Say(g2.ToString(), 18, true, Dim, x + w - 16, y + 24, .5f);
        }
    }

    static bool BrakingAlert(Telemetry t, CornerInfo? c1, float d1)
    {
        if (c1 is not { } ci || ci.Severity < 2 || d1 is < 8 or > 220 || t.Speed < 75 || t.Brake >= .15 || t.InPit) return false;
        double vNow = t.Speed / 3.6;
        double vCorner = Math.Sqrt(13.5 / Math.Max(.006, ci.MaxCurv));
        if (vNow <= vCorner + 5) return false;
        double dBrake = (vNow * vNow - vCorner * vCorner) / (2 * 11.5);
        return dBrake > 15 && d1 <= dBrake + 26;
    }

    (CornerInfo? C1, float D1, CornerInfo? C2, float D2) RenderTrackBox(
        Telemetry t, TrackCircuit circuit, float x, float vpY, float vpW, float vpH, double now, bool compact)
    {
        bool reset = mapAt < 0 || now - mapAt > .5 || now < mapAt || mapCircuitName != circuit.Name
            || Math.Abs(vpW - mapLastW) > 1 || Math.Abs(vpH - mapLastH) > 1;
        double dt = reset ? -1 : now - mapAt;
        mapAt = now;
        mapLastW = vpW; mapLastH = vpH;
        if (mapCircuitName != circuit.Name || reset) { lastPct = t.TrackPercent; lastPctAt = now; }
        else if (Math.Abs(t.TrackPercent - lastPct) > 1e-7) { lastPct = t.TrackPercent; lastPctAt = now; }
        mapCircuitName = circuit.Name;

        // Dead-reckon smoothly between full GetGameData updates on large grids
        float s0 = circuit.ArcFromPercent(t.TrackPercent);
        if (dt >= 0 && t.Speed > 5 && !t.InPit)
            s0 = circuit.WrapS(s0 + (float)(t.Speed / 3.6 * Math.Min(.35, Math.Max(0, now - lastPctAt))));
        var (c1, d1, c2, d2, targetLook) = circuit.NextTwoCorners(s0);

        float vpCx = x + vpW / 2;
        Box(x, vpY, vpW, vpH, Card, 12);
        using (var border = RoundedRect(x + .5f, vpY + .5f, vpW - 1, vpH - 1, 12))
        using (var pen = new Pen(Line, 1.5f))
            g.DrawPath(pen, border);

        if (dt < 0) mapLook = targetLook;
        else mapLook += (targetLook - mapLook) * (1 - Math.Exp(-dt / .35));
        float lookAhead = (float)mapLook;
        const float behind = 40f;

        // Player position & slightly anticipated track tangent (smooth heading-up)
        var p0 = circuit.SampleAtS(s0);
        var pLead = circuit.SampleAtS(s0 + 12f);
        float tx = p0.Tx * .65f + pLead.Tx * .35f;
        float tz = p0.Tz * .65f + pLead.Tz * .35f;
        float tl = Math.Max(1e-5f, (float)Math.Sqrt(tx * tx + tz * tz));
        tx /= tl; tz /= tl;

        const float ds = 4f;
        int count = (int)Math.Ceiling((behind + lookAhead) / ds) + 1;
        var lats = new float[count];
        var fwds = new float[count];
        var curvs = new float[count];
        var dists = new float[count];

        float minLat = -18f, maxLat = 18f, minFwd = -20f, maxFwd = 120f;
        for (int i = 0; i < count; i++)
        {
            float d = -behind + i * ds;
            if (d > lookAhead) d = lookAhead;
            var pt = circuit.SampleAtS(s0 + d);
            float dx = pt.X - p0.X, dz = pt.Z - p0.Z;
            float fwd = dx * tx + dz * tz;
            float lat = -dx * tz + dz * tx;
            lats[i] = lat; fwds[i] = fwd; curvs[i] = pt.Curv; dists[i] = d;
            if (d >= -16f)
            {
                if (lat < minLat) minLat = lat;
                if (lat > maxLat) maxLat = lat;
                if (fwd < minFwd) minFwd = fwd;
                if (fwd > maxFwd) maxFwd = fwd;
            }
        }

        float padX = compact ? 34f : 44f, padY = compact ? 28f : 36f;
        float spanLat = Math.Max(40f, maxLat - minLat);
        float spanFwd = Math.Max(90f, maxFwd - minFwd);
        float scaleX = (vpW - padX) / spanLat;
        float scaleY = (vpH - padY) / spanFwd;
        double targetScale = Math.Max(.22, Math.Min(1.35, Math.Min(scaleX, scaleY)));
        double targetCenterLat = (minLat + maxLat) * .5;
        double usedH = (maxFwd - minFwd) * targetScale;
        double extraY = Math.Max(0, (vpH - padY) - usedH);
        double targetCarOff = padY * .5 + extraY * .55 + maxFwd * targetScale;
        targetCarOff = Math.Max(vpH * .48, Math.Min(vpH - (compact ? 22 : 26), targetCarOff));

        if (dt < 0) { mapScale = targetScale; mapCenterLat = targetCenterLat; mapCarOffset = targetCarOff; }
        else
        {
            double k = 1 - Math.Exp(-dt / .28);
            mapScale += (targetScale - mapScale) * k;
            mapCenterLat += (targetCenterLat - mapCenterLat) * k;
            mapCarOffset += (targetCarOff - mapCarOffset) * k;
        }

        float sc = (float)mapScale, cLat = (float)mapCenterLat, carY = vpY + (float)mapCarOffset;
        PointF ToScreen(float lat, float fwd) => new(vpCx + (lat - cLat) * sc, carY - fwd * sc);

        var saved = g.Save();
        using var clipPath = RoundedRect(x + 2, vpY + 2, vpW - 4, vpH - 4, 10);
        g.SetClip(clipPath);

        var carPt = ToScreen(0, 0);

        // Subtle radar range rings around the car (100 m, 200 m, 350 m)
        using (var ringPen = new Pen(Color.FromArgb(24, 30, 40), 1.2f))
        {
            foreach (float rMeters in new[] { 100f, 200f, 350f })
            {
                float rPx = rMeters * sc;
                if (rPx is > 22 and < 360)
                    g.DrawEllipse(ringPen, carPt.X - rPx, carPt.Y - rPx, 2 * rPx, 2 * rPx);
            }
            g.DrawLine(ringPen, carPt.X, vpY, carPt.X, carPt.Y);
        }

        var screenPts = new PointF[count];
        for (int i = 0; i < count; i++) screenPts[i] = ToScreen(lats[i], fwds[i]);

        int zeroIdx = Math.Min(count - 1, Math.Max(0, (int)Math.Round(behind / ds)));
        float roadW = compact ? 8.5f : 10.5f;

        if (zeroIdx >= 1)
        {
            var pastPts = new PointF[zeroIdx + 1];
            Array.Copy(screenPts, 0, pastPts, 0, zeroIdx + 1);
            using var pastPen = new Pen(Color.FromArgb(54, 62, 74), compact ? 6f : 7f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(pastPen, pastPts);
        }

        if (count - zeroIdx >= 2)
        {
            var aheadPts = new PointF[count - zeroIdx];
            Array.Copy(screenPts, zeroIdx, aheadPts, 0, count - zeroIdx);
            using var casing = new Pen(Color.FromArgb(10, 13, 18), roadW + 5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(casing, aheadPts);

            for (int i = zeroIdx; i < count - 1; i++)
            {
                float maxK = Math.Abs(curvs[i]);
                for (int j = 1; j <= 6 && i + j < count; j++)
                    maxK = Math.Max(maxK, Math.Abs(curvs[i + j]) * (1f - j * .06f));

                Color segCol = RibbonColor(maxK);
                float remain = lookAhead - dists[i];
                int alpha = remain < 36f ? (int)Math.Max(25, Math.Min(255, remain / 36f * 255)) : 255;
                using var segPen = new Pen(Color.FromArgb(alpha, segCol), roadW) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(segPen, screenPts[i], screenPts[i + 1]);
            }
        }

        // Start / finish line mark
        float sfDist = circuit.AheadDist(s0, 0);
        if (sfDist > 4 && sfDist < lookAhead - 12)
        {
            var sf = circuit.SampleAtS(0);
            float dx = sf.X - p0.X, dz = sf.Z - p0.Z;
            var sfScr = ToScreen(-dx * tz + dz * tx, dx * tx + dz * tz);
            float stFwd = sf.Tx * tx + sf.Tz * tz;
            float stLat = -sf.Tx * tz + sf.Tz * tx;
            float nx = stFwd, ny = stLat;
            float nl = Math.Max(1e-4f, (float)Math.Sqrt(nx * nx + ny * ny));
            float tick = compact ? 8f : 10f;
            nx = nx / nl * tick; ny = ny / nl * tick;
            using var sfPen = new Pen(Ink, 2.5f);
            g.DrawLine(sfPen, sfScr.X - nx, sfScr.Y - ny, sfScr.X + nx, sfScr.Y + ny);
        }

        // Apex highlight dots
        void DrawApex(CornerInfo? c, bool primary)
        {
            if (c is not { } ci) return;
            float apexD = circuit.AheadDist(s0, ci.ApexS);
            if (apexD < 8 || apexD > lookAhead - 10) return;
            var ap = circuit.SampleAtS(ci.ApexS);
            float dx = ap.X - p0.X, dz = ap.Z - p0.Z;
            var sp = ToScreen(-dx * tz + dz * tx, dx * tx + dz * tz);
            var col = SeverityColor(ci.Severity);
            float r = (compact ? .85f : 1f) * (primary ? 6.5f : 5f);
            g.FillEllipse(Brush(Back), sp.X - r - 2, sp.Y - r - 2, (r + 2) * 2, (r + 2) * 2);
            g.FillEllipse(Brush(col), sp.X - r, sp.Y - r, r * 2, r * 2);
        }
        DrawApex(c2, false);
        DrawApex(c1, true);

        // Nearby opponents on the track slice
        foreach (var opp in t.Near)
        {
            if (opp.Pit || opp.TrackPercent is not { } op) continue;
            float os = circuit.ArcFromPercent(op);
            float fd = circuit.AheadDist(s0, os);
            float rel = fd <= circuit.Length * .5f ? fd : fd - circuit.Length;
            if (rel < -behind + 6 || rel > lookAhead - 8) continue;
            var opt = circuit.SampleAtS(os);
            float dx = opt.X - p0.X, dz = opt.Z - p0.Z;
            var sp = ToScreen(-dx * tz + dz * tx, dx * tx + dz * tz);
            Color oc = Math.Abs(rel) < 28 ? Warn : Color.FromArgb(210, 220, 232);
            g.FillEllipse(Brush(Back), sp.X - 5.5f, sp.Y - 5.5f, 11, 11);
            g.FillEllipse(Brush(oc), sp.X - 3.8f, sp.Y - 3.8f, 7.6f, 7.6f);
        }

        // Player car chevron (always pointing straight UP)
        float cs = compact ? .85f : 1f;
        using (var halo = new SolidBrush(Color.FromArgb(65, accent)))
            g.FillEllipse(halo, carPt.X - 15 * cs, carPt.Y - 15 * cs, 30 * cs, 30 * cs);
        PointF[] arrow =
        [
            new(carPt.X, carPt.Y - 12 * cs),
            new(carPt.X + 9.5f * cs, carPt.Y + 9 * cs),
            new(carPt.X, carPt.Y + 4.5f * cs),
            new(carPt.X - 9.5f * cs, carPt.Y + 9 * cs),
        ];
        g.FillPolygon(Brush(accent), arrow);
        using (var outline = new Pen(Ink, 2f) { LineJoin = LineJoin.Round })
            g.DrawPolygon(outline, arrow);

        // Subtle sector & circuit watermark inside the bottom-left of the full map viewport
        if (!compact)
        {
            string tag = (t.Sector > 0 ? $"S{t.Sector} · " : "") + (t.Track is { Length: > 0 } ? t.Track : circuit.Name);
            Say(Fit(tag, 16, vpW - 22), 16, false, Color.FromArgb(108, 120, 138), x + 10, vpY + vpH - 8);
        }

        g.Restore(saved);
        return (c1, d1, c2, d2);
    }

    void CornerPill(CornerInfo? c, float dist, int gear, float bx, float by, bool primary, bool brakeNow)
    {
        const float w = 151, h = 40;
        Box(bx, by, w, h, brakeNow ? Color.FromArgb(62, 18, 20) : primary ? Color.FromArgb(24, 30, 39) : Card, 8);
        if (c is not { } ci)
        {
            Say("–", 22, false, Line, bx + w / 2, by + 28, .5f);
            return;
        }
        var col = brakeNow ? Bad : SeverityColor(ci.Severity);
        Box(bx, by, 6, h, primary ? col : Color.FromArgb(145, col), 3);
        DrawTurnIcon(bx + 23, by + h / 2, ci.Right, ci.Severity, primary ? col : Color.FromArgb(190, col));
        string dir = ci.Right ? I18n.T("map.right") : I18n.T("map.left");
        string dTxt = dist <= 6 ? I18n.T("map.inside") : $"{Round5(dist)}m";
        Say(dir, 22, true, primary ? Ink : Dim, bx + 40, by + 28);
        if (gear > 0)
        {
            Say(dTxt, 20, true, primary ? (dist < 110 || brakeNow ? col : Ink) : Dim, bx + w - 34, by + 27, 1);
            Box(bx + w - 28, by + 8, 22, 24, primary ? Color.FromArgb(36, 46, 62) : Color.FromArgb(24, 29, 37), 5);
            Say(gear.ToString(), 19, true, primary ? accent : Dim, bx + w - 17, by + 26, .5f);
        }
        else
        {
            Say(dTxt, 22, true, primary ? (dist < 110 || brakeNow ? col : Ink) : Dim, bx + w - 10, by + 28, 1);
        }
    }

    void DrawTurnIcon(float cx, float cy, bool right, int severity, Color col)
    {
        float d = right ? 1f : -1f;
        using var pen = new Pen(col, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        PointF[] shaft;
        PointF tip, h1, h2;
        if (severity >= 3) // tight hairpin
        {
            shaft = [new(cx - 5 * d, cy + 10), new(cx - 5 * d, cy - 5), new(cx, cy - 10), new(cx + 6 * d, cy - 5), new(cx + 6 * d, cy + 5)];
            tip = new(cx + 6 * d, cy + 8);
            h1 = new(cx + 1.5f * d, cy + 3);
            h2 = new(cx + 10.5f * d, cy + 3);
        }
        else if (severity == 2) // 90 deg medium corner
        {
            shaft = [new(cx - 4 * d, cy + 10), new(cx - 4 * d, cy - 3), new(cx + 6 * d, cy - 3)];
            tip = new(cx + 9 * d, cy - 3);
            h1 = new(cx + 4 * d, cy - 8);
            h2 = new(cx + 4 * d, cy + 2);
        }
        else // fast sweeper
        {
            shaft = [new(cx - 4 * d, cy + 10), new(cx - 2 * d, cy), new(cx + 5 * d, cy - 8)];
            tip = new(cx + 7 * d, cy - 10);
            h1 = new(cx + 1 * d, cy - 9);
            h2 = new(cx + 7 * d, cy - 4);
        }
        g.DrawLines(pen, shaft);
        g.FillPolygon(Brush(col), [tip, h1, h2]);
    }

    static Color SeverityColor(int sev) => sev >= 3 ? Bad : sev == 2 ? Warn : Cold;

    static Color RibbonColor(float absCurv)
    {
        if (absCurv < 0.006f) return Color.FromArgb(192, 202, 216);
        if (absCurv < 0.014f)
        {
            float f = (absCurv - 0.006f) / 0.008f;
            return BlendColor(Color.FromArgb(192, 202, 216), Warn, f);
        }
        float f2 = Math.Min(1f, (absCurv - 0.014f) / 0.011f);
        return BlendColor(Warn, Bad, f2);
    }

    static Color BlendColor(Color a, Color b, float t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    static int Round5(float m) => Math.Max(5, (int)Math.Round(m / 5f) * 5);

    static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        r = Math.Min(r, Math.Min(w, h) / 2);
        var p = new GraphicsPath();
        p.AddArc(x, y, 2 * r, 2 * r, 180, 90);
        p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
        p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        p.CloseFigure();
        return p;
    }
}
