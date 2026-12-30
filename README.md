# Trofeo SimHub

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![Languages: FR / EN / DE / ES / IT](https://img.shields.io/badge/Languages-FR%20%7C%20EN%20%7C%20DE%20%7C%20ES%20%7C%20IT-1f6feb.svg)](#-multi-langue--interface)

Tableau de bord SimRacing temps réel pour écrans USB **Thermalright Trofeo Vision** (`1920 × 440` / `1920 × 462` / `1280 × 480`, VID/PID `0416:5408` et `0416:5409`) piloté directement en **WinUSB** depuis **SimHub** — sans pilote additionnel ni écran virtuel Windows.

> *Real-time SimRacing cockpit dashboard for Thermalright Trofeo Vision USB screens via SimHub — built-in auto-detected multi-language UI & HUD (FR / EN / DE / ES / IT).*

![Tableau de bord iRacing et carte 2 prochains virages](apercus/dashboard-iracing.png)

---

## Fonctionnalités

- **Multi-langue intégré avec détection automatique & drapeaux** : détecte automatiquement la langue de Windows au premier lancement (**Français**, **English**, **Deutsch**, **Español**, **Italiano**) et traduit en direct l'interface, le menu tray et tout le HUD de l'écran USB.
- **9 profils de simulations préconfigurés** :
  - **iRacing** (Spotter & Radar dédié, incidents & slow-down, carte orientée de face)
  - **Assetto Corsa Competizione**, **Assetto Corsa**, **Assetto Corsa EVO**
  - **Le Mans Ultimate**, **F1 (22 / 23 / 24 / 25)**, **Rallye (AC Rally / WRC / Dirt)**, **BeamNG.drive** et **Autres jeux**
- **Carte dynamique « 2 prochains virages » orientée de face** :
  - Lit automatiquement les fichiers `.shtl` de SimHub ou enregistre le circuit au 1er tour avec mise en cache locale.
  - Apprend automatiquement le **rapport de boîte optimal par virage** (par jeu, circuit et voiture) et déclenche une **alerte de freinage `FREINE` / `BRAKE`**.
- **Spotter, Radar 2D & Vue 3D Direct3D 11** (distance de déclenchement réglable de `8` à `50 m`, `20 m` par défaut) :
  - **iRacing** : vue **Spotter & Radar** 100 % fidèle à la télémétrie réelle d'iRacing (distance longitudinale exacte, chevrons gauche / droite / 2 voitures / 3 de front, halos périphériques rouges + mini-carte conservée).
  - **ACC / AC / EVO / LMU / F1** : choix entre **Radar 2D** (position `(X, Y)` réelle au mètre près) et **Vue 3D** Direct3D 11 avec reflets, bloom et arcs de proximité.
- **3 pages pilotables depuis le volant** : assigne n'importe quel bouton de volant/boîte à boutons (`winmm.dll`, jusqu'à 32 boutons, ex. MOZA KS) pour basculer en piste entre **Tableau de bord**, **Carte & Spotter** et **Stratégie**.
- **Vues dynamiques** : départ sur la grille (régime optimal + 3 pédales), stands (limiteur + calculateur de ravitaillement), drapeaux jaune/bleu/orange en halo périphérique, flash ABS/TC autour des pédales, incidents & slow-down, tour bouclé / meilleur tour / arrivée, place gagnée/perdue, réglage changé au volant, carburant bas, départ arrêté (`0-100`, `0-200`, `400 m`) et chocs.
- **Bascule automatique dans SimHub** : détecte l'ouverture d'un jeu et sélectionne automatiquement le profil correspondant (`SimHubWPF.exe -switchgame`).
- **Gestion automatique de TRCC & mode nuit** : ferme TRCC proprement au besoin (et le relance ensuite), plafonne la luminosité à 45 % entre 21h et 7h si activé.

---

## Multi-langue & Interface

L'interface sombre de réglages permet de changer la langue à la volée (sélecteur avec drapeaux dans **Général** et en bas de la barre latérale), personnaliser chaque colonne, tester chaque vue sur l'aperçu et sur l'écran USB en 1 clic, et copier une disposition vers tous les jeux circuit.

| Général & sélecteur de langue (FR) | Vues dynamiques (English UI) |
|---|---|
| ![Réglages Général FR](apercus/settings-general-fr.png) | ![Dynamic views EN](apercus/settings-views-en.png) |

![Profil iRacing et aperçu temps réel](apercus/settings-iracing-fr.png)

---

## Galerie des écrans

### Variantes par simulation

**iRacing (FR & EN) — Voitures proches, carte 2 virages, rapport en grand, points RPM**
![Dashboard iRacing FR](apercus/dashboard-iracing.png)
![Dashboard iRacing EN](apercus/dashboard-iracing-en.png)

**Assetto Corsa Competizione — Pneus (°C / psi / usure), barre RPM centrée**
![Dashboard ACC](apercus/dashboard-acc.png)

**Assetto Corsa EVO — Compte-tours rond, barres pédales verticales**
![Dashboard AC EVO](apercus/dashboard-evo.png)

**Le Mans Ultimate — Énergie virtuelle, batterie hybride, vitesse en grand**
![Dashboard LMU](apercus/dashboard-lmu.png)

**BeamNG.drive — Moteur, trajet, force G, voyants**
![Dashboard BeamNG](apercus/dashboard-beamng.png)

---

### Proximité : Spotter, Radar 2D & Vue 3D

**iRacing — Spotter & Radar ±20 m + mini-carte**
![Spotter iRacing](apercus/spotter-iracing.png)

**ACC / AC / EVO / LMU / F1 — Radar 2D top-down `(X, Y)`**
![Radar 2D ACC](apercus/radar-acc.png)

**ACC / AC / EVO / LMU — Vue 3D Direct3D 11 (reflets, arcs de proximité, mini-carte)**
![Vue 3D Direct3D 11](apercus/chase-3d-acc.png)

---

### Vues dynamiques & alertes en piste

**Départ sur la grille (régime optimal + Embrayage / Frein / Accélérateur)**
![Vue départ grille](apercus/view-launch.png)

**Stands (limiteur, calculateur de ravitaillement, durée, pneus & freins)**
![Vue stands](apercus/view-pits.png)

**Flash ABS / TC autour des pédales (compatible mode compteur rond)**
![Flash ABS TC](apercus/view-aides.png)

**Incidents & Slow-Down (iRacing / LMU)**
![Alerte incident](apercus/view-incident.png)

**Drapeaux jaune / bleu en halo périphérique**
![Drapeaux halo](apercus/view-flags.png)

**Hors course — Départ arrêté (`0-100`, `0-200`, `400 m`)**
![Départ arrêté BeamNG](apercus/view-sprint.png)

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
# Rendu statique d'un profil (iracing, acc, ac, evo, lmu, f1, rally, beamng, autre) dans la langue souhaitée
.\dist\TrofeoSimHub.exe --lang en --demo iracing --image apercu.png

# Rendu d'une vue dynamique à des instants précis (duel, devant, radar, depart, stands, incident, drapeau, aides, tour, place, reglage, essence, sprint)
.\dist\TrofeoSimHub.exe --demo iracing:duel --image spotter.png --secondes 6.5

# Captures automatiques de la fenêtre Réglages (sur l'écran secondaire si présent)
.\dist\TrofeoSimHub.exe --apercu fenetre
```

---

## Architecture du projet

| Fichier(s) | Rôle |
|---|---|
| `I18n.cs` | Détection auto de langue, traductions (`FR / EN / DE / ES / IT`) et rendu vectoriel des drapeaux |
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
