// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;

namespace TrofeoSimHub;

// Dedicated iRacing proximity & spotter view (<= 20 m):
// 100% honest to iRacing's real telemetry — exact longitudinal distance along the track (ahead/behind)
// + instant high-visibility left/right/3-wide spotter wings & screen-edge glow, without faking lateral 3D positions.
sealed partial class Board
{
    void Spotter(Telemetry t, Director d, double now, double rangeMeters = 20)
    {
        g.FillRectangle(Brush(Back), 0, 0, W, H);

        bool leftOn = t.SpotLeft || d.Side is -1 or 2;
        bool rightOn = t.SpotRight || d.Side is 1 or 2;
        bool bothOn = leftOn && rightOn;
        double pulse = .74 + .26 * Math.Sin(now * 14);

        // Peripheral screen-edge crimson glow bars when side-by-side (impossible to miss without looking down)
        if (leftOn) EdgeGlow(0, true, pulse);
        if (rightOn) EdgeGlow(W, false, pulse);

        // Thin RPM shift bar across the top
        double from = t.RedLine * .45, at = Clamp((t.Rpm - from) / (t.RedLine - from));
        bool shift = Shift(t);
        Box(0, 0, W, 10, Color.FromArgb(16, 20, 26));
        if (!shift || (int)(now * 14) % 2 != 0)
            Box(W / 2 - (float)(at * W / 2), 0, (float)(at * W), 10, shift ? Cold : at > .9 ? Bad : at > .7 ? Warn : Ink);

        // Left block: Gear + Speed only
        var gear = t.Gear is "0" ? "N" : t.Gear is "-1" ? "R" : t.Gear;
        Say(gear, 224, true, shift ? Cold : Ink, 56, 248);
        Say((mph ? t.Speed / 1.609344 : t.Speed).ToString("0"), 102, true, Ink, 56, 372);
        Say(mph ? "mph" : "km/h", 26, false, Dim, 58, 408);

        // Center zone (x = 290..1310): precision longitudinal lane + left/right spotter wings
        const float cx = 800f, cy = 228f;
        const float laneW = 228f, laneTop = 28f, laneH = 394f;
        float maxRange = (float)Math.Max(20, Math.Min(50, rangeMeters));
        float halfRange = maxRange * .5f;
        float pxPerM = (laneH * .5f - 22f) / maxRange;

        // Track lane backdrop
        Box(cx - laneW / 2, laneTop, laneW, laneH, Color.FromArgb(13, 17, 23), 16);
        using (var border = RoundedRect(cx - laneW / 2, laneTop, laneW, laneH, 16))
        using (var pen = new Pen(Line, 1.5f))
            g.DrawPath(pen, border);

        // Distance grid lines (+/- maxRange, +/- halfRange, 0 m)
        using (var gridPen = new Pen(Color.FromArgb(28, 34, 44), 1.5f))
        using (var dashPen = new Pen(Color.FromArgb(44, 52, 64), 1.5f) { DashStyle = DashStyle.Dash })
        {
            foreach (float m in new[] { -maxRange, -halfRange, halfRange, maxRange })
            {
                float y = cy - m * pxPerM;
                g.DrawLine(Math.Abs(m) < maxRange - .5f ? dashPen : gridPen, cx - laneW / 2 + 12, y, cx + laneW / 2 - 12, y);
                Say($"{Math.Abs(m):0}m", 17, false, Color.FromArgb(72, 82, 96), cx + laneW / 2 - 14, y - 4, 1);
            }
            // Center 0 m reference tick
            g.DrawLine(gridPen, cx - laneW / 2 + 12, cy, cx + laneW / 2 - 12, cy);
        }

        // Left & Right Spotter Wings flanking the lane (clear outline when clear, vivid glowing chevrons when occupied)
        SpotterWing(cx - laneW / 2 - 18, cy, left: true, active: leftOn, count: Math.Max(t.SpotLeftCount, leftOn ? 1 : 0), pulse: pulse);
        SpotterWing(cx + laneW / 2 + 18, cy, left: false, active: rightOn, count: Math.Max(t.SpotRightCount, rightOn ? 1 : 0), pulse: pulse);

        // Proximity indicators for every rival within +/- (maxRange + 3 m):
        // - Games with true 2D coordinates (ACC, AC, EVO, LMU, F1): exact top-down rival car at true (Lat, Long) metres!
        // - iRacing (no lateral coords): honest full-width longitudinal bar at exact distance ahead/behind
        var closeCars = d.Cars.Values.Where(c => Math.Abs(c.Long) <= maxRange + 3).OrderByDescending(c => Math.Abs(c.Long)).ToList();
        const float pxPerLat = 13.5f; // +/- 7.5 m lateral span inside the 228 px lane
        foreach (var c in closeCars)
        {
            float clampedM = (float)Math.Max(-maxRange, Math.Min(maxRange, c.Long));
            float y = cy - clampedM * pxPerM;
            float free = (float)Math.Max(0, Math.Abs(c.Long) - 4.6);
            bool overlap = Math.Abs(c.Long) < 4.6;
            bool approaching = (c.Long < 0 && c.Closing > .5) || (c.Long > 0 && c.Closing < -.5);

            if (c.Sided && c.Exact)
            {
                double dxLat = Math.Max(0, Math.Abs(c.Lat) - 1.95), dzLong = Math.Max(0, Math.Abs(c.Long) - 4.6);
                float trueFree = (float)Math.Sqrt(dxLat * dxLat + dzLong * dzLong);
                Color col = trueFree < 2.2f ? ScaleColor(Bad, (float)pulse) : trueFree < 8f ? Warn : Color.FromArgb(135, 195, 255);
                float rx = cx + (float)Math.Max(-laneW / 2 + 24, Math.Min(laneW / 2 - 24, c.Lat * pxPerLat));
                DrawRivalCar(rx, y, col);
                string tag = trueFree < 10 ? trueFree.ToString("0.0", Inv) + "m" : trueFree.ToString("0") + "m";
                Say(tag, 18, true, col, rx + (c.Lat >= 0 ? 22 : -22), y + 6, c.Lat >= 0 ? 0f : 1f);
                continue;
            }

            // When overlapping on iRacing and spotter already lights up the exact side, don't draw a fake centered bar across the player car
            if (overlap && (leftOn || rightOn)) continue;

            Color bCol = free < 2.5f ? ScaleColor(Bad, (float)pulse) : free < 9f ? Warn : Color.FromArgb(120, 185, 255);
            float bw = laneW - 28;
            float bx = cx - bw / 2;

            Box(bx - 6, y - 15, bw + 12, 30, Color.FromArgb(46, bCol), 12);
            Box(bx, y - 7, bw, 14, bCol, 7);

            float dir = c.Long > 0 ? 1f : -1f;
            if (approaching)
            {
                float ay = y + dir * 18;
                PointF[] tri = [new(cx, ay + dir * 7), new(cx - 10, ay - dir * 3), new(cx + 10, ay - dir * 3)];
                g.FillPolygon(Brush(bCol), tri);
            }

            string lTag = (c.Long > 0 ? "+" : "-") + free.ToString("0") + " m";
            float ty = c.Long > 0 ? y - 14 : y + 30;
            Say(lTag, 22, true, bCol, cx - laneW / 2 + 16, Math.Max(laneTop + 26, Math.Min(laneTop + laneH - 8, ty)));
        }

        // Player car top-down sleek GT silhouette at center (0 m)
        DrawOwnCar(cx, cy, accent, leftOn || rightOn ? Bad : Ink, t.Brake > .05);

        // Compact heading-up 2-corners mini-map between the spotter and the right-side alert
        bool hasMap = (overrideCircuit ?? trackMap.Update(t)) is not null;
        if (hasMap) MiniMap(t, 1344, 64, 248, 344, now);

        // Far-right concise alert block (leaves room for the right peripheral glow bar)
        var f = d.Focus;
        float rightX = 1866;
        if (f is null)
        {
            if (bothOn) Say(I18n.T("spot.threeWide"), 36, true, Bad, rightX, 242, 1);
            else if (leftOn || rightOn) Say(d.DuelTitle, 38, true, Bad, rightX, 242, 1);
            else Say(I18n.T("spot.clear"), 30, true, Good, rightX, 242, 1);
            return;
        }

        var mCol = bothOn || leftOn || rightOn ? Bad : Mood(d.DuelMood);
        bool beside = Math.Abs(f.Long) < 4.6 || leftOn || rightOn;
        float distFree = (float)Math.Max(0, Math.Abs(f.Long) - 4.6);
        var hot = beside || distFree < 3 ? Bad : distFree < 10 ? Warn : Ink;

        Say(d.DuelTitle, 32, true, d.DuelMood == 0 && !beside ? Ink : mCol, rightX, 148, 1);
        if (beside && (leftOn || rightOn))
            Say(I18n.T("spot.beside"), 66, true, Bad, rightX, 268, 1);
        else
        {
            Say("m", 34, false, Dim, rightX, 278, 1);
            Say(distFree.ToString("0"), 116, true, hot, rightX - 42, 278, 1);
        }

        // Relative closing speed (km/h) — tells you instantly if they are diving on you or dropping back
        double relKmh = (f.Long < 0 ? f.Closing : -f.Closing) * 3.6 / (mph ? 1.609344 : 1);
        if (Math.Abs(relKmh) >= 2 && !beside)
        {
            string sign = relKmh > 0 ? "+" : "-";
            Color rc = relKmh > 3 ? Warn : relKmh < -3 ? Good : Dim;
            Say($"{sign}{Math.Abs(relKmh):0} {(mph ? "mph" : "km/h")}", 28, true, rc, rightX, 340, 1);
        }
    }

