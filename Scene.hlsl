// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 thibault60000 - Trofeo SimHub

// The 3D view: our car on a dark damp track, the others where they are. Same axes as Models.cs
cbuffer Frame : register(b0)
{
    float4 Eye;      // xyz
    float4 Up;       // the axes of the camera; its right is always X
    float4 Fwd;
    float4 Lens;     // centre x, centre y, zoom, 0: pixels
    float4 Pane;     // width, height, seconds, metres driven
    float4 Drive;    // metres a second, 0, brake, number of cars
    float4 Alert[4];  // the nearest ones: direction x, z from our side, free metres, 1 when its side is known
    float4 Cars[8];  // x, z, yaw, length of the headlights
};
cbuffer Obj : register(b1)
{
    float4 Place;    // x, y, z, yaw
    float4 Lean;     // roll, pitch, brake, mirrored under the ground
    float4 PaintA;   // rgb
    float4 PaintB;   // colour of the lines, wheel angle
    float4 Fade;     // opacity, own car, steer
};
Texture2D Tex0 : register(t0); Texture2D Tex1 : register(t1); Texture2D Tex2 : register(t2); Texture2D Tex3 : register(t3); Texture2D Tex4 : register(t4);
SamplerState Soft : register(s0);

static const float PI = 3.14159265, Lamps = 32;
static const float3 Key = normalize(float3(-.45, .8, -.38));

