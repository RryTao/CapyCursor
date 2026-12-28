using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace CapyCursor
{
    // Pure-C# smart background remover & sprite normalizer for AI-generated & imported pet images.
    // Uses border flood-fill color keying (squared-distance, flat queue) + 1px edge feathering + tight auto-crop.
    internal static class SpriteCutout
    {
        const int BgDistSqMax = 44 * 44;
        const int FeatherDistSqMax = 78 * 78;

        public static byte[] ProcessToTransparentPng(byte[] rawImageBytes, int targetSize)
        {
            if (rawImageBytes == null || rawImageBytes.Length == 0) return null;
            using (MemoryStream ms = new MemoryStream(rawImageBytes))
            using (Image img = Image.FromStream(ms))
            {
                return ProcessToTransparentPng(img, targetSize);
            }
        }

        public static byte[] ProcessToTransparentPng(Image source, int targetSize)
        {
            if (source == null) return null;
            if (targetSize < 128) targetSize = 128;
            if (targetSize > 320) targetSize = 320;

            using (var result = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb))
            using (var output = new MemoryStream())
            {
                using (var g = Graphics.FromImage(result))
                    DrawCell(source, new Rectangle(0, 0, source.Width, source.Height), g, targetSize, 0);
                result.Save(output, ImageFormat.Png);
                return output.ToArray();
            }
        }

        internal static unsafe void DrawCell(Image source, Rectangle crop, Graphics target, int targetSize, int offset)
        {
            int workW = crop.Width, workH = crop.Height;
            if (workW > 384 || workH > 384)
            {
                double r = Math.Min(384.0 / workW, 384.0 / workH);
                workW = Math.Max(16, (int)Math.Round(workW * r));
                workH = Math.Max(16, (int)Math.Round(workH * r));
            }

            using (Bitmap bmp = new Bitmap(workW, workH, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(source, new Rectangle(0, 0, workW, workH), crop, GraphicsUnit.Pixel);
                }

                Rectangle rect = new Rectangle(0, 0, workW, workH);
                BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int minX = workW, maxX = -1, minY = workH, maxY = -1;
                try
                {
                    int stride = data.Stride;
                    byte* scan0 = (byte*)data.Scan0;

                    int transparentCorners = 0;
                    int sumR = 0, sumG = 0, sumB = 0;
                    SampleCorner(scan0, ref transparentCorners, ref sumR, ref sumG, ref sumB);
                    SampleCorner(scan0 + (workW - 1) * 4, ref transparentCorners, ref sumR, ref sumG, ref sumB);
                    SampleCorner(scan0 + (workH - 1) * stride, ref transparentCorners, ref sumR, ref sumG, ref sumB);
                    SampleCorner(scan0 + (workH - 1) * stride + (workW - 1) * 4, ref transparentCorners, ref sumR, ref sumG, ref sumB);

                    if (transparentCorners < 3)
                    {
                        int bgR = sumR >> 2, bgG = sumG >> 2, bgB = sumB >> 2;
                        int total = workW * workH;
                        byte[] visited = new byte[total];
                        int[] queue = new int[total];
                        int qHead = 0, qTail = 0;

                        fixed (byte* pVis = visited)
                        fixed (int* pQ = queue)
                        {
                            for (int x = 0; x < workW; x++)
                            {
                                TryPush(x, 0, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                                TryPush(x, workH - 1, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                            }
                            for (int y = 1; y < workH - 1; y++)
                            {
                                TryPush(0, y, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                                TryPush(workW - 1, y, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                            }

                            while (qHead < qTail)
                            {
                                int packed = pQ[qHead++];
                                int x = packed & 0xFFFF;
                                int y = packed >> 16;
                                scan0[y * stride + x * 4 + 3] = 0;

                                if (x > 0) TryPush(x - 1, y, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                                if (x + 1 < workW) TryPush(x + 1, y, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                                if (y > 0) TryPush(x, y - 1, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                                if (y + 1 < workH) TryPush(x, y + 1, workW, stride, scan0, bgR, bgG, bgB, pVis, pQ, ref qTail);
                            }

                            // Soft 1px feathering on boundary pixels close to background color to kill white halos
                            for (int y = 1; y < workH - 1; y++)
                            {
                                int rowIdx = y * workW;
                                byte* rowPtr = scan0 + y * stride;
                                for (int x = 1; x < workW - 1; x++)
                                {
                                    int idx = rowIdx + x;
                                    if (pVis[idx] != 0) continue;
                                    if ((pVis[idx - 1] | pVis[idx + 1] | pVis[idx - workW] | pVis[idx + workW]) == 0)
                                        continue;
                                    byte* p = rowPtr + x * 4;
                                    int dr = p[2] - bgR, dg = p[1] - bgG, db = p[0] - bgB;
                                    int distSq = dr * dr + dg * dg + db * db;
                                    if (distSq < FeatherDistSqMax)
                                    {
                                        int dist = (int)Math.Sqrt(distSq);
                                        int a = (dist - 24) * 255 / 54;
                                        p[3] = (byte)(a < 0 ? 0 : (a > 255 ? 255 : a));
                                    }
                                }
                            }
                        }
                    }

                    // Find tight opaque bounding box
                    for (int y = 0; y < workH; y++)
                    {
                        byte* pAlpha = scan0 + y * stride + 3;
                        for (int x = 0; x < workW; x++, pAlpha += 4)
                        {
                            if (*pAlpha > 28)
                            {
                                if (x < minX) minX = x;
                                if (x > maxX) maxX = x;
                                if (y < minY) minY = y;
                                if (y > maxY) maxY = y;
                            }
                        }
                    }
                }
                finally
                {
                    bmp.UnlockBits(data);
                }

                if (maxX <= minX || maxY <= minY)
                {
                    minX = 0; maxX = workW - 1;
                    minY = 0; maxY = workH - 1;
                }

                int cw = maxX - minX + 1;
                int ch = maxY - minY + 1;
                int maxDim = cw > ch ? cw : ch;
                int drawW = (int)Math.Round(cw * (targetSize * 0.84) / maxDim);
                int drawH = (int)Math.Round(ch * (targetSize * 0.84) / maxDim);

                target.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int dx = offset + (targetSize - drawW) / 2;
                int dy = targetSize - drawH - (int)(targetSize * 0.08);
                target.DrawImage(bmp, new Rectangle(dx, dy, drawW, drawH), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);
            }
        }

        static unsafe void SampleCorner(byte* p, ref int transparentCount, ref int sumR, ref int sumG, ref int sumB)
        {
            if (p[3] < 40) transparentCount++;
            sumB += p[0]; sumG += p[1]; sumR += p[2];
        }

        static unsafe void TryPush(
            int x, int y, int w, int stride, byte* scan0,
            int bgR, int bgG, int bgB, byte* pVis, int* pQ, ref int qTail)
        {
            int idx = y * w + x;
            if (pVis[idx] != 0) return;
            byte* p = scan0 + y * stride + x * 4;
            if (p[3] >= 24)
            {
                int dr = p[2] - bgR, dg = p[1] - bgG, db = p[0] - bgB;
                if (dr * dr + dg * dg + db * db > BgDistSqMax) return;
            }
            pVis[idx] = 1;
            pQ[qTail++] = (y << 16) | x;
        }
    }
}