    void EdgeGlow(float edgeX, bool left, double pulse)
    {
        float x0 = left ? 0 : edgeX - 110;
        using var lg = new LinearGradientBrush(
            new PointF(left ? 0 : edgeX, 0),
            new PointF(left ? 112 : edgeX - 112, 0),
            Color.FromArgb((int)(210 * pulse), Bad),
            Color.FromArgb(0, Bad)) { WrapMode = WrapMode.TileFlipXY };
        g.FillRectangle(lg, x0, 10, 110, H - 10);
        Box(left ? 0 : W - 18, 10, 18, H - 10, ScaleColor(Bad, (float)pulse));
    }

    void SpotterWing(float innerX, float cy, bool left, bool active, int count, double pulse)
    {
        float dir = left ? -1f : 1f;
        // 3 progressive curved chevron bars radiating outward from our car
        for (int i = 0; i < 3; i++)
        {
            float off = 18 + i * 44;
            float h = 156 + i * 38;
            float bx = innerX + dir * off;
            float xBack = bx + dir * 24;
            PointF[] chev =
            [
                new(bx, cy - h / 2),
                new(xBack, cy - h / 2 + 24),
                new(xBack + dir * 18, cy),
                new(xBack, cy + h / 2 - 24),
                new(bx, cy + h / 2),
                new(bx + dir * 18, cy),
            ];
            if (active)
            {
                Color c = ScaleColor(Bad, (float)(pulse * (1.0 - i * .12)));
                g.FillPolygon(Brush(c), chev);
            }
            else
            {
                g.FillPolygon(Brush(Color.FromArgb(16, 20, 27)), chev);
                using var p = new Pen(Color.FromArgb(30, 36, 46), 1.5f);
                g.DrawPolygon(p, chev);
            }
        }

        if (active)
        {
            string lbl = count >= 2 ? (left ? I18n.T("spot.left2") : I18n.T("spot.right2")) : (left ? I18n.T("spot.left") : I18n.T("spot.right"));
            float lx = innerX + dir * 168;
            Say(lbl, 34, true, ScaleColor(Bad, (float)pulse), lx, cy + 12, left ? 1f : 0f);
        }
    }

