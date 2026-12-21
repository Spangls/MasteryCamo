param(
    [int]$Size = 2048,
    [string]$Variant = 'J',
    [switch]$PreviewOnly,
    [switch]$SecondaryOnly,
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

public static class PlatinumMW4Generator
{
    private const double TwoPi = Math.PI * 2.0;

    private struct Nucleus
    {
        public double Cx, Cy;
        public double Amp;
        public double Rx, Ry;
        public double Angle;
        public double Sharpness;
    }

    private struct VariantParams
    {
        public string Name;
        public int Seed;
        public double FlowAngleDeg;
        public double StretchX;
        public double StretchY;
        public double Warp1Amp;
        public int Warp1KU, Warp1KV;
        public double Warp1Radius;
        public double Warp2Amp;
        public int Warp2KU, Warp2KV;
        public double Warp2Radius;
        public double ContourFreq;
        public double GradNormWeight;
        public double RibbonDuty;
        public double EdgeSoftness;
        public double HarmonicWaveAmp;
        public int HarmonicWaveKU, HarmonicWaveKV;
        public double ValleyDimpleFreq;
        public double ValleyDimpleDepth;
        public Nucleus[] Nuclei;
    }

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

    private static double Frac(double x)
    {
        return x - Math.Floor(x);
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
        double freq = radius;

        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise4D(cx * freq, sx * freq, cy * freq, sy * freq, seed + i * 97);
            norm += amp;
            amp *= 0.45;
            freq *= 2.0;
        }
        return sum / norm;
    }

    private static double EvalPeriodicNucleus(double u, double v, Nucleus n)
    {
        double cosA = Math.Cos(n.Angle);
        double sinA = Math.Sin(n.Angle);
        double sum = 0.0;
        double invRx2 = 1.0 / (n.Rx * n.Rx);
        double invRy2 = 1.0 / (n.Ry * n.Ry);

        for (int ox = -1; ox <= 1; ox++)
        {
            double dx = (u - n.Cx) + ox;
            for (int oy = -1; oy <= 1; oy++)
            {
                double dy = (v - n.Cy) + oy;
                double rx = dx * cosA + dy * sinA;
                double ry = -dx * sinA + dy * cosA;
                double d2 = rx * rx * invRx2 + ry * ry * invRy2;
                if (d2 < 12.0)
                {
                    double g = Math.Exp(-d2);
                    if (Math.Abs(n.Sharpness - 1.0) > 0.01)
                        g = Math.Pow(g, n.Sharpness);
                    sum += g;
                }
            }
        }
        return n.Amp * sum;
    }

    private static VariantParams GetVariant(string variant)
    {
        // Variant J contour geometry + fine shallow diamond-knurl micro-indents (f=256 -> 16 px/cell at 4096)
        return new VariantParams
        {
            Name = string.IsNullOrWhiteSpace(variant) ? "J" : variant.Trim().ToUpperInvariant(),
            Seed = 8821,
            FlowAngleDeg = -10.0,
            StretchX = 1.38,
            StretchY = 1.0,
            Warp1Amp = 0.095,
            Warp1KU = 1,
            Warp1KV = 1,
            Warp1Radius = 0.78,
            Warp2Amp = 0.024,
            Warp2KU = 2,
            Warp2KV = 2,
            Warp2Radius = 1.08,
            ContourFreq = 7.4,
            GradNormWeight = 0.42,
            RibbonDuty = 0.36,
            EdgeSoftness = 0.130,
            HarmonicWaveAmp = 0.48,
            HarmonicWaveKU = 1,
            HarmonicWaveKV = 2,
            ValleyDimpleFreq = 256.0,
            ValleyDimpleDepth = 0.11,
            Nuclei = new[]
            {
                new Nucleus { Cx = 0.74, Cy = 0.26, Amp =  1.25, Rx = 0.16, Ry = 0.10, Angle = -0.45, Sharpness = 0.90 },
                new Nucleus { Cx = 0.40, Cy = 0.20, Amp =  0.78, Rx = 0.28, Ry = 0.10, Angle =  0.18, Sharpness = 1.00 },
                new Nucleus { Cx = 0.28, Cy = 0.68, Amp = -1.05, Rx = 0.26, Ry = 0.12, Angle =  0.25, Sharpness = 0.95 },
                new Nucleus { Cx = 0.14, Cy = 0.34, Amp = -0.68, Rx = 0.22, Ry = 0.11, Angle = -0.35, Sharpness = 1.05 },
                new Nucleus { Cx = 0.80, Cy = 0.72, Amp =  0.75, Rx = 0.29, Ry = 0.11, Angle = -0.15, Sharpness = 1.00 },
                new Nucleus { Cx = 0.56, Cy = 0.52, Amp =  0.58, Rx = 0.14, Ry = 0.09, Angle =  0.48, Sharpness = 1.15 }
            }
        };
    }

    private static double EvalScalarField(double u, double v, VariantParams p)
    {
        double w1x = TorusFbm(u, v, p.Warp1KU, p.Warp1KV, p.Warp1Radius, 2, p.Seed + 11);
        double w1y = TorusFbm(u, v, p.Warp1KU, p.Warp1KV, p.Warp1Radius, 2, p.Seed + 23);
        double u1 = Frac(u + w1x * p.Warp1Amp * p.StretchX);
        double v1 = Frac(v + w1y * p.Warp1Amp * p.StretchY);

        double w2x = TorusFbm(u1, v1, p.Warp2KU, p.Warp2KV, p.Warp2Radius, 2, p.Seed + 41);
        double w2y = TorusFbm(u1, v1, p.Warp2KU, p.Warp2KV, p.Warp2Radius, 2, p.Seed + 59);

        double uw = Frac(u1 + w2x * p.Warp2Amp);
        double vw = Frac(v1 + w2y * p.Warp2Amp);

        double field = 0.0;
        for (int i = 0; i < p.Nuclei.Length; i++)
        {
            field += EvalPeriodicNucleus(uw, vw, p.Nuclei[i]);
        }

        if (p.HarmonicWaveAmp > 0.001)
        {
            double ang = p.FlowAngleDeg * Math.PI / 180.0;
            double h1 = Math.Sin(TwoPi * (p.HarmonicWaveKU * uw + p.HarmonicWaveKV * vw + 0.18 * Math.Sin(TwoPi * uw) * Math.Cos(ang)));
            double h2 = 0.42 * Math.Cos(TwoPi * (uw - 2 * vw + 0.10 * Math.Cos(TwoPi * vw)));
            field += p.HarmonicWaveAmp * (h1 + h2);
        }

        return field;
    }

    private static void EvalContour(double u, double v, VariantParams p, out double ribbonMask, out double ribbonHeight)
    {
        double eps = 1.0 / 2048.0;
        double f0 = EvalScalarField(u, v, p);
        double fx = (EvalScalarField(Frac(u + eps), v, p) - EvalScalarField(Frac(u - eps), v, p)) / (2.0 * eps);
        double fy = (EvalScalarField(u, Frac(v + eps), p) - EvalScalarField(u, Frac(v - eps), p)) / (2.0 * eps);
        double gradMag = Math.Sqrt(fx * fx + fy * fy);

        double phase = f0 * p.ContourFreq;
        double tri = Math.Abs(2.0 * Frac(phase) - 1.0);

        double normGrad = Math.Max(gradMag, 0.9);
        double slopeScale = Lerp(1.0, 4.2 / normGrad, p.GradNormWeight);
        slopeScale = Clamp(slopeScale, 0.55, 1.55);

        double saddleDamp = SmoothStep(0.25, 1.35, gradMag);
        double duty = p.RibbonDuty * Lerp(0.45, 1.0, saddleDamp);

        double edgeSoft = p.EdgeSoftness * slopeScale;
        double threshold = 1.0 - duty;

        ribbonMask = SmoothStep(threshold - edgeSoft, threshold + edgeSoft * 0.65, tri);
        double crown = SmoothStep(threshold - edgeSoft, 1.0, tri);
        ribbonHeight = Math.Pow(crown, 0.65);
    }

    private static void EvalValleyDimples(double u, double v, VariantParams p, out double pit, out double surface, out double fineGrain)
    {
        // Integer-periodic 45-degree fine shallow diamond-knurl micro-indents
        double f = Math.Round(p.ValleyDimpleFreq);
        double j1 = TorusFbm(u, v, 8, 8, 1.2, 2, p.Seed + 501) * 0.10;
        double j2 = TorusFbm(u, v, 8, 8, 1.2, 2, p.Seed + 601) * 0.10;

        double a = f * (u + v) + j1;
        double b = f * (u - v) + j2;
        double fa = Frac(a) - 0.5;
        double fb = Frac(b) - 0.5;

        double d = Math.Pow(Math.Pow(Math.Abs(fa), 2.4) + Math.Pow(Math.Abs(fb), 2.4), 1.0 / 2.4);
        pit = 1.0 - SmoothStep(0.08, 0.42, d);
        fineGrain = 0.5 + 0.5 * TorusFbm(u, v, 36, 36, 1.5, 2, p.Seed + 701);
        surface = Clamp01(0.90 * (1.0 - pit) + 0.10 * fineGrain);
    }

    private static double EvalForgedMetalPatina(double u, double v, VariantParams p)
    {
        double lowCloud = TorusFbm(u, v, 2, 2, 1.15, 3, p.Seed + 313);
        double midCloud = TorusFbm(u, v, 5, 5, 1.35, 3, p.Seed + 419);
        double fineBrush = TorusFbm(u, v, 22, 6, 1.45, 2, p.Seed + 523);
        double patina = 0.50 + lowCloud * 0.085 + midCloud * 0.055 + fineBrush * 0.025;
        return Clamp(patina, 0.36, 0.65);
    }

    private static void ComputeSecondarySample(double u, double v, VariantParams p, out double l2Mask, out double h2, out double l2MicroHeight)
    {
        double ribbonMask, ribbonHeight;
        EvalContour(u, v, p, out ribbonMask, out ribbonHeight);

        double pit, surface, fineGrain;
        EvalValleyDimples(u, v, p, out pit, out surface, out fineGrain);

        l2Mask = Clamp01(ribbonMask);
        double valleyMask = 1.0 - SmoothStep(0.02, 0.35, l2Mask);
        h2 = 0.80 * ribbonHeight + valleyMask * (-p.ValleyDimpleDepth * pit + 0.03 * (fineGrain - 0.5));
        l2MicroHeight = Lerp(0.50, surface, valleyMask);
    }

    private static void ComputePrimarySample(double u, double v, VariantParams p, out double l1Patina, out double h1)
    {
        l1Patina = EvalForgedMetalPatina(u, v, p);
        double metalMicroGrain = TorusFbm(u, v, 36, 20, 1.5, 2, p.Seed + 809) * 0.018;
        h1 = (l1Patina - 0.5) * 0.14 + metalMicroGrain;
    }

    private static byte ToByte(double v)
    {
        int i = (int)Math.Round(Clamp01(v) * 255.0);
        return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i));
    }

    private static void SaveBgra(string path, int width, int height, byte[] bgra)
    {
        using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            var rect = new Rectangle(0, 0, width, height);
            var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void GeneratePreviews(string variantName, string previewDir)
    {
        VariantParams p = GetVariant(variantName);
        int size = 1024;
        byte[] buttstock = new byte[size * size * 4];

        double eps = 1.0 / 4096.0;
        double slopeGain = 7.2;

        Parallel.For(0, size, y =>
        {
            double v = (y + 0.5) / size;
            for (int x = 0; x < size; x++)
            {
                double u = (x + 0.5) / size;

                double r2, h2c, mh2;
                ComputeSecondarySample(u, v, p, out r2, out h2c, out mh2);

                double d2, d3, h2xp, h2xm, h2yp, h2ym;
                ComputeSecondarySample(Frac(u + eps), v, p, out d2, out h2xp, out d3);
                ComputeSecondarySample(Frac(u - eps), v, p, out d2, out h2xm, out d3);
                ComputeSecondarySample(u, Frac(v + eps), p, out d2, out h2yp, out d3);
                ComputeSecondarySample(u, Frac(v - eps), p, out d2, out h2ym, out d3);

                double gx2 = ((h2xp - h2xm) / (2.0 * eps * 4096.0)) * slopeGain;
                double gy2 = ((h2yp - h2ym) / (2.0 * eps * 4096.0)) * slopeGain;
                double invLen2 = 1.0 / Math.Sqrt(gx2 * gx2 + gy2 * gy2 + 1.0);
                double nx2 = -gx2 * invLen2;
                double ny2 = -gy2 * invLen2;
                double nz2 = invLen2;

                double lx = -0.32, ly = -0.78, lz = 0.54;
                double lLen = Math.Sqrt(lx * lx + ly * ly + lz * lz);
                lx /= lLen; ly /= lLen; lz /= lLen;
                double ndotl2 = Clamp01(nx2 * lx + ny2 * ly + nz2 * lz);
                double hx = lx, hy = ly, hz = lz + 1.0;
                double hLen = Math.Sqrt(hx * hx + hy * hy + hz * hz);
                hx /= hLen; hy /= hLen; hz /= hLen;
                double ndoth2 = Clamp01(nx2 * hx + ny2 * hy + nz2 * hz);

                double valleyBase = Lerp(0.0085, 0.0096, mh2); // almost-flat stealth matte black albedo; texture comes from normals + smoothness
                double ribbonBase = 0.011;
                double baseCol2 = Lerp(valleyBase, ribbonBase, r2);
                double specPow2 = Lerp(14.0, 44.0, r2);
                double specStrength2 = Lerp(Lerp(0.015, 0.040, mh2), 0.10, r2);
                double specAmt2 = specStrength2 * Math.Pow(ndoth2, specPow2);
                double lum2 = baseCol2 * (0.35 + 0.65 * ndotl2) + specAmt2;
                double disp2 = Math.Pow(Clamp01(lum2), 1.0 / 2.2);
                int idx = (y * size + x) * 4;
                byte b2 = ToByte(disp2);
                buttstock[idx + 0] = (byte)Math.Min(255, b2 + 2);
                buttstock[idx + 1] = b2;
                buttstock[idx + 2] = b2;
                buttstock[idx + 3] = 255;
            }
        });
        SaveBgra(System.IO.Path.Combine(previewDir, "preview_buttstock_v4.png"), size, size, buttstock);

        // 3.5x zoomed close-up to compare indented diamond-spike roller pits directly against Screenshot 3
        int cropSize = 512;
        byte[] closeup = new byte[cropSize * cropSize * 4];
        double cropSpan = 1.0 / 3.5;
        double uStart = 0.56;
        double vStart = 0.12;
        Parallel.For(0, cropSize, y =>
        {
            double v = Frac(vStart + ((y + 0.5) / cropSize) * cropSpan);
            for (int x = 0; x < cropSize; x++)
            {
                double u = Frac(uStart + ((x + 0.5) / cropSize) * cropSpan);
                double r2, h2c, mh2;
                ComputeSecondarySample(u, v, p, out r2, out h2c, out mh2);

                double d2, d3, h2xp, h2xm, h2yp, h2ym;
                ComputeSecondarySample(Frac(u + eps), v, p, out d2, out h2xp, out d3);
                ComputeSecondarySample(Frac(u - eps), v, p, out d2, out h2xm, out d3);
                ComputeSecondarySample(u, Frac(v + eps), p, out d2, out h2yp, out d3);
                ComputeSecondarySample(u, Frac(v - eps), p, out d2, out h2ym, out d3);

                double gx2 = ((h2xp - h2xm) / (2.0 * eps * 4096.0)) * slopeGain;
                double gy2 = ((h2yp - h2ym) / (2.0 * eps * 4096.0)) * slopeGain;
                double invLen2 = 1.0 / Math.Sqrt(gx2 * gx2 + gy2 * gy2 + 1.0);
                double nx2 = -gx2 * invLen2;
                double ny2 = -gy2 * invLen2;
                double nz2 = invLen2;

                double lx = -0.32, ly = -0.78, lz = 0.54;
                double lLen = Math.Sqrt(lx * lx + ly * ly + lz * lz);
                lx /= lLen; ly /= lLen; lz /= lLen;
                double ndotl2 = Clamp01(nx2 * lx + ny2 * ly + nz2 * lz);
                double hx = lx, hy = ly, hz = lz + 1.0;
                double hLen = Math.Sqrt(hx * hx + hy * hy + hz * hz);
                hx /= hLen; hy /= hLen; hz /= hLen;
                double ndoth2 = Clamp01(nx2 * hx + ny2 * hy + nz2 * hz);

                double valleyBase = Lerp(0.0085, 0.0096, mh2);
                double ribbonBase = 0.011;
                double baseCol2 = Lerp(valleyBase, ribbonBase, r2);
                double specPow2 = Lerp(14.0, 44.0, r2);
                double specStrength2 = Lerp(Lerp(0.015, 0.040, mh2), 0.10, r2);
                double specAmt2 = specStrength2 * Math.Pow(ndoth2, specPow2);
                double lum2 = baseCol2 * (0.35 + 0.65 * ndotl2) + specAmt2;
                double disp2 = Math.Pow(Clamp01(lum2), 1.0 / 2.2);
                int idx = (y * cropSize + x) * 4;
                byte b2 = ToByte(disp2);
                closeup[idx + 0] = (byte)Math.Min(255, b2 + 2);
                closeup[idx + 1] = b2;
                closeup[idx + 2] = b2;
                closeup[idx + 3] = 255;
            }
        });
        SaveBgra(System.IO.Path.Combine(previewDir, "preview_closeup_v4.png"), cropSize, cropSize, closeup);
        Console.WriteLine("Generated v4 previews in " + previewDir);
    }

    public static void GenerateProduction(int size, string variantName, bool secondaryOnly, string outDir)
    {
        VariantParams p = GetVariant(variantName);
        string priPath = System.IO.Path.Combine(outDir, "platinum_mw4_primary.png");
        string secPath = System.IO.Path.Combine(outDir, "platinum_mw4_secondary.png");

        if (!secondaryOnly)
        {
            int priSize = 2048;
            byte[] primary = new byte[priSize * priSize * 4];
            double eps1 = 1.0 / (priSize * 2.0);
            double slopeScale1 = 0.0030;
            double[] ox = { -0.25, 0.25, -0.25, 0.25 };
            double[] oy = { -0.25, -0.25, 0.25, 0.25 };

            Parallel.For(0, priSize, y =>
            {
                for (int x = 0; x < priSize; x++)
                {
                    double sumP1 = 0, sumGu1 = 0, sumGv1 = 0;
                    for (int s = 0; s < 4; s++)
                    {
                        double u = Frac((x + 0.5 + ox[s]) / priSize);
                        double v = Frac((y + 0.5 + oy[s]) / priSize);
                        double pat, h1c, d1, h1xp, h1xm, h1yp, h1ym;
                        ComputePrimarySample(u, v, p, out pat, out h1c);
                        ComputePrimarySample(Frac(u + eps1), v, p, out d1, out h1xp);
                        ComputePrimarySample(Frac(u - eps1), v, p, out d1, out h1xm);
                        ComputePrimarySample(u, Frac(v + eps1), p, out d1, out h1yp);
                        ComputePrimarySample(u, Frac(v - eps1), p, out d1, out h1ym);

                        double du1 = Clamp(((h1xp - h1xm) / (2.0 * eps1)) * slopeScale1, -1.0, 1.0);
                        double dv1 = Clamp(((h1yp - h1ym) / (2.0 * eps1)) * slopeScale1, -1.0, 1.0);
                        sumP1 += pat;
                        sumGu1 += 0.5 + 0.5 * du1;
                        sumGv1 += 0.5 + 0.5 * dv1;
                    }
                    int idx = (y * priSize + x) * 4;
                    primary[idx + 2] = ToByte(sumP1 * 0.25);
                    primary[idx + 1] = ToByte(sumGu1 * 0.25);
                    primary[idx + 0] = ToByte(sumGv1 * 0.25);
                    primary[idx + 3] = 255;
                }
            });
            SaveBgra(priPath, priSize, priSize, primary);
            CheckSeams("platinum_mw4_primary.png", primary, priSize);
        }

        // Generate Layer 2 at requested size (4096x4096 native 1-sample/px or 2048 2x2 SSAA)
        byte[] secondary = new byte[size * size * 4];
        double eps2 = 1.0 / (size * 2.0);
        double slopeScale2 = (size >= 4096) ? 0.0022 : 0.0030;
        bool useSsaa = (size < 4096);
        double[] sox = { -0.25, 0.25, -0.25, 0.25 };
        double[] soy = { -0.25, -0.25, 0.25, 0.25 };

        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                double sumR2 = 0, sumGu2 = 0, sumGv2 = 0, sumMh2 = 0;
                int samples = useSsaa ? 4 : 1;
                for (int s = 0; s < samples; s++)
                {
                    double u = useSsaa ? Frac((x + 0.5 + sox[s]) / size) : ((x + 0.5) / size);
                    double v = useSsaa ? Frac((y + 0.5 + soy[s]) / size) : ((y + 0.5) / size);

                    double r2, h2c, mh2, d2, d3, h2xp, h2xm, h2yp, h2ym;
                    ComputeSecondarySample(u, v, p, out r2, out h2c, out mh2);
                    ComputeSecondarySample(Frac(u + eps2), v, p, out d2, out h2xp, out d3);
                    ComputeSecondarySample(Frac(u - eps2), v, p, out d2, out h2xm, out d3);
                    ComputeSecondarySample(u, Frac(v + eps2), p, out d2, out h2yp, out d3);
                    ComputeSecondarySample(u, Frac(v - eps2), p, out d2, out h2ym, out d3);

                    double du2 = Clamp(((h2xp - h2xm) / (2.0 * eps2)) * slopeScale2, -1.0, 1.0);
                    double dv2 = Clamp(((h2yp - h2ym) / (2.0 * eps2)) * slopeScale2, -1.0, 1.0);

                    sumR2 += r2;
                    sumGu2 += 0.5 + 0.5 * du2;
                    sumGv2 += 0.5 + 0.5 * dv2;
                    sumMh2 += mh2;
                }

                double inv = 1.0 / samples;
                int idx = (y * size + x) * 4;
                secondary[idx + 2] = ToByte(sumR2 * inv);
                secondary[idx + 1] = ToByte(sumGu2 * inv);
                secondary[idx + 0] = ToByte(sumGv2 * inv);
                secondary[idx + 3] = ToByte(sumMh2 * inv);
            }
        });

        SaveBgra(secPath, size, size, secondary);
        CheckSeams("platinum_mw4_secondary.png (" + size + "x" + size + ")", secondary, size);

        // Update 512x512 split thumbnail using clean forged L1 + new 4K L2
        int tSize = 512;
        byte[] thumb = new byte[tSize * tSize * 4];
        Parallel.For(0, tSize, y =>
        {
            double v = (y + 0.5) / tSize;
            for (int x = 0; x < tSize; x++)
            {
                double u = (x + 0.5) / tSize;
                int sx = Math.Min(size - 1, (int)(u * size));
                int sy = Math.Min(size - 1, (int)(v * size));
                int sIdx = (sy * size + sx) * 4;

                double pat1 = EvalForgedMetalPatina(u, v, p);
                double r2 = secondary[sIdx + 2] / 255.0;
                double du2 = (secondary[sIdx + 1] / 255.0) * 2.0 - 1.0;
                double dv2 = (secondary[sIdx + 0] / 255.0) * 2.0 - 1.0;
                double mh2 = secondary[sIdx + 3] / 255.0;

                double split = u + v - 1.0;
                double t = SmoothStep(-0.012, 0.012, split);

                double mShade = 0.80 + (pat1 - 0.5) * 0.16 + 0.10 * (1.0 - u);
                double pR = Clamp01(mShade * 0.94);
                double pG = Clamp01(mShade * 0.93);
                double pB = Clamp01(mShade * 0.89);

                double l2dot = Clamp01(0.55 + (-du2 * 0.45 - dv2 * 0.80) * 1.4);
                double valleyBase = Lerp(0.0085, 0.0096, mh2);
                double baseCol2 = Lerp(valleyBase, 0.011, r2);
                double specStrength2 = Lerp(Lerp(0.015, 0.040, mh2), 0.10, r2);
                double l2spec = specStrength2 * Math.Pow(l2dot, Lerp(14.0, 44.0, r2));
                double l2lum = Math.Pow(Clamp01(baseCol2 * (0.35 + 0.65 * l2dot) + l2spec), 1.0 / 2.2);

                double oR = Lerp(pR, l2lum, t);
                double oG = Lerp(pG, l2lum, t);
                double oB = Lerp(pB, l2lum + 0.005 * t, t);

                double line = Math.Exp(-(split * split) / 0.00004) * 0.45;
                int tIdx = (y * tSize + x) * 4;
                thumb[tIdx + 2] = ToByte(oR + line);
                thumb[tIdx + 1] = ToByte(oG + line);
                thumb[tIdx + 0] = ToByte(oB + line);
                thumb[tIdx + 3] = 255;
            }
        });
        SaveBgra(System.IO.Path.Combine(outDir, "platinum_mw4_thumb.png"), tSize, tSize, thumb);
    }

    private static void CheckSeams(string label, byte[] bgra, int size)
    {
        int maxWrapX = 0, maxIntX = 0;
        int maxWrapY = 0, maxIntY = 0;
        for (int y = 0; y < size; y++)
        {
            for (int ch = 0; ch < 4; ch++)
            {
                int dWrap = Math.Abs(bgra[(y * size + (size - 1)) * 4 + ch] - bgra[(y * size + 0) * 4 + ch]);
                if (dWrap > maxWrapX) maxWrapX = dWrap;
                int dInt = Math.Abs(bgra[(y * size + 1) * 4 + ch] - bgra[(y * size + 0) * 4 + ch]);
                if (dInt > maxIntX) maxIntX = dInt;
            }
        }
        for (int x = 0; x < size; x++)
        {
            for (int ch = 0; ch < 4; ch++)
            {
                int dWrap = Math.Abs(bgra[((size - 1) * size + x) * 4 + ch] - bgra[(0 * size + x) * 4 + ch]);
                if (dWrap > maxWrapY) maxWrapY = dWrap;
                int dInt = Math.Abs(bgra[(1 * size + x) * 4 + ch] - bgra[(0 * size + x) * 4 + ch]);
                if (dInt > maxIntY) maxIntY = dInt;
            }
        }
        Console.WriteLine(string.Format("{0}: maxWrapDeltaX={1} (maxIntX={2}), maxWrapDeltaY={3} (maxIntY={4})",
            label, maxWrapX, maxIntX, maxWrapY, maxIntY));
    }
}
'@

if ($PreviewOnly) {
    if ([string]::IsNullOrWhiteSpace($PreviewDir)) {
        $PreviewDir = $resolvedOutDir
    }
    [PlatinumMW4Generator]::GeneratePreviews($Variant, $PreviewDir)
} else {
    [PlatinumMW4Generator]::GenerateProduction($Size, $Variant, [bool]$SecondaryOnly, $resolvedOutDir)
}
