// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

namespace TrofeoSimHub;

sealed class Views
{
    public bool Duel { get; set; } = true;
    public bool Always { get; set; }
    public int DuelMeters { get; set; } = 20;
    public bool Pit { get; set; } = true;
    public bool Lap { get; set; } = true;
    public bool Place { get; set; } = true;
    public bool Setting { get; set; } = true;
    public bool Fuel { get; set; } = true;
    public bool Incident { get; set; } = true;
    public bool Flags { get; set; } = true;
    public bool Launch { get; set; } = true;
    public bool AidsFlash { get; set; } = true;
    public bool Sprint { get; set; } = true;

    public static readonly Views All = new();
    public static readonly Views AllAlways = new() { Always = true };
}

// A message over one side of the screen; gear and speed in the middle are never hidden
sealed class Card(string kind, double from, double lasts)
{
    public string Kind = kind, Title = "", Big = "", Small = "";
    public int Mood; // -1 bad, 0 plain, 1 good, 2 record
    public double From = from, Until = from + lasts;
    // 0 to 1: slides in, stays, slides out
    public double In(double now) => Math.Max(0, Math.Min(1, Math.Min((now - From) / .22, (Until - now) / .22)));
}

// A car around, smoothed. Metres: Long is ahead, Lat is to the right
sealed class Around(string id)
{
    public string Id = id, Name = "", Class = "";
    public double Long, Lat, Raw, RawAt, Closing, Seen, Rating;
    public double? Gap;
    public bool Sided, Exact; // Exact: the game gives the position, not only the side
    public double LatSpeed;
    public double Target;
    public int Came; // where it was before being beside: -1 behind, 1 ahead
}

// Watches the readings and decides what deserves the screen
sealed class Director(Dictionary<string, int> sides)
{
    public readonly Dictionary<string, Around> Cars = [];
    public Around? Focus;
    public Card? Left, Right;
    public string DuelTitle = "";
    public int DuelMood, Side; // Side: -1 a car on the left, 1 on the right, 0 none or unknown, 2 both
    public double Roll; // metres driven, to move the road
    public double PitSince = -1;

    Telemetry? was;
    double at = -1, duelLast = -100, duelFrom, duelK, pitK, launchK, placeAt, passedAt = -100;
    string passed = "";
    int place;
    bool duel, low, launching;
    // votes on the meaning of SimHub's axes, that depend on the game
    int voteX, voteY;
    string game = "";
    readonly Queue<(double At, double Speed)> speeds = new();
    double sprintFrom = -1, sprintDist, sprintAt; string sprint100 = "", sprint200 = "", sprint400 = "";

    // every way known, for the demos
    public static Director ForDemo() => new(TrofeoSimHub.Game.All.ToDictionary(g => g.Key, _ => 1));

    public double DuelIn => Ease(duelK);
    public double PitIn => Ease(pitK);
    public double LaunchIn => Ease(launchK);
    public bool Moving(double now) => duelK > 0 || pitK is > 0 and < 1 || launchK is > 0 and < 1 || Left is not null || Right is not null;
    static double Ease(double k) => k * k * (3 - 2 * k);

    public void Update(Telemetry t, double now, Views v, double fuelLaps)
    {
        double dt = at < 0 ? 0 : Math.Min(.2, now - at);
        at = now;
        if (t.Game != game || was is not null && t.Car != was.Car) { game = t.Game; was = null; Cars.Clear(); Focus = null; voteX = voteY = 0; low = false; place = 0; speeds.Clear(); }
        Roll += t.Speed / 3.6 * dt;

        bool fresh = !ReferenceEquals(t, was);
        if (fresh) Track(t, now);
        Smooth(dt, now);
        Duel(t, now, v);
        if (fresh && was is not null) Compare(was, t, now, v, fuelLaps);
        if (fresh) { if (v.Sprint) Sprint(t, now); was = t; }

        if (t.InPit) { if (PitSince < 0) PitSince = now; } else PitSince = -1;
        bool pit = v.Pit && PitSince >= 0 && now - PitSince > .4;
        if (v.Launch && t.Race && !t.InPit && t.Speed < 5 && t.Rpm > 400 && t.Lap <= 1 && t.Gear is "1" or "N" or "0") launching = true;
        else if (!v.Launch || t.InPit || t.Speed > 42 || t.Lap > 1) launching = false;
        pitK = Step(pitK, pit, dt);
        launchK = Step(launchK, launching && !pit, dt);
        duelK = Step(duelK, duel && !pit && !launching, dt);
        if (Left is not null && now >= Left.Until) Left = null;
        if (Right is not null && now >= Right.Until) Right = null;
    }

