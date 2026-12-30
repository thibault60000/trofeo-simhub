// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Globalization;
using System.Text.Json;

namespace TrofeoSimHub;

sealed record Rival(string Name, int Position, double? Gap, double Rating = 0, bool Pit = false);

// A car close on the track. X and Y: metres in SimHub's own axes, null when the game hides them
sealed record Close(string Id, string Name, string Class, bool Ahead, double? Distance, double? X, double? Y, double? Gap, double Rating, bool Pit, double? TrackPercent = null);

// One reading, in SimHub's names common to every game. Null: the game does not say it
sealed record Telemetry
{
    public string Game = "", Car = "", Track = "", TrackId = "", TrackConfig = "", Gear = "N";
    public double Speed, Rpm, MaxRpm = 8000, RedLine = 7600, Throttle, Brake, Clutch, TrackLength, TrackPercent;
    public double? CarX, CarZ;
    public double? Fuel, FuelPercent, FuelLaps, FuelPerLap, Water, Oil, Turbo, BrakeBias, Delta, GLat, GLong, Distance, TopSpeed, Air, Road, Strength;
    public string FuelUnit = "L";
    public int Tc, Abs, Map, Position, Cars, Lap, TotalLaps, Sector;
    public bool TcOn, AbsOn, Limiter, InPit, Invalid, Left, Right, Handbrake;
    public TimeSpan Current, Last, Best, TimeLeft;
    public double[] TyreTemp = new double[4], TyrePressure = new double[4], TyreWear = new double[4], BrakeTemp = new double[4]; // FL FR RL RR
    public string PressureUnit = "", Flag = "";
    public Rival? Ahead, Behind, Me;
    public Close[] Near = [];
    public string Class = "";
    public bool SpotLeft, SpotRight, Race;
    public int SpotLeftCount, SpotRightCount;
    public Rival[] Before = [], After = []; // on the track, nearest first
    public Dictionary<string, object> Extra = [];

    public bool HasLaps => Current > TimeSpan.Zero || Last > TimeSpan.Zero || Best > TimeSpan.Zero;
    public double? X(string k) => Extra.TryGetValue(k, out var v) && v is double d ? d : null;
    public string? Word(string k) => Extra.TryGetValue(k, out var v) ? v is double d ? d.ToString("0", CultureInfo.InvariantCulture) : v as string : null;

    // fuel to add to see the flag; null when unknown
    public double? ToFinish
    {
        get
        {
            if (Fuel is null || FuelPerLap is not > 0) return null;
            var lap = Best > TimeSpan.Zero ? Best : Last;
            double laps = TotalLaps > 0 ? TotalLaps - Lap + 1
                : TimeLeft > TimeSpan.Zero && TimeLeft < TimeSpan.FromDays(1) && lap > TimeSpan.Zero ? Math.Ceiling(TimeLeft.TotalSeconds / lap.TotalSeconds) + 1 : 0;
            return laps > 0 ? laps * FuelPerLap - Fuel : null;
        }
    }

