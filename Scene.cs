// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

using System.Drawing.Imaging;
using System.Numerics;
using System.Runtime.InteropServices;
using SharpDX;
using SharpDX.D3DCompiler;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using Buffer = SharpDX.Direct3D11.Buffer;
using Device = SharpDX.Direct3D11.Device;

namespace TrofeoSimHub;

// A car to draw. Metres, our own car at 0
struct Body { public float X, Z, Yaw, Roll, Pitch, Brake, Steer; public Vector3 Paint, Lines; public bool Own; }
struct Threat { public float X, Z, Free; public bool Sided; }

// Where the picture is taken from: behind and above, looking down at our car
struct Camera
{
    public float X, Y, Z, Down, Zoom, Cx, Cy;
    public readonly Vector3 Up => new(0, (float)Math.Cos(Down), (float)Math.Sin(Down));
    public readonly Vector3 Ahead => new(0, -(float)Math.Sin(Down), (float)Math.Cos(Down));
    public readonly PointF? Seen(float x, float y, float z)
    {
        var r = new Vector3(x - X, y - Y, z - Z); float away = Vector3.Dot(r, Ahead);
        return away < .5f ? null : new(Cx + Zoom * r.X / away, Cy - Zoom * Vector3.Dot(r, Up) / away);
    }
}

// Draws the 3D view with Direct3D, away from any window, and hands it over as a bitmap.
// Prefers the graphics chip of the processor when there is one: the game keeps the big card for itself
sealed class Scene : IDisposable
{
    public const int W = 1920, H = 440;
    const int Hw = W / 2, Hh = H / 2;
    const Format Hdr = Format.R16G16B16A16_Float;

    [StructLayout(LayoutKind.Sequential)]
    unsafe struct Frame { public Vector4 Eye, Up, Fwd, Lens, Pane, Drive; public fixed float Alert[16]; public fixed float Cars[32]; }
    [StructLayout(LayoutKind.Sequential)]
    struct Obj { public Vector4 Place, Lean, PaintA, PaintB, Fade; }
    [StructLayout(LayoutKind.Sequential)]
    unsafe struct Halos { public fixed float At[192]; public fixed float Color[192]; }

    sealed class Target(Texture2D t, RenderTargetView v, ShaderResourceView? s) : IDisposable
    {
        public readonly Texture2D T = t; public readonly RenderTargetView V = v; public readonly ShaderResourceView? S = s;
        public void Dispose() { S?.Dispose(); V.Dispose(); T.Dispose(); }
    }
    sealed record Model(Buffer Points, Buffer Order, int Count);

    readonly List<IDisposable> all = [];
    readonly Device dev;
    readonly DeviceContext gpu;
    readonly VertexShader fullVs, groundVs, carVs, haloVs;
    readonly PixelShader groundPs, carPs, haloPs, brightPs, blurPs, lastPs;
    readonly InputLayout layout;
    readonly Buffer frameB, objB, haloB;
    readonly Target mirror, main, flat, last;
    readonly Target[] glow, glow2;
    readonly DepthStencilView mainZ, mirrorZ;
    readonly Texture2D read;
    readonly DepthStencilState zOn, zRead, zOff;
    readonly BlendState opaque, add;
    readonly RasterizerState both;
    readonly SamplerState soft;
    readonly Dictionary<bool, Model> models = [];
    public readonly string Card;

    T Keep<T>(T x) where T : IDisposable { all.Add(x); return x; }

    // the chip of the processor first, then any card, then Windows' own software drawing
    static Device Open(string prefer, out string name)
    {
        using var f = new Factory1();
        var list = f.Adapters1;
        try
        {
            foreach (var a in list.Where(a => (a.Description1.Flags & AdapterFlags.Software) == 0).OrderBy(a => prefer == "rapide" ? -(long)a.Description1.DedicatedVideoMemory : (long)a.Description1.DedicatedVideoMemory))
                try { var d = new Device(a, DeviceCreationFlags.BgraSupport, FeatureLevel.Level_11_0); name = a.Description1.Description.TrimEnd('\0'); return d; }
                catch (SharpDXException) { }
        }
        finally { foreach (var a in list) a.Dispose(); }
        name = "logiciel";
        return new Device(DriverType.Warp, DeviceCreationFlags.BgraSupport, FeatureLevel.Level_11_0);
    }

