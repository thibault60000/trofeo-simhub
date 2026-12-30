// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace TrofeoSimHub;

// One uniformly spaced point along a closed circuit centerline.
// Coordinates (X, Z) match SimHub's horizontal plane (+X right, +Z down => clockwise loops have positive curvature).
readonly record struct TrackPt(float X, float Z, float S, float Tx, float Tz, float Curv);

// A detected corner on the circuit. Right = true when Curv > 0 (clockwise turn).
// Severity: 1 = fast/gentle, 2 = medium (amber), 3 = tight/hairpin (red)
readonly record struct CornerInfo(int Index, float StartS, float ApexS, float EndS, float AngleDeg, float MaxCurv, bool Right, int Severity);

sealed class TrackCircuit
{
    public readonly string Name;
    public readonly float Length; // geometric perimeter in metres
    public readonly float Step;   // uniform spacing between consecutive samples (metres)
    public readonly TrackPt[] Points;
    public readonly CornerInfo[] Corners;
    readonly float[] sOfP; // lookup table: index = p * (PRes - 1) -> arc length S in [0, Length)
    const int PRes = 1024;

    TrackCircuit(string name, float length, float step, TrackPt[] points, CornerInfo[] corners, float[] sOfP)
    {
        Name = name; Length = length; Step = step; Points = points; Corners = corners; this.sOfP = sOfP;
    }

    public float WrapS(float s)
    {
        float r = s % Length;
        return r < 0 ? r + Length : r;
    }

    public float AheadDist(float fromS, float toS)
    {
        float d = WrapS(toS - fromS);
        return d;
    }

    public float ArcFromPercent(double p)
    {
        double w = ((p % 1.0) + 1.0) % 1.0;
        double idx = w * PRes;
        int i0 = (int)idx % PRes, i1 = (i0 + 1) % PRes;
        float f = (float)(idx - Math.Floor(idx));
        float a = sOfP[i0], b = sOfP[i1];
        float diff = b - a;
        if (diff < -Length * .5f) diff += Length;
        else if (diff > Length * .5f) diff -= Length;
        return WrapS(a + diff * f);
    }

    public TrackPt SampleAtS(float s)
    {
        float ws = WrapS(s);
        float pos = ws / Step;
        int n = Points.Length;
        int i0 = (int)pos % n, i1 = (i0 + 1) % n;
        float f = pos - (float)Math.Floor(pos);
        var a = Points[i0]; var b = Points[i1];
        float tx = a.Tx + (b.Tx - a.Tx) * f, tz = a.Tz + (b.Tz - a.Tz) * f;
        float tl = Math.Max(1e-5f, (float)Math.Sqrt(tx * tx + tz * tz));
        return new(
            a.X + (b.X - a.X) * f,
            a.Z + (b.Z - a.Z) * f,
            ws,
            tx / tl,
            tz / tl,
            a.Curv + (b.Curv - a.Curv) * f
        );
    }

    // Returns up to 2 upcoming corners ahead of s0, plus the distance from s0 to each corner's apex/entry
    public (CornerInfo? First, float FirstDist, CornerInfo? Second, float SecondDist, float LookAhead) NextTwoCorners(float s0)
    {
        if (Corners.Length == 0) return (null, 0, null, 0, Math.Min(550f, Length * .45f));

        // Sort corners by forward distance from s0 (include a corner we are currently inside if its exit is still ahead)
        var ordered = new List<(CornerInfo C, float Dist, float EndDist)>(Corners.Length);
        foreach (var c in Corners)
        {
            float startD = AheadDist(s0, c.StartS);
            float endD = AheadDist(s0, c.EndS);
            // If we are currently inside the corner: startD wraps near Length, while endD is small and positive
            bool inside = startD > Length * .75f && endD < Length * .25f;
            float dist = inside ? 0f : startD;
            if (inside && endD < 12f) continue; // practically already exited this corner
            ordered.Add((c, dist, inside ? endD : startD + AheadDist(c.StartS, c.EndS)));
        }
        ordered.Sort((a, b) => a.Dist.CompareTo(b.Dist));

        if (ordered.Count == 0) return (null, 0, null, 0, Math.Min(550f, Length * .45f));

        var c1 = ordered[0];
        var c2 = ordered.Count > 1 ? ordered[1] : ((CornerInfo C, float Dist, float EndDist)?)null;

        // Show through the exit of the 2nd corner (+ breathing room), clamped so straightaways still look good
        float rawLook = c2 is { } s2 ? s2.EndDist + 65f : c1.EndDist + 130f;
        // If corner 2 is very far away (> 760 m), cap to 760 m so Turn 1 stays crisp and readable
        float maxLook = Math.Min(760f, Length * .60f);
        float look = Math.Max(240f, Math.Min(maxLook, rawLook));

        return (c1.C, c1.Dist, c2?.C, c2?.Dist ?? 0, look);
    }

