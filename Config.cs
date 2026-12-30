// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Win32;

namespace TrofeoSimHub;

sealed class Config
{
    public bool OnlyInGame { get; set; }
    public bool GiveBack { get; set; } = true;
    public bool StartSimHub { get; set; }
    public bool AutoSwitchSimHub { get; set; } = true;
    public bool Mph { get; set; }
    public string Language { get; set; } = "auto";
    public int Light { get; set; } = 100;
    public bool NightDim { get; set; }
    // Steering wheel button (winmm joyId + 1-based button index) to cycle cockpit pages; -1 = disabled
    public int PageJoy { get; set; } = -1;
    public int PageButton { get; set; } = -1;
    public Views Views { get; set; } = new();
    // by game, which way SimHub's sideways axis goes: learnt while driving
    public Dictionary<string, int> Sides { get; set; } = [];
    public Dictionary<string, Screen> Screens { get; set; } = [];

    static readonly JsonSerializerOptions Style = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static string file = "";

    public static Config Load(string path)
    {
        file = path;
        Config c = new();
        if (File.Exists(path))
            try { c = JsonSerializer.Deserialize<Config>(File.ReadAllText(path)) ?? c; }
            // an unreadable file is put aside, not lost
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { try { File.Copy(path, path + ".illisible", true); } catch (IOException) { } }
        c.Screens ??= [];
        c.Views ??= new();
        c.Views.DuelMeters = Math.Min(50, Math.Max(8, c.Views.DuelMeters));
        c.Sides ??= [];
        c.Light = Math.Min(100, Math.Max(20, c.Light));
        I18n.Set(c.Language);
        c.Language = I18n.Configured;
        foreach (var g in Game.All)
        {
            if (!c.Screens.TryGetValue(g.Key, out var s) || s is null) { c.Screens[g.Key] = g.Default.Copy(); continue; }
            var b = g.Default.Copy().Blocks;
            for (int i = 0; i < 4 && i < (s.Blocks?.Length ?? 0); i++) if (Game.Blocks.Any(k => k.Key == s.Blocks![i])) b[i] = s.Blocks![i];
            s.Blocks = b;
            if (!Game.Centers.Any(x => x.Key == s.Center)) s.Center = g.Default.Center;
            if (!Game.Bars.Any(x => x.Key == s.Bar)) s.Bar = g.Default.Bar;
            if (!Game.DuelStyles.Any(d => d.Key == s.DuelStyle)) s.DuelStyle = g.Default.DuelStyle;
        }
        return c;
    }

    readonly object writing = new();
    // from the window and from the panel's thread
    public void Save() { lock (writing) Write(); }

    void Write()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        // written beside then swapped: a power cut leaves the old one
        string all;
        lock (Sides) all = JsonSerializer.Serialize(this, Style);
        File.WriteAllText(file + ".tmp", all);
        if (File.Exists(file)) File.Replace(file + ".tmp", file, null); else File.Move(file + ".tmp", file);
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "TrofeoSimHub";
    public static bool WithWindows
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(RunName) is not null; }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) k.SetValue(RunName, $"\"{Application.ExecutablePath}\" --fond"); else k.DeleteValue(RunName, false);
        }
    }
}
