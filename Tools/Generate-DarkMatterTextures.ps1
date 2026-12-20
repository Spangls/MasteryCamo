param(
    [int]$Size = 2048,
    [int]$Ssaa = 2,
    [switch]$PreviewOnly,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos'),
    [string]$PreviewDir = ''
)

$ErrorActionPreference = 'Stop'
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null
if (-not [string]::IsNullOrWhiteSpace($PreviewDir)) {
    $PreviewDir = [System.IO.Path]::GetFullPath($PreviewDir)
    New-Item -ItemType Directory -Force -Path $PreviewDir | Out-Null
}

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class DarkMatterGenerator
{
    private const double TwoPi = Math.PI * 2.0;

    private static double Fade(double t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    private static float LerpF(float a, float b, float t) { return a + (b - a) * t; }
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }
    private static float Clamp01F(float x) { return x < 0f ? 0f : (x > 1f ? 1f : x); }
    private static double Frac(double x) { return x - Math.Floor(x); }
    private static float FracF(float x) { return x - (float)Math.Floor(x); }

    private static double SmoothStep(double e0, double e1, double x)
    {
        double d = e1 - e0;
        if (Math.Abs(d) < 1e-9) return x >= e1 ? 1.0 : 0.0;
        double t = Clamp01((x - e0) / d);
        return t * t * (3.0 - 2.0 * t);
    }

    private static float SmoothStepF(float e0, float e1, float x)
    {
        float d = e1 - e0;
        if (Math.Abs(d) < 1e-7f) return x >= e1 ? 1f : 0f;
        float t = Clamp01F((x - e0) / d);
        return t * t * (3f - 2f * t);
    }

    private static double Hash01(int x, int y, int z, int w, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u;
            h ^= (uint)x * 668265263u;
            h ^= (uint)y * 2147483647u;
            h ^= (uint)z * 1597334677u;
            h ^= (uint)w * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) / 16777215.0;
        }
    }

    private static double Noise4D(double x, double y, double z, double w, int seed)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y), z0 = (int)Math.Floor(z), w0 = (int)Math.Floor(w);
        double fx = Fade(x - x0), fy = Fade(y - y0), fz = Fade(z - z0), fw = Fade(w - w0);
        int x1 = x0 + 1, y1 = y0 + 1, z1 = z0 + 1, w1 = w0 + 1;

        double c000 = Lerp(Hash01(x0, y0, z0, w0, seed), Hash01(x1, y0, z0, w0, seed), fx);
        double c100 = Lerp(Hash01(x0, y1, z0, w0, seed), Hash01(x1, y1, z0, w0, seed), fx);
        double c010 = Lerp(Hash01(x0, y0, z1, w0, seed), Hash01(x1, y0, z1, w0, seed), fx);
        double c110 = Lerp(Hash01(x0, y1, z1, w0, seed), Hash01(x1, y1, z1, w0, seed), fx);

        double c001 = Lerp(Hash01(x0, y0, z0, w1, seed), Hash01(x1, y0, z0, w1, seed), fx);
        double c101 = Lerp(Hash01(x0, y1, z0, w1, seed), Hash01(x1, y1, z0, w1, seed), fx);
        double c011 = Lerp(Hash01(x0, y0, z1, w1, seed), Hash01(x1, y0, z1, w1, seed), fx);
        double c111 = Lerp(Hash01(x0, y1, z1, w1, seed), Hash01(x1, y1, z1, w1, seed), fx);

        double e0 = Lerp(Lerp(c000, c100, fy), Lerp(c010, c110, fy), fz);
        double e1 = Lerp(Lerp(c001, c101, fy), Lerp(c011, c111, fy), fz);
        return Lerp(e0, e1, fw) * 2.0 - 1.0;
    }

    private static double TorusFbm(double u, double v, int kU, int kV, double radius, int octaves, int seed, double gain = 0.50)
    {
        double ax = TwoPi * kU * u;
        double ay = TwoPi * kV * v;
        double cx = Math.Cos(ax), sx = Math.Sin(ax);
        double cy = Math.Cos(ay), sy = Math.Sin(ay);

        double sum = 0.0, amp = 1.0, norm = 0.0, freq = radius;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise4D(cx * freq, sx * freq, cy * freq, sy * freq, seed + i * 97);
            norm += amp;
            amp *= gain;
            freq *= 2.0;
        }
        return sum / norm;
    }

    // Divergence-free 2D curl velocity from a periodic scalar streamfunction psi(u, v).
    private static void TorusCurl(double u, double v, int kU, int kV, double radius, int octaves, int seed, double eps, out double cu, out double cv)
    {
        double pR = TorusFbm(u + eps, v, kU, kV, radius, octaves, seed, 0.48);
        double pL = TorusFbm(u - eps, v, kU, kV, radius, octaves, seed, 0.48);
        double pU = TorusFbm(u, v + eps, kU, kV, radius, octaves, seed, 0.48);
        double pD = TorusFbm(u, v - eps, kU, kV, radius, octaves, seed, 0.48);

        double dPsiDu = (pR - pL) / (2.0 * eps);
        double dPsiDv = (pU - pD) / (2.0 * eps);
        cu = dPsiDv;
        cv = -dPsiDu;
    }

    // RK2 curl-advection step (incompressible swirl transport, zero compression singularities).
    private static void AdvectStep(ref double u, ref double v, int kU, int kV, double radius, int octaves, int seed, double eps, double stepSize, int subSteps)
    {
        double dt = stepSize / subSteps;
        for (int s = 0; s < subSteps; s++)
        {
            double vx1, vy1;
            TorusCurl(u, v, kU, kV, radius, octaves, seed, eps, out vx1, out vy1);
            double midU = u + 0.5 * dt * vx1;
            double midV = v + 0.5 * dt * vy1;
            double vx2, vy2;
            TorusCurl(midU, midV, kU, kV, radius, octaves, seed, eps, out vx2, out vy2);
            u += dt * vx2;
            v += dt * vy2;
        }
    }

    // Evaluates thick, silky viscous swirled liquid marbling + advection velocity + blue/purple/magenta chroma field.
    private static void EvalFluidSample(double u0, double v0, out double rawDensity, out double curlU, out double curlV, out double chroma)
    {
        // Smooth low-octave incompressible vortex flow (big velvety eddies, zero speckled aliasing)
        double u1 = u0, v1 = v0;
        AdvectStep(ref u1, ref v1, 1, 1, 0.92, 2, 1301, 0.018, 0.0125, 4);

        // Gentle secondary swirl to curl ink pools into glossy liquid tongues
        double u2 = u1, v2 = v1;
        AdvectStep(ref u2, ref v2, 1, 1, 1.55, 2, 2719, 0.014, 0.0042, 3);

        // Smooth domain-warped base ink & cream fields (NO high-freq static)
        double wU = TorusFbm(u1 + 0.13, v1 + 0.71, 1, 1, 1.10, 2, 3313, 0.38) * 0.055;
        double wV = TorusFbm(u1 + 0.61, v1 + 0.23, 1, 1, 1.10, 2, 4153, 0.38) * 0.055;
        double fu = u2 + wU;
        double fv = v2 + wV;

        double macroPool = TorusFbm(u1, v1, 1, 1, 1.15, 3, 5209, 0.42);
        double midSwirl  = TorusFbm(fu, fv, 1, 1, 1.65, 3, 6311, 0.44);
        double billow    = TorusFbm(fu + 0.37, fv + 0.19, 1, 1, 2.30, 3, 7487, 0.42);

        // Soft glossy ribbon crests (smooth billowing liquid folds, not sharp static)
        double rWave1 = 1.0 - Math.Abs(TorusFbm(fu + 0.11, fv + 0.47, 1, 1, 1.45, 2, 8111, 0.40));
        double crest1 = Math.Pow(Clamp01(rWave1), 1.95);

        double rWave2 = 1.0 - Math.Abs(TorusFbm(fu + 0.59, fv + 0.83, 1, 1, 2.15, 2, 9227, 0.36));
        double crest2 = Math.Pow(Clamp01(rWave2), 2.30);

        // Broad poured-fluid direction wave stretched organically by vortex advection
        double phase = TwoPi * (1.0 * u2 + 1.0 * v2) + macroPool * 2.6 + midSwirl * 1.8;
        double flowBand = Math.Pow(0.5 + 0.5 * Math.Sin(phase), 1.8);

        // Combine: broad velvety dark pockets + thick luminous billowing liquid + smooth bright streaks
        double d = 0.44
                 + macroPool * 0.32
                 + midSwirl * 0.34
                 + billow * 0.14
                 + (crest1 - 0.38) * 0.34
                 + (crest2 - 0.34) * 0.18
                 + (flowBand - 0.36) * 0.16;

        // Deepen eddy troughs cleanly so dark pockets read as thick indigo ink under clearcoat
        double eddyTrough = SmoothStep(0.14, -0.36, macroPool * 0.72 + midSwirl * 0.52);
        d -= eddyTrough * 0.18;

        rawDensity = d;

        // Smooth rolling hill/ridge heightfield H(u,v) -> gradient (dH/du, dH/dv) has non-zero divergence!
        // Sampling this gradient at two moving speeds in the shader creates a traveling bumpy lens
        // that physically pinches ribbons on crests and stretches them wide in valleys.
        double eps = 0.015;
        double hR = TorusFbm(u0 + eps, v0, 1, 1, 1.10, 2, 11003, 0.42) * 0.68
                  + TorusFbm(u0 + eps + 0.37, v0 + 0.61, 1, 1, 1.85, 2, 14717, 0.42) * 0.32;
        double hL = TorusFbm(u0 - eps, v0, 1, 1, 1.10, 2, 11003, 0.42) * 0.68
                  + TorusFbm(u0 - eps + 0.37, v0 + 0.61, 1, 1, 1.85, 2, 14717, 0.42) * 0.32;
        double hU = TorusFbm(u0, v0 + eps, 1, 1, 1.10, 2, 11003, 0.42) * 0.68
                  + TorusFbm(u0 + 0.37, v0 + eps + 0.61, 1, 1, 1.85, 2, 14717, 0.42) * 0.32;
        double hD = TorusFbm(u0, v0 - eps, 1, 1, 1.10, 2, 11003, 0.42) * 0.68
                  + TorusFbm(u0 + 0.37, v0 - eps + 0.61, 1, 1, 1.85, 2, 14717, 0.42) * 0.32;

        double dhdu = (hR - hL) / (2.0 * eps);
        double dhdv = (hU - hD) / (2.0 * eps);
        double len = Math.Sqrt(dhdu * dhdu + dhdv * dhdv);
        double scale = 1.0 / (len + 3.2);
        curlU = dhdu * scale;
        curlV = dhdv * scale;

        // Smooth large-scale 2D chromatic separation: rich cobalt-blue patches (~35%) vs dominant royal-purple / hot-magenta zones (~65%)
        double cMacro = TorusFbm(u1 + 0.43, v1 + 0.29, 1, 1, 0.95, 2, 12547, 0.38);
        double cMid   = TorusFbm(u1 + 0.11, v1 + 0.67, 1, 1, 1.35, 2, 13873, 0.36);
        chroma = SmoothStep(-0.38, 0.18, cMacro * 0.78 + cMid * 0.28 + 0.16);
    }

    public struct Vec3
    {
        public float X, Y, Z;
        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator *(Vec3 a, float s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t)
        {
            return new Vec3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }
        public static Vec3 Clamp01(Vec3 a)
        {
            return new Vec3(Clamp01F(a.X), Clamp01F(a.Y), Clamp01F(a.Z));
        }
        public static float Dot(Vec3 a, Vec3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public Vec3 Normalize()
        {
            float l = (float)Math.Sqrt(X * X + Y * Y + Z * Z);
            return l > 1e-6f ? new Vec3(X / l, Y / l, Z / l) : new Vec3(0f, 0f, 1f);
        }
    }

    private static Vec3 HexColor(string hex)
    {
        string s = hex.TrimStart('#');
        int r = Convert.ToInt32(s.Substring(0, 2), 16);
        int g = Convert.ToInt32(s.Substring(2, 2), 16);
        int b = Convert.ToInt32(s.Substring(4, 2), 16);
        return new Vec3(r / 255f, g / 255f, b / 255f);
    }

    // Matches HLSL Hash22 in MasteryUberCamo.shader verbatim
    private static void Hash22(float px, float py, out float hx, out float hy)
    {
        float p3x = FracF(px * 0.1031f);
        float p3y = FracF(py * 0.1030f);
        float p3z = FracF(px * 0.0973f);
        float d = p3x * (p3y + 33.33f) + p3y * (p3z + 33.33f) + p3z * (p3x + 33.33f);
        p3x += d; p3y += d; p3z += d;
        hx = FracF((p3x + p3y) * p3z);
        hy = FracF((p3x + p3z) * p3y);
    }

    // Exact CPU port of HLSL EvalDarkMatterSparkles (2x2 neighbor search, zero border clipping)
    private static void EvalDarkMatterSparkles(
        float uvx, float uvy, float gridScale, float density, float time, float seed, float radiusBase,
        out float coreOut, out float haloOut, out float tempOut)
    {
        float sx = uvx * gridScale + seed * 13.37f;
        float sy = uvy * gridScale + seed * 7.19f;
        float ix = (float)Math.Floor(sx);
        float iy = (float)Math.Floor(sy);
        float fx = sx - ix;
        float fy = sy - iy;

        coreOut = 0f;
        haloOut = 0f;
        tempOut = 0f;

        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                float cx = ix + ox;
                float cy = iy + oy;
                float h1, h2, h3, h4;
                Hash22(cx + seed * 17.1f, cy + seed * 31.7f, out h1, out h2);
                Hash22(cx + 11.7f + seed * 5.3f, cy + 29.3f + seed * 19.1f, out h3, out h4);

                float edgeW = Math.Min(0.025f, Math.Max(0.004f, density * 0.25f));
                float thresh = 1f - density;
                float active = SmoothStepF(thresh - edgeW, thresh, h3);
                if (active <= 0.001f) continue;

                float px = ox + 0.14f + h1 * 0.72f - fx;
                float py = oy + 0.14f + h2 * 0.72f - fy;

                // Slight organic flake elongation & rotation
                float ang = h4 * 6.283185f;
                float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                float rx = px * ca - py * sa;
                float ry = (px * sa + py * ca) * (1f + h2 * 0.75f);
                float d = (float)Math.Sqrt(rx * rx + ry * ry);

                float twinkle = 0.68f + 0.32f * (float)Math.Sin(time * (1.8f + h4 * 3.8f) + h1 * 21.7f);
                float sizeVar = radiusBase * (0.50f + h4 * 0.65f);

                float core = (1f - SmoothStepF(sizeVar * 0.16f, sizeVar * 0.90f, d)) * active * twinkle;
                float halo = (1f - SmoothStepF(0f, sizeVar * 2.30f, d)) * active * twinkle;
                halo = halo * halo;

                if (core > coreOut)
                {
                    coreOut = core;
                    tempOut = h4;
                }
                else
                {
                    coreOut = Math.Max(coreOut, core);
                }
                haloOut = Math.Min(1.6f, haloOut + halo * 0.92f);
            }
        }
    }

    private static void SampleFluid(byte[] rgba, int res, double u, double v, out float r, out float g, out float b, out float a)
    {
        double fu = Frac(u) * res;
        double fv = Frac(v) * res;
        int x0 = (int)Math.Floor(fu) % res;
        int y0 = (int)Math.Floor(fv) % res;
        int x1 = (x0 + 1) % res;
        int y1 = (y0 + 1) % res;
        float tx = (float)(fu - Math.Floor(fu));
        float ty = (float)(fv - Math.Floor(fv));

        int i00 = (y0 * res + x0) * 4;
        int i10 = (y0 * res + x1) * 4;
        int i01 = (y1 * res + x0) * 4;
        int i11 = (y1 * res + x1) * 4;

        r = LerpF(LerpF(rgba[i00], rgba[i10], tx), LerpF(rgba[i01], rgba[i11], tx), ty) / 255f;
        g = LerpF(LerpF(rgba[i00 + 1], rgba[i10 + 1], tx), LerpF(rgba[i01 + 1], rgba[i11 + 1], tx), ty) / 255f;
        b = LerpF(LerpF(rgba[i00 + 2], rgba[i10 + 2], tx), LerpF(rgba[i01 + 2], rgba[i11 + 2], tx), ty) / 255f;
        a = LerpF(LerpF(rgba[i00 + 3], rgba[i10 + 3], tx), LerpF(rgba[i01 + 3], rgba[i11 + 3], tx), ty) / 255f;
    }

    // Exact CPU port of Mode 8 BO6 Dark Matter shader evaluation:
    // Moving heightfield lens pinch/stretch + Valve/Treyarch dual-phase non-uniform flow advection
    public static Vec3 EvalMode8Pixel(
        byte[] rgba, int res, float u, float v, float time, float reactiveLevel,
        Vec3 deepCol, Vec3 midCol, Vec3 highCol, Vec3 blueCol, Vec3 emberCol,
        float ndotv, float detailAO, float sparkleIntensity)
    {
        float reactT = Clamp01F(reactiveLevel * 0.5f); // 0..1 across _ReactiveLevel 0..2

        // Moving heightfield gradient field (2 counter-drifting scales => traveling, morphing hills & valleys)
        float r1, g1, b1, a1, r2, g2, b2, a2;
        SampleFluid(rgba, res, u * 0.82f + 0.018f * time, v * 0.82f - 0.012f * time, out r1, out g1, out b1, out a1);
        SampleFluid(rgba, res, u * 1.24f + 0.37f - 0.014f * time, v * 1.24f + 0.61f + 0.016f * time, out r2, out g2, out b2, out a2);

        float grad1U = (g1 - 0.5f) * 2.0f, grad1V = (b1 - 0.5f) * 2.0f;
        float grad2U = (g2 - 0.5f) * 2.0f, grad2V = (b2 - 0.5f) * 2.0f;
        float hillGradU = grad1U * 0.65f + grad2U * 0.48f;
        float hillGradV = grad1V * 0.65f + grad2V * 0.48f;
        float hillCurlU = -hillGradV;
        float hillCurlV =  hillGradU;

        // Moving lens warp: gradient component pinches crests / stretches valleys; curl component adds liquid swirl
        float lensU = hillGradU * 0.130f + hillCurlU * 0.052f;
        float lensV = hillGradV * 0.130f + hillCurlV * 0.052f;

        // Dual-phase non-uniform flow advection (Valve/Treyarch technique, zero UV wrap reset pop)
        float flowSpeed = 0.085f;
        float ph0 = FracF(time * flowSpeed);
        float ph1 = FracF(time * flowSpeed + 0.5f);
        float phBlend = SmoothStepF(0f, 1f, Math.Abs(2f * ph0 - 1f)); // 0 at ph0=0.5, 1 at ph0=0/1

        float f0 = ph0 - 0.5f;
        float f1 = ph1 - 0.5f;
        float flowDirU = 0.16f + hillGradU * 0.11f + hillCurlU * 0.085f;
        float flowDirV = 0.10f + hillGradV * 0.11f + hillCurlV * 0.085f;

        float uA0 = u + lensU - flowDirU * f0 + 0.011f * time;
        float vA0 = v + lensV - flowDirV * f0 + 0.006f * time;
        float uA1 = u + lensU - flowDirU * f1 + 0.011f * time;
        float vA1 = v + lensV - flowDirV * f1 + 0.006f * time;

        float dA0, gA0, bA0, cA0, dA1, gA1, bA1, cA1;
        SampleFluid(rgba, res, uA0, vA0, out dA0, out gA0, out bA0, out cA0);
        SampleFluid(rgba, res, uA1, vA1, out dA1, out gA1, out bA1, out cA1);

        // Mid-blend contrast compensation so dark pockets and creamy crests stay sharp at phBlend=0.5.
        // phBlend=1 when ph0 wraps (0/1), phBlend=0 when ph1 wraps, so LerpF(dA0, dA1, phBlend) hides both resets.
        float dA = LerpF(dA0, dA1, phBlend);
        float blendMid = 4f * phBlend * (1f - phBlend);
        dA = Clamp01F(0.5f + (dA - 0.5f) * (1f + 0.24f * blendMid));
        float cA = LerpF(cA0, cA1, phBlend);

        // Counter-drifting deep parallax liquid layer warped by the opposite side of the moving lens
        float uB = u * 1.28f + 0.27f - lensU * 0.55f - 0.013f * time;
        float vB = v * 1.28f + 0.53f - lensV * 0.55f + 0.015f * time;
        float dB, gB, bB, cB;
        SampleFluid(rgba, res, uB, vB, out dB, out gB, out bB, out cB);

        // Viscous density: clean dark obsidian-indigo pools + rich saturated liquid + silky bright crests
        float liquid = Clamp01F(dA * 0.70f + dB * 0.28f - 0.01f);
        float pocketMask = SmoothStepF(0.18f, 0.38f, liquid);
        float bodyMask = SmoothStepF(0.34f, 0.74f, liquid);
        float crestMask = SmoothStepF(0.76f, 0.94f, liquid);
        float whiteWisp = SmoothStepF(0.885f, 0.99f, dA * 0.70f + dB * 0.30f);

        // 2D chromatic separation: cobalt-blue patches weaving into dominant royal-purple / hot-magenta clouds
        float chroma = Clamp01F(cA * 0.78f + cB * 0.22f);
        Vec3 fluidDarkEdge = Vec3.Lerp(new Vec3(0.09f, 0.10f, 0.52f), new Vec3(0.24f, 0.04f, 0.50f), chroma);
        Vec3 fluidMid = Vec3.Lerp(blueCol, midCol, SmoothStepF(0.14f, 0.58f, chroma));
        Vec3 fluidHigh = Vec3.Lerp(new Vec3(0.36f, 0.40f, 1.0f), highCol, SmoothStepF(0.12f, 0.62f, chroma));
        Vec3 creamCol = Vec3.Lerp(new Vec3(0.86f, 0.86f, 1.0f), new Vec3(1.0f, 0.88f, 1.0f), chroma);

        Vec3 col = Vec3.Lerp(deepCol, fluidDarkEdge, SmoothStepF(0.08f, 0.26f, liquid));
        col = Vec3.Lerp(col, fluidMid, pocketMask);
        col = Vec3.Lerp(col, fluidHigh, bodyMask * (0.48f + 0.40f * chroma));
        col = Vec3.Lerp(col, creamCol, crestMask * 0.56f + whiteWisp * 0.46f);

        // Keep dark pools velvety dark, lift luminous body slightly with reactivity (hue stays cool purple/blue/magenta!)
        float reactLift = 1.0f + reactT * 0.18f;
        float lumLift = LerpF(0.86f, reactLift, pocketMask);
        col = col * lumLift;

        // Subtle cool rim sheen
        float rim = (float)Math.Pow(1.0 - Clamp01F(ndotv), 3.6) * 0.22f;
        col = col + Vec3.Lerp(blueCol, highCol, chroma) * (rim * 0.32f);

        col = col * detailAO;

        // Embedded cool cosmic stardust (always on, crisp pinpoint stars calibrated for TriplanarScale=4.85)
        float stCore1, stHalo1, stTemp1, stCore2, stHalo2, stTemp2;
        EvalDarkMatterSparkles(u + hillCurlU * 0.014f + 0.004f * time, v + hillCurlV * 0.014f - 0.003f * time, 20.0f, 0.36f, time * 0.6f, 1.1f, 0.072f, out stCore1, out stHalo1, out stTemp1);
        EvalDarkMatterSparkles(u * 1.18f + 0.37f - 0.003f * time, v * 1.18f + 0.51f + 0.004f * time, 32.0f, 0.34f, time * 0.9f, 2.7f, 0.078f, out stCore2, out stHalo2, out stTemp2);

        Vec3 starCol1 = Vec3.Lerp(new Vec3(0.72f, 0.94f, 1.0f), new Vec3(0.98f, 0.92f, 1.0f), stTemp1);
        Vec3 starCol2 = new Vec3(1.0f, 0.98f, 1.0f);
        float starMask = Clamp01F((stCore1 * 1.35f + stCore2 * 1.25f) * sparkleIntensity);
        Vec3 starCol = Vec3.Lerp(starCol1, starCol2, stCore2 / Math.Max(0.001f, stCore1 + stCore2));
        col = Vec3.Lerp(col, starCol, Clamp01F(starMask * 0.96f));
        col = col + (starCol1 * (stHalo1 * 0.22f) + starCol2 * (stHalo2 * 0.16f)) * sparkleIntensity;

        // Reactive ember clustering mask (organic clumps like BO6 PU-21 max reactivity)
        float clusterN = dB * 0.62f + (1f - dA) * 0.38f;
        float clusterBoost = LerpF(0.80f, 1.48f, SmoothStepF(0.28f, 0.72f, clusterN));

        // 3 multi-scale drifting fiery orange-gold-crimson ember layers (small crisp sizes, boosted max density)
        float densFine = Clamp01F(LerpF(0.110f, 0.99f, (float)Math.Pow(reactT, 1.08)) * LerpF(1.0f, clusterBoost, reactT));
        float densMed  = Clamp01F(LerpF(0.042f, 0.94f, (float)Math.Pow(reactT, 1.08)) * LerpF(1.0f, clusterBoost, reactT));
        float densBig  = Clamp01F(LerpF(0.000f, 0.72f, SmoothStepF(0.14f, 1.0f, reactT)) * clusterBoost);

        float driftU = -0.022f * time + (hillGradU * 0.012f + hillCurlU * 0.018f);
        float driftV =  0.036f * time + (hillGradV * 0.012f + hillCurlV * 0.018f);

        float eCore1, eHalo1, eTemp1, eCore2, eHalo2, eTemp2, eCore3, eHalo3, eTemp3;
        EvalDarkMatterSparkles(u + driftU, v + driftV, 32.5f, densFine, time * 1.15f, 4.3f, 0.105f, out eCore1, out eHalo1, out eTemp1);
        EvalDarkMatterSparkles(u * 1.05f + 0.41f + driftU * 1.15f, v * 1.05f + 0.23f + driftV * 1.25f, 20.5f, densMed, time * 0.95f, 6.7f, 0.110f, out eCore2, out eHalo2, out eTemp2);
        EvalDarkMatterSparkles(u + 0.73f + driftU * 0.85f, v + 0.61f + driftV * 1.45f, 13.5f, densBig, time * 0.80f, 9.2f, 0.105f, out eCore3, out eHalo3, out eTemp3);

        Vec3 hotCoreCol  = new Vec3(1.0f, 0.96f, 0.68f); // hot white-gold center
        Vec3 goldCol     = new Vec3(1.0f, 0.66f, 0.06f); // vivid golden amber
        Vec3 crimsonHalo = new Vec3(0.94f, 0.10f, 0.01f); // deep fiery red-orange outer halo

        float haloAmt = Clamp01F((eHalo1 * 0.85f + eHalo2 * 1.05f + eHalo3 * 1.18f) * sparkleIntensity);
        float coreAmt = Clamp01F((eCore1 * 1.45f + eCore2 * 1.50f + eCore3 * 1.55f) * sparkleIntensity);
        float hotMask = Clamp01F((float)Math.Pow(Math.Max(eCore1, Math.Max(eCore2, eCore3)), 1.35f));
        float avgTemp = Clamp01F((eCore1 * eTemp1 + eCore2 * eTemp2 + eCore3 * eTemp3 + eHalo2 * eTemp2 * 0.4f) / Math.Max(0.001f, eCore1 + eCore2 + eCore3 + eHalo2 * 0.4f));

        // Alpha-composite fiery halos and bodies OVER the fluid so orange NEVER washes out into white-pink!
        Vec3 haloPaint = Vec3.Lerp(crimsonHalo, emberCol, Clamp01F(haloAmt * 1.15f));
        col = Vec3.Lerp(col, haloPaint, Clamp01F(haloAmt * 0.90f));

        Vec3 bodyPaint = Vec3.Lerp(emberCol, goldCol, avgTemp * 0.82f);
        col = Vec3.Lerp(col, bodyPaint, Clamp01F(coreAmt));

        col = Vec3.Lerp(col, hotCoreCol, Clamp01F(hotMask * 0.92f * sparkleIntensity));

        return Vec3.Clamp01(col);
    }

    public static void Generate(int size, int ssaa, bool previewOnly, string outDir, string previewDir)
    {
        Console.WriteLine(string.Format("Generating Dark Matter fluid map ({0}x{0}, {1}x{1} SSAA)...", size, ssaa));

        double[] rawR = new double[size * size];
        float[] outG = new float[size * size];
        float[] outB = new float[size * size];
        float[] outA = new float[size * size];

        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                double sr = 0, sg = 0, sb = 0, sa = 0;
                for (int sy = 0; sy < ssaa; sy++)
                {
                    double v = (y + (sy + 0.5) / ssaa) / size;
                    for (int sx = 0; sx < ssaa; sx++)
                    {
                        double u = (x + (sx + 0.5) / ssaa) / size;
                        double d, cu, cv, ch;
                        EvalFluidSample(u, v, out d, out cu, out cv, out ch);
                        sr += d;
                        sg += cu;
                        sb += cv;
                        sa += ch;
                    }
                }
                double inv = 1.0 / (ssaa * ssaa);
                int idx = y * size + x;
                rawR[idx] = sr * inv;
                outG[idx] = (float)Clamp01(0.5 + 0.46 * (sg * inv));
                outB[idx] = (float)Clamp01(0.5 + 0.46 * (sb * inv));
                outA[idx] = (float)Clamp01(sa * inv);
            }
        });

        // Compute percentile curve so R has exact BO6 liquid contrast:
        // ~18-22% deep obsidian-indigo pockets (<0.22), ~58% vibrant liquid body, ~20% bright creamy crests (>0.72)
        double[] sampleArr = new double[Math.Min(rawR.Length, 65536)];
        int step = Math.Max(1, rawR.Length / sampleArr.Length);
        for (int i = 0; i < sampleArr.Length; i++) sampleArr[i] = rawR[i * step];
        Array.Sort(sampleArr);
        double p02 = sampleArr[(int)(sampleArr.Length * 0.02)];
        double p20 = sampleArr[(int)(sampleArr.Length * 0.20)];
        double p52 = sampleArr[(int)(sampleArr.Length * 0.52)];
        double p82 = sampleArr[(int)(sampleArr.Length * 0.82)];
        double p98 = sampleArr[(int)(sampleArr.Length * 0.98)];

        Console.WriteLine(string.Format("Raw R percentiles: p02={0:F3}, p20={1:F3}, p52={2:F3}, p82={3:F3}, p98={4:F3}", p02, p20, p52, p82, p98));

        // Piece-wise smooth remap into final 0..1 viscous liquid density
        byte[] rgba = new byte[size * size * 4];
        int cntPocket = 0, cntCrest = 0;
        for (int i = 0; i < size * size; i++)
        {
            double x = rawR[i];
            double rn;
            if (x <= p20)
                rn = Lerp(0.0, 0.22, SmoothStep(p02, p20, x));
            else if (x <= p52)
                rn = Lerp(0.22, 0.52, (x - p20) / Math.Max(1e-6, p52 - p20));
            else if (x <= p82)
                rn = Lerp(0.52, 0.78, (x - p52) / Math.Max(1e-6, p82 - p52));
            else
                rn = Lerp(0.78, 1.0, SmoothStep(p82, p98, x));

            if (rn < 0.22) cntPocket++;
            if (rn > 0.72) cntCrest++;

            int o = i * 4;
            rgba[o + 0] = (byte)Math.Round(Clamp01(rn) * 255.0);
            rgba[o + 1] = (byte)Math.Round(Clamp01(outG[i]) * 255.0);
            rgba[o + 2] = (byte)Math.Round(Clamp01(outB[i]) * 255.0);
            rgba[o + 3] = (byte)Math.Round(Clamp01(outA[i]) * 255.0);
        }

        Console.WriteLine(string.Format("Shaped R coverage: pockets(<0.22)={0:F1}%, crests(>0.72)={1:F1}%", 100.0 * cntPocket / (size * size), 100.0 * cntCrest / (size * size)));

        // Verify seamless wrapping on all 4 channels
        int[] maxWrap = new int[4];
        int[] maxInt = new int[4];
        for (int y = 0; y < size; y++)
        {
            int left = (y * size) * 4;
            int right = (y * size + (size - 1)) * 4;
            int midA = (y * size + (size / 2)) * 4;
            int midB = (y * size + (size / 2 + 1)) * 4;
            for (int c = 0; c < 4; c++)
            {
                maxWrap[c] = Math.Max(maxWrap[c], Math.Abs(rgba[left + c] - rgba[right + c]));
                maxInt[c] = Math.Max(maxInt[c], Math.Abs(rgba[midA + c] - rgba[midB + c]));
            }
        }
        for (int x = 0; x < size; x++)
        {
            int top = x * 4;
            int bot = ((size - 1) * size + x) * 4;
            int midA = ((size / 2) * size + x) * 4;
            int midB = (((size / 2 + 1) * size + x)) * 4;
            for (int c = 0; c < 4; c++)
            {
                maxWrap[c] = Math.Max(maxWrap[c], Math.Abs(rgba[top + c] - rgba[bot + c]));
                maxInt[c] = Math.Max(maxInt[c], Math.Abs(rgba[midA + c] - rgba[midB + c]));
            }
        }
        string[] chNames = { "R(density)", "G(gradU)", "B(gradV)", "A(chroma)" };
        for (int c = 0; c < 4; c++)
            Console.WriteLine(string.Format("Seamless {0}: maxWrapDelta={1}, maxInteriorDelta={2}", chNames[c], maxWrap[c], maxInt[c]));

        // BO6 calibrated palette (deeper, richer royal-violet & cobalt-blue)
        Vec3 deepCol  = HexColor("#060218");
        Vec3 midCol   = HexColor("#6214F0");
        Vec3 highCol  = HexColor("#D83BFF");
        Vec3 blueCol  = HexColor("#223CFF");
        Vec3 emberCol = HexColor("#FF5C05");

        if (!previewOnly)
        {
            SaveRgbaPng(rgba, size, size, System.IO.Path.Combine(outDir, "dark_matter_fluid.png"));
            Console.WriteLine(string.Format("Saved dark_matter_fluid.png ({0}x{0})", size));

            // Render crisp 512x512 thumbnail (default state with rich swirl + stardust + sparse orange flecks)
            int tw = 512;
            byte[] thumb = new byte[tw * tw * 4];
            Parallel.For(0, tw, y =>
            {
                float v = (y + 0.5f) / tw;
                for (int x = 0; x < tw; x++)
                {
                    float u = (x + 0.5f) / tw;
                    Vec3 c = EvalMode8Pixel(rgba, size, u * 0.92f + 0.04f, v * 0.92f + 0.02f, 2.5f, 0.30f, deepCol, midCol, highCol, blueCol, emberCol, 0.85f, 1.0f, 1.0f);
                    int o = (y * tw + x) * 4;
                    thumb[o + 0] = (byte)Math.Round(c.X * 255f);
                    thumb[o + 1] = (byte)Math.Round(c.Y * 255f);
                    thumb[o + 2] = (byte)Math.Round(c.Z * 255f);
                    thumb[o + 3] = 255;
                }
            });
            SaveRgbaPng(thumb, tw, tw, System.IO.Path.Combine(outDir, "dark_matter_thumb.png"));
            Console.WriteLine(string.Format("Saved dark_matter_thumb.png ({0}x{0})", tw));
        }

        if (!string.IsNullOrWhiteSpace(previewDir))
        {
            // 2x2 verification sheet (1024x1024 total, 512x512 per panel)
            int pw = 512;
            int sw = pw * 2, sh = pw * 2;
            byte[] sheet = new byte[sw * sh * 4];

            // Top-left: Default ReactiveLevel = 0.0
            RenderPanel(sheet, sw, 0, 0, pw, rgba, size, 0.0f, 1.2f, deepCol, midCol, highCol, blueCol, emberCol, false);
            // Top-right: Mid ReactiveLevel = 1.0
            RenderPanel(sheet, sw, pw, 0, pw, rgba, size, 1.0f, 2.1f, deepCol, midCol, highCol, blueCol, emberCol, false);
            // Bottom-left: Max ReactiveLevel = 2.0
            RenderPanel(sheet, sw, 0, pw, pw, rgba, size, 2.0f, 3.0f, deepCol, midCol, highCol, blueCol, emberCol, false);
            // Bottom-right: Simulated curved glossy gun receiver (R=0.0 left half, R=2.0 right half) + black L2 strip
            RenderPanel(sheet, sw, pw, pw, pw, rgba, size, 2.0f, 3.0f, deepCol, midCol, highCol, blueCol, emberCol, true);

            string sheetPath = System.IO.Path.Combine(previewDir, "dark_matter_preview_sheet.png");
            SaveRgbaPng(sheet, sw, sh, sheetPath);
            Console.WriteLine(string.Format("Saved preview sheet to {0}", sheetPath));

            // 4x1 motion strip (t = 0.0, 1.5, 3.0, 4.5) showing moving heightfield pinch/stretch
            int mw = 384;
            byte[] strip = new byte[mw * 4 * mw * 4];
            float[] times = { 0.0f, 1.5f, 3.0f, 4.5f };
            for (int f = 0; f < 4; f++)
                RenderPanel(strip, mw * 4, f * mw, 0, mw, rgba, size, 0.35f, times[f], deepCol, midCol, highCol, blueCol, emberCol, false);
            string stripPath = System.IO.Path.Combine(previewDir, "dark_matter_motion_strip.png");
            SaveRgbaPng(strip, mw * 4, mw, stripPath);
            Console.WriteLine(string.Format("Saved motion strip to {0}", stripPath));
        }
    }

    private static void RenderPanel(
        byte[] sheet, int sheetW, int ox, int oy, int pw,
        byte[] rgba, int res, float reactive, float time,
        Vec3 deepCol, Vec3 midCol, Vec3 highCol, Vec3 blueCol, Vec3 emberCol, bool litCylinder)
    {
        Vec3 lightDir = new Vec3(0.45f, 0.72f, 0.55f).Normalize();
        Vec3 viewDir = new Vec3(0f, 0f, 1f);
        Vec3 halfDir = new Vec3(lightDir.X + viewDir.X, lightDir.Y + viewDir.Y, lightDir.Z + viewDir.Z).Normalize();

        Parallel.For(0, pw, py =>
        {
            float v = (py + 0.5f) / pw;
            for (int px = 0; px < pw; px++)
            {
                float u = (px + 0.5f) / pw;
                Vec3 outCol;
                if (!litCylinder)
                {
                    outCol = EvalMode8Pixel(rgba, res, u * 1.15f, v * 1.15f, time, reactive, deepCol, midCol, highCol, blueCol, emberCol, 0.85f, 1.0f, 1.0f);
                }
                else
                {
                    // Bottom strip = black L2 polymer contrast reference
                    if (v > 0.78f)
                    {
                        float cy = (v - 0.89f) / 0.11f;
                        float nz = (float)Math.Sqrt(Math.Max(0.05f, 1f - cy * cy));
                        Vec3 n = new Vec3(0f, cy * 0.8f, nz).Normalize();
                        float diff = Math.Max(0f, Vec3.Dot(n, lightDir));
                        float spec = (float)Math.Pow(Math.Max(0f, Vec3.Dot(n, halfDir)), 28f) * 0.25f;
                        float val = 0.06f + 0.05f * diff + spec;
                        outCol = new Vec3(val * 0.96f, val, val * 1.06f);
                    }
                    else
                    {
                        // Simulate glossy rounded receiver tube: left side R=0.0, right side R=2.0
                        float cylY = (v / 0.78f) * 2f - 1f;
                        float nz = (float)Math.Sqrt(Math.Max(0.04f, 1f - cylY * cylY * 0.88f));
                        Vec3 n = new Vec3(0f, -cylY * 0.93f, nz).Normalize();
                        float ndv = Math.Max(0.02f, Vec3.Dot(n, viewDir));
                        float localR = u < 0.5f ? 0.0f : 2.0f;

                        // Subtle rivet/groove AO lines like rifle receiver
                        float rib = 1f - 0.22f * SmoothStepF(0.015f, 0.0f, Math.Abs(cylY + 0.35f)) - 0.22f * SmoothStepF(0.015f, 0.0f, Math.Abs(cylY - 0.35f));
                        float ao = (0.72f + 0.28f * nz) * rib;
                        Vec3 baseCol = EvalMode8Pixel(rgba, res, u * 1.35f, v * 1.05f + n.Y * 0.03f, time, localR, deepCol, midCol, highCol, blueCol, emberCol, ndv, ao, 1.0f);

                        // Glossy clearcoat reflection streak (Smoothness ~0.88)
                        float spec = (float)Math.Pow(Math.Max(0f, Vec3.Dot(n, halfDir)), 52f) * 0.62f;
                        float skyStreak = SmoothStepF(0.35f, 0.92f, n.Y) * 0.22f;
                        outCol = Vec3.Clamp01(baseCol + new Vec3(0.95f, 0.96f, 1.0f) * (spec + skyStreak));

                        // Thin vertical divider line between R=0.0 and R=2.0
                        if (Math.Abs(px - pw / 2) <= 1) outCol = new Vec3(0.1f, 0.1f, 0.12f);
                    }
                }

                int dst = ((oy + py) * sheetW + (ox + px)) * 4;
                sheet[dst + 0] = (byte)Math.Round(outCol.X * 255f);
                sheet[dst + 1] = (byte)Math.Round(outCol.Y * 255f);
                sheet[dst + 2] = (byte)Math.Round(outCol.Z * 255f);
                sheet[dst + 3] = 255;
            }
        });
    }

    private static void SaveRgbaPng(byte[] rgba, int w, int h, string path)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            var rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] bgra = new byte[w * h * 4];
            for (int i = 0; i < w * h; i++)
            {
                int o = i * 4;
                bgra[o + 0] = rgba[o + 2]; // B
                bgra[o + 1] = rgba[o + 1]; // G
                bgra[o + 2] = rgba[o + 0]; // R
                bgra[o + 3] = rgba[o + 3]; // A
            }
            Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
'@

[DarkMatterGenerator]::Generate($Size, $Ssaa, $PreviewOnly.IsPresent, $resolvedOutDir, $PreviewDir)
