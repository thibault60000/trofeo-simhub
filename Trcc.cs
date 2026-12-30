// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.ComponentModel;
using System.Diagnostics;

namespace TrofeoSimHub;

// Thermalright's own program holds the panel, and runs as administrator from a scheduled task
static class Trcc
{
    const string Task = "TRCCAppStartup";
    static readonly string[] Names = ["TRCC", "USBLCD", "USBLCDNEW"];

    public static bool Running => Names.Any(n => { var all = Process.GetProcessesByName(n); foreach (var p in all) p.Dispose(); return all.Length > 0; });

    // true once it is closed. Windows asks for permission only if "ask" and the gentle way is not enough
    public static bool Close(bool ask)
    {
        if (!Running) return true;
        Run("schtasks.exe", $"/end /tn {Task}", false);
        if (Gone(2000)) return true;
        if (!ask) return false;
        Run("taskkill.exe", "/f " + string.Join(" ", Names.Select(n => $"/im {n}.exe")), true);
        return Gone(3000);
    }

    public static void Start() { if (!Running) Run("schtasks.exe", $"/run /tn {Task}", false); }

    static bool Gone(int ms)
    {
        for (var w = Stopwatch.StartNew(); w.ElapsedMilliseconds < ms; Thread.Sleep(100))
            if (!Running) return true;
        return !Running;
    }

    static void Run(string exe, string args, bool admin)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, exe), args)
            {
                UseShellExecute = admin, Verb = admin ? "runas" : "", CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
            });
            p?.WaitForExit(15000);
        }
        catch (Win32Exception) { } // permission refused
    }
}
