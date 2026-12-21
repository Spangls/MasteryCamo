param(
    [int]$Size = 512,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos')
)

$ErrorActionPreference = 'Stop'
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null

$outPath = Join-Path $resolvedOutDir 'gold_mastery_thumb.png'
$srcPrimary = Join-Path $resolvedOutDir 'platinum_mw4_primary.png'

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class GoldThumbGenerator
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

    public static void Generate(int size, string srcPrimaryPath, string outPath)
    {
        byte[] srcBuf = null;
        int srcW = 0, srcH = 0;
        if (File.Exists(srcPrimaryPath))
        {
            using (Bitmap src = new Bitmap(srcPrimaryPath))
            {
                srcW = src.Width;
                srcH = src.Height;
                BitmapData sbd = src.LockBits(new Rectangle(0, 0, srcW, srcH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                srcBuf = new byte[srcW * srcH * 4];
                Marshal.Copy(sbd.Scan0, srcBuf, 0, srcBuf.Length);
                src.UnlockBits(sbd);
            }
        }

        byte[] dst = new byte[size * size * 4];
        Parallel.For(0, size, y =>
        {
            double v = (y + 0.5) / size;
            for (int x = 0; x < size; x++)
            {
                double u = (x + 0.5) / size;
                double split = (u + v) - 1.0; // < 0 top-left gold, >= 0 bottom-right obsidian black
                double maskGold = 1.0 - SmoothStep(-0.006, 0.006, split);

                // Forged 24k gold sheen + subtle patina from platinum_mw4_primary.png (or procedural fallback)
                double patina = 0.0;
                if (srcBuf != null)
                {
                    int sx = Math.Min(srcW - 1, (int)(u * srcW));
                    int sy = Math.Min(srcH - 1, (int)(v * srcH));
                    int sp = (sy * srcW + sx) * 4;
                    double luma = (srcBuf[sp + 2] * 0.299 + srcBuf[sp + 1] * 0.587 + srcBuf[sp + 0] * 0.114) / 255.0;
                    patina = (luma - 0.5) * 2.0;
                }
                else
                {
                    patina = (ValueNoise(u * 10.0, v * 10.0) * 0.65 + ValueNoise(u * 23.0, v * 23.0) * 0.35 - 0.5) * 2.0;
                }

                double sheenDiag = Math.Exp(-Math.Pow((u * 0.72 + v * 0.90) - 0.52, 2.0) / 0.095);
                double microGold = (ValueNoise(u * 90.0, v * 90.0) - 0.5) * 0.035;
                double tGold = Clamp01(0.38 + sheenDiag * 0.56 + patina * 0.16 + microGold);

                // Deep rich 24k gold (#A87414) -> classic gold (#E6BE4A) -> warm specular champagne (#FFF2B8)
                double gR, gG, gB;
                if (tGold < 0.62)
                {
                    double k = tGold / 0.62;
                    gR = Lerp(0.66, 0.92, k);
                    gG = Lerp(0.45, 0.75, k);
                    gB = Lerp(0.08, 0.27, k);
                }
                else
                {
                    double k = (tGold - 0.62) / 0.38;
                    gR = Lerp(0.92, 1.00, k);
                    gG = Lerp(0.75, 0.95, k);
                    gB = Lerp(0.27, 0.70, k);
                }

                // Bottom-right semi-matte obsidian black matching Gold Layer2 (#1B1D22)
                double darkSheen = Math.Exp(-Math.Pow((u - 0.74) + (v - 0.74) * 0.65, 2.0) / 0.16) * 0.075;
                double grain = (ValueNoise(u * 135.0, v * 135.0) - 0.5) * 0.025 + (ValueNoise(u * 38.0, v * 38.0) - 0.5) * 0.02;
                double bR = 0.095 + darkSheen * 0.95 + grain;
                double bG = 0.102 + darkSheen * 0.98 + grain;
                double bB = 0.122 + darkSheen * 1.12 + grain;

                double oR = Lerp(bR, gR, maskGold);
                double oG = Lerp(bG, gG, maskGold);
                double oB = Lerp(bB, gB, maskGold);

                // Crisp warm-champagne diagonal split edge matching platinum_mw4_thumb.png
                double line = Math.Exp(-(split * split) / 0.00004) * 0.48;
                int p = (y * size + x) * 4;
                dst[p + 2] = ToByte(oR + line * 1.00);
                dst[p + 1] = ToByte(oG + line * 0.92);
                dst[p + 0] = ToByte(oB + line * 0.68);
                dst[p + 3] = 255;
            }
        });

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

[GoldThumbGenerator]::Generate($Size, $srcPrimary, $outPath)
$fi = Get-Item -LiteralPath $outPath
Write-Output ("Generated {0} ({1} bytes, {2}x{2})" -f $fi.FullName, $fi.Length, $Size)