    static double Step(double k, bool on, double dt) => on ? Math.Min(1, k + dt / .3) : Math.Max(0, k - dt / .3);

    // ---------------------------------------------------------------- the cars around

    void Track(Telemetry t, double now)
    {
        bool one = t.SpotLeft != t.SpotRight;
        var beside = t.Near.Where(c => c.X is not null && Math.Abs(c.Y ?? 99) < 6).OrderBy(c => Math.Abs(c.X!.Value) + Math.Abs(c.Y!.Value)).FirstOrDefault();
        if (one && beside?.X is { } bx && Math.Abs(bx) is > 1 and < 8) voteX = Limit(voteX + Math.Sign(bx) * (t.SpotLeft ? -1 : 1));
        foreach (var c in t.Near) if (c.Y is { } y && Math.Abs(y) > 8 && c.Distance is > 8 and < 80) voteY = Limit(voteY + Math.Sign(y) * (c.Ahead ? 1 : -1));
        if (Math.Abs(voteX) >= 10) lock (sides) sides[game] = Math.Sign(voteX);
        int sx; lock (sides) sides.TryGetValue(game, out sx);
        int sy = voteY < -5 ? -1 : 1;

        foreach (var c in t.Near)
        {
            // coordinates when the game gives them, else the distance along the track
            double? along = c.Y is { } y ? y * sy : c.Distance is { } d ? d * (c.Ahead ? 1 : -1) : null;
            if (along is not { } l || Math.Abs(l) > 90 || c.Pit) continue;
            if (!Cars.TryGetValue(c.Id, out var a) || now - a.Seen > 1.5 || Math.Abs(l - a.Raw) > 25) Cars[c.Id] = a = new Around(c.Id) { Raw = l, Long = l, RawAt = now };
            // the same distance again is an old reading, not a car at our very speed
            else if (now - a.RawAt > .02 && (l != a.Raw || now - a.RawAt > .3))
            {
                double step = now - a.RawAt, speed = (l - a.Raw) / step;
                // a jump is the track position being corrected, not a car
                if (Math.Abs(speed) < 80) a.Closing += (speed - a.Closing) * (1 - Math.Exp(-step / .45));
                a.Raw = l; a.RawAt = now;
            }
            a.Seen = now; a.Name = c.Name; a.Class = c.Class; a.Rating = c.Rating; a.Gap = c.Gap;
            a.Sided = a.Exact = c.X is not null && sx != 0;
            a.Target = a.Sided ? Math.Max(-5, Math.Min(5, c.X!.Value * sx)) : 0;
        }
        foreach (var k in Cars.Where(p => now - p.Value.Seen > .8).Select(p => p.Key).ToArray()) Cars.Remove(k);

        // the word of the spotter goes to the nearest car
        Side = t.SpotLeft && t.SpotRight ? 2 : t.SpotLeft ? -1 : t.SpotRight ? 1 : 0;
        var near = Cars.Values.OrderBy(a => Math.Abs(a.Raw)).FirstOrDefault();
        if (near is not null && Math.Abs(near.Raw) < 9 && Side is 1 or -1 && !near!.Sided) { near.Sided = true; near.Target = 3.2 * Side; }
    }

