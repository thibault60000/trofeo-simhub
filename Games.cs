// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

namespace TrofeoSimHub;

// What one game shows: four columns around the middle, the rev bar above
sealed class Screen
{
    public string[] Blocks { get; set; } = ["chrono", "course", "pneus", "carburant"];
    public string Center { get; set; } = "rapport";
    public string Bar { get; set; } = "leds";
    public string DuelStyle { get; set; } = ""; // "3d", "spotter", "aucune" (empty => game's default)
    public string Accent { get; set; } = "#8A94A3";
    public int TyreCold { get; set; } = 65;
    public int TyreHot { get; set; } = 105;
    public double PressureLow { get; set; }
    public double PressureHigh { get; set; }
    public double FuelLaps { get; set; } = 2;

    public Screen Copy() { var s = (Screen)MemberwiseClone(); s.Blocks = (string[])Blocks.Clone(); return s; }
}

// Extras: values SimHub keeps apart from the ones common to every game. Each one is read alone, so a value gone after
// an update of the game takes nothing else with it. "r" is SimHub's raw data
sealed record Game(string Key, string Title, string[] Names, Screen Default, (string Key, string Js)[] Extras)
{
    public string DisplayTitle => Key switch
    {
        "rally" => I18n.T("game.rally"),
        "autre" => I18n.T("game.other"),
        _ => Title,
    };

    public static readonly (string Key, string Title)[] Blocks =
    [
        ("carte", "block.carte"), ("chrono", "block.chrono"), ("course", "block.course"), ("relatif", "block.relatif"), ("pneus", "block.pneus"),
        ("freins", "block.freins"), ("carburant", "block.carburant"), ("electronique", "block.electronique"), ("energie", "block.energie"),
        ("session", "block.session"), ("meteo", "block.meteo"), ("moteur", "block.moteur"), ("trajet", "block.trajet"),
        ("force", "block.force"), ("voyants", "block.voyants"),
    ];
    public static readonly (string Key, string Title)[] Centers =
        [("rapport", "center.rapport"), ("vitesse", "center.vitesse"), ("compteur", "center.compteur")];
    public static readonly (string Key, string Title)[] Bars =
        [("leds", "bar.leds"), ("centre", "bar.centre"), ("points", "bar.points"), ("aucune", "bar.aucune")];
    public static readonly (string Key, string Title)[] DuelStyles =
        [("spotter", "duel.spotter"), ("3d", "duel.3d"), ("aucune", "duel.aucune")];

    public static (string Key, string Title)[] Localized((string Key, string Title)[] list) =>
        list.Select(x => (x.Key, I18n.T(x.Title))).ToArray();

    static (string, string)[] Kunos(string g, string p) =>
    [
        ("tcCut", $"{g}.TCCut"), ("map", $"{g}.EngineMap"), ("rain", $"{g}.rainIntensity"), ("rain10", $"{g}.rainIntensityIn10min"),
        ("rain30", $"{g}.rainIntensityIn30min"), ("grip", $"{g}.trackGripStatus"),
        ("pad0", $"{p}.padLife[0]"), ("pad1", $"{p}.padLife[1]"), ("pad2", $"{p}.padLife[2]"), ("pad3", $"{p}.padLife[3]"),
    ];

