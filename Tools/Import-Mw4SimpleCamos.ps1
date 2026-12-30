param(
    [string]$SourceRoot = 'd:\SPT_5\_src\_ref_camos\MW4_camo_viewer',
    [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($OutDir)) {
    $OutDir = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\Assets\SampleCamos'))
}
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

Add-Type -AssemblyName System.Drawing

$helperCode = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class Mw4TextureProcessor
{
    private const int S512 = 512;
    private const int S2048 = 2048;

    private static int Wrap(int i, int n)
    {
        int r = i % n;
        return r < 0 ? r + n : r;
    }

    private static float Clamp01(float v)
    {
        return v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    private static byte ClampByte(float v)
    {
        if (v <= 0f) return 0;
        if (v >= 255f) return 255;
        return (byte)(v + 0.5f);
    }

    private static float Lerp(float a, float b, float t)
    {
        return a + (b - a) * t;
    }

    private static float Smoothstep(float edge0, float edge1, float x)
    {
        float t = Clamp01((x - edge0) / (edge1 - edge0));
        return t * t * (3f - 2f * t);
    }

    private static float Mitchell(float x)
    {
        const float B = 1f / 3f;
        const float C = 1f / 3f;
        x = Math.Abs(x);
        if (x < 1f)
        {
            return ((12f - 9f * B - 6f * C) * x * x * x +
                    (-18f + 12f * B + 6f * C) * x * x +
                    (6f - 2f * B)) / 6f;
        }
        if (x < 2f)
        {
            return ((-B - 6f * C) * x * x * x +
                    (6f * B + 30f * C) * x * x +
                    (-12f * B - 48f * C) * x +
                    (8f * B + 24f * C)) / 6f;
        }
        return 0f;
    }

    private static byte[] LoadBgra(string path, out int width, out int height)
    {
        using (var src = new Bitmap(path))
        {
            width = src.Width;
            height = src.Height;
            var dst = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            try
            {
                using (var g = Graphics.FromImage(dst))
                {
                    g.DrawImage(src, new Rectangle(0, 0, width, height), 0, 0, width, height, GraphicsUnit.Pixel);
                }
                var data = dst.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int len = Math.Abs(data.Stride) * height;
                    var bytes = new byte[len];
                    Marshal.Copy(data.Scan0, bytes, 0, len);
                    if (data.Stride == width * 4) return bytes;
                    var packed = new byte[width * height * 4];
                    for (int y = 0; y < height; y++)
                        Buffer.BlockCopy(bytes, y * data.Stride, packed, y * width * 4, width * 4);
                    return packed;
                }
                finally
                {
                    dst.UnlockBits(data);
                }
            }
            finally
            {
                dst.Dispose();
            }
        }
    }

    private static void SaveRgb24(string path, int width, int height, byte[] rgb)
    {
        using (var bmp = new Bitmap(width, height, PixelFormat.Format24bppRgb))
        {
            var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                int stride = data.Stride;
                var row = new byte[stride];
                for (int y = 0; y < height; y++)
                {
                    int srcOff = y * width * 3;
                    for (int x = 0; x < width; x++)
                    {
                        row[x * 3 + 0] = rgb[srcOff + x * 3 + 2]; // B
                        row[x * 3 + 1] = rgb[srcOff + x * 3 + 1]; // G
                        row[x * 3 + 2] = rgb[srcOff + x * 3 + 0]; // R
                    }
                    Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * stride), stride);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static void SaveArgb32(string path, int width, int height, byte[] bgra)
    {
        using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
        {
            var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                if (stride == width * 4)
                {
                    Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
                }
                else
                {
                    for (int y = 0; y < height; y++)
                        Marshal.Copy(bgra, y * width * 4, IntPtr.Add(data.Scan0, y * stride), width * 4);
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static float[] ResampleChannelPeriodicMitchell(float[] src, int srcW, int srcH, int dstW, int dstH)
    {
        float scaleX = (float)srcW / dstW;
        float supportX = 2f * Math.Max(1f, scaleX);
        float invScaleX = 1f / Math.Max(1f, scaleX);

        int[] xStart = new int[dstW];
        int[] xCount = new int[dstW];
        float[][] xWeights = new float[dstW][];
        for (int dx = 0; dx < dstW; dx++)
        {
            float center = (dx + 0.5f) * scaleX - 0.5f;
            int left = (int)Math.Ceiling(center - supportX);
            int right = (int)Math.Floor(center + supportX);
            int count = right - left + 1;
            float[] ws = new float[count];
            float sum = 0f;
            for (int k = 0; k < count; k++)
            {
                float w = Mitchell((left + k - center) * invScaleX);
                ws[k] = w;
                sum += w;
            }
            for (int k = 0; k < count; k++) ws[k] /= sum;
            xStart[dx] = left;
            xCount[dx] = count;
            xWeights[dx] = ws;
        }

        float[] tmp = new float[dstW * srcH];
        for (int y = 0; y < srcH; y++)
        {
            int srcRow = y * srcW;
            int dstRow = y * dstW;
            for (int dx = 0; dx < dstW; dx++)
            {
                int left = xStart[dx];
                int count = xCount[dx];
                float[] ws = xWeights[dx];
                float acc = 0f;
                for (int k = 0; k < count; k++)
                    acc += src[srcRow + Wrap(left + k, srcW)] * ws[k];
                tmp[dstRow + dx] = acc;
            }
        }

        float scaleY = (float)srcH / dstH;
        float supportY = 2f * Math.Max(1f, scaleY);
        float invScaleY = 1f / Math.Max(1f, scaleY);

        int[] yStart = new int[dstH];
        int[] yCount = new int[dstH];
        float[][] yWeights = new float[dstH][];
        for (int dy = 0; dy < dstH; dy++)
        {
            float center = (dy + 0.5f) * scaleY - 0.5f;
            int top = (int)Math.Ceiling(center - supportY);
            int bottom = (int)Math.Floor(center + supportY);
            int count = bottom - top + 1;
            float[] ws = new float[count];
            float sum = 0f;
            for (int k = 0; k < count; k++)
            {
                float w = Mitchell((top + k - center) * invScaleY);
                ws[k] = w;
                sum += w;
            }
            for (int k = 0; k < count; k++) ws[k] /= sum;
            yStart[dy] = top;
            yCount[dy] = count;
            yWeights[dy] = ws;
        }

        float[] dst = new float[dstW * dstH];
        for (int dy = 0; dy < dstH; dy++)
        {
            int top = yStart[dy];
            int count = yCount[dy];
            float[] ws = yWeights[dy];
            int dstRow = dy * dstW;
            for (int dx = 0; dx < dstW; dx++)
            {
                float acc = 0f;
                for (int k = 0; k < count; k++)
                    acc += tmp[Wrap(top + k, srcH) * dstW + dx] * ws[k];
                dst[dstRow + dx] = acc;
            }
        }
        return dst;
    }

    public static void DownscalePeriodicMitchell(string srcPath, string dstPath, int dstW, int dstH)
    {
        int w, h;
        byte[] bgra = LoadBgra(srcPath, out w, out h);
        float[] r = new float[w * h];
        float[] g = new float[w * h];
        float[] b = new float[w * h];
        for (int i = 0; i < w * h; i++)
        {
            b[i] = bgra[i * 4 + 0];
            g[i] = bgra[i * 4 + 1];
            r[i] = bgra[i * 4 + 2];
        }
        float[] rD = ResampleChannelPeriodicMitchell(r, w, h, dstW, dstH);
        float[] gD = ResampleChannelPeriodicMitchell(g, w, h, dstW, dstH);
        float[] bD = ResampleChannelPeriodicMitchell(b, w, h, dstW, dstH);
        byte[] rgb = new byte[dstW * dstH * 3];
        for (int i = 0; i < dstW * dstH; i++)
        {
            rgb[i * 3 + 0] = ClampByte(rD[i]);
            rgb[i * 3 + 1] = ClampByte(gD[i]);
            rgb[i * 3 + 2] = ClampByte(bD[i]);
        }
        SaveRgb24(dstPath, dstW, dstH, rgb);
    }

    public static void PackBlackTopo1024(string color2048Path, string color512Path, string normal512Path, string gloss512Path, string outPath)
    {
        const int dst = 1024;
        int w2, h2, w5, h5, wn, hn, wg, hg;
        byte[] c2 = LoadBgra(color2048Path, out w2, out h2);
        byte[] c5 = LoadBgra(color512Path, out w5, out h5);
        byte[] n5 = LoadBgra(normal512Path, out wn, out hn);
        byte[] g5 = LoadBgra(gloss512Path, out wg, out hg);

        float[] gray2048 = new float[w2 * h2];
        for (int i = 0; i < w2 * h2; i++)
            gray2048[i] = (c2[i * 4 + 2] + c2[i * 4 + 1] + c2[i * 4 + 0]) / 3f;

        float[] gray512 = new float[w5 * h5];
        for (int i = 0; i < w5 * h5; i++)
            gray512[i] = (c5[i * 4 + 2] + c5[i * 4 + 1] + c5[i * 4 + 0]) / 3f;

        float[] nx512 = new float[wn * hn];
        float[] ny512 = new float[wn * hn];
        for (int i = 0; i < wn * hn; i++)
        {
            nx512[i] = n5[i * 4 + 2];
            ny512[i] = n5[i * 4 + 1];
        }

        float[] gls512 = new float[wg * hg];
        for (int i = 0; i < wg * hg; i++)
            gls512[i] = g5[i * 4 + 2];

        float[] r1024 = ResampleChannelPeriodicMitchell(gray2048, w2, h2, dst, dst);
        float[] r512Up = ResampleChannelPeriodicMitchell(gray512, w5, h5, dst, dst);
        float[] nxUp = ResampleChannelPeriodicMitchell(nx512, wn, hn, dst, dst);
        float[] nyUp = ResampleChannelPeriodicMitchell(ny512, wn, hn, dst, dst);
        float[] glsBase = ResampleChannelPeriodicMitchell(gls512, wg, hg, dst, dst);

        byte[] bgra = new byte[dst * dst * 4];
        for (int i = 0; i < dst * dst; i++)
        {
            byte r = ClampByte(r1024[i]);
            byte g = ClampByte(nxUp[i]);
            byte b = ClampByte(255f - nyUp[i]); // Flip DirectX +Y=down to Unity/OpenGL +Y=up
            byte a = ClampByte(glsBase[i] + 0.85f * (r1024[i] - r512Up[i]));
            bgra[i * 4 + 0] = b;
            bgra[i * 4 + 1] = g;
            bgra[i * 4 + 2] = r;
            bgra[i * 4 + 3] = a;
        }
        SaveArgb32(outPath, dst, dst, bgra);
    }

    private static float[] UpsampleBspline4xPeriodic(float[] src, int n)
    {
        int dstN = n * 4;
        float[] tmp = new float[dstN * n];
        int[] ixArr = new int[dstN];
        float[] w0 = new float[dstN], w1 = new float[dstN], w2 = new float[dstN], w3 = new float[dstN];
        for (int d = 0; d < dstN; d++)
        {
            float u = (d + 0.5f) * 0.25f - 0.5f;
            int i = (int)Math.Floor(u);
            float t = u - i;
            float it = 1f - t;
            ixArr[d] = i;
            w0[d] = it * it * it / 6f;
            w1[d] = (3f * t * t * t - 6f * t * t + 4f) / 6f;
            w2[d] = (-3f * t * t * t + 3f * t * t + 3f * t + 1f) / 6f;
            w3[d] = t * t * t / 6f;
        }
        for (int y = 0; y < n; y++)
        {
            int sr = y * n;
            int dr = y * dstN;
            for (int dx = 0; dx < dstN; dx++)
            {
                int i = ixArr[dx];
                tmp[dr + dx] = src[sr + Wrap(i - 1, n)] * w0[dx]
                             + src[sr + Wrap(i, n)] * w1[dx]
                             + src[sr + Wrap(i + 1, n)] * w2[dx]
                             + src[sr + Wrap(i + 2, n)] * w3[dx];
            }
        }
        float[] dst = new float[dstN * dstN];
        for (int dy = 0; dy < dstN; dy++)
        {
            int i = ixArr[dy];
            int r0 = Wrap(i - 1, n) * dstN;
            int r1 = Wrap(i, n) * dstN;
            int r2 = Wrap(i + 1, n) * dstN;
            int r3 = Wrap(i + 2, n) * dstN;
            int dr = dy * dstN;
            float a0 = w0[dy], a1 = w1[dy], a2 = w2[dy], a3 = w3[dy];
            for (int dx = 0; dx < dstN; dx++)
                dst[dr + dx] = tmp[r0 + dx] * a0 + tmp[r1 + dx] * a1 + tmp[r2 + dx] * a2 + tmp[r3 + dx] * a3;
        }
        return dst;
    }

    private static float[] MakeGaussianKernel(int radius, float sigma)
    {
        int len = radius * 2 + 1;
        float[] k = new float[len];
        float sum = 0f;
        float denom = 2f * sigma * sigma;
        for (int i = -radius; i <= radius; i++)
        {
            float v = (float)Math.Exp(-(i * i) / denom);
            k[i + radius] = v;
            sum += v;
        }
        for (int i = 0; i < len; i++) k[i] /= sum;
        return k;
    }

    private static void BlurPeriodic(float[] src, float[] tmp, float[] dst, int w, int h, int radius, float sigma)
    {
        float[] k = MakeGaussianKernel(radius, sigma);
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float acc = 0f;
                for (int o = -radius; o <= radius; o++)
                    acc += src[row + Wrap(x + o, w)] * k[o + radius];
                tmp[row + x] = acc;
            }
        }
        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                float acc = 0f;
                for (int o = -radius; o <= radius; o++)
                    acc += tmp[Wrap(y + o, h) * w + x] * k[o + radius];
                dst[row + x] = acc;
            }
        }
    }

    private static void ComputeStructureTensor(float[] m, int n, int radius, float sigma,
        float[] jxx, float[] jxy, float[] jyy, float[] tmp)
    {
        for (int y = 0; y < n; y++)
        {
            int row = y * n;
            int rU = Wrap(y - 1, n) * n;
            int rD = Wrap(y + 1, n) * n;
            for (int x = 0; x < n; x++)
            {
                float gx = 0.5f * (m[row + Wrap(x + 1, n)] - m[row + Wrap(x - 1, n)]);
                float gy = 0.5f * (m[rD + x] - m[rU + x]);
                jxx[row + x] = gx * gx;
                jxy[row + x] = gx * gy;
                jyy[row + x] = gy * gy;
            }
        }
        BlurPeriodic(jxx, tmp, jxx, n, n, radius, sigma);
        BlurPeriodic(jxy, tmp, jxy, n, n, radius, sigma);
        BlurPeriodic(jyy, tmp, jyy, n, n, radius, sigma);
    }

    private static float SampleBilinearPeriodic(float[] m, int n, float x, float y)
    {
        int x0 = (int)Math.Floor(x);
        int y0 = (int)Math.Floor(y);
        float fx = x - x0;
        float fy = y - y0;
        int ix0 = Wrap(x0, n), ix1 = Wrap(x0 + 1, n);
        int iy0 = Wrap(y0, n) * n, iy1 = Wrap(y0 + 1, n) * n;
        float top = Lerp(m[iy0 + ix0], m[iy0 + ix1], fx);
        float bot = Lerp(m[iy1 + ix0], m[iy1 + ix1], fx);
        return Lerp(top, bot, fy);
    }

    private static float[] RefineMask2048(float[] mask512, int shockIters, float shockDt, float tanBlend)
    {
        const int n = S2048;
        int total = n * n;
        float[] m = UpsampleBspline4xPeriodic(mask512, S512);
        for (int i = 0; i < total; i++) m[i] = Clamp01(m[i]);

        float[] next = new float[total];
        float[] jxx = new float[total];
        float[] jxy = new float[total];
        float[] jyy = new float[total];
        float[] tmp = new float[total];

        // 2 passes of coherence-enhancing tangent smoothing
        for (int pass = 0; pass < 2; pass++)
        {
            ComputeStructureTensor(m, n, 4, 2.0f, jxx, jxy, jyy, tmp);
            for (int y = 0; y < n; y++)
            {
                int row = y * n;
                for (int x = 0; x < n; x++)
                {
                    int idx = row + x;
                    float a = jxx[idx], b = jxy[idx], c = jyy[idx];
                    float diff = a - c;
                    float trace = a + c;
                    float disc = (float)Math.Sqrt(diff * diff + 4f * b * b);
                    float coh = disc / (trace + 1e-6f);
                    double angle = 0.5 * Math.Atan2(2.0 * b, diff);
                    float tx = -(float)Math.Sin(angle);
                    float ty = (float)Math.Cos(angle);
                    float mTan = 0.12f * SampleBilinearPeriodic(m, n, x - 2.5f * tx, y - 2.5f * ty)
                               + 0.23f * SampleBilinearPeriodic(m, n, x - 1.25f * tx, y - 1.25f * ty)
                               + 0.30f * m[idx]
                               + 0.23f * SampleBilinearPeriodic(m, n, x + 1.25f * tx, y + 1.25f * ty)
                               + 0.12f * SampleBilinearPeriodic(m, n, x + 2.5f * tx, y + 2.5f * ty);
                    next[idx] = Clamp01(Lerp(m[idx], mTan, tanBlend * coh));
                }
            }
            var sw = m; m = next; next = sw;
        }

        // Normal-direction shock filter
        for (int pass = 0; pass < shockIters; pass++)
        {
            ComputeStructureTensor(m, n, 2, 1.2f, jxx, jxy, jyy, tmp);
            for (int y = 0; y < n; y++)
            {
                int row = y * n;
                for (int x = 0; x < n; x++)
                {
                    int idx = row + x;
                    float a = jxx[idx], b = jxy[idx], c = jyy[idx];
                    double angle = 0.5 * Math.Atan2(2.0 * b, a - c);
                    float nx = (float)Math.Cos(angle);
                    float ny = (float)Math.Sin(angle);
                    float m0 = m[idx];
                    float mPlus = SampleBilinearPeriodic(m, n, x + nx, y + ny);
                    float mMinus = SampleBilinearPeriodic(m, n, x - nx, y - ny);
                    float mNN = mPlus - 2f * m0 + mMinus;
                    float mN = Math.Max(Math.Abs(mPlus - m0), Math.Abs(m0 - mMinus));
                    float upd = m0 - shockDt * (float)Math.Tanh(mNN * 18.0) * mN;
                    next[idx] = Clamp01(upd);
                }
            }
            var sw = m; m = next; next = sw;
        }

        // 1 final gentle tangent smoothing pass
        ComputeStructureTensor(m, n, 2, 1.2f, jxx, jxy, jyy, tmp);
        for (int y = 0; y < n; y++)
        {
            int row = y * n;
            for (int x = 0; x < n; x++)
            {
                int idx = row + x;
                float a = jxx[idx], b = jxy[idx], c = jyy[idx];
                float diff = a - c;
                float trace = a + c;
                float disc = (float)Math.Sqrt(diff * diff + 4f * b * b);
                float coh = disc / (trace + 1e-6f);
                double angle = 0.5 * Math.Atan2(2.0 * b, diff);
                float tx = -(float)Math.Sin(angle);
                float ty = (float)Math.Cos(angle);
                float mTan = 0.25f * SampleBilinearPeriodic(m, n, x - 1.25f * tx, y - 1.25f * ty)
                           + 0.50f * m[idx]
                           + 0.25f * SampleBilinearPeriodic(m, n, x + 1.25f * tx, y + 1.25f * ty);
                next[idx] = Clamp01(Lerp(m[idx], mTan, 0.45f * coh));
            }
        }
        return next;
    }

    private static float[] UpsampleBilinear4xPeriodic(float[] src, int n)
    {
        int dstN = n * 4;
        float[] dst = new float[dstN * dstN];
        for (int y = 0; y < dstN; y++)
        {
            float uy = (y + 0.5f) * 0.25f - 0.5f;
            int y0 = (int)Math.Floor(uy);
            float fy = uy - y0;
            int r0 = Wrap(y0, n) * n;
            int r1 = Wrap(y0 + 1, n) * n;
            int dr = y * dstN;
            for (int x = 0; x < dstN; x++)
            {
                float ux = (x + 0.5f) * 0.25f - 0.5f;
                int x0 = (int)Math.Floor(ux);
                float fx = ux - x0;
                int ix0 = Wrap(x0, n);
                int ix1 = Wrap(x0 + 1, n);
                float top = Lerp(src[r0 + ix0], src[r0 + ix1], fx);
                float bot = Lerp(src[r1 + ix0], src[r1 + ix1], fx);
                dst[dr + x] = Lerp(top, bot, fy);
            }
        }
        return dst;
    }

    private static void BuildCleanBg2048(byte[] bgra512, float[] mask512, float maskThresh,
        float subR, float subG, float subB, out float[] bgR2048, out float[] bgG2048, out float[] bgB2048)
    {
        int total = S512 * S512;
        float[] r = new float[total];
        float[] g = new float[total];
        float[] b = new float[total];
        float[] tmp = new float[total];
        for (int i = 0; i < total; i++)
        {
            if (mask512[i] > maskThresh)
            {
                r[i] = subR; g[i] = subG; b[i] = subB;
            }
            else
            {
                b[i] = bgra512[i * 4 + 0];
                g[i] = bgra512[i * 4 + 1];
                r[i] = bgra512[i * 4 + 2];
            }
        }
        BlurPeriodic(r, tmp, r, S512, S512, 2, 1.2f);
        BlurPeriodic(g, tmp, g, S512, S512, 2, 1.2f);
        BlurPeriodic(b, tmp, b, S512, S512, 2, 1.2f);
        bgR2048 = UpsampleBilinear4xPeriodic(r, S512);
        bgG2048 = UpsampleBilinear4xPeriodic(g, S512);
        bgB2048 = UpsampleBilinear4xPeriodic(b, S512);
    }

    private static void Downsample2x2BoxAndSave(string outPath, float[] r2048, float[] g2048, float[] b2048)
    {
        const int dst = 1024;
        byte[] rgb = new byte[dst * dst * 3];
        for (int y = 0; y < dst; y++)
        {
            int sy0 = (y * 2) * S2048;
            int sy1 = (y * 2 + 1) * S2048;
            int dr = y * dst * 3;
            for (int x = 0; x < dst; x++)
            {
                int sx = x * 2;
                float r = 0.25f * (r2048[sy0 + sx] + r2048[sy0 + sx + 1] + r2048[sy1 + sx] + r2048[sy1 + sx + 1]);
                float g = 0.25f * (g2048[sy0 + sx] + g2048[sy0 + sx + 1] + g2048[sy1 + sx] + g2048[sy1 + sx + 1]);
                float b = 0.25f * (b2048[sy0 + sx] + b2048[sy0 + sx + 1] + b2048[sy1 + sx] + b2048[sy1 + sx + 1]);
                rgb[dr + x * 3 + 0] = ClampByte(r);
                rgb[dr + x * 3 + 1] = ClampByte(g);
                rgb[dr + x * 3 + 2] = ClampByte(b);
            }
        }
        SaveRgb24(outPath, dst, dst, rgb);
    }

    public static void ReconstructFireTopoL1(string colorPath, string glossPath, string outPath)
    {
        int wc, hc, wg, hg;
        byte[] col = LoadBgra(colorPath, out wc, out hc);
        byte[] gls = LoadBgra(glossPath, out wg, out hg);
        if (wc != S512 || hc != S512 || wg != S512 || hg != S512)
            throw new InvalidOperationException("Expected 512x512 inputs for Fire Topo L1.");

        int total = S512 * S512;
        float[] mCol = new float[total];
        float[] mGls = new float[total];
        for (int i = 0; i < total; i++)
        {
            float r = col[i * 4 + 2];
            float b = col[i * 4 + 0];
            float glsR = gls[i * 4 + 2];
            mCol[i] = Clamp01((r - b - 4f) / 140f);
            mGls[i] = Clamp01((200f - glsR) / 120f);
        }

        float[] mask = new float[total];
        for (int y = 0; y < S512; y++)
        {
            for (int x = 0; x < S512; x++)
            {
                float mx = 0f;
                for (int dy = -1; dy <= 1; dy++)
                {
                    int ry = Wrap(y + dy, S512) * S512;
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        float v = mCol[ry + Wrap(x + dx, S512)];
                        if (v > mx) mx = v;
                    }
                }
                int idx = y * S512 + x;
                float gate = Smoothstep(0.03f, 0.10f, mx);
                mask[idx] = Lerp(mCol[idx], 0.60f * mCol[idx] + 0.40f * mGls[idx], gate);
            }
        }

        float[] bgR, bgG, bgB;
        BuildCleanBg2048(col, mask, 0.06f, 16f, 16f, 17f, out bgR, out bgG, out bgB);
        float[] m2048 = RefineMask2048(mask, 2, 0.40f, 0.70f);

        int t2 = S2048 * S2048;
        float[] outR = new float[t2], outG = new float[t2], outB = new float[t2];
        for (int i = 0; i < t2; i++)
        {
            float t = Clamp01(m2048[i] * 1.15f);
            outR[i] = Lerp(bgR[i], 204f, t);
            outG[i] = Lerp(bgG[i], 90f, t);
            outB[i] = Lerp(bgB[i], 8f, t);
        }
        Downsample2x2BoxAndSave(outPath, outR, outG, outB);
    }

    public static void ReconstructFireTopoL2(string colorBPath, string outPath)
    {
        int w, h;
        byte[] col = LoadBgra(colorBPath, out w, out h);
        if (w != S512 || h != S512)
            throw new InvalidOperationException("Expected 512x512 input for Fire Topo L2.");

        int total = S512 * S512;
        float[] mask = new float[total];
        for (int i = 0; i < total; i++)
            mask[i] = Clamp01((col[i * 4 + 2] - col[i * 4 + 0] - 4f) / 36f);

        float[] bgR, bgG, bgB;
        BuildCleanBg2048(col, mask, 0.06f, 14f, 15f, 16f, out bgR, out bgG, out bgB);
        float[] m2048 = RefineMask2048(mask, 3, 0.42f, 0.70f);

        int t2 = S2048 * S2048;
        float[] outR = new float[t2], outG = new float[t2], outB = new float[t2];
        for (int i = 0; i < t2; i++)
        {
            float t = m2048[i];
            outR[i] = Lerp(bgR[i], 52f, t);
            outG[i] = Lerp(bgG[i], 22f, t);
            outB[i] = Lerp(bgB[i], 12f, t);
        }
        Downsample2x2BoxAndSave(outPath, outR, outG, outB);
    }

    private static float[] Smooth1DPeriodic(float[] src, int radius, float sigma)
    {
        int n = src.Length;
        float[] k = MakeGaussianKernel(radius, sigma);
        float[] dst = new float[n];
        for (int i = 0; i < n; i++)
        {
            float acc = 0f;
            for (int o = -radius; o <= radius; o++)
                acc += src[Wrap(i + o, n)] * k[o + radius];
            dst[i] = acc;
        }
        return dst;
    }

    private static float[] Upsample1DCubicPeriodic(float[] src, int dstN)
    {
        int n = src.Length;
        float scale = (float)n / dstN;
        float[] dst = new float[dstN];
        for (int d = 0; d < dstN; d++)
        {
            float u = (d + 0.5f) * scale - 0.5f;
            int i = (int)Math.Floor(u);
            float t = u - i;
            float it = 1f - t;
            float w0 = it * it * it / 6f;
            float w1 = (3f * t * t * t - 6f * t * t + 4f) / 6f;
            float w2 = (-3f * t * t * t + 3f * t * t + 3f * t + 1f) / 6f;
            float w3 = t * t * t / 6f;
            dst[d] = src[Wrap(i - 1, n)] * w0 + src[Wrap(i, n)] * w1 + src[Wrap(i + 1, n)] * w2 + src[Wrap(i + 2, n)] * w3;
        }
        return dst;
    }

    public static void ReconstructSunsetTropicL1(string colorPath, string outPath)
    {
        int w, h;
        byte[] col = LoadBgra(colorPath, out w, out h);
        if (w != S512 || h != S512)
            throw new InvalidOperationException("Expected 512x512 input for Sunset Tropic L1.");

        float[] bgRRow = new float[S512], bgGRow = new float[S512], bgBRow = new float[S512];
        int[] rs = new int[S512], gs = new int[S512], bs = new int[S512];
        for (int y = 0; y < S512; y++)
        {
            int row = y * S512;
            for (int x = 0; x < S512; x++)
            {
                int off = (row + x) * 4;
                bs[x] = col[off + 0];
                gs[x] = col[off + 1];
                rs[x] = col[off + 2];
            }
            Array.Sort(rs); Array.Sort(gs); Array.Sort(bs);
            bgRRow[y] = rs[S512 / 2];
            bgGRow[y] = gs[S512 / 2];
            bgBRow[y] = bs[S512 / 2];
        }
        bgRRow = Smooth1DPeriodic(bgRRow, 3, 1.2f);
        bgGRow = Smooth1DPeriodic(bgGRow, 3, 1.2f);
        bgBRow = Smooth1DPeriodic(bgBRow, 3, 1.2f);

        float[] fgRRow = new float[S512], fgGRow = new float[S512], fgBRow = new float[S512];
        float[] dists = new float[S512];
        int[] order = new int[S512];
        for (int y = 0; y < S512; y++)
        {
            int row = y * S512;
            float br = bgRRow[y], bg = bgGRow[y], bb = bgBRow[y];
            for (int x = 0; x < S512; x++)
            {
                int off = (row + x) * 4;
                float dr = col[off + 2] - br;
                float dg = col[off + 1] - bg;
                float db = col[off + 0] - bb;
                dists[x] = (float)Math.Sqrt(dr * dr + dg * dg + db * db);
                order[x] = x;
            }
            Array.Sort(dists, order);
            float p99 = dists[506]; // ~99th percentile of 512
            if (p99 >= 45f)
            {
                float sr = 0f, sg = 0f, sb = 0f;
                for (int k = S512 - 8; k < S512; k++)
                {
                    int off = (row + order[k]) * 4;
                    sb += col[off + 0];
                    sg += col[off + 1];
                    sr += col[off + 2];
                }
                fgRRow[y] = sr / 8f;
                fgGRow[y] = sg / 8f;
                fgBRow[y] = sb / 8f;
            }
            else
            {
                int mirrorY = (S512 - y) % S512;
                fgRRow[y] = bgRRow[mirrorY];
                fgGRow[y] = bgGRow[mirrorY];
                fgBRow[y] = bgBRow[mirrorY];
            }
        }
        fgRRow = Smooth1DPeriodic(fgRRow, 6, 2.5f);
        fgGRow = Smooth1DPeriodic(fgGRow, 6, 2.5f);
        fgBRow = Smooth1DPeriodic(fgBRow, 6, 2.5f);

        float[] mask = new float[S512 * S512];
        float[] wRow512 = new float[S512];
        for (int y = 0; y < S512; y++)
        {
            float br = bgRRow[y], bg = bgGRow[y], bb = bgBRow[y];
            float vr = fgRRow[y] - br, vg = fgGRow[y] - bg, vb = fgBRow[y] - bb;
            float lenSq = vr * vr + vg * vg + vb * vb;
            float len = (float)Math.Sqrt(lenSq);
            float wR = Smoothstep(25f, 70f, len);
            wRow512[y] = wR;
            float invLenSq = 1f / Math.Max(lenSq, 1f);
            int row = y * S512;
            for (int x = 0; x < S512; x++)
            {
                int off = (row + x) * 4;
                float pr = col[off + 2] - br;
                float pg = col[off + 1] - bg;
                float pb = col[off + 0] - bb;
                mask[row + x] = Clamp01((pr * vr + pg * vg + pb * vb) * invLenSq) * wR;
            }
        }

        float[] m2048 = RefineMask2048(mask, 3, 0.45f, 0.75f);

        float[] bgR2 = Upsample1DCubicPeriodic(bgRRow, S2048);
        float[] bgG2 = Upsample1DCubicPeriodic(bgGRow, S2048);
        float[] bgB2 = Upsample1DCubicPeriodic(bgBRow, S2048);
        float[] fgR2 = Upsample1DCubicPeriodic(fgRRow, S2048);
        float[] fgG2 = Upsample1DCubicPeriodic(fgGRow, S2048);
        float[] fgB2 = Upsample1DCubicPeriodic(fgBRow, S2048);
        float[] wRow2 = Upsample1DCubicPeriodic(wRow512, S2048);

        int total512 = S512 * S512;
        float[] origR512 = new float[total512], origG512 = new float[total512], origB512 = new float[total512];
        for (int i = 0; i < total512; i++)
        {
            origB512[i] = col[i * 4 + 0];
            origG512[i] = col[i * 4 + 1];
            origR512[i] = col[i * 4 + 2];
        }
        float[] origR2 = ResampleChannelPeriodicMitchell(origR512, S512, S512, S2048, S2048);
        float[] origG2 = ResampleChannelPeriodicMitchell(origG512, S512, S512, S2048, S2048);
        float[] origB2 = ResampleChannelPeriodicMitchell(origB512, S512, S512, S2048, S2048);

        int t2 = S2048 * S2048;
        float[] outR = new float[t2], outG = new float[t2], outB = new float[t2];
        for (int y = 0; y < S2048; y++)
        {
            float br = bgR2[y], bg = bgG2[y], bb = bgB2[y];
            float fr = fgR2[y], fg = fgG2[y], fb = fgB2[y];
            float wr = Clamp01(wRow2[y]);
            int row = y * S2048;
            for (int x = 0; x < S2048; x++)
            {
                int idx = row + x;
                float t = m2048[idx];
                float rr = Lerp(br, fr, t);
                float rg = Lerp(bg, fg, t);
                float rb = Lerp(bb, fb, t);
                outR[idx] = Lerp(origR2[idx], rr, wr);
                outG[idx] = Lerp(origG2[idx], rg, wr);
                outB[idx] = Lerp(origB2[idx], rb, wr);
            }
        }
        Downsample2x2BoxAndSave(outPath, outR, outG, outB);
    }

    public static void ReconstructSunsetTropicL2(string colorBPath, string outPath)
    {
        int w, h;
        byte[] col = LoadBgra(colorBPath, out w, out h);
        if (w != S512 || h != S512)
            throw new InvalidOperationException("Expected 512x512 input for Sunset Tropic L2.");

        int total = S512 * S512;
        float[] mask = new float[total];
        for (int i = 0; i < total; i++)
        {
            float lum = (col[i * 4 + 2] + col[i * 4 + 1] + col[i * 4 + 0]) / 3f;
            mask[i] = Clamp01((lum - 19f) / 26f);
        }

        float[] bgR, bgG, bgB;
        BuildCleanBg2048(col, mask, 0.06f, 16f, 18f, 20f, out bgR, out bgG, out bgB);
        float[] m2048 = RefineMask2048(mask, 3, 0.42f, 0.70f);

        int t2 = S2048 * S2048;
        float[] outR = new float[t2], outG = new float[t2], outB = new float[t2];
        for (int i = 0; i < t2; i++)
        {
            float t = m2048[i];
            outR[i] = Lerp(bgR[i], 45f, t);
            outG[i] = Lerp(bgG[i], 40f, t);
            outB[i] = Lerp(bgB[i], 35f, t);
        }
        Downsample2x2BoxAndSave(outPath, outR, outG, outB);
    }
}
'@
Add-Type -TypeDefinition $helperCode -ReferencedAssemblies System.Drawing