float hash(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
float fbm(float2 p) { return noise(p) * .5 + noise(p * 2.03 + 17) * .28 + noise(p * 4.1 + 5) * .15; }
float2 turn(float2 v, float a) { float s, c; sincos(a, s, c); return float2(v.x * c + v.y * s, v.y * c - v.x * s); }

float4 project(float3 w)
{
    float3 r = w - Eye.xyz; float away = dot(r, Fwd.xyz);
    float2 at = float2(Lens.x / Pane.x * 2 - 1, 1 - Lens.y / Pane.y * 2);
    const float n = .5, f = 300;
    return float4(at.x * away + 2 * Lens.z / Pane.x * r.x, at.y * away + 2 * Lens.z / Pane.y * dot(r, Up.xyz), f / (f - n) * (away - n), away);
}

float3 sky(float3 d)
{
    float h = saturate(d.y), warm = exp(-abs(d.x + .25) * 1.6);
    float3 c = lerp(float3(.10, .17, .33), float3(.012, .022, .06), saturate(pow(h, .42) * 1.25));
    c += float3(1.15, .42, .14) * exp(-h * 11) * (.28 + .75 * warm) + float3(.5, .12, .22) * exp(-h * 5) * .32;
    return c;
}
// what a surface mirrors: the sky, the row of floodlights passing overhead, the dark ground
float3 around(float3 p, float3 d, float rough)
{
    float3 c = sky(normalize(float3(d.x, abs(d.y) + rough * .25, d.z)));
    if (d.y > .02)
    {
        float t = (8.6 - p.y) / d.y; float3 q = p + d * t;
        float z = frac((q.z + Pane.w) / Lamps + .5) - .5, wide = .5 + rough * 5;
        float a = exp(-pow((abs(q.x) - 7.5) / wide, 2) * 1.4) * exp(-pow(z * Lamps / (2.4 + rough * 7), 2));
        float tube = exp(-pow((abs(q.x) - 2.6) / (.35 + rough * 3), 2)) * smoothstep(.36, .3, abs(z)) * .16; // long soft boxes: they draw the shape of the body
        c += float3(1, .93, .82) * (a * 9 / (1 + rough * 9) + tube * 5 / (1 + rough * 6)) * exp(-t * .02);
    }
    float3 low = float3(.022, .025, .032) + float3(.05, .035, .03) * exp(d.y * 5);
    return lerp(low, c, smoothstep(-.12 - rough * .5, .06 + rough * .5, d.y));
}
static const float3 Night = float3(.0022, .0030, .0045);
// the track melts into the black of the panel: the figures are read on the sides
float3 haze(float3 c, float3 w) { return lerp(Night, c, smoothstep(10.5, 5.6, abs(w.x)) * smoothstep(75, 14, w.z)); }
float lampAt(float3 p) // light of the floodlights
{
    float z = (frac((p.z + Pane.w) / Lamps + .5) - .5) * Lamps;
    float2 a = float2(p.x - 6.5, z), b = float2(p.x + 6.5, z);
    return exp(-dot(a, a) * .017) + exp(-dot(b, b) * .017);
}

// ------------------------------------------------------------------ sky
struct Full { float4 at : SV_Position; float2 uv : TEXCOORD; };
Full FullVS(uint i : SV_VertexID) { Full o; o.uv = float2((i << 1) & 2, i & 2); o.at = float4(o.uv * float2(2, -2) + float2(-1, 1), 0, 1); return o; }
// ------------------------------------------------------------------ the ground
struct Flat { float4 at : SV_Position; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
Flat GroundVS(uint i : SV_VertexID)
{
    Flat o; float2 c = float2(i & 1, i >> 1);
    o.w = float3(lerp(-60, 60, c.x), 0, lerp(Eye.z - 4, 120, c.y)); o.uv = c; o.at = project(o.w); return o;
}
float box(float2 p, float2 half_, float r) { float2 q = abs(p) - half_ + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
// a repeated band that turns to its mean when it goes by too fast or too far to be seen
float band(float z, float period, float width)
{
    float w = max(fwidth(z), Drive.x * .012) / period, x = z / period;
    float b = saturate((width * .5 - abs(frac(x) - .5)) / max(w, .001) + .5);
    return lerp(b, width, saturate(w * 1.6 - .35));
}
float4 GroundPS(Flat i) : SV_Target
{
    float3 p = i.w, v = normalize(Eye.xyz - p); float z = p.z + Pane.w, ax = abs(p.x), px = fwidth(p.x);
    float dist = length(Eye.xyz - p), smear = 1 + Drive.x * .22, detail = exp(-dist * .045);
    const float edge = 6.4;
    float grain = noise(float2(p.x * 46, z * 46 / smear)) * .6 + noise(float2(p.x * 19, z * 13 / smear)) * .4;
    float patchy = fbm(float2(p.x * .5, z * .11));
    // asphalt, darker where the tyres go
    float3 c = float3(.038, .041, .049) * (.72 + .5 * patchy) * (1 + (grain - .5) * .9 * detail);
    float rubber = exp(-pow((ax - 1.15 - .5 * sin(z * .011)) / .55, 2)); c *= 1 - .3 * rubber;
    float seam = smoothstep(px + .02, .0, abs(ax - 3.5)) * detail; c *= 1 - .35 * seam;
    float wet = smoothstep(.36, .72, fbm(float2(p.x * .3 + 4, z * .045))) ; float rough = lerp(.34, .07, wet) + (grain - .5) * .1 * detail;
    float gloss = lerp(.42, 1, wet);
    // plain marks, that say no kind of road: two edges, and short ticks that give the speed
    float mark = saturate((.05 - abs(ax - edge)) / max(px, .004) + .5) * min(1, .1 / max(px, .1) + .4);
    mark = max(mark, saturate((.38 - abs(ax - edge + .55)) / max(px, .004) + .5) * band(z, 6, .035) * .7);
    c = lerp(c, float3(.30, .33, .38), mark);
    c *= lerp(1, .32, smoothstep(edge, edge + 1.2, ax));

    // light: dusk from above, floodlights, headlights, the red of the brakes
    float3 lit = float3(.30, .34, .48) * .62 + float3(1, .93, .82) * lampAt(p) * .62;
    float shade = 1; float3 beams = 0;
    int count = (int)Drive.w;
    for (int k = 0; k < count; k++)
    {
        float2 d = turn(float2(p.x - Cars[k].x, p.z - Cars[k].y), -Cars[k].z);
        float under = box(d, float2(.92, 2.2), .35);
        shade *= lerp(1, smoothstep(-.28, .5, under), .93) * lerp(1, smoothstep(-.4, 1.5, box(d - float2(.45, .3), float2(.95, 2.25), .5)), .45);
        float l = d.y - 2.1;
        if (Cars[k].w > 0 && l > 0) { float s = .55 + l * .17; beams += float3(1, .95, .84) * Cars[k].w * smoothstep(0, 2.5, l) * exp(-l / 17) * (exp(-pow((d.x - .62) / s, 2)) + exp(-pow((d.x + .62) / s, 2))) * 2.1; }
        float2 r = d + float2(0, 2.9); beams += float3(1, .05, .03) * exp(-dot(r * float2(.8, .7), r * float2(.8, .7))) * (k == 0 ? .5 + 1.6 * Drive.z : .45);
    }
    float3 o = c * (lit * shade + beams);

    // the wet surface: cars from their own picture, the rest from the sky and the lamps
    float3 n = normalize(float3((noise(float2(p.x * 7, z * 7 / smear)) - .5) * .035, 1, (noise(float2(p.x * 7 + 40, z * 7 / smear)) - .5) * .035));
    float3 rd = reflect(-v, n); rd.y = abs(rd.y);
    float fres = .035 + .75 * pow(1 - saturate(dot(n, v)), 5);
    float3 mir = sky(rd) * .55; // the lamps are left out: their patches took the eye away from the cars
    float2 uv = i.at.xy / Pane.xy; float4 car = 0; float sum = 0;
    float blur = (.004 + rough * .055) * saturate(9 / dist + .15);
    [unroll] for (int t = -3; t <= 3; t++) { float w = exp(-t * t * .22); car += Tex0.SampleLevel(Soft, uv + float2(n.x * .35 + t * blur * .12, t * blur), 0) * w; sum += w; }
    car /= sum;
    mir = mir * (1 - car.a) * lerp(.25, 1, shade) + car.rgb;
    o += mir * (fres + car.a * .10) * gloss * 1.35;

    o = haze(o, p);

    // the proximity arcs around our car: three bands, more of them and redder as it gets close
    float skin = box(p.xz, float2(1.0, 2.38), .55);
    if (skin > 0 && skin < 2.6)
    {
        float3 arcs = 0;
        [unroll] for (int m = 0; m < 4; m++)
        {
            float free = Alert[m].z; if (free > 40) continue;
            float2 from = p.xz - clamp(p.xz, float2(-.45, -1.8), float2(.45, 1.8)), dir = Alert[m].xy;
            float turnTo = dot(normalize(from + 1e-4), dir), near = saturate(1 - free / 14);
            float open_ = Alert[m].w > .5 ? lerp(.80, .55, near) : -.05; // side unknown: the whole width
            float2 along = float2(-dir.y, dir.x);
            float spread = abs(dir.x) > .8 ? smoothstep(2.5, 1.9, abs(p.z)) * step(0, from.x * dir.x) * step(.01, abs(from.x)) : smoothstep(open_, open_ + .12, turnTo);
            float3 tint = free < 1.6 ? float3(1, .055, .035) : lerp(float3(1, .16, .03), float3(1, .55, .10), saturate((free - 1.6) / 8));
            float beat = free < 1.6 ? .72 + .28 * sin(Pane.z * 11) : 1;
            [unroll] for (int b = 0; b < 3; b++)
            {
                float d = abs(skin - (.42 + b * .52)) - .125;
                float on2 = saturate((near - (2 - b) * .0 - (b == 2 ? 0 : b == 1 ? .28 : .66)) * 8 + .15 * (b == 2));
                float lit2 = saturate(.5 - d / max(px * 1.2, .004));
                arcs = max(arcs, tint * beat * spread * (lit2 * lerp(.035, 1.7, on2) + exp(-max(d, 0) * 6) * .16 * on2));
            }
        }
        o += arcs;
    }
    return float4(o, 1);
}

// ------------------------------------------------------------------ cars
struct CarIn { float3 p : POSITION; float3 n : NORMAL; float2 k : TEXCOORD; };
struct CarV { float4 at : SV_Position; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float3 on : TEXCOORD3; nointerpolation float kind : TEXCOORD4; float ao : TEXCOORD5; float clip_ : SV_ClipDistance0; };
CarV CarVS(CarIn i)
{
    CarV o; float3 p = i.p, n = i.n; bool wheel = i.k.x > .5 && i.k.x < 2.5;
    o.o = p; o.on = n;
    if (wheel && p.z > 0) // the front wheels steer
    {
        float2 c = float2(sign(p.x) * .80, 1.36);
        p.xz = turn(p.xz - c, Fade.z) + c; n.xz = turn(n.xz, Fade.z);
    }
    if (!wheel) { p.xy = turn(p.xy, Lean.x); p.zy = turn(p.zy, Lean.y); n.xy = turn(n.xy, Lean.x); n.zy = turn(n.zy, Lean.y); }
    p.xz = turn(p.xz, Place.w); n.xz = turn(n.xz, Place.w);
    p += Place.xyz; o.clip_ = p.y + .02;
    o.w = p; o.n = n; o.kind = i.k.x; o.ao = i.k.y;
    if (Lean.w > .5) p.y = -p.y;
    o.at = project(p); return o;
}
float cover(float d) { return saturate(.5 - d / max(fwidth(d), .0005)); } // inside of a drawn shape, smooth at the edge
float seg(float2 p, float2 a, float2 b) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))); }

