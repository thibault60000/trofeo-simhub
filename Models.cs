// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

namespace TrofeoSimHub;

// One plain car body for every game: no make, no kind of racing. Modelled as a distance field, made into a mesh when the 3D view starts
// Metres: X to the right, Y up, Z ahead, the ground at 0
struct Vertex { public float X, Y, Z, Nx, Ny, Nz, Kind, Ao; }
sealed class Mesh { public Vertex[] Points = []; public int[] Order = []; }

static class Models
{
    public const float Body = 0, Tread = 1, Rim = 2, Under = 3;

    // smooth curve through points, read from a table
    sealed class Curve
    {
        const int N = 512;
        readonly float[] v = new float[N + 1];
        readonly float a, b;
        public Curve(params (float Z, float V)[] p)
        {
            a = p[0].Z; b = p[p.Length - 1].Z;
            float Slope(int i) => i == 0 ? (p[1].V - p[0].V) / (p[1].Z - p[0].Z) : i == p.Length - 1 ? (p[i].V - p[i - 1].V) / (p[i].Z - p[i - 1].Z) : (p[i + 1].V - p[i - 1].V) / (p[i + 1].Z - p[i - 1].Z);
            for (int n = 0, i = 0; n <= N; n++)
            {
                float z = a + (b - a) * n / N;
                while (i < p.Length - 2 && z > p[i + 1].Z) i++;
                float h = p[i + 1].Z - p[i].Z, t = (z - p[i].Z) / h, t2 = t * t, t3 = t2 * t;
                v[n] = (2 * t3 - 3 * t2 + 1) * p[i].V + (t3 - 2 * t2 + t) * h * Slope(i) + (3 * t2 - 2 * t3) * p[i + 1].V + (t3 - t2) * h * Slope(i + 1);
            }
        }
        public float At(float z)
        {
            float k = (z - a) / (b - a) * N;
            if (k <= 0) return v[0];
            if (k >= N) return v[N];
            int i = (int)k; k -= i;
            return v[i] + (v[i + 1] - v[i]) * k;
        }
    }

    static float Sqrt(float v) => (float)Math.Sqrt(v);
    static float Min(float a, float b, float k) { float h = Math.Max(k - Math.Abs(a - b), 0) / k; return Math.Min(a, b) - h * h * k * .25f; }
    static float Max(float a, float b, float k) => -Min(-a, -b, k);
    static float Egg(float x, float y, float z, float rx, float ry, float rz)
    {
        x /= rx; y /= ry; z /= rz;
        return (Sqrt(x * x + y * y + z * z) - 1) * Math.Min(rx, Math.Min(ry, rz));
    }

    sealed class Design
    {
        public Curve Top = null!, Wide = null!, Roof = null!;
        public float CabLow, CabHigh, RoofY, Axle = 1.35f, Wheel = .345f, Track = .83f, Back, Nose, Belt, FenderF, FenderR, Blend = .07f;
    }

    static readonly Design Shell = new()
    {
        Back = -2.25f, Nose = 2.25f, Belt = .86f, CabLow = .78f, CabHigh = .55f, RoofY = 1.3f, FenderF = .80f, FenderR = .88f, Axle = 1.36f, Wheel = .335f, Track = .80f, Blend = .1f,
        Top = new((-2.3f, .82f), (-2.05f, .885f), (-1.5f, .9f), (-.7f, .88f), (.3f, .86f), (.9f, .82f), (1.4f, .75f), (1.85f, .65f), (2.1f, .56f), (2.3f, .44f)),
        Wide = new((-2.3f, .76f), (-1.95f, .87f), (-1.36f, .925f), (-.5f, .9f), (.4f, .895f), (1.36f, .915f), (1.8f, .86f), (2.1f, .74f), (2.3f, .52f)),
        Roof = new((-2.15f, .8f), (-1.6f, 1.0f), (-1.0f, 1.2f), (-.4f, 1.295f), (.05f, 1.285f), (.5f, 1.16f), (1.0f, .94f), (1.35f, .74f)),
    };

