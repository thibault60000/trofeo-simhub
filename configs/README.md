# Example SimRacing Rig Configurations

This folder contains ready-to-use reference configuration files for a SimRacing rig (e.g. Ryzen 7 9700X, RTX 5070, 1080p 240 Hz monitor, **MOZA R9** wheelbase, **MOZA KS** wheel, **Thermalright Trofeo Vision** USB screen).

> No passwords, license keys (such as SimHub licenses), or private credentials are included in this folder.

---

## 1. iRacing (`configs/iracing/`)

| File | Target Path | Purpose |
|---|---|---|
| `rendererDX11Monitor.ini` | `%USERPROFILE%\Documents\iRacing\rendererDX11Monitor.ini` | Native 1080p 240 Hz DX11 graphics configuration |
| `app.ini` | `%USERPROFILE%\Documents\iRacing\app.ini` | FFB, iRSDK telemetry, LFE, and general options |

### Graphics Highlights (`rendererDX11Monitor.ini`)
- **Native resolution**: `1920 × 1080`, fullscreen (`fullScreen=1`), `UIScale=85`
- **Anti-aliasing & sharpening**: `MSAASamples=8`, `MSAAUseFilter=2` (Sharp), `Sharpening=1` (`SharpeningAmount=135`, `SharpeningClamp=9`)
- **Lighting & shadows**: `EnableHDR=1`, `SSRLevel=2` (full-res reflections), `ShaderQuality=3`, `StaticShadowRes=3` (4096), `DynamicShadowRes=2` (2048), `DNSMFilter=4` (PCF8P)
- **Latency & frame pacing**: `NvReflexMode=2` (On + Boost), `VerticalSync=0`, `LimitFrameRate=1`, `DesiredFPSLimit=236`
- **Rendered cars**: `MaxCarsToDraw=40`, `MaxCarsToDrawInMirrors=20`

### FFB & Telemetry Highlights (`app.ini`)
- `irsdkEnableMem=1` (required for SimHub and Trofeo SimHub)
- `irsdkLogAllCar=1`, `irsdkUTF8SessionString=1`
- `steeringForceParkedPct=0.33`, `steeringDampingFactor=0.05`, `FFBUseSimpleMinForce=0`

---

## 2. MOZA R9 / Pit House (`configs/moza-pithouse/`)

| File | Import / Target Path | Purpose |
|---|---|---|
| `R9-iRacing.mzpreset` | Import via MOZA Pit House (*Presets*) | **iRacing** motor preset for MOZA R9 |
| `R9-iRacing.json` | *(human-readable reference / Git diff)* | Readable JSON export of the iRacing preset |
| `R9-ACC-GT3.mzpreset` | Import via MOZA Pit House (*Presets*) | **ACC GT3** motor preset for MOZA R9 |
| `R9-ACC-GT3.json` | *(human-readable reference / Git diff)* | Readable JSON export of the ACC GT3 preset |
| `controllerParameterSaver.json` | `%USERPROFILE%\Documents\MOZA Pit House\LocalParameters\controllerParameterSaver.json` | Road feel sensitivity curve & Pit House local parameters |

### MOZA R9 — iRacing Highlights (`R9-iRacing`)
- **Steering angle**: `450°` (base & in-game)
- **FFB gain**: `gameForceFeedbackStrength=100`, **Max torque**: `maximumTorque=70%`
- **Damping & inertia**: `mechanicalDamper=35`, `mechanicalFriction=20`, `naturalInertiaV2=200`, `mechanicalSpringStrength=0`
- **Wheel speed & speed-dependent damping**: `maximumSteeringSpeed=50`, `speedDependentDamping=60` (starting at `100 km/h`)
- **Road feel & equalizer**: flat (`100` across bands), `gameForceFeedbackFilter=50`, `roadEqLevel=1`
- **Hands-off protection**: `safeDrivingEnabled=true` (`safeDrivingMode=2`)
- **Synthetic telemetry vibrations (engine / gear shift / ABS)**: **ALL DISABLED** (`engineVibrationSwitch=false`, `gearShiftVibrationSwitch=false`, `absVibrationSwitch=false`, `gearJoltLevel=0`) — *keep these off in iRacing to avoid violent wheel oscillation.*

### MOZA R9 — ACC GT3 Highlights (`R9-ACC-GT3`)
- `maximumSteeringAngle=450`, `gameForceFeedbackStrength=85`, `maximumTorque=100`
- `mechanicalDamper=45`, `mechanicalFriction=30`, `naturalInertiaV2=150`, `speedDependentDamping=50`
- Telemetry vibrations disabled (`false`), high-frequency equalizer rolled off (`100 / 100 / 100 / 70 / 50 / 40`).

---

## 3. SimHub (`configs/simhub/`)

| File | Target Path | Purpose |
|---|---|---|
| `GlobalSimhubSettings.json` | `C:\Program Files (x86)\SimHub\PluginsData\GlobalSimhubSettings.json` | Global SimHub settings (HTTP port `8888`, units, UI) |

> SimHub license files (`LicenseSimhubSettingsV2_*.json`) are intentionally excluded.

---

## 4. Trofeo SimHub (`configs/trofeo-simhub/`)

| File | Target Path | Purpose |
|---|---|---|
| `reglages.json` | `%APPDATA%\TrofeoSimHub\reglages.json` | Default per-sim column layouts, Spotter/3D mode, dynamic views, brightness & language (`auto`) |

---

## Quick Restore (PowerShell)

Close **iRacing**, **MOZA Pit House**, **SimHub**, and **Trofeo SimHub** first before restoring any file:

```powershell
# Restore iRacing graphics config
Copy-Item .\configs\iracing\rendererDX11Monitor.ini "$env:USERPROFILE\Documents\iRacing\rendererDX11Monitor.ini" -Force

# Restore Trofeo SimHub config
Copy-Item .\configs\trofeo-simhub\reglages.json "$env:APPDATA\TrofeoSimHub\reglages.json" -Force
```