    public static TrackCircuit? Build(string name, List<(float X, float Z, float P)> raw)
    {
        if (raw.Count < 24) return null;
        raw.Sort((a, b) => a.P.CompareTo(b.P));

        // Filter near-duplicate points
        var clean = new List<(float X, float Z, float P)>(raw.Count);
        foreach (var pt in raw)
        {
            if (clean.Count == 0) { clean.Add(pt); continue; }
            var last = clean[^1];
            float dx = pt.X - last.X, dz = pt.Z - last.Z;
            if (dx * dx + dz * dz >= 1.0f) clean.Add(pt);
        }
        if (clean.Count < 20) return null;

        // Compute cumulative geometric arc length around the closed loop
        int m = clean.Count;
        var cumS = new float[m + 1];
        for (int i = 0; i < m; i++)
        {
            var a = clean[i]; var b = clean[(i + 1) % m];
            cumS[i + 1] = cumS[i] + (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));
        }
        float totalLen = cumS[m];
        if (totalLen < 200f) return null;

        // Build fast lookup table p -> geometric S
        var sOfP = new float[PRes];
        int cursor = 0;
        for (int k = 0; k < PRes; k++)
        {
            float p = (float)k / PRes;
            while (cursor + 1 < m && clean[cursor + 1].P < p) cursor++;
            int next = (cursor + 1) % m;
            float p0 = clean[cursor].P, p1 = clean[next].P;
            float dp = p1 - p0;
            if (dp < 0) dp += 1f;
            float rel = p - p0;
            if (rel < 0) rel += 1f;
            float frac = dp > 1e-6f ? Math.Max(0, Math.Min(1, rel / dp)) : 0;
            float segS = cumS[cursor + 1] - cumS[cursor];
            sOfP[k] = (cumS[cursor] + segS * frac) % totalLen;
        }

        // Uniform resampling every ~4 metres
        int n = Math.Max(64, (int)Math.Round(totalLen / 4.0f));
        float step = totalLen / n;
        var xs = new float[n];
        var zs = new float[n];
        int seg = 0;
        for (int i = 0; i < n; i++)
        {
            float targetS = i * step;
            while (seg + 1 < m && cumS[seg + 1] < targetS) seg++;
            int next = (seg + 1) % m;
            float segLen = Math.Max(1e-5f, cumS[seg + 1] - cumS[seg]);
            float f = Math.Max(0, Math.Min(1, (targetS - cumS[seg]) / segLen));
            xs[i] = clean[seg].X + (clean[next].X - clean[seg].X) * f;
            zs[i] = clean[seg].Z + (clean[next].Z - clean[seg].Z) * f;
        }

        // Gentle circular smoothing (2 passes) to eliminate GPS/telemetry jitter while keeping crisp corners
        for (int pass = 0; pass < 2; pass++)
        {
            var nx = new float[n]; var nz = new float[n];
            for (int i = 0; i < n; i++)
            {
                int prev = (i - 1 + n) % n, next = (i + 1) % n;
                nx[i] = xs[prev] * .22f + xs[i] * .56f + xs[next] * .22f;
                nz[i] = zs[prev] * .22f + zs[i] * .56f + zs[next] * .22f;
            }
            xs = nx; zs = nz;
        }