    static float Field(Design d, float x, float y, float z)
    {
        x = Math.Abs(x);
        float end = Max(d.Back - z, z - d.Nose, .06f);
        // the hull: seen from above, from the side, and rounded in between
        float v = (y - .42f) / .5f, side = x - d.Wide.At(z) * (1 - .1f * v * v - (y < .3f ? (.3f - y) * .35f : 0));
        float low = .1f + Math.Max(0, d.Back + .55f - z) * .38f + Math.Max(0, z - d.Nose + .3f) * .16f;
        float crown = d.Top.At(z) - .05f * x * x;
        float hull = Max(Max(side, y - crown, .15f), Max(low - y, end, .05f), .07f);
        // fenders
        float a = d.Axle;
        hull = Min(hull, Egg(x - .74f, y - (d.FenderF - .33f), z - a, .245f, .34f, .72f), .12f);
        hull = Min(hull, Egg(x - .74f, y - (d.FenderR - .36f), z + a, .255f, .37f, .84f), .12f);
        // waist: pulled in between the wheels
        float ex = x - 1.04f, ey = y - .5f, ez = z + .15f;
        hull = Max(hull, -Egg(ex, ey, ez, .14f, .2f, .75f), .1f);
        // the cabin
        float up = (y - d.Belt) / (d.RoofY - d.Belt), half = d.CabLow + (d.CabHigh - d.CabLow) * up - (z < -.6f ? (-.6f - z) * .16f : 0);
        float cab = Max(Max((x - half) * .85f, (y - d.Roof.At(z) + .1f * x * x) * .88f, .13f), .5f - y, .03f);
        cab = Max(cab, Math.Max(-2.1f - z, z - 1.25f), .03f);
        float f = Min(hull, cab, d.Blend);
        // wheel arches
        foreach (var c in new Two(-a, a))
        {
            float r = Sqrt((y - d.Wheel) * (y - d.Wheel) + (z - c) * (z - c)) - d.Wheel - .045f;
            f = Max(f, -Math.Max(r, .5f - x), .025f);
        }
        return f;
    }

    // a pair, without a list for each point
    readonly struct Two(float a, float b)
    {
        public Walk GetEnumerator() => new(a, b);
        public struct Walk(float a, float b) { int i = -1; public float Current => i == 0 ? a : b; public bool MoveNext() => ++i < 2; }
    }

