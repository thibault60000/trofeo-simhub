# Préréglages SimRacing (exemple de configuration)

Ce dossier regroupe des fichiers de configuration prêts à l'emploi pour un rig SimRacing (ex. Ryzen 7 9700X, RTX 5070, écran 1080p 240 Hz, base **MOZA R9**, volant **MOZA KS**, écran **Thermalright Trofeo Vision**).

> Aucun mot de passe, clé de licence (ex. licence SimHub) ni identifiant privé n'est inclus dans ce dossier.

---

## 1. iRacing (`configs/iracing/`)

| Fichier | Chemin de destination | Rôle |
|---|---|---|
| `rendererDX11Monitor.ini` | `%USERPROFILE%\Documents\iRacing\rendererDX11Monitor.ini` | Rendu DX11 natif 1080p 240 Hz |
| `app.ini` | `%USERPROFILE%\Documents\iRacing\app.ini` | FFB, télémétrie iRSDK, LFE et options générales |

### Points clés graphiques (`rendererDX11Monitor.ini`)
- **Résolution native** : `1920 × 1080`, plein écran (`fullScreen=1`), `UIScale=85`
- **Antialiasing & netteté** : `MSAASamples=8`, `MSAAUseFilter=2` (Sharp), `Sharpening=1` (`SharpeningAmount=135`, `SharpeningClamp=9`)
- **Éclairage & ombres** : `EnableHDR=1`, `SSRLevel=2` (reflets pleine résolution), `ShaderQuality=3`, `StaticShadowRes=3` (4096), `DynamicShadowRes=2` (2048), `DNSMFilter=4` (PCF8P)
- **Latence & fluidité** : `NvReflexMode=2` (On + Boost), `VerticalSync=0`, `LimitFrameRate=1`, `DesiredFPSLimit=236`
- **Voitures affichées** : `MaxCarsToDraw=40`, `MaxCarsToDrawInMirrors=20`

### Points clés FFB & Télémétrie (`app.ini`)
- `irsdkEnableMem=1` (requis pour SimHub et Trofeo SimHub)
- `irsdkLogAllCar=1`, `irsdkUTF8SessionString=1`
- `steeringForceParkedPct=0.33`, `steeringDampingFactor=0.05`, `FFBUseSimpleMinForce=0`

---

## 2. MOZA R9 / Pit House (`configs/moza-pithouse/`)

| Fichier | Chemin d'import / destination | Rôle |
|---|---|---|
| `R9-iRacing.mzpreset` | Importer via MOZA Pit House (*Presets*) | Preset **iRacing** pour base MOZA R9 |
| `R9-iRacing.json` | *(référence lisible / diff Git)* | Export JSON lisible du preset iRacing |
| `R9-ACC-GT3.mzpreset` | Importer via MOZA Pit House (*Presets*) | Preset **ACC GT3** pour base MOZA R9 |
| `R9-ACC-GT3.json` | *(référence lisible / diff Git)* | Export JSON lisible du preset ACC GT3 |
| `controllerParameterSaver.json` | `%USERPROFILE%\Documents\MOZA Pit House\LocalParameters\controllerParameterSaver.json` | Courbe de sensibilité route & paramètres locaux Pit House |

### Points clés MOZA R9 — iRacing (`R9-iRacing`)
- **Angle de braquage** : `450°` (base et jeu)
- **Force FFB** : `gameForceFeedbackStrength=100`, **Couple max** : `maximumTorque=70%`
- **Amortissement & inertie** : `mechanicalDamper=35`, `mechanicalFriction=20`, `naturalInertiaV2=200`, `mechanicalSpringStrength=0`
- **Vitesse max volant** : `maximumSteeringSpeed=50`, `speedDependentDamping=60` (dès `100 km/h`)
- **Égaliseur & ressenti route** : plat (`100` sur les bandes), `gameForceFeedbackFilter=50`, `roadEqLevel=1`
- **Protection mains libres** : `safeDrivingEnabled=true` (`safeDrivingMode=2`)
- **Vibrations télémétrie moteur / rapports / ABS** : **TOUTES DÉSACTIVÉES** (`engineVibrationSwitch=false`, `gearShiftVibrationSwitch=false`, `absVibrationSwitch=false`, `gearJoltLevel=0`) — *à laisser désactivées sous iRacing pour éviter les oscillations parasites du volant.*

### Points clés MOZA R9 — ACC GT3 (`R9-ACC-GT3`)
- `maximumSteeringAngle=450`, `gameForceFeedbackStrength=85`, `maximumTorque=100`
- `mechanicalDamper=45`, `mechanicalFriction=30`, `naturalInertiaV2=150`, `speedDependentDamping=50`
- Vibrations télémétrie désactivées (`false`), égaliseur atténué sur les hautes fréquences (`100 / 100 / 100 / 70 / 50 / 40`).

---

## 3. SimHub (`configs/simhub/`)

| Fichier | Chemin de destination | Rôle |
|---|---|---|
| `GlobalSimhubSettings.json` | `C:\Program Files (x86)\SimHub\PluginsData\GlobalSimhubSettings.json` | Réglages généraux SimHub (port HTTP `8888`, langue, unités) |

> Les fichiers de licence SimHub (`LicenseSimhubSettingsV2_*.json`) sont volontairement exclus.

---

## 4. Trofeo SimHub (`configs/trofeo-simhub/`)

| Fichier | Chemin de destination | Rôle |
|---|---|---|
| `reglages.json` | `%APPDATA%\TrofeoSimHub\reglages.json` | Disposition par jeu, mode Spotter/3D, vues dynamiques, luminosité |

---

## Restauration rapide (PowerShell)

Fermer d'abord **iRacing**, **MOZA Pit House**, **SimHub** et **Trofeo SimHub** avant de copier les fichiers souhaités :

```powershell
# Restaurer les graphismes iRacing
Copy-Item .\configs\iracing\rendererDX11Monitor.ini "$env:USERPROFILE\Documents\iRacing\rendererDX11Monitor.ini" -Force

# Restaurer les réglages Trofeo SimHub
Copy-Item .\configs\trofeo-simhub\reglages.json "$env:APPDATA\TrofeoSimHub\reglages.json" -Force
```
