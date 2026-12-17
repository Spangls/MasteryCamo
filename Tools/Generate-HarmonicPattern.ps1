param(
    [int]$MapSize = 1024,
    [int]$ThumbSize = 256,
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

public static class HarmonicPatternGenerator
{
    private const int MegaBands = 4;
    private const int BandHeight = 256;
    private const int DiagHeight = 112;
    private const int BlockHeight = 144; // BandHeight - DiagHeight
    private const int Cols = 32;
    private const int SubRows = 4;
    private const int RibbonPitch = 32; // 1024 / 32 = 32 ribbons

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

    private sealed class MosaicLayout
    {
        public readonly int[,,] BlockSegIds = new int[MegaBands, Cols, SubRows];
        public readonly int[,] DiagCuts = new int[MegaBands, Cols];
        public readonly int[,] DiagCut2 = new int[MegaBands, Cols];
        public readonly int[,] DiagShifts = new int[MegaBands, Cols];

        public MosaicLayout()
        {
            int nextId = 1000;

            for (int band = 0; band < MegaBands; band++)
            {
                // Diagonal band parameters (32 seamless diagonal ribbons per mega-band)
                for (int c = 0; c < Cols; c++)
                {
                    uint r0 = HashUint(band, c, 1, 401);
                    uint r1 = HashUint(band, c, 2, 709);
                    DiagCuts[band, c] = 36 + (int)(r0 % 38);
                    DiagCut2[band, c] = ((r0 & 3) == 0) ? (DiagCuts[band, c] + 34) : 999;
                    DiagShifts[band, c] = ((r1 % 5) == 0) ? 1 : 0;
                }

                // Interlocking polyomino grid (Cols x SubRows, wrapping around col 0..Cols-1)
                int[,] grid = new int[Cols, SubRows];
                for (int c = 0; c < Cols; c++)
                {
                    for (int r = 0; r < SubRows; r++)
                    {
                        if (grid[c, r] != 0)
                            continue;

                        uint roll = HashUint(band, c, r, 1337) % 10;
                        int segId = nextId++;

                        if (roll < 3 && TryPlaceDogleg(grid, c, r, segId, (roll & 1) == 0))
                            continue;
                        if (roll < 7 && TryPlaceElbow(grid, c, r, segId, (int)(roll % 4)))
                            continue;
                        if (TryPlaceBar(grid, c, r, segId, (roll & 1) == 0))
                            continue;

                        grid[c, r] = segId;
                    }
                }

                // Merge any remaining 1x1 cells into a neighbor so all segments are elongated or multi-cornered
                for (int c = 0; c < Cols; c++)
                {
                    for (int r = 0; r < SubRows; r++)
                    {
                        if (CountCells(grid, c, r) > 1)
                            continue;

                        int nc = (c + 1) % Cols;
                        if (grid[nc, r] != grid[c, r])
                            grid[c, r] = grid[nc, r];
                        else if (r + 1 < SubRows && grid[c, r + 1] != grid[c, r])
                            grid[c, r] = grid[c, r + 1];
                        else if (r - 1 >= 0 && grid[c, r - 1] != grid[c, r])
                            grid[c, r] = grid[c, r - 1];
                    }
                }

                for (int c = 0; c < Cols; c++)
                    for (int r = 0; r < SubRows; r++)
                        BlockSegIds[band, c, r] = grid[c, r];
            }
        }

        private static bool IsFree(int[,] grid, int c, int r)
        {
            if (r < 0 || r >= SubRows) return false;
            int wc = ((c % Cols) + Cols) % Cols;
            return grid[wc, r] == 0;
        }

        private static void SetCell(int[,] grid, int c, int r, int id)
        {
            int wc = ((c % Cols) + Cols) % Cols;
            grid[wc, r] = id;
        }

        private static bool TryPlaceDogleg(int[,] grid, int c, int r, int id, bool stepDown)
        {
            // 4-cell Z / stepped 6-corner polygon
            int dir = stepDown ? 1 : -1;
            if (IsFree(grid, c, r) && IsFree(grid, c + 1, r) && IsFree(grid, c + 1, r + dir) && IsFree(grid, c + 2, r + dir))
            {
                SetCell(grid, c, r, id);
                SetCell(grid, c + 1, r, id);
                SetCell(grid, c + 1, r + dir, id);
                SetCell(grid, c + 2, r + dir, id);
                return true;
            }
            if (IsFree(grid, c, r) && IsFree(grid, c, r + 1) && IsFree(grid, c + 1, r + 1) && IsFree(grid, c + 1, r + 2))
            {
                SetCell(grid, c, r, id);
                SetCell(grid, c, r + 1, id);
                SetCell(grid, c + 1, r + 1, id);
                SetCell(grid, c + 1, r + 2, id);
                return true;
            }
            return false;
        }

        private static bool TryPlaceElbow(int[,] grid, int c, int r, int id, int variant)
        {
            // 3-cell or 4-cell L-shaped elbow
            int dr = (variant % 2 == 0) ? 1 : -1;
            int dc = (variant < 2) ? 1 : -1;
            if (IsFree(grid, c, r) && IsFree(grid, c + dc, r) && IsFree(grid, c + dc, r + dr))
            {
                SetCell(grid, c, r, id);
                SetCell(grid, c + dc, r, id);
                SetCell(grid, c + dc, r + dr, id);
                if (IsFree(grid, c + dc * 2, r + dr))
                    SetCell(grid, c + dc * 2, r + dr, id);
                return true;
            }
            if (IsFree(grid, c, r) && IsFree(grid, c, r + 1) && IsFree(grid, c + 1, r))
            {
                SetCell(grid, c, r, id);
                SetCell(grid, c, r + 1, id);
                SetCell(grid, c + 1, r, id);
                return true;
            }
            return false;
        }

        private static bool TryPlaceBar(int[,] grid, int c, int r, int id, bool horizontal)
        {
            if (horizontal)
            {
                if (IsFree(grid, c, r) && IsFree(grid, c + 1, r))
                {
                    SetCell(grid, c, r, id);
                    SetCell(grid, c + 1, r, id);
                    if (IsFree(grid, c + 2, r))
                        SetCell(grid, c + 2, r, id);
                    return true;
                }
            }
            else
            {
                if (IsFree(grid, c, r) && IsFree(grid, c, r + 1))
                {
                    SetCell(grid, c, r, id);
                    SetCell(grid, c, r + 1, id);
                    if (IsFree(grid, c, r + 2))
                        SetCell(grid, c, r + 2, id);
                    return true;
                }
            }
            return false;
        }

        private static int CountCells(int[,] grid, int c, int r)
        {
            int target = grid[c, r];
            int count = 0;
            for (int dc = -2; dc <= 2; dc++)
            {
                int wc = ((c + dc) % Cols + Cols) % Cols;
                for (int nr = Math.Max(0, r - 2); nr <= Math.Min(SubRows - 1, r + 2); nr++)
                {
                    if (grid[wc, nr] == target) count++;
                }
            }
            return count;
        }

        public int SampleSegmentId(double px, double py)
        {
            double wx = ((px % 1024.0) + 1024.0) % 1024.0;
            double wy = ((py % 1024.0) + 1024.0) % 1024.0;

            int band = (int)(wy / BandHeight) % MegaBands;
            double yLocal = wy - band * BandHeight;

            if (yLocal < DiagHeight)
            {
                // Sleek 45-degree diagonal ribbons with staggered cuts & stepped elbows
                double diagU = wx + yLocal;
                int col = ((int)Math.Floor(diagU / RibbonPitch) % Cols + Cols) % Cols;
                int slice = 0;
                if (yLocal >= DiagCut2[band, col])
                    slice = 2;
                else if (yLocal >= DiagCuts[band, col])
                    slice = 1;

                // Optional stepped bend into adjacent column on lower slice to create angled L-doglegs
                if (slice == 1 && DiagShifts[band, col] == 1 && yLocal > DiagCuts[band, col] + 18.0)
                {
                    col = (col + 1) % Cols;
                }

                return 50000 + band * 200 + col * 4 + slice;
            }
            else
            {
                // Interlocking L-shapes, 6-corner Z-doglegs, and elongated bars
                double yBlock = yLocal - DiagHeight;
                int subRow = Math.Min(SubRows - 1, Math.Max(0, (int)(yBlock * SubRows / BlockHeight)));
                int col = ((int)(wx * Cols / 1024.0) % Cols + Cols) % Cols;
                return BlockSegIds[band, col, subRow];
            }
        }
    }

    public static void Generate(int mapSize, int thumbSize, string mapPath, string thumbPath)
    {
        var layout = new MosaicLayout();
        int mapStride = mapSize * 4;
        byte[] mapBytes = new byte[mapSize * mapStride];

        // 8-direction border probe offsets for razor-crisp ~3px anti-aliased borders
        double[] dirX = { 1, -1, 0, 0, 0.7071, -0.7071, 0.7071, -0.7071 };
        double[] dirY = { 0, 0, 1, -1, 0.7071, 0.7071, -0.7071, -0.7071 };

        Parallel.For(0, mapSize, y =>
        {
            int rowOff = y * mapStride;
            for (int x = 0; x < mapSize; x++)
            {
                double px = x + 0.5;
                double py = y + 0.5;
                int segId = layout.SampleSegmentId(px, py);

                double segJitter = Hash01(segId, 11);
                double segShade = Hash01(segId, 29);

                // Compute smooth distance to nearest different segment (0 at edge, 1 inside)
                double minDist = 3.2;
                double[] radii = { 0.7, 1.3, 1.9, 2.5 };
                for (int ri = 0; ri < radii.Length; ri++)
                {
                    double r = radii[ri];
                    bool hit = false;
                    for (int d = 0; d < 8; d++)
                    {
                        if (layout.SampleSegmentId(px + dirX[d] * r, py + dirY[d] * r) != segId)
                        {
                            hit = true;
                            break;
                        }
                    }
                    if (hit)
                    {
                        minDist = r;
                        break;
                    }
                }

                double borderMask = 1.0 - SmoothStep(1.1, 2.3, minDist);
                double bevel = Clamp01(0.42 + 0.58 * SmoothStep(1.0, 3.2, minDist) * (0.7 + 0.3 * Math.Sin((px + py) * 0.045)));

                int idx = rowOff + x * 4;
                // BGRA in byte array: B=borderMask, G=segShade, R=segJitter, A=bevel
                mapBytes[idx + 0] = ToByte(borderMask);
                mapBytes[idx + 1] = ToByte(segShade);
                mapBytes[idx + 2] = ToByte(segJitter);
                mapBytes[idx + 3] = ToByte(bevel);
            }
        });

        SavePng(mapSize, mapBytes, mapPath);

        // Render visual 256x256 RGB preview directly from the data map (4x4 downsampled crisp mosaic)
        int thumbStride = thumbSize * 4;
        byte[] thumbBytes = new byte[thumbSize * thumbStride];
        int step = mapSize / thumbSize;

        for (int ty = 0; ty < thumbSize; ty++)
        {
            for (int tx = 0; tx < thumbSize; tx++)
            {
                int mx = tx * step;
                int my = ty * step;
                int mIdx = my * mapStride + mx * 4;

                double border = mapBytes[mIdx + 0] / 255.0;
                double shade  = mapBytes[mIdx + 1] / 255.0;
                double jitter = mapBytes[mIdx + 2] / 255.0;
                double bevel  = mapBytes[mIdx + 3] / 255.0;

                double diag = (double)(tx + (thumbSize - 1 - ty)) / (2.0 * thumbSize);
                double active = SmoothStep(0.36, 0.58, diag + (jitter - 0.5) * 0.22);

                double darkMul = Lerp(0.78, 1.24, shade) * Lerp(0.88, 1.12, bevel);
                double dr = 0.15 * darkMul;
                double dg = 0.17 * darkMul;
                double db = 0.21 * darkMul;

                double tone = Clamp01(shade * 0.72 + bevel * 0.30);
                double ar = Lerp(0.48, 1.00, tone);
                double ag = Lerp(0.03, 0.26, tone);
                double ab = Lerp(0.11, 0.44, tone);

                double fr = Lerp(dr, ar, active);
                double fg = Lerp(dg, ag, active);
                double fb = Lerp(db, ab, active);

                // Crisp pure-white interlocking borders
                double cr = Lerp(fr, 1.0, border);
                double cg = Lerp(fg, 1.0, border);
                double cb = Lerp(fb, 1.0, border);

                int tIdx = ty * thumbStride + tx * 4;
                thumbBytes[tIdx + 0] = ToByte(cb);
                thumbBytes[tIdx + 1] = ToByte(cg);
                thumbBytes[tIdx + 2] = ToByte(cr);
                thumbBytes[tIdx + 3] = 255;
            }
        }

        SavePng(thumbSize, thumbBytes, thumbPath);
        Console.WriteLine(string.Format("Generated {0}x{0} Harmonic Breach data map and {1}x{1} preview.", mapSize, thumbSize));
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
[HarmonicPatternGenerator]::Generate($MapSize, $ThumbSize, $mapOut, $thumbOut)
Write-Output "Saved: $mapOut"
Write-Output "Saved: $thumbOut"