        // Compute smoothed unit tangents (over +/- 3 samples = +/- 12 m)
        var txs = new float[n]; var tzs = new float[n];
        const int tw = 3;
        for (int i = 0; i < n; i++)
        {
            int a = (i - tw + n) % n, b = (i + tw) % n;
            float dx = xs[b] - xs[a], dz = zs[b] - zs[a];
            float l = Math.Max(1e-5f, (float)Math.Sqrt(dx * dx + dz * dz));
            txs[i] = dx / l; tzs[i] = dz / l;
        }

        // Compute signed curvature (radians/m): positive = RIGHT turn in SimHub (X right, Z down) coordinates
        var curv = new float[n];
        const int cw = 2;
        for (int i = 0; i < n; i++)
        {
            int a = (i - cw + n) % n, b = (i + cw) % n;
            float cross = txs[a] * tzs[b] - tzs[a] * txs[b];
            float dot = Math.Max(-1f, Math.Min(1f, txs[a] * txs[b] + tzs[a] * tzs[b]));
            curv[i] = (float)Math.Atan2(cross, dot) / (2 * cw * step);
        }

        // Light curvature smoothing so corner boundaries are steady
        var smCurv = new float[n];
        for (int i = 0; i < n; i++)
        {
            float sum = 0;
            for (int k = -2; k <= 2; k++) sum += curv[(i + k + n) % n];
            smCurv[i] = sum / 5f;
        }

        var pts = new TrackPt[n];
        for (int i = 0; i < n; i++) pts[i] = new(xs[i], zs[i], i * step, txs[i], tzs[i], smCurv[i]);

