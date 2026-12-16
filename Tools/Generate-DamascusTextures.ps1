param(
    [int]$Size = 1024,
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

public static class DamascusGenerator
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

    private static double Clamp01(double x)
    {
        return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x);
    }

    private static double SmoothStep(double edge0, double edge1, double x)
    {
        double t = Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3.0 - 2.0 * t);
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
            amp *= 0.45;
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

    private static void EvaluateSample(
        double u,
        double v,
        out double pr, out double pg, out double pb,
        out double sr, out double sg, out double sb)
    {
        double wx1 = TorusFbm(u, v, 1, 1, 1.12, 2, 101) * 0.13;
        double wy1 = TorusFbm(u, v, 1, 1, 1.12, 2, 202) * 0.10;

        double u1 = u + wx1;
        double v1 = v + wy1;

        double wx2 = TorusFbm(u1, v1, 1, 2, 1.95, 1, 307) * 0.036;
        double wy2 = TorusFbm(u1, v1, 1, 2, 1.95, 1, 409) * 0.025;

        double u2 = u1 + wx2;
        double v2 = v1 + wy2;

        double h = Clamp01(TorusFbm(u2, v2, 1, 3, 1.60, 2, 521) * 0.5 + 0.5);

        double shiftRaw = TorusFbm(u, v, 1, 1, 1.35, 2, 709) * 0.5 + 0.5;
        double timascusShift = SmoothStep(0.32, 0.78, shiftRaw);

        double redRaw = TorusFbm(u + 0.17, v - 0.11, 1, 1, 1.30, 2, 853) * 0.5 + 0.5;
        double redField = SmoothStep(0.16, 0.66, redRaw);

        double grain = TorusFbm(u, v, 4, 4, 4.5, 2, 991) * 0.018;

        // --- PRIMARY (MW2019 Cobalt / Indigo-Violet / Vermilion Timascus) ---
        double phaseP = h * 8.2;
        double cycP = phaseP - Math.Floor(phaseP);

        double blueDeepR = Lerp(0.050, 0.155, timascusShift);
        double blueDeepG = Lerp(0.195, 0.075, timascusShift);
        double blueDeepB = Lerp(0.710, 0.560, timascusShift);

        double blueCrestR = Lerp(0.145, 0.380, timascusShift);
        double blueCrestG = Lerp(0.620, 0.165, timascusShift);
        double blueCrestB = Lerp(0.950, 0.790, timascusShift);

        double blueGrad = Math.Sin(Clamp01(cycP / 0.68) * Math.PI);
        MixColor(blueDeepR, blueDeepG, blueDeepB, blueCrestR, blueCrestG, blueCrestB, Math.Pow(blueGrad, 0.85), out pr, out pg, out pb);

        double cyanHighlight = SmoothStep(0.22, 0.34, cycP) * (1.0 - SmoothStep(0.36, 0.50, cycP));
        MixColor(pr, pg, pb, 0.25, 0.82, 0.98, cyanHighlight * (1.0 - timascusShift * 0.50) * 0.42, out pr, out pg, out pb);

        double grooveA = SmoothStep(0.56, 0.63, cycP) * (1.0 - SmoothStep(0.64, 0.71, cycP));
        double grooveB = SmoothStep(0.90, 0.96, cycP) + (1.0 - SmoothStep(0.0, 0.07, cycP));
        double groove = Clamp01(grooveA * 0.88 + grooveB * 0.82);
        MixColor(pr, pg, pb, 0.03, 0.05, 0.15, groove, out pr, out pg, out pb);

        double ribbonMask = SmoothStep(0.63, 0.69, cycP) * (1.0 - SmoothStep(0.89, 0.95, cycP));
        double ribbonCore = Math.Sin(Clamp01((cycP - 0.64) / 0.28) * Math.PI);
        double redStrength = ribbonMask * Lerp(0.58, 1.0, redField);

        double rr, rg, rb;
        MixColor(0.64, 0.08, 0.17, 0.97, 0.36, 0.15, Math.Pow(ribbonCore, 0.65), out rr, out rg, out rb);
        MixColor(pr, pg, pb, rr, rg, rb, redStrength, out pr, out pg, out pb);

        pr += grain; pg += grain; pb += grain * 1.1;

        // --- SECONDARY (MW2019 Dark Steel-Blue / Midnight Navy Topographic Attachments) ---
        double phaseS = h * 9.8;
        double cycS = phaseS - Math.Floor(phaseS);

        double lineWave = SmoothStep(0.30, 0.50, cycS) * (1.0 - SmoothStep(0.76, 0.95, cycS));
        double ridgePeak = SmoothStep(0.53, 0.64, cycS) * (1.0 - SmoothStep(0.67, 0.79, cycS));

        MixColor(0.032, 0.055, 0.125, 0.095, 0.220, 0.405, lineWave, out sr, out sg, out sb);
        MixColor(sr, sg, sb, 0.255, 0.495, 0.760, ridgePeak * 0.85, out sr, out sg, out sb);

        sr += grain * 0.7; sg += grain * 0.8; sb += grain;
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
                    EvaluateSample(u, v, out pr, out pg, out pb, out sr, out sg, out sb);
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
            "Generated {0}x{0} Damascus textures (2x2 SSAA). Max wrap delta vs interior delta: primary={1}/{2}, secondary={3}/{4}",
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

$primaryOut = Join-Path $resolvedOutDir 'damascus_primary.png'
$secondaryOut = Join-Path $resolvedOutDir 'damascus_secondary.png'
[DamascusGenerator]::Generate($Size, $primaryOut, $secondaryOut)
Write-Output "Saved: $primaryOut"
Write-Output "Saved: $secondaryOut"