    public Scene(string prefer = "")
    {
        dev = Keep(Open(prefer, out Card)); gpu = dev.ImmediateContext;
        string code;
        using (var r = new StreamReader(typeof(Scene).Assembly.GetManifestResourceStream("Scene.hlsl")!)) code = r.ReadToEnd();
        var made = new Dictionary<string, byte[]>();
        Parallel.ForEach(new[] { "FullVS", "GroundVS", "CarVS", "HaloVS", "GroundPS", "CarPS", "HaloPS", "BrightPS", "BlurPS", "LastPS" }, n =>
        {
            using var b = ShaderBytecode.Compile(code, n, n.EndsWith("VS") ? "vs_5_0" : "ps_5_0", ShaderFlags.OptimizationLevel3);
            if (b.Bytecode is null) throw new InvalidOperationException(b.Message);
            lock (made) made[n] = b.Bytecode.Data;
        });
        VertexShader Vs(string n) => Keep(new VertexShader(dev, made[n]));
        PixelShader Ps(string n) => Keep(new PixelShader(dev, made[n]));
        fullVs = Vs("FullVS"); groundVs = Vs("GroundVS"); carVs = Vs("CarVS"); haloVs = Vs("HaloVS");
        groundPs = Ps("GroundPS"); carPs = Ps("CarPS"); haloPs = Ps("HaloPS"); brightPs = Ps("BrightPS"); blurPs = Ps("BlurPS"); lastPs = Ps("LastPS");
        layout = Keep(new InputLayout(dev, made["CarVS"], [new("POSITION", 0, Format.R32G32B32_Float, 0, 0), new("NORMAL", 0, Format.R32G32B32_Float, 12, 0), new("TEXCOORD", 0, Format.R32G32_Float, 24, 0)]));
        Buffer Const<T>() where T : struct => Keep(new Buffer(dev, (Utilities.SizeOf<T>() + 15) & ~15, ResourceUsage.Default, BindFlags.ConstantBuffer, 0, 0, 0));
        frameB = Const<Frame>(); objB = Const<Obj>(); haloB = Const<Halos>();

        Target To(int w, int h, Format f, int samples = 1)
        {
            var t = new Texture2D(dev, new() { Width = w, Height = h, MipLevels = 1, ArraySize = 1, Format = f, SampleDescription = new(samples, 0), BindFlags = BindFlags.RenderTarget | (samples > 1 ? 0 : BindFlags.ShaderResource) });
            return Keep(new Target(t, new RenderTargetView(dev, t), samples > 1 ? null : new ShaderResourceView(dev, t)));
        }
        DepthStencilView Depth(int w, int h, int samples)
        {
            using var t = new Texture2D(dev, new() { Width = w, Height = h, MipLevels = 1, ArraySize = 1, Format = Format.D32_Float, SampleDescription = new(samples, 0), BindFlags = BindFlags.DepthStencil });
            return Keep(new DepthStencilView(dev, t));
        }
        mirror = To(Hw, Hh, Hdr); mirrorZ = Depth(Hw, Hh, 1);
        main = To(W, H, Hdr, 4); mainZ = Depth(W, H, 4); flat = To(W, H, Hdr); last = To(W, H, Format.B8G8R8A8_UNorm);
        glow = [.. Enumerable.Range(1, 4).Select(i => To(W >> i, H >> i, Hdr))]; glow2 = [.. Enumerable.Range(1, 4).Select(i => To(W >> i, H >> i, Hdr))];
        read = Keep(new Texture2D(dev, new() { Width = W, Height = H, MipLevels = 1, ArraySize = 1, Format = Format.B8G8R8A8_UNorm, SampleDescription = new(1, 0), Usage = ResourceUsage.Staging, CpuAccessFlags = CpuAccessFlags.Read }));

        DepthStencilState Z(bool test, bool write) => Keep(new DepthStencilState(dev, new() { IsDepthEnabled = test, DepthWriteMask = write ? DepthWriteMask.All : DepthWriteMask.Zero, DepthComparison = Comparison.LessEqual }));
        zOn = Z(true, true); zRead = Z(true, false); zOff = Z(false, false);
        BlendState Mix(BlendOption to)
        {
            var d = new BlendStateDescription();
            d.RenderTarget[0] = new() { IsBlendEnabled = to != BlendOption.Zero, SourceBlend = BlendOption.One, DestinationBlend = to, BlendOperation = BlendOperation.Add, SourceAlphaBlend = BlendOption.One, DestinationAlphaBlend = to, AlphaBlendOperation = BlendOperation.Add, RenderTargetWriteMask = ColorWriteMaskFlags.All };
            return Keep(new BlendState(dev, d));
        }
        opaque = Mix(BlendOption.Zero); add = Mix(BlendOption.One);
        both = Keep(new RasterizerState(dev, new() { CullMode = CullMode.None, FillMode = FillMode.Solid, IsDepthClipEnabled = true, IsMultisampleEnabled = true }));
        soft = Keep(new SamplerState(dev, new() { Filter = Filter.MinMagMipLinear, AddressU = TextureAddressMode.Clamp, AddressV = TextureAddressMode.Clamp, AddressW = TextureAddressMode.Clamp, MaximumLod = float.MaxValue }));

        foreach (var fine in new[] { true, false })
        {
            var m = Models.Build(fine);
            models[fine] = new(Keep(Buffer.Create(dev, BindFlags.VertexBuffer, m.Points)), Keep(Buffer.Create(dev, BindFlags.IndexBuffer, m.Order)), m.Order.Length);
        }
    }

