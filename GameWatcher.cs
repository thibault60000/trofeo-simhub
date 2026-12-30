// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Diagnostics;

namespace TrofeoSimHub;

// Watches running game processes and forces SimHub to select the matching game profile
// using SimHub's built-in CLI command: SimHubWPF.exe -switchgame <GameCode>
sealed class GameWatcher
{
    // Ordered with actual game executables first, then launchers (so an open iRacingUI never overrides ACC/LMU/etc.)
    static readonly (string ProcessName, string SimHubCode, bool IsLauncher)[] Rules =
    [
        ("iRacingSim64DX11", "IRacing", false),
        ("AC2-Win64-Shipping", "AssettoCorsaCompetizione", false),
        ("AssettoCorsaEVO", "AssettoCorsaEVO", false),
        ("Le Mans Ultimate", "LMU", false),
        ("BeamNG.drive.x64", "BeamNgDrive", false),
        ("BeamNG.drive", "BeamNgDrive", false),
        ("acs", "AssettoCorsa", false),
        ("AssettoCorsaRally", "AssettoCorsaRally", false),
        ("ACR-Win64-Shipping", "AssettoCorsaRally", false),
        ("F1_25", "F12025", false),
        ("F1_24", "F12024", false),
        ("F1_23", "F12023", false),
        ("WRC", "EAWRC", false),
        ("dirtrally2", "CodemastersDirtRally2", false),
        ("iRacingUI", "IRacing", true),
        ("acc", "AssettoCorsaCompetizione", true),
    ];

    readonly Config config;
    readonly Reader reader;
    readonly Thread thread;
    volatile bool stop;

    string? lastDetected;
    string lastSwitched = "";
    DateTime lastSwitchAt = DateTime.MinValue;

    public GameWatcher(Config config, Reader reader)
    {
        this.config = config;
        this.reader = reader;
        thread = new Thread(Loop) { IsBackground = true, Name = "game-watcher" };
        thread.Start();
    }

    public void Stop() { stop = true; if (thread.IsAlive) thread.Join(3000); }

    void Loop()
    {
        while (!stop)
        {
            try
            {
                if (config.AutoSwitchSimHub) Tick();
            }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or IOException) { }
            for (int i = 0; i < 20 && !stop; i++) Thread.Sleep(100);
        }
    }

    void Tick()
    {
        var detected = DetectRunningGame();
        if (detected is null)
        {
            lastDetected = null;
            return;
        }

        bool justOpened = !string.Equals(detected, lastDetected, StringComparison.OrdinalIgnoreCase);
        lastDetected = detected;

        string currentSimHub = reader.Game;
        bool alreadySelected = reader.Online && string.Equals(currentSimHub, detected, StringComparison.OrdinalIgnoreCase);
        if (alreadySelected) return;

        // Avoid spamming SimHub while it is in the middle of switching or starting
        bool cooledDown = (DateTime.UtcNow - lastSwitchAt).TotalSeconds >= 12 || !string.Equals(lastSwitched, detected, StringComparison.OrdinalIgnoreCase);
        if (!justOpened && !cooledDown) return;

        bool simHubRunning = IsSimHubRunning(out string? exePath);
        if (!simHubRunning && !config.StartSimHub) return;

        exePath ??= FindSimHubExe();
        if (exePath is null) return;

        try
        {
            Process.Start(new ProcessStartInfo(exePath, $"-switchgame {detected}")
            {
                WorkingDirectory = Path.GetDirectoryName(exePath)!,
                UseShellExecute = false,
                CreateNoWindow = true,
            })?.Dispose();
            lastSwitched = detected;
            lastSwitchAt = DateTime.UtcNow;
        }
        catch (System.ComponentModel.Win32Exception) { }
    }

    public static string? DetectRunningGame()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var procs = Process.GetProcesses();
        try
        {
            foreach (var p in procs)
                try { names.Add(p.ProcessName); } catch (Exception) { }
        }
        finally
        {
            foreach (var p in procs) p.Dispose();
        }

        // Actual game executables take priority over launchers
        foreach (var (proc, code, launcher) in Rules)
            if (!launcher && names.Contains(proc)) return code;
        foreach (var (proc, code, launcher) in Rules)
            if (launcher && names.Contains(proc)) return code;
        return null;
    }

    static bool IsSimHubRunning(out string? exePath)
    {
        exePath = null;
        var procs = Process.GetProcessesByName("SimHubWPF");
        try
        {
            if (procs.Length == 0) return false;
            try { exePath = procs[0].MainModule?.FileName; } catch (Exception) { }
            return true;
        }
        finally
        {
            foreach (var p in procs) p.Dispose();
        }
    }

    public static string? FindSimHubExe()
    {
        foreach (var root in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        })
        {
            var exe = Path.Combine(root, "SimHub", "SimHubWPF.exe");
            if (File.Exists(exe)) return exe;
        }
        return null;
    }
}