    public static Telemetry? Parse(JsonElement root, Dictionary<string, object> extra, JsonElement? aheadBehind = null, JsonElement? leaderboard = null)
    {
        if (!root.TryGetProperty("NewData", out var d) || d.ValueKind != JsonValueKind.Object) return null;
        if (root.TryGetProperty("GameRunning", out var run) && run.ValueKind == JsonValueKind.False) return null;

        double? N(string k) => Num(d, k);
        double V(string k) => N(k) ?? 0;
        double? Pos(string k) => N(k) is > 0 and var v ? v : null;
        bool B(string k) => V(k) > 0;
        double E(string k) => extra.TryGetValue(k, out var v) && v is double x && x > 0 ? x : 0;
        // thresholds are in °C, whatever SimHub is set to
        bool f = Str(d, "TemperatureUnit").StartsWith("F", StringComparison.OrdinalIgnoreCase);
        double? Deg(string k) => Pos(k) is { } v ? f ? (v - 32) / 1.8 : v : null;
        double[] Four(string k) => [V(k + "FrontLeft"), V(k + "FrontRight"), V(k + "RearLeft"), V(k + "RearRight")];
        double[] FourDeg(string k) => [Deg(k + "FrontLeft") ?? 0, Deg(k + "FrontRight") ?? 0, Deg(k + "RearLeft") ?? 0, Deg(k + "RearRight") ?? 0];

        var max = Pos("CarSettings_MaxRPM") ?? Pos("MaxRpm") ?? 8000;
        var red = Pos("CarSettings_CurrentGearRedLineRPM") ?? Pos("CarSettings_RedLineRPM") ?? Pos("Redline") ?? max * .95;
        if (E("shift") is > 0 and var sl && sl < max) red = sl;
        var (carX, carZ) = Coords(d);
        double trackLen = Pos("TrackLength") ?? Pos("ReportedTrackLength") ?? 0;
        double trackPct = Pct(d, "TrackPositionPercent") ?? (trackLen > 0 && Pos("TrackPositionMeters") is { } pm ? Wrap01(pm / trackLen) : 0);
        string trackId = Str(d, "TrackIdWithConfig") is { Length: > 0 } tid ? tid
            : Str(d, "TrackId") is { Length: > 0 } tid2 ? tid2
            : Str(d, "TrackCode");
        var t = new Telemetry
        {
            Extra = extra, Game = Str(root, "GameName"), Car = Str(d, "CarModel"), Track = Str(d, "TrackName"),
            TrackId = trackId, TrackConfig = Str(d, "TrackConfig"), TrackLength = trackLen, TrackPercent = trackPct,
            CarX = carX, CarZ = carZ,
            Gear = Str(d, "Gear") is { Length: > 0 } g ? g : "N",
            Speed = V("SpeedKmh"), TopSpeed = Pos("MaxSpeedKmh"), Rpm = V("Rpms"), MaxRpm = max, RedLine = Math.Min(red, max),
            Throttle = V("Throttle") / 100, Brake = V("Brake") / 100, Clutch = V("Clutch") / 100,
            Fuel = Pos("Fuel"), FuelPercent = Pos("FuelPercent"),
            FuelLaps = E("fuelLaps") is > 0 and var fl ? fl : Pos("EstimatedFuelRemaingLaps"), FuelPerLap = E("perLap") is > 0 and var pl ? pl : null,
            FuelUnit = Str(d, "FuelUnit").StartsWith("Gal", StringComparison.OrdinalIgnoreCase) ? "gal" : "L",
            Water = Deg("WaterTemperature"), Oil = Deg("OilTemperature"), Turbo = Pos("MaxTurbo") is null ? Pos("Turbo") : N("Turbo"),
            BrakeBias = Pos("BrakeBias"), Delta = N("DeltaToSessionBest") ?? (extra.TryGetValue("delta", out var dl) && dl is double and not 0d ? (double)dl : N("DeltaToAllTimeBest")),
            GLat = N("AccelerationSway") / 9.81, GLong = N("AccelerationSurge") / 9.81, Distance = Pos("SessionOdo"),
            Air = Deg("AirTemperature"), Road = Deg("RoadTemperature"),
            Tc = (int)Math.Max(V("TCLevel"), E("tc")), Abs = (int)Math.Max(V("ABSLevel"), E("abs")), Map = (int)Math.Max(V("EngineMap"), E("map")),
            TcOn = B("TCActive"), AbsOn = B("ABSActive"), Left = B("TurnIndicatorLeft"), Right = B("TurnIndicatorRight"), Handbrake = B("Handbrake"),
            Limiter = B("PitLimiterOn"), InPit = B("IsInPitLane") || B("IsInPit"), Invalid = Is(d, "LapInvalidated"),
            Position = (int)V("Position"), Cars = (int)V("OpponentsCount"),
            Lap = (int)V("CurrentLap"), TotalLaps = (int)V("TotalLaps"), Sector = (int)V("CurrentSectorIndex"),
            Current = Time(d, "CurrentLapTime"), Last = Time(d, "LastLapTime"), Best = Time(d, "BestLapTime"), TimeLeft = Time(d, "SessionTimeLeft"),
            TyreTemp = FourDeg("TyreTemperature"), TyrePressure = Four("TyrePressure"), TyreWear = Four("TyreWear"), BrakeTemp = FourDeg("BrakeTemperature"),
            PressureUnit = Str(d, "TyrePressureUnit").ToLowerInvariant(),
            Flag = Flags.FirstOrDefault(x => B("Flag_" + x)) ?? "",
        };

        JsonElement oppList = default;
        bool hasOppList = leaderboard is { ValueKind: JsonValueKind.Object } lb && lb.TryGetProperty("Opponents", out oppList) && oppList.ValueKind == JsonValueKind.Array
            || d.TryGetProperty("Opponents", out oppList) && oppList.ValueKind == JsonValueKind.Array;
        if (hasOppList)
        {
            double sum = 0; int rated = 0;
            string cls = "";
            foreach (var o in oppList.EnumerateArray())
                if (o.ValueKind == JsonValueKind.Object && Is(o, "IsPlayer"))
                {
                    t.Me = Car_(o, null);
                    t.Class = cls = Str(o, "CarClass");
                    // several classes: the fight is in one's own
                    if (Is(d, "HasMultipleClassOpponents") && Num(o, "PositionInClass") is > 0 and var pc) { t.Position = (int)pc; t.Cars = (int)V("PlayerClassOpponentsCount"); }
                }
            bool many = cls != "" && Is(d, "HasMultipleClassOpponents");
            foreach (var o in oppList.EnumerateArray())
            {
                if (o.ValueKind != JsonValueKind.Object || many && Str(o, "CarClass") != cls) continue;
                if (Num(o, "IRacing_IRating") is > 10 and var ir) { sum += Math.Exp(-ir / Br); rated++; }
                var p = (int)(Num(o, many ? "PositionInClass" : "Position") ?? 0);
                if (Is(o, "IsPlayer") || p <= 0 || t.Position <= 0) continue;
                if (p == t.Position - 1) t.Ahead = Car_(o, "GaptoPlayer", p); else if (p == t.Position + 1) t.Behind = Car_(o, "GaptoPlayer", p);
            }
            if (rated > 1) t.Strength = Br * Math.Log(rated / sum);
        }

        if (aheadBehind is { ValueKind: JsonValueKind.Object } ab && ab.TryGetProperty("Opponents", out var abList) && abList.ValueKind == JsonValueKind.Array)
        {
            var before = new List<Rival>();
            var after = new List<Rival>();
            var near = new List<Close>();
            bool seenPlayer = false;
            foreach (var o in abList.EnumerateArray())
            {
                if (o.ValueKind != JsonValueKind.Object) continue;
                if (Is(o, "IsPlayer"))
                {
                    seenPlayer = true;
                    t.Me ??= Car_(o, null);
                    if (t.Class == "") t.Class = Str(o, "CarClass");
                    continue;
                }
                // In SimHub Getaheadbehinddata: ahead has TrackPositionPercentToPlayer > 0 or RelativeDistanceToPlayer < 0 (and appears before IsPlayer)
                bool ahead = Num(o, "TrackPositionPercentToPlayer") is { } dp && dp != 0 ? dp > 0
                    : Num(o, "RelativeDistanceToPlayer") is { } rd && rd != 0 ? rd < 0
                    : !seenPlayer;
                var riv = Car_(o, "RelativeGapToPlayer");
                if (ahead) before.Add(riv); else after.Add(riv);
                if (MakeClose(o, ahead, trackLen, t.Speed) is { } cl) near.Add(cl);
            }
            t.Before = before.OrderBy(r => r.Gap ?? 999).Take(2).ToArray();
            t.After = after.OrderBy(r => r.Gap ?? 999).Take(2).ToArray();
            t.Near = [.. near];
        }
        else
        {
            t.Before = Next(d, "OpponentsAheadOnTrack");
            t.After = Next(d, "OpponentsBehindOnTrack");
            t.Near = [.. Around(d, "OpponentsAheadOnTrack", true, trackLen, t.Speed), .. Around(d, "OpponentsBehindOnTrack", false, trackLen, t.Speed)];
        }
        t.Me ??= new(Str(d, "PlayerName") is { Length: > 0 } pn ? pn : I18n.T("demo.me"), t.Position, null);
        t.SpotLeftCount = (int)V("SpotterCarLeft");
        t.SpotRightCount = (int)V("SpotterCarRight");
        t.SpotLeft = t.SpotLeftCount > 0;
        t.SpotRight = t.SpotRightCount > 0;
        var kind = Str(d, "SessionTypeName");
        t.Race = kind == "" || kind.IndexOf("race", StringComparison.OrdinalIgnoreCase) >= 0 || kind.IndexOf("course", StringComparison.OrdinalIgnoreCase) >= 0;
        return t;
    }