    readonly ShaderResourceView?[] none = new ShaderResourceView?[5];

    void Pass(PixelShader ps, Target to, int w, int h, params ShaderResourceView?[] from)
    {
        gpu.PixelShader.SetShaderResources(0, none);
        gpu.OutputMerger.SetTargets((DepthStencilView?)null, to.V);
        gpu.Rasterizer.SetViewport(0, 0, w, h);
        gpu.PixelShader.Set(ps);
        gpu.PixelShader.SetShaderResources(0, from!);
        gpu.Draw(3, 0);
    }

    public unsafe void Draw(Bitmap to, in Camera eye, List<Body> cars, List<Threat> threats, double seconds, double roll, double speed, float fadeRight = 1620)
    {
        var f = new Frame
        {
            Eye = new(eye.X, eye.Y, eye.Z, 1), Up = new(eye.Up, 0), Fwd = new(eye.Ahead, 0), Lens = new(eye.Cx, eye.Cy, eye.Zoom, 0),
            Pane = new(W, H, (float)(seconds % 1000), (float)(roll % 14400)), // a multiple of every spacing on the ground
            Drive = new((float)speed, 0, cars.Count > 0 ? cars[0].Brake : 0, Math.Min(8, cars.Count)),
        };
        for (int i = 0; i < 4; i++) { bool on = i < threats.Count; var t = on ? threats[i] : default; f.Alert[i * 4] = t.X; f.Alert[i * 4 + 1] = t.Z; f.Alert[i * 4 + 2] = on ? t.Free : 99; f.Alert[i * 4 + 3] = t.Sided ? 1 : 0; }
        for (int i = 0; i < Math.Min(8, cars.Count); i++) { var c = cars[i]; f.Cars[i * 4] = c.X; f.Cars[i * 4 + 1] = c.Z; f.Cars[i * 4 + 2] = c.Yaw; f.Cars[i * 4 + 3] = 1; }
        gpu.UpdateSubresource(ref f, frameB);

        gpu.InputAssembler.InputLayout = layout;
        gpu.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleList;
        foreach (var stage in new CommonShaderStage[] { gpu.VertexShader, gpu.PixelShader }) { stage.SetConstantBuffer(0, frameB); stage.SetConstantBuffer(1, objB); stage.SetConstantBuffer(2, haloB); }
        gpu.PixelShader.SetSampler(0, soft);
        gpu.PixelShader.SetShaderResources(0, none);
        gpu.Rasterizer.State = both;

        // the cars seen in the wet ground
        gpu.OutputMerger.SetTargets(mirrorZ, mirror.V);
        gpu.ClearRenderTargetView(mirror.V, default); gpu.ClearDepthStencilView(mirrorZ, DepthStencilClearFlags.Depth, 1, 0);
        gpu.Rasterizer.SetViewport(0, 0, Hw, Hh);
        gpu.OutputMerger.SetDepthStencilState(zOn); gpu.OutputMerger.SetBlendState(opaque);
        Cars(cars, eye, roll, true);

        gpu.OutputMerger.SetTargets(mainZ, main.V);
        gpu.ClearRenderTargetView(main.V, new(.0022f, .003f, .0045f, 1)); gpu.ClearDepthStencilView(mainZ, DepthStencilClearFlags.Depth, 1, 0);
        gpu.Rasterizer.SetViewport(0, 0, W, H);
        Cars(cars, eye, roll, false);
        gpu.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleStrip;
        gpu.VertexShader.Set(groundVs); gpu.PixelShader.Set(groundPs); gpu.PixelShader.SetShaderResource(0, mirror.S);
        gpu.Draw(4, 0);

        int n = Lights(cars, out var h);
        if (n > 0)
        {
            gpu.UpdateSubresource(ref h, haloB);
            gpu.OutputMerger.SetDepthStencilState(zRead); gpu.OutputMerger.SetBlendState(add);
            gpu.VertexShader.Set(haloVs); gpu.PixelShader.Set(haloPs);
            gpu.DrawInstanced(4, n, 0, 0);
        }
        gpu.ResolveSubresource(main.T, 0, flat.T, 0, Hdr);

        // the glow of what is bright, then the colours of the screen
        gpu.OutputMerger.SetDepthStencilState(zOff); gpu.OutputMerger.SetBlendState(opaque);
        gpu.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleList;
        gpu.VertexShader.Set(fullVs);
        Pass(brightPs, glow[0], W >> 1, H >> 1, flat.S);
        for (int i = 1; i < 4; i++)
        {
            int w = W >> i, hh = H >> i;
            f.Pane = new(w >> 1, hh >> 1, f.Pane.Z, f.Pane.W);
            f.Lens = new(1, 0, 0, 0); gpu.UpdateSubresource(ref f, frameB);
            Pass(blurPs, glow2[i], w >> 1, hh >> 1, glow[i - 1].S);
            f.Lens = new(0, 1, 0, 0); gpu.UpdateSubresource(ref f, frameB);
            Pass(blurPs, glow[i], w >> 1, hh >> 1, glow2[i].S);
        }
        f.Lens = new(fadeRight < 1500 ? 220 : 300, fadeRight < 1500 ? 450 : 600, fadeRight - 260, fadeRight);
        gpu.UpdateSubresource(ref f, frameB);
        Pass(lastPs, last, W, H, flat.S, glow[1].S, glow[2].S, glow[3].S);
        gpu.CopyResource(last.T, read);

        var from = gpu.MapSubresource(read, 0, MapMode.Read, SharpDX.Direct3D11.MapFlags.None);
        var bits = to.LockBits(new(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
        try { for (int y = 0; y < H; y++) Utilities.CopyMemory(bits.Scan0 + y * bits.Stride, from.DataPointer + y * from.RowPitch, W * 4); }
        finally { to.UnlockBits(bits); gpu.UnmapSubresource(read, 0); }
    }

    void Cars(List<Body> cars, in Camera eye, double roll, bool mirrored)
    {
        gpu.VertexShader.Set(carVs); gpu.PixelShader.Set(carPs);
        foreach (var c in cars)
        {
            if (Vector3.Dot(new Vector3(c.X, 0, c.Z + 3) - new Vector3(eye.X, eye.Y, eye.Z), eye.Ahead) < 1) continue;
            var m = models[!mirrored];
            var o = new Obj { Place = new(c.X, 0, c.Z, c.Yaw), Lean = new(c.Roll, c.Pitch, c.Brake, mirrored ? 1 : 0), PaintA = new(c.Paint, 0), PaintB = new(c.Lines, (float)(roll / .335 % (2 * Math.PI))), Fade = new(1, c.Own ? 1 : 0, c.Steer, 0) };
            gpu.UpdateSubresource(ref o, objB);
            gpu.InputAssembler.SetVertexBuffers(0, new VertexBufferBinding(m.Points, 32, 0));
            gpu.InputAssembler.SetIndexBuffer(m.Order, Format.R32_UInt, 0);
            gpu.DrawIndexed(m.Count, 0, 0);
        }
    }

    static unsafe int Lights(List<Body> cars, out Halos h)
    {
        h = default; int n = 0;
        foreach (var c in cars)
            foreach (var k in new[] { -1, 1 })
            {
                if (n > 45) return n;
                var (x, y, z) = Models.Rear;
                float s = (float)Math.Sin(c.Yaw), co = (float)Math.Cos(c.Yaw);
                h.At[n * 4] = c.X + k * x * co + z * s; h.At[n * 4 + 1] = y; h.At[n * 4 + 2] = c.Z + z * co - k * x * s - .03f; h.At[n * 4 + 3] = .55f + .5f * c.Brake;
                float b = .10f + 1.3f * c.Brake;
                h.Color[n * 4] = b; h.Color[n * 4 + 1] = b * .045f; h.Color[n * 4 + 2] = b * .03f; h.Color[n * 4 + 3] = .25f;
                n++;
                (x, y, z) = Models.Lamp;
                h.At[n * 4] = c.X + k * x * co + z * s; h.At[n * 4 + 1] = y + .04f; h.At[n * 4 + 2] = c.Z + z * co - k * x * s + .12f; h.At[n * 4 + 3] = .8f;
                h.Color[n * 4] = .34f; h.Color[n * 4 + 1] = .35f; h.Color[n * 4 + 2] = .37f; h.Color[n * 4 + 3] = .3f;
                n++;
            }
        return n;
    }

    public void Dispose() { gpu.ClearState(); gpu.Flush(); for (int i = all.Count - 1; i >= 0; i--) all[i].Dispose(); }
}