    static int Limit(int v) => Math.Max(-60, Math.Min(60, v));

    void Smooth(double dt, double now)
    {
        foreach (var a in Cars.Values)
        {
            double guess = a.Raw + a.Closing * Math.Min(.25, now - a.RawAt); // between two readings, it goes on
            a.Long += (guess - a.Long) * (1 - Math.Exp(-dt / .07));
            // a spring: a car changes lane, it does not jump
            double w = 6.5, x = w * dt, e = 1 / (1 + x + .48 * x * x + .235 * x * x * x), off = a.Lat - a.Target, k = (a.LatSpeed + w * off) * dt;
            a.LatSpeed = (a.LatSpeed - w * k) * e; a.Lat = a.Target + (off + k) * e;
        }
    }

    void Duel(Telemetry t, double now, Views v)
    {
        double trigger = Math.Max(8, Math.Min(50, v.DuelMeters));
        double maxDist = duel ? trigger + 3.0 : trigger; // configurable trigger (default 20 m, 3 m hysteresis to prevent flicker)
        Around? best = null; double score = double.MaxValue;
        foreach (var a in Cars.Values)
        {
            double d = Math.Abs(a.Long);
            if (d > maxDist) continue;
            if (t.Speed < 35 && Side == 0) continue; // standing start or slow queue
            if (d < score) { score = d; best = a; }
        }
        bool may = v.Duel && t.Speed > 30 && !t.InPit;
        if ((best is not null || Side != 0) && may)
        {
            if (!duel) duelFrom = now;
            duel = true; duelLast = now;
            if (best is not null && (now - passedAt > 2.0 || Focus is null)) Focus = best;
        }
        else if (may && v.Always)
        {
            if (!duel) duelFrom = now;
            duel = true;
            if (now - duelLast > 2.5) Focus = null;
        }
        else if (!may || now - duelLast > 1.2 && now - duelFrom > 1.8 && now - passedAt > 1.8) duel = false;
        if (Focus is null)
        {
            if (Side != 0) { DuelTitle = Side == 2 ? I18n.T("spot.threeWide") : Side < 0 ? (t.SpotLeftCount >= 2 ? I18n.T("spot.left2") : I18n.T("spot.left")) : (t.SpotRightCount >= 2 ? I18n.T("spot.right2") : I18n.T("spot.right")); DuelMood = -1; }
            return;
        }
        if (!Cars.ContainsKey(Focus.Id)) { if (duelK <= 0) Focus = null; return; }

        var f = Focus;
        int here = f.Long > 5.0 ? 1 : f.Long < -5.0 ? -1 : 0;
        if (here != 0)
        {
            if (f.Came == -here) { passed = here > 0 ? I18n.T("spot.passedYou") : I18n.T("spot.youPassed"); passedAt = now; DuelMood = here > 0 ? -1 : 1; }
            f.Came = here;
        }
        if (now - passedAt < 1.8) { DuelTitle = passed; return; }
        string where = Side == 2 ? I18n.T("spot.threeWide")
            : Side < 0 ? (t.SpotLeftCount >= 2 ? I18n.T("spot.left2") : I18n.T("spot.left"))
            : Side > 0 ? (t.SpotRightCount >= 2 ? I18n.T("spot.right2") : I18n.T("spot.right"))
            : f.Sided && Math.Abs(f.Lat) > 1.2 ? f.Lat < 0 ? I18n.T("spot.left") : I18n.T("spot.right") : "";
        DuelTitle = where != "" && (here == 0 || Side != 0) ? where
            : here == 0 ? I18n.T("spot.sideBySide")
            : here < 0 ? f.Closing > .8 ? (where == "" ? I18n.T("spot.closing") : I18n.T("spot.comingSide") + where) : I18n.T("spot.behind")
            : f.Closing < -.8 ? I18n.T("spot.catching") : I18n.T("spot.ahead");
        DuelMood = Side != 0 || here == 0 ? -1 : here < 0 ? f.Closing > .8 ? -1 : 0 : 1;
    }