    static readonly double Br = 1600 / Math.Log(2);
    static readonly string[] Flags = ["Black", "Checkered", "Yellow", "Orange", "Blue", "White"];

    static double Wrap01(double v) => ((v % 1) + 1) % 1;

    static double? Pct(JsonElement e, string k) => Num(e, k) is { } v ? Wrap01(v > 1.001 ? v / 100 : v) : null;

    static (double? X, double? Z) Coords(JsonElement d)
    {
        // Prefer RelativeCarCoordinates first: in iRacing CarCoordinates is [lapPct, 0, 0] while RelativeCarCoordinates is real metres
        foreach (var k in new[] { "RelativeCarCoordinates", "CarCoordinates" })
            if (d.TryGetProperty(k, out var a) && a.ValueKind == JsonValueKind.Array && a.GetArrayLength() >= 3)
            {
                double x = a[0].ValueKind == JsonValueKind.Number ? a[0].GetDouble() : double.NaN;
                double z = a[2].ValueKind == JsonValueKind.Number ? a[2].GetDouble() : double.NaN;
                if (!double.IsNaN(x) && !double.IsNaN(z) && (Math.Abs(x) > 1.5 || Math.Abs(z) > 1.5)) return (x, z);
            }
        return (null, null);
    }

    static Close? MakeClose(JsonElement o, bool ahead, double trackLen, double speedKmh)
    {
        double? dist = Num(o, "RelativeDistanceToPlayer") is { } v ? Math.Abs(v) : null, x = null, y = null;
        double? gap = Num(o, "RelativeGapToPlayer") is { } g ? Math.Abs(g) : null;
        if (dist is null && Num(o, "TrackPositionPercentToPlayer") is { } dp && trackLen > 0)
        {
            double f = Math.Abs(dp);
            if (f > .5) f = 1 - f;
            dist = f * trackLen;
        }
        if (dist is null && gap is { } rg && speedKmh > 15) dist = rg * (speedKmh / 3.6);
        if (o.TryGetProperty("RelativeCoordinatesToPlayer", out var p) && p.ValueKind == JsonValueKind.Object) { x = Num(p, "X"); y = Num(p, "Y"); }
        // In iRacing RelativeCoordinatesToPlayer is in lap-percent units (0..0.5), NOT metres: ignore when clearly non-metric
        if (x is { } rx && y is { } ry && (rx == 0 && ry == 0 || dist is > 3 && Math.Sqrt(rx * rx + ry * ry) < dist.Value * .25)) x = y = null;
        if (dist is null && y is null || (y is { } far ? Math.Abs(far) : dist) > 120) return null;
        var id = Str(o, "Id") is { Length: > 0 } i ? i : Str(o, "CarNumber") + Str(o, "Name");
        bool pit = Is(o, "IsCarInPitLane") || Is(o, "IsCarInPit") || Is(o, "IsCarInGarage");
        double ir = Num(o, "IRacing_IRating") is > 10 and var r ? r : 0;
        return new(id, Str(o, "Name"), Str(o, "CarClass"), ahead, dist, x, y, gap, ir, pit, Pct(o, "TrackPositionPercent"));
    }