    public static readonly Game[] All =
    [
        new("iracing", "iRacing", ["IRacing"],
            // no tyres: iRacing only gives them in the pits
            new() { Blocks = ["relatif", "carte", "chrono", "carburant"], Bar = "points", DuelStyle = "spotter", Accent = "#3E8BFF", TyreHot = 110 },
            [("incidents", "r.Telemetry.PlayerCarMyIncidentCount"), ("map", "r.Telemetry.dcEngineMap||r.Telemetry.dcThrottleShape"),
             ("shift", "r.Telemetry.PlayerCarSLShiftRPM"), ("incidentMax", "r.SessionData.WeekendInfo.WeekendOptions.IncidentLimit"),
             ("slowdown", "(r.Telemetry.SessionFlags&0x00000080)?1:0")]),
        new("acc", "Assetto Corsa Competizione", ["AssettoCorsaCompetizione", "AssettoCorsaCompetizioneSpectator"],
            new() { Blocks = ["carte", "chrono", "pneus", "carburant"], Bar = "centre", DuelStyle = "3d", Accent = "#FF4B3E", TyreCold = 70, TyreHot = 100, PressureLow = 26, PressureHigh = 27 },
            Kunos("r.Graphics", "r.Physics")),
        new("ac", "Assetto Corsa", ["AssettoCorsa"],
            new() { Blocks = ["carte", "chrono", "pneus", "moteur"], Bar = "leds", DuelStyle = "3d", Accent = "#E63946", TyreCold = 65, TyreHot = 105 },
            [("soc", "r.Physics.kersCharge"), ("drs", "r.Physics.drsEnabled"), ("tc", "r.Graphics.tc"), ("abs", "r.Graphics.abs")]),
        new("evo", "Assetto Corsa EVO", ["AssettoCorsaEVO"],
            new() { Blocks = ["carte", "chrono", "pneus", "carburant"], Center = "compteur", Bar = "aucune", DuelStyle = "3d", Accent = "#FF9A2E", TyreCold = 65, TyreHot = 105 },
            [("tc", "r.Graphics.electronics.tc_level"), ("tcCut", "r.Graphics.electronics.tc_cut_level"), ("abs", "r.Graphics.electronics.abs_level"),
             ("map", "r.Graphics.electronics.engine_map_level"), ("pad0", "r.Physics.padLife[0]"), ("pad1", "r.Physics.padLife[1]"),
             ("pad2", "r.Physics.padLife[2]"), ("pad3", "r.Physics.padLife[3]"), ("soc", "r.Graphics.has_kers?r.Graphics.kers_charge_perc:null")]),
        new("lmu", "Le Mans Ultimate", ["LMU"],
            new() { Blocks = ["carte", "chrono", "energie", "pneus"], Center = "vitesse", Bar = "leds", DuelStyle = "3d", Accent = "#19C7D8", TyreCold = 70, TyreHot = 105 },
            [("ve", "r.PlayerNativeTelemetry.mVirtualEnergy"), ("soc", "r.PlayerNativeTelemetry.mSoC||r.PlayerNativeTelemetry.mBatteryChargeFraction"),
             ("regen", "r.PlayerNativeTelemetry.mRegen"), ("tc", "r.PlayerNativeTelemetry.mTC"), ("tcCut", "r.PlayerNativeTelemetry.mTCCut"),
             ("abs", "r.PlayerNativeTelemetry.mABS"), ("map", "r.PlayerNativeTelemetry.mMotorMap"),
             ("incidents", "r.PlayerNativeTelemetry.mTrackLimitsSteps")]),
        new("f1", "F1 (23 / 24 / 25)", ["F12023", "F12024", "F12025", "F12022"],
            new() { Blocks = ["carte", "chrono", "energie", "pneus"], Bar = "leds", DuelStyle = "spotter", Accent = "#E10600", TyreCold = 80, TyreHot = 110 },
            [("soc", "r.PlayerCarStatusData.m_ersStoreEnergy/4000000"), ("drs", "r.PlayerTelemetryData.m_drs")]),
        new("rally", "Rallye (AC Rally / WRC / Dirt)", ["AssettoCorsaRally", "CodemastersDirtRally2", "EAWRC", "WRC23", "WRC24"],
            new() { Blocks = ["carte", "moteur", "force", "chrono"], Center = "compteur", Bar = "aucune", DuelStyle = "aucune", Accent = "#FFCC00" },
            []),
        new("beamng", "BeamNG.drive", ["BeamNgDrive", "BeamNgExtra", "BeamNG"],
            new() { Blocks = ["moteur", "trajet", "force", "voyants"], Center = "compteur", Bar = "aucune", DuelStyle = "3d", Accent = "#FF7A1A" },
            [("lights", "r.ShowLights"), ("l_abs", "r.light_Abs"), ("l_tc", "r.light_TC"), ("l_oil", "r.light_Oil"), ("l_brake", "r.light_Parkingbrake"),
             ("l_beam", "r.light_HighBeam||r.light_LowBeam"), ("l_left", "r.light_Signal_L"), ("l_right", "r.light_Signal_R")]),
        new("autre", "Autres jeux", [], new() { DuelStyle = "3d" }, []),
    ];

    public static Game Of(string simhub) => All.FirstOrDefault(g => g.Key == simhub || g.Names.Contains(simhub, StringComparer.OrdinalIgnoreCase)) ?? All[^1];

    // one question to SimHub for all the extras, in the old JavaScript it runs
    public string Question()
    {
        var js = new System.Text.StringBuilder("var o={},r=null;try{r=NewRawData()}catch(e){}function t(k,f){try{var v=f();if(v!==null&&v!==undefined)o[k]=typeof v==='number'||typeof v==='boolean'?v:String(v)}catch(e){}}");
        void Add(string k, string e) => js.Append($"t('{k}',function(){{return {e}}});");
        Add("perLap", "$prop('DataCorePlugin.Computed.Fuel_LitersPerLap')");
        Add("fuelLaps", "$prop('DataCorePlugin.Computed.Fuel_RemainingLaps')");
        Add("delta", "$prop('PersistantTrackerPlugin.SessionBestLiveDeltaSeconds')");
        foreach (var (k, e) in Extras) Add(k, e);
        return js.Append("return JSON.stringify(o)").ToString();
    }
}