    void DrawOwnCar(float cx, float cy, Color bodyAccent, Color outlineCol, bool braking)
    {
        const float cw = 54, ch = 112;
        float x0 = cx - cw / 2, y0 = cy - ch / 2;

        // Soft glow behind our car
        using (var halo = new SolidBrush(Color.FromArgb(40, bodyAccent)))
            g.FillEllipse(halo, cx - 44, cy - 68, 88, 136);

        // Car body
        Box(x0, y0, cw, ch, Color.FromArgb(36, 44, 58), 16);
        using (var path = RoundedRect(x0, y0, cw, ch, 16))
        using (var pen = new Pen(outlineCol, 2.5f))
            g.DrawPath(pen, path);

        // Windshield & cabin
        Box(x0 + 8, y0 + 26, cw - 16, 46, Color.FromArgb(15, 20, 28), 8);
        // Nose headlights
        Box(x0 + 7, y0 + 3, 12, 5, Ink, 2);
        Box(x0 + cw - 19, y0 + 3, 12, 5, Ink, 2);
        // Rear brake light bar
        Box(x0 + 8, y0 + ch - 8, cw - 16, 5, braking ? Bad : Color.FromArgb(160, 40, 40), 2);
    }

    void DrawRivalCar(float cx, float cy, Color col)
    {
        const float cw = 32, ch = 64;
        float x0 = cx - cw / 2, y0 = cy - ch / 2;
        using (var halo = new SolidBrush(Color.FromArgb(55, col)))
            g.FillEllipse(halo, cx - 26, cy - 40, 52, 80);
        Box(x0, y0, cw, ch, Color.FromArgb(30, 36, 46), 10);
        using var path = RoundedRect(x0, y0, cw, ch, 10);
        using var pen = new Pen(col, 2.5f);
        g.DrawPath(pen, path);
        Box(x0 + 5, y0 + 16, cw - 10, 26, Color.FromArgb(14, 18, 24), 5);
    }

    static Color ScaleColor(Color c, float k) => Color.FromArgb(c.A,
        Math.Min(255, (int)(c.R * k)),
        Math.Min(255, (int)(c.G * k)),
        Math.Min(255, (int)(c.B * k)));
}
