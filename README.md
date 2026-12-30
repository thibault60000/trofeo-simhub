# Trofeo SimHub

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)

Tableau de bord SimRacing temps réel pour écrans USB **Thermalright Trofeo Vision** (`1920 × 440` / `1920 × 462` / `1280 × 480`, VID/PID `0416:5408` et `0416:5409`) piloté directement en **WinUSB** depuis **SimHub** — sans pilote additionnel ni écran virtuel Windows.

![Tableau de bord iRacing et carte 2 prochains virages](apercus/dashboard-iracing.png)

![Spotter et Radar de proximité iRacing](apercus/spotter-iracing.png)

![Radar 2D top-down Assetto Corsa Competizione](apercus/radar-acc.png)

![Compte-tours rond et flash ABS / TC](apercus/aides-evo.png)

---

## Fonctionnalités

- **9 profils de simulations préconfigurés** :
  - **iRacing** (Spotter & Radar dédié, incidents & slow-down, carte orientée de face)
  - **Assetto Corsa Competizione**, **Assetto Corsa**, **Assetto Corsa EVO**
  - **Le Mans Ultimate**, **F1 (22 / 23 / 24 / 25)**, **Rallye (AC Rally / WRC / Dirt)**, **BeamNG.drive** et **Autres jeux**
- **Carte dynamique « 2 prochains virages » orientée de face** :
  - Lit automatiquement les fichiers `.shtl` de SimHub ou enregistre le circuit au 1er tour avec mise en cache locale.
  - Apprend automatiquement le **rapport de boîte optimal par virage** (par jeu, circuit et voiture) et déclenche une **alerte de freinage `FREINE`**.
- **Spotter, Radar 2D & Vue 3D Direct3D 11** (distance de déclenchement réglable de 8 à 50 m, 20 m par défaut) :
  - **iRacing** : vue **Spotter & Radar** 100 % fidèle à la télémétrie réelle d'iRacing (distance longitudinale exacte, chevrons gauche / droite / 2 voitures / 3 de front, halos périphériques rouges + mini-carte conservée).
  - **ACC / AC / EVO / LMU / F1** : choix entre **Radar 2D** (position `(X, Y)` réelle au mètre près) et **Vue 3D** Direct3D 11 avec reflets, bloom et arcs de proximité.
- **3 pages pilotables depuis le volant** : assigne n'importe quel bouton de volant/boîte à boutons (`winmm.dll`, jusqu'à 32 boutons, ex. MOZA KS) pour basculer en piste entre **Tableau de bord**, **Carte & Spotter** et **Stratégie**.
- **Vues dynamiques** : départ sur la grille (régime optimal + 3 pédales), stands (limiteur + calculateur de ravitaillement), drapeaux jaune/bleu/orange en halo périphérique, flash ABS/TC autour des pédales, incidents & slow-down, tour bouclé / meilleur tour / arrivée, place gagnée/perdue, réglage changé au volant, carburant bas, départ arrêté (`0-100`, `0-200`, `400 m`) et chocs.
- **Bascule automatique dans SimHub** : détecte l'ouverture d'un jeu et sélectionne automatiquement le profil correspondant (`SimHubWPF.exe -switchgame`).
- **Gestion automatique de TRCC & mode nuit** : ferme TRCC proprement au besoin (et le relance ensuite), plafonne la luminosité à 45 % entre 21h et 7h si activé.

---

## Prérequis & Installation

- **Windows 10 / 11 (x64)** (.NET Framework 4.8 inclus dans Windows)
- **SimHub** lancé avec son API HTTP par défaut (`http://127.0.0.1:8888`)
- Écran USB **Thermalright Trofeo Vision** (`VID_0416`, `PID_5408` ou `5409`)

1. Télécharge ou compile `Installer-Trofeo-SimHub-<version>.exe`.
2. Lance l'installateur (installation utilisateur, **aucun droit administrateur requis**).
3. Lance **SimHub**, puis **Trofeo SimHub** depuis le menu Démarrer.
   - Fermer la fenêtre de réglages laisse l'application active dans la zone de notification (double-clic pour rouvrir, clic droit pour quitter).
   - Réglages utilisateur enregistrés dans `%APPDATA%\TrofeoSimHub\reglages.json`.

> Un seul programme à la fois peut piloter l'écran USB : ferme tout autre logiciel de gestion d'écran (ex. TRCC) pendant tes sessions.

---

## Compiler depuis les sources

Prérequis : **.NET SDK** (C# 13, ciblage `net48`) et **NSIS** (`makensis.exe` dans le `PATH`, pour générer l'installateur).

```powershell
powershell -ExecutionPolicy Bypass -File .\construire.ps1
```

### Tests hors-ligne (sans écran USB)

```powershell
# Rendu statique d'un profil (iracing, acc, ac, evo, lmu, f1, rally, beamng, autre)
.\dist\TrofeoSimHub.exe --demo iracing --image apercu.png

# Rendu d'une vue dynamique à des instants précis (duel, devant, radar, depart, stands, incident, drapeau, aides, tour, place, reglage, essence, sprint)
.\dist\TrofeoSimHub.exe --demo iracing:duel --image spotter.png --secondes 6.5

# Captures automatiques de la fenêtre Réglages (sur l'écran secondaire si présent)
.\dist\TrofeoSimHub.exe --apercu fenetre
```

---

## Architecture du projet

| Fichier(s) | Rôle |
|---|---|
| `Games.cs` | Définition des 9 profils de jeux, blocs et formules SimHub |
| `Board.cs`, `Board.Map.cs`, `Board.Spotter.cs`, `Board.Chase.cs`, `Board.Events.cs` | Moteur de rendu 2D GDI+ (30 ips) et HUD |
| `Models.cs`, `Scene.cs`, `Scene.hlsl` | Maillage procédural SDF et rendu 3D Direct3D 11 |
| `TrackMap.cs` | Lecture `.shtl` SimHub, détection de virages, cache et apprentissage des rapports |
| `Telemetry.cs`, `Reader.cs` | Client HTTP asynchrone SimHub (`GetGameData`, `Getaheadbehinddata`, `GetLeaderboarddata`) |
| `Director.cs` | Machine à états des vues dynamiques |
| `WheelInput.cs` | Détection native `winmm.dll` des boutons volant |
| `GameWatcher.cs` | Détection des processus jeux et bascule automatique dans SimHub |
| `Panel.cs`, `Show.cs`, `Trcc.cs` | Protocole WinUSB Trofeo Vision, boucle d'envoi JPEG et gestion TRCC |
| `Settings.cs`, `DarkCombo.cs`, `Config.cs`, `Program.cs` | Fenêtre de réglages sombre, persistance JSON et point d'entrée |
| [`configs/`](configs/README.md) | Exemples de configurations SimRacing (iRacing, MOZA R9, SimHub, Trofeo) |

---

## Crédits & Licence

- Protocole USB Trofeo Vision documenté grâce au projet [thermalright-trcc-linux](https://github.com/Lexonight1/thermalright-trcc-linux) (Lexonight1).
- Télémétrie fournie par [SimHub](https://www.simhubdash.com/).
- Distribué sous licence **GNU General Public License v3.0 (GPL-3.0-or-later)** — voir [LICENSE](LICENSE).
  - Utilisation, étude, modification et partage libres.
  - **Copyleft fort** : toute redistribution ou œuvre dérivée doit conserver les mentions de copyright d'origine et **publier l'intégralité de son code source sous licence GNU GPLv3** (réutilisation dans un logiciel propriétaire / fermé interdite).