float ggx(float nh, float a) { a *= a; float d = nh * nh * (a * a - 1) + 1; return a * a / (PI * d * d); }

float4 CarPS(CarV i) : SV_Target
{
    float3 n = normalize(i.n), on = normalize(i.on), v = normalize(Eye.xyz * float3(1, Lean.w > .5 ? -1 : 1, 1) - i.w), p = i.o;
    float ax = abs(p.x);
    float3 base = PaintA.rgb, glow = 0; float rough = .38, metal = .15, coat = .45, ao = i.ao;
    if (dot(n, v) < 0) n = normalize(n - v * dot(n, v) * 1.02);

    if (i.kind < .5)
    {
        const float belt = .86, roofY = 1.3;
        // windows: the same shell, darker
        float side = max(max(belt + .05 - p.y, p.y - roofY + .10), max(-1.35 - p.z + (p.y - belt) * 1.3, p.z - 1.0 + (p.y - belt) * 1.5));
        float glass = cover(side) * step(.42, abs(on.x));
        float w = .72 - (p.y - belt) * .5, along = max(ax - w, max(p.y - roofY + .055, belt + .05 - p.y));
        glass = max(glass, cover(along) * step(abs(on.x), .62) * step(.12, abs(on.z)));
        base = lerp(base, float3(.010, .012, .016), glass); rough = lerp(rough, .1, glass);
        float low = cover(p.y - .2); base = lerp(base, .012, low); // the sill

        // the drawn lines: slices across, one along the middle, the outline of the windows
        float px2 = max(length(fwidth(p)), .0015), thin = max(.006, px2 * .55), soft = saturate(.030 / px2);
        float cuts = abs(frac(p.z / .45) - .5) * .45 + step(.8, abs(on.z)), belts = min(abs(p.y - .52), abs(p.y - .74));
        float ink = saturate((thin - cuts) / px2 + .5) * .45;
        ink = max(ink, saturate((thin - ax) / px2 + .5) * .45 * step(.2, on.y + abs(on.z) * .5));
        ink = max(ink, saturate((thin - belts) / px2 + .5) * .35 * step(.35, abs(on.x)));
        ink = max(ink, saturate((thin * 1.4 - abs(side)) / px2 + .5) * step(.42, abs(on.x)) * .8);
        ink = max(ink, saturate((thin * 1.4 - abs(along)) / px2 + .5) * step(abs(on.x), .62) * step(.12, abs(on.z)) * step(belt, p.y) * .8);
        glow += PaintB.rgb * ink * .62 * lerp(.55, 1, soft) * (1 - low) * lerp(.5, 1, ao);

        // one plain bar of light at each end
        float2 q = float2(ax, p.y);
        if (on.z < -.1 && p.z < -1.8) glow += float3(1, .035, .02) * cover(seg(q, float2(0, .72), float2(.72, .72)) - .014) * (.55 + 9 * Lean.z);
        if (on.z > .05 && p.z > 1.6) glow += float3(.95, .97, 1) * cover(seg(q, float2(.36, .56), float2(.72, .575)) - .014) * 5;
    }
    else if (i.kind < 1.5) { base = .014; rough = .6; metal = 0; coat = .1; } // tyre
    else if (i.kind < 2.5) // a plain disc with a bright ring
    {
        float r = length(float2(p.z - sign(p.z) * 1.36, p.y - .335)) / .335;
        base = .035; rough = .4; metal = .3; coat = .2;
        glow += PaintB.rgb * cover(abs(r - .66) - .03) * .35;
    }
    else { base = .010; rough = .6; metal = 0; coat = 0; }

    // light
    float nv = saturate(dot(n, v)) + 1e-3; float3 hv = normalize(v + Key), f0 = lerp(.04, base, metal);
    float nl = saturate(dot(n, Key)), lamp = lampAt(i.w), nu = n.y * .5 + .5;
    float3 amb = lerp(float3(.045, .042, .046), float3(.30, .36, .52), nu) * .95 + float3(.55, .24, .12) * saturate(n.x * -.2 + .25) * saturate(1 - abs(n.y)) * .55;
    float3 o = base * (1 - metal * .7) * (amb * ao + float3(1, .93, .82) * (nl * .62 + lamp * (.18 + .62 * saturate(n.y))) * lerp(.4, 1, ao));
    float occ = lerp(saturate(ao * 1.5 - .15), 1, .1);
    float3 r = reflect(-v, n);
    float3 env = around(i.w, r, rough);
    float fr = pow(1 - nv, 5);
    o += env * (f0 + (1 - f0) * fr * (1 - rough)) * occ * (metal > .01 ? 1.25 : 1);
    o += around(i.w, r, .03) * coat * (.045 + .8 * fr) * occ; // clear coat
    o += float3(1, .93, .84) * nl * ggx(saturate(dot(n, hv)), max(rough, .12)) * lerp(.04, 1, metal) * .5 * ao;
    if (Fade.y > .5) // our car lit from behind by the one that comes
        for (int k = 1; k < (int)Drive.w; k++) if (Cars[k].y < -3 && Cars[k].w > 0) { float3 l = float3(Cars[k].x, .6, Cars[k].y + 2.1) - i.w; float d2 = dot(l, l); l /= sqrt(d2); o += (base + .04) * float3(1, .95, .85) * saturate(dot(n, l)) * 14 / (d2 + 6) * ao; }
    if (Lean.w > .5) o *= saturate(1.15 - i.w.y * .35);
    if (i.kind < .5) o += PaintB.rgb * pow(1 - nv, 3) * .30 * occ; // the outline stands out from the dark
    o = haze(o, i.w) + glow;
    return float4(o * Fade.x, Fade.x);
}

