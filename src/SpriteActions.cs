using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace CapyCursor
{
    // 只在生成时识别白底或透明底的动作稿。旧贴图仍是正方形，萌宠蛋仍只带一张 PNG。
    internal static class SpriteActions
    {
        const int Cell = 192;
        const int Scan = 288;

        internal static bool IsStrip(Image image)
        {
            return image != null && image.Width == Cell * 9 && image.Height == Cell;
        }

        internal static int Frame(CapyPose p)
        {
            if (p.CarryLevel > .32) return 6;
            if (p.Eager > .27) return p.GazeY > .25 ? 3 : p.GazeY < -.25 ? 5 : 4;
            if (p.EdgePeekMode && Math.Abs(p.EdgePeekTiltRad) > .42) return 7;
            if (p.SleepLevel > .5) return 8;
            return p.StrideFrame;
        }

        // 从真实留白的中点切开，容忍模型把某一行或某一列画偏。
        static int[] Cuts(int[] projection)
        {
            List<int> edges = new List<int>();
            edges.Add(0);
            int last = -1, start = -1, previous = -1;
            for (int i = 0; i <= Scan; i++)
            {
                if (i < Scan && projection[i] >= 3)
                {
                    if (start < 0) start = i;
                    last = i;
                }
                if (start < 0 || (i < Scan && i - last < 6)) continue;
                if (last - start >= 15)
                {
                    if (previous >= 0) edges.Add((previous + start + 1) / 2);
                    previous = last;
                }
                start = -1;
            }
            if (previous < 0) return null;
            edges.Add(Scan);
            return edges.ToArray();
        }

        static unsafe bool Measure(Image source, out int[] xs, out int[] ys, out bool[] ink)
        {
            int[] cols = new int[Scan], rows = new int[Scan];
            ink = new bool[Scan * Scan];
            using (var preview = new Bitmap(Scan, Scan))
            {
                using (Graphics g = Graphics.FromImage(preview))
                {
                    g.Clear(Color.White);
                    g.DrawImage(source, 0, 0, Scan, Scan);
                }
                var data = preview.LockBits(new Rectangle(0, 0, Scan, Scan), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    for (int y = 0; y < Scan; y++)
                    {
                        byte* p = (byte*)data.Scan0 + y * data.Stride;
                        for (int x = 0; x < Scan; x++, p += 4)
                        {
                            int r = 255 - p[2], green = 255 - p[1], b = 255 - p[0];
                            if (r * r + green * green + b * b < 48 * 48) continue;
                            ink[y * Scan + x] = true;
                            cols[x]++;
                            rows[y]++;
                        }
                    }
                }
                finally { preview.UnlockBits(data); }
            }
            // 有的模型仍会画出贯穿整张纸的细分隔线。分隔线不计入前景或裁剪边界。
            int[] rawX = cols, rawY = rows;
            cols = new int[Scan];
            rows = new int[Scan];
            for (int y = 0; y < Scan; y++)
                for (int x = 0; x < Scan; x++)
                {
                    if (!ink[y * Scan + x]) continue;
                    if (rawX[x] >= Scan * .90 || rawY[y] >= Scan * .90)
                    {
                        ink[y * Scan + x] = false;
                        continue;
                    }
                    cols[x]++;
                    rows[y]++;
                }
            // 缩图后分隔线的交点偶尔会留下孤立黑点，不能让它们撑大某一格。
            for (int y = 0; y < Scan; y++)
                for (int x = 0; x < Scan; x++)
                    if (cols[x] < 4 || rows[y] < 4) ink[y * Scan + x] = false;
            xs = Cuts(cols);
            ys = Cuts(rows);
            return xs != null && ys != null;
        }

        internal static byte[] Prepare(byte[] bytes, out bool animated)
        {
            animated = false;
            if (bytes == null || bytes.Length < 32) return null;
            using (var stream = new MemoryStream(bytes))
            using (var source = Image.FromStream(stream))
            {
                int[] xs, ys;
                bool[] ink;
                if (!Measure(source, out xs, out ys, out ink)) return null;
                if (xs.Length == 2 && ys.Length == 2) return SpriteCutout.ProcessToTransparentPng(source, 220);
                var tiles = new List<Rectangle>();
                bool regular = xs.Length == 4 && ys.Length == 4;
                for (int j = 1; j < ys.Length; j++)
                    for (int i = 1; i < xs.Length; i++)
                    {
                        int x0 = xs[i - 1], y0 = ys[j - 1], w = xs[i] - x0, h = ys[j] - y0;
                        if (w < 68 || w > 124 || h < 68 || h > 124) regular = false;
                        int count = 0, left = xs[i], top = ys[j], right = x0, bottom = y0;
                        for (int y = y0; y < ys[j]; y++)
                            for (int x = x0; x < xs[i]; x++)
                            {
                                if (!ink[y * Scan + x]) continue;
                                count++;
                                left = Math.Min(left, x);
                                right = Math.Max(right, x + 1);
                                top = Math.Min(top, y);
                                bottom = Math.Max(bottom, y + 1);
                            }
                        if (count < w * h / 20 || right - left < w / 4 || bottom - top < h / 4) continue;
                        // 保留一圈背景，方便沿轮廓去底，同时避开边框。
                        tiles.Add(Rectangle.FromLTRB(Math.Max(x0, left - 2) * source.Width / Scan,
                            Math.Max(y0, top - 2) * source.Height / Scan,
                            Math.Min(xs[i], right + 2) * source.Width / Scan,
                            Math.Min(ys[j], bottom + 2) * source.Height / Scan));
                    }
                if (tiles.Count == 0) return null;
                // 格数有误时只保留第一只完整角色。不要把整张九宫格当作一只，也不发起第二次付费请求。
                animated = regular && tiles.Count == 9;
                int n = animated ? 9 : 1, size = animated ? Cell : 220;
                using (var result = new Bitmap(size * n, size, PixelFormat.Format32bppArgb))
                using (var output = new MemoryStream())
                {
                    using (var g = Graphics.FromImage(result))
                        for (int i = 0; i < n; i++) SpriteCutout.DrawCell(source, tiles[i], g, size, i * size);
                    result.Save(output, ImageFormat.Png);
                    return output.ToArray();
                }
            }
        }
    }
}