    // ---------------------------------------------------------------- what changed since the last reading

    void Compare(Telemetry a, Telemetry b, double now, Views v, double fuelLaps)
    {
        if (v.Lap && b.Last != a.Last && b.Last > TimeSpan.Zero && !b.InPit)
        {
            bool record = b.Best > TimeSpan.Zero && b.Last <= b.Best;
            var to = record ? a.Best : b.Best; // a record is compared with the one it beats
            double? gap = to > TimeSpan.Zero && to != b.Last ? (b.Last - to).TotalSeconds : null;
            Left = new("tour", now, 6) { Title = record ? I18n.T("card.bestLap") : I18n.T("card.lapDone"), Big = Board.Clock(b.Last, 3), Mood = record ? 2 : 0,
                Small = gap is { } g ? g.ToString("+0.000;-0.000", System.Globalization.CultureInfo.InvariantCulture) + (record ? I18n.T("card.vsOld") : I18n.T("card.vsBest")) : "" };
        }
        if (v.Lap && b.Flag == "Checkered" && a.Flag != "Checkered" && b.Race && b.Position > 0)
            Left = new("arrivee", now, 12) { Title = I18n.T("card.finish"), Big = "P" + b.Position, Small = b.Cars > 1 ? I18n.T("launch.of") + b.Cars : "", Mood = b.Position <= 3 ? 2 : 0 };

        // a place counts once it holds a second: timing hesitates when two cars are level
        if (b.Position != a.Position) placeAt = now;
        if (place == 0) place = b.Position;
        else if (b.Position > 0 && b.Position != place && now - placeAt > 1)
        {
            if (v.Place && b.Race && Left is not { Kind: "tour" or "arrivee" })
                Left = new("place", now, 4) { Title = b.Position < place ? I18n.T("card.posGain") : I18n.T("card.posLost"), Big = "P" + b.Position, Small = I18n.T("card.wasPos") + place, Mood = b.Position < place ? 1 : -1 };
            place = b.Position;
        }

        if (v.Setting && !b.InPit && a.Extra.Count > 0 == b.Extra.Count > 0)
        {
            void Changed(string name, double x, double y, string f)
            {
                if (x > 0 && y >= 0 && Math.Abs(x - y) > .04)
                    Right = new("reglage", now, 2.2) { Title = name, Big = y.ToString(f, System.Globalization.CultureInfo.InvariantCulture), Small = (y > x ? "+" : "-") + Math.Abs(y - x).ToString(f, System.Globalization.CultureInfo.InvariantCulture), Mood = y > x ? 1 : -1 };
            }
            Changed(I18n.T("card.tc"), a.Tc, b.Tc, "0");
            Changed("ABS", a.Abs, b.Abs, "0");
            Changed(I18n.T("card.map"), a.Map, b.Map, "0");
            Changed(I18n.T("hud.tcCut"), a.X("tcCut") ?? 0, b.X("tcCut") ?? 0, "0");
            Changed(I18n.T("card.brakeBias"), a.BrakeBias ?? 0, b.BrakeBias ?? 0, "0.0");
        }

        if (b.FuelLaps is { } l)
        {
            if (v.Fuel && !low && l < fuelLaps && !b.InPit)
                Right = new("essence", now, 6) { Title = I18n.T("card.lowFuel"), Big = l.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Small = I18n.T("card.lapsLeft"), Mood = -1 };
            // back above by a margin only: around the limit it would ring at each corner
            if (l < fuelLaps) low = true; else if (l > fuelLaps + .7) low = false;
        }

        // Incident counter jump (iRacing / LMU track limits) or Slow-down penalty
        if (v.Incident && a.Extra.Count > 0 && b.Extra.Count > 0)
        {
            double incA = a.X("incidents") ?? 0, incB = b.X("incidents") ?? 0;
            if (incB > incA && incB - incA <= 8)
            {
                double max = double.TryParse(b.Word("incidentMax"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 0;
                double left = max > 0 ? Math.Max(0, max - incB) : 0;
                Right = new("incident", now, 3.8)
                {
                    Title = $"{I18n.T("card.incident")} +{(incB - incA):0}x",
                    Big = max > 0 ? $"{incB:0}x/{max:0}" : $"{incB:0}x",
                    Small = max > 0 ? (left <= 0 ? I18n.T("card.dq") : $"{left:0}x{I18n.T("card.beforeDq")}") : I18n.T("card.trackLimits"),
                    Mood = -1,
                };
            }
            if ((b.X("slowdown") ?? 0) > .5 && (a.X("slowdown") ?? 0) <= .5)
                Left = new("incident", now, 4.5) { Title = I18n.T("card.penalty"), Big = "SLOW DOWN", Small = I18n.T("card.slowDownDesc"), Mood = -1 };
        }
    }

    // Tracks standing-start acceleration (0-100, 0-200, 400 m) and hard impacts for free-roam / road sims
    void Sprint(Telemetry t, double now)
    {
        if (t.HasLaps && TrofeoSimHub.Game.Of(t.Game).Key != "beamng") return;
        double before = speeds.Count > 0 ? speeds.Last().Speed : t.Speed, last = speeds.Count > 0 ? speeds.Last().At : now;
        speeds.Enqueue((now, t.Speed));
        while (speeds.Count > 2 && now - speeds.Peek().At > .14) speeds.Dequeue();
        var (t0, s0) = speeds.Peek();
        if (now - t0 is > .06 and < .3 && (s0 - t.Speed) / 3.6 / (now - t0) > 8 * 9.81 && Right is not { Kind: "choc" })
        {
            Right = new("choc", now, 5) { Title = I18n.T("card.shock"), Big = "-" + (s0 - t.Speed).ToString("0"), Small = I18n.T("card.shockDesc") + s0.ToString("0"), Mood = -1 };
            sprintFrom = -1;
            if (Left is { Kind: "sprint" }) Left.Until = Math.Min(Left.Until, now + .3);
            return;
        }
        if (t.Speed < 1.5) { sprintFrom = now; sprintAt = now; sprintDist = 0; sprint100 = sprint200 = sprint400 = ""; return; }
        if (sprintFrom < 0) return;
        double from = sprintDist;
        sprintDist += (t.Speed + before) / 7.2 * (now - last);
        string When(double x0, double x1, double aim) => (last + (now - last) * (x1 > x0 ? (aim - x0) / (x1 - x0) : 1) - sprintFrom).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        if (sprint100 == "" && t.Speed >= 100) sprint100 = When(before, t.Speed, 100);
        if (sprint200 == "" && t.Speed >= 200) sprint200 = When(before, t.Speed, 200);
        if (sprint400 == "" && sprintDist >= 400) sprint400 = When(from, sprintDist, 400);
        // town driving is no sprint
        bool gone = t.Throttle < .6 && now - sprintAt > .9 || t.Brake > .1 || now - sprintFrom > 45;
        if (t.Throttle >= .6) sprintAt = now;
        if (gone || t.Speed > 25 && now - sprintFrom > 6 && sprint100 == "" && Left is not { Kind: "sprint" })
        {
            sprintFrom = -1;
            if (Left is { Kind: "sprint" }) Left.Until = now + (sprint100 == "" ? .3 : 6);
            return;
        }
        if (t.Speed > 25)
        {
            if (Left is not { Kind: "sprint" }) Left = new("sprint", now, 60) { Title = I18n.T("card.sprint") };
            Left.Until = now + 60;
            Left.Big = sprint100; Left.Small = sprint200 + "|" + sprint400 + "|" + (now - sprintFrom).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