    static IEnumerable<Close> Around(JsonElement d, string k, bool ahead, double trackLen, double speedKmh)
    {
        if (!d.TryGetProperty(k, out var a) || a.ValueKind != JsonValueKind.Array) yield break;
        foreach (var o in a.EnumerateArray())
        {
            if (o.ValueKind != JsonValueKind.Object || Is(o, "IsPlayer")) continue;
            if (MakeClose(o, ahead, trackLen, speedKmh) is { } cl) yield return cl;
        }
    }

    static Rival[] Next(JsonElement d, string k) => !d.TryGetProperty(k, out var a) || a.ValueKind != JsonValueKind.Array ? []
        : a.EnumerateArray().Where(o => o.ValueKind == JsonValueKind.Object && !Is(o, "IsPlayer")).Select(o => Car_(o, "RelativeGapToPlayer")).OrderBy(r => r.Gap ?? 999).Take(2).ToArray();

    static Rival Car_(JsonElement o, string? gap, int place = 0) => new(Str(o, "Name"), place > 0 ? place : (int)(Num(o, "Position") ?? 0),
        gap is not null && Num(o, gap) is { } g ? Math.Abs(g) : null, Num(o, "IRacing_IRating") is > 10 and var r ? r : 0, Is(o, "IsCarInPitLane") || Is(o, "IsCarInPit"));

