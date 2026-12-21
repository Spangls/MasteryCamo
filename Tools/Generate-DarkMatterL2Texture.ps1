param(
    [int]$Size = 1024,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos'),
    [string]$OutFileName = 'dark_matter_obsidian_l2.png',
    [string]$PreviewPath = '',
    [int]$Seed = 20261221,
    [int]$Variant = 1
)

$ErrorActionPreference = 'Stop'
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null
if (-not [string]::IsNullOrWhiteSpace($PreviewPath)) {
    $PreviewPath = [System.IO.Path]::GetFullPath($PreviewPath)
    $previewDir = Split-Path -Parent $PreviewPath
    if (-not [string]::IsNullOrWhiteSpace($previewDir)) {
        New-Item -ItemType Directory -Force -Path $previewDir | Out-Null
    }
}

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class DarkMatterL2Generator
{
    private const double TwoPi = Math.PI * 2.0;

    private static double Fade(double t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }
    private static double Clamp(double x, double lo, double hi) { return x < lo ? lo : (x > hi ? hi : x); }

    private static double WrapDelta(double d)
    {
        d -= Math.Floor(d + 0.5);
        return d;
    }

    private static double SmoothStep(double e0, double e1, double x)
    {
        double t = Clamp01((x - e0) / (e1 - e0));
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

    private static double TorusFbm(double u, double v, int kU, int kV, double radius, int octaves, int seed)
    {
        double ax = TwoPi * kU * u;
        double ay = TwoPi * kV * v;
        double cx = Math.Cos(ax), sx = Math.Sin(ax);
        double cy = Math.Cos(ay), sy = Math.Sin(ay);

        double sum = 0.0, amp = 0.55, norm = 0.0, freq = 1.0;
        for (int o = 0; o < octaves; o++)
        {
            double r = radius * freq;
            sum += Noise4D(cx * r, sx * r, cy * r, sy * r, seed + o * 97) * amp;
            norm += amp;
            amp *= 0.45;
            freq *= 2.0;
        }
        return sum / Math.Max(norm, 1e-6);
    }

    private static double TorusFbmAniso(double a, double b, int kA, int kB, double radA, double radB, int octaves, int seed)
    {
        double aa = TwoPi * kA * a;
        double ab = TwoPi * kB * b;
        double ca = Math.Cos(aa), sa = Math.Sin(aa);
        double cb = Math.Cos(ab), sb = Math.Sin(ab);

        double sum = 0.0, amp = 0.55, norm = 0.0, freq = 1.0;
        for (int o = 0; o < octaves; o++)
        {
            double ra = radA * freq;
            double rb = radB * freq;
            sum += Noise4D(ca * ra, sa * ra, cb * rb, sb * rb, seed + o * 97) * amp;
            norm += amp;
            amp *= 0.45;
            freq *= 2.0;
        }
        return sum / Math.Max(norm, 1e-6);
    }

    public static void Generate(int size, string outPath, string previewPath, int seed, int variant)
    {
        double[] heightRaw = new double[size * size];

        // Deterministic periodic pinch hubs for Variant 3 ("Living Convergence Nodes").
        Random rng = new Random(seed + 701);
        double[] hubU = new double[3];
        double[] hubV = new double[3];
        double[] hubSign = new double[] { 1.0, -1.0, 1.0 };
        for (int k = 0; k < 3; k++)
        {
            hubU[k] = 0.14 + (k * 0.31 + rng.NextDouble() * 0.14) % 0.72;
            hubV[k] = 0.16 + rng.NextDouble() * 0.68;
        }

        Parallel.For(0, size, y =>
        {
            double v = (y + 0.5) / size;
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                double u = (x + 0.5) / size;

                double w1u = TorusFbm(u, v, 1, 1, 0.72, 2, seed + 11) * 0.088;
                double w1v = TorusFbm(u, v, 1, 1, 0.72, 2, seed + 53) * 0.088;
                double u1 = u + w1u; u1 -= Math.Floor(u1);
                double v1 = v + w1v; v1 -= Math.Floor(v1);

                double w2u = TorusFbm(u1, v1, 1, 1, 0.85, 1, seed + 97) * 0.036;
                double w2v = TorusFbm(u1, v1, 1, 1, 0.85, 1, seed + 149) * 0.036;
                double u2 = u1 + w2u; u2 -= Math.Floor(u2);
                double v2 = v1 + w2v; v2 -= Math.Floor(v2);

                if (variant == 2)
                {
                    // Variant 2: Stretched Diagonal Tension Bands (sleek calm strips alternating with taut pinch seams).
                    double dA1 = u1 + v1; double dB1 = u1 - v1;
                    double dA2 = u2 + v2; double dB2 = u2 - v2;

                    double bandField = TorusFbmAniso(dA1, dB1, 1, 1, 0.95, 0.44, 1, seed + 613);
                    double hubMask = SmoothStep(-0.02, 0.46, bandField);
                    double baseWeight = 0.12 + 0.88 * hubMask;

                    double fleshBase = TorusFbmAniso(dA1, dB1, 1, 1, 0.82, 0.42, 1, seed + 211);
                    double r1 = TorusFbmAniso(dA2, dB2, 1, 1, 1.30, 0.65, 1, seed + 307);
                    double ridge1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(r1 * r1 + 0.0009)), 4.0) * baseWeight;

                    double c1 = TorusFbmAniso(dA2 + 0.37, dB2 + 0.29, 1, 1, 1.38, 0.68, 1, seed + 353);
                    double crease1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(c1 * c1 + 0.0009)), 4.5) * baseWeight;

                    double rCross = TorusFbmAniso(u2 + 0.19, v2 + 0.63, 1, 1, 0.66, 1.25, 1, seed + 409);
                    double ridgeCross = Math.Pow(Clamp01(1.0 - Math.Sqrt(rCross * rCross + 0.0010)), 4.2) * (0.18 + 0.82 * hubMask);

                    double dA3 = dA2 + r1 * 0.036;
                    double dB3 = dB2 - c1 * 0.028;
                    double flankMask = Math.Pow(hubMask, 1.35) * (0.25 + 0.75 * Math.Max(ridge1, crease1));
                    double secRaw = TorusFbmAniso(dA3, dB3, 2, 1, 1.28, 0.68, 1, seed + 467);
                    double secFold = Math.Pow(Clamp01(1.0 - Math.Sqrt(secRaw * secRaw + 0.0012)), 3.6) * flankMask;

                    double fineRaw = TorusFbmAniso(dA3 + 0.23, dB3 + 0.51, 5, 2, 1.32, 0.72, 1, seed + 547);
                    double fineWrinkle = Math.Pow(Clamp01(1.0 - Math.Sqrt(fineRaw * fineRaw + 0.0018)), 3.4) * Math.Pow(hubMask, 1.7) * (0.30 + 0.70 * Math.Max(ridge1, crease1));

                    heightRaw[row + x] = fleshBase * (0.08 + 0.10 * hubMask) + ridge1 * 0.36 - crease1 * 0.34 + ridgeCross * 0.24 + secFold * 0.18 - fineWrinkle * 0.11;
                }
                else if (variant == 3)
                {
                    // Variant 3: Living Convergence Nodes (3 radial Gaussian pinch hubs pull folds & fine wrinkles together).
                    double up = u2, vp = v2;
                    double hubMask = 0.0;
                    const double invTwoSigSq = 1.0 / (2.0 * 0.17 * 0.17);
                    for (int k = 0; k < 3; k++)
                    {
                        double du = WrapDelta(u2 - hubU[k]);
                        double dv = WrapDelta(v2 - hubV[k]);
                        double d2 = du * du + dv * dv;
                        double w = Math.Exp(-d2 * invTwoSigSq);
                        hubMask = Math.Max(hubMask, w);
                        // Gentle inward pinch + subtle swirl toward hub center (100% periodic).
                        double pull = w * 0.055;
                        up -= du * pull - dv * pull * 0.45 * hubSign[k];
                        vp -= dv * pull + du * pull * 0.45 * hubSign[k];
                    }
                    up -= Math.Floor(up);
                    vp -= Math.Floor(vp);

                    double dAp = up + vp; double dBp = up - vp;
                    double calmBase = 0.12 + 0.88 * hubMask;

                    double fleshBase = TorusFbmAniso(dAp, dBp, 1, 1, 0.78, 0.52, 1, seed + 211);
                    double r1 = TorusFbmAniso(dAp, dBp, 1, 1, 1.22, 0.74, 1, seed + 307);
                    double ridge1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(r1 * r1 + 0.0009)), 4.0) * calmBase;

                    double c1 = TorusFbmAniso(dAp + 0.37, dBp + 0.29, 1, 1, 1.30, 0.78, 1, seed + 353);
                    double crease1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(c1 * c1 + 0.0009)), 4.5) * calmBase;

                    double rCross = TorusFbmAniso(up + 0.19, vp + 0.63, 1, 1, 0.70, 1.20, 1, seed + 409);
                    double ridgeCross = Math.Pow(Clamp01(1.0 - Math.Sqrt(rCross * rCross + 0.0010)), 4.1) * (0.14 + 0.86 * hubMask);

                    double m2Mask = Math.Pow(hubMask, 1.35);
                    double r2Raw = TorusFbmAniso(dAp + r1 * 0.032, dBp - c1 * 0.026, 2, 2, 1.18, 0.78, 1, seed + 467);
                    double secFold = Math.Pow(Clamp01(1.0 - Math.Sqrt(r2Raw * r2Raw + 0.0013)), 3.6) * m2Mask;

                    double r4Raw = TorusFbmAniso(dAp + 0.17, dBp + 0.61, 4, 2, 1.35, 0.90, 1, seed + 547);
                    double r6Raw = TorusFbmAniso(up + 0.43, vp + 0.29, 6, 4, 1.10, 0.85, 1, seed + 593);
                    double fineMask = Math.Pow(hubMask, 1.85) * (0.28 + 0.72 * Math.Max(ridge1, crease1));
                    double fineA = Math.Pow(Clamp01(1.0 - Math.Sqrt(r4Raw * r4Raw + 0.0018)), 3.4) * fineMask;
                    double fineB = Math.Pow(Clamp01(1.0 - Math.Sqrt(r6Raw * r6Raw + 0.0022)), 3.6) * fineMask;

                    heightRaw[row + x] = fleshBase * (0.07 + 0.12 * hubMask) + ridge1 * 0.36 - crease1 * 0.34 + ridgeCross * 0.22 + secFold * 0.18 - fineA * 0.10 + fineB * 0.07;
                }
                else
                {
                    // Variant 1: AK-74 Pinch Hub (high quiet-vs-busy contrast: ~50-55% calm glossy zones + dense hub wrinkles).
                    double dA1 = u1 + v1; double dB1 = u1 - v1;
                    double dA2 = u2 + v2; double dB2 = u2 - v2;

                    double hubField = TorusFbmAniso(dA1, dB1, 1, 1, 0.72, 0.55, 1, seed + 601);
                    double hubMask = SmoothStep(-0.08, 0.48, hubField);
                    double calmBase = 0.14 + 0.86 * hubMask;

                    double fleshBase = TorusFbmAniso(dA1, dB1, 1, 1, 0.80, 0.50, 1, seed + 211);
                    double r1 = TorusFbmAniso(dA2, dB2, 1, 1, 1.18, 0.70, 1, seed + 307);
                    double ridge1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(r1 * r1 + 0.0010)), 3.9) * calmBase;

                    double c1 = TorusFbmAniso(dA2 + 0.37, dB2 + 0.29, 1, 1, 1.25, 0.74, 1, seed + 353);
                    double crease1 = Math.Pow(Clamp01(1.0 - Math.Sqrt(c1 * c1 + 0.0009)), 4.4) * calmBase;

                    double rCross = TorusFbmAniso(u2 + 0.19, v2 + 0.63, 1, 1, 0.68, 1.22, 1, seed + 409);
                    double ridgeCross = Math.Pow(Clamp01(1.0 - Math.Sqrt(rCross * rCross + 0.0011)), 4.1) * calmBase;

                    double dA3 = dA2 + r1 * 0.032;
                    double dB3 = dB2 - c1 * 0.026;
                    double medMask = Math.Pow(hubMask, 1.25);
                    double r2Raw = TorusFbmAniso(dA3, dB3, 2, 1, 1.25, 0.75, 1, seed + 467);
                    double medFold = Math.Pow(Clamp01(1.0 - Math.Sqrt(r2Raw * r2Raw + 0.0014)), 3.8) * medMask;

                    double fineMask = Math.Pow(hubMask, 1.50) * (0.25 + 0.75 * Math.Max(ridge1, crease1));
                    double fRaw = TorusFbmAniso(dA3 + 0.17, dB3 + 0.59, 4, 2, 1.45, 0.85, 1, seed + 547);
                    double fineWrinkle = Math.Pow(Clamp01(1.0 - Math.Sqrt(fRaw * fRaw + 0.0018)), 3.6) * fineMask;

                    heightRaw[row + x] = fleshBase * (0.08 + 0.10 * hubMask) + ridge1 * 0.36 - crease1 * 0.34 + ridgeCross * 0.28 + medFold * 0.18 - fineWrinkle * 0.12;
                }
            }
        });

        // Normalize height to [0, 1].
        double hMin = double.MaxValue, hMax = double.MinValue;
        for (int i = 0; i < heightRaw.Length; i++)
        {
            double val = heightRaw[i];
            if (val < hMin) hMin = val;
            if (val > hMax) hMax = val;
        }
        double hInvSpan = 1.0 / Math.Max(hMax - hMin, 1e-6);

        float[] hNorm = new float[size * size];
        for (int i = 0; i < heightRaw.Length; i++)
            hNorm[i] = (float)Clamp01((heightRaw[i] - hMin) * hInvSpan);

        // Compute periodic central-difference gradients & find scale targeting ~85% range on sharp crease flanks.
        float[] gradU = new float[size * size];
        float[] gradV = new float[size * size];
        float[] aoArr = new float[size * size];

        double gradSumSq = 0.0;
        double gradMax = 0.0;
        Parallel.For(0, size, y =>
        {
            int ym = (y == 0) ? size - 1 : y - 1;
            int yp = (y == size - 1) ? 0 : y + 1;
            int ym2 = (y - 2 + size) % size;
            int yp2 = (y + 2) % size;
            int row = y * size;
            int rowM = ym * size;
            int rowP = yp * size;
            int rowM2 = ym2 * size;
            int rowP2 = yp2 * size;
            for (int x = 0; x < size; x++)
            {
                int xm = (x == 0) ? size - 1 : x - 1;
                int xp = (x == size - 1) ? 0 : x + 1;
                int xm2 = (x - 2 + size) % size;
                int xp2 = (x + 2) % size;

                float du = (hNorm[row + xp] - hNorm[row + xm]) * 0.5f;
                float dv = (hNorm[rowP + x] - hNorm[rowM + x]) * 0.5f;
                gradU[row + x] = du;
                gradV[row + x] = dv;

                // Crevice AO from local valley Laplacian (positive lap = concave trough -> darkens AO).
                float hC = hNorm[row + x];
                float avgNear = 0.25f * (hNorm[row + xm] + hNorm[row + xp] + hNorm[rowM + x] + hNorm[rowP + x]);
                float avgMid = 0.25f * (hNorm[row + xm2] + hNorm[row + xp2] + hNorm[rowM2 + x] + hNorm[rowP2 + x]);
                float concavity = Math.Max(0.0f, (avgNear - hC) * 14.0f + (avgMid - hC) * 6.0f);
                float ao = 1.0f - Math.Min(0.62f, concavity * 0.52f);
                aoArr[row + x] = (float)Clamp(ao, 0.38, 1.0);
            }
        });

        // Pick 99.6th percentile magnitude for strong crisp gradients without broad clipping.
        int step = Math.Max(1, (size * size) / 32768);
        List<float> mags = new List<float>((size * size) / step + 1);
        for (int i = 0; i < gradU.Length; i += step)
        {
            float m = Math.Max(Math.Abs(gradU[i]), Math.Abs(gradV[i]));
            mags.Add(m);
            gradSumSq += m * m;
            if (m > gradMax) gradMax = m;
        }
        mags.Sort();
        float refMag = mags[Math.Min(mags.Count - 1, (int)(mags.Count * 0.997))];
        float gradScale = ((variant == 2) ? 0.66f : 0.68f) / Math.Max(refMag, 1e-4f);

        // Pack RGBA PNG (R=height, G=du, B=dv, A=creviceAO).
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        byte[] bgra = new byte[size * size * 4];

        Parallel.For(0, size, y =>
        {
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                int idx = row + x;
                int p = idx * 4;
                byte r = (byte)Clamp(Math.Round(hNorm[idx] * 255.0), 0, 255);
                byte g = (byte)Clamp(Math.Round((0.5 + Clamp(gradU[idx] * gradScale, -1.0, 1.0) * 0.5) * 255.0), 0, 255);
                byte b = (byte)Clamp(Math.Round((0.5 + Clamp(gradV[idx] * gradScale, -1.0, 1.0) * 0.5) * 255.0), 0, 255);
                byte a = (byte)Clamp(Math.Round(aoArr[idx] * 255.0), 0, 255);
                bgra[p + 0] = b;
                bgra[p + 1] = g;
                bgra[p + 2] = r;
                bgra[p + 3] = a;
            }
        });

        Marshal.Copy(bgra, 0, bd.Scan0, bgra.Length);
        bmp.UnlockBits(bd);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();

        // Optional glossy black obsidian preview render (2x2 tiled? No, 1x1 full + crisp lighting).
        if (!string.IsNullOrEmpty(previewPath))
        {
            Bitmap prev = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            BitmapData pbd = prev.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] pbgra = new byte[size * size * 4];

            // Two lights + sky reflection to simulate BO6 sunlit black vinyl/obsidian.
            double lx1 = 0.42, ly1 = -0.58, lz1 = 0.70;
            double len1 = Math.Sqrt(lx1 * lx1 + ly1 * ly1 + lz1 * lz1);
            lx1 /= len1; ly1 /= len1; lz1 /= len1;

            Parallel.For(0, size, y =>
            {
                int row = y * size;
                for (int x = 0; x < size; x++)
                {
                    int idx = row + x;
                    int p = idx * 4;
                    double gu = Clamp(gradU[idx] * gradScale, -1.0, 1.0) * 0.92;
                    double gv = Clamp(gradV[idx] * gradScale, -1.0, 1.0) * 0.92;
                    double nx = -gu, ny = -gv, nz = 1.0;
                    double nLen = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    nx /= nLen; ny /= nLen; nz /= nLen;

                    // View dir = (0,0,1), refl = (-2*nx*nz, -2*ny*nz, 1 - 2*nz*nz)? Actually R = 2*(N.V)*N - V.
                    double rx = 2.0 * nz * nx;
                    double ry = 2.0 * nz * ny;
                    double rz = 2.0 * nz * nz - 1.0;

                    double skyT = SmoothStep(-0.35, 0.45, -ry);
                    double horizon = Math.Exp(-Math.Abs(ry) * 5.0);
                    double sun = Math.Pow(Math.Max(0.0, rx * lx1 + ry * ly1 + rz * lz1), 22.0);
                    double ndl = Math.Max(0.0, nx * lx1 + ny * ly1 + nz * lz1);
                    double ao = aoArr[idx];
                    double foldCrest = SmoothStep(0.18, 0.78, hNorm[idx]);

                    double env = (0.04 + 0.34 * skyT + 0.38 * horizon + 0.90 * sun) * Lerp(0.55, 1.0, ao);
                    double diff = (0.045 + 0.05 * ndl) * Lerp(0.75, 1.25, foldCrest) * Lerp(0.50, 1.0, ao);
                    double spec = env * Lerp(0.32, 0.72, foldCrest);

                    byte cr = (byte)Clamp(Math.Round((diff * 0.95 + spec * 0.96) * 255.0), 0, 255);
                    byte cg = (byte)Clamp(Math.Round((diff * 0.98 + spec * 0.98) * 255.0), 0, 255);
                    byte cb = (byte)Clamp(Math.Round((diff * 1.12 + spec * 1.05) * 255.0), 0, 255);
                    pbgra[p + 0] = cb;
                    pbgra[p + 1] = cg;
                    pbgra[p + 2] = cr;
                    pbgra[p + 3] = 255;
                }
            });

            Marshal.Copy(pbgra, 0, pbd.Scan0, pbgra.Length);
            prev.UnlockBits(pbd);
            prev.Save(previewPath, ImageFormat.Png);
            prev.Dispose();
        }
    }
}
'@

$outPath = Join-Path $resolvedOutDir $OutFileName
$sw = [System.Diagnostics.Stopwatch]::StartNew()
[DarkMatterL2Generator]::Generate($Size, $outPath, $PreviewPath, $Seed, $Variant)
$sw.Stop()
$fi = Get-Item -LiteralPath $outPath
Write-Output ("Generated v{0} {1} ({2} bytes, {3}x{3}) in {4:N2}s" -f $Variant, $fi.FullName, $fi.Length, $Size, $sw.Elapsed.TotalSeconds)
if (-not [string]::IsNullOrWhiteSpace($PreviewPath)) {
    $pi = Get-Item -LiteralPath $PreviewPath
    Write-Output ("Generated preview {0} ({1} bytes)" -f $pi.FullName, $pi.Length)
}
