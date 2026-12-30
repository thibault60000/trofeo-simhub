// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Diagnostics;
using System.Net;
using System.Text.Json;

namespace TrofeoSimHub;

// Asks SimHub on its own threads, so a slow answer never holds the picture
sealed class Reader
{
    readonly string root;
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly AutoResetEvent awake = new(false);
    volatile Telemetry? last;
    volatile Dictionary<string, object> extra = [];
    volatile byte[]? leaderboardRaw;
    volatile bool online;
    volatile string game = "";
    long at = -10000;

    public bool Online => online;
    public string Game => game;
    // a frozen reading is no reading
    public Telemetry? Last => clock.ElapsedMilliseconds - Interlocked.Read(ref at) < 2000 ? last : null;
    // set at each new reading
    public WaitHandle Awake => awake;

    public Reader(string root)
    {
        this.root = root.TrimEnd('/');
        new Thread(Main) { IsBackground = true, Name = "simhub" }.Start();
        new Thread(Extras) { IsBackground = true, Name = "simhub-extras" }.Start();
    }

    void Main()
    {
        const int beat = 33;
        long full = 0, cost = 0, askedGame = -10000;
        while (true)
        {
            long start = clock.ElapsedMilliseconds;
            int wait = beat;
            try
            {
                // a grid of 60 cars is long to write for SimHub: then the whole is asked less often, speed and revs between
                if (last is { } was && start - full < Math.Min(200, cost * 4))
                {
                    using var doc = JsonDocument.Parse(Get("/api/GetGameDataSimple"));
                    var e = doc.RootElement;
                    last = was with { Speed = Telemetry.Num(e, "speed") ?? was.Speed, Rpm = Telemetry.Num(e, "rpms") ?? was.Rpm, Gear = Telemetry.Str(e, "gear") is { Length: > 0 } g ? g : was.Gear };
                }
                else
                {
                    using var doc = JsonDocument.Parse(Get("/api/GetGameData"));
                    var gName = Telemetry.Str(doc.RootElement, "GameName");
                    if (gName != "") game = gName;
                    bool running = doc.RootElement.TryGetProperty("GameRunning", out var rn) && rn.ValueKind == JsonValueKind.True;
                    JsonDocument? abDoc = null, lbDoc = null;
                    try
                    {
                        if (running)
                        {
                            try { abDoc = JsonDocument.Parse(Get("/Api/Getaheadbehinddata")); }
                            catch (Exception e) when (e is WebException or IOException or JsonException or InvalidOperationException) { }
                            if (leaderboardRaw is { } lbBytes)
                                try { lbDoc = JsonDocument.Parse(lbBytes); }
                                catch (JsonException) { }
                        }
                        var t = Telemetry.Parse(doc.RootElement, extra, abDoc?.RootElement, lbDoc?.RootElement);
                        last = t;
                        full = start;
                        cost = clock.ElapsedMilliseconds - start;
                        if (t is null)
                        {
                            wait = 500; extra = []; leaderboardRaw = null;
                            // GetGameData sends GameName=null while the car is in the menu/garage: ask SimHub for its active game
                            if (start - askedGame >= 2000)
                            {
                                askedGame = start;
                                try
                                {
                                    var cg = System.Text.Encoding.UTF8.GetString(Get("/api/EvaluateStringFormula?interpreter=Javascript&formula=return+$prop('DataCorePlugin.CurrentGame')")).Trim().Trim('"');
                                    if (!string.IsNullOrWhiteSpace(cg)) game = cg;
                                }
                                catch (Exception e) when (e is WebException or IOException or InvalidOperationException) { }
                            }
                        }
                    }
                    finally { abDoc?.Dispose(); lbDoc?.Dispose(); }
                }
                Interlocked.Exchange(ref at, clock.ElapsedMilliseconds);
                online = true;
                awake.Set();
            }
            catch (Exception e) when (e is WebException or IOException or JsonException or InvalidOperationException) { online = e is JsonException; wait = 1500; }
            Thread.Sleep(Math.Max(5, wait - (int)(clock.ElapsedMilliseconds - start)));
        }
    }

    void Extras()
    {
        string of = "", question = "";
        int lbTick = 0;
        while (true)
        {
            Thread.Sleep(250);
            if (Last is null) continue;
            try
            {
                if (of != game) { of = game; question = Uri.EscapeDataString(TrofeoSimHub.Game.Of(of).Question()); }
                using var doc = JsonDocument.Parse(Get("/api/EvaluateStringFormula?interpreter=Javascript&formula=" + question));
                var d = new Dictionary<string, object>();
                foreach (var p in doc.RootElement.EnumerateObject())
                    if (p.Value.ValueKind == JsonValueKind.String) d[p.Name] = p.Value.GetString()!;
                    else if (Telemetry.Num(doc.RootElement, p.Name) is { } n) d[p.Name] = n;
                extra = d;
                if (lbTick++ % 4 == 0)
                    try { leaderboardRaw = Get("/Api/GetLeaderboarddata"); }
                    catch (Exception e) when (e is WebException or IOException or InvalidOperationException) { }
            }
            // the board does without
            catch (Exception e) when (e is WebException or IOException or JsonException or InvalidOperationException) { Thread.Sleep(2000); }
        }
    }

    byte[] Get(string path)
    {
        var q = WebRequest.CreateHttp(root + path);
        q.Proxy = null;
        q.Timeout = q.ReadWriteTimeout = 2000;
        using var r = q.GetResponse();
        using var s = r.GetResponseStream();
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }
}
