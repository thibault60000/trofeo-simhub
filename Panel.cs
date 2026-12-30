// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace TrofeoSimHub;

// The Trofeo Vision over WinUSB. It is no monitor: it shows the JPEG pictures it is sent, and goes back to its logo
// 2 to 3 seconds after the last one. Protocol facts from thermalright-trcc-linux (Lexonight1).
sealed class Panel : IDisposable
{
    const int Chunk = 512, Head = 16, Part = Chunk - Head, MaxWrite = 4096;
    public const int MaxJpeg = 450_000; // a bigger picture is ignored by the panel

    readonly SafeFileHandle file;
    readonly IntPtr usb;
    readonly bool ly; // 5408, else 5409: two versions of one protocol
    byte pipeOut, pipeIn;

    public int Width { get; private set; }
    public int Height { get; private set; }
    public bool Turned { get; private set; }

    public static Panel? Open(out string why)
    {
        why = "écran non branché";
        foreach (var (path, ly) in Paths())
        {
            var f = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000080, IntPtr.Zero);
            if (f.IsInvalid)
            {
                var code = Marshal.GetLastWin32Error();
                f.Dispose();
                // 2, 3: a panel seen before on another port
                if (code is not (2 or 3)) why = "écran occupé par une autre app";
                continue;
            }
            if (!WinUsb_Initialize(f, out var h))
            {
                f.Dispose();
                why = "écran occupé par une autre app";
                continue;
            }
            var p = new Panel(f, h, ly);
            try { p.Greet(); return p; }
            catch (Exception e) { p.Dispose(); why = e.Message; }
        }
        return null;
    }

    static IEnumerable<(string, bool)> Paths()
    {
        foreach (var pid in new[] { "5408", "5409" })
        {
            var id = $"VID_0416&PID_{pid}";
            using var root = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Enum\USB\{id}");
            foreach (var serial in root?.GetSubKeyNames() ?? [])
            {
                using var k = root!.OpenSubKey($@"{serial}\Device Parameters");
                var guids = k?.GetValue("DeviceInterfaceGUIDs") as string[] ?? [];
                foreach (var g in guids) yield return ($@"\\?\usb#{id}#{serial}#{g}", pid == "5408");
            }
        }
    }

    Panel(SafeFileHandle f, IntPtr h, bool ly) { file = f; usb = h; this.ly = ly; }

    void Greet()
    {
        for (byte i = 0; WinUsb_QueryPipe(usb, 0, i, out var info); i++)
        {
            if (info.Id >= 0x80) { if (pipeIn == 0) pipeIn = info.Id; }
            else if (pipeOut == 0) pipeOut = info.Id;
        }
        if (pipeIn == 0 || pipeOut == 0) throw new IOException("écran non reconnu");

        // a reply left by the program before us
        Timeout(pipeIn, 60);
        try { Read(); } catch (Win32Exception) { }
        Timeout(pipeIn, 2000);
        Timeout(pipeOut, 2000);

        var hello = new byte[ly ? 2048 : Chunk];
        hello[0] = 2; hello[1] = 0xff; hello[8] = 1;
        Write(hello, hello.Length);
        var r = Read();
        if (r.Length < 23 || r[0] != 3 || r[1] != 0xff || r[8] != 1) throw new IOException("réponse inattendue de l'écran");
        int kind = ly ? 64 + (r[20] <= 3 ? 1 : r[20]) : 49 + r[20];
        int sub = ly ? r[22] + 1 : r[22];
        (Width, Height) = kind switch
        {
            65 or 66 => (1920, 462),
            68 => (1280, 480),
            69 => (1920, 440),
            _ => throw new IOException($"modèle inconnu ({kind}/{sub})"),
        };
        Turned = kind != 68 && sub is not (2 or 3 or 4);
    }

    byte[] blocks = [];

    public void Show(ReadOnlySpan<byte> jpeg)
    {
        int count = jpeg.Length / Part + 1;
        int size = (ly ? (count + 3) / 4 * 4 : count) * Chunk;
        if (blocks.Length < size) blocks = new byte[size];
        Array.Clear(blocks, 0, size);
        for (int i = 0; i < count; i++)
        {
            var b = blocks.AsSpan(i * Chunk, Chunk);
            var part = jpeg.Slice(i * Part, Math.Min(Part, jpeg.Length - i * Part));
            b[0] = 1; b[1] = 0xff;
            BinaryPrimitives.WriteInt32LittleEndian(b.Slice(2), jpeg.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(b.Slice(6), (ushort)part.Length);
            b[8] = (byte)(ly ? 1 : 2);
            BinaryPrimitives.WriteUInt16LittleEndian(b.Slice(9), (ushort)count);
            BinaryPrimitives.WriteUInt16LittleEndian(b.Slice(11), (ushort)i);
            part.CopyTo(b.Slice(Head));
        }
        Write(blocks, size);
        Read(); // its acknowledgement
    }

    void Write(byte[] data, int size)
    {
        var pin = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            for (int at = 0; at < size; at += MaxWrite)
                if (!WinUsb_WritePipe(usb, pipeOut, pin.AddrOfPinnedObject() + at, (uint)Math.Min(MaxWrite, size - at), out _, IntPtr.Zero))
                    throw new Win32Exception();
        }
        finally { pin.Free(); }
    }

    byte[] Read()
    {
        var b = new byte[Chunk];
        if (!WinUsb_ReadPipe(usb, pipeIn, b, Chunk, out var n, IntPtr.Zero)) throw new Win32Exception();
        Array.Resize(ref b, (int)n);
        return b;
    }

    void Timeout(byte pipe, uint ms) => WinUsb_SetPipePolicy(usb, pipe, 3, 4, ref ms);

    public void Dispose() { WinUsb_Free(usb); file.Dispose(); }

    [StructLayout(LayoutKind.Sequential)]
    struct PipeInfo { public int Type; public byte Id; public ushort MaxPacket; public byte Interval; }

    [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint how, uint flags, IntPtr template);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_Initialize(SafeFileHandle f, out IntPtr h);
    [DllImport("winusb")] static extern bool WinUsb_Free(IntPtr h);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_QueryPipe(IntPtr h, byte alt, byte i, out PipeInfo info);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_SetPipePolicy(IntPtr h, byte pipe, uint policy, uint len, ref uint value);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_WritePipe(IntPtr h, byte pipe, IntPtr data, uint len, out uint n, IntPtr o);
    [DllImport("winusb", SetLastError = true)] static extern bool WinUsb_ReadPipe(IntPtr h, byte pipe, byte[] data, uint len, out uint n, IntPtr o);
}