        var corners = DetectCorners(pts, step);
        return new TrackCircuit(name, totalLen, step, pts, corners, sOfP);
    }

    static CornerInfo[] DetectCorners(TrackPt[] pts, float step)
    {
        int n = pts.Length;
        const float enterK = 0.0048f; // radius ~ 208 m

        // Find a straight sample to start scanning from, so we don't split a corner across index 0
        int startIdx = 0;
        float minAbs = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            float a = Math.Abs(pts[i].Curv);
            if (a < minAbs) { minAbs = a; startIdx = i; }
        }

        var raw = new List<(int Start, int End, int Apex, float AngleRad, float MaxK, int Sign)>();
        int iCur = 0;
        while (iCur < n)
        {
            int idx = (startIdx + iCur) % n;
            float k = pts[idx].Curv;
            if (Math.Abs(k) < enterK) { iCur++; continue; }

            int sign = Math.Sign(k);
            int segStart = iCur, apexOff = iCur;
            float maxK = Math.Abs(k), angle = 0;
            while (iCur < n)
            {
                int j = (startIdx + iCur) % n;
                float kj = pts[j].Curv;
                // Stop if curvature drops low or reverses direction (chicane / S-curve)
                if (Math.Abs(kj) < enterK * .65f || Math.Sign(kj) != sign) break;
                float ak = Math.Abs(kj);
                if (ak > maxK) { maxK = ak; apexOff = iCur; }
                angle += ak * step;
                iCur++;
            }
            int segEnd = iCur - 1;
            raw.Add((segStart, segEnd, apexOff, angle, maxK, sign));
        }

        // Merge consecutive same-sign segments separated by < 24 m (double-apex corners)
        var merged = new List<(int Start, int End, int Apex, float AngleRad, float MaxK, int Sign)>();
        foreach (var seg in raw)
        {
            if (merged.Count > 0 && merged[^1].Sign == seg.Sign && (seg.Start - merged[^1].End) * step < 24f)
            {
                var prev = merged[^1];
                int apex = seg.MaxK > prev.MaxK ? seg.Apex : prev.Apex;
                merged[^1] = (prev.Start, seg.End, apex, prev.AngleRad + seg.AngleRad, Math.Max(prev.MaxK, seg.MaxK), prev.Sign);
            }
            else merged.Add(seg);
        }

        var result = new List<CornerInfo>();
        foreach (var seg in merged)
        {
            float deg = seg.AngleRad * (180f / (float)Math.PI);
            // Ignore tiny kinks (< 20 deg and gentle)
            if (deg < 20f && seg.MaxK < 0.011f) continue;
            int sev = seg.MaxK >= 0.022f || (deg >= 88f && seg.MaxK >= 0.013f) ? 3
                : seg.MaxK >= 0.010f || deg >= 42f ? 2
                : 1;
            float sStart = pts[(startIdx + seg.Start) % n].S;
            float sApex = pts[(startIdx + seg.Apex) % n].S;
            float sEnd = pts[(startIdx + seg.End) % n].S;
            result.Add(new(0, sStart, sApex, sEnd, deg, seg.MaxK, seg.Sign > 0, sev));
        }
        result.Sort((a, b) => a.StartS.CompareTo(b.StartS));
        for (int i = 0; i < result.Count; i++) result[i] = result[i] with { Index = i };
        return [.. result];
    }

    // Procedural closed-loop demo circuit (Suzuka/Oschersleben-style: fast right, S-curves, hairpin, sweepers)
    public static TrackCircuit DemoCircuit()
    {
        // Control points in metres (X right, Z down -> clockwise)
        (float X, float Z)[] ctrl =
        [
            (0, 0), (140, 0), (290, 0), (420, 8),
            (500, 42), (535, 110), (505, 178),   // Turn 1-2: Medium/Tight Right
            (430, 215), (370, 255),              // S-curve Left
            (375, 325), (430, 385),              // S-curve Right
            (415, 465), (330, 500),              // Medium Right
            (200, 500), (80, 495),               // Back straight
            (10, 460), (-25, 400), (20, 345),    // Tight Hairpin Right
            (110, 325), (165, 285),              // Fast Left kink
            (145, 220), (65, 195),               // Left bend
            (-45, 185), (-115, 130), (-105, 45), (-55, 6), // Final sweeping Right onto straight
        ];

        // Catmull-Rom spline sampling around closed loop
        var raw = new List<(float X, float Z, float P)>();
        int m = ctrl.Length;
        const int sub = 16;
        int total = m * sub;
        for (int i = 0; i < m; i++)
        {
            var p0 = ctrl[(i - 1 + m) % m];
            var p1 = ctrl[i];
            var p2 = ctrl[(i + 1) % m];
            var p3 = ctrl[(i + 2) % m];
            for (int k = 0; k < sub; k++)
            {
                float t = (float)k / sub, t2 = t * t, t3 = t2 * t;
                float x = .5f * ((2 * p1.X) + (-p0.X + p2.X) * t + (2 * p0.X - 5 * p1.X + 4 * p2.X - p3.X) * t2 + (-p0.X + 3 * p1.X - 3 * p2.X + p3.X) * t3);
                float z = .5f * ((2 * p1.Z) + (-p0.Z + p2.Z) * t + (2 * p0.Z - 5 * p1.Z + 4 * p2.Z - p3.Z) * t2 + (-p0.Z + 3 * p1.Z - 3 * p2.Z + p3.Z) * t3);
                raw.Add((x, z, (float)(i * sub + k) / total));
            }
        }
        return Build("Circuit de démo", raw)!;
    }
}

// Loads SimHub .shtl track maps automatically, and falls back to live Lap-1 self-recording + local cache.
sealed class TrackMapStore
{
    static readonly TrackCircuit Demo = TrackCircuit.DemoCircuit();
    static readonly string CacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TrofeoSimHub", "cartes");
    static readonly string GearDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TrofeoSimHub", "rapports");

    string key = "", gearKey = "";
    TrackCircuit? current;
    DateTime lastScan = DateTime.MinValue;
    readonly Dictionary<string, string> displayIndex = new(StringComparer.OrdinalIgnoreCase);

