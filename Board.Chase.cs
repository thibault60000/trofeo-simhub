// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;
using System.Numerics;
using SharpDX;
using Color = System.Drawing.Color;

namespace TrofeoSimHub;

// The cars around ours, in one 3D picture: where they are, and how much room is left.
// Our gear and speed on the left, the one that matters on the right
sealed partial class Board
{
    Scene? scene;
    Task<Scene>? making;
    Bitmap? view;
    readonly List<Body> bodies = [];
    readonly List<Threat> threats = [];
    double viewAt = -1;
    Spring camBack = new(13.5), camHigh = new(7.6), camX = new(0), zoomed = new(900), lift = new(0), brake = new(0);

    // follows without a jolt, and without going past
    struct Spring(double v)
    {
        public double V = v, Speed;
        public void To(double aim, double time, double dt)
        {
            double w = 2 / time, x = w * dt, e = 1 / (1 + x + .48 * x * x + .235 * x * x * x), d = V - aim, k = (Speed + w * d) * dt;
            Speed = (Speed - w * k) * e; V = aim + (d + k) * e;
        }
    }

    // made aside when a game starts: takes a second, and the panel must not freeze
    public void Prepare(string card) => making ??= Task.Run(() => new Scene(card));
    public string SceneCard => scene?.Card ?? "";
    public void WaitScene() { try { making?.Wait(); } catch (AggregateException) { } }

    void DisposeChase()
    {
        if (making is { IsCompleted: true, Status: TaskStatus.RanToCompletion } && scene is null)
            try { making.Result.Dispose(); } catch (Exception) { }
        scene?.Dispose();
        scene = null;
        making = null;
        view?.Dispose();
        view = null;
    }

    static Vector3 Linear(int r, int g, int b) => new((float)Math.Pow(r / 255.0, 2.2), (float)Math.Pow(g / 255.0, 2.2), (float)Math.Pow(b / 255.0, 2.2));
    // plain shells: ours light, the others darker. A colour on the lines is a warning, never a livery
    static readonly Vector3 Pale = Linear(128, 134, 143), Grey = Linear(66, 71, 80), Bright = new(.95f, 1.02f, 1.15f), Faint = new(.30f, .34f, .40f);

    // free room between the two bodies, and which way it is
    static Threat Room(Around c)
    {
        double dx = Math.Max(0, Math.Abs(c.Lat) - 1.95), dz = Math.Max(0, Math.Abs(c.Long) - 4.6), free = Math.Sqrt(dx * dx + dz * dz);
        double x = c.Sided ? Math.Abs(c.Long) < 4.6 && Math.Abs(c.Lat) > 1 ? Math.Sign(c.Lat) : c.Lat * .55 : 0, z = Math.Abs(c.Long) < 4.6 && x != 0 ? 0 : c.Long;
        double l = Math.Max(.01, Math.Sqrt(x * x + z * z));
        return new() { X = (float)(x / l), Z = (float)(z / l), Free = (float)free, Sided = c.Sided };
    }

