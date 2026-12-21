param(
    [int]$Size = 512,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos')
)

$ErrorActionPreference = 'Stop'
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null

$outPath = Join-Path $resolvedOutDir 'solar_nova_thumb.png'

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class SolarNovaThumbGenerator
{
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }
    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    private static double SmoothStep(double e0, double e1, double x)
    {
        double t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3.0 - 2.0 * t);
    }
    private static byte ToByte(double v)
    {
        int n = (int)Math.Round(Clamp01(v) * 255.0);
        return (byte)(n < 0 ? 0 : (n > 255 ? 255 : n));
    }

    private static double Hash21(int x, int y)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u ^ (uint)y * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) / 16777215.0;
        }
    }

    private static double ValueNoise(double x, double y)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        double fx = x - xi, fy = y - yi;
        fx = fx * fx * (3.0 - 2.0 * fx);
        fy = fy * fy * (3.0 - 2.0 * fy);
        double a = Hash21(xi, yi);
        double b = Hash21(xi + 1, yi);
        double c = Hash21(xi, yi + 1);
        double d = Hash21(xi + 1, yi + 1);
        return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fy);
    }

    private static double Fbm(double x, double y, int octaves)
    {
        double sum = 0.0, amp = 0.5, norm = 0.0;
        double c = 0.8, s = 0.6;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x, y) * amp;
            norm += amp;
            double nx = (c * x - s * y) * 2.04 + 13.7;
            double ny = (s * x + c * y) * 2.04 + 7.3;
            x = nx;
            y = ny;
            amp *= 0.5;
        }
        return sum / norm;
    }

    public static void Generate(int size, string outPath)
    {
        byte[] dst = new byte[size * size * 4];
        Parallel.For(0, size, y =>
        {
            double v = (y + 0.5) / size;
            for (int x = 0; x < size; x++)
            {
                double u = (x + 0.5) / size;
                double px = u * 4.2 + 2.1;
                double py = v * 4.2 + 1.4;

                // Two-stage domain warp to match Mode 8 viscous fluid vortices
                double qx = Fbm(px + 0.0, py + 0.0, 4);
                double qy = Fbm(px + 5.2, py + 1.3, 4);
                double rx = Fbm(px + 2.35 * qx + 1.7, py + 2.35 * qy + 9.2, 4);
                double ry = Fbm(px + 2.35 * qx + 8.3, py + 2.35 * qy + 2.8, 4);
                double raw = Fbm(px + 1.65 * rx, py + 1.65 * ry, 5);
                // Stretch FBM contrast around 0.5 so dark rifts, fiery orange body, and molten gold crests all read clearly.
                double stretched = Clamp01((raw - 0.5) * 2.55 + 0.5);
                double shaped = Math.Pow(stretched, 1.18);

                double chroma = Clamp01((Fbm(px * 0.72 + 1.3 * rx + 4.1, py * 0.72 + 1.3 * ry + 7.6, 3) - 0.5) * 2.3 + 0.52);
                double veinRaw = Math.Pow(SmoothStep(0.62, 0.90, stretched), 1.35) * SmoothStep(0.35, 0.72, shaped);

                // Molten solar palette: #120201 -> #9E1404 -> #FF5500 -> #FF9A10 -> #FFE066
                double deepR = 0.071, deepG = 0.008, deepB = 0.004;
                double midR = 0.620, midG = 0.078, midB = 0.016;
                double orangeR = 1.000, orangeG = 0.345, orangeB = 0.000;
                double amberR = 1.000, amberG = 0.680, amberB = 0.080;
                double goldR = 1.000, goldG = 0.890, goldB = 0.420;

                double darkMask = SmoothStep(0.08, 0.32, shaped);
                double bodyMask = SmoothStep(0.24, 0.62, shaped);
                double crestMask = SmoothStep(0.52, 0.84, shaped);

                double r = Lerp(deepR, midR * 0.85, darkMask);
                double g = Lerp(deepG, midG * 0.75, darkMask);
                double b = Lerp(deepB, midB * 0.70, darkMask);

                double mR = Lerp(midR, orangeR, chroma);
                double mG = Lerp(midG, orangeG, chroma);
                double mB = Lerp(midB, orangeB, chroma);
                r = Lerp(r, mR, bodyMask);
                g = Lerp(g, mG, bodyMask);
                b = Lerp(b, mB, bodyMask);

                double cR = Lerp(orangeR, amberR, chroma * 0.85 + 0.15);
                double cG = Lerp(orangeG, amberG, chroma * 0.85 + 0.15);
                double cB = Lerp(orangeB, amberB, chroma * 0.85 + 0.15);
                r = Lerp(r, cR, crestMask * 0.88);
                g = Lerp(g, cG, crestMask * 0.88);
                b = Lerp(b, cB, crestMask * 0.88);

                // Hot corona veins
                r += goldR * veinRaw * 0.62;
                g += goldG * veinRaw * 0.56;
                b += goldB * veinRaw * 0.42;

                // Subtle deep rift dark pockets so contrast reads crisply at small card size
                double vig = 1.0 - 0.18 * (Math.Pow(u - 0.5, 2.0) + Math.Pow(v - 0.5, 2.0)) * 2.0;
                r *= vig; g *= vig; b *= vig;

                int idx = (y * size + x) * 4;
                dst[idx + 0] = ToByte(b);
                dst[idx + 1] = ToByte(g);
                dst[idx + 2] = ToByte(r);
                dst[idx + 3] = 255;
            }
        });

        // Stamp warm stars + blazing white-gold flares with crimson halos
        Random rng = new Random(42077);
        for (int i = 0; i < 85; i++)
        {
            double sx = rng.NextDouble() * size;
            double sy = rng.NextDouble() * size;
            double rad = 1.0 + rng.NextDouble() * 1.8;
            double bright = 0.45 + rng.NextDouble() * 0.55;
            int minX = Math.Max(0, (int)(sx - rad * 2.2));
            int maxX = Math.Min(size - 1, (int)(sx + rad * 2.2));
            int minY = Math.Max(0, (int)(sy - rad * 2.2));
            int maxY = Math.Min(size - 1, (int)(sy + rad * 2.2));
            for (int yy = minY; yy <= maxY; yy++)
            {
                for (int xx = minX; xx <= maxX; xx++)
                {
                    double d = Math.Sqrt((xx - sx) * (xx - sx) + (yy - sy) * (yy - sy)) / rad;
                    if (d > 2.2) continue;
                    double k = Math.Exp(-d * d * 1.9) * bright;
                    int idx = (yy * size + xx) * 4;
                    dst[idx + 2] = ToByte(dst[idx + 2] / 255.0 + 1.00 * k);
                    dst[idx + 1] = ToByte(dst[idx + 1] / 255.0 + 0.94 * k);
                    dst[idx + 0] = ToByte(dst[idx + 0] / 255.0 + 0.78 * k);
                }
            }
        }

        // Glitters (Option A: #FFFFFF / #FFF3A8 cores, #FF1A00 / #9E0028 crimson halos)
        for (int i = 0; i < 34; i++)
        {
            double gx = rng.NextDouble() * size;
            double gy = rng.NextDouble() * size;
            double rad = 1.8 + Math.Pow(rng.NextDouble(), 2.2) * 4.2;
            double haloR = rad * 3.6;
            double bright = 0.65 + rng.NextDouble() * 0.45;
            int minX = Math.Max(0, (int)(gx - haloR));
            int maxX = Math.Min(size - 1, (int)(gx + haloR));
            int minY = Math.Max(0, (int)(gy - haloR));
            int maxY = Math.Min(size - 1, (int)(gy + haloR));
            for (int yy = minY; yy <= maxY; yy++)
            {
                for (int xx = minX; xx <= maxX; xx++)
                {
                    double d = Math.Sqrt((xx - gx) * (xx - gx) + (yy - gy) * (yy - gy)) / rad;
                    if (d > 3.6) continue;
                    int idx = (yy * size + xx) * 4;
                    double br = dst[idx + 2] / 255.0;
                    double bg = dst[idx + 1] / 255.0;
                    double bb = dst[idx + 0] / 255.0;

                    double outer = (1.0 - SmoothStep(0.9, 3.6, d)) * 0.35 * bright;
                    double inner = (1.0 - SmoothStep(0.5, 2.0, d)) * 0.55 * bright;
                    double body = (1.0 - SmoothStep(0.45, 1.05, d)) * 0.90 * bright;
                    double core = (1.0 - SmoothStep(0.0, 0.55, d)) * bright;

                    br = Lerp(br, 0.62, outer * 0.55) + 0.62 * outer * 0.14;
                    bg = Lerp(bg, 0.00, outer * 0.55);
                    bb = Lerp(bb, 0.16, outer * 0.55) + 0.16 * outer * 0.10;

                    br = Lerp(br, 1.00, inner * 0.62) + 0.25 * inner;
                    bg = Lerp(bg, 0.10, inner * 0.62);
                    bb = Lerp(bb, 0.00, inner * 0.62);

                    br = Lerp(br, 1.00, Clamp01(body));
                    bg = Lerp(bg, 0.95, Clamp01(body));
                    bb = Lerp(bb, 0.66, Clamp01(body));

                    br = Lerp(br, 1.00, Clamp01(core));
                    bg = Lerp(bg, 1.00, Clamp01(core));
                    bb = Lerp(bb, 0.98, Clamp01(core));

                    dst[idx + 2] = ToByte(br);
                    dst[idx + 1] = ToByte(bg);
                    dst[idx + 0] = ToByte(bb);
                }
            }
        }

        using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(dst, 0, bd.Scan0, dst.Length);
            bmp.UnlockBits(bd);
            bmp.Save(outPath, ImageFormat.Png);
        }
    }
}
'@

[SolarNovaThumbGenerator]::Generate($Size, $outPath)
Write-Host "Generated $outPath ($Size x $Size)"