function Pack-RgbaMap([string]$ColorPath, [string]$NormalPath, [string]$GlossPath, [string]$OutPath) {
    $col = [System.Drawing.Bitmap]::new($ColorPath)
    $nrm = [System.Drawing.Bitmap]::new($NormalPath)
    $gls = [System.Drawing.Bitmap]::new($GlossPath)
    $out = $null
    try {
        $w = $col.Width
        $h = $col.Height
        if ($nrm.Width -ne $w -or $nrm.Height -ne $h -or $gls.Width -ne $w -or $gls.Height -ne $h) {
            throw "Dimension mismatch for ${OutPath}: color=${w}x${h}, normal=$($nrm.Width)x$($nrm.Height), gloss=$($gls.Width)x$($gls.Height)"
        }
        $out = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        for ($y = 0; $y -lt $h; $y++) {
            for ($x = 0; $x -lt $w; $x++) {
                $cc = $col.GetPixel($x, $y)
                $cn = $nrm.GetPixel($x, $y)
                $cg = $gls.GetPixel($x, $y)
                $r = [int][Math]::Round(($cc.R + $cc.G + $cc.B) / 3.0)
                $g = [int]$cn.R
                $b = 255 - [int]$cn.G # Flip DirectX +Y=down to Unity/OpenGL +Y=up
                $a = [int]$cg.R
                $out.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($a, $r, $g, $b))
            }
        }
        $out.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
        Write-Output ("Packed: {0} ({1}x{2}, {3} bytes)" -f (Split-Path $OutPath -Leaf), $w, $h, (Get-Item -LiteralPath $OutPath).Length)
    } finally {
        if ($out) { $out.Dispose() }
        $col.Dispose()
        $nrm.Dispose()
        $gls.Dispose()
    }
}

