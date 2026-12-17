param(
    [int]$Size = 256,
    [string]$OutPath = (Join-Path $PSScriptRoot '..\Assets\SampleCamos\harmonic_breach_thumb.png')
)

$ErrorActionPreference = 'Stop'
$resolvedOut = [System.IO.Path]::GetFullPath($OutPath)
New-Item -ItemType Directory -Force -Path ([System.IO.Path]::GetDirectoryName($resolvedOut)) | Out-Null

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class HarmonicThumbGen
{
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }

    private static double SmoothStep(double e0, double e1, double x)
    {
        double t = Clamp01((x - e0) / (e1 - e0));
        return t * t * (3.0 - 2.0 * t);
    }

    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

    private static byte ToByte(double v)
    {
        int i = (int)Math.Round(Clamp01(v) * 255.0);
        return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i));
    }

    private static double Hash01(int ix, int iy, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u;
            h ^= (uint)ix * 668265263u;
            h ^= (uint)iy * 2147483647u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return (h & 0x00FFFFFFu) / 16777215.0;
        }
    }

    public static void Generate(int size, string path)
    {
        byte[] bgra = new byte[size * size * 4];
        int stride = size * 4;

        for (int y = 0; y < size; y++)
        {
            double v = (double)y / size * 4.6;
            for (int x = 0; x < size; x++)
            {
                double u = (double)x / size * 4.6;
                double qx = u * 1.15 + v * 0.62;
                double qy = v * 1.55;
                int cx = (int)Math.Floor(qx);
                int cy = (int)Math.Floor(qy);
                double fx = qx - cx;
                double fy = qy - cy;

                double edgeDist = Math.Min(Math.Min(fx, 1.0 - fx), Math.Min(fy, 1.0 - fy));
                double borderMask = 1.0 - SmoothStep(0.04, 0.11, edgeDist);
                double bevel = Clamp01(fx * 0.60 + fy * 0.40);

                double h1 = Hash01(cx, cy, 17);
                double h2 = Hash01(cx, cy, 53);

                double diag = (double)(x + size - 1 - y) / (2.0 * size);
                double waveFront = Clamp01(diag + (h1 - 0.5) * 0.18);
                double active = SmoothStep(0.42, 0.62, waveFront);

                double darkMul = Lerp(0.68, 1.32, h2) * Lerp(0.86, 1.14, bevel);
                double dr = 0.055 * darkMul;
                double dg = 0.062 * darkMul;
                double db = 0.088 * darkMul;

                double tone = Clamp01(h2 * 0.72 + bevel * 0.35);
                double ar = Lerp(0.48, 1.00, tone);
                double ag = Lerp(0.03, 0.24, tone);
                double ab = Lerp(0.11, 0.43, tone);

                double fr = Lerp(dr, ar, active);
                double fg = Lerp(dg, ag, active);
                double fb = Lerp(db, ab, active);

                double br = Lerp(0.76, 0.88, active);
                double bg = Lerp(0.81, 0.62, active);
                double bb = Lerp(0.87, 0.70, active);

                double cr = Lerp(fr, br, borderMask);
                double cg = Lerp(fg, bg, borderMask);
                double cb = Lerp(fb, bb, borderMask);

                int idx = y * stride + x * 4;
                bgra[idx + 0] = ToByte(cb);
                bgra[idx + 1] = ToByte(cg);
                bgra[idx + 2] = ToByte(cr);
                bgra[idx + 3] = 255;
            }
        }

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

[HarmonicThumbGen]::Generate($Size, $resolvedOut)
Write-Output "Saved: $resolvedOut"
