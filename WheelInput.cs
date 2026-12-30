// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Runtime.InteropServices;

namespace TrofeoSimHub;

// Reads steering wheel / gamepad buttons directly via Windows winmm.dll (supports up to 32 buttons per device,
// e.g. MOZA KS / R9, Fanatec, Logitech, Thrustmaster — zero external dependencies).
sealed class WheelInput
{
    const int MaxDevices = 16;
    const uint JoyReturnButtons = 0x80;

    [StructLayout(LayoutKind.Sequential)]
    struct JOYINFOEX
    {
        public int dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos;
        public uint dwButtons;
        public int dwButtonNumber, dwPOV, dwReserved1, dwReserved2;
    }

    [DllImport("winmm.dll")]
    static extern int joyGetPosEx(int uJoyID, ref JOYINFOEX pji);

    bool wasPressed;
    double lastTrigger = -10;

    public static uint ReadButtons(int joyId)
    {
        if (joyId is < 0 or >= MaxDevices) return 0;
        var info = new JOYINFOEX { dwSize = Marshal.SizeOf<JOYINFOEX>(), dwFlags = (int)JoyReturnButtons };
        return joyGetPosEx(joyId, ref info) == 0 ? info.dwButtons : 0;
    }

    public static uint[] Snapshot()
    {
        var snap = new uint[MaxDevices];
        for (int i = 0; i < MaxDevices; i++) snap[i] = ReadButtons(i);
        return snap;
    }

    // Detects any newly pressed button compared to a baseline snapshot
    public static (int JoyId, int Button)? DetectPress(uint[] baseline)
    {
        for (int j = 0; j < MaxDevices; j++)
        {
            uint now = ReadButtons(j);
            uint newly = now & ~baseline[j];
            if (newly == 0) continue;
            for (int b = 0; b < 32; b++)
                if ((newly & (1u << b)) != 0) return (j, b + 1);
        }
        return null;
    }

    // Rising-edge detector with 300 ms debounce for cycling cockpit pages while driving
    public bool PollPressed(int joyId, int button1Based, double now)
    {
        if (joyId < 0 || button1Based is < 1 or > 32) { wasPressed = false; return false; }
        bool down = (ReadButtons(joyId) & (1u << (button1Based - 1))) != 0;
        bool edge = down && !wasPressed && now - lastTrigger >= .3;
        wasPressed = down;
        if (edge) lastTrigger = now;
        return edge;
    }
}
