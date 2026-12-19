param(
    [string]$SourcePath = (Join-Path $PSScriptRoot 'harmonic_break_source.png'),
    [int]$TileRepeats = 4,
    [int]$MapSize = 4096,
    [int]$ThumbSize = 512,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos')
)

$ErrorActionPreference = 'Stop'
$resolvedSource = [System.IO.Path]::GetFullPath($SourcePath)
if (-not (Test-Path -LiteralPath $resolvedSource)) {
    throw "Source pattern not found: $resolvedSource"
}
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class HarmonicPatternGenerator
{
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }
    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

    private static double SmoothStep(double e0, double e1, double x)
    {
        double denom = e1 - e0;
        if (Math.Abs(denom) < 1e-9) return x >= e1 ? 1.0 : 0.0;
        double t = Clamp01((x - e0) / denom);
        return t * t * (3.0 - 2.0 * t);
    }

    private static byte ToByte(double v)
    {
        int i = (int)Math.Round(Clamp01(v) * 255.0);
        return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i));
    }

    private static uint HashUint(int a, int b, int c, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u;
            h ^= (uint)a * 668265263u;
            h ^= (uint)b * 2147483647u;
            h ^= (uint)c * 1597334677u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= (h >> 16);
            return h;
        }
    }

    private static double Hash01(int segId, int channelSeed)
    {
        return (HashUint(segId, channelSeed, 71, 911) & 0x00FFFFFFu) / 16777215.0;
    }

    private static double SampleBilinearWrapped(double[] field, int w, int h, double sx, double sy)
    {
        double fx = ((sx % w) + w) % w;
        double fy = ((sy % h) + h) % h;
        int x0 = (int)Math.Floor(fx);
        int y0 = (int)Math.Floor(fy);
        int x1 = (x0 + 1) % w;
        int y1 = (y0 + 1) % h;
        double tx = fx - x0;
        double ty = fy - y0;

        double v00 = field[y0 * w + x0];
        double v10 = field[y0 * w + x1];
        double v01 = field[y1 * w + x0];
        double v11 = field[y1 * w + x1];

        return Lerp(Lerp(v00, v10, tx), Lerp(v01, v11, tx), ty);
    }

    public static void Generate(string sourcePath, int tileRepeats, int mapSize, int thumbSize, string mapPath, string thumbPath)
    {
        var swTimer = Stopwatch.StartNew();
        int sw, sh;
        double[] normLum;

        using (var srcBmp = new Bitmap(sourcePath))
        {
            sw = srcBmp.Width;
            sh = srcBmp.Height;
            var rect = new Rectangle(0, 0, sw, sh);
            using (var argbBmp = new Bitmap(sw, sh, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(argbBmp))
                    g.DrawImage(srcBmp, rect);

                BitmapData data = argbBmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                byte[] raw = new byte[sw * sh * 4];
                try
                {
                    Marshal.Copy(data.Scan0, raw, 0, raw.Length);
                }
                finally
                {
                    argbBmp.UnlockBits(data);
                }

                normLum = new double[sw * sh];
                double peakLum = 0.0;
                for (int i = 0; i < sw * sh; i++)
                {
                    double b = raw[i * 4 + 0] / 255.0;
                    double gVal = raw[i * 4 + 1] / 255.0;
                    double r = raw[i * 4 + 2] / 255.0;
                    double lum = r * 0.299 + gVal * 0.587 + b * 0.114;
                    normLum[i] = lum;
                    if (lum > peakLum) peakLum = lum;
                }

                double invPeak = 1.0 / Math.Max(peakLum, 0.5);
                for (int i = 0; i < sw * sh; i++)
                    normLum[i] = Clamp01(normLum[i] * invPeak);
            }
        }

        // Thin source 3px line to crisp ~2.1px anti-aliased hairline while keeping diagonal connectivity intact
        byte[] borderTile = new byte[sw * sh];
        Parallel.For(0, sh, y =>
        {
            int ym = (y - 1 + sh) % sh;
            int yp = (y + 1) % sh;
            int rowOff = y * sw;
            for (int x = 0; x < sw; x++)
            {
                int xm = (x - 1 + sw) % sw;
                int xp = (x + 1) % sw;
                double c = normLum[rowOff + x];
                double m4 = Math.Min(Math.Min(normLum[rowOff + xm], normLum[rowOff + xp]),
                                     Math.Min(normLum[ym * sw + x], normLum[yp * sw + x]));
                double thin = 0.55 * m4 + 0.45 * c;
                borderTile[rowOff + x] = ToByte(SmoothStep(0.18, 0.85, thin));
            }
        });

        // Tile mask into full mapSize x mapSize grid (1:1 native copy when sw*tileRepeats == mapSize)
        int total = mapSize * mapSize;
        byte[] tiledBorder = new byte[total];
        byte[] tiledLum = new byte[total];
        bool exactNative = (sw * tileRepeats == mapSize) && (sh * tileRepeats == mapSize);

        if (exactNative)
        {
            Parallel.For(0, mapSize, y =>
            {
                int sy = y % sh;
                int srcRow = sy * sw;
                int dstRow = y * mapSize;
                for (int tx = 0; tx < tileRepeats; tx++)
                {
                    int dstOff = dstRow + tx * sw;
                    Buffer.BlockCopy(borderTile, srcRow, tiledBorder, dstOff, sw);
                    for (int x = 0; x < sw; x++)
                        tiledLum[dstOff + x] = ToByte(normLum[srcRow + x]);
                }
            });
        }
        else
        {
            double sFactorX = (double)(sw * tileRepeats) / mapSize;
            double sFactorY = (double)(sh * tileRepeats) / mapSize;
            Parallel.For(0, mapSize, y =>
            {
                double sy = (y + 0.5) * sFactorY - 0.5;
                int dstRow = y * mapSize;
                for (int x = 0; x < mapSize; x++)
                {
                    double sx = (x + 0.5) * sFactorX - 0.5;
                    double l = SampleBilinearWrapped(normLum, sw, sh, sx, sy);
                    tiledLum[dstRow + x] = ToByte(l);
                    tiledBorder[dstRow + x] = ToByte(SmoothStep(0.28, 0.82, l));
                }
            });
        }

        // Fast flat-array toroidal 4-connected flood-fill across entire 4K tiled map
        int[] segIds = new int[total];
        int[] queue = new int[total];
        int nextSegId = 1;
        const byte InteriorThresh = 64; // <= ~0.25 normalized luminance

        for (int i = 0; i < total; i++)
        {
            if (segIds[i] != 0 || tiledLum[i] > InteriorThresh)
                continue;

            int id = nextSegId++;
            segIds[i] = id;
            int qHead = 0;
            int qTail = 0;
            queue[qTail++] = i;

            while (qHead < qTail)
            {
                int cur = queue[qHead++];
                int cy = cur / mapSize;
                int cx = cur - cy * mapSize;

                int nx = cx + 1; if (nx == mapSize) nx = 0;
                int nIdx = cy * mapSize + nx;
                if (segIds[nIdx] == 0 && tiledLum[nIdx] <= InteriorThresh) { segIds[nIdx] = id; queue[qTail++] = nIdx; }

                nx = cx - 1; if (nx < 0) nx = mapSize - 1;
                nIdx = cy * mapSize + nx;
                if (segIds[nIdx] == 0 && tiledLum[nIdx] <= InteriorThresh) { segIds[nIdx] = id; queue[qTail++] = nIdx; }

                int ny = cy + 1; if (ny == mapSize) ny = 0;
                nIdx = ny * mapSize + cx;
                if (segIds[nIdx] == 0 && tiledLum[nIdx] <= InteriorThresh) { segIds[nIdx] = id; queue[qTail++] = nIdx; }

                ny = cy - 1; if (ny < 0) ny = mapSize - 1;
                nIdx = ny * mapSize + cx;
                if (segIds[nIdx] == 0 && tiledLum[nIdx] <= InteriorThresh) { segIds[nIdx] = id; queue[qTail++] = nIdx; }
            }
        }
        int polygonCount = nextSegId - 1;

        // Multi-source toroidal BFS to fill wall pixels with nearest interior polygon segId
        int qH = 0;
        int qT = 0;
        for (int i = 0; i < total; i++)
        {
            if (segIds[i] != 0)
                queue[qT++] = i;
        }
        while (qH < qT)
        {
            int cur = queue[qH++];
            int curId = segIds[cur];
            int cy = cur / mapSize;
            int cx = cur - cy * mapSize;

            int nx = cx + 1; if (nx == mapSize) nx = 0;
            int nIdx = cy * mapSize + nx;
            if (segIds[nIdx] == 0) { segIds[nIdx] = curId; queue[qT++] = nIdx; }

            nx = cx - 1; if (nx < 0) nx = mapSize - 1;
            nIdx = cy * mapSize + nx;
            if (segIds[nIdx] == 0) { segIds[nIdx] = curId; queue[qT++] = nIdx; }

            int ny = cy + 1; if (ny == mapSize) ny = 0;
            nIdx = ny * mapSize + cx;
            if (segIds[nIdx] == 0) { segIds[nIdx] = curId; queue[qT++] = nIdx; }

            ny = cy - 1; if (ny < 0) ny = mapSize - 1;
            nIdx = ny * mapSize + cx;
            if (segIds[nIdx] == 0) { segIds[nIdx] = curId; queue[qT++] = nIdx; }
        }

        // Capped (<= 12 steps) multi-source toroidal BFS from wall pixels for smooth bevel distance
        byte[] distToWall = new byte[total];
        for (int i = 0; i < total; i++) distToWall[i] = 255;
        const byte WallThresh = 97; // > ~0.38 normalized luminance
        const byte MaxDist = 12;

        qH = 0;
        qT = 0;
        for (int i = 0; i < total; i++)
        {
            if (tiledLum[i] > WallThresh)
            {
                distToWall[i] = 0;
                queue[qT++] = i;
            }
        }
        while (qH < qT)
        {
            int cur = queue[qH++];
            byte nextDist = (byte)(distToWall[cur] + 1);
            if (nextDist > MaxDist)
                continue;

            int cy = cur / mapSize;
            int cx = cur - cy * mapSize;

            int nx = cx + 1; if (nx == mapSize) nx = 0;
            int nIdx = cy * mapSize + nx;
            if (distToWall[nIdx] == 255) { distToWall[nIdx] = nextDist; queue[qT++] = nIdx; }

            nx = cx - 1; if (nx < 0) nx = mapSize - 1;
            nIdx = cy * mapSize + nx;
            if (distToWall[nIdx] == 255) { distToWall[nIdx] = nextDist; queue[qT++] = nIdx; }

            int ny = cy + 1; if (ny == mapSize) ny = 0;
            nIdx = ny * mapSize + cx;
            if (distToWall[nIdx] == 255) { distToWall[nIdx] = nextDist; queue[qT++] = nIdx; }

            ny = cy - 1; if (ny < 0) ny = mapSize - 1;
            nIdx = ny * mapSize + cx;
            if (distToWall[nIdx] == 255) { distToWall[nIdx] = nextDist; queue[qT++] = nIdx; }
        }

        // Write 4096x4096 BGRA data map (B=borderMask, G=segShade, R=segJitter, A=bevel)
        int mapStride = mapSize * 4;
        byte[] mapBytes = new byte[mapSize * mapStride];

        Parallel.For(0, mapSize, y =>
        {
            int rowOff = y * mapStride;
            int idxBase = y * mapSize;
            for (int x = 0; x < mapSize; x++)
            {
                int pIdx = idxBase + x;
                int segId = segIds[pIdx];
                double dWall = distToWall[pIdx] == 255 ? MaxDist : distToWall[pIdx];
                double bevel = Clamp01(0.42 + 0.58 * SmoothStep(0.6, 8.0, dWall) * (0.76 + 0.24 * Math.Sin((x + y) * 0.045)));

                int o = rowOff + x * 4;
                mapBytes[o + 0] = tiledBorder[pIdx];
                mapBytes[o + 1] = ToByte(Hash01(segId, 29));
                mapBytes[o + 2] = ToByte(Hash01(segId, 11));
                mapBytes[o + 3] = ToByte(bevel);
            }
        });

        SavePng(mapSize, mapBytes, mapPath);

        // Render 512x512 thumbnail from top-left 2048x2048 (2x2 tiles) quadrant for readable UI preview
        int thumbSrcSize = Math.Min(mapSize, Math.Max(thumbSize, mapSize / 2));
        int step = Math.Max(1, thumbSrcSize / thumbSize);
        int thumbStride = thumbSize * 4;
        byte[] thumbBytes = new byte[thumbSize * thumbStride];

        for (int ty = 0; ty < thumbSize; ty++)
        {
            for (int tx = 0; tx < thumbSize; tx++)
            {
                double borderSum = 0.0;
                int samples = 0;
                int baseX = tx * step;
                int baseY = ty * step;
                for (int sy = 0; sy < step; sy++)
                {
                    int row = (baseY + sy) * mapStride;
                    for (int sx = 0; sx < step; sx++)
                    {
                        borderSum += mapBytes[row + (baseX + sx) * 4 + 0] / 255.0;
                        samples++;
                    }
                }
                double border = borderSum / Math.Max(1, samples);

                int mIdx = (baseY + step / 2) * mapStride + (baseX + step / 2) * 4;
                double shade = mapBytes[mIdx + 1] / 255.0;
                double jitter = mapBytes[mIdx + 2] / 255.0;
                double bevel = mapBytes[mIdx + 3] / 255.0;

                double diag = (double)(tx + (thumbSize - 1 - ty)) / (2.0 * thumbSize);
                double waveDist = Math.Abs(diag - 0.50);
                double active = SmoothStep(0.155, 0.160, waveDist + (jitter - 0.5) * 0.18);

                double darkMul = Lerp(0.65, 1.38, shade) * Lerp(0.86, 1.14, bevel);
                double dr = 0.039 * darkMul;
                double dg = 0.043 * darkMul;
                double db = 0.059 * darkMul;

                double tMid = SmoothStep(0.06, 0.64, shade);
                double tHigh = SmoothStep(0.50, 0.96, shade * 0.78 + bevel * 0.32);
                double ar = Lerp(Lerp(0.282, 0.706, tMid), 0.949, tHigh);
                double ag = Lerp(Lerp(0.008, 0.024, tMid), 0.094, tHigh);
                double ab = Lerp(Lerp(0.031, 0.078, tMid), 0.149, tHigh);

                double fr = Lerp(dr, ar, active);
                double fg = Lerp(dg, ag, active);
                double fb = Lerp(db, ab, active);

                double sMul = Lerp(0.75, 1.15, bevel);
                double cr = Lerp(fr, 0.573 * sMul, border);
                double cg = Lerp(fg, 0.596 * sMul, border);
                double cb = Lerp(fb, 0.643 * sMul, border);

                int tIdx = ty * thumbStride + tx * 4;
                thumbBytes[tIdx + 0] = ToByte(cb);
                thumbBytes[tIdx + 1] = ToByte(cg);
                thumbBytes[tIdx + 2] = ToByte(cr);
                thumbBytes[tIdx + 3] = 255;
            }
        }

        SavePng(thumbSize, thumbBytes, thumbPath);
        swTimer.Stop();
        Console.WriteLine(string.Format(
            "Labeled {0} seamless polygons across {1}x{1} tiles ({2}x{2} map, {3}x{3} thumb) in {4:F1}s.",
            polygonCount, tileRepeats, mapSize, thumbSize, swTimer.Elapsed.TotalSeconds));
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

$mapOut = Join-Path $resolvedOutDir 'harmonic_breach_map.png'
$thumbOut = Join-Path $resolvedOutDir 'harmonic_breach_thumb.png'
[HarmonicPatternGenerator]::Generate($resolvedSource, $TileRepeats, $MapSize, $ThumbSize, $mapOut, $thumbOut)
Write-Output "Saved: $mapOut"
Write-Output "Saved: $thumbOut"
