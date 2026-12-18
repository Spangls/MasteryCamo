param(
    [int]$Size = 1024,
    [string]$ManifestPath = (Join-Path $PSScriptRoot 'bot_camo_manifest.json'),
    [string]$OutDir = (Join-Path $PSScriptRoot '..\Assets\SampleCamos\BotPack'),
    [string]$GeneratedCsPath = (Join-Path $PSScriptRoot '..\Client\BotCamoPresets.g.cs'),
    [string]$ContactSheetPath = '',
    [string[]]$Patterns = @()
)

$ErrorActionPreference = 'Stop'
$resolvedManifest = [System.IO.Path]::GetFullPath($ManifestPath)
$resolvedOutDir = [System.IO.Path]::GetFullPath($OutDir)
$resolvedCsPath = [System.IO.Path]::GetFullPath($GeneratedCsPath)
New-Item -ItemType Directory -Force -Path $resolvedOutDir | Out-Null
New-Item -ItemType Directory -Force -Path (Split-Path $resolvedCsPath -Parent) | Out-Null

$manifest = Get-Content -LiteralPath $resolvedManifest -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $manifest.camos -or $manifest.camos.Count -eq 0) {
    throw "No camos found in manifest: $resolvedManifest"
}

Add-Type -ReferencedAssemblies 'System.Drawing' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public sealed class BotCamoSpec
{
    public string Id;
    public string Name;
    public string Category;
    public string Pattern;
    public string Description;
    public int Seed;
    public double ScaleX;
    public double ScaleY;
    public double AngleDeg;
    public double WarpAmp;
    public double[] Thresholds;
    public string[] ColorHexes;
    public int L3ColorIndex;
    public double BaseScale;
    public double Metallic;
    public double Smoothness;
}

public static class BotCamoPackGenerator
{
    private const double TwoPi = Math.PI * 2.0;

    private struct Rgb
    {
        public double R, G, B;
        public Rgb(double r, double g, double b) { R = r; G = g; B = b; }
    }

    private struct CellPoint
    {
        public double X, Y;
        public double Hash0, Hash1;
    }

    private struct CellGrid
    {
        public int Grid;
        public CellPoint[] Cells;
    }