    // Auto-learned corner gears per (game, track, car)
    int[] savedGears = [], liveGears = [], lapGears = [];
    TimeSpan prevLastLap = TimeSpan.Zero;

    // Live self-recording for unseen tracks (200 buckets around [0..1))
    const int Buckets = 200;
    readonly (float X, float Z, int Count)[] bins = new (float, float, int)[Buckets];
    int filledBins;

    public TrackCircuit? Current => current;
    public int RecordProgress => filledBins * 100 / Buckets;
    public bool IsRecording => current is null && filledBins > 0;

    public int CornerGear(TrackCircuit c, CornerInfo corner)
    {
        if (ReferenceEquals(c, Demo)) return corner.Severity >= 3 ? 2 : corner.Severity == 2 ? 3 : 4;
        int i = corner.Index;
        if (i >= 0 && i < savedGears.Length && savedGears[i] > 0) return savedGears[i];
        if (i >= 0 && i < liveGears.Length && liveGears[i] > 0) return liveGears[i];
        return 0;
    }

    public void LearnGears(Telemetry t, TrackCircuit c)
    {
        if (ReferenceEquals(c, Demo) || c.Corners.Length == 0) return;
        string gk = $"{t.Game}|{c.Name}|{t.Car}";
        if (!string.Equals(gk, gearKey, StringComparison.OrdinalIgnoreCase))
        {
            gearKey = gk;
            int n = c.Corners.Length;
            savedGears = new int[n]; liveGears = new int[n]; lapGears = new int[n];
            prevLastLap = t.Last;
            TryLoadGears(t.Game, c.Name, t.Car, savedGears);
        }

        if (t.Speed > 20 && !t.InPit && int.TryParse(t.Gear, out int gear) && gear is >= 1 and <= 8)
        {
            float s0 = c.ArcFromPercent(t.TrackPercent);
            for (int i = 0; i < c.Corners.Length; i++)
            {
                var cn = c.Corners[i];
                float dApex = Math.Min(c.AheadDist(s0, cn.ApexS), c.AheadDist(cn.ApexS, s0));
                if (dApex <= 32f)
                {
                    if (lapGears[i] == 0 || gear < lapGears[i]) lapGears[i] = gear;
                    if (liveGears[i] == 0 || gear < liveGears[i]) liveGears[i] = gear;
                }
            }
        }

        if (t.Last != prevLastLap && t.Last > TimeSpan.Zero && !t.InPit)
        {
            prevLastLap = t.Last;
            bool isBest = !t.Invalid && (t.Best <= TimeSpan.Zero || t.Last <= t.Best);
            bool hasSaved = savedGears.Any(g => g > 0);
            if ((isBest || !hasSaved) && lapGears.Any(g => g > 0))
            {
                for (int i = 0; i < savedGears.Length; i++)
                    if (lapGears[i] > 0) savedGears[i] = lapGears[i];
                TrySaveGears(t.Game, c.Name, t.Car, savedGears);
            }
            Array.Clear(lapGears, 0, lapGears.Length);
        }
    }

    static string GearPath(string game, string track, string car) => Path.Combine(GearDir, $"{Norm(game)}_{Norm(track)}_{Norm(car)}.json");

