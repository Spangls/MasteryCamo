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

    private static double EvalPrimaryHeight(double u, double v)
    {
        double wx = TorusFbm(u, v, 1, 1, 0.42, 1, 101) * 0.14;
        double wy = TorusFbm(u, v, 1, 1, 0.42, 1, 202) * 0.14;
        double h = TorusFbm(u + wx, v + wy, 1, 1, 0.46, 1, 521);
        return Clamp01(h * 0.5 + 0.5);
    }

    private static double EvalSecondaryHeight(double u, double v)
    {
        double wx = TorusFbm(u, v, 1, 1, 0.42, 1, 1103) * 0.14;
        double wy = TorusFbm(u, v, 1, 1, 0.42, 1, 1217) * 0.14;
        double h = TorusFbm(u + wx, v + wy, 1, 1, 0.48, 1, 1301);
        return Clamp01(h * 0.5 + 0.5);
    }

    private static void EvaluateSample(
        double u,
        double v,
        int size,
        out double pr, out double pg, out double pb,
        out double sr, out double sg, out double sb, out double sa)
    {
        double eps = 1.0 / size;

        // --- 1. PRIMARY: Clean 2-3 center concentric MW2019 Damascus (dense 7-10+ parallel thin lines) ---
        double hP = EvalPrimaryHeight(u, v);
        double dhPu = (EvalPrimaryHeight(u + eps, v) - hP) * size;
        double dhPv = (EvalPrimaryHeight(u, v + eps) - hP) * size;
        double gradP = Math.Sqrt(dhPu * dhPu + dhPv * dhPv);

        const double cyclesP = 58.0;
        double phaseP = hP * cyclesP;
        double cycP = phaseP - Math.Floor(phaseP);
        double aaP = Clamp(gradP * cyclesP / size * 1.15, 0.014, 0.12);

        // Sweeping ~50/50 cobalt-royal blue and royal purple-indigo balance
        double shiftRaw = TorusFbm(u, v, 1, 1, 0.52, 1, 709) * 0.5 + 0.5;
        double timascusShift = SmoothStep(0.40, 0.60, shiftRaw);
        double grain = TorusFbm(u, v, 4, 4, 4.5, 2, 991) * 0.015;

        // Metallic blue/purple base (#1040E0 -> #1E72FF vs #361AC8 -> #5C24DE)
        double deepR = Lerp(0.063, 0.212, timascusShift);
        double deepG = Lerp(0.251, 0.102, timascusShift);
        double deepB = Lerp(0.878, 0.784, timascusShift);

        double highR = Lerp(0.118, 0.361, timascusShift);
        double highG = Lerp(0.447, 0.141, timascusShift);
        double highB = Lerp(1.000, 0.871, timascusShift);

        double dBlueCenter = PeriodicDist(cycP, 0.35);
        double blueWave = Clamp01(1.0 - dBlueCenter / 0.38);
        MixColor(deepR, deepG, deepB, highR, highG, highB, Math.Pow(blueWave, 0.85), out pr, out pg, out pb);

        // Narrow bright azure-blue ridge sheen across the blue field
        double azureRidge = 1.0 - SmoothStep(0.04, 0.15, dBlueCenter);
        MixColor(pr, pg, pb, 0.157, 0.659, 1.000, azureRidge * Lerp(0.55, 0.15, timascusShift), out pr, out pg, out pb);

        // Crisp concentric vermilion/orange-red ribbons (~26% of cycle, centered at 0.84)
        double dRed = PeriodicDist(cycP, 0.84);
        double redMask = 1.0 - SmoothStep(0.13 - aaP, 0.13 + aaP, dRed);
        double redCore = Clamp01(1.0 - dRed / 0.13);
        double rr, rg, rb;
        MixColor(0.902, 0.267, 0.118, 1.000, 0.369, 0.173, Math.Pow(redCore, 0.70), out rr, out rg, out rb);
        MixColor(pr, pg, pb, rr, rg, rb, redMask, out pr, out pg, out pb);

        // Razor-thin dark indigo boundary line along red/blue contour transitions
        double edgeBand = 1.0 - SmoothStep(0.0, aaP * 1.4, Math.Abs(dRed - 0.13));
        MixColor(pr, pg, pb, 0.031, 0.047, 0.133, edgeBand * 0.85, out pr, out pg, out pb);

        pr += grain; pg += grain; pb += grain;

        // --- 2. SECONDARY: Pure Classic Blue Metallic Contour Stripes on Sharp Transparent Alpha ---
        double hS = EvalSecondaryHeight(u, v);
        double dhSu = (EvalSecondaryHeight(u + eps, v) - hS) * size;
        double dhSv = (EvalSecondaryHeight(u, v + eps) - hS) * size;
        double gradS = Math.Sqrt(dhSu * dhSu + dhSv * dhSv);

        const double cyclesS = 62.0;
        double phaseS = hS * cyclesS;
        double cycS = phaseS - Math.Floor(phaseS);
        double aaS = Clamp(gradS * cyclesS / size * 1.15, 0.015, 0.12);

        double dBlueS = PeriodicDist(cycS, 0.50);
        sa = 1.0 - SmoothStep(0.21 - aaS, 0.21 + aaS, dBlueS);
        double blueCoreS = Clamp01(1.0 - dBlueS / 0.21);

        // Pure classic Paint blue (#0028C8 edge -> #004CFF core -> #2672FF highlight); bleed pure blue RGB in alpha=0 against mip halos
        MixColor(0.000, 0.157, 0.784, 0.000, 0.298, 1.000, Math.Pow(blueCoreS, 0.75), out sr, out sg, out sb);
        double specCrestS = 1.0 - SmoothStep(0.0, 0.070, dBlueS);
        MixColor(sr, sg, sb, 0.149, 0.447, 1.000, specCrestS * 0.72, out sr, out sg, out sb);
        MixColor(0.000, 0.235, 0.902, sr, sg, sb, sa, out sr, out sg, out sb);

        sr += grain * 0.6; sg += grain * 0.6; sb += grain;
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
                double sumSr = 0.0, sumSg = 0.0, sumSb = 0.0, sumSa = 0.0;

                for (int s = 0; s < 4; s++)
                {
                    double u = (x + 0.5 + offX[s]) / size;
                    double v = (y + 0.5 + offY[s]) / size;
                    double pr, pg, pb, sr, sg, sb, sa;
                    EvaluateSample(u, v, size, out pr, out pg, out pb, out sr, out sg, out sb, out sa);
                    sumPr += pr; sumPg += pg; sumPb += pb;
                    sumSr += sr; sumSg += sg; sumSb += sb; sumSa += sa;
                }

                int idx = rowOffset + x * 4;
                primaryBytes[idx + 0] = ToByte(sumPb * 0.25);
                primaryBytes[idx + 1] = ToByte(sumPg * 0.25);
                primaryBytes[idx + 2] = ToByte(sumPr * 0.25);
                primaryBytes[idx + 3] = 255;

                secondaryBytes[idx + 0] = ToByte(sumSb * 0.25);
                secondaryBytes[idx + 1] = ToByte(sumSg * 0.25);
                secondaryBytes[idx + 2] = ToByte(sumSr * 0.25);
                secondaryBytes[idx + 3] = ToByte(sumSa * 0.25);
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