    public static double? Num(JsonElement e, string k)
    {
        if (!e.TryGetProperty(k, out var v)) return null;
        return v.ValueKind switch
        {
            JsonValueKind.Number when v.GetDouble() is var x && !double.IsNaN(x) && !double.IsInfinity(x) => x,
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            _ => null, // null, or "NaN"
        };
    }
    static bool Is(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
    public static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
    static TimeSpan Time(JsonElement e, string k) =>
        TimeSpan.TryParse(Str(e, k), CultureInfo.InvariantCulture, out var t) && t > TimeSpan.Zero ? t : TimeSpan.Zero;

    // a made-up drive, to see a screen without its game
    public static Telemetry Demo(string scene, double s)
    {
        var cut = scene.IndexOf(':');
        return cut < 0 ? Drive(scene, s) : Play(Drive(scene.Substring(0, cut), s), scene.Substring(cut + 1), s);
    }

    // the events, played in a loop
    static Telemetry Play(Telemetry t, string what, double s)
    {
        t = t with { Flag = "", Race = true, Speed = 205 + 12 * Math.Sin(s / 3) };
        switch (what)
        {
            case "duel":
            case "radar":
                double k = s % 14;
                // comes back from 20 m behind, pulls out to the left, stays beside, then passes
                double y = k < 5 ? -20 + 16 * (k / 5) : k < 9 ? -4 + 6 * ((k - 5) / 4) : 2 + 4 * (k - 9);
                double x = -3.3 * Math.Max(0, Math.Min(1, (y + 16) / 10)) * (y > 12 ? Math.Max(0, 1 - (y - 12) / 10) : 1);
                bool blind = t.Game == "iracing";
                int hand = t.Game == "acc" || blind ? 1 : -1;
                string cls = t.Game == "lmu" ? "Hypercar" : t.Game == "beamng" ? "" : "GT3";
                Close Car(string n, double cy, double cx, double r) => new(n, n, cls, cy > 0, Math.Abs(cy), blind ? null : cx * hand, blind ? null : cy, Math.Abs(cy) / 57, r, false);
                bool sl = Math.Abs(y) < 4.5 && hand > 0, sr = Math.Abs(y) < 4.5 && hand < 0;
                return t with { Class = cls, SpotLeft = sl, SpotRight = sr, SpotLeftCount = sl ? 1 : 0, SpotRightCount = sr ? 1 : 0, Near = [Car("J. Carter", y, x, 2188), Car("M. Laurent", 15 + 3 * Math.Sin(s), .6, 2650), Car("A. Rossi", k < 8 ? -20 + 11 * Math.Max(0, Math.Min(1, (k - 2) / 6)) : -9 - 2.5 * (k - 8), 3.1 * Math.Max(0, Math.Min(1, (k - 4) / 2)), 2042)] };
            case "devant":
                // approaching a slower car ahead from 20 m, then passing it on the right
                double ka = s % 11;
                double ya = ka < 4.5 ? 20 - 15 * (ka / 4.5) : ka < 7.5 ? 5 - 10 * ((ka - 4.5) / 3.0) : -5 - 4 * (ka - 7.5);
                double xa = 3.2 * Math.Max(0, Math.Min(1, (12 - ya) / 7)) * (ya < -10 ? Math.Max(0, 1 - (-10 - ya) / 8) : 1);
                bool blindA = t.Game == "iracing";
                Close Front(string n, double cy, double cx, double r) => new(n, n, "GT3", cy > 0, Math.Abs(cy), blindA ? null : cx, blindA ? null : cy, Math.Abs(cy) / 57, r, false);
                bool srA = Math.Abs(ya) < 4.5;
                return t with { Class = "GT3", SpotRight = srA, SpotRightCount = srA ? 1 : 0, Near = [Front("M. Laurent", ya, xa, 2650)] };
            case "stands": return t with { InPit = true, Limiter = true, Speed = 60, Gear = "2", Rpm = 4100, Throttle = .3, Brake = 0 };
            case "tour": return s % 9 < 1 ? t : t with { Last = TimeSpan.FromSeconds(91.342), Best = TimeSpan.FromSeconds(91.342), Lap = 8 };
            case "place": return (int)(s / 6) % 2 == 0 ? t : t with { Position = 3 };
            case "reglage": return t with { Tc = (int)(s / 3) % 2 == 0 ? 4 : 5, BrakeBias = (int)(s / 6) % 2 == 0 ? 54.5 : 54.2 };
            case "essence": return t with { FuelLaps = s % 9 < 1 ? 3 : 1.9, Fuel = s % 9 < 1 ? 8.6 : 5.4, FuelPercent = 8 };
            case "incident":
                var exInc = new Dictionary<string, object>(t.Extra) { ["incidents"] = s % 8 < 1.2 ? 4d : 6d, ["incidentMax"] = "17" };
                return t with { Extra = exInc };
            case "depart":
                double dp = s % 8;
                double launchSpd = dp < 5 ? 0 : (dp - 5) * 28;
                double launchRpm = dp < 5 ? 4800 + 700 * Math.Sin(dp * 3) : 5200 + (dp - 5) * 900;
                return t with { Lap = 0, Race = true, Speed = launchSpd, Gear = "1", Rpm = launchRpm, Throttle = dp < 5 ? .68 + .15 * Math.Sin(dp * 3) : 1, Clutch = dp < 5 ? .92 : Math.Max(0, 1 - (dp - 5) * 1.4), Brake = dp < 2 ? .5 : 0 };
            case "drapeau":
                return t with { Flag = ((int)(s / 4) % 2 == 0) ? "Yellow" : "Blue" };
            case "aides":
                return t with { AbsOn = (int)(s / 2) % 2 == 0, TcOn = (int)(s / 2) % 2 == 1, Brake = (int)(s / 2) % 2 == 0 ? .85 : 0, Throttle = (int)(s / 2) % 2 == 1 ? .95 : 0 };
            case "sprint":
                double w = s % 22;
                double v = w < 1 ? 0 : w < 15 ? 265 * (1 - Math.Exp(-(w - 1) / 7.5)) : 0;
                return t with { Speed = v, Throttle = w < 15 ? 1 : 0, Brake = 0, Gear = w < 1 ? "1" : Math.Min(6, 1 + (int)(v / 45)).ToString(), Rpm = w is < 1 or >= 15 ? 1100 : 4500 + v % 45 * 75 };
        }
        return t;
    }

    static Telemetry Drive(string game, double s)
    {
        double lap = s % 92, cycle = s % 5 / 5;
        int gear = 2 + (int)(s / 5) % 5;
        bool braking = s % 25 > 22, road = game == "beamng";
        double Wave(double period, double phase = 0) => Math.Sin(s / period * Math.PI * 2 + phase);
        var t = new Telemetry
        {
            Game = game, Car = road ? "ETK 800" : I18n.T("demo.car"), Track = road ? I18n.T("demo.italy") : I18n.T("demo.track"),
            TrackId = road ? "" : "demo", TrackLength = 2400, TrackPercent = (s % 68) / 68,
            Gear = gear.ToString(), Rpm = 4300 + cycle * 3900, MaxRpm = 8500, RedLine = 8000,
            Speed = 38 * gear + cycle * 38, Throttle = braking ? 0 : .7 + .3 * Wave(3), Brake = braking ? .8 : 0,
            Fuel = 41.6 - s % 600 / 60, FuelPercent = 58, Water = 91 + 2 * Wave(20), Oil = 104 + 2 * Wave(26), Turbo = 1.1 + .3 * Wave(4),
            GLat = 1.2 * Wave(7), GLong = .8 * Wave(4), Distance = 12400 + s * 40, TopSpeed = 231, Air = 24, Road = 33,
            Left = road && s % 20 < 6, AbsOn = braking, BrakeTemp = [430 + 60 * Wave(9), 445, 350, 362],
        };
        if (road) return t;
        t = t with
        {
            FuelLaps = 14.2, FuelPerLap = 2.86, Current = TimeSpan.FromSeconds(lap), Last = TimeSpan.FromSeconds(92.418), Best = TimeSpan.FromSeconds(91.873),
            Delta = .35 * Wave(18), Position = 4, Cars = 22, Lap = 7, TotalLaps = 24, Sector = 1 + (int)(lap / 31) % 3, Tc = 4, Abs = 3, Map = 2, Strength = 2431,
            BrakeBias = 54.5, TyreTemp = [84 + 3 * Wave(9), 88, 97, 109], TyrePressure = [26.4, 26.6, 25.7, 27.3], PressureUnit = "psi",
            TyreWear = [96, 95, 93, 91], Flag = s % 40 > 34 ? "Yellow" : "",
            Me = new(I18n.T("demo.me"), 4, null, 2310), Ahead = new("M. Laurent", 3, 1.284 + .2 * Wave(15)), Behind = new("J. Carter", 5, .642),
            Before = [new("M. Laurent", 3, 1.3 + .2 * Wave(15), 2650), new("P. Novak", 2, 3.8, 2904)], After = [new("J. Carter", 5, .6, 2188), new("A. Rossi", 6, 2.1, 2042)],
            Near = [new("demo-ahead", "M. Laurent", "GT3", true, 108, null, null, 1.9, 2650, false, (t.TrackPercent + .045) % 1)],
            Extra = new() { ["incidents"] = 4d, ["incidentMax"] = "17", ["tcCut"] = 2d, ["ve"] = .634, ["soc"] = .5 + .3 * Wave(11), ["regen"] = 120d,
                ["rain"] = 0d, ["rain10"] = 1d, ["rain30"] = 3d, ["grip"] = 2d, ["pad0"] = 24.1, ["pad1"] = 24.0, ["pad2"] = 26.3, ["pad3"] = 26.2 },
        };
        return t;
    }
}
