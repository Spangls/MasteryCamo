param(
    [int]$Size = 2048,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos')
)

$ErrorActionPreference = 'Stop'
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class PlatinumGenerator
{
    private const double TwoPi = Math.PI * 2.0;

    private static double Fade(double t)
    {
        return t * t * t * (t * (t * 6.0 - 15.0) + 10.0);
    }

    private static double Lerp(double a, double b, double t)
    {
        return a + (b - a) * t;
    }

    private static double Clamp(double x, double min, double max)
    {
        return x < min ? min : (x > max ? max : x);
    }

    private static double Clamp01(double x)
    {
        return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x);
    }

    private static double SmoothStep(double edge0, double edge1, double x)
    {
        double denom = edge1 - edge0;
        if (Math.Abs(denom) < 1e-9)
            return x >= edge1 ? 1.0 : 0.0;
        double t = Clamp01((x - edge0) / denom);
        return t * t * (3.0 - 2.0 * t);
    }

    private static double PeriodicDist(double cyc, double center)
    {
        double d = Math.Abs(cyc - center);
        return d > 0.5 ? 1.0 - d : d;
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
        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        int z0 = (int)Math.Floor(z);
        int w0 = (int)Math.Floor(w);

        double fx = Fade(x - x0);
        double fy = Fade(y - y0);
        double fz = Fade(z - z0);
        double fw = Fade(w - w0);

        int x1 = x0 + 1;
        int y1 = y0 + 1;
        int z1 = z0 + 1;
        int w1 = w0 + 1;

        double c000 = Lerp(Hash01(x0, y0, z0, w0, seed), Hash01(x1, y0, z0, w0, seed), fx);
        double c100 = Lerp(Hash01(x0, y1, z0, w0, seed), Hash01(x1, y1, z0, w0, seed), fx);
        double c010 = Lerp(Hash01(x0, y0, z1, w0, seed), Hash01(x1, y0, z1, w0, seed), fx);
        double c110 = Lerp(Hash01(x0, y1, z1, w0, seed), Hash01(x1, y1, z1, w0, seed), fx);

        double c001 = Lerp(Hash01(x0, y0, z0, w1, seed), Hash01(x1, y0, z0, w1, seed), fx);
        double c101 = Lerp(Hash01(x0, y1, z0, w1, seed), Hash01(x1, y1, z0, w1, seed), fx);
        double c011 = Lerp(Hash01(x0, y0, z1, w1, seed), Hash01(x1, y0, z1, w1, seed), fx);
        double c111 = Lerp(Hash01(x0, y1, z1, w1, seed), Hash01(x1, y1, z1, w1, seed), fx);

        double d00 = Lerp(c000, c100, fy);
        double d10 = Lerp(c010, c110, fy);
        double d01 = Lerp(c001, c101, fy);
        double d11 = Lerp(c011, c111, fy);

        double e0 = Lerp(d00, d10, fz);
        double e1 = Lerp(d01, d11, fz);

        return Lerp(e0, e1, fw) * 2.0 - 1.0;
    }

    private static double TorusFbm(double u, double v, int kU, int kV, double radius, int octaves, int seed)
    {
        double ax = TwoPi * kU * u;
        double ay = TwoPi * kV * v;
        double cx = Math.Cos(ax);
        double sx = Math.Sin(ax);
        double cy = Math.Cos(ay);
        double sy = Math.Sin(ay);

        double sum = 0.0;
        double amp = 1.0;
        double norm = 0.0;
        double r = radius;

        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise4D(r * cx, r * sx, r * cy, r * sy, seed + i * 97);
            norm += amp;
            amp *= 0.48;
            r *= 1.95;
        }

        return sum / norm;
    }

    private static void MixColor(double rA, double gA, double bA, double rB, double gB, double bB, double t, out double r, out double g, out double b)
    {
        r = rA + (rB - rA) * t;
        g = gA + (gB - gA) * t;
        b = bA + (bB - bA) * t;
    }

    private static byte ToByte(double v)
    {
        int iv = (int)Math.Round(Clamp01(v) * 255.0);
        return (byte)(iv < 0 ? 0 : (iv > 255 ? 255 : iv));
    }

    private static double EvalPrimaryHeight(double u, double v)
    {
        double wx = TorusFbm(u, v, 3, 3, 0.85, 2, 211) * 0.10;
        double wy = TorusFbm(u, v, 3, 3, 0.85, 2, 313) * 0.10;
        double wx2 = TorusFbm(u + wx, v + wy, 5, 5, 0.65, 2, 419) * 0.045;
        double wy2 = TorusFbm(u + wx, v + wy, 5, 5, 0.65, 2, 509) * 0.045;
        double h = TorusFbm(u + wx + wx2, v + wy + wy2, 5, 5, 0.95, 2, 617);
        return Clamp01(h * 0.5 + 0.5);
    }

    private static double EvalSecondaryHeight(double u, double v)
    {
        double wx = TorusFbm(u, v, 1, 1, 0.72, 2, 1409) * 0.18;
        double wy = TorusFbm(u, v, 1, 1, 0.72, 2, 1511) * 0.18;
        double wx2 = TorusFbm(u + wx, v + wy, 2, 2, 1.05, 1, 1607) * 0.065;
        double wy2 = TorusFbm(u + wx, v + wy, 2, 2, 1.05, 1, 1709) * 0.065;
        double h = TorusFbm(u + wx + wx2, v + wy + wy2, 2, 2, 0.86, 2, 1801);
        return Clamp01(h * 0.5 + 0.5);
    }

    private static void EvaluateSample(
        double u,
        double v,
        int size,
        out double pr, out double pg, out double pb,
        out double sr, out double sg, out double sb)
    {
        double eps = 1.0 / size;

        // --- 1. PRIMARY: Platinum organic etched contour waves (silver-platinum tones) ---
        double hP = EvalPrimaryHeight(u, v);
        double dhPu = (EvalPrimaryHeight(u + eps, v) - hP) * size;
        double dhPv = (EvalPrimaryHeight(u, v + eps) - hP) * size;
        double gradP = Math.Sqrt(dhPu * dhPu + dhPv * dhPv);

        double regionBlend = TorusFbm(u, v, 2, 2, 0.72, 2, 733) * 0.5 + 0.5;
        double brushed = TorusFbm(u, v, 4, 24, 2.8, 2, 887) * 0.011;
        double microGrain = TorusFbm(u, v, 8, 8, 4.2, 2, 997) * 0.008;

        // Soft organic camo island tones (#B0B8C4 satin silver <-> #D2D9E3 mid <-> #ECEFF4 bright platinum)
        double islandMask = SmoothStep(0.42, 0.56, hP);
        double deepIsland = SmoothStep(0.24, 0.42, hP);
        double baseR, baseG, baseB;
        MixColor(0.690, 0.722, 0.769, 0.808, 0.835, 0.875, deepIsland, out baseR, out baseG, out baseB);
        MixColor(baseR, baseG, baseB, 0.910, 0.929, 0.955, islandMask * 0.80, out baseR, out baseG, out baseB);

        // Regional polish shift so patches breathe between satin-silver and bright platinum
        double regionPolish = SmoothStep(0.35, 0.68, regionBlend);
        MixColor(baseR, baseG, baseB, 0.935, 0.949, 0.969, regionPolish * 0.35, out pr, out pg, out pb);

        // Finer nested organic etched topographic contour lines tracing the camo islands
        const double cyclesP = 18.0;
        double phaseP = hP * cyclesP;
        double cycP = phaseP - Math.Floor(phaseP);
        double aaP = Clamp(gradP * cyclesP / size * 1.15, 0.016, 0.14);

        double dLineP = PeriodicDist(cycP, 0.50);
        double lineMask = 1.0 - SmoothStep(0.085 - aaP, 0.085 + aaP, dLineP);
        double bevelMask = 1.0 - SmoothStep(0.085, 0.19 + aaP, dLineP);

        // Subtle bright highlight edge along etched grooves, then satin-silver contour line
        MixColor(pr, pg, pb, 0.953, 0.965, 0.980, bevelMask * 0.38, out pr, out pg, out pb);
        MixColor(pr, pg, pb, 0.615, 0.651, 0.706, lineMask * 0.72, out pr, out pg, out pb);

        pr += brushed + microGrain;
        pg += brushed + microGrain;
        pb += brushed + microGrain * 1.1;

        // --- 2. SECONDARY: Dead matte-black base (#0B0C0E) + glossy charcoal-black metallic Damascus stripes (#1E2127..#313640) ---
        double hS = EvalSecondaryHeight(u, v);
        double dhSu = (EvalSecondaryHeight(u + eps, v) - hS) * size;
        double dhSv = (EvalSecondaryHeight(u, v + eps) - hS) * size;
        double gradS = Math.Sqrt(dhSu * dhSu + dhSv * dhSv);

        const double cyclesS = 34.0;
        double phaseS = hS * cyclesS;
        double cycS = phaseS - Math.Floor(phaseS);
        double aaS = Clamp(gradS * cyclesS / size * 1.15, 0.015, 0.12);

        double widthMod = TorusFbm(u, v, 1, 1, 0.95, 1, 1933) * 0.5 + 0.5;
        double halfWidth = Lerp(0.185, 0.245, SmoothStep(0.25, 0.75, widthMod));

        double dStripe = PeriodicDist(cycS, 0.50);
        double stripeMask = 1.0 - SmoothStep(halfWidth - aaS, halfWidth + aaS, dStripe);
        double stripeCore = Clamp01(1.0 - dStripe / halfWidth);

        // Strictly dead matte base: #0B0C0E (max channel 14/255 = 0.055 < shader threshold 0.065)
        const double matteR = 0.043;
        const double matteG = 0.047;
        const double matteB = 0.055;

        // Dark charcoal-black metallic gloss stripes (#1E2127 -> #262A32 -> #313640; peakCh > 0.145)
        double stR, stG, stB;
        MixColor(0.118, 0.129, 0.153, 0.149, 0.165, 0.196, Math.Pow(stripeCore, 0.72), out stR, out stG, out stB);
        double crest = 1.0 - SmoothStep(0.0, halfWidth * 0.36, dStripe);
        MixColor(stR, stG, stB, 0.192, 0.212, 0.251, crest * 0.68, out stR, out stG, out stB);

        MixColor(matteR, matteG, matteB, stR, stG, stB, stripeMask, out sr, out sg, out sb);

        // Keep matte base strictly beneath 0.065 while giving metallic bands subtle brushed texture
        sr += microGrain * 0.30 * stripeMask;
        sg += microGrain * 0.30 * stripeMask;
        sb += microGrain * 0.34 * stripeMask;
    }

    public static void Generate(int size, string primaryPath, string secondaryPath)
    {
        int stride = size * 4;
        byte[] primaryBytes = new byte[size * stride];
        byte[] secondaryBytes = new byte[size * stride];

        double[] offX = { -0.25, 0.25, -0.25, 0.25 };
        double[] offY = { -0.25, -0.25, 0.25, 0.25 };

        Parallel.For(0, size, y =>
        {
            int rowOffset = y * stride;

            for (int x = 0; x < size; x++)
            {
                double sumPr = 0.0, sumPg = 0.0, sumPb = 0.0;
                double sumSr = 0.0, sumSg = 0.0, sumSb = 0.0;

                for (int s = 0; s < 4; s++)
                {
                    double u = (x + 0.5 + offX[s]) / size;
                    double v = (y + 0.5 + offY[s]) / size;
                    double pr, pg, pb, sr, sg, sb;
                    EvaluateSample(u, v, size, out pr, out pg, out pb, out sr, out sg, out sb);
                    sumPr += pr; sumPg += pg; sumPb += pb;
                    sumSr += sr; sumSg += sg; sumSb += sb;
                }

                int idx = rowOffset + x * 4;
                primaryBytes[idx + 0] = ToByte(sumPb * 0.25);
                primaryBytes[idx + 1] = ToByte(sumPg * 0.25);
                primaryBytes[idx + 2] = ToByte(sumPr * 0.25);
                primaryBytes[idx + 3] = 255;

                secondaryBytes[idx + 0] = ToByte(sumSb * 0.25);
                secondaryBytes[idx + 1] = ToByte(sumSg * 0.25);
                secondaryBytes[idx + 2] = ToByte(sumSr * 0.25);
                secondaryBytes[idx + 3] = 255;
            }
        });

        SavePng(size, primaryBytes, primaryPath);
        SavePng(size, secondaryBytes, secondaryPath);

        int wrapP, interiorP;
        ComputeSeamStats(size, primaryBytes, out wrapP, out interiorP);
        int wrapS, interiorS;
        ComputeSeamStats(size, secondaryBytes, out wrapS, out interiorS);
        Console.WriteLine(string.Format(
            "Generated {0}x{0} Platinum textures (2x2 SSAA, 100% opaque). Max wrap delta vs interior delta: primary={1}/{2}, secondary={3}/{4}",
            size, wrapP, interiorP, wrapS, interiorS));
    }

    private static void ComputeSeamStats(int size, byte[] bgra, out int maxWrapDelta, out int maxInteriorDelta)
    {
        int stride = size * 4;
        maxWrapDelta = 0;
        maxInteriorDelta = 0;

        for (int y = 0; y < size; y++)
        {
            int left = y * stride;
            int right = y * stride + (size - 1) * 4;
            int midA = y * stride + (size / 2) * 4;
            int midB = y * stride + (size / 2 + 1) * 4;
            for (int c = 0; c < 3; c++)
            {
                int dw = Math.Abs(bgra[left + c] - bgra[right + c]);
                if (dw > maxWrapDelta) maxWrapDelta = dw;
                int di = Math.Abs(bgra[midA + c] - bgra[midB + c]);
                if (di > maxInteriorDelta) maxInteriorDelta = di;
            }
        }

        for (int x = 0; x < size; x++)
        {
            int top = x * 4;
            int bottom = (size - 1) * stride + x * 4;
            int midA = (size / 2) * stride + x * 4;
            int midB = (size / 2 + 1) * stride + x * 4;
            for (int c = 0; c < 3; c++)
            {
                int dw = Math.Abs(bgra[top + c] - bgra[bottom + c]);
                if (dw > maxWrapDelta) maxWrapDelta = dw;
                int di = Math.Abs(bgra[midA + c] - bgra[midB + c]);
                if (di > maxInteriorDelta) maxInteriorDelta = di;
            }
        }
    }

    private static void SavePng(int size, byte[] bgra, string path)
    {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            var rect = new Rectangle(0, 0, size, size);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
'@

$primaryOut = Join-Path $resolvedOutDir 'platinum_primary.png'
$secondaryOut = Join-Path $resolvedOutDir 'platinum_secondary.png'
[PlatinumGenerator]::Generate($Size, $primaryOut, $secondaryOut)
Write-Output "Saved: $primaryOut"
Write-Output "Saved: $secondaryOut"