    // surface nets: one point by cell crossed, put where the surface is
    static void Skin(Design d, float cell, List<Vertex> points, List<int> order)
    {
        const float x0 = -1.2f, y0 = .02f, z0 = -2.6f;
        int nx = (int)(2.4f / cell) + 1, ny = (int)(1.45f / cell) + 1, nz = (int)(5.3f / cell) + 1;
        var f = new float[nx * ny * nz];
        int I(int x, int y, int z) => x + nx * (y + ny * z);
        Parallel.For(0, nz, z => { for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) f[I(x, y, z)] = Field(d, x0 + x * cell, y0 + y * cell, z0 + z * cell); });
        var at = new int[f.Length];
        for (int z = 0; z + 1 < nz; z++) for (int y = 0; y + 1 < ny; y++) for (int x = 0; x + 1 < nx; x++)
        {
            float sx = 0, sy = 0, sz = 0; int n = 0;
            void Edge(int ax, int ay, int az, int bx, int by, int bz)
            {
                float p = f[I(x + ax, y + ay, z + az)], q = f[I(x + bx, y + by, z + bz)];
                if (p < 0 == q < 0) return;
                float k = p / (p - q);
                sx += ax + (bx - ax) * k; sy += ay + (by - ay) * k; sz += az + (bz - az) * k; n++;
            }
            for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { Edge(0, a, b, 1, a, b); Edge(a, 0, b, a, 1, b); Edge(a, b, 0, a, b, 1); }
            if (n == 0) { at[I(x, y, z)] = -1; continue; }
            at[I(x, y, z)] = points.Count;
            points.Add(new() { X = x0 + (x + sx / n) * cell, Y = y0 + (y + sy / n) * cell, Z = z0 + (z + sz / n) * cell, Kind = Body });
        }
        for (int z = 1; z + 1 < nz; z++) for (int y = 1; y + 1 < ny; y++) for (int x = 1; x + 1 < nx; x++)
        {
            bool i = f[I(x, y, z)] < 0;
            void Quad(int a, int b, int c, int e) { if (a < 0 || b < 0 || c < 0 || e < 0) return; order.AddRange([a, b, c, a, c, e]); }
            if (i != f[I(x + 1, y, z)] < 0) Quad(at[I(x, y - 1, z - 1)], at[I(x, y, z - 1)], at[I(x, y, z)], at[I(x, y - 1, z)]);
            if (i != f[I(x, y + 1, z)] < 0) Quad(at[I(x - 1, y, z - 1)], at[I(x, y, z - 1)], at[I(x, y, z)], at[I(x - 1, y, z)]);
            if (i != f[I(x, y, z + 1)] < 0) Quad(at[I(x - 1, y - 1, z)], at[I(x, y - 1, z)], at[I(x, y, z)], at[I(x - 1, y, z)]);
        }
        // normals from the field itself, and how much of the sky each point sees
        var done = points.ToArray();
        Parallel.For(0, done.Length, n =>
        {
            ref var p = ref done[n];
            for (int pass = 0; pass < 2; pass++)
            {
                const float e = .012f;
                float gx = Field(d, p.X + e, p.Y, p.Z) - Field(d, p.X - e, p.Y, p.Z), gy = Field(d, p.X, p.Y + e, p.Z) - Field(d, p.X, p.Y - e, p.Z), gz = Field(d, p.X, p.Y, p.Z + e) - Field(d, p.X, p.Y, p.Z - e);
                float l = Math.Max(1e-6f, Sqrt(gx * gx + gy * gy + gz * gz));
                p.Nx = gx / l; p.Ny = gy / l; p.Nz = gz / l;
                if (pass > 0) break;
                float off = Math.Max(-cell / 2, Math.Min(cell / 2, Field(d, p.X, p.Y, p.Z) / Math.Max(.3f, l / (2 * e)))); // onto the true surface: no steps in the reflections
                p.X -= p.Nx * off; p.Y -= p.Ny * off; p.Z -= p.Nz * off;
            }
            float hidden = 0;
            foreach (var h in new[] { .05f, .12f, .25f }) hidden += Math.Max(0, h - Math.Min(Field(d, p.X + p.Nx * h, p.Y + p.Ny * h, p.Z + p.Nz * h), p.Y + p.Ny * h)) / h;
            p.Ao = Math.Max(.08f, 1 - hidden / 2.4f);
        });
        points.Clear(); points.AddRange(done);
    }

    public static Mesh Build(bool fine)
    {
        var d = Shell;
        List<Vertex> p = []; List<int> o = [];
        Skin(d, fine ? .025f : .055f, p, o);

        void Quad((float X, float Y, float Z) a, (float X, float Y, float Z) b, (float X, float Y, float Z) c, (float X, float Y, float Z) e, float kind, float ao, (float X, float Y, float Z) inside)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = Math.Max(1e-9f, Sqrt(nx * nx + ny * ny + nz * nz));
            if (nx * (a.X - inside.X) + ny * (a.Y - inside.Y) + nz * (a.Z - inside.Z) < 0) l = -l;
            int s = p.Count;
            foreach (var q in new[] { a, b, c, e }) p.Add(new() { X = q.X, Y = q.Y, Z = q.Z, Nx = nx / l, Ny = ny / l, Nz = nz / l, Kind = kind, Ao = ao });
            o.AddRange([s, s + 1, s + 2, s, s + 2, s + 3]);
        }
        void Slab(float x0, float x1, float y0, float y1, float z0, float z1, float kind, float ao)
        {
            (float, float, float) P(int x, int y, int z) => (x > 0 ? x1 : x0, y > 0 ? y1 : y0, z > 0 ? z1 : z0);
            var m = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
            for (int i = 0; i < 2; i++)
            {
                Quad(P(0, 0, i), P(1, 0, i), P(1, 1, i), P(0, 1, i), kind, ao, m);
                Quad(P(i, 0, 0), P(i, 0, 1), P(i, 1, 1), P(i, 1, 0), kind, ao, m);
                Quad(P(0, i, 0), P(1, i, 0), P(1, i, 1), P(0, i, 1), kind, ao, m);
            }
        }
        foreach (var z in new[] { -d.Axle, d.Axle }) foreach (var k in new[] { -1, 1 })
        {
            // tread, shoulder, then the face of the wheel set a little inside
            (float X, float R, float Kind, float Nx)[] ring = [(-.15f, .6f, Tread, -1), (-.15f, .93f, Tread, -.7f), (-.12f, 1, Tread, -.15f), (.12f, 1, Tread, .15f), (.15f, .93f, Tread, .7f), (.155f, .78f, Tread, 1), (.135f, .74f, Rim, 1), (.075f, .5f, Rim, 1), (.075f, 0, Rim, 1)];
            int seg = fine ? 40 : 20, from = p.Count;
            foreach (var r in ring) for (int i = 0; i <= seg; i++)
            {
                double a = i * 2 * Math.PI / seg; float c = (float)Math.Cos(a), s = (float)Math.Sin(a), flat = Sqrt(Math.Max(0, 1 - r.Nx * r.Nx));
                p.Add(new() { X = k * (d.Track + r.X), Y = d.Wheel + s * r.R * d.Wheel, Z = z + c * r.R * d.Wheel, Nx = k * r.Nx, Ny = s * flat, Nz = c * flat, Kind = r.Kind, Ao = r.X < 0 ? .25f : .55f + .3f * Math.Max(0, -s) });
            }
            for (int r = 0; r + 1 < ring.Length; r++) for (int i = 0; i < seg; i++) { int a = from + r * (seg + 1) + i, b = a + seg + 1; o.AddRange([a, a + 1, b + 1, a, b + 1, b]); }
        }
        // the underside: closes the arches seen from behind
        Slab(-.52f, .52f, .12f, .5f, -d.Axle - .4f, d.Axle + .4f, Under, .1f);

        return new() { Points = [.. p], Order = [.. o] };
    }

    public static readonly (float X, float Y, float Z) Lamp = (.58f, .57f, 2.12f), Rear = (.58f, .72f, -2.26f);
}
