// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace TrofeoSimHub;

// Every change is saved and shown at once: there is no "apply"
sealed class Settings : Form
{
    static readonly Color
        Back = Color.FromArgb(20, 23, 29),
        Side = Color.FromArgb(14, 17, 22),
        Field = Color.FromArgb(36, 41, 50),
        Over = Color.FromArgb(48, 55, 67),
        Border = Color.FromArgb(52, 60, 72),
        Divider = Color.FromArgb(36, 42, 52),
        Ink = Color.FromArgb(238, 242, 247),
        Dim = Color.FromArgb(144, 155, 170),
        Purple = Color.FromArgb(186, 120, 255),
        Blue = Color.FromArgb(62, 139, 255);

    readonly Config config;
    readonly Show show;
    readonly Board board = new();
    readonly Bitmap picture = new(1920, 440, PixelFormat.Format24bppRgb);
    readonly PictureBox preview = new() { SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Top, BackColor = Color.FromArgb(7, 9, 12) };
    readonly Panel_ body = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Back };
    readonly ListBox list = new() { Dock = DockStyle.Left, BorderStyle = BorderStyle.None, BackColor = Side, ForeColor = Ink, DrawMode = DrawMode.OwnerDrawFixed, IntegralHeight = false };
    readonly Label state = new() { Dock = DockStyle.Bottom, BackColor = Side, ForeColor = Dim, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false };
    readonly System.Windows.Forms.Timer tick = new() { Interval = 50 };
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    readonly Font boldFont;
    readonly Font sectionFont;
    readonly float k;
    System.Windows.Forms.Timer? wheelListen;
    int row, shift;

    sealed class Panel_ : System.Windows.Forms.Panel { public Panel_() => DoubleBuffered = true; }
    sealed record Choice(string Key, string Title) { public override string ToString() => Title; }

    public Settings(Config c, Show s)
    {
        config = c; show = s;
        k = DeviceDpi / 96f;
        Text = "Trofeo SimHub";
        Icon = Program.Logo();
        Font = new Font("Segoe UI", 10);
        boldFont = new Font("Segoe UI Semibold", 10);
        sectionFont = new Font("Segoe UI Semibold", 8.5f);
        BackColor = Back; ForeColor = Ink;
        ClientSize = new Size(P(1160), P(760));
        MinimumSize = new Size(P(920), P(620));
        StartPosition = FormStartPosition.CenterScreen;
        body.AutoScrollMargin = new Size(0, P(24));

        list.Width = P(248); list.ItemHeight = P(42);
        list.Items.Add(new Choice("", "Général"));
        list.Items.Add(new Choice("*", "Vues dynamiques"));
        foreach (var g in Game.All) list.Items.Add(new Choice(g.Key, g.Title));
        list.DrawItem += (_, e) =>
        {
            if (e.Index < 0) return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            using var bg = new SolidBrush(on ? Field : Side);
            e.Graphics.FillRectangle(bg, e.Bounds);

            // Subtle divider between global tabs ("Général", "Vues dynamiques") and game profiles
            if (e.Index == 2)
            {
                using var sep = new Pen(Divider, 1);
                e.Graphics.DrawLine(sep, e.Bounds.X + P(14), e.Bounds.Y, e.Bounds.Right - P(14), e.Bounds.Y);
            }

            var it = (Choice)list.Items[e.Index];
            var barColor = it.Key == "" ? Dim : it.Key == "*" ? Purple : Tint(config.Screens[it.Key].Accent);
            using var a = new SolidBrush(on ? barColor : Color.FromArgb(140, barColor));
            e.Graphics.FillRectangle(a, e.Bounds.X, e.Bounds.Y + P(8), P(on ? 4 : 3), e.Bounds.Height - P(16));

            TextRenderer.DrawText(
                e.Graphics, it.Title, on ? boldFont : Font,
                new Rectangle(e.Bounds.X + P(18), e.Bounds.Y, e.Bounds.Width - P(24), e.Bounds.Height),
                on ? Ink : Color.FromArgb(200, 208, 220),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        list.SelectedIndexChanged += (_, _) => Fill();

        state.Height = P(34);
        state.Padding = new Padding(P(16), 0, P(16), 0);
        Controls.Add(body); Controls.Add(preview); Controls.Add(list); Controls.Add(state);
        Resize += (_, _) => Shape();
        tick.Tick += (_, _) => Draw();
        VisibleChanged += (_, _) => tick.Enabled = Visible;
        FormClosing += (_, e) =>
        {
            StopWheelListen();
            show.Demo = "";
            // closing the window leaves the app beside the clock
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }
        };
        list.SelectedIndex = 0;
        Shape();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopWheelListen();
            tick.Stop(); tick.Dispose();
            board.Dispose();
            picture.Dispose();
            boldFont.Dispose();
            sectionFont.Dispose();
            Icon?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1;
        DwmSetWindowAttribute(Handle, 20, ref on, 4); // a dark title bar
    }
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr w, int what, ref int value, int size);

    int P(int v) => (int)Math.Round(v * k);
    string Key => ((Choice)list.SelectedItem).Key;
    static Color Tint(string s) { try { return ColorTranslator.FromHtml(s); } catch (Exception) { return Dim; } }
    static Color ContrastInk(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) > 135 ? Color.FromArgb(14, 17, 22) : Ink;

    void Shape() => preview.Height = Math.Max(1, (ClientSize.Width - list.Width) * 440 / 1920);

    public void Pick(string game) { for (int i = 0; i < list.Items.Count; i++) if (((Choice)list.Items[i]).Key == game) list.SelectedIndex = i; }

    // the window as it is on the screen, for the tests (never forces TopMost over Screen 1)
    public void Snap(string file)
    {
        Refresh();
        using var b = new Bitmap(Width, Height);
        DrawToBitmap(b, new Rectangle(0, 0, Width, Height));
        b.Save(file, ImageFormat.Png);
    }

    void StopWheelListen()
    {
        if (wheelListen is null) return;
        wheelListen.Stop();
        wheelListen.Dispose();
        wheelListen = null;
    }

    void Draw()
    {
        var ver = Program.Version;
        state.Text = (ver != "" ? $"Trofeo SimHub v{ver}  ·  " : "") + show.State;
        if (!preview.Visible || WindowState == FormWindowState.Minimized) return;
        double at = clock.Elapsed.TotalSeconds;
        var t = Telemetry.Demo(scene, at - from);
        var key = scene.Split(':')[0];
        var sc = config.Screens.TryGetValue(key, out var found) ? found : config.Screens["autre"];
        if (scene.EndsWith(":radar")) { sc = sc.Copy(); sc.DuelStyle = "spotter"; }
        director.Update(t, at, scene.EndsWith(":libre") ? Views.AllAlways : config.Views, 2);
        board.Draw(picture, t, "", at, sc, config, director);
        preview.Image = picture;
        preview.Invalidate();
    }

    string scene = "";
    double from;
    Director director = Director.ForDemo();

    void Scene(string s) { scene = s; from = clock.Elapsed.TotalSeconds; director = Director.ForDemo(); }

    void Save()
    {
        try { config.Save(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { state.Text = "Réglages non enregistrés : " + e.Message; }
    }

    void Fill()
    {
        StopWheelListen();
        body.SuspendLayout();
        foreach (Control c in body.Controls.Cast<Control>().ToArray()) c.Dispose();
        body.Controls.Clear();
        body.AutoScrollPosition = Point.Empty;
        row = P(18);
        shift = 0;
        show.Demo = "";
        preview.Visible = Key != "";
        if (Key != "") Scene(Key == "*" ? "iracing:duel" : Key);
        if (Key == "") General(); else if (Key == "*") Moments(); else Of(config.Screens[Key]);
        body.ResumeLayout();
        list.Invalidate();
    }

    void General()
    {
        Section("DÉMARRAGE & SIMHUB");
        Check("Démarrer avec Windows", Config.WithWindows, v => Config.WithWindows = v);
        Check("Prendre l'écran seulement quand un jeu tourne (TRCC garde l'écran le reste du temps)", config.OnlyInGame, v => config.OnlyInGame = v);
        Check("Rendre l'écran à TRCC ensuite, ou en quittant", config.GiveBack, v => config.GiveBack = v);
        Check("Lancer SimHub avec l'app", config.StartSimHub, v => config.StartSimHub = v);
        Check("Forcer la sélection du jeu dans SimHub à l'ouverture d'un jeu", config.AutoSwitchSimHub, v => config.AutoSwitchSimHub = v);

        Section("AFFICHAGE & LUMINOSITÉ");
        Check("Vitesses en mph", config.Mph, v => config.Mph = v);
        Number("Luminosité (%)", 20, 100, 0, 5, config.Light, v => config.Light = (int)v);
        Check("Mode nuit automatique : réduire la luminosité le soir (21h – 7h, max 45 %)", config.NightDim, v => config.NightDim = v);

        Section("CONTRÔLE AU VOLANT");
        // Steering wheel button binding for cycling cockpit pages (Normal -> Carte & Spotter -> Stratégie)
        int wRow = row;
        Name_("Bouton volant (pages)", 210);
        string BindText() => config.PageJoy >= 0 && config.PageButton > 0 ? $"Volant #{config.PageJoy + 1} · Bouton {config.PageButton}" : "Assigner un bouton…";
        row = wRow; shift = P(216);
        Button bindBtn = null!;
        bindBtn = Act(BindText(), () =>
        {
            if (wheelListen is not null)
            {
                StopWheelListen();
                bindBtn.Text = BindText(); bindBtn.BackColor = Field; bindBtn.ForeColor = Ink;
                return;
            }
            var baseline = WheelInput.Snapshot();
            var startAt = DateTime.UtcNow;
            bindBtn.Text = "Appuie sur le volant…";
            bindBtn.BackColor = Blue;
            bindBtn.ForeColor = ContrastInk(Blue);
            wheelListen = new System.Windows.Forms.Timer { Interval = 50 };
            wheelListen.Tick += (_, _) =>
            {
                if (IsDisposed || bindBtn.IsDisposed) { StopWheelListen(); return; }
                if (WheelInput.DetectPress(baseline) is { } hit)
                {
                    config.PageJoy = hit.JoyId; config.PageButton = hit.Button; Save();
                    StopWheelListen();
                    bindBtn.Text = BindText(); bindBtn.BackColor = Field; bindBtn.ForeColor = Ink;
                }
                else if ((DateTime.UtcNow - startAt).TotalSeconds >= 6)
                {
                    StopWheelListen();
                    bindBtn.Text = BindText(); bindBtn.BackColor = Field; bindBtn.ForeColor = Ink;
                }
            };
            wheelListen.Start();
        });
        bindBtn.Width = P(234); bindBtn.Height = P(32);
        row = wRow; shift = P(460);
        var clearBtn = Act("Effacer", () =>
        {
            StopWheelListen();
            config.PageJoy = -1; config.PageButton = -1; Save();
            bindBtn.Text = BindText(); bindBtn.BackColor = Field; bindBtn.ForeColor = Ink;
        });
        clearBtn.Width = P(92); clearBtn.Height = P(32);
        shift = 0; row = wRow + P(46);

        row += P(4);
        Note("SimHub doit être lancé et reconnaître ton jeu : l'écran s'adapte automatiquement au jeu actif.\n"
            + "Bouton volant : alterne en piste entre Tableau de bord, Carte & Spotter, et Stratégie.\n"
            + "Un seul programme peut piloter l'écran USB : ferme tout autre logiciel de gestion d'écran (ex. TRCC) quand tu roules.");
    }

    void Moments()
    {
        var v = config.Views;
        Button? on = null;
        string onLabel = "";
        void Toggle(Button b, string label, string demo, Color activeColor)
        {
            bool stop = on == b;
            if (on is not null) { on.Text = onLabel; on.BackColor = Field; on.ForeColor = Ink; }
            on = stop ? null : b;
            onLabel = stop ? "" : label;
            if (!stop) { b.Text = "Arrêter"; b.BackColor = activeColor; b.ForeColor = ContrastInk(activeColor); }
            show.Demo = stop ? "" : demo;
            Scene(stop ? "iracing:duel" : demo);
        }
        void One(string title, bool now, Action<bool> set, string demo)
        {
            int top = row;
            Check(title, now, set);
            row = top - P(4); shift = P(610);
            Button b = null!;
            b = Act("Voir", () => Toggle(b, "Voir", demo, Purple));
            b.Width = P(104); b.Height = P(30);
            shift = 0; row = top + P(36);
        }

        Section("PROXIMITÉ & DÉPASSEMENT");
        Check("Alerte proximité : Spotter & Radar sur iRacing, Vue 3D ou Radar 2D sur les autres jeux", v.Duel, x => v.Duel = x);
        Check("La garder tout le temps en piste, même sans voiture proche", v.Always, x => v.Always = x);
        Number("Distance de déclenchement (m)", 8, 50, 0, 1, v.DuelMeters, x => v.DuelMeters = (int)x);

        // Quick proximity visual test buttons
        (string Label, string Demo)[] duelTests =
        [
            ("Spotter devant (iRacing)", "iracing:devant"),
            ("Spotter côté (iRacing)", "iracing:duel"),
            ("Radar 2D (ACC)", "acc:radar"),
            ("Vue 3D (ACC)", "acc:duel"),
        ];
        int btnRow = row + P(2);
        for (int i = 0; i < duelTests.Length; i++)
        {
            var (label, demo) = duelTests[i];
            row = btnRow; shift = P(i * 180);
            Button b = null!;
            b = Act(label, () => Toggle(b, label, demo, Blue));
            b.Width = P(170); b.Height = P(32);
        }
        shift = 0; row = btnRow + P(46);

        Section("ALERTES & ÉVÉNEMENTS EN PISTE");
        One("Départ sur la grille : régime optimal, embrayage et pédales", v.Launch, x => v.Launch = x, "iracing:depart");
        One("Incidents & Slow-Down (iRacing / LMU)", v.Incident, x => v.Incident = x, "iracing:incident");
        One("Drapeaux jaune / bleu en halo sur les bords de l'écran", v.Flags, x => v.Flags = x, "iracing:drapeau");
        One("Flash ABS / Antipatinage autour des pédales", v.AidsFlash, x => v.AidsFlash = x, "acc:aides");
        One("Stands : limiteur, ravitaillement, durée, carburant, pneus et freins", v.Pit, x => v.Pit = x, "acc:stands");
        One("Tour bouclé, meilleur tour et arrivée", v.Lap, x => v.Lap = x, "iracing:tour");
        One("Place gagnée ou perdue", v.Place, x => v.Place = x, "lmu:place");
        One("Réglage changé au volant : TC, ABS, cartographie, freins", v.Setting, x => v.Setting = x, "acc:reglage");
        One("Carburant bas", v.Fuel, x => v.Fuel = x, "evo:essence");
        One("Hors course : départ arrêté (0-100, 0-200, 400 m) et chocs", v.Sprint, x => v.Sprint = x, "beamng:sprint");
    }

    void Of(Screen s)
    {
        Section("DISPOSITION & SEUILS");
        int top = row;
        string[] places = ["Colonne 1 (gauche)", "Colonne 2", "Colonne 3", "Colonne 4 (droite)"];
        for (int i = 0; i < 4; i++) { int at = i; Combo(places[i], Game.Blocks, s.Blocks[i], v => s.Blocks[at] = v); }
        Combo("Au centre", Game.Centers, s.Center, v => s.Center = v);
        Combo("Barre de régime", Game.Bars, s.Bar, v => s.Bar = v);
        Combo("Alerte proximité", Game.DuelStyles, s.DuelStyle, v => s.DuelStyle = v);
        int end = row;

        // Second column: accent colour + thresholds
        row = top; shift = P(430);
        var tint = Tint(s.Accent);
        var color = Act("Couleur d'accent…", () => { });
        color.BackColor = tint; color.ForeColor = ContrastInk(tint);
        color.FlatAppearance.MouseOverBackColor = tint;
        color.Click += (_, _) =>
        {
            using var d = new ColorDialog { Color = Tint(s.Accent), FullOpen = true };
            if (d.ShowDialog(this) != DialogResult.OK) return;
            s.Accent = $"#{d.Color.R:X2}{d.Color.G:X2}{d.Color.B:X2}";
            color.BackColor = d.Color; color.ForeColor = ContrastInk(d.Color);
            color.FlatAppearance.MouseOverBackColor = d.Color;
            list.Invalidate(); Save();
        };
        Number("Pneus froids sous (°C)", 0, 200, 0, 5, s.TyreCold, v => s.TyreCold = (int)v);
        Number("Pneus chauds dès (°C)", 0, 200, 0, 5, s.TyreHot, v => s.TyreHot = (int)v);
        Number("Pression mini (psi, 0 = sans)", 0, 60, 1, .1, s.PressureLow, v => s.PressureLow = v);
        Number("Pression maxi (psi, 0 = sans)", 0, 60, 1, .1, s.PressureHigh, v => s.PressureHigh = v);
        Number("Alerte carburant (tours)", 0, 20, 1, .5, s.FuelLaps, v => s.FuelLaps = v);
        shift = 0;
        row = Math.Max(row, end) + P(4);

        // Visual test buttons (updates both live preview and Trofeo USB screen)
        Section("TESTER LES VISUELS (APERÇU + ÉCRAN TROFEO)");
        (string Label, string Demo)[] tests = Key == "beamng"
            ? [("Tableau de bord", Key), ("Départ arrêté", Key + ":sprint"), ("Approche devant", Key + ":devant"), ("Approche derrière", Key + ":duel")]
            : [("Tableau de bord + Carte", Key), ("Approche devant", Key + ":devant"), ("Approche côté", Key + ":duel"), ("Départ grille", Key + ":depart"), ("Stands", Key + ":stands"), (Key == "iracing" ? "Incident" : "Meilleur tour", Key == "iracing" ? Key + ":incident" : Key + ":tour")];

        Button? activeBtn = null;
        string activeLabel = "";
        int gridTop = row;
        for (int i = 0; i < tests.Length; i++)
        {
            var (label, demo) = tests[i];
            int colIdx = i % 3, rowIdx = i / 3;
            row = gridTop + P(rowIdx * 42);
            shift = P(colIdx * 212);
            Button b = null!;
            b = Act(label, () =>
            {
                bool stop = activeBtn == b;
                if (activeBtn is not null) { activeBtn.Text = activeLabel; activeBtn.BackColor = Field; activeBtn.ForeColor = Ink; }
                activeBtn = stop ? null : b;
                activeLabel = stop ? "" : label;
                if (!stop)
                {
                    var ac = Tint(s.Accent);
                    b.Text = "Arrêter · " + label; b.BackColor = ac; b.ForeColor = ContrastInk(ac);
                }
                show.Demo = stop ? "" : demo;
                Scene(stop ? Key : demo);
            });
            b.Width = P(202); b.Height = P(34);
        }
        shift = 0;
        int actRow = gridTop + P(((tests.Length + 2) / 3) * 42 + 12);
        row = actRow;
        var resetBtn = Act("Remettre d'origine", () =>
        {
            if (MessageBox.Show(this, "Remettre l'écran de ce jeu comme à l'origine ?", Text, MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            config.Screens[Key] = Game.All.First(g => g.Key == Key).Default.Copy();
            Save(); Fill();
        });
        resetBtn.Width = P(202);
        row = actRow; shift = P(212);
        var copyAll = Act("Copier vers les jeux circuit", () =>
        {
            if (MessageBox.Show(this, "Copier les 4 colonnes, le centre, la barre et le mode proximité de cet écran vers tous les jeux circuit (iRacing, ACC, AC, EVO, LMU, F1) ?", Text, MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            foreach (var k in new[] { "iracing", "acc", "ac", "evo", "lmu", "f1" })
            {
                if (k == Key || !config.Screens.TryGetValue(k, out var target)) continue;
                target.Blocks = (string[])s.Blocks.Clone();
                target.Center = s.Center;
                target.Bar = s.Bar;
                if (k != "iracing" || s.DuelStyle != "3d") target.DuelStyle = s.DuelStyle;
            }
            Save();
            state.Text = "Disposition copiée vers tous les jeux circuit";
        });
        copyAll.Width = P(240);
        shift = 0; row = actRow + P(46);
    }

    void Section(string title)
    {
        if (row > P(24)) row += P(10);
        body.Controls.Add(new Label
        {
            Text = title, Font = sectionFont, ForeColor = Dim, UseMnemonic = false,
            Left = P(24), Top = row, AutoSize = true,
        });
        body.Controls.Add(new System.Windows.Forms.Panel
        {
            BackColor = Divider, Left = P(24), Top = row + P(22), Width = P(760), Height = 1,
        });
        row += P(32);
    }

    void Name_(string s, int wide) => body.Controls.Add(new Label
    {
        Text = s, ForeColor = Dim, UseMnemonic = false,
        Left = P(24) + shift, Top = row + P(5), Width = P(wide), Height = P(24), AutoEllipsis = true,
    });

    void Combo(string label, (string Key, string Title)[] all, string now, Action<string> set)
    {
        Name_(label, 152);
        var c = new DarkCombo { Left = P(182) + shift, Top = row, Width = P(224), AccessibleName = label };
        foreach (var (key, title) in all) c.Items.Add(new Choice(key, title));
        c.SelectedIndex = Math.Max(0, Array.FindIndex(all, a => a.Key == now));
        c.SelectedIndexChanged += (_, _) => { set(((Choice)c.SelectedItem).Key); Save(); };
        // the wheel scrolls the page, it does not change a choice by accident
        c.MouseWheel += (_, e) => ((HandledMouseEventArgs)e).Handled = true;
        body.Controls.Add(c);
        row += P(38);
    }

    void Number(string label, double min, double max, int digits, double step, double now, Action<double> set)
    {
        Name_(label, 224);
        var n = new NumericUpDown
        {
            Minimum = (decimal)min, Maximum = (decimal)max, DecimalPlaces = digits, Increment = (decimal)step,
            BackColor = Field, ForeColor = Ink, BorderStyle = BorderStyle.FixedSingle,
            Left = P(254) + shift, Top = row + P(2), Width = P(92), AccessibleName = label,
        };
        n.Value = (decimal)Math.Min(max, Math.Max(min, now));
        n.ValueChanged += (_, _) => { set((double)n.Value); Save(); };
        body.Controls.Add(n);
        row += P(38);
    }

    void Check(string label, bool now, Action<bool> set)
    {
        var c = new CheckBox { Text = label, Checked = now, ForeColor = Ink, UseMnemonic = false, Left = P(24), Top = row, AutoSize = true };
        c.CheckedChanged += (_, _) => { set(c.Checked); Save(); };
        body.Controls.Add(c);
        row += P(34);
    }

    Button Act(string label, Action act)
    {
        var b = new Button
        {
            Text = label, FlatStyle = FlatStyle.Flat, BackColor = Field, ForeColor = Ink, UseMnemonic = false,
            Cursor = Cursors.Hand, Left = P(24) + shift, Top = row, Width = P(184), Height = P(34),
        };
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = Border;
        b.FlatAppearance.MouseOverBackColor = Over;
        b.Click += (_, _) => act();
        body.Controls.Add(b);
        row += P(42);
        return b;
    }

    void Note(string text)
    {
        body.Controls.Add(new Label
        {
            Text = text, ForeColor = Dim, UseMnemonic = false,
            Left = P(24), Top = row, AutoSize = true, MaximumSize = new Size(P(760), 0),
        });
        row += P(96);
    }
}