// ------------------------------------------------------------------ halos of the lights
struct Halo { float4 at : SV_Position; float2 uv : TEXCOORD0; float4 c : TEXCOORD1; };
cbuffer Lights : register(b2) { float4 LightAt[48]; float4 LightColor[48]; }; // xyz, size; rgb, streak
Halo HaloVS(uint i : SV_VertexID, uint n : SV_InstanceID)
{
    Halo o; float2 c = float2(i & 1, i >> 1) * 2 - 1; float4 p = project(LightAt[n].xyz);
    float size = LightAt[n].w * Lens.z / max(p.w, .3); size = clamp(size, 3, 150);
    p.z -= .0008 * p.w; 
    p.xy += c * size * float2(1 + LightColor[n].w * 2.2, 1) * 2 / Pane.xy * p.w;
    if (p.w < .5) p = float4(0, 0, -1, 1);
    o.at = p; o.uv = c; o.c = LightColor[n]; return o;
}
float4 HaloPS(Halo i) : SV_Target
{
    float2 q = i.uv * float2(1 + i.c.w * 2.2, 1); float r = length(q), core = exp(-r * r * 26) * 2.2 + exp(-r * 4.6) * .55;
    float streak = i.c.w * exp(-abs(q.y) * 34) * exp(-abs(i.uv.x) * 4) * .7;
    float k = (core + streak) * smoothstep(1, .55, max(abs(i.uv.x), abs(i.uv.y)));
    return float4(i.c.rgb * k, 0);
}