$directCopies = @(
    @{ Src = 'base-h\rex_camo_base_h_02\rex_camo_base_h_02_colorA.png'; Dst = 'mw4_bubblegum_ops_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_03\rex_camo_base_i_03_colorB.png'; Dst = 'mw4_sticker_shock_l2.png' },
    @{ Src = 'base-h\rex_camo_base_h_01\rex_camo_base_h_01_colorA.png'; Dst = 'mw4_oni_l1.png' },
    @{ Src = 'base-h\rex_camo_base_h_07\rex_camo_base_h_07_colorA.png'; Dst = 'mw4_hot_rod_l1.png' },
    @{ Src = 'base-j\rex_camo_base_j_03\rex_camo_base_j_03_colorA.png'; Dst = 'mw4_urban_flamingo_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_09\rex_camo_base_i_09_colorA.png'; Dst = 'mw4_currents_l1.png' },
    @{ Src = 'base-i\rex_camo_base_i_09\rex_camo_base_i_09_colorB.png'; Dst = 'mw4_currents_l2.png' }
)

foreach ($item in $directCopies) {
    $srcPath = Join-Path $SourceRoot $item.Src
    if (-not (Test-Path -LiteralPath $srcPath)) {
        throw "Missing source PNG: $srcPath"
    }
    $dstPath = Join-Path $OutDir $item.Dst
    Copy-Item -LiteralPath $srcPath -Destination $dstPath -Force
    Write-Output ("Copied: {0} ({1} bytes)" -f $item.Dst, (Get-Item -LiteralPath $dstPath).Length)
}