    static void TryLoadGears(string game, string track, string car, int[] dst)
    {
        try
        {
            var p = GearPath(game, track, car);
            if (!File.Exists(p)) return;
            var arr = JsonSerializer.Deserialize<int[]>(File.ReadAllText(p));
            if (arr is null) return;
            for (int i = 0; i < Math.Min(dst.Length, arr.Length); i++) dst[i] = arr[i];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
    }

    static void TrySaveGears(string game, string track, string car, int[] src)
    {
        try
        {
            Directory.CreateDirectory(GearDir);
            File.WriteAllText(GearPath(game, track, car), JsonSerializer.Serialize(src));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public TrackCircuit? Update(Telemetry t)
    {
        if (t.TrackId == "demo") { key = "demo"; current = Demo; return Demo; }

        string gameKey = t.Game;
        string trackKey = t.TrackId is { Length: > 0 } ? t.TrackId : t.Track;
        if (string.IsNullOrWhiteSpace(trackKey)) return null;

        string fullKey = gameKey + "|" + trackKey;
        if (!string.Equals(fullKey, key, StringComparison.OrdinalIgnoreCase))
        {
            key = fullKey;
            current = null;
            ResetRecorder();
            lastScan = DateTime.MinValue;
        }

        if (current is not null) return current;

        // Periodically check SimHub MapRecords and local cache (picks up new .shtl as soon as SimHub saves Lap 1)
        if ((DateTime.UtcNow - lastScan).TotalSeconds >= 4)
        {
            lastScan = DateTime.UtcNow;
            current = TryLoadSimHub(t) ?? TryLoadCache(gameKey, trackKey);
            if (current is not null) return current;
        }

        // Feed live coordinates into our self-recorder while driving
        if (t.CarX is { } cx && t.CarZ is { } cz && t.Speed > 15 && !t.InPit)
        {
            int b = Math.Min(Buckets - 1, Math.Max(0, (int)(t.TrackPercent * Buckets)));
            var prev = bins[b];
            if (prev.Count == 0) { bins[b] = ((float)cx, (float)cz, 1); filledBins++; }
            else
            {
                int c = Math.Min(prev.Count + 1, 20);
                bins[b] = ((prev.X * (c - 1) + (float)cx) / c, (prev.Z * (c - 1) + (float)cz) / c, c);
            }

            if (filledBins >= (int)(Buckets * .92))
            {
                var pts = new List<(float X, float Z, float P)>(filledBins);
                for (int i = 0; i < Buckets; i++)
                    if (bins[i].Count > 0) pts.Add((bins[i].X, bins[i].Z, (i + .5f) / Buckets));
                current = TrackCircuit.Build(t.Track is { Length: > 0 } ? t.Track : trackKey, pts);
                if (current is not null) TrySaveCache(gameKey, trackKey, pts);
            }
        }
        return current;
    }

    void ResetRecorder() { Array.Clear(bins, 0, bins.Length); filledBins = 0; }

    TrackCircuit? TryLoadSimHub(Telemetry t)
    {
        var dirs = CandidateMapDirs(t.Game);
        var candidates = new List<string>();
        void AddName(string s) { if (!string.IsNullOrWhiteSpace(s) && !candidates.Contains(s, StringComparer.OrdinalIgnoreCase)) candidates.Add(s); }
        AddName(t.TrackId);
        if (!string.IsNullOrWhiteSpace(t.Track) && !string.IsNullOrWhiteSpace(t.TrackConfig)) AddName(t.Track + "-" + t.TrackConfig);
        AddName(t.Track);
        var normTargets = candidates.Select(Norm).Where(s => s.Length > 0).ToArray();

        foreach (var dir in dirs)
        {
            string[] files;
            try { files = Directory.GetFiles(dir, "*.shtl"); } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; }

            // 1. Exact stem match
            foreach (var f in files)
            {
                var stem = Path.GetFileNameWithoutExtension(f);
                if (candidates.Any(c => string.Equals(stem, c, StringComparison.OrdinalIgnoreCase)))
                    if (LoadShtl(f) is { } map) return map;
            }
            // 2. Normalized stem match
            foreach (var f in files)
            {
                var ns = Norm(Path.GetFileNameWithoutExtension(f));
                if (normTargets.Any(nt => ns == nt || (ns.Length >= 5 && nt.Length >= 5 && (ns.Contains(nt) || nt.Contains(ns)))))
                    if (LoadShtl(f) is { } map) return map;
            }
            // 3. Match TrackDisplayName inside .shtl header
            foreach (var f in files)
            {
                if (!displayIndex.TryGetValue(f, out var disp))
                {
                    disp = ReadShtlDisplayName(f) ?? "";
                    displayIndex[f] = disp;
                }
                var nd = Norm(disp);
                if (nd.Length > 0 && normTargets.Any(nt => nd == nt || (nd.Length >= 5 && nt.Length >= 5 && (nd.Contains(nt) || nt.Contains(nd)))))
                    if (LoadShtl(f) is { } map) return map;
            }
        }
        return null;
    }

    static List<string> CandidateMapDirs(string gameName)
    {
        var roots = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "SimHub", "PluginsData"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "SimHub", "PluginsData"),
        };
        var folders = new List<string>();
        if (!string.IsNullOrWhiteSpace(gameName)) folders.Add(gameName);
        foreach (var n in Game.Of(gameName).Names)
            if (!folders.Contains(n, StringComparer.OrdinalIgnoreCase)) folders.Add(n);

        var dirs = new List<string>();
        foreach (var r in roots)
            foreach (var f in folders)
            {
                var p = Path.Combine(r, f, "MapRecords");
                if (Directory.Exists(p) && !dirs.Contains(p, StringComparer.OrdinalIgnoreCase)) dirs.Add(p);
            }
        return dirs;
    }

