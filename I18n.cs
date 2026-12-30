// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Drawing2D;
using System.Globalization;

namespace TrofeoSimHub;

// Lightweight built-in localization (auto-detect + FR / EN / DE / ES / IT) with crisp vector flag rendering.
static class I18n
{
    public static readonly (string Code, string NativeName)[] Languages =
    [
        ("fr", "Français"),
        ("en", "English"),
        ("de", "Deutsch"),
        ("es", "Español"),
        ("it", "Italiano"),
    ];

    static readonly string DetectedCode = DetectSystem();
    static volatile string current = DetectedCode;
    static volatile string configured = "auto";

    public static string Code => current;
    public static string Configured => configured;
    public static string Detected => DetectedCode;

    public static CultureInfo Culture => current switch
    {
        "fr" => CultureInfo.GetCultureInfo("fr-FR"),
        "de" => CultureInfo.GetCultureInfo("de-DE"),
        "es" => CultureInfo.GetCultureInfo("es-ES"),
        "it" => CultureInfo.GetCultureInfo("it-IT"),
        _ => CultureInfo.GetCultureInfo("en-US"),
    };

    static string DetectSystem()
    {
        var iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return Languages.Any(l => l.Code == iso) ? iso : "en";
    }

    public static void Set(string? setting)
    {
        var s = (setting ?? "auto").Trim().ToLowerInvariant();
        if (s == "auto" || !Languages.Any(l => l.Code == s))
        {
            configured = "auto";
            current = DetectedCode;
        }
        else
        {
            configured = s;
            current = s;
        }
    }

    public static string NativeName(string code) =>
        Languages.FirstOrDefault(l => l.Code == code).NativeName ?? "English";

    public static string FlagCodeFor(string setting) =>
        setting == "auto" ? DetectedCode : setting;

    public static (string Key, string Title)[] ChoiceList()
    {
        var autoLabel = $"Auto ({NativeName(DetectedCode)})";
        var list = new List<(string, string)>(Languages.Length + 1) { ("auto", autoLabel) };
        foreach (var (code, name) in Languages) list.Add((code, name));
        return [.. list];
    }

    // Draws a crisp vector flag inside the given rectangle (no bitmap assets, scales cleanly at any DPI).
    public static void DrawFlag(Graphics g, string code, Rectangle r)
    {
        var state = g.Save();
        g.SetClip(r);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var resolved = FlagCodeFor(code);

        void Fill(Color c, float x, float y, float w, float h)
        {
            using var b = new SolidBrush(c);
            g.FillRectangle(b, r.X + x * r.Width, r.Y + y * r.Height, w * r.Width, h * r.Height);
        }

        switch (resolved)
        {
            case "fr":
                Fill(Color.FromArgb(0, 85, 164), 0f, 0f, 1f / 3f, 1f);
                Fill(Color.White, 1f / 3f, 0f, 1f / 3f, 1f);
                Fill(Color.FromArgb(239, 65, 53), 2f / 3f, 0f, 1f / 3f + 0.02f, 1f);
                break;

            case "de":
                Fill(Color.FromArgb(20, 20, 20), 0f, 0f, 1f, 1f / 3f);
                Fill(Color.FromArgb(221, 0, 0), 0f, 1f / 3f, 1f, 1f / 3f);
                Fill(Color.FromArgb(255, 206, 0), 0f, 2f / 3f, 1f, 1f / 3f + 0.02f);
                break;

            case "es":
                Fill(Color.FromArgb(198, 11, 30), 0f, 0f, 1f, 0.25f);
                Fill(Color.FromArgb(255, 196, 0), 0f, 0.25f, 1f, 0.50f);
                Fill(Color.FromArgb(198, 11, 30), 0f, 0.75f, 1f, 0.27f);
                break;

            case "it":
                Fill(Color.FromArgb(0, 146, 70), 0f, 0f, 1f / 3f, 1f);
                Fill(Color.White, 1f / 3f, 0f, 1f / 3f, 1f);
                Fill(Color.FromArgb(206, 43, 55), 2f / 3f, 0f, 1f / 3f + 0.02f, 1f);
                break;

            default: // "en" (Union Jack)
                Fill(Color.FromArgb(1, 33, 105), 0f, 0f, 1f, 1f);
                float dw = Math.Max(2f, r.Height * 0.22f);
                float rw = Math.Max(1.2f, r.Height * 0.10f);
                using (var pw = new Pen(Color.White, dw))
                {
                    g.DrawLine(pw, r.Left, r.Top, r.Right, r.Bottom);
                    g.DrawLine(pw, r.Right, r.Top, r.Left, r.Bottom);
                }
                using (var pr = new Pen(Color.FromArgb(200, 16, 46), rw))
                {
                    g.DrawLine(pr, r.Left, r.Top, r.Right, r.Bottom);
                    g.DrawLine(pr, r.Right, r.Top, r.Left, r.Bottom);
                }
                Fill(Color.White, 0f, 0.36f, 1f, 0.28f);
                Fill(Color.White, 0.40f, 0f, 0.20f, 1f);
                Fill(Color.FromArgb(200, 16, 46), 0f, 0.42f, 1f, 0.16f);
                Fill(Color.FromArgb(200, 16, 46), 0.44f, 0f, 0.12f, 1f);
                break;
        }

        g.Restore(state);
        using var frame = new Pen(Color.FromArgb(90, 255, 255, 255), 1f);
        g.DrawRectangle(frame, r.X, r.Y, r.Width - 1, r.Height - 1);
    }

    public static string T(string key)
    {
        if (Strings.TryGetValue(key, out var row))
        {
            return current switch
            {
                "fr" => row.Fr,
                "de" => row.De,
                "es" => row.Es,
                "it" => row.It,
                _ => row.En,
            };
        }
        return key;
    }

    public static string[] RainWords => current switch
    {
        "fr" => ["Sec", "Bruine", "Faible", "Moyenne", "Forte", "Orage"],
        "de" => ["Trocken", "Niesel", "Leicht", "Mittel", "Stark", "Sturm"],
        "es" => ["Seco", "Llovizna", "Ligera", "Media", "Fuerte", "Tormenta"],
        "it" => ["Asciutto", "Pioviggine", "Debole", "Media", "Forte", "Temporale"],
        _ => ["Dry", "Drizzle", "Light", "Medium", "Heavy", "Storm"],
    };