# Native 2048x2048 -> 1024x1024 (periodic Mitchell-Netravali)
$frosted2048 = Join-Path $SourceRoot 'base-k\rex_camo_base_k_03\rex_camo_base_k_03_colorB_2048.png'
$sticker2048 = Join-Path $SourceRoot 'base-i\rex_camo_base_i_03\rex_camo_base_i_03_colorA_2048.png'
$blackTopo2048 = Join-Path $SourceRoot 'base-e\rex_camo_base_e_08\rex_camo_base_e_08_colorA_2048.png'
foreach ($req in @($frosted2048, $sticker2048, $blackTopo2048)) {
    if (-not (Test-Path -LiteralPath $req)) { throw "Missing 2048 source PNG: $req" }
}

[Mw4TextureProcessor]::DownscalePeriodicMitchell($frosted2048, (Join-Path $OutDir 'mw4_frosted_l1.png'), 1024, 1024)
Write-Output ("Downscaled: mw4_frosted_l1.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_frosted_l1.png')).Length)

[Mw4TextureProcessor]::DownscalePeriodicMitchell($sticker2048, (Join-Path $OutDir 'mw4_sticker_shock_l1.png'), 1024, 1024)
Write-Output ("Downscaled: mw4_sticker_shock_l1.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_sticker_shock_l1.png')).Length)

[Mw4TextureProcessor]::DownscalePeriodicMitchell($blackTopo2048, (Join-Path $OutDir 'mw4_black_topo_thumb.png'), 512, 512)
Write-Output ("Downscaled: mw4_black_topo_thumb.png (512x512, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_black_topo_thumb.png')).Length)

# Fire Topo & Sunset Tropic reconstructed to 1024x1024 (2048x2048 internal + 2x2 SSAA)
$ftDir = Join-Path $SourceRoot 'base-e\rex_camo_base_e_09'
[Mw4TextureProcessor]::ReconstructFireTopoL1((Join-Path $ftDir 'rex_camo_base_e_09_colorA.png'), (Join-Path $ftDir 'rex_camo_base_e_09_nogA_gloss.png'), (Join-Path $OutDir 'mw4_fire_topo_l1.png'))
Write-Output ("Reconstructed: mw4_fire_topo_l1.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_fire_topo_l1.png')).Length)

[Mw4TextureProcessor]::ReconstructFireTopoL2((Join-Path $ftDir 'rex_camo_base_e_09_colorB.png'), (Join-Path $OutDir 'mw4_fire_topo_l2.png'))
Write-Output ("Reconstructed: mw4_fire_topo_l2.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_fire_topo_l2.png')).Length)

$stDir = Join-Path $SourceRoot 'base-c\rex_camo_base_c_06'
[Mw4TextureProcessor]::ReconstructSunsetTropicL1((Join-Path $stDir 'rex_camo_base_c_06_colorA.png'), (Join-Path $OutDir 'mw4_sunset_tropic_l1.png'))
Write-Output ("Reconstructed: mw4_sunset_tropic_l1.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_sunset_tropic_l1.png')).Length)

[Mw4TextureProcessor]::ReconstructSunsetTropicL2((Join-Path $stDir 'rex_camo_base_c_06_colorB.png'), (Join-Path $OutDir 'mw4_sunset_tropic_l2.png'))
Write-Output ("Reconstructed: mw4_sunset_tropic_l2.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_sunset_tropic_l2.png')).Length)

# Disperse (base-e/rex_camo_base_e_10) packed RGBA maps + boosted swatch thumbnail
$dispDir = Join-Path $SourceRoot 'base-e\rex_camo_base_e_10'
Pack-RgbaMap (Join-Path $dispDir 'rex_camo_base_e_10_colorA.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogA_normal.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogA_gloss.png') (Join-Path $OutDir 'mw4_disperse_l1_map.png')
Pack-RgbaMap (Join-Path $dispDir 'rex_camo_base_e_10_colorB.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogB_normal.png') (Join-Path $dispDir 'rex_camo_base_e_10_nogB_gloss.png') (Join-Path $OutDir 'mw4_disperse_l2_map.png')

$dCol = [System.Drawing.Bitmap]::new((Join-Path $dispDir 'rex_camo_base_e_10_colorA.png'))
$dGls = [System.Drawing.Bitmap]::new((Join-Path $dispDir 'rex_camo_base_e_10_nogA_gloss.png'))
$dThumb = [System.Drawing.Bitmap]::new(512, 512, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
try {
    for ($y = 0; $y -lt 512; $y++) {
        for ($x = 0; $x -lt 512; $x++) {
            $cc = $dCol.GetPixel($x, $y)
            $cg = $dGls.GetPixel($x, $y)
            $gray = ($cc.R + $cc.G + $cc.B) / 3.0
            $v = [int][Math]::Max(0, [Math]::Min(255, [Math]::Round($gray * 1.6 + $cg.R * 0.28)))
            $dThumb.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($v, $v, $v))
        }
    }
    $thumbPath = Join-Path $OutDir 'mw4_disperse_thumb.png'
    $dThumb.Save($thumbPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output ("Saved: mw4_disperse_thumb.png (512x512, {0} bytes)" -f (Get-Item -LiteralPath $thumbPath).Length)
} finally {
    $dThumb.Dispose()
    $dGls.Dispose()
    $dCol.Dispose()
}

# Black Topo (base-e/rex_camo_base_e_08): L1 packed at 1024x1024 with guided gloss transfer, L2 kept at 512x512
$btDir = Join-Path $SourceRoot 'base-e\rex_camo_base_e_08'
[Mw4TextureProcessor]::PackBlackTopo1024(
    $blackTopo2048,
    (Join-Path $btDir 'rex_camo_base_e_08_colorA.png'),
    (Join-Path $btDir 'rex_camo_base_e_08_nogA_normal.png'),
    (Join-Path $btDir 'rex_camo_base_e_08_nogA_gloss.png'),
    (Join-Path $OutDir 'mw4_black_topo_l1_map.png')
)
Write-Output ("Packed: mw4_black_topo_l1_map.png (1024x1024, {0} bytes)" -f (Get-Item -LiteralPath (Join-Path $OutDir 'mw4_black_topo_l1_map.png')).Length)
Pack-RgbaMap (Join-Path $btDir 'rex_camo_base_e_08_colorB.png') (Join-Path $btDir 'rex_camo_base_e_08_nogB_normal.png') (Join-Path $btDir 'rex_camo_base_e_08_nogB_gloss.png') (Join-Path $OutDir 'mw4_black_topo_l2_map.png')

$count = (Get-ChildItem -LiteralPath $OutDir -Filter 'mw4_*.png').Count
Write-Output "Done. Total mw4_*.png in ${OutDir}: $count"