// ------------------------------------------------------------------ the final picture
float4 BrightPS(Full i) : SV_Target
{
    float2 t = 1 / Pane.xy; float3 c = 0;
    c += Tex0.SampleLevel(Soft, i.uv + t * float2(-1, -1), 0).rgb; c += Tex0.SampleLevel(Soft, i.uv + t * float2(1, -1), 0).rgb;
    c += Tex0.SampleLevel(Soft, i.uv + t * float2(-1, 1), 0).rgb; c += Tex0.SampleLevel(Soft, i.uv + t * float2(1, 1), 0).rgb; c *= .25;
    float l = max(c.r, max(c.g, c.b)); return float4(min(c * saturate((l - .75) / max(l, .01)), 12), 1);
}
float4 BlurPS(Full i) : SV_Target // Lens.xy: the step, in texels of the source
{
    float2 t = Lens.xy / Pane.xy; float3 c = Tex0.SampleLevel(Soft, i.uv, 0).rgb * .227;
    c += (Tex0.SampleLevel(Soft, i.uv + t * 1.385, 0).rgb + Tex0.SampleLevel(Soft, i.uv - t * 1.385, 0).rgb) * .316;
    c += (Tex0.SampleLevel(Soft, i.uv + t * 3.231, 0).rgb + Tex0.SampleLevel(Soft, i.uv - t * 3.231, 0).rgb) * .0703;
    return float4(c, 1);
}
float3 film(float3 x) { return saturate(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14)); }
float4 LastPS(Full i) : SV_Target
{
    float2 px = i.at.xy;
    float3 c = Tex0.Load(int3(px, 0)).rgb;
    c += Tex1.SampleLevel(Soft, i.uv, 0).rgb * .30 + Tex2.SampleLevel(Soft, i.uv, 0).rgb * .26 + Tex3.SampleLevel(Soft, i.uv, 0).rgb * .24;
    // Lens encodes horizontal dark-fade bounds: (leftBlack, leftFull, rightFull, rightBlack)
    float side = smoothstep(Lens.x, Lens.y, px.x) * smoothstep(Lens.w, Lens.z, px.x);
    c *= lerp(.05, 1, side); // calm under the figures and mini-map
    c = film(c * 1.25); c = pow(c, 1 / 2.2);
    c = lerp(dot(c, float3(.3, .59, .11)), c, 1.06);
    c += (hash(px + frac(Pane.z) * 91) - .5) / 255; // no bands in the dark
    return float4(c, 1);
}