    void Duel(Telemetry t, Director d, double now)
    {
        if (scene is null)
        {
            Prepare("");
            if (making!.Status == TaskStatus.RanToCompletion) scene = making.Result;
        }
        view ??= new Bitmap(Scene.W, Scene.H, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
        double dt = viewAt < 0 || now - viewAt > .5 ? 1 : Math.Max(0, now - viewAt);
        viewAt = now;

        // check whether a heading-up track map is available for this game/track
        bool hasMap = (overrideCircuit ?? trackMap.Update(t)) is not null;
        float sceneCx = hasMap ? 810f : Scene.W / 2f;

        // the camera: steps back for a car behind, tilts/frames forward for a car ahead
        var f = d.Focus;
        var near = d.Cars.Values.Where(c => Math.Abs(c.Long) < 60).OrderBy(c => Math.Abs(c.Long)).Take(7).ToList();
        double back = near.Where(c => c.Long is < -3 and > -16).Select(c => -c.Long).DefaultIfEmpty(3).Min();
        double wide = Clamp((back - 3) / 9);
        bool hasFront = wide < .25 && near.Any(c => c.Long is > 4.5 and < 45);
        double front = hasFront ? Clamp((near.Where(c => c.Long is > 4.5 and < 45).Min(c => c.Long) - 4.5) / 10) : 0;
        camBack.To(12.4 + 7.6 * wide + 1.4 * front, .55, dt);
        camHigh.To(6.6 + 6 * wide - 1.7 * front, .55, dt);
        zoomed.To(980 - 270 * wide - 170 * front, .55, dt);
        lift.To(-14 - 108 * wide + 78 * front, .55, dt);
        double lean = near.Where(c => Math.Abs(c.Long) < 9).Select(c => c.Lat * (1 - Math.Abs(c.Long) / 9)).DefaultIfEmpty(0).Average();
        camX.To(-lean * .55, .8, dt);
        brake.To(t.Brake > .04 ? .35 + .65 * Clamp(t.Brake) : 0, .09, dt);
        var eye = new Camera { X = (float)camX.V, Y = (float)camHigh.V, Z = -(float)camBack.V, Zoom = (float)zoomed.V, Cx = sceneCx - (float)(camX.V * -30), Cy = 236 + (float)lift.V };
        eye.Down = (float)Math.Atan2(camHigh.V - .5, camBack.V);

        bodies.Clear(); threats.Clear();
        bodies.Add(new() { Own = true, Paint = Pale, Lines = Bright, Brake = (float)brake.V, Pitch = (float)(brake.V * -.012) });
        foreach (var c in near)
        {
            float free = Room(c).Free, warn = (float)Clamp((12 - free) / 6), close = (float)Clamp((3.8 - free) / 2.2);
            var lines = Vector3.Lerp(Faint, Vector3.Lerp(new(1.5f, .62f, .10f), new(1.8f, .12f, .07f), close), warn);
            double yaw = Math.Max(-.12, Math.Min(.12, c.LatSpeed / Math.Max(12, t.Speed / 3.6 + c.Closing) * 1.4));
            bodies.Add(new() { X = (float)c.Lat, Z = (float)c.Long, Yaw = (float)yaw, Roll = (float)Math.Max(-.03, Math.Min(.03, c.LatSpeed * .008)), Steer = (float)(yaw * .8), Paint = Grey, Lines = lines });
        }
        threats.AddRange(near.Where(c => Math.Abs(c.Long) < 22 || c == f).Select(Room).Where(r => r.Free < 14).OrderBy(r => r.Free).Take(4));

        g.FillRectangle(Brush(Back), 0, 0, W, H);
        if (scene is not null)
            try { scene.Draw(view, eye, bodies, threats, now, d.Roll, t.Speed / 3.6, hasMap ? 1335f : 1620f); g.DrawImage(view, 0, 0, W, H); }
            catch (SharpDXException) { scene.Dispose(); scene = null; making = null; } // the driver was updated or restarted

        // a thin rev line: the picture takes the height
        double from = t.RedLine * .45, at = Clamp((t.Rpm - from) / (t.RedLine - from));
        bool shift = Shift(t);
        Box(0, 0, W, 10, Color.FromArgb(16, 20, 26));
        if (!shift || (int)(now * 14) % 2 != 0) Box(W / 2 - (float)(at * W / 2), 0, (float)(at * W), 10, shift ? Cold : at > .9 ? Bad : at > .7 ? Warn : Ink);

        // clean minimalist HUD: only gear and speed on the left
        var gear = t.Gear is "0" ? "N" : t.Gear is "-1" ? "R" : t.Gear;
        Say(gear, 224, true, shift ? Cold : Ink, 56, 248);
        Say((mph ? t.Speed / 1.609344 : t.Speed).ToString("0"), 102, true, Ink, 56, 372);
        Say(mph ? "mph" : "km/h", 26, false, Dim, 58, 408);

        // discreet distance tag on nearby cars ahead and behind
        foreach (var c in near.Where(c => c.Long < -6 || c.Long > 6 && (c == f || c.Long < 40))) Mark(eye, c, c == f, hasMap);

        // compact heading-up 2-corners mini-map placed cleanly between the 3D scene and the right-side alert block
        if (hasMap) MiniMap(t, 1344, 64, 248, 344, now);

        if (f is null)
        {
            if (d.Side != 0) Say(d.DuelTitle, hasMap ? 38 : 52, true, Bad, 1876, 242, 1);
            return;
        }

        // concise proximity cue on the far right (clear separation from the mini-map)
        var room = Room(f); var m = Mood(d.DuelMood);
        var hot = room.Free < 1.6 ? Bad : room.Free < 8 ? Warn : Ink;
        bool beside = Math.Abs(f.Long) < 4.6;
        string big = beside ? f.Sided && f.Exact ? room.Free.ToString("0.0", Inv) : "" : Math.Max(0, Math.Abs(f.Long) - 4.6).ToString("0");
        if (hasMap)
        {
            Say(d.DuelTitle, 32, true, d.DuelMood == 0 ? Ink : m, 1880, 166, 1);
            if (big != "") { Say("m", 36, false, Dim, 1880, 296, 1); Say(big, 118, true, hot, 1838, 296, 1); }
            else Say(I18n.T("spot.beside"), 70, true, Bad, 1880, 286, 1);
        }
        else
        {
            Say(d.DuelTitle, 42, true, d.DuelMood == 0 ? Ink : m, 1856, 152, 1);
            if (big != "") { Say("m", 42, false, Dim, 1856, 304, 1); Say(big, 144, true, hot, 1806, 304, 1); }
            else Say(I18n.T("spot.beside"), 86, true, Bad, 1856, 290, 1);
        }
    }

    static readonly Color Soft = Color.FromArgb(196, 204, 214);

    void Mark(in Camera eye, Around c, bool main, bool hasMap)
    {
        var p = eye.Seen((float)c.Lat, .6f, (float)c.Long + (c.Long < 0 ? 2.3f : 0)); // by the nose of the ones behind
        string text = (Math.Abs(c.Long) - 4.6).ToString("0") + " m";
        float maxX = hasMap ? 1280 : 1450;
        if (p is { } q && q.Y < H - 12)
        {
            if (q.Y < 60 || q.X < 340 || q.X > maxX) return;
            Say(text, 24, true, main ? Ink : Soft, q.X + (c.Long < 0 ? 66 : 74), Math.Min(H - 12, q.Y + 8));
            return;
        }
        // Off-screen car behind: draw an indicator arrow along the bottom edge under its lane
        float x = eye.Cx + (float)Math.Max(-260, Math.Min(260, c.Lat * 70)), y = H - 16;
        if (!main && c.Long < -45) return;
        var col = main ? c.Closing > .8 ? Bad : Ink : Soft;
        g.FillPolygon(Brush(col), [new PointF(x, y - 20), new PointF(x - 16, y), new PointF(x + 16, y)]);
        Say(text, 28, true, col, x + 28, y);
    }
}