    public static string[] GripWords => current switch
    {
        "fr" => ["Verte", "Rapide", "Optimale", "Grasse", "Humide", "Mouillée", "Inondée"],
        "de" => ["Grün", "Schnell", "Optimal", "Schmierig", "Feucht", "Nass", "Überflutet"],
        "es" => ["Verde", "Rápida", "Óptima", "Grasienta", "Húmeda", "Mojada", "Inundada"],
        "it" => ["Verde", "Veloce", "Ottimale", "Scivolosa", "Umida", "Bagnata", "Allagata"],
        _ => ["Green", "Fast", "Optimum", "Greasy", "Damp", "Wet", "Flooded"],
    };

    readonly record struct Entry(string Fr, string En, string De, string Es, string It);

    static readonly Dictionary<string, Entry> Strings = new()
    {
        // Pages & banners
        ["page.1"] = new("PAGE 1 · TABLEAU DE BORD", "PAGE 1 · DASHBOARD", "SEITE 1 · DASHBOARD", "PÁG. 1 · PANEL", "PAG. 1 · CRUSCOTTO"),
        ["page.2"] = new("PAGE 2 · CARTE & SPOTTER", "PAGE 2 · MAP & SPOTTER", "SEITE 2 · KARTE & SPOTTER", "PÁG. 2 · MAPA Y SPOTTER", "PAG. 2 · MAPPA E SPOTTER"),
        ["page.3"] = new("PAGE 3 · STRATÉGIE", "PAGE 3 · STRATEGY", "SEITE 3 · STRATEGIE", "PÁG. 3 · ESTRATEGIA", "PAG. 3 · STRATEGIA"),
        ["banner.limiter"] = new("LIMITEUR", "PIT LIMITER", "LIMITER", "LIMITADOR", "LIMITATORE"),
        ["banner.yellow"] = new("DRAPEAU JAUNE", "YELLOW FLAG", "GELBE FLAGGE", "BANDERA AMARILLA", "BANDIERA GIALLA"),
        ["banner.blue"] = new("DRAPEAU BLEU", "BLUE FLAG", "BLAUE FLAGGE", "BANDERA AZUL", "BANDIERA BLU"),
        ["banner.black"] = new("DRAPEAU NOIR", "BLACK FLAG", "SCHWARZE FLAGGE", "BANDERA NEGRA", "BANDIERA NERA"),
        ["banner.orange"] = new("RÉPARATIONS", "MEATBALL FLAG", "REPARATUR", "REPARACIÓN", "RIPARAZIONE"),
        ["banner.checkered"] = new("ARRIVÉE", "CHECKERED FLAG", "ZIELFLAGGE", "META", "TRAGUARDO"),
        ["banner.white"] = new("DERNIER TOUR", "FINAL LAP", "LETZTE RUNDE", "ÚLTIMA VUELTA", "ULTIMO GIRO"),

        // Dashboard blocks
        ["hud.delta"] = new("ÉCART AU MEILLEUR", "DELTA TO BEST", "DELTA ZU BEST", "DELTA AL MEJOR", "DELTA MIGLIORE"),
        ["hud.lap"] = new("TOUR", "LAP", "RUNDE", "VUELTA", "GIRO"),
        ["hud.last"] = new("DERNIER", "LAST", "LETZTE", "ÚLTIMA", "ULTIMO"),
        ["hud.best"] = new("MEILLEUR", "BEST", "BESTE", "MEJOR", "MIGLIORE"),
        ["hud.position"] = new("POSITION", "POSITION", "POSITION", "POSICIÓN", "POSIZIONE"),
        ["hud.left"] = new("RESTE", "LEFT", "REST", "RESTA", "RESTA"),
        ["hud.ahead"] = new("DEVANT", "AHEAD", "VOR DIR", "DELANTE", "DAVANTI"),
        ["hud.behind"] = new("DERRIÈRE", "BEHIND", "HINTER DIR", "DETRÁS", "DIETRO"),
        ["hud.relative"] = new("VOITURES PROCHES", "RELATIVE", "RELATIV", "RELATIVO", "RELATIVO"),
        ["hud.pit"] = new("STAND", "PIT", "BOX", "BOX", "BOX"),
        ["hud.tyres"] = new("PNEUS", "TYRES", "REIFEN", "NEUMÁTICOS", "GOMME"),
        ["hud.brakes"] = new("FREINS", "BRAKES", "BREMSEN", "FRENOS", "FRENI"),
        ["hud.fuel"] = new("CARBURANT", "FUEL", "KRAFTSTOFF", "COMBUSTIBLE", "CARBURANTE"),
        ["hud.range"] = new("AUTONOMIE", "RANGE", "REICHWEITE", "AUTONOMÍA", "AUTONOMIA"),
        ["hud.lapUnit"] = new("t", "l", "R", "v", "g"),
        ["hud.perLap"] = new("PAR TOUR", "PER LAP", "PRO RUNDE", "POR VUELTA", "AL GIRO"),
        ["hud.toFinish"] = new("POUR FINIR", "TO FINISH", "BIS ZIEL", "PARA META", "AL TRAGUARDO"),
        ["hud.electronics"] = new("ÉLECTRONIQUE", "ELECTRONICS", "ELEKTRONIK", "ELECTRÓNICA", "ELETTRONICA"),
        ["hud.tcCut"] = new("COUPURE TC", "TC CUT", "TC CUT", "CORTE TC", "TAGLIO TC"),
        ["hud.map"] = new("CARTO", "MAP", "MAP", "MAPA", "MAPPA"),
        ["hud.brakeBias"] = new("FREINS AV", "BRAKE BIAS", "BREMSBAL.", "REPARTO FR.", "RIPART. FR."),
        ["hud.water"] = new("EAU", "WATER", "WASSER", "AGUA", "ACQUA"),
        ["hud.virtualEnergy"] = new("ÉNERGIE VIRTUELLE", "VIRTUAL ENERGY", "VIRT. ENERGIE", "ENERGÍA VIRTUAL", "ENERGIA VIRTUALE"),
        ["hud.battery"] = new("BATTERIE", "BATTERY", "BATTERIE", "BATERÍA", "BATTERIA"),
        ["hud.incidents"] = new("INCIDENTS", "INCIDENTS", "VORFÄLLE", "INCIDENTES", "INCIDENTI"),
        ["hud.track"] = new("PISTE", "TRACK", "STRECKE", "PISTA", "PISTA"),
        ["hud.weather"] = new("PISTE ET MÉTÉO", "TRACK & WEATHER", "STRECKE & WETTER", "PISTA Y CLIMA", "PISTA E METEO"),
        ["hud.air"] = new("AIR", "AIR", "LUFT", "AIRE", "ARIA"),
        ["hud.grip"] = new("ADHÉRENCE", "GRIP", "GRIP", "AGARRE", "ADERENZA"),
        ["hud.rain"] = new("PLUIE", "RAIN", "REGEN", "LLUVIA", "PIOGGIA"),
        ["hud.rain10"] = new("DANS 10 MIN", "IN 10 MIN", "IN 10 MIN", "EN 10 MIN", "TRA 10 MIN"),
        ["hud.rain30"] = new("DANS 30 MIN", "IN 30 MIN", "IN 30 MIN", "EN 30 MIN", "TRA 30 MIN"),
        ["hud.engine"] = new("MOTEUR", "ENGINE", "MOTOR", "MOTOR", "MOTORE"),
        ["hud.oil"] = new("HUILE", "OIL", "ÖL", "ACEITE", "OLIO"),
        ["hud.rpm"] = new("RÉGIME", "RPM", "DREHZAHL", "RPM", "GIRI"),
        ["hud.trip"] = new("TRAJET", "TRIP", "FAHRT", "VIAJE", "PERCORSO"),
        ["hud.topSpeed"] = new("VITESSE MAX", "TOP SPEED", "MAX. TEMPO", "VEL. MÁX.", "VEL. MAX"),
        ["hud.gforce"] = new("FORCE G", "G-FORCE", "G-KRAFT", "FUERZA G", "FORZA G"),
        ["hud.lights"] = new("VOYANTS", "INDICATORS", "LEUCHTEN", "TESTIGOS", "SPIE"),
        ["hud.beams"] = new("PHARES", "LIGHTS", "LICHT", "LUCES", "FARI"),
        ["hud.handbrake"] = new("FREIN", "BRAKE", "BREMSE", "FRENO", "FRENO"),

        // Track map
        ["map.title"] = new("VIRAGES", "CORNERS", "KURVEN", "CURVAS", "CURVE"),
        ["map.learning"] = new("APPRENTISSAGE", "RECORDING", "AUFNAHME", "GRABANDO", "REGISTRAZIONE"),
        ["map.lap1Hint"] = new("1er tour pour tracer", "Lap 1 to map track", "1. Runde kartiert", "Vuelta 1 para trazar", "1° giro per tracciare"),
        ["map.waiting"] = new("EN ATTENTE", "WAITING", "WARTEN", "ESPERANDO", "IN ATTESA"),
        ["map.waitLine1"] = new("Roule 1 tour pour", "Drive 1 lap to", "Fahre 1 Runde zum", "Rueda 1 vuelta para", "Guida 1 giro per"),
        ["map.waitLine2"] = new("enregistrer la carte", "record the track", "Aufzeichnen", "grabar el circuito", "salvare la mappa"),
        ["map.brake"] = new("FREINE", "BRAKE", "BREMSEN", "FRENA", "FRENA"),
        ["map.corner"] = new("VIRAGE", "CORNER", "KURVE", "CURVA", "CURVA"),
        ["map.inside"] = new("DANS", "IN", "IN", "EN", "IN"),
        ["map.right"] = new("D", "R", "R", "D", "D"),
        ["map.left"] = new("G", "L", "L", "I", "S"),

        // Spotter & proximity
        ["spot.threeWide"] = new("3 DE FRONT", "3 WIDE", "3 NEBENEINANDER", "3 EN PARALELO", "3 AFFIANCATI"),
        ["spot.clear"] = new("VOIE LIBRE", "CLEAR", "FREI", "LIBRE", "LIBERO"),
        ["spot.beside"] = new("À CÔTÉ", "BESIDE", "NEBEN DIR", "AL LADO", "A FIANCO"),
        ["spot.left2"] = new("2 À GAUCHE", "2 ON LEFT", "2 LINKS", "2 A LA IZQ.", "2 A SINISTRA"),
        ["spot.right2"] = new("2 À DROITE", "2 ON RIGHT", "2 RECHTS", "2 A LA DER.", "2 A DESTRA"),
        ["spot.left"] = new("À GAUCHE", "CAR LEFT", "LINKS", "A LA IZQ.", "A SINISTRA"),
        ["spot.right"] = new("À DROITE", "CAR RIGHT", "RECHTS", "A LA DER.", "A DESTRA"),
        ["spot.passedYou"] = new("IL T'A PASSÉ", "PASSED YOU", "ÜBERHOLT", "TE ADELANTÓ", "TI HA PASSATO"),
        ["spot.youPassed"] = new("TU L'AS PASSÉ", "PASS COMPLETE", "ÜBERHOLT!", "ADELANTADO", "SORPASSO OK"),
        ["spot.sideBySide"] = new("CÔTE À CÔTE", "SIDE BY SIDE", "SEITE AN SEITE", "EN PARALELO", "AFFIANCATI"),
        ["spot.closing"] = new("IL REVIENT", "CLOSING FAST", "KOMMT NÄHER", "SE ACERCA", "SI AVVICINA"),
        ["spot.comingSide"] = new("ARRIVE ", "COMING ", "KOMMT ", "VIENE ", "ARRIVA "),
        ["spot.behind"] = new("DERRIÈRE TOI", "BEHIND YOU", "HINTER DIR", "DETRÁS DE TI", "DIETRO DI TE"),
        ["spot.catching"] = new("TU LE RATTRAPES", "CATCHING UP", "HOLST AUF", "LO ALCANZAS", "LO RAGGIUNGI"),
        ["spot.ahead"] = new("DEVANT TOI", "AHEAD OF YOU", "VOR DIR", "DELANTE DE TI", "DAVANTI A TE"),

        // Launch & pits overlays
        ["launch.title"] = new("DÉPART GRILLE", "GRID LAUNCH", "STARTAUFSTELLUNG", "SALIDA PARRILLA", "PARTENZA GRIGLIA"),
        ["launch.of"] = new("sur ", "of ", "von ", "de ", "su "),
        ["launch.rpmUnit"] = new("TR/MIN", "RPM", "U/MIN", "RPM", "GIRI/MIN"),
        ["launch.optimal"] = new("RÉGIME OPTIMAL", "OPTIMAL RPM", "OPTIMALE DREHZAHL", "RPM ÓPTIMAS", "GIRI OTTIMALI"),
        ["launch.tooHigh"] = new("TROP HAUT", "TOO HIGH", "ZU HOCH", "MUY ALTO", "TROPPO ALTO"),
        ["launch.revUp"] = new("MONTE LE RÉGIME", "REV UP", "DREHZAHL ERHÖHEN", "SUBE RPM", "ALZA I GIRI"),
        ["launch.clutch"] = new("EMBR.", "CLUTCH", "KUPPL.", "EMBR.", "FRIZ."),
        ["launch.brake"] = new("FREIN", "BRAKE", "BREMSE", "FRENO", "FRENO"),
        ["launch.throttle"] = new("ACCÉL", "THROT.", "GAS", "ACEL.", "GAS"),
        ["pits.title"] = new("STANDS", "PIT LANE", "BOXENGASSE", "BOXES", "BOX"),
        ["pits.noLimiter"] = new("SANS LIMITEUR", "NO LIMITER", "KEIN LIMITER", "SIN LIMITADOR", "NO LIMITATORE"),
        ["pits.refuel"] = new("RAVITAILLEMENT", "REFUEL", "TANKEN", "REPOSTAJE", "RIFORNIMENTO"),
        ["pits.duration"] = new("DURÉE", "DURATION", "DAUER", "DURACIÓN", "DURATA"),

        // Dynamic cards (Director)
        ["card.bestLap"] = new("MEILLEUR TOUR", "BEST LAP", "BESTZEIT", "MEJOR VUELTA", "GIRO VELOCE"),
        ["card.lapDone"] = new("TOUR BOUCLÉ", "LAP COMPLETE", "RUNDE BEENDET", "VUELTA COMPLETADA", "GIRO COMPLETATO"),
        ["card.vsOld"] = new(" sur l'ancien", " vs previous", " vs vorherige", " vs anterior", " sul precedente"),
        ["card.vsBest"] = new(" sur ton meilleur", " vs your best", " vs Bestzeit", " vs tu mejor", " sul tuo migliore"),
        ["card.finish"] = new("ARRIVÉE", "FINISH", "ZIEL", "META", "TRAGUARDO"),
        ["card.posGain"] = new("PLACE GAGNÉE", "POSITION GAINED", "PLATZ GEWONNEN", "POSICIÓN GANADA", "POSIZIONE GUADAGNATA"),
        ["card.posLost"] = new("PLACE PERDUE", "POSITION LOST", "PLATZ VERLOREN", "POSICIÓN PERDIDA", "POSIZIONE PERSA"),
        ["card.wasPos"] = new("tu étais P", "was P", "war P", "eras P", "eri P"),
        ["card.tc"] = new("ANTIPATINAGE", "TRACTION CTRL", "TRAKTIONSKONT.", "CONTROL TRACCIÓN", "CONTROLLO TRAZ."),
        ["card.map"] = new("CARTOGRAPHIE", "ENGINE MAP", "MOTORKENNLINE", "MAPA MOTOR", "MAPPATURA"),
        ["card.brakeBias"] = new("FREINS AVANT", "BRAKE BIAS", "BREMSBALANCE", "REPARTO FRENOS", "RIPART. FRENATA"),
        ["card.lowFuel"] = new("CARBURANT BAS", "LOW FUEL", "WENIG SPRIT", "POCO COMBUSTIBLE", "POCO CARBURANTE"),
        ["card.lapsLeft"] = new("tours restants", "laps remaining", "Runden übrig", "vueltas restantes", "giri rimanenti"),
        ["card.incident"] = new("INCIDENT", "INCIDENT", "VORFALL", "INCIDENTE", "INCIDENTE"),
        ["card.dq"] = new("DISQUALIFICATION", "DISQUALIFIED", "DISQUALIFIZIERT", "DESCALIFICADO", "SQUALIFICATO"),
        ["card.beforeDq"] = new(" avant DQ", " until DQ", " bis DQ", " hasta DQ", " prima di DQ"),
        ["card.trackLimits"] = new("Limites de piste", "Track limits", "Streckengrenzen", "Límites de pista", "Limiti pista"),
        ["card.penalty"] = new("PÉNALITÉ", "PENALTY", "STRAFE", "PENALIZACIÓN", "PENALITÀ"),
        ["card.slowDownDesc"] = new("Ralentis pour rendre le temps", "Slow down to serve penalty", "Verlangsamen für Zeitstrafe", "Reduce para cumplir sanción", "Rallenta per scontare"),
        ["card.shock"] = new("CHOC", "IMPACT", "AUFPRALL", "IMPACTO", "URTO"),
        ["card.shockDesc"] = new("km/h d'un coup, à ", "km/h sudden drop at ", "km/h plötzlich bei ", "km/h de golpe a ", "km/h di colpo a "),
        ["card.sprint"] = new("DÉPART ARRÊTÉ", "LAUNCH SPRINT", "STEHENDSTART", "SALIDA PARADA", "PARTENZA DA FERMO"),

        // Game / Block / Style choices
        ["game.rally"] = new("Rallye (AC Rally / WRC / Dirt)", "Rally (AC Rally / WRC / Dirt)", "Rallye (AC Rally / WRC / Dirt)", "Rally (AC Rally / WRC / Dirt)", "Rally (AC Rally / WRC / Dirt)"),
        ["game.other"] = new("Autres jeux", "Other games", "Andere Spiele", "Otros juegos", "Altri giochi"),
        ["block.carte"] = new("Carte (prochains virages)", "Map (next 2 corners)", "Karte (nächste 2 Kurven)", "Mapa (2 próximas curvas)", "Mappa (prossime 2 curve)"),
        ["block.chrono"] = new("Chronos", "Lap times", "Rundenzeiten", "Tiempos", "Tempi"),
        ["block.course"] = new("Position et écarts", "Position & gaps", "Position & Abstände", "Posición y diferencias", "Posizione e distacchi"),
        ["block.relatif"] = new("Voitures proches", "Relative", "Relativ", "Relativo", "Relativo"),
        ["block.pneus"] = new("Pneus", "Tyres", "Reifen", "Neumáticos", "Gomme"),
        ["block.freins"] = new("Freins", "Brakes", "Bremsen", "Frenos", "Freni"),
        ["block.carburant"] = new("Carburant", "Fuel", "Kraftstoff", "Combustible", "Carburante"),
        ["block.electronique"] = new("Électronique", "Electronics", "Elektronik", "Electrónica", "Elettronica"),
        ["block.energie"] = new("Énergie hybride", "Hybrid energy", "Hybrid-Energie", "Energía híbrida", "Energia ibrida"),
        ["block.session"] = new("Session et incidents", "Session & incidents", "Sitzung & Vorfälle", "Sesión e incidentes", "Sessione e incidenti"),
        ["block.meteo"] = new("Piste et météo", "Track & weather", "Strecke & Wetter", "Pista y clima", "Pista e meteo"),
        ["block.moteur"] = new("Moteur", "Engine", "Motor", "Motor", "Motore"),
        ["block.trajet"] = new("Trajet", "Trip", "Fahrt", "Viaje", "Percorso"),
        ["block.force"] = new("Force G", "G-Force", "G-Kraft", "Fuerza G", "Forza G"),
        ["block.voyants"] = new("Voyants", "Indicators", "Leuchten", "Testigos", "Spie"),
        ["center.rapport"] = new("Rapport en grand", "Large gear", "Großer Gang", "Marcha grande", "Marcia grande"),
        ["center.vitesse"] = new("Vitesse en grand", "Large speed", "Große Geschw.", "Velocidad grande", "Velocità grande"),
        ["center.compteur"] = new("Compte-tours rond", "Round tachometer", "Runder Drehzahlm.", "Tacómetro redondo", "Contagiri rotondo"),
        ["bar.leds"] = new("De gauche à droite", "Left to right", "Von links nach rechts", "Izquierda a derecha", "Da sinistra a destra"),
        ["bar.centre"] = new("Des bords vers le centre", "Edges to center", "Von außen nach innen", "Bordes hacia el centro", "Dai bordi al centro"),
        ["bar.points"] = new("Points", "Dots", "Punkte", "Puntos", "Punti"),
        ["bar.aucune"] = new("Aucune", "None", "Keine", "Ninguna", "Nessuna"),
        ["duel.spotter"] = new("Spotter & Radar ±20 m", "Spotter & Radar ±20 m", "Spotter & Radar ±20 m", "Spotter y Radar ±20 m", "Spotter e Radar ±20 m"),
        ["duel.3d"] = new("Vue 3D", "3D View", "3D-Ansicht", "Vista 3D", "Vista 3D"),
        ["duel.aucune"] = new("Désactivée (halos bords seuls)", "Off (edge glow only)", "Aus (nur Rand-Glow)", "Desactivada (solo bordes)", "Disattivata (solo bordi)"),

        // Tray, Show & Panel status
        ["tray.settings"] = new("Réglages", "Settings", "Einstellungen", "Ajustes", "Impostazioni"),
        ["tray.quit"] = new("Quitter", "Quit", "Beenden", "Salir", "Esci"),
        ["status.starting"] = new("Démarrage…", "Starting…", "Startet…", "Iniciando…", "Avvio…"),
        ["status.noSimHub"] = new("SimHub n'est pas lancé", "SimHub is not running", "SimHub läuft nicht", "SimHub no está abierto", "SimHub non avviato"),
        ["status.ready"] = new("SimHub prêt", "SimHub ready", "SimHub bereit", "SimHub listo", "SimHub pronto"),
        ["status.waitingGame"] = new("En attente d'un jeu", "Waiting for a game", "Warte auf ein Spiel", "Esperando un juego", "In attesa di un gioco"),
        ["status.panelLost"] = new("Écran perdu, nouvel essai…", "Screen lost, retrying…", "Display getrennt, erneuter Versuch…", "Pantalla perdida, reintentando…", "Schermo perso, riprovo…"),
        ["status.closingTrcc"] = new("Fermeture de TRCC…", "Closing TRCC…", "Schließe TRCC…", "Cerrando TRCC…", "Chiusura TRCC…"),
        ["status.trccBusy"] = new("TRCC garde l'écran : ferme-le", "TRCC holds the screen: close it", "TRCC belegt Display: bitte schließen", "TRCC ocupa la pantalla: ciérralo", "TRCC occupa lo schermo: chiudilo"),
        ["status.demo"] = new("Démo", "Demo", "Demo", "Demo", "Demo"),
        ["status.fps"] = new("images/s", "fps", "fps", "fps", "fps"),
        ["panel.notConnected"] = new("écran non branché", "screen not connected", "Display nicht verbunden", "pantalla no conectada", "schermo non collegato"),
        ["panel.busy"] = new("écran occupé par une autre app", "screen busy in another app", "Display von anderer App belegt", "pantalla ocupada por otra app", "schermo occupato da un'altra app"),
        ["panel.unknown"] = new("écran non reconnu", "unrecognized screen", "Display nicht erkannt", "pantalla no reconocida", "schermo non riconosciuto"),
        ["panel.badReply"] = new("réponse inattendue de l'écran", "unexpected screen reply", "unerwartete Display-Antwort", "respuesta inesperada de la pantalla", "risposta inattesa dallo schermo"),
        ["panel.unknownModel"] = new("modèle inconnu", "unknown model", "unbekanntes Modell", "modelo desconocido", "modello sconosciuto"),
        ["demo.me"] = new("Toi", "You", "Du", "Tú", "Tu"),
        ["demo.car"] = new("Voiture de démo", "Demo Car", "Demo-Auto", "Coche de demo", "Auto demo"),
        ["demo.track"] = new("Circuit de démo", "Demo Circuit", "Demo-Strecke", "Circuito de demo", "Circuito demo"),
        ["demo.italy"] = new("Italie", "Italy", "Italien", "Italia", "Italia"),

        // Settings UI
        ["nav.general"] = new("Général", "General", "Allgemein", "General", "Generale"),
        ["nav.views"] = new("Vues dynamiques", "Dynamic views", "Dynamische Ansichten", "Vistas dinámicas", "Viste dinamiche"),
        ["sec.startup"] = new("DÉMARRAGE & SIMHUB", "STARTUP & SIMHUB", "START & SIMHUB", "INICIO Y SIMHUB", "AVVIO E SIMHUB"),
        ["sec.display"] = new("AFFICHAGE, LANGUE & LUMINOSITÉ", "DISPLAY, LANGUAGE & BRIGHTNESS", "ANZEIGE, SPRACHE & HELLIGKEIT", "PANTALLA, IDIOMA Y BRILLO", "SCHERMO, LINGUA E LUMINOSITÀ"),
        ["sec.wheel"] = new("CONTRÔLE AU VOLANT", "STEERING WHEEL CONTROL", "LENKRAD-STEUERUNG", "CONTROL EN VOLANTE", "CONTROLLO AL VOLANTE"),
        ["sec.proximity"] = new("PROXIMITÉ & DÉPASSEMENT", "PROXIMITY & OVERTAKING", "NÄHE & ÜBERHOLEN", "PROXIMIDAD Y ADELANTAMIENTO", "PROSSIMITÀ E SORPASSO"),
        ["sec.alerts"] = new("ALERTES & ÉVÉNEMENTS EN PISTE", "ON-TRACK ALERTS & EVENTS", "STRECKEN-ALARME & EREIGNISSE", "ALERTAS Y EVENTOS EN PISTA", "AVVISI ED EVENTI IN PISTA"),
        ["sec.layout"] = new("DISPOSITION & SEUILS", "LAYOUT & THRESHOLDS", "LAYOUT & SCHWELLENWERTE", "DISEÑO Y UMBRALES", "LAYOUT E SOGLIE"),
        ["sec.tests"] = new("TESTER LES VISUELS (APERÇU + ÉCRAN TROFEO)", "TEST VISUALS (PREVIEW + TROFEO SCREEN)", "ANSICHTEN TESTEN (VORSCHAU + TROFEO)", "PROBAR VISUALES (VISTA PREVIA + TROFEO)", "PROVA VISUALI (ANTEPRIMA + TROFEO)"),

        ["set.withWindows"] = new("Démarrer avec Windows", "Start with Windows", "Mit Windows starten", "Iniciar con Windows", "Avvia con Windows"),
        ["set.onlyInGame"] = new("Prendre l'écran seulement quand un jeu tourne (TRCC garde l'écran le reste du temps)", "Use screen only while a game is running (TRCC keeps it otherwise)", "Display nur im Spiel übernehmen (TRCC behält es sonst)", "Usar pantalla solo con un juego activo (TRCC la usa el resto del tiempo)", "Usa lo schermo solo in gioco (TRCC lo gestisce altrimenti)"),
        ["set.giveBack"] = new("Rendre l'écran à TRCC ensuite, ou en quittant", "Hand screen back to TRCC afterwards or on exit", "Display danach oder beim Beenden an TRCC zurückgeben", "Devolver pantalla a TRCC después o al salir", "Restituisci lo schermo a TRCC dopo o all'uscita"),
        ["set.startSimHub"] = new("Lancer SimHub avec l'app", "Launch SimHub with the app", "SimHub zusammen mit der App starten", "Abrir SimHub con la app", "Avvia SimHub con l'app"),
        ["set.autoSwitch"] = new("Forcer la sélection du jeu dans SimHub à l'ouverture d'un jeu", "Automatically switch active game in SimHub when a game launches", "Spiel in SimHub beim Spielstart automatisch umschalten", "Cambiar automáticamente de juego en SimHub al abrirlo", "Cambia automaticamente gioco in SimHub all'avvio"),
        ["set.language"] = new("Langue de l'app", "App language", "App-Sprache", "Idioma de la app", "Lingua dell'app"),
        ["set.mph"] = new("Vitesses en mph", "Speed in mph", "Geschwindigkeit in mph", "Velocidad en mph", "Velocità in mph"),
        ["set.light"] = new("Luminosité (%)", "Brightness (%)", "Helligkeit (%)", "Brillo (%)", "Luminosità (%)"),
        ["set.nightDim"] = new("Mode nuit automatique : réduire la luminosité le soir (21h – 7h, max 45 %)", "Auto night mode: dim brightness at night (21:00 – 07:00, max 45%)", "Auto-Nachtmodus: abends dimmen (21 – 7 Uhr, max. 45 %)", "Modo noche automático: reducir brillo de noche (21h – 7h, máx. 45 %)", "Modalità notte auto: riduci luminosità di sera (21 – 7, max 45 %)"),
        ["set.wheelBtn"] = new("Bouton volant (pages)", "Wheel button (pages)", "Lenkradtaste (Seiten)", "Botón volante (páginas)", "Tasto volante (pagine)"),
        ["set.wheelAssign"] = new("Assigner un bouton…", "Assign a button…", "Taste zuweisen…", "Asignar botón…", "Assegna tasto…"),
        ["set.wheelPress"] = new("Appuie sur le volant…", "Press a wheel button…", "Taste am Lenkrad drücken…", "Pulsa en el volante…", "Premi sul volante…"),
        ["set.wheelBound"] = new("Volant #{0} · Bouton {1}", "Wheel #{0} · Button {1}", "Lenkrad #{0} · Taste {1}", "Volante #{0} · Botón {1}", "Volante #{0} · Tasto {1}"),
        ["set.clear"] = new("Effacer", "Clear", "Löschen", "Borrar", "Cancella"),
        ["set.generalNote"] = new(
            "SimHub doit être lancé et reconnaître ton jeu : l'écran s'adapte automatiquement au jeu actif.\nBouton volant : alterne en piste entre Tableau de bord, Carte & Spotter, et Stratégie.\nUn seul programme peut piloter l'écran USB : ferme tout autre logiciel de gestion d'écran (ex. TRCC) quand tu roules.",
            "SimHub must be running and detect your game: the screen adapts automatically to the active sim.\nWheel button: cycles on track between Dashboard, Map & Spotter, and Strategy.\nOnly one program can control the USB screen: close any other screen utility (e.g. TRCC) while driving.",
            "SimHub muss laufen und das Spiel erkennen: Das Display passt sich automatisch an.\nLenkradtaste: wechselt auf der Strecke zwischen Dashboard, Karte & Spotter und Strategie.\nNur ein Programm kann das USB-Display steuern: schließe andere Display-Tools (z. B. TRCC) beim Fahren.",
            "SimHub debe estar abierto y detectar tu juego: la pantalla se adapta automáticamente al sim activo.\nBotón volante: alterna en pista entre Panel, Mapa y Spotter, y Estrategia.\nSolo un programa puede controlar la pantalla USB: cierra cualquier otra app (ej. TRCC) al conducir.",
            "SimHub deve essere avviato e riconoscere il gioco: lo schermo si adatta automaticamente.\nTasto volante: alterna in pista tra Cruscotto, Mappa e Spotter, e Strategia.\nSolo un programma può controllare lo schermo USB: chiudi altri software (es. TRCC) mentre guidi."),

        ["set.duel"] = new("Alerte proximité : Spotter & Radar sur iRacing, Vue 3D ou Radar 2D sur les autres jeux", "Proximity alert: Spotter & Radar on iRacing, 3D View or 2D Radar on other sims", "Nähe-Alarm: Spotter & Radar in iRacing, 3D-Ansicht oder 2D-Radar in anderen Sims", "Alerta proximidad: Spotter y Radar en iRacing, Vista 3D o Radar 2D en otros sims", "Avviso prossimità: Spotter e Radar su iRacing, Vista 3D o Radar 2D sugli altri"),
        ["set.always"] = new("La garder tout le temps en piste, même sans voiture proche", "Keep it always active on track, even with no nearby car", "Auf der Strecke immer aktiv halten, auch ohne nahes Auto", "Mantenerla siempre activa en pista, incluso sin coches cerca", "Mantienila sempre attiva in pista, anche senza auto vicine"),
        ["set.duelMeters"] = new("Distance de déclenchement (m)", "Trigger distance (m)", "Auslöse-Distanz (m)", "Distancia de activación (m)", "Distanza attivazione (m)"),
        ["set.testSpotFront"] = new("Spotter devant (iRacing)", "Spotter ahead (iRacing)", "Spotter vorn (iRacing)", "Spotter delante (iRacing)", "Spotter davanti (iRacing)"),
        ["set.testSpotSide"] = new("Spotter côté (iRacing)", "Spotter side (iRacing)", "Spotter Seite (iRacing)", "Spotter lado (iRacing)", "Spotter lato (iRacing)"),
        ["set.testRadar2d"] = new("Radar 2D (ACC)", "2D Radar (ACC)", "2D-Radar (ACC)", "Radar 2D (ACC)", "Radar 2D (ACC)"),
        ["set.test3d"] = new("Vue 3D (ACC)", "3D View (ACC)", "3D-Ansicht (ACC)", "Vista 3D (ACC)", "Vista 3D (ACC)"),
        ["set.view"] = new("Voir", "Preview", "Ansehen", "Ver", "Vedi"),
        ["set.stop"] = new("Arrêter", "Stop", "Stopp", "Parar", "Stop"),
        ["set.vLaunch"] = new("Départ sur la grille : régime optimal, embrayage et pédales", "Grid launch: optimal RPM band, clutch and pedals", "Startaufstellung: optimale Drehzahl, Kupplung und Pedale", "Salida en parrilla: RPM óptimas, embrague y pedales", "Partenza griglia: giri ottimali, frizione e pedali"),
        ["set.vIncident"] = new("Incidents & Slow-Down (iRacing / LMU)", "Incidents & Slow-Down (iRacing / LMU)", "Vorfälle & Slow-Down (iRacing / LMU)", "Incidentes y Slow-Down (iRacing / LMU)", "Incidenti e Slow-Down (iRacing / LMU)"),
        ["set.vFlags"] = new("Drapeaux jaune / bleu en halo sur les bords de l'écran", "Yellow / blue flags as peripheral screen-edge glow", "Gelbe / blaue Flaggen als Leuchten am Bildschirmrand", "Banderas amarilla / azul en halo en los bordes", "Bandiere gialla / blu come alone ai bordi"),
        ["set.vAids"] = new("Flash ABS / Antipatinage autour des pédales", "ABS / Traction Control flash around pedal bars", "ABS / TC-Blitz rund um die Pedalbalken", "Destello ABS / TC alrededor de los pedales", "Flash ABS / TC attorno ai pedali"),
        ["set.vPit"] = new("Stands : limiteur, ravitaillement, durée, carburant, pneus et freins", "Pit lane: limiter, refuel calculator, timer, fuel, tyres and brakes", "Boxengasse: Limiter, Tankrechner, Zeit, Sprit, Reifen und Bremsen", "Boxes: limitador, repostaje, tiempo, combustible, neumáticos y frenos", "Box: limitatore, rifornimento, durata, carburante, gomme e freni"),
        ["set.vLap"] = new("Tour bouclé, meilleur tour et arrivée", "Lap completed, personal best and checkered flag", "Runde beendet, Bestzeit und Ziel", "Vuelta completada, mejor vuelta y meta", "Giro completato, giro veloce e arrivo"),
        ["set.vPlace"] = new("Place gagnée ou perdue", "Position gained or lost", "Platz gewonnen oder verloren", "Posición ganada o perdida", "Posizione guadagnata o persa"),
        ["set.vSetting"] = new("Réglage changé au volant : TC, ABS, cartographie, freins", "In-car setting changed: TC, ABS, engine map, brake bias", "Fahrzeug-Setup geändert: TC, ABS, Map, Bremsbalance", "Ajuste cambiado al volante: TC, ABS, mapa, frenos", "Regolazione al volante: TC, ABS, mappa, freni"),
        ["set.vFuel"] = new("Carburant bas", "Low fuel warning", "Wenig Kraftstoff", "Combustible bajo", "Carburante basso"),
        ["set.vSprint"] = new("Hors course : départ arrêté (0-100, 0-200, 400 m) et chocs", "Free-roam: standing start (0-100, 0-200, 400 m) and impacts", "Freie Fahrt: Stehendstart (0-100, 0-200, 400 m) und Aufprall", "Libre: salida parada (0-100, 0-200, 400 m) e impactos", "Fuori gara: partenza (0-100, 0-200, 400 m) e urti"),

        ["set.col1"] = new("Colonne 1 (gauche)", "Column 1 (left)", "Spalte 1 (links)", "Columna 1 (izq.)", "Colonna 1 (sinistra)"),
        ["set.col2"] = new("Colonne 2", "Column 2", "Spalte 2", "Columna 2", "Colonna 2"),
        ["set.col3"] = new("Colonne 3", "Column 3", "Spalte 3", "Columna 3", "Colonna 3"),
        ["set.col4"] = new("Colonne 4 (droite)", "Column 4 (right)", "Spalte 4 (rechts)", "Columna 4 (der.)", "Colonna 4 (destra)"),
        ["set.center"] = new("Au centre", "Center display", "Mitte", "Centro", "Centro"),
        ["set.rpmBar"] = new("Barre de régime", "RPM shift bar", "Drehzahlbalken", "Barra de RPM", "Barra giri"),
        ["set.duelStyle"] = new("Alerte proximité", "Proximity alert", "Nähe-Anzeige", "Alerta proximidad", "Avviso prossimità"),
        ["set.accent"] = new("Couleur d'accent…", "Accent color…", "Akzentfarbe…", "Color de acento…", "Colore accento…"),
        ["set.tyreCold"] = new("Pneus froids sous (°C)", "Cold tyres below (°C)", "Kalte Reifen unter (°C)", "Neumáticos fríos bajo (°C)", "Gomme fredde sotto (°C)"),
        ["set.tyreHot"] = new("Pneus chauds dès (°C)", "Hot tyres above (°C)", "Heiße Reifen ab (°C)", "Neumáticos calientes desde (°C)", "Gomme calde da (°C)"),
        ["set.pressLow"] = new("Pression mini (psi, 0 = sans)", "Min pressure (psi, 0 = off)", "Min. Druck (psi, 0 = aus)", "Presión mín. (psi, 0 = sin)", "Pressione min (psi, 0 = no)"),
        ["set.pressHigh"] = new("Pression maxi (psi, 0 = sans)", "Max pressure (psi, 0 = off)", "Max. Druck (psi, 0 = aus)", "Presión máx. (psi, 0 = sin)", "Pressione max (psi, 0 = no)"),
        ["set.fuelLaps"] = new("Alerte carburant (tours)", "Low fuel alert (laps)", "Sprit-Warnung (Runden)", "Alerta combustible (vueltas)", "Avviso carburante (giri)"),

        ["set.tDash"] = new("Tableau de bord", "Dashboard", "Dashboard", "Panel", "Cruscotto"),
        ["set.tDashMap"] = new("Tableau de bord + Carte", "Dashboard + Map", "Dashboard + Karte", "Panel + Mapa", "Cruscotto + Mappa"),
        ["set.tSprint"] = new("Départ arrêté", "Launch sprint", "Stehendstart", "Salida parada", "Partenza da fermo"),
        ["set.tFront"] = new("Approche devant", "Closing ahead", "Annäherung vorn", "Coche delante", "Auto davanti"),
        ["set.tSide"] = new("Approche côté", "Side-by-side", "Neben dir", "Coche al lado", "Auto a fianco"),
        ["set.tRear"] = new("Approche derrière", "Closing behind", "Annäherung hinten", "Coche detrás", "Auto dietro"),
        ["set.tGrid"] = new("Départ grille", "Grid launch", "Startaufstellung", "Salida parrilla", "Partenza griglia"),
        ["set.tPits"] = new("Stands", "Pit lane", "Boxengasse", "Boxes", "Box"),
        ["set.tIncident"] = new("Incident", "Incident", "Vorfall", "Incidente", "Incidente"),
        ["set.tBestLap"] = new("Meilleur tour", "Best lap", "Bestzeit", "Mejor vuelta", "Giro veloce"),

        ["set.reset"] = new("Remettre d'origine", "Reset to default", "Zurücksetzen", "Restablecer", "Ripristina predefiniti"),
        ["set.resetAsk"] = new("Remettre l'écran de ce jeu comme à l'origine ?", "Reset this game's screen layout to default?", "Das Layout dieses Spiels zurücksetzen?", "¿Restablecer la pantalla de este juego a los valores de fábrica?", "Ripristinare lo schermo di questo gioco ai valori predefiniti?"),
        ["set.copyAll"] = new("Copier vers les jeux circuit", "Copy to circuit sims", "Auf Rundstrecken-Sims kopieren", "Copiar a sims de circuito", "Copia su sim da circuito"),
        ["set.copyAllAsk"] = new("Copier les 4 colonnes, le centre, la barre et le mode proximité de cet écran vers tous les jeux circuit (iRacing, ACC, AC, EVO, LMU, F1) ?", "Copy the 4 columns, center display, RPM bar and proximity style to all circuit sims (iRacing, ACC, AC, EVO, LMU, F1)?", "Die 4 Spalten, Mitte, Drehzahlbalken und Nähe-Anzeige auf alle Rundstrecken-Sims (iRacing, ACC, AC, EVO, LMU, F1) kopieren?", "¿Copiar las 4 columnas, el centro, la barra y el modo proximidad a todos los sims de circuito (iRacing, ACC, AC, EVO, LMU, F1)?", "Copiare le 4 colonne, il centro, la barra e la modalità prossimità su tutti i sim da circuito (iRacing, ACC, AC, EVO, LMU, F1)?"),
        ["set.copyDone"] = new("Disposition copiée vers tous les jeux circuit", "Layout copied to all circuit sims", "Layout auf alle Rundstrecken-Sims kopiert", "Diseño copiado a todos los sims de circuito", "Layout copiato su tutti i sim da circuito"),
        ["set.saveErr"] = new("Réglages non enregistrés : ", "Settings not saved: ", "Einstellungen nicht gespeichert: ", "Ajustes no guardados: ", "Impostazioni non salvate: "),
    };
}
