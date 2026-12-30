(() => {
  const REPO = 'thibault60000/trofeo-simhub';
  const RAW = `https://raw.githubusercontent.com/${REPO}/main/apercus`;
  const FALLBACK_VER = 'v3.3.0';
  const FALLBACK_DL = `https://github.com/${REPO}/releases/latest/download/Installer-Trofeo-SimHub-3.3.0.exe`;

  const SCREENS = [
    { id: 'iracing', file: 'dashboard-iracing.png', en: 'iRacing', fr: 'iRacing', descEn: 'Relative standings, heading-up 2-corner map with learned gears & dot RPM bar', descFr: 'Voitures proches, carte 2 prochains virages avec rapports appris & points RPM' },
    { id: 'spotter', file: 'spotter-iracing.png', en: 'Spotter ±20 m', fr: 'Spotter ±20 m', descEn: 'Honest iRacing longitudinal radar + pulsing side-by-side chevrons & edge glow', descFr: 'Radar longitudinal fidèle iRacing + chevrons côte à côte & halos périphériques' },
    { id: 'radar', file: 'radar-acc.png', en: '2D Radar', fr: 'Radar 2D', descEn: 'True (X, Y) top-down rival positions to the metre for ACC / AC / EVO / LMU / F1', descFr: 'Positions rivales 2D (X, Y) réelles au mètre près pour ACC / AC / EVO / LMU / F1' },
    { id: '3d', file: 'chase-3d-acc.png', en: '3D View', fr: 'Vue 3D', descEn: 'Direct3D 11 3D chase camera with wet asphalt reflections, proximity arcs & mini-map', descFr: 'Vue 3D Direct3D 11 avec reflets humides, arcs de proximité & mini-carte' },
    { id: 'acc', file: 'dashboard-acc.png', en: 'ACC', fr: 'ACC', descEn: 'Tyre temps, target pressures (psi), wear bars & center-inward shift lights', descFr: 'Températures pneus, pressions cibles (psi), usure & LEDs vers le centre' },
    { id: 'evo', file: 'dashboard-evo.png', en: 'AC EVO', fr: 'AC EVO', descEn: 'Round tachometer dial with vertical brake & throttle bars', descFr: 'Compte-tours rond avec barres de frein et d’accélérateur verticales' },
    { id: 'lmu', file: 'dashboard-lmu.png', en: 'LMU', fr: 'LMU', descEn: 'Virtual Energy, hybrid battery SoC & large speed readout', descFr: 'Énergie virtuelle, batterie hybride & vitesse en grand' },
    { id: 'launch', file: 'view-launch.png', en: 'Grid Launch', fr: 'Départ grille', descEn: 'Optimal launch RPM target zone + Clutch / Brake / Throttle bars', descFr: 'Zone de régime optimal + barres Embrayage / Frein / Accélérateur' },
    { id: 'pits', file: 'view-pits.png', en: 'Pit Lane', fr: 'Stands', descEn: 'Pit limiter banner, refuel calculator (+L to finish), pit timer, tyres & brakes', descFr: 'Limiteur, calculateur de ravitaillement (+L), durée, pneus & freins' },
    { id: 'aides', file: 'view-aides.png', en: 'ABS / TC', fr: 'ABS / TC', descEn: 'Instant tactile ABS & TC flash framing horizontal or round-dial pedal bars', descFr: 'Flash tactile ABS & TC autour des pédales (compatible compteur rond)' },
    { id: 'flags', file: 'view-flags.png', en: 'Flags', fr: 'Drapeaux', descEn: 'Peripheral screen-edge glow for Yellow, Blue & Meatball flags', descFr: 'Halos périphériques sur les bords pour drapeaux Jaune, Bleu & Réparations' },
    { id: 'beamng', file: 'dashboard-beamng.png', en: 'BeamNG', fr: 'BeamNG', descEn: 'Engine temps, trip odometer, G-Force meter & dashboard warning indicators', descFr: 'Températures moteur, trajet, Force G & voyants tableau de bord' }
  ];

  const I18N = {
    en: {
      'nav.preview': 'Preview',
      'nav.features': 'Features',
      'nav.ui': 'Settings UI',
      'nav.install': 'Install',
      'nav.download': 'Download',
      'hero.eyebrow': 'Open Source · GNU GPLv3 · Direct WinUSB',
      'hero.title': 'Turn your <span>Trofeo Vision</span> into a live SimRacing cockpit.',
      'hero.sub': 'Real-time SimHub telemetry on Thermalright Trofeo Vision USB screens — 30 fps, heading-up 2-corner map, ±20 m Spotter & 3D View, 5 languages. Zero extra driver, zero virtual monitor.',
      'hero.dl': 'Download Installer',
      'hero.gh': 'View on GitHub',
      'hero.m1': 'Windows 10 / 11 (x64)',
      'hero.m2': 'No admin rights required',
      'hero.m3': 'EN · FR · DE · ES · IT auto-detect',
      'feat.kicker': 'Built for racing',
      'feat.title': 'Everything you actually need at 250 km/h',
      'feat.desc': 'High-contrast telemetry designed to stay readable in peripheral vision without looking away from the apex.',
      'f1.tag': 'Navigation',
      'f1.title': 'Heading-up 2-corner map & learned gears',
      'f1.desc': 'Reads SimHub .shtl maps or auto-records Lap 1. Learns your apex gear per car & track and flashes a BRAKE alert before tight corners.',
      'f2.tag': 'Awareness',
      'f2.title': 'iRacing Spotter ±20 m, 2D Radar & 3D View',
      'f2.desc': '100% honest longitudinal radar & pulsing side chevrons for iRacing, plus true (X, Y) 2D Radar and Direct3D 11 3D chase view for ACC, EVO, LMU & F1.',
      'f3.tag': 'Hardware',
      'f3.title': 'Direct WinUSB — no virtual screen',
      'f3.desc': 'Talks straight to Thermalright Trofeo Vision (0416:5408 / 5409) at 30 fps. Automatically hands off Thermalright TRCC and restores it on exit.',
      'f4.tag': 'Wheel control',
      'f4.title': '3 cockpit pages from your steering wheel',
      'f4.desc': 'Bind any button on your wheel or button box (winmm.dll, up to 32 buttons) to cycle between Dashboard, Map & Spotter, and Strategy.',
      'f5.tag': 'Multi-language',
      'f5.title': 'Auto-detected 5-language UI & HUD',
      'f5.desc': 'Detects your Windows language automatically (English, Français, Deutsch, Español, Italiano) with crisp vector flags and instant live switching.',
      'f6.tag': 'Dynamic overlays',
      'f6.title': 'Smart on-track alerts & auto night mode',
      'f6.desc': 'Grid launch RPM band, pit refuel calculator, peripheral flag glow, ABS/TC flashes, incidents & slow-down, auto SimHub game switch & night dim.',
      'ui.kicker': 'Zero config files to edit',
      'ui.title': 'Dark Settings UI with live USB preview',
      'ui.desc': 'Customize all 4 columns, thresholds, proximity distance (8–50 m), wheel button, and test any overlay live on your physical screen in one click.',
      'ui.s1': 'General & vector flag language selector',
      'ui.s2': 'Dynamic overlays & live preview',
      'ui.s3': 'Per-sim layout & 1-click visual tests',
      'ui.s4': 'Instant multi-language switch (FR / EN / DE / ES / IT)',
      'inst.kicker': 'Ready in 30 seconds',
      'inst.title': 'Quick Install',
      'inst.s1t': 'Download & run the installer',
      'inst.s1d': 'Per-user Windows install — no administrator prompt, updates keep all your settings.',
      'inst.s2t': 'Keep SimHub running',
      'inst.s2d': 'Trofeo SimHub connects to SimHub’s local HTTP API (port 8888) and auto-switches games.',
      'inst.s3t': 'Hit the track',
      'inst.s3d': 'Your Trofeo Vision switches automatically to the active sim’s cockpit profile.',
      'dl.version': 'Latest release',
      'dl.size': 'Installer size',
      'dl.hw': 'Supported panels',
      'dl.license': 'License',
      'dl.all': 'All releases & changelog',
      'foot.copy': 'Open-source under GNU GPLv3 · Built for the SimRacing community.',
      'foot.configs': 'Rig Configs (iRacing & MOZA R9)',
      'foot.issues': 'Report an Issue'
    },
    fr: {
      'nav.preview': 'Aperçu',
      'nav.features': 'Fonctions',
      'nav.ui': 'Interface',
      'nav.install': 'Installer',
      'nav.download': 'Télécharger',
      'hero.eyebrow': 'Open Source · GNU GPLv3 · WinUSB direct',
      'hero.title': 'Transforme ton <span>Trofeo Vision</span> en vrai cockpit SimRacing.',
      'hero.sub': 'Télémétrie SimHub temps réel sur écran USB Thermalright Trofeo Vision — 30 ips, carte 2 prochains virages de face, Spotter ±20 m & Vue 3D, 5 langues. Sans pilote ni écran virtuel.',
      'hero.dl': 'Télécharger l’installateur',
      'hero.gh': 'Voir sur GitHub',
      'hero.m1': 'Windows 10 / 11 (x64)',
      'hero.m2': 'Aucun droit admin requis',
      'hero.m3': 'FR · EN · DE · ES · IT détection auto',
      'feat.kicker': 'Pensé pour la piste',
      'feat.title': 'L’essentiel lisible à 250 km/h',
      'feat.desc': 'Une télémétrie très contrastée conçue pour rester lisible en vision périphérique sans quitter le point de corde.',
      'f1.tag': 'Navigation',
      'f1.title': 'Carte 2 prochains virages & rapports appris',
      'f1.desc': 'Lit les cartes .shtl de SimHub ou trace le circuit au 1er tour. Apprend tes rapports par virage et déclenche une alerte FREINE avant les virages serrés.',
      'f2.tag': 'Proximité',
      'f2.title': 'Spotter iRacing ±20 m, Radar 2D & Vue 3D',
      'f2.desc': 'Radar longitudinal 100 % fidèle + chevrons rouges pour iRacing, plus Radar 2D (X, Y) réel et Vue 3D Direct3D 11 pour ACC, EVO, LMU & F1.',
      'f3.tag': 'Matériel',
      'f3.title': 'WinUSB direct — aucun écran virtuel',
      'f3.desc': 'Pilote directement le Thermalright Trofeo Vision (0416:5408 / 5409) à 30 ips. Ferme TRCC proprement au besoin et le relance ensuite.',
      'f4.tag': 'Volant',
      'f4.title': '3 pages pilotables depuis le volant',
      'f4.desc': 'Assigne n’importe quel bouton de volant (winmm.dll, jusqu’à 32 boutons) pour alterner Tableau de bord, Carte & Spotter, et Stratégie.',
      'f5.tag': 'Multi-langue',
      'f5.title': '5 langues détectées automatiquement',
      'f5.desc': 'Détecte la langue Windows au lancement (Français, English, Deutsch, Español, Italiano) avec drapeaux vectoriels et bascule instantanée.',
      'f6.tag': 'Vues dynamiques',
      'f6.title': 'Alertes en piste & mode nuit auto',
      'f6.desc': 'Départ grille, stands + ravitaillement, drapeaux en halo, flash ABS/TC, incidents & slow-down, bascule auto du jeu dans SimHub & mode nuit.',
      'ui.kicker': 'Zéro fichier à éditer',
      'ui.title': 'Réglages sombres avec aperçu USB en direct',
      'ui.desc': 'Personnalise les 4 colonnes, seuils, distance de déclenchement (8–50 m), bouton volant, et teste chaque visuel sur ton écran USB en 1 clic.',
      'ui.s1': 'Général & sélecteur de langue avec drapeaux',
      'ui.s2': 'Vues dynamiques & aperçu temps réel',
      'ui.s3': 'Profil par jeu & tests visuels en 1 clic',
      'ui.s4': 'Changement de langue en direct (FR / EN / DE / ES / IT)',
      'inst.kicker': 'Prêt en 30 secondes',
      'inst.title': 'Installation rapide',
      'inst.s1t': 'Télécharge et lance l’installateur',
      'inst.s1d': 'Installation utilisateur Windows — aucun droit admin, les mises à jour gardent tes réglages.',
      'inst.s2t': 'Laisse SimHub lancé',
      'inst.s2d': 'Trofeo SimHub lit l’API HTTP locale de SimHub (port 8888) et sélectionne automatiquement tes jeux.',
      'inst.s3t': 'Prends la piste',
      'inst.s3d': 'Ton Trofeo Vision bascule tout seul sur le tableau de bord du jeu actif.',
      'dl.version': 'Dernière version',
      'dl.size': 'Taille installateur',
      'dl.hw': 'Écrans compatibles',
      'dl.license': 'Licence',
      'dl.all': 'Toutes les releases & notes',
      'foot.copy': 'Open source sous GNU GPLv3 · Conçu pour la communauté SimRacing.',
      'foot.configs': 'Configs Rig (iRacing & MOZA R9)',
      'foot.issues': 'Signaler un bug'
    }
  };

  let lang = (navigator.language || 'en').toLowerCase().startsWith('fr') ? 'fr' : 'en';
  let activeId = SCREENS[0].id;

  const imgEl = document.getElementById('bezel-img');
  const titleEl = document.getElementById('bezel-title');
  const descEl = document.getElementById('bezel-desc');
  const tabsEl = document.getElementById('screen-tabs');
  const lightbox = document.getElementById('lightbox');
  const lightboxImg = document.getElementById('lightbox-img');

  function renderTabs() {
    tabsEl.innerHTML = '';
    for (const s of SCREENS) {
      const btn = document.createElement('button');
      btn.type = 'button';
      btn.className = 'tab-btn' + (s.id === activeId ? ' active' : '');
      btn.textContent = lang === 'fr' ? s.fr : s.en;
      btn.addEventListener('click', () => selectScreen(s.id));
      tabsEl.appendChild(btn);
    }
  }

  function selectScreen(id) {
    const s = SCREENS.find(x => x.id === id) || SCREENS[0];
    activeId = s.id;
    imgEl.style.opacity = '0.35';
    const src = `${RAW}/${s.file}`;
    imgEl.onload = () => { imgEl.style.opacity = '1'; };
    imgEl.src = src;
    imgEl.alt = lang === 'fr' ? s.fr : s.en;
    titleEl.textContent = lang === 'fr' ? s.fr : s.en;
    descEl.textContent = lang === 'fr' ? s.descFr : s.descEn;
    renderTabs();
  }

  function applyLang(next) {
    lang = next === 'fr' ? 'fr' : 'en';
    document.documentElement.lang = lang;
    const dict = I18N[lang];
    document.querySelectorAll('[data-i18n]').forEach(el => {
      const k = el.getAttribute('data-i18n');
      if (dict[k]) el.innerHTML = dict[k];
    });
    document.querySelectorAll('.lang-btn').forEach(b => {
      b.classList.toggle('active', b.dataset.lang === lang);
    });
    selectScreen(activeId);
  }

  document.querySelectorAll('.lang-btn').forEach(b => {
    b.addEventListener('click', () => applyLang(b.dataset.lang));
  });

  // Lightbox for UI screenshots
  document.querySelectorAll('.shot-card').forEach(card => {
    card.addEventListener('click', () => {
      const img = card.querySelector('img');
      if (!img) return;
      lightboxImg.src = img.src;
      lightboxImg.alt = img.alt;
      lightbox.classList.add('open');
    });
  });
  lightbox.addEventListener('click', () => lightbox.classList.remove('open'));
  document.addEventListener('keydown', e => { if (e.key === 'Escape') lightbox.classList.remove('open'); });

  // Hydrate latest release info dynamically from GitHub API
  function setReleaseInfo(ver, url, sizeText) {
    document.querySelectorAll('[data-dl-link]').forEach(a => { a.href = url; });
    document.querySelectorAll('[data-rel-ver]').forEach(el => { el.textContent = ver; });
    const sizeEl = document.getElementById('dl-size');
    if (sizeEl && sizeText) sizeEl.textContent = sizeText;
  }

  setReleaseInfo(FALLBACK_VER, FALLBACK_DL, '~690 KB');
  fetch(`https://api.github.com/repos/${REPO}/releases/latest`)
    .then(r => (r.ok ? r.json() : null))
    .then(rel => {
      if (!rel || !rel.tag_name) return;
      const exe = (rel.assets || []).find(a => a.name && a.name.toLowerCase().endsWith('.exe'));
      const url = exe ? exe.browser_download_url : rel.html_url;
      const size = exe ? `${Math.round(exe.size / 1024)} KB` : '';
      setReleaseInfo(rel.tag_name, url, size);
    })
    .catch(() => {});

  applyLang(lang);
})();
