# Trofeo SimHub

[![Website](https://img.shields.io/badge/Website-Trofeo%20SimHub-3e8bff.svg)](https://thibault60000.github.io/trofeo-simhub/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![Languages: EN / FR / DE / ES / IT](https://img.shields.io/badge/Languages-EN%20%7C%20FR%20%7C%20DE%20%7C%20ES%20%7C%20IT-1f6feb.svg)](#multi-language--settings-ui)
[![Release](https://img.shields.io/github/v/release/thibault60000/trofeo-simhub?color=2ea44f)](https://github.com/thibault60000/trofeo-simhub/releases/latest)

Real-time SimRacing cockpit dashboard for **Thermalright Trofeo Vision** USB screens (`1920 × 440` / `1920 × 462` / `1280 × 480`, VID/PID `0416:5408` and `0416:5409`) driven directly over **WinUSB** from **SimHub** — no extra driver and no virtual Windows monitor required.

![iRacing Dashboard & Heading-Up 2-Corner Track Map](apercus/dashboard-iracing.png)

---

## Features

- **Built-in multi-language UI & HUD with auto-detection & flags**: automatically detects your Windows display language on first launch (**English**, **Français**, **Deutsch**, **Español**, **Italiano**) and switches the Settings window, tray menu, and live USB HUD instantly with zero restart.
- **9 pre-configured racing sim profiles**:
  - **iRacing** (dedicated ±20 m Spotter & Radar, incidents & slow-down alerts, heading-up corner map)
  - **Assetto Corsa Competizione**, **Assetto Corsa**, **Assetto Corsa EVO**
  - **Le Mans Ultimate**, **F1 (22 / 23 / 24 / 25)**, **Rally (AC Rally / WRC / Dirt)**, **BeamNG.drive**, and **Other games**
- **Heading-up "Next 2 Corners" track map**:
  - Automatically loads SimHub `.shtl` track maps or records the circuit on Lap 1 and caches it locally.
  - Auto-learns **optimal corner gears** per `(sim, track, car)` and triggers a pulsing **`BRAKE`** alert when approaching a corner too fast.
- **Spotter, 2D Radar & Direct3D 11 3D Chase View** (configurable trigger distance from `8` to `50 m`, default `20 m`):
  - **iRacing**: honest **Spotter & Longitudinal Radar** matching real iRacing telemetry (exact ahead/behind distance, pulsing left / right / 2-car / 3-wide chevrons, peripheral red edge glow, plus compact 2-corner mini-map).
  - **ACC / AC / EVO / LMU / F1**: choose between top-down **2D Radar** (true `(X, Y)` rival positions to the metre) or **Direct3D 11 3D View** with wet asphalt reflections, bloom, and proximity arcs.
- **3 cockpit pages from your steering wheel**: bind any wheel or button-box button (`winmm.dll`, up to 32 buttons, e.g. MOZA KS) to cycle on track between **Dashboard**, **Map & Spotter**, and **Strategy**.
- **Dynamic on-track overlays**: standing grid launch (optimal RPM band + Clutch / Brake / Throttle), pit lane (limiter + refuel calculator + timer + tyres & brakes), yellow/blue/orange peripheral flag glow, ABS/TC tactile flashes around pedal bars (horizontal & round dial), incidents & slow-down, lap / personal best / checkered flag, position gained/lost, in-car setting changes, low fuel, standing-start sprint (`0–100`, `0–200`, `400 m`), and impact alerts.
- **Automatic SimHub game switching**: detects launching sim processes and switches SimHub's active profile automatically (`SimHubWPF.exe -switchgame`).
- **Automatic TRCC hand-off & auto night mode**: cleanly closes Thermalright TRCC when needed (and restarts it afterwards), and optionally caps brightness at 45% between 21:00 and 07:00.

---

## Multi-Language & Settings UI

The dark Settings window lets you switch languages live via the vector-flag picker (in **General** and pinned at the bottom of the sidebar), customize all 4 columns, test any view on both the live preview and your physical Trofeo USB screen in one click, and copy a layout across all circuit sims.

| General & Flag Language Picker (English) | Dynamic Views & Live Preview (English) |
|---|---|
| ![Settings General EN](apercus/settings-general-en.png) | ![Settings Dynamic Views EN](apercus/settings-views-en.png) |

| Per-Game Profile Editor (iRacing) | Multi-Language Live Switch (Français) |
|---|---|
| ![Settings iRacing EN](apercus/settings-iracing-en.png) | ![Settings General FR](apercus/settings-general-fr.png) |

---

## Screen Gallery

### Per-Sim Dashboard Variants

**iRacing — Relative standings, 2-corner map with learned gears, large gear & dot RPM bar**
![iRacing Dashboard](apercus/dashboard-iracing.png)

**Assetto Corsa Competizione — Tyres (°C / psi / wear) & center-inward RPM bar**
![ACC Dashboard](apercus/dashboard-acc.png)

**Assetto Corsa EVO — Round tachometer & vertical brake/throttle bars**
![AC EVO Dashboard](apercus/dashboard-evo.png)

**Le Mans Ultimate — Virtual Energy, hybrid battery & large speed readout**
![LMU Dashboard](apercus/dashboard-lmu.png)

**BeamNG.drive — Engine temps, trip odometer, G-Force & dashboard indicators**
![BeamNG Dashboard](apercus/dashboard-beamng.png)

---

### Proximity: Spotter, 2D Radar & 3D View

**iRacing — Dedicated ±20 m Spotter & Radar + mini-map**
![iRacing Spotter & Radar](apercus/spotter-iracing.png)

**ACC / AC / EVO / LMU / F1 — True `(X, Y)` Top-Down 2D Radar**
![ACC 2D Radar](apercus/radar-acc.png)

**ACC / AC / EVO / LMU — Direct3D 11 3D Chase View (wet reflections, proximity arcs & mini-map)**
![Direct3D 11 3D View](apercus/chase-3d-acc.png)

---

### Dynamic Overlays & On-Track Alerts

**Grid Launch (optimal RPM zone + Clutch / Brake / Throttle bars)**
![Grid Launch View](apercus/view-launch.png)

**Pit Lane (limiter, refuel calculator, pit timer, tyres & brakes)**
![Pit Lane View](apercus/view-pits.png)

**ABS / TC Tactile Flash (also supports round tachometer mode)**
![ABS TC Flash](apercus/view-aides.png)

**Incidents & Slow-Down Alert (iRacing / LMU)**
![Incident Alert](apercus/view-incident.png)

**Yellow / Blue Peripheral Flag Glow**
![Flag Edge Glow](apercus/view-flags.png)

**Free-Roam — Standing Start Sprint (`0–100`, `0–200`, `400 m`)**
![Standing Start Sprint](apercus/view-sprint.png)

---

## Requirements & Installation

- **Windows 10 / 11 (x64)** (.NET Framework 4.8 is built into Windows)
- **SimHub** running with its default HTTP API enabled (`http://127.0.0.1:8888`)
- **Thermalright Trofeo Vision** USB screen (`VID_0416`, `PID_5408` or `5409`)

1. Download **`Installer-Trofeo-SimHub-3.3.0.exe`** from the [Latest Release](https://github.com/thibault60000/trofeo-simhub/releases/latest) (or build from source).
2. Run the installer (per-user install, **no administrator rights required**).
3. Launch **SimHub**, then open **Trofeo SimHub** from the Start Menu.
   - Closing the Settings window keeps the app running in the system tray (double-click to reopen, right-click to quit).
   - User settings are saved in `%APPDATA%\TrofeoSimHub\reglages.json`.

> Only one application can control the USB screen at a time: close any other screen utility (such as TRCC) while racing.

---

## Building from Source

Prerequisites: **.NET SDK** (C# 13 targeting `net48`) and **NSIS** (`makensis.exe` on `PATH`, for building the Windows installer).

```powershell
powershell -ExecutionPolicy Bypass -File .\construire.ps1
```

### Offline Rendering & Testing (No USB Screen Needed)

```powershell
# Render a static sim profile (iracing, acc, ac, evo, lmu, f1, rally, beamng, autre) in any language (en, fr, de, es, it)
.\dist\TrofeoSimHub.exe --lang en --demo iracing --image preview.png

# Render a dynamic overlay at specific timestamps (duel, devant, radar, depart, stands, incident, drapeau, aides, tour, place, reglage, essence, sprint)
.\dist\TrofeoSimHub.exe --lang en --demo iracing:duel --image spotter.png --secondes 6.5

# Capture Settings window pages automatically (opens on secondary monitor if available)
.\dist\TrofeoSimHub.exe --lang en --apercu settings
```

---

## Project Architecture

| File(s) | Responsibility |
|---|---|
| `I18n.cs` | Auto language detection, translations (`EN / FR / DE / ES / IT`), and vector flag drawing |
| `Games.cs` | 9 sim profiles, default layouts, and SimHub JS extra-data queries |
| `Board.cs`, `Board.Map.cs`, `Board.Spotter.cs`, `Board.Chase.cs`, `Board.Events.cs` | 30 fps GDI+ 2D HUD rendering engine |
| `Models.cs`, `Scene.cs`, `Scene.hlsl` | Procedural SDF car mesh and Direct3D 11 3D chase renderer |
| `TrackMap.cs` | SimHub `.shtl` parser, corner detection, local track cache, and corner gear learning |
| `Telemetry.cs`, `Reader.cs` | Async SimHub HTTP client (`GetGameData`, `Getaheadbehinddata`, `GetLeaderboarddata`) |
| `Director.cs` | Dynamic overlay state machine |
| `WheelInput.cs` | Native `winmm.dll` steering-wheel button polling (up to 32 buttons) |
| `GameWatcher.cs` | Running sim detection and automatic SimHub profile switching |
| `Panel.cs`, `Show.cs`, `Trcc.cs` | Trofeo Vision WinUSB protocol, JPEG frame loop, and TRCC process hand-off |
| `Settings.cs`, `DarkCombo.cs`, `Config.cs`, `Program.cs` | Dark WinForms Settings UI, JSON persistence, and entry point |
| [`configs/`](configs/README.md) | Example SimRacing rig configs (iRacing, MOZA R9 Pit House, SimHub, Trofeo) |
| [`hardware/moza-r9-mount/`](hardware/moza-r9-mount/README.md) | Zero-support 3D-printable MOZA R9 mount (`.3mf` + CAD views & print guide) |

---

## Credits & License

- Trofeo Vision USB protocol documented thanks to [thermalright-trcc-linux](https://github.com/Lexonight1/thermalright-trcc-linux) (Lexonight1).
- Telemetry powered by [SimHub](https://www.simhubdash.com/).
- Licensed under the **GNU General Public License v3.0 (GPL-3.0-or-later)** — see [LICENSE](LICENSE).
  - Free to use, study, modify, and share.
  - **Strong copyleft**: any redistribution or derivative work must keep the original copyright notices and **release its complete source code under GNU GPLv3** (closed-source / proprietary redistribution is not permitted).