    public static TrackCircuit? LoadShtl(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            using var doc = JsonDocument.Parse(gz);
            var root = doc.RootElement;
            string name = Telemetry.Str(root, "TrackDisplayName");
            if (name == "") name = Path.GetFileNameWithoutExtension(path);
            if (!root.TryGetProperty("CarCoordinates", out var arr) || arr.ValueKind != JsonValueKind.Array) return null;

            var raw = new List<(float X, float Z, float P)>(arr.GetArrayLength());
            int total = arr.GetArrayLength();
            int idx = 0;
            foreach (var item in arr.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) { idx++; continue; }
                if (!item.TryGetProperty("Value", out var val) || val.ValueKind != JsonValueKind.Array || val.GetArrayLength() < 3) { idx++; continue; }
                float x = (float)val[0].GetDouble(), z = (float)val[2].GetDouble();
                float p = item.TryGetProperty("p", out var pv) && pv.ValueKind == JsonValueKind.Number ? (float)pv.GetDouble() : (float)idx / Math.Max(1, total);
                if (!float.IsNaN(x) && !float.IsNaN(z) && !float.IsNaN(p)) raw.Add((x, z, ((p % 1f) + 1f) % 1f));
                idx++;
            }
            return TrackCircuit.Build(name, raw);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException) { return null; }
    }

    static string? ReadShtlDisplayName(string path)
    {
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var gz = new GZipStream(fs, CompressionMode.Decompress);
            var buf = new byte[512];
            int n = gz.Read(buf, 0, buf.Length);
            var head = Encoding.UTF8.GetString(buf, 0, n);
            int i = head.IndexOf("\"TrackDisplayName\":\"", StringComparison.Ordinal);
            if (i < 0) return null;
            i += 20;
            int j = head.IndexOf('"', i);
            return j > i ? head.Substring(i, j - i) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { return null; }
    }

    static string CachePath(string game, string track) => Path.Combine(CacheDir, Norm(game) + "_" + Norm(track) + ".json");

    static TrackCircuit? TryLoadCache(string game, string track)
    {
        try
        {
            var p = CachePath(game, track);
            if (!File.Exists(p)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(p));
            var raw = new List<(float X, float Z, float P)>();
            foreach (var el in doc.RootElement.EnumerateArray())
                if (el.GetArrayLength() >= 3) raw.Add(((float)el[0].GetDouble(), (float)el[1].GetDouble(), (float)el[2].GetDouble()));
            return TrackCircuit.Build(track, raw);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    static void TrySaveCache(string game, string track, List<(float X, float Z, float P)> pts)
    {
        try
        {
            Directory.CreateDirectory(CacheDir);
            var arr = pts.Select(q => new[] { Math.Round(q.X, 2), Math.Round(q.Z, 2), Math.Round(q.P, 5) }).ToArray();
            File.WriteAllText(CachePath(game, track), JsonSerializer.Serialize(arr));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    static string Norm(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s) if (char.IsLetterOrDigit(ch)) sb.Append(char.ToLowerInvariant(ch));
        return sb.ToString();
    }
}
