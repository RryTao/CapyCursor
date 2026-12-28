using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CapyCursor
{
    internal static class CursorNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);
        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr CreateIconIndirect(ref ICONINFO info);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool DestroyCursor(IntPtr hcur);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetSystemCursor(IntPtr hcur, uint id);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern IntPtr LoadImage(IntPtr hInst, string path, uint type, int cx, int cy, uint flags);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr sec, int off);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    }

    // Zero-allocation W3C SVG path 'd' parser (M/m/L/l/H/h/V/v/C/c/Q/q/Z/z).
    internal static class SvgPathEngine
    {
        public static GraphicsPath Parse(string d, float scale, float offsetX, float offsetY)
        {
            GraphicsPath gp = new GraphicsPath();
            if (string.IsNullOrWhiteSpace(d)) return gp;

            int i = 0, n = d.Length;
            char cmd = '\0';
            float cx = 0f, cy = 0f, sx = 0f, sy = 0f;

            while (i < n)
            {
                SkipSep(d, ref i, n);
                if (i >= n) break;
                char ch = d[i];
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z'))
                {
                    cmd = ch; i++;
                    if (cmd == 'Z' || cmd == 'z') { gp.CloseFigure(); cx = sx; cy = sy; continue; }
                }

                switch (cmd)
                {
                    case 'M': case 'm':
                    {
                        float x = NextNum(d, ref i, n), y = NextNum(d, ref i, n);
                        if (cmd == 'm') { x += cx; y += cy; }
                        gp.StartFigure(); cx = sx = x; cy = sy = y;
                        cmd = cmd == 'M' ? 'L' : 'l';
                        break;
                    }
                    case 'L': case 'l':
                    {
                        float x = NextNum(d, ref i, n), y = NextNum(d, ref i, n);
                        if (cmd == 'l') { x += cx; y += cy; }
                        gp.AddLine(cx * scale + offsetX, cy * scale + offsetY, x * scale + offsetX, y * scale + offsetY);
                        cx = x; cy = y;
                        break;
                    }
                    case 'H': case 'h':
                    {
                        float x = NextNum(d, ref i, n);
                        if (cmd == 'h') x += cx;
                        gp.AddLine(cx * scale + offsetX, cy * scale + offsetY, x * scale + offsetX, cy * scale + offsetY);
                        cx = x;
                        break;
                    }
                    case 'V': case 'v':
                    {
                        float y = NextNum(d, ref i, n);
                        if (cmd == 'v') y += cy;
                        gp.AddLine(cx * scale + offsetX, cy * scale + offsetY, cx * scale + offsetX, y * scale + offsetY);
                        cy = y;
                        break;
                    }
                    case 'C': case 'c':
                    {
                        float x1 = NextNum(d, ref i, n), y1 = NextNum(d, ref i, n);
                        float x2 = NextNum(d, ref i, n), y2 = NextNum(d, ref i, n);
                        float x = NextNum(d, ref i, n), y = NextNum(d, ref i, n);
                        if (cmd == 'c') { x1 += cx; y1 += cy; x2 += cx; y2 += cy; x += cx; y += cy; }
                        gp.AddBezier(cx * scale + offsetX, cy * scale + offsetY, x1 * scale + offsetX, y1 * scale + offsetY,
                            x2 * scale + offsetX, y2 * scale + offsetY, x * scale + offsetX, y * scale + offsetY);
                        cx = x; cy = y;
                        break;
                    }
                    case 'Q': case 'q':
                    {
                        float qx = NextNum(d, ref i, n), qy = NextNum(d, ref i, n);
                        float x = NextNum(d, ref i, n), y = NextNum(d, ref i, n);
                        if (cmd == 'q') { qx += cx; qy += cy; x += cx; y += cy; }
                        const float k = 2f / 3f;
                        gp.AddBezier(cx * scale + offsetX, cy * scale + offsetY,
                            (cx + k * (qx - cx)) * scale + offsetX, (cy + k * (qy - cy)) * scale + offsetY,
                            (x + k * (qx - x)) * scale + offsetX, (y + k * (qy - y)) * scale + offsetY,
                            x * scale + offsetX, y * scale + offsetY);
                        cx = x; cy = y;
                        break;
                    }
                    default: i++; break;
                }
            }
            return gp;
        }

        static void SkipSep(string s, ref int i, int n)
        {
            while (i < n) { char c = s[i]; if (c == ' ' || c == ',' || c == '\t' || c == '\r' || c == '\n') i++; else break; }
        }

        static float NextNum(string s, ref int i, int n)
        {
            SkipSep(s, ref i, n);
            if (i >= n) return 0f;
            float sign = 1f;
            if (s[i] == '-') { sign = -1f; i++; } else if (s[i] == '+') i++;
            double val = 0.0;
            while (i < n) { int d = s[i] - '0'; if (d < 0 || d > 9) break; val = val * 10.0 + d; i++; }
            if (i < n && s[i] == '.')
            {
                i++;
                double frac = 0.1;
                while (i < n) { int d = s[i] - '0'; if (d < 0 || d > 9) break; val += d * frac; frac *= 0.1; i++; }
            }
            return (float)(val * sign);
        }
    }

    // Memory-only SVG Vector cursor system: all 6 cursors cached once in canonical 64x64 viewBox space (ZERO per-paint GDI churn!).
    internal static class CursorToys
    {
        public const int Default = 0, Tangerine = 1, Watermelon = 2, Laser = 3, Grass = 4, Duck = 5, Custom = 6, Count = 7;

        const uint OCR_NORMAL = 32512, SPI_SETCURSORS = 0x0057, IMAGE_CURSOR = 2, LR_LOADFROMFILE = 0x00000010;
        const int SM_CXCURSOR = 13;

        static readonly object Sync = new object();
        static readonly object DrawSync = new object();
        static bool applied, hooksInstalled;
        static readonly CachedToy[] ToyCache = new CachedToy[6];
        static readonly float[,] WatermelonSeeds = { { 26f, 27f }, { 34.5f, 30.5f }, { 24.5f, 35.5f }, { 32f, 38f }, { 39f, 35.5f } };

        sealed class CachedToy { public GraphicsPath[] Paths; public Brush[] Brushes; public Pen[] Pens; }

        static void InstallRestoreGuards()
        {
            if (hooksInstalled) return;
            hooksInstalled = true;
            AppDomain.CurrentDomain.ProcessExit += delegate { Restore(); };
            AppDomain.CurrentDomain.UnhandledException += delegate { Restore(); };
            try { SystemEvents.SessionEnding += delegate { Restore(); }; } catch { }
        }

        public static int GetCursorSize()
        {
            int sz = CursorNative.GetSystemMetrics(SM_CXCURSOR);
            return sz < 32 ? 32 : (sz > 96 ? 96 : sz);
        }

        public static void Restore()
        {
            lock (Sync)
            {
                if (!applied) return;
                applied = false;
                try { CursorNative.SystemParametersInfo(SPI_SETCURSORS, 0, IntPtr.Zero, 0); } catch { }
            }
        }

        public static bool Apply(int toyId, string customPath, bool silentTest)
        {
            if (silentTest) return true;
            lock (Sync)
            {
                InstallRestoreGuards();
                if (toyId <= Default || toyId >= Count) { Restore(); return true; }

                int size = GetCursorSize();
                IntPtr hcur = IntPtr.Zero;
                if (toyId == Custom)
                {
                    if (string.IsNullOrEmpty(customPath) || !File.Exists(customPath)) { Restore(); return false; }
                    if (Path.GetExtension(customPath).Equals(".cur", StringComparison.OrdinalIgnoreCase))
                        hcur = CursorNative.LoadImage(IntPtr.Zero, customPath, IMAGE_CURSOR, size, size, LR_LOADFROMFILE);
                    if (hcur == IntPtr.Zero)
                    {
                        try
                        {
                            using (Image img = Image.FromFile(customPath))
                            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                            {
                                using (Graphics g = Graphics.FromImage(bmp))
                                {
                                    g.SmoothingMode = SmoothingMode.AntiAlias;
                                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                    g.DrawImage(img, 0, 0, size, size);
                                }
                                hcur = CreateCursorFromBitmap(bmp, size / 4, size / 4);
                            }
                        }
                        catch { Restore(); return false; }
                    }
                }
                else
                {
                    using (Bitmap bmp = CreateToyBitmap(toyId, size))
                    {
                        int h = toyId == Laser ? size / 2 : (toyId == Watermelon ? size / 6 : size / 3);
                        hcur = CreateCursorFromBitmap(bmp, h, h);
                    }
                }

                if (hcur == IntPtr.Zero) return false;
                if (!CursorNative.SetSystemCursor(hcur, OCR_NORMAL)) { CursorNative.DestroyCursor(hcur); return false; }
                applied = true;
                return true;
            }
        }

        public static Bitmap CreateToyBitmap(int toyId, int size)
        {
            if (size < 24) size = 24;
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                DrawSvgCursor(g, toyId, 0, 0, size);
            }
            return bmp;
        }

        public static void DrawSvgCursor(Graphics g, int toyId, float ox, float oy, float size)
        {
            if (g == null || toyId < 0 || toyId > Duck) return;
            float s = size / 64f;
            lock (DrawSync)
            {
                CachedToy c = ToyCache[toyId] ?? (ToyCache[toyId] = BuildToyCache(toyId));
                GraphicsState saved = g.Save();
                try
                {
                    g.TranslateTransform(ox, oy);
                    g.ScaleTransform(s, s);
                    RenderCachedToy(g, toyId, c);
                }
                finally { g.Restore(saved); }
            }
        }

        static GraphicsPath P64(string d) { return SvgPathEngine.Parse(d, 1f, 0f, 0f); }
        static Brush SB(int a, int r, int g, int b) { return new SolidBrush(Color.FromArgb(a, r, g, b)); }
        static Brush LG(float x0, float y0, float x1, float y1, Color c0, Color c1) { return new LinearGradientBrush(new PointF(x0, y0), new PointF(x1, y1), c0, c1); }
        static Pen RP(Color col, float w, bool caps)
        {
            Pen p = new Pen(col, w) { LineJoin = LineJoin.Round };
            if (caps) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; }
            return p;
        }

        static CachedToy BuildToyCache(int toyId)
        {
            switch (toyId)
            {
                case Default:
                    return new CachedToy
                    {
                        Paths = new[] { P64("M 14 8 C 14 6 16.5 5 18.2 6.5 L 51 35 C 52.8 36.6 51.8 39.5 49.4 39.8 L 34.5 41.5 L 42 54.5 C 42.9 56.1 42.3 58.1 40.7 59 L 36.2 61.4 C 34.6 62.3 32.6 61.7 31.7 60.1 L 24.4 47.2 L 17.5 55 C 16 56.7 13.3 55.6 13.3 53.3 Z") },
                        Brushes = new[] { SB(46, 0, 0, 0), LG(12, 6, 50, 60, Color.FromArgb(255, 255, 255), Color.FromArgb(236, 232, 226)) },
                        Pens = new[] { RP(Color.FromArgb(46, 36, 30), 2.8f, false) }
                    };
                case Tangerine:
                    return new CachedToy
                    {
                        Paths = new[]
                        {
                            P64("M 32 16 C 48 16 57 26.5 57 39.5 C 57 52.5 46.5 60 32 60 C 17.5 60 7 52.5 7 39.5 C 7 26.5 16 16 32 16 Z"),
                            P64("M 18 27 C 21 22 27 21 29.5 23 C 31 24.3 28.5 27.8 25 30 C 21.5 32.2 16.5 30.5 18 27 Z"),
                            P64("M 32 18.5 Q 30.5 11 26.5 8.5"),
                            P64("M 32.5 17 C 35 8.5 45 4.5 54 7.5 C 52 15.5 43.5 20.5 32.5 17 Z"),
                            P64("M 34.5 15.8 Q 42.5 11.5 49.5 9.4")
                        },
                        Brushes = new[]
                        {
                            SB(42, 48, 22, 8),
                            LG(18, 16, 48, 60, Color.FromArgb(255, 178, 66), Color.FromArgb(236, 102, 22)),
                            SB(168, 255, 240, 194),
                            LG(33, 6, 54, 18, Color.FromArgb(128, 222, 92), Color.FromArgb(56, 158, 62))
                        },
                        Pens = new[]
                        {
                            RP(Color.FromArgb(98, 50, 20), 2.8f, false),
                            RP(Color.FromArgb(108, 64, 32), 2.8f, true),
                            RP(Color.FromArgb(42, 96, 40), 2.4f, false),
                            RP(Color.FromArgb(165, 226, 255, 185), 1.5f, true)
                        }
                    };
                case Watermelon:
                    return new CachedToy
                    {
                        Paths = new[]
                        {
                            P64("M 10 10 L 56 26 C 51.5 43.5 39.5 54 22 57.5 Z"),
                            P64("M 12.5 13 L 51.2 26.8 C 47.4 41.2 37.2 49.8 22.8 53.0 Z"),
                            P64("M 14 14.8 L 48.2 27.0 C 44.8 39.2 35.8 46.8 23.2 49.6 Z"),
                            P64("M 18.5 19.5 L 33 25 C 31.2 27.6 28.5 29.2 25.5 29.8 Z")
                        },
                        Brushes = new[]
                        {
                            SB(42, 0, 0, 0),
                            LG(20, 56, 56, 26, Color.FromArgb(42, 146, 62), Color.FromArgb(68, 178, 82)),
                            SB(255, 228, 248, 212),
                            LG(14, 14, 44, 46, Color.FromArgb(255, 108, 118), Color.FromArgb(226, 52, 72)),
                            SB(88, 255, 232, 232),
                            SB(255, 54, 28, 26)
                        },
                        Pens = new[] { RP(Color.FromArgb(34, 86, 42), 2.6f, false) }
                    };
                case Laser:
                {
                    GraphicsPath aura = new GraphicsPath();
                    aura.AddEllipse(6f, 6f, 52f, 52f);
                    PathGradientBrush pgb = new PathGradientBrush(aura)
                    {
                        CenterColor = Color.FromArgb(170, 255, 58, 72),
                        SurroundColors = new[] { Color.FromArgb(0, 255, 42, 62) }
                    };
                    return new CachedToy
                    {
                        Paths = new[] { aura },
                        Brushes = new Brush[] { pgb, LG(20, 20, 44, 44, Color.FromArgb(255, 108, 118), Color.FromArgb(232, 22, 46)), SB(250, 255, 245, 245) },
                        Pens = new[] { RP(Color.FromArgb(215, 255, 116, 128), 2.2f, true) }
                    };
                }
                case Grass:
                    return new CachedToy
                    {
                        Paths = new[]
                        {
                            P64("M 32 56 C 32 42 32 34 32 24"),
                            P64("M 32 29 C 24 28 11 22 9 12 C 19 10 29 16 32 29 Z"),
                            P64("M 32 27 C 40 26 53 20 55 10 C 45 8 35 14 32 27 Z"),
                            P64("M 30 26 Q 21 20 13.5 14.5"),
                            P64("M 34 24.5 Q 43 18.5 50.5 12.8")
                        },
                        Brushes = new[]
                        {
                            LG(9, 12, 32, 29, Color.FromArgb(148, 232, 102), Color.FromArgb(58, 166, 68)),
                            LG(55, 10, 32, 27, Color.FromArgb(162, 240, 114), Color.FromArgb(62, 174, 72)),
                            SB(225, 198, 244, 255),
                            SB(255, 255, 255, 255)
                        },
                        Pens = new[]
                        {
                            RP(Color.FromArgb(52, 148, 56), 4.6f, true),
                            RP(Color.FromArgb(38, 96, 44), 2.5f, false),
                            RP(Color.FromArgb(170, 234, 255, 200), 1.6f, true)
                        }
                    };
                default:
                    return new CachedToy
                    {
                        Paths = new[]
                        {
                            P64("M 13 33 C 9 32 7 28 9.5 27 C 13 26.5 16.5 29.5 20 30.5 C 21 20 27 11 37 11 C 46 11 51.5 17 51.5 24.5 C 51.5 28.5 49.5 31.5 47 33.5 C 51 37 52.5 42.5 51 48 C 49 54.5 41 58 30 58 C 17 58 10 51.5 10 42.5 C 10 38.5 11.2 35.5 13 33 Z"),
                            P64("M 49.5 22.5 C 54.5 22 59 24 58.8 27 C 58.5 29.8 54 31 48.5 29.8 Z"),
                            P64("M 22 39 C 28 37.5 35 39.5 36.5 44 C 37.8 48 33 51.5 26 50.5 C 21 49.8 18.5 44.5 22 39 Z")
                        },
                        Brushes = new[]
                        {
                            SB(42, 48, 30, 8),
                            LG(49, 22, 58, 31, Color.FromArgb(255, 162, 56), Color.FromArgb(236, 102, 24)),
                            LG(24, 11, 42, 58, Color.FromArgb(255, 238, 104), Color.FromArgb(248, 188, 36)),
                            SB(255, 255, 224, 76), SB(155, 255, 134, 136), SB(255, 46, 28, 18), SB(255, 255, 255, 255)
                        },
                        Pens = new[]
                        {
                            RP(Color.FromArgb(116, 56, 18), 2.4f, false),
                            RP(Color.FromArgb(114, 72, 20), 2.7f, false),
                            RP(Color.FromArgb(166, 114, 24), 2.1f, false)
                        }
                    };
            }
        }

        static void FillShadow(Graphics g, GraphicsPath path, Brush brush, float dx, float dy)
        {
            g.TranslateTransform(dx, dy); g.FillPath(brush, path); g.TranslateTransform(-dx, -dy);
        }

        static void RenderCachedToy(Graphics g, int toyId, CachedToy c)
        {
            switch (toyId)
            {
                case Default:
                    FillShadow(g, c.Paths[0], c.Brushes[0], 1.5f, 2.2f);
                    g.FillPath(c.Brushes[1], c.Paths[0]); g.DrawPath(c.Pens[0], c.Paths[0]);
                    break;
                case Tangerine:
                    FillShadow(g, c.Paths[0], c.Brushes[0], 1.2f, 2.2f);
                    g.FillPath(c.Brushes[1], c.Paths[0]); g.DrawPath(c.Pens[0], c.Paths[0]);
                    g.FillPath(c.Brushes[2], c.Paths[1]); g.DrawPath(c.Pens[1], c.Paths[2]);
                    g.FillPath(c.Brushes[3], c.Paths[3]); g.DrawPath(c.Pens[2], c.Paths[3]); g.DrawPath(c.Pens[3], c.Paths[4]);
                    break;
                case Watermelon:
                    FillShadow(g, c.Paths[0], c.Brushes[0], 1.4f, 2.2f);
                    g.FillPath(c.Brushes[1], c.Paths[0]); g.FillPath(c.Brushes[2], c.Paths[1]);
                    g.FillPath(c.Brushes[3], c.Paths[2]); g.FillPath(c.Brushes[4], c.Paths[3]);
                    for (int k = 0; k < 5; k++)
                        g.FillEllipse(c.Brushes[5], WatermelonSeeds[k, 0] - 1.8f, WatermelonSeeds[k, 1] - 2.2f, 3.6f, 4.4f);
                    g.DrawPath(c.Pens[0], c.Paths[0]);
                    break;
                case Laser:
                    g.FillPath(c.Brushes[0], c.Paths[0]);
                    g.DrawLine(c.Pens[0], 32f, 8f, 32f, 16f); g.DrawLine(c.Pens[0], 32f, 48f, 32f, 56f);
                    g.DrawLine(c.Pens[0], 8f, 32f, 16f, 32f); g.DrawLine(c.Pens[0], 48f, 32f, 56f, 32f);
                    g.DrawEllipse(c.Pens[0], 15f, 15f, 34f, 34f);
                    g.FillEllipse(c.Brushes[1], 21f, 21f, 22f, 22f); g.FillEllipse(c.Brushes[2], 26.5f, 26.5f, 11f, 11f);
                    break;
                case Grass:
                    g.DrawPath(c.Pens[0], c.Paths[0]);
                    g.FillPath(c.Brushes[0], c.Paths[1]); g.DrawPath(c.Pens[1], c.Paths[1]);
                    g.FillPath(c.Brushes[1], c.Paths[2]); g.DrawPath(c.Pens[1], c.Paths[2]);
                    g.DrawPath(c.Pens[2], c.Paths[3]); g.DrawPath(c.Pens[2], c.Paths[4]);
                    g.FillEllipse(c.Brushes[2], 42f, 15f, 5.2f, 5.2f); g.FillEllipse(c.Brushes[3], 43.2f, 16f, 2.0f, 2.0f);
                    break;
                case Duck:
                    FillShadow(g, c.Paths[0], c.Brushes[0], 1.2f, 2.2f);
                    g.FillPath(c.Brushes[1], c.Paths[1]); g.DrawPath(c.Pens[0], c.Paths[1]);
                    g.FillPath(c.Brushes[2], c.Paths[0]); g.DrawPath(c.Pens[1], c.Paths[0]);
                    g.FillPath(c.Brushes[3], c.Paths[2]); g.DrawPath(c.Pens[2], c.Paths[2]);
                    g.FillEllipse(c.Brushes[4], 36.5f, 24.5f, 7.2f, 4.6f);
                    g.FillEllipse(c.Brushes[5], 39.2f, 18.2f, 5.4f, 5.8f);
                    g.FillEllipse(c.Brushes[6], 40.4f, 19.2f, 2.2f, 2.2f);
                    break;
            }
        }

        static IntPtr CreateCursorFromBitmap(Bitmap bmp, int hotX, int hotY)
        {
            IntPtr hColor = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr hMask = IntPtr.Zero;
            try
            {
                using (Bitmap mask = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format1bppIndexed))
                    hMask = mask.GetHbitmap();
                CursorNative.ICONINFO ii = new CursorNative.ICONINFO { fIcon = false, xHotspot = hotX, yHotspot = hotY, hbmColor = hColor, hbmMask = hMask };
                return CursorNative.CreateIconIndirect(ref ii);
            }
            finally
            {
                if (hColor != IntPtr.Zero) CursorNative.DeleteObject(hColor);
                if (hMask != IntPtr.Zero) CursorNative.DeleteObject(hMask);
            }
        }
    }

    // Ultra-lightweight click-through layered window rendering a fading glowing red trail
    internal sealed class LaserTrailOverlay : Form
    {
        const int BoxSize = 180;
        readonly PointF[] pts = new PointF[14];
        readonly double[] ages = new double[14];
        int count;
        IntPtr memDc, dib, prevObj, bits;
        Bitmap bmp;
        Graphics gfx;
        readonly Pen trailPen = new Pen(Color.Red, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        bool stealth = true;

        public LaserTrailOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(BoxSize, BoxSize);
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000; return cp; }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        void EnsureSurface()
        {
            if (memDc != IntPtr.Zero) return;
            memDc = CursorNative.CreateCompatibleDC(IntPtr.Zero);
            CursorNative.BITMAPINFOHEADER bmi = new CursorNative.BITMAPINFOHEADER
            {
                biSize = Marshal.SizeOf(typeof(CursorNative.BITMAPINFOHEADER)),
                biWidth = BoxSize, biHeight = -BoxSize, biPlanes = 1, biBitCount = 32
            };
            dib = CursorNative.CreateDIBSection(memDc, ref bmi, 0, out bits, IntPtr.Zero, 0);
            prevObj = CursorNative.SelectObject(memDc, dib);
            bmp = new Bitmap(BoxSize, BoxSize, BoxSize * 4, PixelFormat.Format32bppPArgb, bits);
            gfx = Graphics.FromImage(bmp);
            gfx.SmoothingMode = SmoothingMode.AntiAlias;
        }

        public void SetStealth(bool hide)
        {
            stealth = hide;
            if (IsHandleCreated) { try { CursorNative.SetWindowDisplayAffinity(Handle, stealth ? 0x11u : 0u); } catch { } }
        }

        public void HideTrail() { count = 0; if (Visible) Hide(); }

        public void UpdateTrail(Point cursorPt, double dt)
        {
            int keep = 0;
            for (int i = 0; i < count; i++)
            {
                double a = ages[i] + dt;
                if (a < 0.22) { pts[keep] = pts[i]; ages[keep] = a; keep++; }
            }
            count = keep;

            if (count == 0 || Math.Abs(pts[count - 1].X - cursorPt.X) + Math.Abs(pts[count - 1].Y - cursorPt.Y) > 2.5f)
            {
                if (count == pts.Length)
                {
                    Array.Copy(pts, 1, pts, 0, pts.Length - 1);
                    Array.Copy(ages, 1, ages, 0, ages.Length - 1);
                    count--;
                }
                pts[count] = new PointF(cursorPt.X, cursorPt.Y);
                ages[count] = 0.0;
                count++;
            }

            if (count < 2) { if (Visible) Hide(); return; }
            if (!Visible) { Show(); SetStealth(stealth); }
            EnsureSurface();

            int left = cursorPt.X - BoxSize / 2, top = cursorPt.Y - BoxSize / 2;
            gfx.Clear(Color.Transparent);
            for (int i = 1; i < count; i++)
            {
                double life = 1.0 - ages[i] / 0.22;
                int alpha = (int)(life * life * 175.0);
                if (alpha < 6) continue;
                trailPen.Color = Color.FromArgb(alpha, 255, 52, 66);
                trailPen.Width = (float)(1.8 + life * 4.5);
                gfx.DrawLine(trailPen, pts[i - 1].X - left, pts[i - 1].Y - top, pts[i].X - left, pts[i].Y - top);
            }

            Point dst = new Point(left, top), src = Point.Empty;
            Size sz = new Size(BoxSize, BoxSize);
            CursorNative.BLENDFUNCTION bf = new CursorNative.BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
            CursorNative.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref sz, memDc, ref src, 0, ref bf, 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                trailPen.Dispose();
                if (gfx != null) { gfx.Dispose(); gfx = null; }
                if (bmp != null) { bmp.Dispose(); bmp = null; }
            }
            if (memDc != IntPtr.Zero)
            {
                if (prevObj != IntPtr.Zero) CursorNative.SelectObject(memDc, prevObj);
                if (dib != IntPtr.Zero) CursorNative.DeleteObject(dib);
                CursorNative.DeleteDC(memDc);
                memDc = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }
    }
}