    private static Rgb ParseHex(string hex)
    {
        string s = hex.Trim().TrimStart('#');
        int r = int.Parse(s.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        int g = int.Parse(s.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        int b = int.Parse(s.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Rgb(r / 255.0, g / 255.0, b / 255.0);
    }

    private static Rgb LerpRgb(Rgb a, Rgb b, double t)
    {
        t = Clamp01(t);
        return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    private static double Fade(double t) { return t * t * t * (t * (t * 6.0 - 15.0) + 10.0); }
    private static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
    private static double Clamp01(double x) { return x < 0.0 ? 0.0 : (x > 1.0 ? 1.0 : x); }
    private static double Frac(double x) { return x - Math.Floor(x); }

    private static double SmoothStep(double edge0, double edge1, double x)
    {
        double d = edge1 - edge0;
        if (Math.Abs(d) < 1e-9) return x >= edge1 ? 1.0 : 0.0;
        double t = Clamp01((x - edge0) / d);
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

    private static double Hash2D(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u;
            h ^= (uint)x * 668265263u;
            h ^= (uint)y * 2147483647u;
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

        double d00 = Lerp(c000, c100, fy);
        double d10 = Lerp(c010, c110, fy);
        double d01 = Lerp(c001, c101, fy);
        double d11 = Lerp(c011, c111, fy);
        return Lerp(Lerp(d00, d10, fz), Lerp(d01, d11, fz), fw) * 2.0 - 1.0;
    }

    private static double TorusFbm(double u, double v, int kU, int kV, double radius, int octaves, int seed)
    {
        double ax = TwoPi * kU * u;
        double ay = TwoPi * kV * v;
        double cx = Math.Cos(ax), sx = Math.Sin(ax);
        double cy = Math.Cos(ay), sy = Math.Sin(ay);

        double sum = 0.0, amp = 1.0, norm = 0.0, freq = radius;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise4D(cx * freq, sx * freq, cy * freq, sy * freq, seed + i * 97);
            norm += amp;
            amp *= 0.5;
            freq *= 2.0;
        }
        return sum / norm;
    }

    private static CellGrid BuildCellGrid(int grid, int seed)
    {
        var rng = new Random(seed);
        var cells = new CellPoint[grid * grid];
        for (int gy = 0; gy < grid; gy++)
        {
            for (int gx = 0; gx < grid; gx++)
            {
                cells[gy * grid + gx] = new CellPoint
                {
                    X = Frac((gx + 0.15 + 0.70 * rng.NextDouble()) / grid),
                    Y = Frac((gy + 0.15 + 0.70 * rng.NextDouble()) / grid),
                    Hash0 = rng.NextDouble(),
                    Hash1 = rng.NextDouble()
                };
            }
        }
        return new CellGrid { Grid = grid, Cells = cells };
    }

    private static Rgb EvalSpray(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        double wx = TorusFbm(u, v, 2, 2, 1.3, 3, s.Seed + 11) * s.WarpAmp;
        double wy = TorusFbm(u, v, 2, 2, 1.3, 3, s.Seed + 29) * s.WarpAmp;
        double uw = Frac(u + wx), vw = Frac(v + wy);

        int ku = Math.Abs(s.AngleDeg) > 25 ? 2 : 1;
        int kv = 3;
        double sign = s.AngleDeg >= 0 ? 1.0 : -1.0;
        double band = 0.5 + 0.5 * Math.Sin(TwoPi * (ku * uw + sign * kv * vw) + 2.2 * TorusFbm(uw, vw, 2, 3, 1.2, 2, s.Seed + 47));
        double cloud1 = 0.5 + 0.5 * TorusFbm(uw, vw, 3, 3, 1.4, 3, s.Seed + 71);
        double cloud2 = 0.5 + 0.5 * TorusFbm(uw, vw, 4, 4, 1.6, 3, s.Seed + 113);

        // Overspray micro-speckle
        double sp = 0.5 + 0.5 * TorusFbm(u, v, 48, 48, 1.8, 2, s.Seed + 157);
        double mist = (sp - 0.5) * 0.14;

        double m1 = SmoothStep(s.Thresholds[0] - 0.12, s.Thresholds[0] + 0.12, band * 0.62 + cloud1 * 0.38 + mist);
        double m2 = SmoothStep(s.Thresholds[1] - 0.11, s.Thresholds[1] + 0.11, (1.0 - band) * 0.45 + cloud2 * 0.55 + mist);

        Rgb col = LerpRgb(pal[0], pal[1], m1);
        if (pal.Length > 2)
            col = LerpRgb(col, pal[2], m2 * 0.85);
        return col;
    }

    private static Rgb EvalFlora(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        // Horizontally/diagonally stretched independent overlapping blotches (VSR-98 style)
        int sx = Math.Max(1, (int)Math.Round(2 * s.ScaleX));
        int sy = Math.Max(3, (int)Math.Round(4 * s.ScaleY));
        double shear = Math.Sin(s.AngleDeg * Math.PI / 180.0) * 0.40;

        double wu1 = Frac(u + TorusFbm(u, v, 2, 3, 1.25, 3, s.Seed + 17) * (s.WarpAmp * 1.35) + shear * Math.Sin(TwoPi * v));
        double wv1 = Frac(v + TorusFbm(u, v, 2, 3, 1.25, 3, s.Seed + 37) * (s.WarpAmp * 0.48));
        double lobe1 = 0.5 + 0.5 * TorusFbm(wu1, wv1, sx, sy, 1.30, 2, s.Seed + 59);
        double finger1 = 0.5 + 0.5 * TorusFbm(wu1, wv1, sx * 2, sy * 2, 1.20, 2, s.Seed + 83);
        double field1 = lobe1 * 0.88 + finger1 * 0.12;

        double wu2 = Frac(u + 0.37 + TorusFbm(u, v, 2, 3, 1.30, 3, s.Seed + 131) * (s.WarpAmp * 1.45) - shear * Math.Sin(TwoPi * v));
        double wv2 = Frac(v + 0.29 + TorusFbm(u, v, 2, 3, 1.30, 3, s.Seed + 163) * (s.WarpAmp * 0.52));
        double lobe2 = 0.5 + 0.5 * TorusFbm(wu2, wv2, sx, sy + 1, 1.35, 2, s.Seed + 197);
        double finger2 = 0.5 + 0.5 * TorusFbm(wu2, wv2, sx * 2, (sy + 1) * 2, 1.20, 2, s.Seed + 227);
        double field2 = lobe2 * 0.88 + finger2 * 0.12;

        double m1 = SmoothStep(s.Thresholds[0] - 0.014, s.Thresholds[0] + 0.014, field1);
        double m2 = SmoothStep(s.Thresholds[1] - 0.014, s.Thresholds[1] + 0.014, field2);

        Rgb col = LerpRgb(pal[0], pal[1], m1);
        if (pal.Length > 2)
            col = LerpRgb(col, pal[2], m2);
        return col;
    }

    private static Rgb EvalDigital(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        // Two-scale strictly periodic pixel grid (coarse 28x38 stretched, fine 84x114 micro-pixels)
        int cx = (int)Math.Round(26 * s.ScaleX);
        int cy = (int)Math.Round(36 * s.ScaleY);
        int fx = cx * 3;
        int fy = cy * 3;

        double uc = (Math.Floor(u * cx) + 0.5) / cx;
        double vc = (Math.Floor(v * cy) + 0.5) / cy;
        double uf = (Math.Floor(u * fx) + 0.5) / fx;
        double vf = (Math.Floor(v * fy) + 0.5) / fy;

        double c1 = 0.5 + 0.5 * TorusFbm(uc, vc, 2, 3, 1.4, 3, s.Seed + 19);
        double f1 = 0.5 + 0.5 * TorusFbm(uf, vf, 5, 7, 1.5, 2, s.Seed + 41);
        double v1 = c1 * 0.72 + f1 * 0.28;

        double c2 = 0.5 + 0.5 * TorusFbm(Frac(uc + 0.41), Frac(vc + 0.23), 2, 3, 1.45, 3, s.Seed + 89);
        double f2 = 0.5 + 0.5 * TorusFbm(Frac(uf + 0.41), Frac(vf + 0.23), 5, 7, 1.55, 2, s.Seed + 113);
        double v2 = c2 * 0.70 + f2 * 0.30;

        int cellX = ((int)Math.Floor(u * fx) % fx + fx) % fx;
        int cellY = ((int)Math.Floor(v * fy) % fy + fy) % fy;
        double speck = Hash2D(cellX, cellY, s.Seed + 173);

        Rgb col = pal[0];
        if (v1 > s.Thresholds[0]) col = pal[1];
        if (pal.Length > 2 && v2 > s.Thresholds[1]) col = pal[2];
        if (pal.Length > 3 && (v1 * 0.5 + speck * 0.5) > s.Thresholds[2]) col = pal[3];
        return col;
    }

    private static Rgb EvalSplinter(double u, double v, BotCamoSpec s, Rgb[] pal, CellGrid cg)
    {
        // Periodic anisotropic Voronoi on 20x20 grid -> ~400 shards matching ~4 Digital squares
        double ang = s.AngleDeg * Math.PI / 180.0;
        double ca = Math.Cos(ang), sa = Math.Sin(ang);
        double invSx = 1.0 / Math.Max(0.4, s.ScaleX);
        double invSy = 1.0 / Math.Max(0.4, s.ScaleY);

        int n = cg.Grid;
        int gx0 = (int)Math.Floor(u * n);
        int gy0 = (int)Math.Floor(v * n);

        double best1 = 1e9, best2 = 1e9;
        int bestIdx = 0;

        for (int oy = -2; oy <= 2; oy++)
        {
            int wy = ((gy0 + oy) % n + n) % n;
            int rowBase = wy * n;
            for (int ox = -2; ox <= 2; ox++)
            {
                int wx = ((gx0 + ox) % n + n) % n;
                int i = rowBase + wx;
                CellPoint pt = cg.Cells[i];

                double dx = u - pt.X;
                double dy = v - pt.Y;
                if (dx > 0.5) dx -= 1.0; else if (dx < -0.5) dx += 1.0;
                if (dy > 0.5) dy -= 1.0; else if (dy < -0.5) dy += 1.0;

                double rx = (dx * ca + dy * sa) * invSx;
                double ry = (-dx * sa + dy * ca) * invSy;
                double d2 = rx * rx + ry * ry;

                if (d2 < best1)
                {
                    best2 = best1;
                    best1 = d2;
                    bestIdx = i;
                }
                else if (d2 < best2)
                {
                    best2 = d2;
                }
            }
        }

        double edge = Math.Sqrt(best2) - Math.Sqrt(best1);
        CellPoint bestPt = cg.Cells[bestIdx];
        double macro = 0.5 + 0.5 * TorusFbm(bestPt.X, bestPt.Y, 3, 3, 1.35, 2, s.Seed + 91);
        double selector = macro * 0.38 + bestPt.Hash0 * 0.62;

        Rgb c = pal[0];
        if (pal.Length >= 4 && selector > s.Thresholds[2]) c = pal[3];
        else if (pal.Length >= 3 && selector > s.Thresholds[1]) c = pal[2];
        else if (selector > s.Thresholds[0]) c = pal[1];

        double border = 1.0 - SmoothStep(0.0, 0.0018, edge);
        return LerpRgb(c, new Rgb(c.R * 0.80, c.G * 0.80, c.B * 0.80), border * 0.5);
    }

    private static Rgb EvalStripes(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        double wx = TorusFbm(u, v, 3, 3, 1.35, 3, s.Seed + 13) * s.WarpAmp;
        double wy = TorusFbm(u, v, 3, 3, 1.35, 3, s.Seed + 31) * s.WarpAmp;
        double uw = Frac(u + wx), vw = Frac(v + wy);

        int ku = s.AngleDeg >= 0 ? 4 : -4;
        int kv = 4;
        double diag1 = 0.5 + 0.5 * Math.Sin(TwoPi * (ku * uw + kv * vw) + 1.4 * TorusFbm(uw, vw, 4, 4, 1.4, 2, s.Seed + 53));
        double break1 = 0.5 + 0.5 * TorusFbm(uw, vw, 2, 3, 1.3, 3, s.Seed + 79);
        double stroke1 = diag1 * 0.70 + break1 * 0.30;

        double diag2 = 0.5 + 0.5 * Math.Sin(TwoPi * (ku * uw + kv * vw + 0.38) + 1.6 * TorusFbm(uw, vw, 5, 5, 1.5, 2, s.Seed + 109));
        double break2 = 0.5 + 0.5 * TorusFbm(Frac(uw + 0.27), Frac(vw + 0.19), 3, 2, 1.4, 3, s.Seed + 139);
        double stroke2 = diag2 * 0.65 + break2 * 0.35;

        double m1 = SmoothStep(s.Thresholds[0] - 0.03, s.Thresholds[0] + 0.03, stroke1);
        double m2 = SmoothStep(s.Thresholds[1] - 0.025, s.Thresholds[1] + 0.025, stroke2);

        Rgb col = LerpRgb(pal[0], pal[1], m1);
        if (pal.Length > 2)
            col = LerpRgb(col, pal[2], m2);
        return col;
    }

    private static Rgb EvalTopo(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        double wx = TorusFbm(u, v, 2, 2, 1.1, 2, s.Seed + 17) * s.WarpAmp;
        double wy = TorusFbm(u, v, 2, 2, 1.1, 2, s.Seed + 37) * s.WarpAmp;
        double uw = Frac(u + wx), vw = Frac(v + wy);

        double elev = 0.5 + 0.5 * TorusFbm(uw, vw, 2, 2, 1.15, 3, s.Seed + 61);
        double wave = 0.22 * Math.Sin(TwoPi * (uw + 2 * vw));
        double f = elev + wave;

        double zone = SmoothStep(s.Thresholds[0] - 0.02, s.Thresholds[0] + 0.02, elev);
        Rgb baseCol = LerpRgb(pal[0], pal[1], zone);

        double phase = f * 7.5;
        double tri = Math.Abs(2.0 * Frac(phase) - 1.0);
        double lineMask = SmoothStep(s.Thresholds[1] + 0.14, s.Thresholds[1] + 0.22, tri);

        if (pal.Length > 2)
            return LerpRgb(baseCol, pal[2], lineMask);
        return baseCol;
    }

    private static Rgb EvalTiger(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        // Sleek horizontally stretched tapered tiger-stripe bands
        double shear = Math.Sin(s.AngleDeg * Math.PI / 180.0) * 0.35;
        double wu = Frac(u + TorusFbm(u, v, 2, 4, 1.25, 2, s.Seed + 19) * (s.WarpAmp * 0.90));
        double wv = Frac(v + shear * Math.Sin(TwoPi * u) + TorusFbm(u, v, 2, 4, 1.30, 2, s.Seed + 41) * (s.WarpAmp * 0.38));

        double band = 0.5 + 0.5 * Math.Sin(TwoPi * (1.0 * wu + 5.0 * wv) + 1.15 * TorusFbm(wu, wv, 3, 5, 1.3, 2, s.Seed + 71));
        double breakMask = 0.5 + 0.5 * TorusFbm(wu, wv, 2, 3, 1.20, 2, s.Seed + 103);
        double edgeRipple = 0.5 + 0.5 * TorusFbm(wu, wv, 5, 9, 1.4, 2, s.Seed + 149);
        double stripe = band * 0.72 + breakMask * 0.20 + edgeRipple * 0.08;

        double outer = SmoothStep(s.Thresholds[0] - 0.022, s.Thresholds[0] + 0.022, stripe);
        double inner = SmoothStep(s.Thresholds[1] - 0.022, s.Thresholds[1] + 0.022, stripe);

        Rgb col = LerpRgb(pal[0], pal[1], outer);
        if (pal.Length > 2)
            col = LerpRgb(col, pal[2], inner);
        return col;
    }

    private static Rgb EvalHex(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        // Strictly periodic regular hexagonal lattice (~2.7x smaller than baseline): ny = round(nx * 0.8660254)
        int nx = (int)Math.Round(38 * s.ScaleX);
        if (nx % 2 != 0) nx++;
        int ny = Math.Max(8, (int)Math.Round(nx * 0.8660254 * s.ScaleY / s.ScaleX));

        double gx = u * nx;
        double gy = v * ny;
        int baseCol = (int)Math.Floor(gx);
        int baseRow = (int)Math.Floor(gy);

        double best1 = 1e9, best2 = 1e9;
        double bestU = u, bestV = v;

        for (int dc = -1; dc <= 1; dc++)
        {
            int c = baseCol + dc;
            int wc = ((c % nx) + nx) % nx;
            double shift = ((wc & 1) == 1) ? 0.5 : 0.0;
            for (int dr = -1; dr <= 1; dr++)
            {
                int r = baseRow + dr;
                double cx = (c + 0.5) / nx;
                double cy = (r + 0.5 + shift) / ny;
                double dx = u - cx;
                double dy = v - cy;
                double d2 = dx * dx + dy * dy;
                if (d2 < best1)
                {
                    best2 = best1;
                    best1 = d2;
                    bestU = Frac(cx);
                    bestV = Frac(cy);
                }
                else if (d2 < best2)
                {
                    best2 = d2;
                }
            }
        }

        double edge = (Math.Sqrt(best2) - Math.Sqrt(best1)) * nx;
        double patch = 0.5 + 0.5 * TorusFbm(bestU, bestV, 3, 3, 1.35, 3, s.Seed + 29);
        double cellHash = Hash2D((int)(bestU * nx * 2), (int)(bestV * ny * 2), s.Seed + 71);
        double sel = patch * 0.72 + cellHash * 0.28;

        Rgb cHex = pal[0];
        if (sel > s.Thresholds[1] && pal.Length > 2) cHex = pal[2];
        else if (sel > s.Thresholds[0]) cHex = pal[1];

        double groove = 1.0 - SmoothStep(0.02, 0.11, edge);
        Rgb borderCol = pal.Length > 3 ? pal[3] : new Rgb(pal[0].R * 0.5, pal[0].G * 0.5, pal[0].B * 0.5);
        return LerpRgb(cHex, borderCol, groove);
    }

    private static Rgb EvalReptile(double u, double v, BotCamoSpec s, Rgb[] pal, CellGrid cg)
    {
        double ang = s.AngleDeg * Math.PI / 180.0;
        double ca = Math.Cos(ang), sa = Math.Sin(ang);
        double invSx = 1.0 / Math.Max(0.5, s.ScaleX);
        double invSy = 1.0 / Math.Max(0.5, s.ScaleY);

        double wu = Frac(u + TorusFbm(u, v, 5, 5, 1.3, 2, s.Seed + 13) * 0.006);
        double wv = Frac(v + TorusFbm(u, v, 5, 5, 1.3, 2, s.Seed + 31) * 0.006);

        int n = cg.Grid;
        int gx0 = (int)Math.Floor(wu * n);
        int gy0 = (int)Math.Floor(wv * n);

        double best1 = 1e9, best2 = 1e9;
        int bestIdx = 0;

        for (int oy = -2; oy <= 2; oy++)
        {
            int wy = ((gy0 + oy) % n + n) % n;
            int rowBase = wy * n;
            for (int ox = -2; ox <= 2; ox++)
            {
                int wx = ((gx0 + ox) % n + n) % n;
                int i = rowBase + wx;
                CellPoint pt = cg.Cells[i];

                double dx = wu - pt.X;
                double dy = wv - pt.Y;
                if (dx > 0.5) dx -= 1.0; else if (dx < -0.5) dx += 1.0;
                if (dy > 0.5) dy -= 1.0; else if (dy < -0.5) dy += 1.0;

                double rx = (dx * ca + dy * sa) * invSx;
                double ry = (-dx * sa + dy * ca) * invSy;
                double d2 = rx * rx + ry * ry;
                if (d2 < best1) { best2 = best1; best1 = d2; bestIdx = i; }
                else if (d2 < best2) { best2 = d2; }
            }
        }

        double edge = Math.Sqrt(best2) - Math.Sqrt(best1);
        double dome = SmoothStep(0.0, 0.012, edge);
        CellPoint bestPt = cg.Cells[bestIdx];
        double blotch = 0.5 + 0.5 * TorusFbm(bestPt.X, bestPt.Y, 3, 3, 1.35, 3, s.Seed + 97);
        double sel = blotch * 0.78 + bestPt.Hash0 * 0.22;

        Rgb scCol = pal[0];
        if (sel > s.Thresholds[1] && pal.Length > 2) scCol = pal[2];
        else if (sel > s.Thresholds[0]) scCol = pal[1];

        Rgb domed = new Rgb(scCol.R * Lerp(0.84, 1.08, dome), scCol.G * Lerp(0.84, 1.08, dome), scCol.B * Lerp(0.84, 1.08, dome));
        Rgb crevice = pal.Length > 3 ? pal[3] : new Rgb(0.08, 0.08, 0.09);
        return LerpRgb(crevice, domed, SmoothStep(0.0008, 0.0052, edge));
    }

    private static Rgb EvalDragon(double u, double v, BotCamoSpec s, Rgb[] pal)
    {
        // Periodic staggered scalloped wave-scales (~2.8x smaller than baseline)
        int nx = (int)Math.Round(20 * s.ScaleX);
        int ny = (int)Math.Round(28 * s.ScaleY);

        double wAmp = s.WarpAmp * 0.42;
        double wu = Frac(u + TorusFbm(u, v, 3, 3, 1.25, 2, s.Seed + 17) * wAmp);
        double wv = Frac(v + TorusFbm(u, v, 3, 3, 1.25, 2, s.Seed + 41) * wAmp);

        double gx = wu * nx;
        double gy = wv * ny;
        int col0 = (int)Math.Floor(gx);
        int row0 = (int)Math.Floor(gy);

        double bestDist = 1e9;
        int bestLayer = -1000;
        double bestCellU = 0, bestCellV = 0;

        for (int dr = -2; dr <= 2; dr++)
        {
            int r = row0 + dr;
            int wr = ((r % ny) + ny) % ny;
            double shift = ((wr & 1) == 1) ? 0.5 : 0.0;
            for (int dc = -1; dc <= 1; dc++)
            {
                int c = col0 + dc;
                double cx = c + 0.5 + shift;
                double cy = r + 0.5;
                double dx = gx - cx;
                double dy = gy - cy;
                double d = Math.Sqrt(dx * dx + dy * dy * 0.92);
                if (d < 0.86)
                {
                    // Upper rows overlap lower rows cleanly like armor scales
                    if (r > bestLayer || (r == bestLayer && d < bestDist))
                    {
                        bestLayer = r;
                        bestDist = d;
                        bestCellU = Frac(cx / nx);
                        bestCellV = Frac(cy / ny);
                    }
                }
            }
        }

        double patch = 0.5 + 0.5 * TorusFbm(bestCellU, bestCellV, 3, 3, 1.3, 2, s.Seed + 83);
        double rimBand = SmoothStep(0.62, 0.72, bestDist) * (1.0 - SmoothStep(0.79, 0.86, bestDist));
        double outerBorder = SmoothStep(0.79, 0.85, bestDist);

        Rgb bodyCol = patch > s.Thresholds[0] ? pal[1] : pal[0];
        Rgb crestCol = pal.Length > 2 ? pal[2] : pal[1];
        Rgb darkEdge = pal.Length > 3 ? pal[3] : new Rgb(0.07, 0.08, 0.10);

        Rgb res = LerpRgb(bodyCol, crestCol, rimBand * (patch > 0.38 ? 0.95 : 0.45));
        res = LerpRgb(res, darkEdge, outerBorder);
        return res;
    }

    private static byte ToByte(double x)
    {
        int i = (int)Math.Round(Clamp01(x) * 255.0);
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

    public static void GenerateAll(BotCamoSpec[] specs, int size, string outDir, string contactSheetPath)
    {
        double[] ox = { -0.25, 0.25, -0.25, 0.25 };
        double[] oy = { -0.25, -0.25, 0.25, 0.25 };

        var previewSamples = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

        foreach (BotCamoSpec spec in specs)
        {
            var pal = new Rgb[spec.ColorHexes.Length];
            for (int i = 0; i < spec.ColorHexes.Length; i++)
                pal[i] = ParseHex(spec.ColorHexes[i]);

            CellGrid cg = default(CellGrid);
            if (spec.Pattern == "Splinter")
                cg = BuildCellGrid(20, spec.Seed + 5);
            else if (spec.Pattern == "Reptile")
                cg = BuildCellGrid(32, spec.Seed + 5);

            byte[] bgra = new byte[size * size * 4];

            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    double sr = 0, sg = 0, sb = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        double u = Frac((x + 0.5 + ox[k]) / size);
                        double v = Frac((y + 0.5 + oy[k]) / size);

                        Rgb c;
                        switch (spec.Pattern)
                        {
                            case "Spray": c = EvalSpray(u, v, spec, pal); break;
                            case "Flora": c = EvalFlora(u, v, spec, pal); break;
                            case "Digital": c = EvalDigital(u, v, spec, pal); break;
                            case "Splinter": c = EvalSplinter(u, v, spec, pal, cg); break;
                            case "Stripes": c = EvalStripes(u, v, spec, pal); break;
                            case "Topo": c = EvalTopo(u, v, spec, pal); break;
                            case "Tiger": c = EvalTiger(u, v, spec, pal); break;
                            case "Hex": c = EvalHex(u, v, spec, pal); break;
                            case "Reptile": c = EvalReptile(u, v, spec, pal, cg); break;
                            case "Dragon": c = EvalDragon(u, v, spec, pal); break;
                            default: c = pal[0]; break;
                        }

                        // Subtle periodic paint/cloth micro-grain so matte surfaces have tactile depth
                        double grain = TorusFbm(u, v, 32, 32, 1.4, 2, spec.Seed + 911) * 0.026;
                        sr += Clamp01(c.R + grain);
                        sg += Clamp01(c.G + grain);
                        sb += Clamp01(c.B + grain);
                    }

                    int idx = (y * size + x) * 4;
                    bgra[idx + 2] = ToByte(sr * 0.25);
                    bgra[idx + 1] = ToByte(sg * 0.25);
                    bgra[idx + 0] = ToByte(sb * 0.25);
                    bgra[idx + 3] = 255;
                }
            });

            string outPath = System.IO.Path.Combine(outDir, spec.Id + ".png");
            SaveBgra(outPath, size, size, bgra);
            CheckSeams(spec.Id, bgra, size);

            if (!string.IsNullOrWhiteSpace(contactSheetPath) && !previewSamples.ContainsKey(spec.Pattern))
                previewSamples[spec.Pattern] = bgra;
        }

        if (!string.IsNullOrWhiteSpace(contactSheetPath))
        {
            string[] order = { "Spray", "Flora", "Digital", "Splinter", "Stripes", "Topo", "Tiger", "Hex", "Reptile", "Dragon" };
            int tile = 256;
            int cols = 5, rows = 2;
            int w = cols * tile, h = rows * tile;
            byte[] sheet = new byte[w * h * 4];

            for (int idxP = 0; idxP < order.Length; idxP++)
            {
                byte[] src;
                if (!previewSamples.TryGetValue(order[idxP], out src))
                    continue;

                int gx = (idxP % cols) * tile;
                int gy = (idxP / cols) * tile;

                for (int ty = 0; ty < tile; ty++)
                {
                    int sy = (ty * size) / tile;
                    for (int tx = 0; tx < tile; tx++)
                    {
                        int sx = (tx * size) / tile;
                        int sIdx = (sy * size + sx) * 4;
                        int dIdx = ((gy + ty) * w + (gx + tx)) * 4;
                        sheet[dIdx + 0] = src[sIdx + 0];
                        sheet[dIdx + 1] = src[sIdx + 1];
                        sheet[dIdx + 2] = src[sIdx + 2];
                        sheet[dIdx + 3] = 255;
                    }
                }
            }

            SaveBgra(contactSheetPath, w, h, sheet);
            Console.WriteLine("Saved contact sheet: " + contactSheetPath);
        }
    }

    private static void CheckSeams(string label, byte[] bgra, int size)
    {
        int maxWrapX = 0, maxIntX = 0, maxWrapY = 0, maxIntY = 0;
        for (int y = 0; y < size; y++)
        {
            for (int ch = 0; ch < 3; ch++)
            {
                int dw = Math.Abs(bgra[(y * size + (size - 1)) * 4 + ch] - bgra[(y * size + 0) * 4 + ch]);
                if (dw > maxWrapX) maxWrapX = dw;
                int di = Math.Abs(bgra[(y * size + 1) * 4 + ch] - bgra[(y * size + 0) * 4 + ch]);
                if (di > maxIntX) maxIntX = di;
            }
        }
        for (int x = 0; x < size; x++)
        {
            for (int ch = 0; ch < 3; ch++)
            {
                int dw = Math.Abs(bgra[((size - 1) * size + x) * 4 + ch] - bgra[(0 * size + x) * 4 + ch]);
                if (dw > maxWrapY) maxWrapY = dw;
                int di = Math.Abs(bgra[(1 * size + x) * 4 + ch] - bgra[(0 * size + x) * 4 + ch]);
                if (di > maxIntY) maxIntY = di;
            }
        }
        Console.WriteLine(string.Format("{0}: wrapX={1} (intX={2}), wrapY={3} (intY={4})", label, maxWrapX, maxIntX, maxWrapY, maxIntY));
    }
}
'@

$patternFilter = @($Patterns | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | ForEach-Object { $_.Trim() })
$specs = New-Object System.Collections.Generic.List[BotCamoSpec]
foreach ($c in $manifest.camos) {
    if ($patternFilter.Count -gt 0 -and -not ($patternFilter -contains [string]$c.pattern)) {
        continue
    }
    $spec = New-Object BotCamoSpec
    $spec.Id = [string]$c.id
    $spec.Name = [string]$c.name
    $spec.Category = [string]$c.category
    $spec.Pattern = [string]$c.pattern
    $spec.Description = [string]$c.description
    $spec.Seed = [int]$c.seed
    $spec.ScaleX = [double]$c.scaleX
    $spec.ScaleY = [double]$c.scaleY
    $spec.AngleDeg = [double]$c.angleDeg
    $spec.WarpAmp = [double]$c.warpAmp
    $spec.Thresholds = [double[]]@($c.thresholds | ForEach-Object { [double]$_ })
    $spec.ColorHexes = [string[]]@($c.colors | ForEach-Object { [string]$_ })
    $spec.L3ColorIndex = [int]$c.l3ColorIndex
    $spec.BaseScale = [double]$c.baseScale
    $spec.Metallic = [double]$c.metallic
    $spec.Smoothness = [double]$c.smoothness
    $specs.Add($spec)
}

if (-not [string]::IsNullOrWhiteSpace($ContactSheetPath)) {
    $ContactSheetPath = [System.IO.Path]::GetFullPath($ContactSheetPath)
    New-Item -ItemType Directory -Force -Path (Split-Path $ContactSheetPath -Parent) | Out-Null
}

[BotCamoPackGenerator]::GenerateAll($specs.ToArray(), $Size, $resolvedOutDir, $ContactSheetPath)

# Emit Client/BotCamoPresets.g.cs
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('// <auto-generated> Generated by Tools/Generate-BotCamos.ps1 from Tools/bot_camo_manifest.json. </auto-generated>')
[void]$sb.AppendLine('using System.Collections.Generic;')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('namespace MasteryCamo.Client')
[void]$sb.AppendLine('{')
[void]$sb.AppendLine('    internal static class BotCamoPresets')
[void]$sb.AppendLine('    {')
[void]$sb.AppendLine('        public static List<CamoPreset> CreateAll(int schemaVersion)')
[void]$sb.AppendLine('        {')
[void]$sb.AppendLine('            return new List<CamoPreset>')
[void]$sb.AppendLine('            {')

foreach ($c in $manifest.camos) {
    $id = [string]$c.id
    $name = ([string]$c.name).Replace('"', '\"')
    $cat = [string]$c.category
    $desc = ([string]$c.description).Replace('"', '\"')
    $colors = @($c.colors | ForEach-Object { [string]$_ })
    $l3Idx = [Math]::Max(0, [Math]::Min($colors.Count - 1, [int]$c.l3ColorIndex))
    $previewHex = $colors[0]
    $accentHex = $colors[$l3Idx]
    $texRel = "textures/camos/BotPack/$id.png"
    $baseScaleStr = ([double]$c.baseScale).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture) + 'f'
    $metStr = ([double]$c.metallic).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture) + 'f'
    $smStr = ([double]$c.smoothness).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture) + 'f'
    $l2SmStr = ([Math]::Max(0.24, [double]$c.smoothness - 0.04)).ToString('0.00', [System.Globalization.CultureInfo]::InvariantCulture) + 'f'

    [void]$sb.AppendLine('                new CamoPreset')
    [void]$sb.AppendLine('                {')
    [void]$sb.AppendLine('                    PresetSchemaVersion = schemaVersion,')
    [void]$sb.AppendLine("                    Id = `"$id`",")
    [void]$sb.AppendLine("                    Name = `"$name`",")
    [void]$sb.AppendLine("                    Category = CamoCategory.$cat,")
    [void]$sb.AppendLine("                    Description = `"$desc`",")
    [void]$sb.AppendLine("                    PreviewColorHex = `"$previewHex`",")
    [void]$sb.AppendLine("                    PreviewAccentHex = `"$accentHex`",")
    [void]$sb.AppendLine("                    ThumbnailPath = `"$texRel`",")
    [void]$sb.AppendLine('                    OriginalDetailStrength = 0.58f,')
    [void]$sb.AppendLine('                    OriginalGlossStrength = 0.65f,')
    [void]$sb.AppendLine('                    ProjectionMode = 0,')
    [void]$sb.AppendLine("                    TriplanarScale = $baseScaleStr,")
    [void]$sb.AppendLine("                    Layer1 = new CamoLayerConfig { ColorHex = `"#FFFFFF`", TexturePath = `"$texRel`", Tiling = 1.0f, Metallic = $metStr, Smoothness = $smStr },")
    [void]$sb.AppendLine("                    Layer2 = new CamoLayerConfig { ColorHex = `"#FFFFFF`", TexturePath = `"$texRel`", Tiling = 1.0f, Metallic = $metStr, Smoothness = $l2SmStr },")
    [void]$sb.AppendLine("                    Layer3 = new CamoLayerConfig { ColorHex = `"$accentHex`", Metallic = 0.45f, Smoothness = 0.46f }")
    [void]$sb.AppendLine('                },')
}

[void]$sb.AppendLine('            };')
[void]$sb.AppendLine('        }')
[void]$sb.AppendLine('    }')
[void]$sb.AppendLine('}')

[System.IO.File]::WriteAllText($resolvedCsPath, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Generated $($manifest.camos.Count) camos and wrote $resolvedCsPath"
