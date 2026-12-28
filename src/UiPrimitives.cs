using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    internal enum PillVariant
    {
        Secondary = 0,
        Primary = 1,
        SoftAccent = 2,
        Tag = 3,
        Ghost = 4
    }

    // Single source of truth for the sunlit Japanese stationery / MUJI / Apple Notes daylight palette.
    // All 3 moods are pure daylight paper craft — zero dark mode anywhere.
    internal sealed class WarmPalette
    {
        public int Mode;
        public bool IsDark; // Always false; retained for caller compatibility.
        public Color WindowBg;
        public Color SidebarBg;
        public Color Surface;
        public Color SurfaceLift;
        public Color SurfaceWell;
        public Color StageCenter;
        public Color StageEdge;
        public Color Hairline;
        public Color Text;
        public Color SubText;
        public Color Muted;
        public Color Accent;
        public Color AccentSoft;
        public Color PrimaryFill;
        public Color PrimaryText;
        public Color Success;
        public Color Danger;
        public Color ShadowInk;
        public Color SunTint;

        public static readonly WarmPalette Default = CreateForMode(0);

        public static bool ResolveDark(int themeMode)
        {
            return false;
        }

        public static int NormalizeMode(int themeMode)
        {
            if (themeMode == 1) return 1;
            if (themeMode == 2) return 2;
            return 0;
        }

        public static string[] MoodNames(int lang)
        {
            return lang == 1
                ? new[] { "Morning Paper", "Warm Tea", "Celadon" }
                : new[] { I18n.T("晨光奶白", "Morning"), I18n.T("暖茶米纸", "Warm tea"), I18n.T("青瓷素纸", "Celadon") };
        }

        public static WarmPalette Create()
        {
            return CreateForMode(0);
        }

        public static WarmPalette Create(bool dark)
        {
            return CreateForMode(0);
        }

        static WarmPalette Build(
            int mode,
            Color windowBg, Color sidebarBg, Color surface, Color surfaceLift, Color surfaceWell,
            Color stageCenter, Color stageEdge, Color hairline,
            Color text, Color subText, Color muted,
            Color accent, Color accentSoft, Color primaryFill, Color primaryText,
            Color success, Color danger, Color shadowInk, Color sunTint)
        {
            WarmPalette p = new WarmPalette();
            p.Mode = mode;
            p.IsDark = false;
            p.WindowBg = windowBg;
            p.SidebarBg = sidebarBg;
            p.Surface = surface;
            p.SurfaceLift = surfaceLift;
            p.SurfaceWell = surfaceWell;
            p.StageCenter = stageCenter;
            p.StageEdge = stageEdge;
            p.Hairline = hairline;
            p.Text = text;
            p.SubText = subText;
            p.Muted = muted;
            p.Accent = accent;
            p.AccentSoft = accentSoft;
            p.PrimaryFill = primaryFill;
            p.PrimaryText = primaryText;
            p.Success = success;
            p.Danger = danger;
            p.ShadowInk = shadowInk;
            p.SunTint = sunTint;
            return p;
        }

        public static WarmPalette CreateForMode(int themeMode)
        {
            int mode = NormalizeMode(themeMode);
            if (mode == 1)
            {
                // 1 = 暖茶米纸 (Warm Tea Paper — crisp warm daylight, zero muddy fog)
                return Build(1,
                    Color.FromArgb(243, 239, 232), // WindowBg    #F3EFE8 (lum ~239.4)
                    Color.FromArgb(234, 228, 218), // SidebarBg   #EAE4DA (lum ~228.7)
                    Color.FromArgb(255, 255, 255), // Surface     #FFFFFF (lum 255.0)
                    Color.FromArgb(250, 248, 244), // SurfaceLift #FAF8F4
                    Color.FromArgb(230, 223, 212), // SurfaceWell #E6DFD4
                    Color.FromArgb(255, 253, 249), // StageCenter #FFFDF9 (lum ~253.1)
                    Color.FromArgb(236, 228, 215), // StageEdge   #ECE4D7
                    Color.FromArgb(223, 216, 204), // Hairline    #DFD8CC
                    Color.FromArgb(33, 28, 24),    // Text        #211C18 (lum ~29.0)
                    Color.FromArgb(109, 98, 87),   // SubText     #6D6257
                    Color.FromArgb(112, 99, 87), // Muted
                    Color.FromArgb(158, 75, 26),   // Accent
                    Color.FromArgb(250, 240, 229), // AccentSoft
                    Color.FromArgb(72, 49, 35),    // PrimaryFill
                    Color.FromArgb(255, 255, 255), // PrimaryText #FFFFFF
                    Color.FromArgb(44, 111, 74),   // Success
                    Color.FromArgb(171, 53, 45),   // Danger
                    Color.FromArgb(26, 20, 15),    // ShadowInk
                    Color.FromArgb(255, 247, 228));// SunTint
            }
            if (mode == 2)
            {
                // 2 = 青瓷素纸 (Celadon Porcelain — luminous gallery celadon)
                return Build(2,
                    Color.FromArgb(242, 246, 243), // WindowBg    #F2F6F3 (lum ~244.5)
                    Color.FromArgb(231, 238, 233), // SidebarBg   #E7EEE9 (lum ~235.3)
                    Color.FromArgb(255, 255, 255), // Surface     #FFFFFF (lum 255.0)
                    Color.FromArgb(248, 251, 249), // SurfaceLift #F8FBF9
                    Color.FromArgb(226, 235, 229), // SurfaceWell #E2EBE5
                    Color.FromArgb(250, 252, 251), // StageCenter #FAFCFB (lum ~251.3)
                    Color.FromArgb(231, 240, 234), // StageEdge   #E7F0EA
                    Color.FromArgb(216, 226, 219), // Hairline    #D8E2DB
                    Color.FromArgb(25, 36, 30),    // Text        #19241E (lum ~32.0)
                    Color.FromArgb(90, 107, 98),   // SubText     #5A6B62
                    Color.FromArgb(91, 108, 99), // Muted
                    Color.FromArgb(26, 106, 84),   // Accent
                    Color.FromArgb(234, 245, 239), // AccentSoft
                    Color.FromArgb(28, 72, 62),    // PrimaryFill
                    Color.FromArgb(255, 255, 255), // PrimaryText #FFFFFF
                    Color.FromArgb(38, 111, 75),   // Success
                    Color.FromArgb(172, 54, 48),   // Danger
                    Color.FromArgb(20, 28, 24),    // ShadowInk
                    Color.FromArgb(246, 255, 249));// SunTint
            }
            // 0 = 晨光奶白 (Morning Porcelain, DEFAULT — crystalline gallery alabaster & pure white)
            return Build(0,
                Color.FromArgb(246, 245, 242),     // WindowBg    #F6F5F2 (lum ~245.0)
                Color.FromArgb(239, 236, 231),     // SidebarBg   #EFECE7 (lum ~236.3)
                Color.FromArgb(255, 255, 255),     // Surface     #FFFFFF (lum 255.0)
                Color.FromArgb(250, 250, 250),     // SurfaceLift #FAFAFA
                Color.FromArgb(234, 231, 225),     // SurfaceWell #EAE7E1
                Color.FromArgb(255, 253, 251),     // StageCenter #FFFDFB (lum ~253.4)
                Color.FromArgb(240, 237, 231),     // StageEdge   #F0EDE7
                Color.FromArgb(226, 223, 217),     // Hairline    #E2DFD9
                Color.FromArgb(26, 24, 22),        // Text        #1A1816 (lum ~24.4)
                Color.FromArgb(102, 97, 91),       // SubText     #66615B
                Color.FromArgb(113, 105, 97),     // Muted
                Color.FromArgb(175, 75, 22),      // Accent
                Color.FromArgb(255, 239, 223),     // AccentSoft
                Color.FromArgb(55, 45, 39),        // PrimaryFill
                Color.FromArgb(255, 255, 255),     // PrimaryText #FFFFFF
                Color.FromArgb(35, 112, 80),       // Success
                Color.FromArgb(179, 53, 46),       // Danger
                Color.FromArgb(24, 20, 16),        // ShadowInk
                Color.FromArgb(255, 250, 236));    // SunTint
        }
    }

    // 工作台和浮窗的细边随内容一起绘制，收起后不再更新独立的系统边框。
    internal abstract class FramedToolWindow : Form
    {
        internal event Action<Form> CaptureProtectionRequested;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Win32Ui.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32Ui.ApplyTactileWindowFrame(Handle);
            Win32Ui.SetWindowBorderColor(Handle, Color.Empty);
            RequestCaptureProtection();
        }

        protected override void SetVisibleCore(bool value)
        {
            // 复用窗口时在首帧之前同步。新建或重建的句柄由 OnHandleCreated 处理。
            if (value && !Visible && IsHandleCreated) RequestCaptureProtection();
            base.SetVisibleCore(value);
        }

        internal void RefreshCaptureProtection()
        {
            if (Visible && IsHandleCreated && !IsDisposed && !Disposing) RequestCaptureProtection();
        }

        void RequestCaptureProtection()
        {
            if (CaptureProtectionRequested != null) CaptureProtectionRequested(this);
        }
    }

    // Single-source-of-truth Win32 window chrome, stealth capture, topmost & region helpers.
    internal static class Win32Ui
    {
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int CS_DROPSHADOW = 0x00020000;
        public const int WM_ACTIVATE = 0x0006;
        public const int WA_INACTIVE = 0;
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;
        public const int WM_DPICHANGED = 0x02E0;
        public const uint WDA_NONE = 0x00000000u;
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011u;

        const int GWL_EXSTYLE = -20;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY = 19;
        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        const int DWMWA_BORDER_COLOR = 34;
        const int DWMWA_COLOR_NONE = -2;
        const int DWMWCP_ROUND = 2;
        const uint SWP_NOSIZE = 0x0001u;
        const uint SWP_NOMOVE = 0x0002u;
        const uint SWP_NOACTIVATE = 0x0010u;
        const uint SWP_SHOWWINDOW = 0x0040u;

        [StructLayout(LayoutKind.Sequential)]
        struct MARGINS
        {
            public int leftWidth;
            public int rightWidth;
            public int topHeight;
            public int bottomHeight;
        }

        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        static readonly PropertyInfo DoubleBufferedProp = typeof(Control).GetProperty(
            "DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("dwmapi.dll")]
        static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS pMarInset);

        [DllImport("user32.dll")]
        static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);

        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hwnd);

        [DllImport("user32.dll", EntryPoint = "IsWindowEnabled")]
        static extern bool NativeIsWindowEnabled(IntPtr hwnd);

        [DllImport("user32.dll", EntryPoint = "ReleaseCapture")]
        static extern bool NativeReleaseCapture();

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        static extern int GetWindowLong32(IntPtr hwnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        static extern int SetWindowLong32(IntPtr hwnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int nIndex, IntPtr dwNewLong);

        static IntPtr GetWindowLongPtrSafe(IntPtr hwnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, nIndex) : new IntPtr(GetWindowLong32(hwnd, nIndex));
        }

        static IntPtr SetWindowLongPtrSafe(IntPtr hwnd, int nIndex, IntPtr newLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hwnd, nIndex, newLong) : new IntPtr(SetWindowLong32(hwnd, nIndex, newLong.ToInt32()));
        }

        // Activates native Windows 11 anti-aliased rounded corners + real soft DWM drop shadow
        // on borderless (FormBorderStyle.None) windows without jagged SetWindowRgn clipping.
        // Pair with ClassStyle |= Win32Ui.CS_DROPSHADOW in CreateParams for Win10 shadow fallback.
        public static void ApplyTactileWindowFrame(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int useDark = 0;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, 4);
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY, ref useDark, 4);

                int pref = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, 4);

                MARGINS margins = new MARGINS();
                margins.leftWidth = 0;
                margins.rightWidth = 0;
                margins.topHeight = 0;
                margins.bottomHeight = 1;
                DwmExtendFrameIntoClientArea(hwnd, ref margins);
            }
            catch { }
        }

        // 已自行绘制细边的窗口传 Color.Empty，保留系统圆角和阴影。
        public static void SetWindowBorderColor(IntPtr hwnd, Color borderColor)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int colorRef = borderColor.IsEmpty ? DWMWA_COLOR_NONE :
                    borderColor.R | (borderColor.G << 8) | (borderColor.B << 16);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref colorRef, 4);
            }
            catch { }
        }

        public static bool ApplyStealthAffinity(IntPtr hwnd, bool stealth)
        {
            if (hwnd == IntPtr.Zero) return false;
            try { return SetWindowDisplayAffinity(hwnd, stealth ? WDA_EXCLUDEFROMCAPTURE : WDA_NONE); }
            catch { return false; }
        }

        public static bool SetTopMostNoActivate(IntPtr hwnd, int x, int y, int w, int h)
        {
            if (hwnd == IntPtr.Zero) return false;
            try { return SetWindowPos(hwnd, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE | SWP_SHOWWINDOW); }
            catch { return false; }
        }

        public static bool RaiseTopMostNoActivate(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            try { return SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE); }
            catch { return false; }
        }

        public static bool EnsureLayeredExStyle(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                long ex = GetWindowLongPtrSafe(hwnd, GWL_EXSTYLE).ToInt64();
                if ((ex & WS_EX_LAYERED) == 0)
                    SetWindowLongPtrSafe(hwnd, GWL_EXSTYLE, new IntPtr(ex | WS_EX_LAYERED));
                return true;
            }
            catch { return false; }
        }

        public static IntPtr GetForegroundWindowHandle()
        {
            try { return GetForegroundWindow(); }
            catch { return IntPtr.Zero; }
        }

        public static bool TrySetForegroundWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            try { return SetForegroundWindow(hwnd); }
            catch { return false; }
        }

        public static bool IsWindowEnabled(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            try { return NativeIsWindowEnabled(hwnd); }
            catch { return false; }
        }

        public static bool HasNoActivateExStyle(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                long ex = GetWindowLongPtrSafe(hwnd, GWL_EXSTYLE).ToInt64();
                return (ex & WS_EX_NOACTIVATE) != 0;
            }
            catch { return false; }
        }

        public static void TryReleaseCapture()
        {
            try { NativeReleaseCapture(); }
            catch { }
        }

        public static void EnableDoubleBuffer(Control control)
        {
            if (control != null && DoubleBufferedProp != null)
                DoubleBufferedProp.SetValue(control, true, null);
        }
    }

    // 偏好页远高于可见窗口。仅为本次重绘区域分配双缓冲，仍用完整页面的坐标绘制。
    internal sealed class ViewportCanvas : Panel
    {
        internal ViewportCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle clip = Rectangle.Intersect(ClientRectangle, e.ClipRectangle);
            if (clip.Width <= 0 || clip.Height <= 0) return;
            BufferedGraphics buffer;
            try { buffer = BufferedGraphicsManager.Current.Allocate(e.Graphics, clip); }
            catch (OutOfMemoryException) { base.OnPaint(e); return; }
            using (buffer)
            {
                // BufferedGraphics 会复用其他窗口留下的大画布，明确限制本次滚动更新的范围。
                buffer.Graphics.SetClip(clip);
                using (PaintEventArgs visible = new PaintEventArgs(buffer.Graphics, clip)) base.OnPaint(visible);
                buffer.Render(e.Graphics);
            }
        }
    }

    // Persistent 32bpp premultiplied ARGB DIB section for flicker-free UpdateLayeredWindow presentation.
    // Reallocates ONLY when (width, height) changes — zero per-frame GetHbitmap/CreateCompatibleDC churn.
    internal sealed class LayeredDibSurface : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize;
            public int biWidth;
            public int biHeight;
            public short biPlanes;
            public short biBitCount;
            public int biCompression;
            public int biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public int biClrUsed;
            public int biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        const uint ULW_ALPHA = 2u;

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr sec, int off);

        [DllImport("gdi32.dll")]
        static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

        [DllImport("gdi32.dll")]
        static extern bool DeleteObject(IntPtr obj);

        [DllImport("gdi32.dll")]
        static extern bool DeleteDC(IntPtr dc);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize,
            IntPtr hdcSrc, ref Point pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

        IntPtr memDc;
        IntPtr dib;
        IntPtr prevObj;
        IntPtr dibBits;
        Bitmap wrapBmp;
        Graphics wrapGfx;
        int width;
        int height;

        public int Width { get { return width; } }
        public int Height { get { return height; } }
        public IntPtr MemoryDc { get { return memDc; } }
        public IntPtr Bits { get { return dibBits; } }
        public Bitmap Bitmap { get { return wrapBmp; } }
        public Graphics Graphics { get { return wrapGfx; } }
        public bool IsReady { get { return memDc != IntPtr.Zero && dibBits != IntPtr.Zero && wrapGfx != null && width > 0 && height > 0; } }

        // Returns true if a new backing surface was allocated (size changed or first init).
        public bool EnsureSize(int w, int h)
        {
            if (w <= 0 || h <= 0) return false;
            if (IsReady && width == w && height == h) return false;

            ReleaseAll(true);

            IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return false;

            BITMAPINFOHEADER bmi = new BITMAPINFOHEADER();
            bmi.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bmi.biWidth = w;
            bmi.biHeight = -h; // top-down DIB
            bmi.biPlanes = 1;
            bmi.biBitCount = 32;
            bmi.biCompression = 0;
            bmi.biSizeImage = 0;
            bmi.biXPelsPerMeter = 0;
            bmi.biYPelsPerMeter = 0;
            bmi.biClrUsed = 0;
            bmi.biClrImportant = 0;

            IntPtr bits;
            IntPtr hbm = CreateDIBSection(dc, ref bmi, 0u, out bits, IntPtr.Zero, 0);
            if (hbm == IntPtr.Zero || bits == IntPtr.Zero)
            {
                if (hbm != IntPtr.Zero) DeleteObject(hbm);
                DeleteDC(dc);
                return false;
            }

            IntPtr old = SelectObject(dc, hbm);
            memDc = dc;
            dib = hbm;
            prevObj = old;
            dibBits = bits;
            width = w;
            height = h;
            wrapBmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
            wrapGfx = Graphics.FromImage(wrapBmp);
            return true;
        }

        public void ClearTransparent()
        {
            if (wrapGfx == null) return;
            wrapGfx.CompositingMode = CompositingMode.SourceCopy;
            wrapGfx.Clear(Color.Transparent);
            wrapGfx.CompositingMode = CompositingMode.SourceOver;
        }

        public bool Present(IntPtr hwnd, int screenX, int screenY, byte masterAlpha = 255)
        {
            return PresentArea(hwnd, screenX, screenY, new Rectangle(0, 0, width, height), masterAlpha);
        }

        // 保留稳定外框，避免随每一帧的耳朵和脚步反复改变窗口尺寸。小画布直接整张提交。
        internal Rectangle FollowRegion(Rectangle ink)
        {
            if (width >= 300 && height >= 300 && !ink.IsEmpty)
            {
                int margin = width / 7;
                Rectangle region = Rectangle.FromLTRB(margin, height / 5, width - margin, height - height / 10);
                if (region.Contains(ink)) return region;
            }
            return new Rectangle(0, 0, width, height);
        }

        internal bool PresentFollow(IntPtr hwnd, int screenX, int screenY, Rectangle ink)
        {
            Rectangle region = FollowRegion(ink);
            if (PresentArea(hwnd, screenX, screenY, region, 255)) return true;
            return region.X > 0 && Present(hwnd, screenX, screenY);
        }

        bool PresentArea(IntPtr hwnd, int screenX, int screenY, Rectangle region, byte masterAlpha)
        {
            if (hwnd == IntPtr.Zero || !IsReady) return false;
            wrapGfx.Flush();
            Point dstPt = new Point(screenX + region.X, screenY + region.Y);
            Size sz = region.Size;
            Point srcPt = region.Location;
            BLENDFUNCTION bf = new BLENDFUNCTION();
            bf.BlendOp = 0;
            bf.BlendFlags = 0;
            bf.SourceConstantAlpha = masterAlpha;
            bf.AlphaFormat = 1;
            return UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dstPt, ref sz, memDc, ref srcPt, 0u, ref bf, ULW_ALPHA);
        }

        void ReleaseAll(bool disposing)
        {
            if (disposing)
            {
                if (wrapGfx != null) { wrapGfx.Dispose(); wrapGfx = null; }
                if (wrapBmp != null) { wrapBmp.Dispose(); wrapBmp = null; }
            }
            if (memDc != IntPtr.Zero)
            {
                if (prevObj != IntPtr.Zero) SelectObject(memDc, prevObj);
                if (dib != IntPtr.Zero) DeleteObject(dib);
                DeleteDC(memDc);
            }
            memDc = dib = prevObj = dibBits = IntPtr.Zero;
            width = height = 0;
        }

        // 暂时看不到画布时释放位图和设备上下文。下一次 EnsureSize 可以直接复用此对象。
        public void Release() { ReleaseAll(true); }

        public void Dispose()
        {
            ReleaseAll(true);
            GC.SuppressFinalize(this);
        }

        ~LayeredDibSurface()
        {
            ReleaseAll(false);
        }
    }

    // Thread-safe shared Font cache for crisp Chinese UI rendering without per-paint allocations.
    // IMPORTANT: Never dispose Font instances returned by UiFonts!
    internal static partial class UiFonts
    {

        struct FontKey : IEquatable<FontKey>
        {
            public readonly string Family;
            public readonly int SizeTenths;
            public readonly FontStyle Style;
            public readonly GraphicsUnit Unit;

            public FontKey(string family, int sizeTenths, FontStyle style, GraphicsUnit unit)
            {
                Family = family;
                SizeTenths = sizeTenths;
                Style = style;
                Unit = unit;
            }

            public bool Equals(FontKey other)
            {
                return SizeTenths == other.SizeTenths
                    && Style == other.Style
                    && Unit == other.Unit
                    && string.Equals(Family, other.Family, StringComparison.OrdinalIgnoreCase);
            }

            public override bool Equals(object obj)
            {
                return obj is FontKey && Equals((FontKey)obj);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = StringComparer.OrdinalIgnoreCase.GetHashCode(Family);
                    h = (h * 397) ^ SizeTenths;
                    h = (h * 397) ^ (int)Style;
                    h = (h * 397) ^ (int)Unit;
                    return h;
                }
            }
        }

        static readonly object Sync = new object();
        static readonly Dictionary<FontKey, Font> Cache = new Dictionary<FontKey, Font>();

        public static Font Get(string family, float sizePt, FontStyle style = FontStyle.Regular)
        {
            return Get(family, sizePt, style, GraphicsUnit.Point);
        }

        public static Font Get(float sizePt, FontStyle style = FontStyle.Regular)
        {
            return Get(DefaultFamily, sizePt, style, GraphicsUnit.Point);
        }

        public static Font GetPx(float sizePx, FontStyle style = FontStyle.Regular)
        {
            return Get(DefaultFamily, sizePx, style, GraphicsUnit.Pixel);
        }

        public static Font GetPx(string family, float sizePx, FontStyle style = FontStyle.Regular)
        {
            return Get(family, sizePx, style, GraphicsUnit.Pixel);
        }

        public static Font Get(string family, float size, FontStyle style, GraphicsUnit unit)
        {
            string fam = string.IsNullOrEmpty(family) ? DefaultFamily : family;
            float clamped = Math.Max(4.0f, Math.Min(160.0f, size));
            int tenths = (int)Math.Round(clamped * 10.0f);
            FontKey key = new FontKey(fam, tenths, style, unit);
            lock (Sync)
            {
                Font f;
                if (Cache.TryGetValue(key, out f)) return f;
                f = new Font(fam, tenths * 0.1f, style, unit);
                Cache[key] = f;
                return f;
            }
        }
    }

    // Daylight porcelain-paper & stationery painting primitives (Apple / MUJI crystalline craft).
    internal static class UiPaint
    {
        static readonly Color WarmShadowInk = Color.FromArgb(24, 20, 16);
        static readonly Color RecessedShadowInk = Color.FromArgb(20, 18, 16);
        static readonly StringFormat SfCenterNoWrap = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        public static GraphicsPath MakeRoundRect(RectangleF r, float radius)
        {
            float rad = Math.Max(1.5f, Math.Min(radius, Math.Min(r.Width, r.Height) * 0.5f));
            float d = rad * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Shift(Color c, int delta)
        {
            int r = Math.Max(0, Math.Min(255, c.R + delta));
            int g = Math.Max(0, Math.Min(255, c.G + delta));
            int b = Math.Max(0, Math.Min(255, c.B + delta));
            return Color.FromArgb(c.A, r, g, b);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            float k = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * k),
                (int)Math.Round(a.R + (b.R - a.R) * k),
                (int)Math.Round(a.G + (b.G - a.G) * k),
                (int)Math.Round(a.B + (b.B - a.B) * k));
        }

        static double Luminance(Color c)
        {
            return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
        }

        static int Chroma(Color c)
        {
            return Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));
        }

        // Genuine Apple multi-stage grounded ambient shadow in neutral warm-charcoal RGB(24,20,16):
        // whisper ambient feather (y+8), soft mid halo (y+4), crisp grounded contact edge (y+1).
        static void FillElevatedPaperShadow(Graphics g, RectangleF rf, float radius, Color ink, int outerAlpha, int midAlpha, int contactAlpha)
        {
            RectangleF shOuter = new RectangleF(rf.X - 2.0f, rf.Y + 8.0f, rf.Width + 4.0f, rf.Height);
            using (GraphicsPath sp1 = MakeRoundRect(shOuter, radius + 2.0f))
            using (SolidBrush sb1 = new SolidBrush(Color.FromArgb(outerAlpha, ink)))
                g.FillPath(sb1, sp1);

            RectangleF shMid = new RectangleF(rf.X - 0.9f, rf.Y + 4.0f, rf.Width + 1.8f, rf.Height);
            using (GraphicsPath sp2 = MakeRoundRect(shMid, radius + 0.9f))
            using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(midAlpha, ink)))
                g.FillPath(sb2, sp2);

            RectangleF shContact = new RectangleF(rf.X, rf.Y + 1.0f, rf.Width, rf.Height);
            using (GraphicsPath sp3 = MakeRoundRect(shContact, radius))
            using (SolidBrush sb3 = new SolidBrush(Color.FromArgb(contactAlpha, ink)))
                g.FillPath(sb3, sp3);
        }

        // 2-stage tactile keycap contact shadow (soft ambient lift + crisp grounded bottom contact).
        static void FillKeycapShadow(Graphics g, RectangleF rf, float radius, Color ink, float ambientDy, float contactDy, int ambientAlpha, int contactAlpha)
        {
            RectangleF shAmb = new RectangleF(rf.X - 0.6f, rf.Y + ambientDy, rf.Width + 1.2f, rf.Height);
            using (GraphicsPath sp1 = MakeRoundRect(shAmb, radius + 0.5f))
            using (SolidBrush sb1 = new SolidBrush(Color.FromArgb(ambientAlpha, ink)))
                g.FillPath(sb1, sp1);

            RectangleF shCon = new RectangleF(rf.X, rf.Y + contactDy, rf.Width, rf.Height);
            using (GraphicsPath sp2 = MakeRoundRect(shCon, radius))
            using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(contactAlpha, ink)))
                g.FillPath(sb2, sp2);
        }

        static void DrawTopPaperSheen(Graphics g, RectangleF rf, float radius, int alpha)
        {
            float inset = Math.Min(radius * 0.78f, rf.Width * 0.35f);
            float x0 = rf.Left + inset;
            float x1 = rf.Right - inset;
            if (x1 > x0)
            {
                using (Pen hi = new Pen(Color.FromArgb(alpha, 255, 255, 255), 1.0f))
                    g.DrawLine(hi, x0, rf.Top + 1.0f, x1, rf.Top + 1.0f);
            }
        }

        static void DrawBottomContactBevel(Graphics g, RectangleF rf, float radius, Color ink, int alpha)
        {
            float inset = Math.Min(radius * 0.72f, rf.Width * 0.35f);
            float x0 = rf.Left + inset;
            float x1 = rf.Right - inset;
            if (x1 > x0)
            {
                using (Pen bevel = new Pen(Color.FromArgb(alpha, ink), 1.0f))
                    g.DrawLine(bevel, x0, rf.Bottom + 0.35f, x1, rf.Bottom + 0.35f);
            }
        }

        static void DrawTopCurvedSpecularRim(Graphics g, RectangleF rf, float radius, int topAlpha)
        {
            if (rf.Width < 12f || rf.Height < 12f || topAlpha <= 0) return;
            RectangleF inner = new RectangleF(rf.X + 0.9f, rf.Y + 0.9f, rf.Width - 1.8f, rf.Height - 1.8f);
            float inRad = Math.Max(1.0f, radius - 0.8f);
            RectangleF gradR = new RectangleF(inner.X, inner.Y - 0.5f, inner.Width, inner.Height + 1.0f);
            using (GraphicsPath igp = MakeRoundRect(inner, inRad))
            using (LinearGradientBrush lgb = new LinearGradientBrush(gradR, Color.FromArgb(topAlpha, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Positions = new float[] { 0.0f, 0.28f, 1.0f };
                cb.Colors = new Color[]
                {
                    Color.FromArgb(topAlpha, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255)
                };
                lgb.InterpolationColors = cb;
                lgb.WrapMode = WrapMode.TileFlipXY;
                using (Pen rimPen = new Pen(lgb, 1.0f))
                    g.DrawPath(rimPen, igp);
            }
        }

        // Tactile physical crystalline porcelain card surface:
        // pure luminous #FFFFFF fill, genuine Apple multi-stage grounded shadow (y+1 / y+4 / y+8 in RGB(24,20,16)),
        // crisp 1px inner top specular white highlight (rgba(255,255,255,0.92)), and razor-crisp 1px hairline border.
        public static void FillSoftSurface(
            Graphics g, Rectangle bounds, float radius,
            Color fill, Color hairline, Color accent,
            bool isActive, bool isHover)
        {
            if (bounds.Width < 4 || bounds.Height < 4) return;
            RectangleF rf = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1.0f, bounds.Height - 1.0f);

            FillElevatedPaperShadow(
                g, rf, radius, WarmShadowInk,
                isHover ? 6 : (isActive ? 5 : 3),
                isHover ? 10 : (isActive ? 9 : 6),
                isHover ? 17 : (isActive ? 15 : 10));

            bool pureWhiteSheet = (fill.R >= 250 && fill.G >= 250 && fill.B >= 250);
            using (GraphicsPath gp = MakeRoundRect(rf, radius))
            {
                if (pureWhiteSheet)
                {
                    using (SolidBrush sb = new SolidBrush(fill))
                        g.FillPath(sb, gp);
                }
                else
                {
                    Color topFill = (isHover && !isActive) ? Shift(fill, 2) : fill;
                    Color botFill = Shift(topFill, -3);
                    RectangleF gradR = new RectangleF(rf.X, rf.Y - 0.5f, rf.Width, rf.Height + 1.0f);
                    using (LinearGradientBrush lgb = new LinearGradientBrush(gradR, topFill, botFill, LinearGradientMode.Vertical))
                    {
                        lgb.WrapMode = WrapMode.TileFlipXY;
                        g.FillPath(lgb, gp);
                    }
                }

                DrawTopCurvedSpecularRim(g, rf, radius, pureWhiteSheet ? 235 : 175);
                DrawTopPaperSheen(g, rf, radius, pureWhiteSheet ? 235 : 185);

                if (isActive)
                {
                    using (Pen ap = new Pen(Color.FromArgb(215, accent), 1.35f))
                        g.DrawPath(ap, gp);
                }
                else if (hairline.A > 0)
                {
                    bool neutralBorder = Chroma(hairline) <= 18;
                    Color edgeColor = neutralBorder
                        ? Color.FromArgb(isHover ? 30 : 21, WarmShadowInk)
                        : Color.FromArgb(isHover ? 235 : 195, hairline);
                    using (Pen bp = new Pen(edgeColor, 1.0f))
                        g.DrawPath(bp, gp);
                }
            }
        }

        public static void FillSoftSurface(
            Graphics g, Rectangle bounds, float radius,
            Color fill, Color hairline, Color accent,
            bool isActive, bool isHover, bool isDark)
        {
            FillSoftSurface(g, bounds, radius, fill, hairline, accent, isActive, isHover);
        }

        public static void DrawInsetDivider(Graphics g, int left, int right, int y, Color hairline)
        {
            if (right <= left) return;
            using (Pen p = new Pen(Color.FromArgb(185, hairline), 1.0f))
                g.DrawLine(p, left, y, right, y);
        }

        public static void DrawInsetDivider(Graphics g, int left, int right, int y, Color hairline, bool isDark)
        {
            DrawInsetDivider(g, left, right, y, hairline);
        }

        // Tactile sculpted ceramic keycap button:
        // - Secondary: luminous #FFFFFF -> #F9F8F6 vertical porcelain sheen, razor-crisp 1px border (rgba(24,20,16,0.11)),
        //   grounded 1px bottom contact bevel (rgba(24,20,16,0.15)) + soft y+2.5 drop shadow, crisp top white highlight;
        //   brightens to #FFFFFF with lifted shadow on hover; shifts +1px down & flattens shadow when pressed.
        // - Primary: rich satin obsidian (#262321 -> #161413) with crisp rgba(255,255,255,0.16) top specular rim
        //   and grounded soft shadow (y+2, alpha 28).
        public static void FillTactileButton(
            Graphics g, Rectangle bounds, float radius,
            Color baseFill, Color borderCol, bool isPrimary, bool isHover, bool isPressed)
        {
            if (bounds.Width < 4 || bounds.Height < 4) return;
            RectangleF rf = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1.0f, bounds.Height - 1.0f);
            if (isPressed) rf.Y += 1.0f;

            double lum = Luminance(baseFill);
            Color topFill;
            Color botFill;

            if (isPrimary)
            {
                bool deepInk = (lum < 90.0);
                if (isPressed)
                {
                    topFill = Shift(baseFill, deepInk ? -4 : -6);
                    botFill = Shift(baseFill, deepInk ? -12 : -16);
                }
                else if (isHover)
                {
                    topFill = Shift(baseFill, deepInk ? 15 : 16);
                    botFill = Shift(baseFill, deepInk ? -2 : -5);
                }
                else
                {
                    topFill = Shift(baseFill, deepInk ? 8 : 10);
                    botFill = Shift(baseFill, deepInk ? -8 : -10);
                }

                if (isPressed)
                {
                    using (GraphicsPath sp = MakeRoundRect(new RectangleF(rf.X, rf.Y + 0.5f, rf.Width, rf.Height), radius))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, WarmShadowInk)))
                        g.FillPath(sb, sp);
                }
                else
                {
                    FillKeycapShadow(
                        g, rf, radius, WarmShadowInk,
                        isHover ? 4.4f : 3.8f,
                        isHover ? 2.2f : 2.0f,
                        isHover ? 16 : 13,
                        isHover ? 32 : 28);
                }
            }
            else
            {
                bool ceramicWhite = (lum >= 242.0 && Chroma(baseFill) <= 12);
                if (ceramicWhite)
                {
                    Color porcelainTop = Color.FromArgb(baseFill.A, 255, 255, 255);
                    Color porcelainBot = Color.FromArgb(baseFill.A, 249, 248, 246);

                    if (isPressed)
                    {
                        topFill = Color.FromArgb(baseFill.A, 245, 244, 241);
                        botFill = Color.FromArgb(baseFill.A, 239, 236, 231);
                    }
                    else if (isHover)
                    {
                        topFill = porcelainTop;
                        botFill = Color.FromArgb(baseFill.A, 253, 252, 251);
                    }
                    else
                    {
                        topFill = porcelainTop;
                        botFill = porcelainBot;
                    }
                }
                else
                {
                    if (isPressed)
                    {
                        topFill = Shift(baseFill, -6);
                        botFill = Shift(baseFill, -11);
                    }
                    else if (isHover)
                    {
                        topFill = Shift(baseFill, 6);
                        botFill = Shift(baseFill, -3);
                    }
                    else
                    {
                        topFill = Shift(baseFill, 3);
                        botFill = Shift(baseFill, -5);
                    }
                }

                if (isPressed)
                {
                    using (GraphicsPath sp = MakeRoundRect(new RectangleF(rf.X, rf.Y + 0.5f, rf.Width, rf.Height), radius))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(9, WarmShadowInk)))
                        g.FillPath(sb, sp);
                }
                else
                {
                    FillKeycapShadow(
                        g, rf, radius, WarmShadowInk,
                        isHover ? 3.0f : 2.5f,
                        isHover ? 1.4f : 1.2f,
                        isHover ? 13 : 10,
                        isHover ? 18 : 15);
                }
            }

            RectangleF gradR = new RectangleF(rf.X, rf.Y - 0.5f, rf.Width, rf.Height + 1.0f);
            using (GraphicsPath gp = MakeRoundRect(rf, radius))
            {
                using (LinearGradientBrush lgb = new LinearGradientBrush(gradR, topFill, botFill, LinearGradientMode.Vertical))
                {
                    lgb.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(lgb, gp);
                }

                if (isPrimary)
                {
                    int rimA = isPressed ? 20 : (lum < 90.0 ? 42 : 70);
                    DrawTopCurvedSpecularRim(g, rf, radius, rimA);
                    DrawTopPaperSheen(g, rf, radius, rimA + 8);
                    using (Pen edgePen = new Pen(Color.FromArgb(56, 0, 0, 0), 0.95f))
                        g.DrawPath(edgePen, gp);
                }
                else
                {
                    DrawTopCurvedSpecularRim(g, rf, radius, isPressed ? 90 : 215);
                    DrawTopPaperSheen(g, rf, radius, isPressed ? 110 : 240);

                    if (borderCol.A > 0)
                    {
                        bool neutralBorder = Chroma(borderCol) <= 18;
                        Color edgeCol = neutralBorder
                            ? Color.FromArgb(isHover ? 36 : 28, WarmShadowInk)
                            : Color.FromArgb(isHover ? 235 : 205, borderCol);
                        using (Pen pen = new Pen(edgeCol, 1.0f))
                            g.DrawPath(pen, gp);
                    }
                    if (!isPressed)
                        DrawBottomContactBevel(g, rf, radius, WarmShadowInk, isHover ? 44 : 38);
                }
            }
        }

        public static void FillTactileButton(
            Graphics g, Rectangle bounds, float radius,
            Color baseFill, Color borderCol, bool isPrimary, bool isHover, bool isPressed, bool isDark)
        {
            FillTactileButton(g, bounds, radius, baseFill, borderCol, isPrimary, isHover, isPressed);
        }

        public static void FillTactileCard(
            Graphics g, Rectangle bounds, float radius,
            Color baseFill, Color borderCol, bool isActive, bool isHover, bool isDark)
        {
            FillSoftSurface(g, bounds, radius, baseFill, borderCol, borderCol, isActive, isHover);
        }

        static void FillRecessedInnerShadow(Graphics g, GraphicsPath clipPath, RectangleF rf, float radius)
        {
            GraphicsState saved = g.Save();
            g.SetClip(clipPath, CombineMode.Intersect);

            float shadowH = Math.Max(2.5f, Math.Min(4.0f, rf.Height * 0.12f));
            RectangleF topBand = new RectangleF(rf.X, rf.Y, rf.Width, shadowH);
            using (LinearGradientBrush shBrush = new LinearGradientBrush(
                new RectangleF(topBand.X, topBand.Y - 0.5f, topBand.Width, topBand.Height + 1.0f),
                Color.FromArgb(13, RecessedShadowInk),
                Color.FromArgb(0, RecessedShadowInk),
                LinearGradientMode.Vertical))
            {
                shBrush.WrapMode = WrapMode.TileFlipXY;
                g.FillRectangle(shBrush, topBand);
            }

            float inset = Math.Min(radius * 0.65f, rf.Width * 0.35f);
            float x0 = rf.Left + inset;
            float x1 = rf.Right - inset;
            if (x1 > x0)
            {
                using (Pen topRule = new Pen(Color.FromArgb(13, RecessedShadowInk), 1.0f))
                    g.DrawLine(topRule, x0, rf.Top + 0.8f, x1, rf.Top + 0.8f);
            }

            g.Restore(saved);
        }

        // Crisp porcelain input well (Apple / Linear craft):
        // pure crisp bgFill (#FFFFFF via ApplyPalette), subtle 1px inner top recessed shadow (rgba(20,18,16,0.05)),
        // razor-crisp 1px border (rgba(24,20,16,0.13)), and real 3px soft translucent focus halo when focused.
        public static void FillTactileInputWell(
            Graphics g, Rectangle bounds, float radius,
            Color bgFill, Color borderCol, Color focusAccent, bool isFocused, bool isHover)
        {
            if (bounds.Width < 4 || bounds.Height < 4) return;
            float inset = (bounds.Width >= 18 && bounds.Height >= 18) ? 2.2f : ((bounds.Width >= 14 && bounds.Height >= 14) ? 1.5f : 0.6f);
            RectangleF rf = new RectangleF(bounds.X + inset, bounds.Y + inset, bounds.Width - inset * 2.0f, bounds.Height - inset * 2.0f);
            float adjRad = Math.Max(1.5f, radius - (inset > 1.0f ? 0.6f : 0f));

            using (GraphicsPath gp = MakeRoundRect(rf, adjRad))
            {
                if (isFocused)
                {
                    // Draw 5.2px centered stroke before filling interior so a true ~2.6-3.0px soft
                    // translucent Apple/Linear outer focus ring radiates cleanly around the border.
                    using (Pen halo = new Pen(Color.FromArgb(52, focusAccent), 5.2f))
                    {
                        halo.LineJoin = LineJoin.Round;
                        g.DrawPath(halo, gp);
                    }
                }

                using (SolidBrush sb = new SolidBrush(bgFill))
                    g.FillPath(sb, gp);

                FillRecessedInnerShadow(g, gp, rf, adjRad);

                if (isFocused)
                {
                    using (Pen pen = new Pen(Color.FromArgb(232, focusAccent), 1.25f))
                        g.DrawPath(pen, gp);
                }
                else
                {
                    bool neutralBorder = Chroma(borderCol) <= 18;
                    Color edgeCol = neutralBorder
                        ? Color.FromArgb(isHover ? 54 : 33, WarmShadowInk)
                        : Color.FromArgb(isHover ? 225 : 185, borderCol);
                    using (Pen pen = new Pen(edgeCol, 1.0f))
                        g.DrawPath(pen, gp);
                }
            }
        }

        public static void FillTactileInputWell(
            Graphics g, Rectangle bounds, float radius,
            Color bgFill, Color borderCol, Color focusAccent, bool isFocused, bool isHover, bool isDark)
        {
            FillTactileInputWell(g, bounds, radius, bgFill, borderCol, focusAccent, isFocused, isHover);
        }

        // Crisp anti-aliased vector checkmark (single source of truth for TactilePopupMenu & RoundDropdown).
        public static void DrawVectorCheckmark(Graphics g, float cx, float cy, float size, Color color, float strokeWidth)
        {
            float s = Math.Max(3.5f, size);
            using (Pen pen = new Pen(color, Math.Max(1.4f, strokeWidth)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - s * 0.92f, cy + s * 0.04f),
                    new PointF(cx - s * 0.22f, cy + s * 0.72f),
                    new PointF(cx + s * 0.96f, cy - s * 0.68f)
                });
            }
        }

        // Crisp anti-aliased right-pointing submenu chevron ›.
        public static void DrawVectorChevronRight(Graphics g, float cx, float cy, float size, Color color, float strokeWidth)
        {
            float s = Math.Max(3.0f, size);
            using (Pen pen = new Pen(color, Math.Max(1.3f, strokeWidth)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - s * 0.36f, cy - s * 0.78f),
                    new PointF(cx + s * 0.42f, cy),
                    new PointF(cx - s * 0.36f, cy + s * 0.78f)
                });
            }
        }

        // Crisp anti-aliased downward picker chevron ⌄.
        public static void DrawVectorChevronDown(Graphics g, float cx, float cy, float size, Color color, float strokeWidth)
        {
            float s = Math.Max(3.0f, size);
            using (Pen pen = new Pen(color, Math.Max(1.3f, strokeWidth)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - s * 0.82f, cy - s * 0.36f),
                    new PointF(cx, cy + s * 0.44f),
                    new PointF(cx + s * 0.82f, cy - s * 0.36f)
                });
            }
        }

        // Subtle porcelain edge feather masks for scrollable menus and dropdown lists.
        public static void DrawPorcelainEdgeFeathers(Graphics g, Rectangle bounds, Color surfaceColor, float featherH, bool showTop, bool showBottom)
        {
            if (bounds.Width < 8 || bounds.Height < 16 || featherH < 2f) return;
            Color opaque = Color.FromArgb(245, surfaceColor);
            Color clear = Color.FromArgb(0, surfaceColor);
            float fh = Math.Min(featherH, bounds.Height * 0.25f);
            if (showTop)
            {
                RectangleF tr = new RectangleF(bounds.Left, bounds.Top, bounds.Width, fh);
                using (LinearGradientBrush br = new LinearGradientBrush(
                    new RectangleF(tr.X, tr.Y - 0.5f, tr.Width, tr.Height + 1.0f),
                    opaque, clear, LinearGradientMode.Vertical))
                {
                    br.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(br, tr);
                }
            }
            if (showBottom)
            {
                RectangleF brRect = new RectangleF(bounds.Left, bounds.Bottom - fh, bounds.Width, fh);
                using (LinearGradientBrush br = new LinearGradientBrush(
                    new RectangleF(brRect.X, brRect.Y - 0.5f, brRect.Width, brRect.Height + 1.0f),
                    clear, opaque, LinearGradientMode.Vertical))
                {
                    br.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(br, brRect);
                }
            }
        }

        // Artisanal sunlit Japanese wooden desk alcove:
        // warm morning plaster wall tint fading gently downward, crisp subtle morning windowpane
        // light rays, refined warm pale-oak desk ledge along bottom ~22% with rim highlight &
        // gentle ambient reflection, plus soft resting contact shadow.
        public static void FillSunlitDeskStage(Graphics g, Rectangle bounds, WarmPalette pal)
        {
            FillSunlitDeskStage(g, bounds, pal, 14f);
        }

        public static void FillSunlitDeskStage(Graphics g, Rectangle bounds, WarmPalette pal, float radius)
        {
            if (bounds.Width < 8 || bounds.Height < 8) return;
            WarmPalette p = pal ?? WarmPalette.Default;
            RectangleF rf = new RectangleF(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1.0f, bounds.Height - 1.0f);
            bool rounded = radius > 0.5f;

            if (rounded)
                FillElevatedPaperShadow(g, rf, radius, p.ShadowInk, 7, 11, 15);

            GraphicsPath clipPath = rounded ? MakeRoundRect(rf, radius) : null;
            try
            {
                GraphicsState saved = g.Save();
                if (clipPath != null) g.SetClip(clipPath, CombineMode.Intersect);
                else g.SetClip(rf, CombineMode.Intersect);

                float deskY = rf.Top + rf.Height * 0.78f;

                // 1. Warm morning plaster wall tint fading gently downward toward the desk ledge
                RectangleF wallRect = new RectangleF(rf.X, rf.Y - 0.5f, rf.Width, Math.Max(4f, deskY - rf.Y + 6f));
                Color wallBot = Blend(p.StageCenter, p.StageEdge, 0.88f);
                using (LinearGradientBrush wallBg = new LinearGradientBrush(wallRect, p.StageCenter, wallBot, LinearGradientMode.Vertical))
                {
                    wallBg.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(wallBg, rf);
                }

                // 2. Soft airy morning daylight bloom from upper-left window
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(
                        rf.Left - rf.Width * 0.22f,
                        rf.Top - rf.Height * 0.24f,
                        rf.Width * 1.08f,
                        rf.Height * 0.96f);
                    using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                    {
                        pgb.CenterPoint = new PointF(rf.Left + rf.Width * 0.20f, rf.Top + rf.Height * 0.14f);
                        pgb.CenterColor = Color.FromArgb(165, 255, 254, 250);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 254, 250) };
                        g.FillPath(pgb, glowPath);
                    }
                }

                // 3. Crisp subtle morning windowpane light rays (two panes separated by a soft mullion)
                PointF[] paneBeamA =
                {
                    new PointF(rf.Left - rf.Width * 0.02f, rf.Top + rf.Height * 0.16f),
                    new PointF(rf.Left + rf.Width * 0.25f, rf.Top - rf.Height * 0.02f),
                    new PointF(rf.Left + rf.Width * 0.66f, deskY + rf.Height * 0.14f),
                    new PointF(rf.Left + rf.Width * 0.30f, deskY + rf.Height * 0.14f)
                };
                using (LinearGradientBrush b1 = new LinearGradientBrush(
                    new PointF(rf.Left + rf.Width * 0.06f, rf.Top),
                    new PointF(rf.Left + rf.Width * 0.56f, rf.Bottom),
                    Color.FromArgb(92, 255, 254, 246),
                    Color.FromArgb(0, 255, 254, 246)))
                    g.FillPolygon(b1, paneBeamA);

                PointF[] paneBeamB =
                {
                    new PointF(rf.Left + rf.Width * 0.30f, rf.Top - rf.Height * 0.02f),
                    new PointF(rf.Left + rf.Width * 0.48f, rf.Top - rf.Height * 0.02f),
                    new PointF(rf.Left + rf.Width * 0.90f, deskY + rf.Height * 0.10f),
                    new PointF(rf.Left + rf.Width * 0.71f, deskY + rf.Height * 0.14f)
                };
                using (LinearGradientBrush b2 = new LinearGradientBrush(
                    new PointF(rf.Left + rf.Width * 0.34f, rf.Top),
                    new PointF(rf.Left + rf.Width * 0.84f, rf.Bottom),
                    Color.FromArgb(72, p.SunTint),
                    Color.FromArgb(0, p.SunTint)))
                    g.FillPolygon(b2, paneBeamB);

                // 4. Soft wall-to-desk ambient occlusion strip just above the oak ledge
                float aoH = Math.Max(6f, Math.Min(14f, rf.Height * 0.055f));
                RectangleF aoRect = new RectangleF(rf.Left, deskY - aoH, rf.Width, aoH + 0.5f);
                using (LinearGradientBrush aoBrush = new LinearGradientBrush(
                    new RectangleF(aoRect.X, aoRect.Y - 0.5f, aoRect.Width, aoRect.Height + 1.0f),
                    Color.FromArgb(0, p.ShadowInk),
                    Color.FromArgb(14, p.ShadowInk),
                    LinearGradientMode.Vertical))
                {
                    aoBrush.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(aoBrush, aoRect);
                }

                // 5. Refined warm pale-oak desk ledge along the bottom ~22%
                float deskH = Math.Max(6f, rf.Bottom - deskY);
                float lipH = Math.Max(2.5f, Math.Min(5.0f, deskH * 0.12f));
                RectangleF oakTopR = new RectangleF(rf.Left - 1f, deskY, rf.Width + 2f, Math.Max(4f, deskH - lipH + 1f));

                Color oakLight = (p.Mode == 2)
                    ? Blend(p.StageEdge, Color.FromArgb(236, 240, 232), 0.55f)
                    : Blend(p.StageEdge, Color.FromArgb(244, 231, 211), 0.70f);
                Color oakMid = (p.Mode == 2)
                    ? Blend(p.SurfaceWell, Color.FromArgb(224, 231, 224), 0.55f)
                    : Blend(p.StageEdge, Color.FromArgb(232, 214, 188), 0.75f);
                Color oakLip = (p.Mode == 2)
                    ? Blend(p.SurfaceWell, Color.FromArgb(210, 220, 212), 0.60f)
                    : Blend(p.SurfaceWell, Color.FromArgb(218, 196, 166), 0.72f);

                using (LinearGradientBrush oakBrush = new LinearGradientBrush(
                    new RectangleF(oakTopR.X, oakTopR.Y - 0.5f, oakTopR.Width, oakTopR.Height + 1.0f),
                    oakLight, oakMid, LinearGradientMode.Vertical))
                {
                    oakBrush.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(oakBrush, oakTopR);
                }

                // Subtle horizontal pale-oak woodgrain fibers
                using (Pen grainPen = new Pen(Color.FromArgb(13, p.ShadowInk), 0.85f))
                {
                    float g1 = deskY + (deskH - lipH) * 0.28f;
                    float g2 = deskY + (deskH - lipH) * 0.58f;
                    float g3 = deskY + (deskH - lipH) * 0.84f;
                    g.DrawLine(grainPen, rf.Left + rf.Width * 0.04f, g1, rf.Left + rf.Width * 0.62f, g1);
                    g.DrawLine(grainPen, rf.Left + rf.Width * 0.26f, g2, rf.Left + rf.Width * 0.94f, g2);
                    g.DrawLine(grainPen, rf.Left + rf.Width * 0.08f, g3, rf.Left + rf.Width * 0.74f, g3);
                }

                // Gentle sunlit reflection pool on the pale-oak tabletop
                RectangleF reflR = new RectangleF(
                    rf.Left + rf.Width * 0.16f,
                    deskY + (deskH - lipH) * 0.08f,
                    rf.Width * 0.66f,
                    Math.Max(6f, (deskH - lipH) * 0.82f));
                using (GraphicsPath reflPath = new GraphicsPath())
                {
                    reflPath.AddEllipse(reflR);
                    using (PathGradientBrush reflBrush = new PathGradientBrush(reflPath))
                    {
                        reflBrush.CenterPoint = new PointF(rf.Left + rf.Width * 0.45f, deskY + (deskH - lipH) * 0.38f);
                        reflBrush.CenterColor = Color.FromArgb(62, 255, 252, 244);
                        reflBrush.SurroundColors = new Color[] { Color.FromArgb(0, 255, 252, 244) };
                        g.FillPath(reflBrush, reflPath);
                    }
                }

                // Chamfered front oak edge lip at the very bottom
                float lipY = rf.Bottom - lipH;
                RectangleF lipR = new RectangleF(rf.Left - 1f, lipY, rf.Width + 2f, lipH + 2f);
                using (SolidBrush lipBr = new SolidBrush(oakLip))
                    g.FillRectangle(lipBr, lipR);
                using (Pen lipHi = new Pen(Color.FromArgb(120, 255, 253, 248), 0.9f))
                    g.DrawLine(lipHi, rf.Left, lipY, rf.Right, lipY);

                // Delicate back-edge rim highlight where plaster wall meets oak tabletop
                using (Pen backSeam = new Pen(Color.FromArgb(64, p.ShadowInk), 0.9f))
                    g.DrawLine(backSeam, rf.Left, deskY - 0.5f, rf.Right, deskY - 0.5f);
                using (Pen rimLight = new Pen(Color.FromArgb(215, 255, 253, 248), 1.25f))
                    g.DrawLine(rimLight, rf.Left, deskY + 0.7f, rf.Right, deskY + 0.7f);

                // 6. Soft diffused resting contact aura + core shadow on the desk under the pet
                float matW = rf.Width * 0.46f;
                float matH = Math.Max(9f, deskH * 0.34f);
                float matCy = deskY + (deskH - lipH) * 0.48f;
                RectangleF matR = new RectangleF(rf.Left + (rf.Width - matW) * 0.5f, matCy - matH * 0.5f, matW, matH);
                using (GraphicsPath matPath = new GraphicsPath())
                {
                    matPath.AddEllipse(matR);
                    using (PathGradientBrush matBrush = new PathGradientBrush(matPath))
                    {
                        matBrush.CenterColor = Color.FromArgb(28, p.ShadowInk);
                        matBrush.SurroundColors = new Color[] { Color.FromArgb(0, p.ShadowInk) };
                        g.FillPath(matBrush, matPath);
                    }
                }

                float coreW = matW * 0.54f;
                float coreH = Math.Max(5f, matH * 0.54f);
                RectangleF coreR = new RectangleF(rf.Left + (rf.Width - coreW) * 0.5f, matCy - coreH * 0.5f, coreW, coreH);
                using (GraphicsPath corePath = new GraphicsPath())
                {
                    corePath.AddEllipse(coreR);
                    using (PathGradientBrush coreBrush = new PathGradientBrush(corePath))
                    {
                        coreBrush.CenterColor = Color.FromArgb(22, p.ShadowInk);
                        coreBrush.SurroundColors = new Color[] { Color.FromArgb(0, p.ShadowInk) };
                        g.FillPath(coreBrush, corePath);
                    }
                }

                g.Restore(saved);

                if (clipPath != null)
                {
                    DrawTopCurvedSpecularRim(g, rf, radius, 175);
                    DrawTopPaperSheen(g, rf, radius, 195);
                    using (Pen bp = new Pen(Color.FromArgb(165, p.Hairline), 1.0f))
                        g.DrawPath(bp, clipPath);
                }
            }
            finally
            {
                if (clipPath != null) clipPath.Dispose();
            }
        }

        // Precision daylight ceramic keycap badge.
        public static void DrawKeycap(Graphics g, Rectangle r, string text, Font font, WarmPalette pal, bool highlighted)
        {
            if (r.Width < 4 || r.Height < 4) return;
            float rad = Math.Max(4f, Math.Min(6f, r.Height * 0.25f));
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
            Color fillTop = highlighted ? Shift(pal.AccentSoft, 3) : pal.Surface;
            Color fillBot = highlighted ? Shift(pal.AccentSoft, -5) : Color.FromArgb(pal.Surface.A, 248, 247, 244);

            FillKeycapShadow(g, rf, rad, pal.ShadowInk, 2.2f, 1.2f, 9, 15);

            RectangleF gradR = new RectangleF(rf.X, rf.Y - 0.5f, rf.Width, rf.Height + 1.0f);
            using (GraphicsPath gp = MakeRoundRect(rf, rad))
            {
                using (LinearGradientBrush br = new LinearGradientBrush(gradR, fillTop, fillBot, LinearGradientMode.Vertical))
                {
                    br.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(br, gp);
                }
                DrawTopPaperSheen(g, rf, rad, highlighted ? 165 : 235);
                Color bdr = highlighted ? Color.FromArgb(215, pal.Accent) : Color.FromArgb(30, WarmShadowInk);
                using (Pen p = new Pen(bdr, 0.95f))
                    g.DrawPath(p, gp);
                if (!highlighted)
                    DrawBottomContactBevel(g, rf, rad, WarmShadowInk, 34);
            }
            using (SolidBrush tb = new SolidBrush(highlighted ? pal.Accent : pal.SubText))
                g.DrawString(text, font, tb, r, SfCenterNoWrap);
        }

        // Carved recessed stoneware segmented track with elevated crisp #FFFFFF ceramic pill thumb.
        public static Rectangle[] DrawSegmentedTrack(
            Graphics g, Rectangle trackBounds, float radius,
            string[] labels, int selectedIdx, int hoveredIdx,
            Font font, Font boldFont, WarmPalette pal, StringFormat sfCenter)
        {
            int count = labels.Length;
            Rectangle[] segs = new Rectangle[count];
            if (count == 0 || trackBounds.Width < 10 || trackBounds.Height < 8) return segs;

            RectangleF trf = new RectangleF(trackBounds.X + 0.5f, trackBounds.Y + 0.5f, trackBounds.Width - 1.0f, trackBounds.Height - 1.0f);
            RectangleF tGradR = new RectangleF(trf.X, trf.Y - 0.5f, trf.Width, trf.Height + 1.0f);
            using (GraphicsPath tp = MakeRoundRect(trf, radius))
            {
                using (LinearGradientBrush tb = new LinearGradientBrush(tGradR, Shift(pal.SurfaceWell, -4), pal.SurfaceWell, LinearGradientMode.Vertical))
                {
                    tb.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(tb, tp);
                }
                FillRecessedInnerShadow(g, tp, trf, radius);
                using (Pen tpen = new Pen(Color.FromArgb(22, WarmShadowInk), 0.95f))
                    g.DrawPath(tpen, tp);
            }

            int inset = Math.Max(3, trackBounds.Height / 10);
            int innerW = trackBounds.Width - inset * 2;
            int innerH = trackBounds.Height - inset * 2;
            float segW = (float)innerW / count;
            float thumbRad = Math.Max(4f, radius - inset * 0.7f);

            for (int i = 0; i < count; i++)
            {
                int x0 = trackBounds.Left + inset + (int)Math.Round(i * segW);
                int x1 = trackBounds.Left + inset + (int)Math.Round((i + 1) * segW);
                Rectangle sr = new Rectangle(x0, trackBounds.Top + inset, Math.Max(4, x1 - x0), Math.Max(4, innerH));
                segs[i] = sr;

                bool sel = (i == selectedIdx);
                bool hov = (i == hoveredIdx) && !sel;

                if (sel)
                {
                    RectangleF srf = new RectangleF(sr.X, sr.Y, sr.Width, sr.Height);
                    FillKeycapShadow(g, srf, thumbRad, pal.ShadowInk, 2.4f, 1.2f, 11, 20);
                    Color thumbTop = pal.Surface;
                    Color thumbBot = Color.FromArgb(pal.Surface.A, 249, 248, 246);
                    RectangleF sGradR = new RectangleF(srf.X, srf.Y - 0.5f, srf.Width, srf.Height + 1.0f);
                    using (GraphicsPath sp = MakeRoundRect(srf, thumbRad))
                    {
                        using (LinearGradientBrush br = new LinearGradientBrush(sGradR, thumbTop, thumbBot, LinearGradientMode.Vertical))
                        {
                            br.WrapMode = WrapMode.TileFlipXY;
                            g.FillPath(br, sp);
                        }
                        DrawTopPaperSheen(g, srf, thumbRad, 235);
                        using (Pen p = new Pen(Color.FromArgb(26, WarmShadowInk), 0.9f))
                            g.DrawPath(p, sp);
                    }
                }
                else if (hov)
                {
                    using (GraphicsPath sp = MakeRoundRect(sr, thumbRad))
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(115, pal.Surface)))
                        g.FillPath(br, sp);
                }

                Color fg = (sel || hov) ? pal.Text : pal.SubText;
                using (SolidBrush fgb = new SolidBrush(fg))
                    g.DrawString(labels[i], sel ? boldFont : font, fgb, sr, sfCenter);
            }

            return segs;
        }

        // Tactile rounded pill scrollbar renderer paired with TactileScrollState.
        public static void DrawTactileScrollBar(
            Graphics g, Rectangle trackRect, RectangleF thumbRect,
            WarmPalette pal, float scale, bool isHovered, bool isDragging, float hoverBlend)
        {
            if (g == null || thumbRect.IsEmpty || thumbRect.Width < 1.5f || thumbRect.Height < 4f) return;
            WarmPalette p = pal ?? WarmPalette.Default;
            float hb = Math.Max(0f, Math.Min(1f, isDragging ? 1f : hoverBlend));
            float sc = Math.Max(0.5f, scale);

            // Subtle recessed track groove fades in on hover/drag; stays airy & invisible at rest.
            if (hb > 0.03f && trackRect.Width >= 4 && trackRect.Height >= 12)
            {
                float grooveW = Math.Min(trackRect.Width, Math.Max(thumbRect.Width + 2f * sc, 7f * sc));
                float grooveX = thumbRect.X + (thumbRect.Width - grooveW) * 0.5f;
                float padY = Math.Max(2f, 2f * sc);
                RectangleF grooveR = new RectangleF(grooveX, trackRect.Top + padY, grooveW, Math.Max(6f, trackRect.Height - padY * 2f));
                using (GraphicsPath gp = MakeRoundRect(grooveR, grooveW * 0.5f))
                using (SolidBrush gb = new SolidBrush(Color.FromArgb((int)Math.Round(hb * 32f), p.ShadowInk)))
                    g.FillPath(gb, gp);
            }

            Color restCol = Color.FromArgb(110, Blend(p.Muted, p.SubText, 0.45f));
            Color hoverCol = Color.FromArgb(178, p.SubText);
            Color dragCol = Color.FromArgb(222, p.Text);
            Color thumbCol = isDragging ? dragCol : Blend(restCol, hoverCol, hb);

            float rad = thumbRect.Width * 0.5f;
            using (GraphicsPath tp = MakeRoundRect(thumbRect, rad))
            {
                using (SolidBrush tb = new SolidBrush(thumbCol))
                    g.FillPath(tb, tp);
                if (isHovered || isDragging)
                {
                    using (Pen rim = new Pen(Color.FromArgb(isDragging ? 75 : 55, 255, 255, 255), 0.75f))
                        g.DrawPath(rim, tp);
                }
            }
        }
    }

    // Reusable butter-smooth animated pixel scroll & draggable pill scrollbar controller.
    internal sealed class TactileScrollState
    {
        float offset;
        float targetOffset;
        int viewportHeight;
        int contentHeight;
        bool isDragging;
        bool isHovered;
        float hoverBlend;
        float dragGrabOffsetY;
        float lastScale = 1.0f;
        Rectangle trackRect;
        RectangleF thumbRect;

        public float WheelStepPx = 72f;
        int rowStep;
        double settleDelay;
        public bool IsRowAligned { get { return rowStep > 0 && OffsetPx % rowStep == 0; } }

        // 固定行高的列表按整行停靠。触控板保留连续位移，松手后才对齐。
        public void SetRowMetrics(int viewportH, int contentH, Rectangle track, int pitch)
        {
            pitch = Math.Max(1, pitch);
            if (rowStep != 0 && rowStep != pitch)
            {
                offset = targetOffset = (float)Math.Round(targetOffset / rowStep) * pitch;
                settleDelay = 0;
            }
            rowStep = pitch;
            SetMetrics(viewportH, contentH, track);
        }

        void SettleRow()
        {
            settleDelay = 0;
            if (rowStep > 0)
                targetOffset = Clamp((float)Math.Round(targetOffset / rowStep, MidpointRounding.AwayFromZero) * rowStep, 0, MaxOffset);
        }


        public float Offset { get { return offset; } }
        public float TargetOffset { get { return targetOffset; } }
        public int OffsetPx { get { return (int)Math.Round(offset); } }
        public int ViewportHeight { get { return viewportHeight; } }
        public int ContentHeight { get { return contentHeight; } }
        public float MaxOffset { get { return Math.Max(0f, (float)(contentHeight - viewportHeight)); } }
        public bool CanScroll { get { return contentHeight > viewportHeight + 1; } }
        public bool IsDragging { get { return isDragging; } }
        public bool IsHovered { get { return isHovered; } }
        public Rectangle TrackRect { get { return trackRect; } }
        public RectangleF ThumbRect { get { return thumbRect; } }
        public bool IsAnimating
        {
            get
            {
                if (settleDelay > 0 || Math.Abs(targetOffset - offset) > 0.25f) return true;
                float wantHover = (isHovered || isDragging) ? 1f : 0f;
                return Math.Abs(wantHover - hoverBlend) > 0.015f;
            }
        }

        static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public void SetMetrics(int viewportH, int contentH)
        {
            viewportHeight = Math.Max(0, viewportH);
            contentHeight = Math.Max(0, contentH);
            float max = MaxOffset;
            offset = Clamp(offset, 0f, max);
            targetOffset = Clamp(targetOffset, 0f, max);
            if (!CanScroll)
            {
                isDragging = false;
                isHovered = false;
            }
            UpdateThumbRect();
        }

        public void SetMetrics(int viewportH, int contentH, Rectangle barTrackRect)
        {
            trackRect = barTrackRect;
            SetMetrics(viewportH, contentH);
        }

        public void SetOffsetImmediate(float newOffset)
        {
            float clamped = Clamp(newOffset, 0f, MaxOffset);
            offset = clamped;
            targetOffset = clamped;
            UpdateThumbRect();
        }

        public void ScrollTo(float newTargetOffset, bool animate)
        {
            float clamped = Clamp(newTargetOffset, 0f, MaxOffset);
            targetOffset = clamped;
            if (!animate) offset = clamped;
            UpdateThumbRect();
        }

        public void ScrollToBottom(bool animate)
        {
            ScrollTo(MaxOffset, animate);
        }

        public bool IsNearBottom(float tolerancePx)
        {
            return !CanScroll || (MaxOffset - targetOffset) <= Math.Max(0f, tolerancePx);
        }

        public void Reset()
        {
            offset = 0f;
            targetOffset = 0f;
            settleDelay = 0;
            isDragging = false;
            isHovered = false;
            hoverBlend = 0f;
            UpdateThumbRect();
        }

        public bool OnWheel(int delta)
        {
            bool moved = OnWheel(delta, rowStep > 0 ? rowStep : WheelStepPx);
            if (moved && rowStep > 0) settleDelay = (targetOffset % rowStep == 0) ? 0 : 0.12;
            return moved;
        }

        public bool OnWheel(int delta, float stepPx)
        {
            if (!CanScroll || delta == 0) return false;
            float step = stepPx > 1f ? stepPx : WheelStepPx;
            float notches = delta / 120.0f;
            float next = Clamp(targetOffset - notches * step, 0f, MaxOffset);
            if (Math.Abs(next - targetOffset) < 0.05f) return false;
            targetOffset = next;
            return true;
        }

        public bool StepSmooth(double dt)
        {
            double clampedDt = Math.Max(0.001, Math.Min(0.1, dt));
            if (!isDragging && settleDelay > 0)
            {
                settleDelay -= clampedDt;
                if (settleDelay <= 0) SettleRow();
            }
            bool changed = false;

            if (isDragging)
            {
                if (Math.Abs(targetOffset - offset) > 0.01f)
                {
                    offset = targetOffset;
                    changed = true;
                }
            }
            else
            {
                float diff = targetOffset - offset;
                if (Math.Abs(diff) > 0.35f)
                {
                    float alpha = (float)(1.0 - Math.Exp(-18.0 * clampedDt));
                    offset = Clamp(offset + diff * alpha, 0f, MaxOffset);
                    changed = true;
                }
                else if (Math.Abs(diff) > 0.001f)
                {
                    offset = targetOffset;
                    changed = true;
                }
            }

            float wantHover = (isHovered || isDragging) ? 1f : 0f;
            float hDiff = wantHover - hoverBlend;
            if (Math.Abs(hDiff) > 0.015f)
            {
                float hAlpha = (float)(1.0 - Math.Exp(-16.0 * clampedDt));
                hoverBlend = Clamp(hoverBlend + hDiff * hAlpha, 0f, 1f);
                changed = true;
            }
            else if (hoverBlend != wantHover)
            {
                hoverBlend = wantHover;
                changed = true;
            }

            if (changed) UpdateThumbRect();
            return changed;
        }

        Rectangle GetHitTrackRect()
        {
            if (trackRect.IsEmpty) return Rectangle.Empty;
            int minW = Math.Max(14, (int)Math.Round(14f * lastScale));
            int w = Math.Max(trackRect.Width, minW);
            int x = trackRect.Right - w;
            return new Rectangle(x, trackRect.Top, w, trackRect.Height);
        }

        public bool HitTestTrack(Point pt)
        {
            return CanScroll && !trackRect.IsEmpty && GetHitTrackRect().Contains(pt);
        }

        public bool HitTestThumb(Point pt)
        {
            if (!CanScroll || thumbRect.IsEmpty) return false;
            Rectangle hitTrack = GetHitTrackRect();
            RectangleF hitThumb = new RectangleF(hitTrack.Left, thumbRect.Top - 2f, hitTrack.Width, thumbRect.Height + 4f);
            return hitThumb.Contains(pt);
        }

        public bool OnMouseDown(Point pt)
        {
            return OnMouseDown(pt, MouseButtons.Left);
        }

        public bool OnMouseDown(Point pt, MouseButtons button)
        {
            if (button != MouseButtons.Left || !CanScroll || trackRect.IsEmpty) return false;
            UpdateThumbRect();

            if (HitTestThumb(pt))
            {
                isDragging = true;
                isHovered = true;
                hoverBlend = 1f;
                dragGrabOffsetY = pt.Y - thumbRect.Top;
                UpdateThumbRect();
                return true;
            }

            if (HitTestTrack(pt))
            {
                float padY = Math.Max(3f, 3f * lastScale);
                float usableH = Math.Max(8f, trackRect.Height - padY * 2f);
                float travel = Math.Max(1f, usableH - thumbRect.Height);
                float frac = Clamp((pt.Y - (trackRect.Top + padY) - thumbRect.Height * 0.5f) / travel, 0f, 1f);
                SetOffsetImmediate(frac * MaxOffset);
                isDragging = true;
                isHovered = true;
                hoverBlend = 1f;
                dragGrabOffsetY = pt.Y - thumbRect.Top;
                UpdateThumbRect();
                return true;
            }

            return false;
        }

        public bool OnMouseMove(Point pt)
        {
            if (isDragging)
            {
                if (!CanScroll || trackRect.IsEmpty)
                {
                    isDragging = false;
                    return false;
                }
                float padY = Math.Max(3f, 3f * lastScale);
                float usableH = Math.Max(8f, trackRect.Height - padY * 2f);
                float travel = Math.Max(0f, usableH - thumbRect.Height);
                float frac = travel > 0.5f
                    ? Clamp(((pt.Y - dragGrabOffsetY) - (trackRect.Top + padY)) / travel, 0f, 1f)
                    : 0f;
                float newOff = frac * MaxOffset;
                offset = newOff;
                targetOffset = newOff;
                UpdateThumbRect();
                return true;
            }

            bool nowHover = HitTestTrack(pt);
            if (nowHover != isHovered)
            {
                isHovered = nowHover;
                UpdateThumbRect();
                return true;
            }
            return false;
        }

        public bool OnMouseUp()
        {
            if (!isDragging) return false;
            isDragging = false;
            SettleRow();
            UpdateThumbRect();
            return true;
        }

        public bool OnMouseUp(Point pt)
        {
            bool wasDragging = isDragging;
            isDragging = false;
            if (wasDragging) SettleRow();
            bool nowHover = HitTestTrack(pt);
            bool hoverChanged = (nowHover != isHovered);
            isHovered = nowHover;
            UpdateThumbRect();
            return wasDragging || hoverChanged;
        }

        public bool OnMouseLeave()
        {
            if (isDragging) return false;
            if (!isHovered) return false;
            isHovered = false;
            UpdateThumbRect();
            return true;
        }

        public void Paint(Graphics g, Rectangle barTrackRect, WarmPalette pal, float scale)
        {
            trackRect = barTrackRect;
            lastScale = Math.Max(0.5f, scale);
            UpdateThumbRect();
            if (!CanScroll || thumbRect.IsEmpty) return;
            UiPaint.DrawTactileScrollBar(g, trackRect, thumbRect, pal, lastScale, isHovered, isDragging, hoverBlend);
        }

        void UpdateThumbRect()
        {
            if (!CanScroll || trackRect.Width <= 0 || trackRect.Height <= 8)
            {
                thumbRect = RectangleF.Empty;
                return;
            }

            float sc = lastScale;
            float padY = Math.Max(3f, 3f * sc);
            float usableH = Math.Max(8f, trackRect.Height - padY * 2f);
            float minThumbH = Math.Min(usableH, Math.Max(28f, 30f * sc));
            float ratio = (float)viewportHeight / Math.Max(1, contentHeight);
            float thumbH = Math.Max(minThumbH, Math.Min(usableH, usableH * ratio));
            float travel = Math.Max(0f, usableH - thumbH);
            float max = MaxOffset;
            float frac = max > 0.001f ? Clamp(offset / max, 0f, 1f) : 0f;
            float thumbY = trackRect.Top + padY + travel * frac;

            float restW = Math.Max(4.5f, 5.0f * sc);
            float activeW = Math.Max(6.5f, 7.0f * sc);
            float hb = isDragging ? 1f : hoverBlend;
            float pillW = Math.Min(Math.Max(3f, trackRect.Width - 2f), restW + (activeW - restW) * hb);
            float marginR = Math.Max(1.5f, 2.0f * sc);
            float pillX = trackRect.Right - pillW - marginR;
            if (pillX < trackRect.Left)
                pillX = trackRect.Left + (trackRect.Width - pillW) * 0.5f;

            thumbRect = new RectangleF(pillX, thumbY, pillW, thumbH);
        }
    }

    // Restrained daylight stationery button supporting Primary, Secondary, SoftAccent, Tag & Ghost.
    internal sealed class PillButton : Control
    {
        public PillVariant Variant = PillVariant.Secondary;
        public float CornerRadius = 11f;
        public bool IsDark = false;

        public Color CardColor = WarmPalette.Default.Surface;
        public Color BorderColor = WarmPalette.Default.Hairline;
        public Color AccentColor = WarmPalette.Default.PrimaryFill;
        public Color AccentSoftColor = WarmPalette.Default.AccentSoft;
        public Color TextColor = WarmPalette.Default.Text;
        public Color AccentTextColor = WarmPalette.Default.PrimaryText;
        public Color SubTextColor = WarmPalette.Default.SubText;

        bool hovered;
        bool pressed;
        readonly StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        Keys pressedKey;

        public PillButton()
        {
            AccessibleRole = AccessibleRole.PushButton;
            TabStop = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void ApplyPalette(WarmPalette pal)
        {
            ApplyTheme(false, pal.Surface, pal.Hairline, pal.PrimaryFill, pal.AccentSoft, pal.Text, pal.PrimaryText, pal.SubText);
        }

        public void ApplyTheme(bool dark, Color card, Color border, Color primaryFill, Color accentSoft, Color text, Color primaryText, Color subText)
        {
            IsDark = false;
            CardColor = card;
            BorderColor = border;
            AccentColor = primaryFill;
            AccentSoftColor = accentSoft;
            TextColor = text;
            AccentTextColor = primaryText;
            SubTextColor = subText;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (pressed) { pressed = false; Invalidate(); } }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintSurface(e.Graphics);
            if (Focused && ShowFocusCues && Width > 12 && Height > 12)
            {
                using (GraphicsPath ring = UiPaint.MakeRoundRect(Rectangle.Inflate(ClientRectangle, -4, -4), Math.Max(3f, CornerRadius - 4)))
                using (Pen pen = new Pen(Variant == PillVariant.Primary ? AccentTextColor : TextColor, 1f))
                {
                    pen.DashStyle = DashStyle.Dot;
                    e.Graphics.DrawPath(pen, ring);
                }
            }
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Space || keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled || (e.KeyData != Keys.Space && e.KeyData != Keys.Enter)) return;
            pressedKey = e.KeyCode;
            e.Handled = pressed = true;
            Invalidate();
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (pressedKey == Keys.None || pressedKey != e.KeyCode) return;
            pressedKey = Keys.None;
            pressed = false;
            Invalidate();
            if (e.Handled || !Enabled || !Focused || e.Modifiers != Keys.None) return;
            e.Handled = true;
            OnClick(EventArgs.Empty);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e)
        {
            pressedKey = Keys.None;
            pressed = false;
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            MouseEventArgs mouse = e as MouseEventArgs;
            if (Enabled && (mouse == null || mouse.Button == MouseButtons.Left)) base.OnClick(e);
        }

        internal void PaintSurface(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            bool primary = (Variant == PillVariant.Primary);
            bool soft = (Variant == PillVariant.SoftAccent);
            bool tag = (Variant == PillVariant.Tag);
            bool ghost = (Variant == PillVariant.Ghost);

            float rad = (tag || ghost) ? Math.Min(Height * 0.48f, CornerRadius) : CornerRadius;

            if (ghost)
            {
                RectangleF ghostTextR = new RectangleF(4f, pressed ? 0.8f : 0f, Width - 8f, Height);
                if (hovered && Enabled)
                {
                    RectangleF gr = new RectangleF(0.6f, 0.6f, Width - 1.2f, Height - 1.2f);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(gr, rad))
                    {
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(pressed ? 28 : 16, TextColor)))
                            g.FillPath(br, gp);
                        using (Pen bp = new Pen(Color.FromArgb(95, BorderColor), 0.85f))
                            g.DrawPath(bp, gp);
                    }
                }
                using (SolidBrush br = new SolidBrush((!Enabled || !hovered) ? SubTextColor : TextColor))
                    g.DrawString(Text ?? "", Font, br, ghostTextR, sf);
                return;
            }

            if (tag)
            {
                Rectangle tagR = (Height >= 20 && Width >= 16) ? new Rectangle(1, 0, Width - 2, Height - 2) : ClientRectangle;
                RectangleF tagTextR = new RectangleF(tagR.X + 4f, tagR.Y + (pressed ? 0.9f : 0f), Math.Max(4f, tagR.Width - 8f), tagR.Height);
                Color tfill = (hovered && Enabled) ? UiPaint.Blend(CardColor, Color.White, 0.48f) : CardColor;
                if (pressed && Enabled) tfill = UiPaint.Shift(CardColor, -7);
                RectangleF trf = new RectangleF(tagR.X + 0.5f, tagR.Y + (pressed ? 1.2f : 0.5f), tagR.Width - 1f, tagR.Height - 1f);
                if (hovered && Enabled && !pressed)
                {
                    using (GraphicsPath sp = UiPaint.MakeRoundRect(new RectangleF(trf.X, trf.Y + 1.2f, trf.Width, trf.Height), rad))
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(14, 54, 38, 24)))
                        g.FillPath(sb, sp);
                }
                using (GraphicsPath gp = UiPaint.MakeRoundRect(trf, rad))
                {
                    using (SolidBrush br = new SolidBrush(tfill))
                        g.FillPath(br, gp);
                    using (Pen bp = new Pen(Color.FromArgb(hovered ? 175 : 120, BorderColor), 0.9f))
                        g.DrawPath(bp, gp);
                }
                using (SolidBrush br = new SolidBrush((hovered && Enabled) ? TextColor : SubTextColor))
                    g.DrawString(Text ?? "", Font, br, tagTextR, sf);
                return;
            }

            // Reserve 3-4px bottom margin inside control bounds so the ceramic keycap's grounded
            // contact bevel & soft hover drop shadow aren't clipped off by WinForms control boundaries.
            Rectangle btnRect = (Height >= 26 && Width >= 16)
                ? new Rectangle(1, 0, Width - 2, Height - 4)
                : ((Height >= 22 && Width >= 16) ? new Rectangle(1, 0, Width - 2, Height - 3) : ClientRectangle);
            RectangleF textR = new RectangleF(btnRect.X + 4f, btnRect.Y + (pressed && Enabled ? 1.0f : 0f), Math.Max(4f, btnRect.Width - 8f), btnRect.Height);

            Color fill = primary ? AccentColor : (soft ? AccentSoftColor : CardColor);
            Color border = primary ? Color.Transparent : (soft ? UiPaint.Blend(AccentSoftColor, BorderColor, 0.55f) : BorderColor);
            Color fg = primary ? AccentTextColor : TextColor;
            if (!Enabled) { fill = UiPaint.Shift(fill, 10); fg = SubTextColor; }

            UiPaint.FillTactileButton(g, btnRect, rad, fill, border, primary, hovered && Enabled, pressed && Enabled);

            using (SolidBrush br = new SolidBrush(fg))
                g.DrawString(Text ?? "", Font, br, textR, sf);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sf.Dispose();
            base.Dispose(disposing);
        }
    }

    // Interactive WinForms Segmented Pill Control.
    internal sealed class RoundSegmented : Control
    {
        string[] labels = new string[0];
        int selectedIndex = 0;
        int hoveredIndex = -1;
        WarmPalette pal = WarmPalette.CreateForMode(0);
        public float CornerRadius = 11f;
        public Font BoldFont;
        public event EventHandler SelectedIndexChanged;
        readonly StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        public string[] Labels
        {
            get { return labels; }
            set { labels = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (labels.Length == 0) return;
                int clamped = Math.Max(0, Math.Min(labels.Length - 1, value));
                if (clamped != selectedIndex)
                {
                    selectedIndex = clamped;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetSelectedSilent(int idx)
        {
            if (labels.Length == 0) return;
            selectedIndex = Math.Max(0, Math.Min(labels.Length - 1, idx));
            Invalidate();
        }

        public void ApplyPalette(WarmPalette palette)
        {
            pal = palette ?? WarmPalette.Default;
            Invalidate();
        }

        public RoundSegmented()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        int HitIndex(int x)
        {
            if (labels.Length == 0 || Width <= 0) return -1;
            int idx = (int)Math.Floor((double)x / Width * labels.Length);
            return Math.Max(0, Math.Min(labels.Length - 1, idx));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hi = HitIndex(e.X);
            if (hi != hoveredIndex) { hoveredIndex = hi; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoveredIndex != -1) { hoveredIndex = -1; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitIndex(e.X);
            if (idx >= 0) SelectedIndex = idx;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            UiPaint.DrawSegmentedTrack(g, ClientRectangle, CornerRadius, labels, selectedIndex, hoveredIndex, Font, BoldFont ?? Font, pal, sf);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sf.Dispose();
            base.Dispose(disposing);
        }
    }

    // Crisp porcelain rounded input box with pure white well, subtle top recess & Apple/Linear 3px focus halo.
    internal sealed class RoundInputBox : Control
    {
        // 搜索和待办输入时，方向键与回车先留给正在选字的输入法。
        sealed class CompositionBox : UiTextBox
        {
            public bool Composing;
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x010D) Composing = true;        // WM_IME_STARTCOMPOSITION
                else if (m.Msg == 0x010E || m.Msg == 0x0008 || m.Msg == 0x0002) Composing = false;
                base.WndProc(ref m);
            }
        }

        public readonly TextBox Inner = new CompositionBox();
        public bool IsComposing { get { return ((CompositionBox)Inner).Composing; } }
        public float CornerRadius = 11f;
        public int PadX = 12;
        public int PadY = 7;
        public bool IsDark = false;
        public bool Borderless;
        public Color FillColor = WarmPalette.Default.Surface;
        public Color BorderColor = WarmPalette.Default.Hairline;
        public Color AccentColor = WarmPalette.Default.Accent;
        public Color TextColor = WarmPalette.Default.Text;
        public Color PlaceholderColor = WarmPalette.Default.Muted;

        string placeholder = "";
        bool showingPlaceholder;
        bool isPassword;
        bool focused;
        bool hovered;
        bool internalChanging;

        public event EventHandler InputTextChanged;
        public event KeyEventHandler InputKeyDown;

        public string PlaceholderText
        {
            get { return placeholder; }
            set
            {
                placeholder = value ?? "";
                UpdateFocusHint();
                if (!focused && string.IsNullOrEmpty(RealText)) ShowPlaceholder();
            }
        }

        public bool Multiline
        {
            get { return Inner.Multiline; }
            set
            {
                Inner.Multiline = value;
                Inner.WordWrap = true;
                PositionInner();
            }
        }

        public bool UsePasswordChar
        {
            get { return isPassword; }
            set
            {
                isPassword = value;
                // 切换系统密码样式会在焦点回调中重建窗口并反复触发 LostFocus。
                if (!showingPlaceholder) Inner.PasswordChar = value ? '●' : '\0';
            }
        }

        public string RealText
        {
            get { return showingPlaceholder ? "" : (Inner.Text ?? ""); }
            set
            {
                internalChanging = true;
                string v = value ?? "";
                if (string.IsNullOrEmpty(v) && !focused && !string.IsNullOrEmpty(placeholder))
                {
                    showingPlaceholder = true;
                    Inner.PasswordChar = '\0';
                    Inner.ForeColor = PlaceholderColor;
                    Inner.Text = placeholder;
                }
                else
                {
                    showingPlaceholder = false;
                    Inner.PasswordChar = isPassword ? '●' : '\0';
                    Inner.ForeColor = TextColor;
                    Inner.Text = v;
                }
                internalChanging = false;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr showWhileFocused, string text);

        void UpdateFocusHint()
        {
            if (!Inner.IsHandleCreated || Inner.Multiline) return;
            // 单行框获得焦点后仍显示提示，不把提示写到输入内容里。
            SendMessage(Inner.Handle, 0x1501, new IntPtr(1), isPassword ? "" : placeholder);
        }

        public RoundInputBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.IBeam;

            Inner.BorderStyle = BorderStyle.None;
            Inner.BackColor = FillColor;
            Inner.ForeColor = TextColor;
            Inner.HandleCreated += delegate { UpdateFocusHint(); };
            Inner.GotFocus += delegate
            {
                focused = true;
                if (showingPlaceholder)
                {
                    internalChanging = true;
                    showingPlaceholder = false;
                    Inner.Text = "";
                    Inner.ForeColor = TextColor;
                    Inner.PasswordChar = isPassword ? '●' : '\0';
                    internalChanging = false;
                }
                Invalidate();
            };
            Inner.LostFocus += delegate
            {
                focused = false;
                if (string.IsNullOrEmpty(Inner.Text) && !string.IsNullOrEmpty(placeholder))
                    ShowPlaceholder();
                Invalidate();
            };
            Inner.TextChanged += delegate
            {
                if (!internalChanging && !showingPlaceholder && InputTextChanged != null)
                    InputTextChanged(this, EventArgs.Empty);
            };
            Inner.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (!IsComposing && InputKeyDown != null) InputKeyDown(this, ke);
            };
            Inner.MouseEnter += delegate { hovered = true; Invalidate(); };
            Inner.MouseLeave += delegate { hovered = false; Invalidate(); };
            Controls.Add(Inner);
        }

        void ShowPlaceholder()
        {
            internalChanging = true;
            showingPlaceholder = true;
            Inner.PasswordChar = '\0';
            Inner.ForeColor = PlaceholderColor;
            Inner.Text = placeholder;
            internalChanging = false;
        }

        public void FocusEnd()
        {
            if (showingPlaceholder) RealText = "";
            Inner.Focus();
            Inner.SelectionStart = Inner.Text.Length;
        }

        public void ApplyPalette(WarmPalette pal)
        {
            WarmPalette p = pal ?? WarmPalette.Default;
            ApplyTheme(false, p.Surface, p.Hairline, p.Accent, p.Text, p.Muted);
        }

        public void ApplyTheme(bool dark, Color fill, Color border, Color accent, Color text, Color placeholderCol)
        {
            IsDark = false;
            FillColor = fill;
            BorderColor = border;
            AccentColor = accent;
            TextColor = text;
            PlaceholderColor = placeholderCol;
            Inner.BackColor = fill;
            Inner.ForeColor = showingPlaceholder ? placeholderCol : text;
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Inner.Font = Font;
            PositionInner();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionInner();
        }

        void PositionInner()
        {
            int px = Math.Max(4, PadX);
            int py = Math.Max(4, PadY);
            if (Inner.Multiline)
            {
                Inner.SetBounds(px, py, Math.Max(10, Width - px * 2), Math.Max(10, Height - py * 2));
            }
            else
            {
                int prefH = Inner.PreferredHeight;
                int top = Math.Max(2, (Height - prefH) / 2);
                Inner.SetBounds(px, top, Math.Max(10, Width - px * 2), Math.Min(prefH, Math.Max(10, Height - 4)));
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Inner.Focus(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Borderless)
            {
                using (SolidBrush br = new SolidBrush(FillColor))
                    e.Graphics.FillRectangle(br, ClientRectangle);
                return;
            }
            UiPaint.FillTactileInputWell(e.Graphics, ClientRectangle, CornerRadius, FillColor, BorderColor, AccentColor, focused, hovered);
        }

        // Headless bitmap rendering helper matching the live porcelain well + inner text layout.
        internal void PaintPreview(Graphics g, bool simulateFocus)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            if (Borderless)
            {
                using (SolidBrush br = new SolidBrush(FillColor))
                    g.FillRectangle(br, 0, 0, Width, Height);
            }
            else
            {
                UiPaint.FillTactileInputWell(g, new Rectangle(0, 0, Width, Height), CornerRadius, FillColor, BorderColor, AccentColor, focused || simulateFocus, hovered);
            }

            string displayText = showingPlaceholder ? placeholder : (Inner.Text ?? "");
            if (isPassword && !showingPlaceholder && displayText.Length > 0)
                displayText = new string('\u2022', displayText.Length);

            Color fg = showingPlaceholder ? PlaceholderColor : TextColor;
            int px = Math.Max(4, PadX);
            int py = Math.Max(4, PadY);
            RectangleF textR = Inner.Multiline
                ? new RectangleF(px, py, Math.Max(10f, Width - px * 2), Math.Max(10f, Height - py * 2))
                : new RectangleF(px, 0f, Math.Max(10f, Width - px * 2), Height);

            using (StringFormat fmt = new StringFormat())
            using (SolidBrush br = new SolidBrush(fg))
            {
                fmt.Alignment = StringAlignment.Near;
                fmt.LineAlignment = Inner.Multiline ? StringAlignment.Near : StringAlignment.Center;
                fmt.Trimming = Inner.Multiline ? StringTrimming.EllipsisWord : StringTrimming.EllipsisCharacter;
                if (!Inner.Multiline) fmt.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(displayText, Font, br, textR, fmt);
            }
        }
    }

    // Crisp porcelain rounded dropdown (replaces glaring native ComboBox).
    internal sealed class RoundDropdown : Control
    {
        public readonly List<string> Items = new List<string>();
        public event EventHandler SelectedIndexChanged;

        public float CornerRadius = 11f;
        public bool IsDark = false;
        public Color FillColor = WarmPalette.Default.Surface;
        public Color HoverColor = WarmPalette.Default.SurfaceLift;
        public Color BorderColor = WarmPalette.Default.Hairline;
        public Color AccentColor = WarmPalette.Default.Accent;
        public Color TextColor = WarmPalette.Default.Text;
        public Color SubTextColor = WarmPalette.Default.SubText;

        static DropdownPopup activePopup;

        WarmPalette palette = WarmPalette.Default;
        int selectedIndex = 0;
        bool hovered;
        bool menuOpen;
        DropdownPopup openPopup;
        int lastDeactivateCloseTick;
        bool hasDeactivateClose;
        readonly StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        public static void CloseActive()
        {
            DropdownPopup cur = activePopup;
            if (cur == null) return;
            activePopup = null;
            if (!cur.IsDisposed)
            {
                try { cur.Close(); } catch { }
            }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (Items.Count == 0) { selectedIndex = -1; return; }
                int clamped = Math.Max(0, Math.Min(Items.Count - 1, value));
                if (clamped != selectedIndex)
                {
                    selectedIndex = clamped;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
                else
                {
                    Invalidate();
                }
            }
        }

        public void SetSelectedIndexSilent(int idx)
        {
            if (Items.Count == 0) selectedIndex = -1;
            else selectedIndex = Math.Max(0, Math.Min(Items.Count - 1, idx));
            Invalidate();
        }

        public RoundDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void ApplyPalette(WarmPalette pal)
        {
            WarmPalette p = pal ?? WarmPalette.Default;
            palette = p;
            ApplyTheme(false, p.Surface, p.SurfaceLift, p.Hairline, p.Accent, p.Text, p.SubText);
        }

        public void ApplyTheme(bool dark, Color fill, Color hover, Color border, Color accent, Color text, Color sub)
        {
            IsDark = false;
            FillColor = fill;
            HoverColor = hover;
            BorderColor = border;
            AccentColor = accent;
            TextColor = text;
            SubTextColor = sub;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Items.Count == 0) return;
            if (openPopup != null && !openPopup.IsDisposed)
            {
                try { openPopup.Close(); } catch { }
                openPopup = null;
                return;
            }
            if (hasDeactivateClose && unchecked((uint)(Environment.TickCount - lastDeactivateCloseTick)) < 200u)
                return;
            Capture = false;
            OpenPopup();
        }

        void OpenPopup()
        {
            TactilePopupMenu.CloseActive();
            CloseActive();
            if (openPopup != null && !openPopup.IsDisposed)
            {
                try { openPopup.Close(); } catch { }
                openPopup = null;
            }
            hasDeactivateClose = false;

            menuOpen = true;
            Invalidate();

            Point belowPt = PointToScreen(new Point(0, Height + 4));
            Rectangle wa = Screen.FromPoint(belowPt).WorkingArea;
            DropdownPopup pop = new DropdownPopup(this, wa);
            openPopup = pop;
            activePopup = pop;

            int x = belowPt.X;
            int y = belowPt.Y;
            if (y + pop.Height > wa.Bottom - 8)
                y = PointToScreen(new Point(0, -pop.Height - 4)).Y;
            if (y < wa.Top + 6) y = wa.Top + 6;
            if (x + pop.Width > wa.Right - 6) x = wa.Right - pop.Width - 6;
            if (x < wa.Left + 6) x = wa.Left + 6;

            pop.Location = new Point(x, y);
            pop.FormClosed += delegate
            {
                if (activePopup == pop) activePopup = null;
                if (openPopup == pop) openPopup = null;
                if (pop.ClosedByDeactivate)
                {
                    lastDeactivateCloseTick = Environment.TickCount;
                    hasDeactivateClose = true;
                }
                menuOpen = false;
                if (!IsDisposed) Invalidate();
            };

            Win32Ui.TryReleaseCapture();
            Form ownerForm = FindForm();
            bool canUseOwner = (ownerForm != null
                && !ownerForm.IsDisposed
                && ownerForm.Visible
                && ownerForm.IsHandleCreated
                && Win32Ui.IsWindowEnabled(ownerForm.Handle));
            if (canUseOwner)
            {
                pop.PresentedOwnerForm = ownerForm;
                pop.Show(ownerForm);
            }
            else
            {
                pop.PresentedOwnerForm = null;
                pop.Show();
            }
            Win32Ui.TrySetForegroundWindow(pop.Handle);
            pop.Activate();
            pop.MarkReadyForDeactivate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            UiPaint.FillTactileInputWell(g, ClientRectangle, CornerRadius, FillColor, BorderColor, AccentColor, menuOpen, hovered);

            string txt = (selectedIndex >= 0 && selectedIndex < Items.Count) ? Items[selectedIndex] : "";
            int padX = Math.Max(10, Height / 3);
            using (SolidBrush tb = new SolidBrush(TextColor))
                g.DrawString(txt, Font, tb, new RectangleF(padX, 0, Width - padX - Height, Height), sfLeft);

            float cx = Width - Height * 0.52f;
            float cy = Height * 0.5f;
            float d = Math.Max(3.5f, Height * 0.13f);
            using (Pen pen = new Pen(menuOpen ? AccentColor : SubTextColor, Math.Max(1.5f, Height * 0.05f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(cx - d, cy - d * 0.45f),
                    new PointF(cx, cy + d * 0.55f),
                    new PointF(cx + d, cy - d * 0.45f)
                });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (openPopup != null && !openPopup.IsDisposed)
                {
                    try { openPopup.Close(); } catch { }
                    openPopup = null;
                }
                sfLeft.Dispose();
            }
            base.Dispose(disposing);
        }

        sealed class DropdownPopup : Form
        {
            const int MaxVisibleRows = 8;

            readonly RoundDropdown owner;
            readonly WarmPalette pal;
            readonly float dpi;
            readonly int itemH;
            readonly int pad;
            readonly int totalContentH;
            readonly bool scrollable;
            readonly TactileScrollState scroll = new TactileScrollState();
            readonly Timer scrollTimer = new Timer();
            readonly Font boldFont;
            readonly StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

            int hovIdx = -1;
            int pressedIdx = -1;
            bool readyForDeactivate;
            bool closing;
            long lastScrollTicks;

            public Form PresentedOwnerForm;
            public bool ClosedByDeactivate;

            public DropdownPopup(RoundDropdown parent, Rectangle workArea)
            {
                owner = parent;
                pal = parent.palette ?? WarmPalette.Default;
                dpi = Math.Max(1.0f, Math.Min(3.0f, parent.Height / 34.0f));
                itemH = Math.Max(S(38), parent.Height);
                pad = S(6);

                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                ShowInTaskbar = false;
                TopMost = true;
                DoubleBuffered = true;
                BackColor = pal.Surface;
                Font = parent.Font ?? UiFonts.GetPx(13f * dpi);
                boldFont = UiFonts.Medium(Font.Unit == GraphicsUnit.Pixel ? Font.Size : 13f * dpi);

                totalContentH = owner.Items.Count * itemH + pad * 2;
                int maxH = Math.Min(Math.Max(itemH + pad * 2, workArea.Height - 40), MaxVisibleRows * itemH + pad * 2);
                int popupH = Math.Min(totalContentH, maxH);
                scrollable = totalContentH > popupH + 1;

                int popupW = Math.Max(S(148), parent.Width);
                Size = new Size(popupW, popupH);

                scroll.WheelStepPx = Math.Max(itemH * 2f, 68f * dpi);
                scroll.SetMetrics(popupH, totalContentH, GetScrollTrackRect());

                if (scrollable && owner.SelectedIndex >= 0 && owner.SelectedIndex < owner.Items.Count)
                {
                    float rowTop = pad + owner.SelectedIndex * itemH;
                    float rowBot = rowTop + itemH;
                    if (rowBot > popupH - pad)
                    {
                        float centered = rowTop - (popupH - itemH) * 0.5f;
                        scroll.SetOffsetImmediate(centered);
                    }
                }
                hovIdx = owner.SelectedIndex;

                scrollTimer.Interval = 16;
                scrollTimer.Tick += OnScrollTimerTick;
            }

            int S(int px) { return Math.Max(1, (int)Math.Round(px * dpi)); }

            Rectangle GetScrollTrackRect()
            {
                int trackW = S(10);
                return new Rectangle(Width - trackW - S(2), pad, trackW, Math.Max(16, Height - pad * 2));
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ClassStyle |= Win32Ui.CS_DROPSHADOW;
                    cp.ExStyle |= Win32Ui.WS_EX_TOOLWINDOW;
                    return cp;
                }
            }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                Win32Ui.ApplyTactileWindowFrame(Handle);
                Win32Ui.SetWindowBorderColor(Handle, owner.BorderColor);
            }

            public void MarkReadyForDeactivate()
            {
                readyForDeactivate = true;
            }

            protected override void OnDeactivate(EventArgs e)
            {
                base.OnDeactivate(e);
                if (readyForDeactivate && !closing && !IsDisposed)
                {
                    closing = true;
                    ClosedByDeactivate = true;
                    Close();
                }
            }

            void CloseAndRestoreOwner()
            {
                if (closing) return;
                closing = true;
                Form restoreOwner = PresentedOwnerForm;
                if (!IsDisposed) Close();
                if (restoreOwner != null
                    && !restoreOwner.IsDisposed
                    && restoreOwner.Visible
                    && restoreOwner.IsHandleCreated
                    && Win32Ui.IsWindowEnabled(restoreOwner.Handle)
                    && !Win32Ui.HasNoActivateExStyle(restoreOwner.Handle))
                {
                    try { restoreOwner.Activate(); } catch { }
                }
            }

            void StartScrollAnimIfNeeded()
            {
                if (scroll.IsAnimating && !scrollTimer.Enabled)
                {
                    lastScrollTicks = Environment.TickCount;
                    scrollTimer.Start();
                }
            }

            void OnScrollTimerTick(object sender, EventArgs e)
            {
                long now = Environment.TickCount;
                double dt = Math.Max(0.004, Math.Min(0.05, (now - lastScrollTicks) / 1000.0));
                lastScrollTicks = now;
                if (scroll.StepSmooth(dt)) Invalidate();
                if (!scroll.IsAnimating) scrollTimer.Stop();
            }

            void EnsureIndexVisible(int idx)
            {
                if (!scrollable || idx < 0 || idx >= owner.Items.Count) return;
                float rowTop = pad + idx * itemH;
                float rowBot = rowTop + itemH;
                if (rowTop < scroll.TargetOffset + pad)
                {
                    scroll.ScrollTo(rowTop - pad, true);
                    StartScrollAnimIfNeeded();
                }
                else if (rowBot > scroll.TargetOffset + Height - pad)
                {
                    scroll.ScrollTo(rowBot - Height + pad, true);
                    StartScrollAnimIfNeeded();
                }
            }

            int HitIndex(Point pt)
            {
                if (scrollable && pt.X >= Width - S(14)) return -1;
                if (pt.Y < 2 || pt.Y >= Height - 2) return -1;
                float contentY = pt.Y + scroll.Offset - pad;
                if (contentY < 0f) return -1;
                int idx = (int)Math.Floor(contentY / itemH);
                if (idx < 0 || idx >= owner.Items.Count) return -1;
                return idx;
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                if (key == Keys.Escape)
                {
                    CloseAndRestoreOwner();
                    return true;
                }
                if (key == Keys.Down)
                {
                    if (owner.Items.Count > 0)
                    {
                        hovIdx = (hovIdx + 1) % owner.Items.Count;
                        EnsureIndexVisible(hovIdx);
                        Invalidate();
                    }
                    return true;
                }
                if (key == Keys.Up)
                {
                    if (owner.Items.Count > 0)
                    {
                        hovIdx = hovIdx <= 0 ? owner.Items.Count - 1 : hovIdx - 1;
                        EnsureIndexVisible(hovIdx);
                        Invalidate();
                    }
                    return true;
                }
                if (key == Keys.Enter || key == Keys.Space)
                {
                    if (hovIdx >= 0 && hovIdx < owner.Items.Count)
                        owner.SelectedIndex = hovIdx;
                    CloseAndRestoreOwner();
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                if (scrollable && scroll.OnWheel(e.Delta))
                {
                    StartScrollAnimIfNeeded();
                    Invalidate();
                }
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (scrollable)
                {
                    bool sbChanged = scroll.OnMouseMove(e.Location);
                    if (scroll.IsDragging)
                    {
                        Cursor = Cursors.Default;
                        if (sbChanged) Invalidate();
                        return;
                    }
                    if (sbChanged)
                    {
                        StartScrollAnimIfNeeded();
                        Invalidate();
                    }
                }

                int idx = HitIndex(e.Location);
                if (idx != hovIdx)
                {
                    hovIdx = idx;
                    Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
                else
                {
                    Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                }
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                bool dirty = false;
                if (scrollable && scroll.OnMouseLeave())
                {
                    StartScrollAnimIfNeeded();
                    dirty = true;
                }
                if (!scroll.IsDragging && hovIdx != -1)
                {
                    hovIdx = -1;
                    dirty = true;
                }
                if (dirty) Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (scrollable && scroll.OnMouseDown(e.Location, e.Button))
                {
                    Invalidate();
                    return;
                }
                if (e.Button == MouseButtons.Left)
                {
                    int idx = HitIndex(e.Location);
                    pressedIdx = idx;
                    if (idx >= 0) Invalidate();
                }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (scrollable && scroll.OnMouseUp(e.Location))
                {
                    StartScrollAnimIfNeeded();
                    Invalidate();
                    return;
                }
                if (e.Button == MouseButtons.Left)
                {
                    int idx = HitIndex(e.Location);
                    int capturedPressed = pressedIdx;
                    pressedIdx = -1;
                    if (idx >= 0 && idx == capturedPressed && idx < owner.Items.Count)
                    {
                        owner.SelectedIndex = idx;
                        CloseAndRestoreOwner();
                    }
                    else
                    {
                        Invalidate();
                    }
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = UiFonts.Rendering;
                g.Clear(pal.Surface);

                int scrollGutter = scrollable ? S(10) : 0;
                int pillX = pad;
                int pillW = Math.Max(20, Width - pad * 2 - scrollGutter);
                float pillRad = 8f * dpi;
                int offY = scroll.OffsetPx;

                GraphicsState clipState = g.Save();
                g.SetClip(new Rectangle(1, 1, Math.Max(1, Width - 2), Math.Max(1, Height - 2)), CombineMode.Intersect);

                for (int i = 0; i < owner.Items.Count; i++)
                {
                    int rowTop = pad + i * itemH - offY;
                    if (rowTop + itemH < 0 || rowTop > Height) continue;

                    RectangleF pillR = new RectangleF(pillX, rowTop + 1f, pillW, Math.Max(8f, itemH - 2f));
                    bool sel = (i == owner.SelectedIndex);
                    bool hov = (i == hovIdx);
                    bool prs = (i == pressedIdx && hov);

                    if (hov || prs)
                    {
                        Color fill = prs ? Color.FromArgb(24, 24, 20, 16) : Color.FromArgb(14, 24, 20, 16);
                        using (GraphicsPath gp = UiPaint.MakeRoundRect(pillR, pillRad))
                        using (SolidBrush br = new SolidBrush(fill))
                            g.FillPath(br, gp);
                    }

                    int textLeft = pillX + S(11);
                    int checkReserve = S(26);
                    RectangleF textR = new RectangleF(textLeft, rowTop, Math.Max(10f, pillR.Right - textLeft - checkReserve), itemH);
                    using (SolidBrush tb = new SolidBrush(owner.TextColor))
                        g.DrawString(owner.Items[i], sel ? boldFont : Font, tb, textR, sf);

                    if (sel)
                    {
                        float cx = pillR.Right - S(13);
                        float cy = rowTop + itemH * 0.5f;
                        UiPaint.DrawVectorCheckmark(g, cx, cy, 4.6f * dpi, owner.AccentColor, 1.85f * dpi);
                    }
                }

                if (scrollable)
                {
                    Rectangle featherRect = new Rectangle(1, 1, Math.Max(1, Width - 2 - scrollGutter), Math.Max(1, Height - 2));
                    UiPaint.DrawPorcelainEdgeFeathers(
                        g, featherRect, pal.Surface, 8f * dpi,
                        scroll.Offset > 1f,
                        scroll.Offset < scroll.MaxOffset - 1f);
                }

                g.Restore(clipState);

                if (scrollable)
                    scroll.Paint(g, GetScrollTrackRect(), pal, dpi);

                using (Pen borderPen = new Pen(owner.BorderColor, 1.0f))
                    g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    scrollTimer.Stop();
                    scrollTimer.Dispose();
                    sf.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }

    // Declarative item descriptor for TactilePopupMenu.
    // IMPORTANT: Icon is caller-owned and NEVER disposed by TactilePopupMenu!
    internal sealed class TactileMenuItem
    {
        public string Text;
        public string RightHint;
        public Image Icon;
        public bool IsChecked;
        public bool RevealChecked = true;
        public bool IsEnabled = true;
        public bool IsDanger;
        public bool IsSectionHeader;
        public bool IsSeparator;
        public bool Bold;
        public Action OnClick;
        public List<TactileMenuItem> SubItems;

        public bool HasSubmenu
        {
            get { return SubItems != null && SubItems.Count > 0; }
        }

        public bool IsInteractive
        {
            get { return !IsSeparator && !IsSectionHeader && IsEnabled; }
        }

        public static TactileMenuItem Action(
            string text,
            Action onClick,
            bool isChecked = false,
            Image icon = null,
            string rightHint = null,
            bool isEnabled = true,
            bool isDanger = false,
            bool bold = false,
            bool revealChecked = true)
        {
            TactileMenuItem item = new TactileMenuItem();
            item.Text = text ?? "";
            item.OnClick = onClick;
            item.IsChecked = isChecked;
            item.RevealChecked = revealChecked;
            item.Icon = icon;
            item.RightHint = rightHint;
            item.IsEnabled = isEnabled;
            item.IsDanger = isDanger;
            item.Bold = bold;
            return item;
        }

        public static TactileMenuItem Header(string title)
        {
            TactileMenuItem item = new TactileMenuItem();
            item.Text = title ?? "";
            item.IsSectionHeader = true;
            item.IsEnabled = false;
            return item;
        }

        public static TactileMenuItem Separator()
        {
            TactileMenuItem item = new TactileMenuItem();
            item.IsSeparator = true;
            item.IsEnabled = false;
            return item;
        }

        public static TactileMenuItem Submenu(
            string text,
            List<TactileMenuItem> subItems,
            Image icon = null,
            bool isEnabled = true)
        {
            TactileMenuItem item = new TactileMenuItem();
            item.Text = text ?? "";
            item.SubItems = subItems ?? new List<TactileMenuItem>();
            item.Icon = icon;
            item.IsEnabled = isEnabled;
            return item;
        }
    }

    // Museum-grade Apple macOS Sequoia x WeChat 4.0 porcelain popover menu.
    // Replaces every legacy WinForms ContextMenuStrip across the entire application.
    internal sealed class TactilePopupMenu : Form
    {
        sealed class MenuLayout
        {
            public int Width;
            public int Height;
            public int ContentHeight;
            public int PadX;
            public int PadY;
            public int ScrollGutter;
            public bool Scrollable;
            public bool ReserveRightBadge;
            public int[] RowTops;
            public int[] RowHeights;
        }

        static TactilePopupMenu activeRoot;
        static Control lastDeactivateClosedOwner;
        static Rectangle lastDeactivateClosedAnchor;
        static int lastDeactivateClosedTick;
        static bool hasDeactivateClosed;

        readonly List<TactileMenuItem> menuItems;
        readonly WarmPalette pal;
        readonly float dpi;
        readonly MenuLayout layout;
        readonly TactilePopupMenu parentMenu;
        readonly TactilePopupMenu rootMenu;
        readonly bool isSubmenu;
        readonly TactileScrollState scroll = new TactileScrollState();
        readonly Timer scrollTimer = new Timer();
        readonly Timer hoverSubmenuTimer = new Timer();
        readonly Timer closeSubmenuTimer = new Timer();
        readonly Font fItem;
        readonly Font fItemBold;
        readonly Font fHeader;
        readonly Font fHint;
        readonly StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        TactilePopupMenu activeChild;
        int activeChildRowIndex = -1;
        int pendingSubmenuRowIndex = -1;
        int hoveredIndex = -1;
        int pressedIndex = -1;
        bool readyForDeactivate;
        bool dismissing;
        bool closedByDeactivate;
        long lastScrollTicks;
        Point submenuBridgeAnchorScreen;
        TactilePopupMenu keyboardFocusTarget;
        Control watchedOwner;
        EventHandler ownerDisposedHandler;
        Form presentedOwnerForm;
        Rectangle presentedAnchorRect;
        IntPtr deactivateTargetHwnd;
        bool hasDeactivateTarget;

        internal bool ClosedByDeactivate
        {
            get { return closedByDeactivate; }
        }

        internal static bool WasRecentlyClosedByDeactivate(Control owner, Rectangle anchorScreenRect, int windowMs)
        {
            if (!hasDeactivateClosed || owner == null) return false;
            if (lastDeactivateClosedOwner != owner) return false;
            if (!anchorScreenRect.IsEmpty && !lastDeactivateClosedAnchor.IsEmpty && lastDeactivateClosedAnchor != anchorScreenRect)
                return false;
            uint elapsed = unchecked((uint)(Environment.TickCount - lastDeactivateClosedTick));
            return elapsed < (uint)Math.Max(0, windowMs);
        }

        TactilePopupMenu(
            List<TactileMenuItem> items,
            WarmPalette palette,
            float dpiScale,
            int minWidthPx,
            Rectangle workArea,
            TactilePopupMenu parent)
        {
            menuItems = items ?? new List<TactileMenuItem>();
            pal = palette ?? WarmPalette.Default;
            dpi = ClampDpi(dpiScale);
            parentMenu = parent;
            rootMenu = parent == null ? this : parent.rootMenu;
            isSubmenu = (parent != null);
            keyboardFocusTarget = this;

            fItem = UiFonts.ControlText(dpi);
            fItemBold = UiFonts.ActionText(dpi);
            fHeader = UiFonts.Caption(dpi);
            fHint = UiFonts.Caption(dpi);

            layout = ComputeLayout(menuItems, dpi, minWidthPx, workArea, fItem, fItemBold, fHeader, fHint);

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = pal.Surface;
            Font = fItem;
            Size = new Size(layout.Width, layout.Height);

            scroll.WheelStepPx = Math.Max(68f * dpi, 34f * dpi * 2.2f);
            scroll.SetMetrics(layout.Height, layout.ContentHeight, GetScrollTrackRect());

            if (layout.Scrollable)
            {
                int firstChecked = FindFirstCheckedIndex(menuItems);
                if (firstChecked >= 0)
                    ScrollIndexIntoViewImmediate(scroll, layout, firstChecked);
            }

            scrollTimer.Interval = 16;
            scrollTimer.Tick += OnScrollTimerTick;

            hoverSubmenuTimer.Interval = 140;
            hoverSubmenuTimer.Tick += OnHoverSubmenuTimerTick;

            closeSubmenuTimer.Interval = 180;
            closeSubmenuTimer.Tick += OnCloseSubmenuTimerTick;
        }

        static float ClampDpi(float dpiScale)
        {
            if (dpiScale <= 0f || float.IsNaN(dpiScale) || float.IsInfinity(dpiScale)) return 1.0f;
            return Math.Max(0.75f, Math.Min(3.0f, dpiScale));
        }

        static int ScalePx(int px, float d)
        {
            return Math.Max(1, (int)Math.Round(px * d));
        }

        int S(int px) { return ScalePx(px, dpi); }

        Rectangle GetScrollTrackRect()
        {
            int trackW = S(10);
            return new Rectangle(layout.Width - trackW - S(2), layout.PadY, trackW, Math.Max(16, layout.Height - layout.PadY * 2));
        }

        static Font MenuHintFont(string hint, Font caption)
        {
            return hint.StartsWith("Ctrl", StringComparison.Ordinal) || hint.StartsWith("Alt", StringComparison.Ordinal) ||
                hint.StartsWith("Shift", StringComparison.Ordinal) || hint == "Esc" ? UiFonts.Keycap(caption.Size) : caption;
        }

        static MenuLayout ComputeLayout(
            List<TactileMenuItem> items,
            float d,
            int minWidthPx,
            Rectangle workArea,
            Font fItem,
            Font fItemBold,
            Font fHeader,
            Font fHint)
        {
            MenuLayout lay = new MenuLayout();
            lay.PadX = ScalePx(8, d);
            lay.PadY = ScalePx(8, d);
            int count = items != null ? items.Count : 0;
            lay.RowTops = new int[count];
            lay.RowHeights = new int[count];

            int y = lay.PadY;
            bool anyBadge = false;
            bool grouped = false;
            for (int i = 0; i < count; i++)
            {
                TactileMenuItem it = items[i];
                if (it != null && (it.HasSubmenu || it.IsSeparator)) grouped = true;
                int rh;
                if (it == null || it.IsSeparator)
                {
                    rh = ScalePx(13, d);
                }
                else if (it.IsSectionHeader)
                {
                    bool prevWasSep = (i > 0 && items[i - 1] != null && items[i - 1].IsSeparator);
                    rh = (i == 0 || prevWasSep) ? ScalePx(28, d) : ScalePx(32, d);
                }
                else
                {
                    rh = (it.Icon != null) ? ScalePx(42, d) : ScalePx(38, d);
                    if (it.IsChecked || it.HasSubmenu) anyBadge = true;
                }
                lay.RowTops[i] = y;
                lay.RowHeights[i] = rh;
                y += rh;
            }
            lay.ContentHeight = Math.Max(lay.PadY * 2 + ScalePx(38, d), y + lay.PadY);
            lay.ReserveRightBadge = anyBadge;

            // 有分组的操作菜单尽量一次展示，长列表继续使用紧凑高度。
            int maxAllowedH = Math.Min(Math.Max(1, workArea.Height - 40), ScalePx(grouped ? 560 : 384, d));
            lay.Height = Math.Min(lay.ContentHeight, maxAllowedH);
            if (grouped && lay.ContentHeight > maxAllowedH)
            {
                // 矮屏首屏在完整操作行下方收尾，不让下一行只露出半个字。
                for (int i = count - 1; i >= 0; i--)
                {
                    int bottom = lay.RowTops[i] + lay.RowHeights[i] + lay.PadY;
                    if (bottom > maxAllowedH || items[i] == null || items[i].IsSeparator || items[i].IsSectionHeader) continue;
                    lay.Height = bottom;
                    break;
                }
            }
            lay.Scrollable = lay.ContentHeight > lay.Height + 1;
            lay.ScrollGutter = lay.Scrollable ? ScalePx(10, d) : 0;

            int maxTextNeeded = 0;
            using (Bitmap measBmp = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
            using (Graphics mg = Graphics.FromImage(measBmp))
            {
                mg.TextRenderingHint = UiFonts.Rendering;
                for (int i = 0; i < count; i++)
                {
                    TactileMenuItem it = items[i];
                    if (it == null || it.IsSeparator) continue;
                    string txt = it.Text ?? "";
                    if (it.IsSectionHeader)
                    {
                        SizeF hSz = mg.MeasureString(txt, fHeader, 1000, StringFormat.GenericTypographic);
                        int w = lay.PadX * 2 + ScalePx(24, d) + (int)Math.Ceiling(hSz.Width) + lay.ScrollGutter;
                        if (w > maxTextNeeded) maxTextNeeded = w;
                        continue;
                    }

                    Font useF = (it.Bold || it.IsChecked) ? fItemBold : fItem;
                    SizeF tSz = mg.MeasureString(txt, useF, 1000, StringFormat.GenericTypographic);
                    int itemW = lay.PadX * 2 + ScalePx(24, d) + (int)Math.Ceiling(tSz.Width) + ScalePx(6, d);
                    if (it.Icon != null)
                        itemW += ScalePx(22 + 9, d);
                    if (!string.IsNullOrEmpty(it.RightHint))
                    {
                        SizeF rSz = mg.MeasureString(it.RightHint, MenuHintFont(it.RightHint, fHint), 600, StringFormat.GenericTypographic);
                        itemW += ScalePx(18, d) + (int)Math.Ceiling(rSz.Width);
                    }
                    if (lay.ReserveRightBadge)
                        itemW += ScalePx(22, d);
                    itemW += lay.ScrollGutter;
                    if (itemW > maxTextNeeded) maxTextNeeded = itemW;
                }
            }

            int floorMinW = Math.Max(minWidthPx, ScalePx(148, d));
            int capMaxW = Math.Min(Math.Max(floorMinW, workArea.Width - 32), ScalePx(360, d));
            lay.Width = Math.Max(floorMinW, Math.Min(capMaxW, maxTextNeeded));
            return lay;
        }

        internal static int FindFirstCheckedIndex(List<TactileMenuItem> items)
        {
            if (items == null) return -1;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].IsChecked && items[i].RevealChecked && !items[i].IsSeparator && !items[i].IsSectionHeader)
                    return i;
            }
            return -1;
        }

        static void ScrollIndexIntoViewImmediate(TactileScrollState sc, MenuLayout lay, int idx)
        {
            if (sc == null || lay == null || !lay.Scrollable || idx < 0 || idx >= lay.RowTops.Length) return;
            float rowTop = lay.RowTops[idx];
            float rowH = lay.RowHeights[idx];
            float rowBot = rowTop + rowH;
            if (rowTop < lay.PadY || rowBot > lay.Height - lay.PadY)
            {
                float centered = rowTop - (lay.Height - rowH) * 0.5f;
                sc.SetOffsetImmediate(centered);
            }
        }

        public static void CloseActive()
        {
            TactilePopupMenu cur = activeRoot;
            if (cur == null) return;
            activeRoot = null;
            cur.DismissChain(false, false);
        }

        public static TactilePopupMenu ShowBelow(
            Control owner,
            Rectangle anchorScreenRect,
            List<TactileMenuItem> items,
            WarmPalette pal,
            float dpiScale = 1.0f,
            int minWidthPx = 168)
        {
            if (activeRoot == null
                && WasRecentlyClosedByDeactivate(owner, anchorScreenRect, 180)
                && !anchorScreenRect.IsEmpty
                && anchorScreenRect.Contains(Cursor.Position))
            {
                return null;
            }
            CloseActive();
            if (items == null || items.Count == 0) return null;

            Rectangle wa = Screen.FromRectangle(anchorScreenRect).WorkingArea;
            TactilePopupMenu pop = new TactilePopupMenu(items, pal, dpiScale, minWidthPx, wa, null);
            int gap = pop.S(4);

            int x = anchorScreenRect.Left;
            int y = anchorScreenRect.Bottom + gap;
            if (y + pop.Height > wa.Bottom - 6)
                y = anchorScreenRect.Top - pop.Height - gap;
            if (y < wa.Top + 6)
                y = wa.Top + 6;
            if (y + pop.Height > wa.Bottom - 6)
                y = Math.Max(wa.Top + 6, wa.Bottom - pop.Height - 6);

            if (x + pop.Width > wa.Right - 6)
                x = anchorScreenRect.Right - pop.Width;
            if (x + pop.Width > wa.Right - 6)
                x = wa.Right - pop.Width - 6;
            if (x < wa.Left + 6)
                x = wa.Left + 6;

            pop.PresentRoot(owner, new Point(x, y), anchorScreenRect);
            return pop;
        }

        public static TactilePopupMenu ShowAt(
            Control owner,
            Point screenPoint,
            List<TactileMenuItem> items,
            WarmPalette pal,
            float dpiScale = 1.0f,
            int minWidthPx = 176)
        {
            CloseActive();
            if (items == null || items.Count == 0) return null;

            Rectangle wa = Screen.FromPoint(screenPoint).WorkingArea;
            TactilePopupMenu pop = new TactilePopupMenu(items, pal, dpiScale, minWidthPx, wa, null);

            int x = screenPoint.X;
            int y = screenPoint.Y;
            if (y + pop.Height > wa.Bottom - 6)
                y = screenPoint.Y - pop.Height;
            if (x + pop.Width > wa.Right - 6)
                x = screenPoint.X - pop.Width;

            if (x < wa.Left + 6) x = wa.Left + 6;
            if (x + pop.Width > wa.Right - 6) x = Math.Max(wa.Left + 6, wa.Right - pop.Width - 6);
            if (y < wa.Top + 6) y = wa.Top + 6;
            if (y + pop.Height > wa.Bottom - 6) y = Math.Max(wa.Top + 6, wa.Bottom - pop.Height - 6);

            pop.PresentRoot(owner, new Point(x, y), Rectangle.Empty);
            return pop;
        }

        void PresentRoot(Control owner, Point screenLoc, Rectangle anchorScreenRect)
        {
            RoundDropdown.CloseActive();
            hasDeactivateClosed = false;
            activeRoot = this;
            presentedAnchorRect = anchorScreenRect;
            Location = screenLoc;

            Form ownerForm = null;
            if (owner != null && !owner.IsDisposed)
            {
                watchedOwner = owner;
                ownerDisposedHandler = delegate
                {
                    if (lastDeactivateClosedOwner == watchedOwner)
                    {
                        lastDeactivateClosedOwner = null;
                        hasDeactivateClosed = false;
                    }
                    DismissChain(false, false);
                };
                owner.Disposed += ownerDisposedHandler;
                ownerForm = owner.FindForm();
            }

            Win32Ui.TryReleaseCapture();

            bool canUseOwner = (ownerForm != null
                && !ownerForm.IsDisposed
                && ownerForm.Visible
                && ownerForm.IsHandleCreated
                && Win32Ui.IsWindowEnabled(ownerForm.Handle));
            if (canUseOwner)
            {
                presentedOwnerForm = ownerForm;
                Show(ownerForm);
                Win32Ui.TrySetForegroundWindow(Handle);
                Activate();
            }
            else
            {
                presentedOwnerForm = null;
                Show();
                Win32Ui.TrySetForegroundWindow(Handle);
                Activate();
            }
            readyForDeactivate = true;
        }

        // Headless high-DPI specimen renderer for automated SelfVerify & visual inspection.
        // Uses the exact same layout and painting path as live TactilePopupMenu with zero HWND creation.
        public static Bitmap RenderPreviewBitmap(
            List<TactileMenuItem> items,
            WarmPalette pal,
            float dpiScale,
            int minWidthPx,
            int hoveredIndex)
        {
            WarmPalette p = pal ?? WarmPalette.Default;
            float d = ClampDpi(dpiScale);
            List<TactileMenuItem> list = items ?? new List<TactileMenuItem>();
            Font fi = UiFonts.ControlText(d);
            Font fb = UiFonts.ActionText(d);
            Font fh = UiFonts.Caption(d);
            Font fr = UiFonts.Caption(d);

            Rectangle virtualWa = new Rectangle(0, 0, ScalePx(1200, d), ScalePx(800, d));
            MenuLayout lay = ComputeLayout(list, d, minWidthPx, virtualWa, fi, fb, fh, fr);

            TactileScrollState previewScroll = new TactileScrollState();
            Rectangle trackR = new Rectangle(lay.Width - ScalePx(10, d) - ScalePx(2, d), lay.PadY, ScalePx(10, d), Math.Max(16, lay.Height - lay.PadY * 2));
            previewScroll.SetMetrics(lay.Height, lay.ContentHeight, trackR);

            if (lay.Scrollable)
            {
                int focusIdx = (hoveredIndex >= 0 && hoveredIndex < list.Count) ? hoveredIndex : FindFirstCheckedIndex(list);
                if (focusIdx >= 0) ScrollIndexIntoViewImmediate(previewScroll, lay, focusIdx);
            }

            int padSide = ScalePx(22, d);
            int padTop = ScalePx(18, d);
            int padBot = ScalePx(28, d);
            int bmpW = lay.Width + padSide * 2;
            int bmpH = lay.Height + padTop + padBot;
            float cardRad = 10f * d;

            Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            using (StringFormat sfl = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (StringFormat sfr = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = UiFonts.Rendering;
                g.Clear(p.WindowBg);

                RectangleF popRect = new RectangleF(padSide, padTop, lay.Width, lay.Height);
                Color shadowInk = Color.FromArgb(24, 20, 16);

                // Multi-stage Apple floating popover paper shadow
                using (GraphicsPath sh3 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 3.5f * d, popRect.Y + 12f * d, popRect.Width + 7f * d, popRect.Height), cardRad + 3.5f * d))
                using (SolidBrush b3 = new SolidBrush(Color.FromArgb(9, shadowInk)))
                    g.FillPath(b3, sh3);
                using (GraphicsPath sh2 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 1.5f * d, popRect.Y + 6f * d, popRect.Width + 3f * d, popRect.Height), cardRad + 1.5f * d))
                using (SolidBrush b2 = new SolidBrush(Color.FromArgb(14, shadowInk)))
                    g.FillPath(b2, sh2);
                using (GraphicsPath sh1 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 0.5f * d, popRect.Y + 2f * d, popRect.Width + 1f * d, popRect.Height), cardRad + 0.5f * d))
                using (SolidBrush b1 = new SolidBrush(Color.FromArgb(18, shadowInk)))
                    g.FillPath(b1, sh1);
                using (GraphicsPath sh0 = UiPaint.MakeRoundRect(new RectangleF(popRect.X, popRect.Y + 1f * d, popRect.Width, popRect.Height), cardRad))
                using (SolidBrush b0 = new SolidBrush(Color.FromArgb(14, shadowInk)))
                    g.FillPath(b0, sh0);

                using (GraphicsPath clipGp = UiPaint.MakeRoundRect(popRect, cardRad))
                {
                    GraphicsState saved = g.Save();
                    g.SetClip(clipGp, CombineMode.Intersect);
                    g.TranslateTransform(padSide, padTop);

                    PaintMenuSurface(g, list, lay, p, d, previewScroll, trackR, hoveredIndex, -1, -1, fi, fb, fh, fr, sfl, sfr);

                    g.Restore(saved);

                    using (Pen bp = new Pen(Color.FromArgb(225, p.Hairline), 1.0f))
                        g.DrawPath(bp, clipGp);
                }
            }
            return bmp;
        }

        protected override bool ShowWithoutActivation
        {
            get { return isSubmenu; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Win32Ui.CS_DROPSHADOW;
                cp.ExStyle |= Win32Ui.WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (isSubmenu && m.Msg == Win32Ui.WM_MOUSEACTIVATE)
            {
                m.Result = (IntPtr)Win32Ui.MA_NOACTIVATE;
                return;
            }
            if (m.Msg == Win32Ui.WM_ACTIVATE)
            {
                int state = (int)(m.WParam.ToInt64() & 0xFFFF);
                if (state == Win32Ui.WA_INACTIVE)
                {
                    deactivateTargetHwnd = m.LParam;
                    hasDeactivateTarget = true;
                }
                else
                {
                    deactivateTargetHwnd = IntPtr.Zero;
                    hasDeactivateTarget = false;
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32Ui.ApplyTactileWindowFrame(Handle);
            Win32Ui.SetWindowBorderColor(Handle, pal.Hairline);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (dismissing || !readyForDeactivate) return;
            IntPtr target = hasDeactivateTarget ? deactivateTargetHwnd : Win32Ui.GetForegroundWindowHandle();
            hasDeactivateTarget = false;
            deactivateTargetHwnd = IntPtr.Zero;
            if (target != IntPtr.Zero && rootMenu.ContainsWindowHandle(target)) return;
            rootMenu.DismissChain(true, false);
        }

        bool ContainsWindowHandle(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            if (!IsDisposed && IsHandleCreated && Handle == hwnd) return true;
            if (activeChild != null && activeChild.ContainsWindowHandle(hwnd)) return true;
            return false;
        }

        void CloseChildSubmenu()
        {
            hoverSubmenuTimer.Stop();
            closeSubmenuTimer.Stop();
            pendingSubmenuRowIndex = -1;
            if (activeChild != null)
            {
                TactilePopupMenu ch = activeChild;
                activeChild = null;
                activeChildRowIndex = -1;
                if (rootMenu.keyboardFocusTarget == ch || ch.ContainsMenu(rootMenu.keyboardFocusTarget))
                    rootMenu.keyboardFocusTarget = this;
                ch.DismissSelfAndChildren();
                if (!IsDisposed) Invalidate();
            }
            else
            {
                activeChildRowIndex = -1;
            }
        }

        bool ContainsMenu(TactilePopupMenu candidate)
        {
            if (candidate == null) return false;
            if (candidate == this) return true;
            return activeChild != null && activeChild.ContainsMenu(candidate);
        }

        void DismissSelfAndChildren()
        {
            if (dismissing) return;
            dismissing = true;
            hoverSubmenuTimer.Stop();
            closeSubmenuTimer.Stop();
            scrollTimer.Stop();
            if (activeChild != null)
            {
                TactilePopupMenu ch = activeChild;
                activeChild = null;
                activeChildRowIndex = -1;
                ch.DismissSelfAndChildren();
            }
            if (!IsDisposed)
            {
                try { Close(); } catch { }
            }
        }

        public void DismissChain()
        {
            DismissChain(false, false);
        }

        void DismissChain(bool byDeactivate, bool restoreOwnerFocus)
        {
            if (rootMenu != this)
            {
                rootMenu.DismissChain(byDeactivate, restoreOwnerFocus);
                return;
            }
            if (dismissing) return;

            if (byDeactivate)
            {
                closedByDeactivate = true;
                lastDeactivateClosedOwner = watchedOwner;
                lastDeactivateClosedAnchor = presentedAnchorRect;
                lastDeactivateClosedTick = Environment.TickCount;
                hasDeactivateClosed = true;
            }
            else if (lastDeactivateClosedOwner == watchedOwner)
            {
                hasDeactivateClosed = false;
            }

            if (activeRoot == this) activeRoot = null;
            Form restoreOwner = restoreOwnerFocus ? presentedOwnerForm : null;
            DismissSelfAndChildren();

            if (restoreOwner != null
                && !restoreOwner.IsDisposed
                && restoreOwner.Visible
                && restoreOwner.IsHandleCreated
                && Win32Ui.IsWindowEnabled(restoreOwner.Handle)
                && !Win32Ui.HasNoActivateExStyle(restoreOwner.Handle))
            {
                try { restoreOwner.Activate(); } catch { }
            }
        }

        void CancelPendingSubmenuClose()
        {
            closeSubmenuTimer.Stop();
            if (activeChildRowIndex >= 0 && hoveredIndex != activeChildRowIndex)
            {
                hoveredIndex = activeChildRowIndex;
                Invalidate();
            }
            if (parentMenu != null) parentMenu.CancelPendingSubmenuClose();
        }

        void OpenSubmenuForRow(int rowIdx, bool selectFirstForKeyboard)
        {
            if (rowIdx < 0 || rowIdx >= menuItems.Count) return;
            TactileMenuItem item = menuItems[rowIdx];
            if (item == null || !item.IsInteractive || !item.HasSubmenu) return;

            if (activeChild != null && activeChildRowIndex == rowIdx && !activeChild.IsDisposed)
            {
                if (selectFirstForKeyboard)
                {
                    rootMenu.keyboardFocusTarget = activeChild;
                    activeChild.SelectFirstInteractive();
                }
                return;
            }

            CloseChildSubmenu();

            Rectangle wa = Screen.FromControl(this).WorkingArea;
            TactilePopupMenu child = new TactilePopupMenu(item.SubItems, pal, dpi, S(168), wa, this);

            int rowScreenY = Top + layout.RowTops[rowIdx] - scroll.OffsetPx;
            int overlap = S(4);
            int cx = Right - overlap;
            if (cx + child.Width > wa.Right - 6)
                cx = Left - child.Width + overlap;
            if (cx < wa.Left + 6)
                cx = Math.Max(wa.Left + 6, wa.Right - child.Width - 6);

            int cy = rowScreenY - child.layout.PadY;
            if (cy + child.Height > wa.Bottom - 6)
                cy = wa.Bottom - child.Height - 6;
            if (cy < wa.Top + 6)
                cy = wa.Top + 6;

            activeChild = child;
            activeChildRowIndex = rowIdx;
            submenuBridgeAnchorScreen = Cursor.Position;

            child.Location = new Point(cx, cy);
            child.Show(this);
            child.readyForDeactivate = true;

            if (selectFirstForKeyboard)
            {
                rootMenu.keyboardFocusTarget = child;
                child.SelectFirstInteractive();
            }
            Invalidate();
        }

        static bool IsPointInSubmenuCorridor(Point pt, Point anchor, Rectangle childBounds)
        {
            // Check whether cursor is inside the generous diagonal corridor from anchor toward child's facing edge.
            bool childOnRight = childBounds.Left >= anchor.X - 6;
            int edgeX = childOnRight ? childBounds.Left : childBounds.Right;
            if (childOnRight && pt.X < anchor.X - 6) return false;
            if (!childOnRight && pt.X > anchor.X + 6) return false;

            float ax = anchor.X;
            float ay = anchor.Y;
            float bx = edgeX;
            float by = childBounds.Top - 16f;
            float cx = edgeX;
            float cy = childBounds.Bottom + 16f;

            float d1 = CrossSign(pt.X, pt.Y, ax, ay, bx, by);
            float d2 = CrossSign(pt.X, pt.Y, bx, by, cx, cy);
            float d3 = CrossSign(pt.X, pt.Y, cx, cy, ax, ay);
            bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(hasNeg && hasPos);
        }

        static float CrossSign(float px, float py, float x1, float y1, float x2, float y2)
        {
            return (px - x2) * (y1 - y2) - (x1 - x2) * (py - y2);
        }

        void OnHoverSubmenuTimerTick(object sender, EventArgs e)
        {
            hoverSubmenuTimer.Stop();
            int idx = pendingSubmenuRowIndex;
            pendingSubmenuRowIndex = -1;
            if (idx >= 0 && idx == hoveredIndex)
                OpenSubmenuForRow(idx, false);
        }

        void OnCloseSubmenuTimerTick(object sender, EventArgs e)
        {
            closeSubmenuTimer.Stop();
            if (activeChild != null && !activeChild.IsDisposed)
            {
                Point cursor = Cursor.Position;
                if (activeChild.IsCursorInsideChain(cursor))
                    return;
            }
            if (hoveredIndex != activeChildRowIndex)
                CloseChildSubmenu();
        }

        bool IsCursorInsideChain(Point screenPt)
        {
            if (!IsDisposed && Bounds.Contains(screenPt)) return true;
            return activeChild != null && activeChild.IsCursorInsideChain(screenPt);
        }

        void StartScrollAnimIfNeeded()
        {
            if (scroll.IsAnimating && !scrollTimer.Enabled)
            {
                lastScrollTicks = Environment.TickCount;
                scrollTimer.Start();
            }
        }

        void OnScrollTimerTick(object sender, EventArgs e)
        {
            long now = Environment.TickCount;
            double dt = Math.Max(0.004, Math.Min(0.05, (now - lastScrollTicks) / 1000.0));
            lastScrollTicks = now;
            if (scroll.StepSmooth(dt)) Invalidate();
            if (!scroll.IsAnimating) scrollTimer.Stop();
        }

        void EnsureRowVisible(int idx)
        {
            if (!layout.Scrollable || idx < 0 || idx >= layout.RowTops.Length) return;
            float rowTop = layout.RowTops[idx];
            float rowBot = rowTop + layout.RowHeights[idx];
            if (rowTop < scroll.TargetOffset + layout.PadY)
            {
                scroll.ScrollTo(rowTop - layout.PadY, true);
                StartScrollAnimIfNeeded();
            }
            else if (rowBot > scroll.TargetOffset + layout.Height - layout.PadY)
            {
                scroll.ScrollTo(rowBot - layout.Height + layout.PadY, true);
                StartScrollAnimIfNeeded();
            }
        }

        void SelectFirstInteractive()
        {
            for (int i = 0; i < menuItems.Count; i++)
            {
                if (menuItems[i] != null && menuItems[i].IsInteractive)
                {
                    hoveredIndex = i;
                    EnsureRowVisible(i);
                    Invalidate();
                    return;
                }
            }
        }

        void MoveSelection(int dir)
        {
            if (menuItems.Count == 0) return;
            int start = hoveredIndex;
            int count = menuItems.Count;
            for (int step = 1; step <= count; step++)
            {
                int idx;
                if (start < 0)
                    idx = dir > 0 ? (step - 1) : (count - step);
                else
                    idx = (start + dir * step + count * 4) % count;

                if (menuItems[idx] != null && menuItems[idx].IsInteractive)
                {
                    hoveredIndex = idx;
                    EnsureRowVisible(idx);
                    if (activeChild != null && activeChildRowIndex != idx)
                        CloseChildSubmenu();
                    Invalidate();
                    return;
                }
            }
        }

        void ExecuteRow(int idx)
        {
            if (idx < 0 || idx >= menuItems.Count) return;
            TactileMenuItem item = menuItems[idx];
            if (item == null || !item.IsInteractive) return;
            if (item.HasSubmenu)
            {
                OpenSubmenuForRow(idx, true);
                return;
            }
            Action action = item.OnClick;
            rootMenu.DismissChain(false, true);
            if (action != null) action();
        }

        bool HandleNavigationKey(Keys key)
        {
            if (key == Keys.Escape)
            {
                rootMenu.DismissChain(false, true);
                return true;
            }
            if (key == Keys.Down)
            {
                MoveSelection(1);
                return true;
            }
            if (key == Keys.Up)
            {
                MoveSelection(-1);
                return true;
            }
            if (key == Keys.Right)
            {
                if (hoveredIndex >= 0 && hoveredIndex < menuItems.Count && menuItems[hoveredIndex] != null && menuItems[hoveredIndex].HasSubmenu)
                {
                    OpenSubmenuForRow(hoveredIndex, true);
                    return true;
                }
                return true;
            }
            if (key == Keys.Left)
            {
                if (parentMenu != null)
                {
                    TactilePopupMenu p = parentMenu;
                    rootMenu.keyboardFocusTarget = p;
                    p.CloseChildSubmenu();
                    return true;
                }
                return true;
            }
            if (key == Keys.Enter || key == Keys.Space)
            {
                if (hoveredIndex >= 0) ExecuteRow(hoveredIndex);
                return true;
            }
            return false;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            TactilePopupMenu target = rootMenu.keyboardFocusTarget;
            if (target == null || target.IsDisposed) target = rootMenu;
            if (target.HandleNavigationKey(key)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        TactilePopupMenu FindMenuAtScreenPoint(Point screenPt)
        {
            if (activeChild != null && !activeChild.IsDisposed)
            {
                TactilePopupMenu deep = activeChild.FindMenuAtScreenPoint(screenPt);
                if (deep != null) return deep;
            }
            if (!IsDisposed && Bounds.Contains(screenPt)) return this;
            return null;
        }

        void HandleWheelDelta(int delta)
        {
            if (layout.Scrollable && scroll.OnWheel(delta))
            {
                StartScrollAnimIfNeeded();
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            TactilePopupMenu target = rootMenu.FindMenuAtScreenPoint(Cursor.Position) ?? this;
            target.HandleWheelDelta(e.Delta);
        }

        int HitRowIndex(Point pt)
        {
            if (layout.Scrollable && pt.X >= layout.Width - layout.ScrollGutter - S(4)) return -1;
            if (pt.Y < 2 || pt.Y >= layout.Height - 2) return -1;
            int contentY = pt.Y + scroll.OffsetPx;
            for (int i = 0; i < menuItems.Count; i++)
            {
                int top = layout.RowTops[i];
                int h = layout.RowHeights[i];
                if (contentY >= top && contentY < top + h)
                {
                    TactileMenuItem it = menuItems[i];
                    return (it != null && it.IsInteractive) ? i : -1;
                }
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (parentMenu != null) parentMenu.CancelPendingSubmenuClose();

            if (layout.Scrollable)
            {
                bool sbChanged = scroll.OnMouseMove(e.Location);
                if (scroll.IsDragging)
                {
                    Cursor = Cursors.Default;
                    if (sbChanged) Invalidate();
                    return;
                }
                if (sbChanged)
                {
                    StartScrollAnimIfNeeded();
                    Invalidate();
                }
            }

            Point screenPt = PointToScreen(e.Location);
            int idx = HitRowIndex(e.Location);

            if (activeChild != null && !activeChild.IsDisposed && idx != activeChildRowIndex)
            {
                bool headingToChild = IsPointInSubmenuCorridor(screenPt, submenuBridgeAnchorScreen, activeChild.Bounds);
                if (headingToChild)
                {
                    closeSubmenuTimer.Interval = 240;
                    if (!closeSubmenuTimer.Enabled) closeSubmenuTimer.Start();
                    Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                    return;
                }
                else
                {
                    closeSubmenuTimer.Interval = 130;
                    if (!closeSubmenuTimer.Enabled) closeSubmenuTimer.Start();
                }
            }
            else if (activeChild != null && idx == activeChildRowIndex)
            {
                closeSubmenuTimer.Stop();
                submenuBridgeAnchorScreen = screenPt;
            }

            if (idx != hoveredIndex)
            {
                hoveredIndex = idx;
                rootMenu.keyboardFocusTarget = this;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;

                hoverSubmenuTimer.Stop();
                pendingSubmenuRowIndex = -1;
                if (idx >= 0 && menuItems[idx] != null && menuItems[idx].HasSubmenu)
                {
                    if (activeChildRowIndex != idx)
                    {
                        pendingSubmenuRowIndex = idx;
                        submenuBridgeAnchorScreen = screenPt;
                        hoverSubmenuTimer.Start();
                    }
                }
                Invalidate();
            }
            else
            {
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            bool dirty = false;
            if (layout.Scrollable && scroll.OnMouseLeave())
            {
                StartScrollAnimIfNeeded();
                dirty = true;
            }
            hoverSubmenuTimer.Stop();
            pendingSubmenuRowIndex = -1;

            if (activeChild != null && !activeChild.IsDisposed)
            {
                // Keep parent's active submenu row highlighted while cursor visits the child submenu.
                if (hoveredIndex != activeChildRowIndex)
                {
                    hoveredIndex = activeChildRowIndex;
                    dirty = true;
                }
            }
            else if (!scroll.IsDragging && hoveredIndex != -1)
            {
                hoveredIndex = -1;
                dirty = true;
            }
            if (dirty) Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (layout.Scrollable && scroll.OnMouseDown(e.Location, e.Button))
            {
                Invalidate();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                int idx = HitRowIndex(e.Location);
                pressedIndex = idx;
                if (idx >= 0)
                {
                    if (menuItems[idx] != null && menuItems[idx].HasSubmenu)
                        OpenSubmenuForRow(idx, false);
                    Invalidate();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (layout.Scrollable && scroll.OnMouseUp(e.Location))
            {
                StartScrollAnimIfNeeded();
                Invalidate();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                int idx = HitRowIndex(e.Location);
                int capturedPressed = pressedIndex;
                pressedIndex = -1;
                if (idx >= 0 && idx == capturedPressed && menuItems[idx] != null && !menuItems[idx].HasSubmenu)
                {
                    ExecuteRow(idx);
                }
                else
                {
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            PaintMenuSurface(
                g, menuItems, layout, pal, dpi,
                scroll, GetScrollTrackRect(),
                hoveredIndex, pressedIndex, activeChildRowIndex,
                fItem, fItemBold, fHeader, fHint, sfLeft, sfRight);

            using (Pen borderPen = new Pen(pal.Hairline, 1.0f))
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
        }

        static void PaintMenuSurface(
            Graphics g,
            List<TactileMenuItem> items,
            MenuLayout lay,
            WarmPalette p,
            float d,
            TactileScrollState sc,
            Rectangle trackRect,
            int hovIdx,
            int pressIdx,
            int openSubIdx,
            Font fItem,
            Font fItemBold,
            Font fHeader,
            Font fHint,
            StringFormat sfLeft,
            StringFormat sfRight)
        {
            using (SolidBrush bg = new SolidBrush(p.Surface))
                g.FillRectangle(bg, 0, 0, lay.Width, lay.Height);

            int contentRight = lay.Width - lay.ScrollGutter;
            int pillX = lay.PadX;
            int pillW = Math.Max(16, contentRight - lay.PadX * 2);
            float pillRad = 8f * d;
            int offY = sc != null ? sc.OffsetPx : 0;

            GraphicsState clipState = g.Save();
            g.SetClip(new Rectangle(1, 1, Math.Max(1, lay.Width - 2), Math.Max(1, lay.Height - 2)), CombineMode.Intersect);

            for (int i = 0; i < items.Count; i++)
            {
                TactileMenuItem it = items[i];
                int rowTop = lay.RowTops[i] - offY;
                int rowH = lay.RowHeights[i];
                if (rowTop + rowH < -2 || rowTop > lay.Height + 2) continue;

                if (it == null || it.IsSeparator)
                {
                    int sepY = rowTop + rowH / 2;
                    int sepInset = ScalePx(12, d);
                    using (Pen sp = new Pen(Color.FromArgb(185, p.Hairline), 1.0f))
                        g.DrawLine(sp, sepInset, sepY, contentRight - sepInset, sepY);
                    continue;
                }

                if (it.IsSectionHeader)
                {
                    int hx = pillX + ScalePx(12, d);
                    int headerTop = rowTop + Math.Max(0, rowH - ScalePx(20, d));
                    RectangleF hr = new RectangleF(hx, headerTop, Math.Max(10f, contentRight - hx - lay.PadX), ScalePx(18, d));
                    using (SolidBrush hb = new SolidBrush(p.Muted))
                        g.DrawString(it.Text ?? "", fHeader, hb, hr, sfLeft);
                    continue;
                }

                bool isHov = (i == hovIdx || i == openSubIdx) && it.IsEnabled;
                bool isPress = (i == pressIdx) && isHov;
                RectangleF pillR = new RectangleF(pillX, rowTop + 1f, pillW, Math.Max(10f, rowH - 2f));

                if (isHov)
                {
                    Color hoverFill;
                    if (it.IsDanger)
                        hoverFill = isPress ? Color.FromArgb(250, 228, 224) : Color.FromArgb(253, 240, 238);
                    else
                        hoverFill = isPress ? Color.FromArgb(24, 24, 20, 16) : Color.FromArgb(14, 24, 20, 16);

                    using (GraphicsPath gp = UiPaint.MakeRoundRect(pillR, pillRad))
                    using (SolidBrush br = new SolidBrush(hoverFill))
                        g.FillPath(br, gp);
                }

                float leftCursor = pillR.Left + ScalePx(11, d);
                if (it.Icon != null)
                {
                    float iconSz = 22f * d;
                    RectangleF iconR = new RectangleF(leftCursor, rowTop + (rowH - iconSz) * 0.5f, iconSz, iconSz);
                    DrawCircularMenuIcon(g, it.Icon, iconR, p, it.IsEnabled);
                    leftCursor = iconR.Right + ScalePx(9, d);
                }

                float rightCursor = pillR.Right - ScalePx(11, d);
                if (it.HasSubmenu)
                {
                    float cx = pillR.Right - ScalePx(12, d);
                    float cy = rowTop + rowH * 0.5f;
                    Color chevCol = !it.IsEnabled ? Color.FromArgb(120, p.Muted) : (isHov ? p.SubText : p.Muted);
                    UiPaint.DrawVectorChevronRight(g, cx, cy, 4.3f * d, chevCol, 1.55f * d);
                    rightCursor = pillR.Right - ScalePx(24, d);
                }
                else if (it.IsChecked)
                {
                    float cx = pillR.Right - ScalePx(13, d);
                    float cy = rowTop + rowH * 0.5f;
                    Color chkCol = it.IsEnabled ? p.Accent : Color.FromArgb(130, p.Muted);
                    UiPaint.DrawVectorCheckmark(g, cx, cy, 4.6f * d, chkCol, 1.85f * d);
                    rightCursor = pillR.Right - ScalePx(26, d);
                }
                else if (lay.ReserveRightBadge)
                {
                    rightCursor = pillR.Right - ScalePx(22, d);
                }

                if (!string.IsNullOrEmpty(it.RightHint))
                {
                    Font hintFont = MenuHintFont(it.RightHint, fHint);
                    SizeF hSz = g.MeasureString(it.RightHint, hintFont, 400, StringFormat.GenericTypographic);
                    float hintW = Math.Min(Math.Max(20f, hSz.Width + ScalePx(8, d)), Math.Max(20f, (rightCursor - leftCursor) * 0.48f));
                    RectangleF hintR = new RectangleF(rightCursor - hintW, rowTop, hintW, rowH);
                    Color hintCol = !it.IsEnabled ? Color.FromArgb(120, p.Muted) : p.Muted;
                    using (SolidBrush hbr = new SolidBrush(hintCol))
                        g.DrawString(it.RightHint, hintFont, hbr, hintR, sfRight);
                    rightCursor = hintR.Left - ScalePx(8, d);
                }

                Color textCol;
                if (!it.IsEnabled)
                    textCol = p.Muted;
                else if (it.IsDanger)
                    textCol = p.Danger;
                else
                    textCol = p.Text;

                Font textFont = (it.Bold || it.IsChecked) ? fItemBold : fItem;
                RectangleF textR = new RectangleF(leftCursor, rowTop, Math.Max(10f, rightCursor - leftCursor), rowH);
                using (SolidBrush tb = new SolidBrush(textCol))
                    g.DrawString(it.Text ?? "", textFont, tb, textR, sfLeft);
            }

            if (lay.Scrollable && sc != null)
            {
                Rectangle featherRect = new Rectangle(1, 1, Math.Max(1, contentRight - 2), Math.Max(1, lay.Height - 2));
                UiPaint.DrawPorcelainEdgeFeathers(
                    g, featherRect, p.Surface, 8f * d,
                    sc.Offset > 1f,
                    sc.Offset < sc.MaxOffset - 1f);
            }

            g.Restore(clipState);

            if (lay.Scrollable && sc != null)
                sc.Paint(g, trackRect, p, d);
        }

        internal static void DrawCircularMenuIcon(Graphics g, Image img, RectangleF iconRect, WarmPalette p, bool enabled)
        {
            if (img == null || iconRect.Width < 4f || iconRect.Height < 4f) return;

            Color badgeBg = UiPaint.Blend(p.WindowBg, p.Surface, 0.45f);
            using (SolidBrush bg = new SolidBrush(badgeBg))
                g.FillEllipse(bg, iconRect);

            GraphicsState saved = g.Save();
            using (GraphicsPath circle = new GraphicsPath())
            {
                circle.AddEllipse(iconRect);
                g.SetClip(circle, CombineMode.Intersect);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.CompositingQuality = CompositingQuality.HighQuality;

                float availW = Math.Max(2f, iconRect.Width);
                float availH = Math.Max(2f, iconRect.Height);
                float imgW = Math.Max(1f, img.Width);
                float imgH = Math.Max(1f, img.Height);
                float ratio = Math.Min(availW / imgW, availH / imgH);
                float dw = imgW * ratio;
                float dh = imgH * ratio;
                RectangleF dst = new RectangleF(
                    iconRect.X + (iconRect.Width - dw) * 0.5f,
                    iconRect.Y + (iconRect.Height - dh) * 0.5f,
                    dw, dh);

                if (enabled)
                {
                    g.DrawImage(img, dst);
                }
                else
                {
                    using (ImageAttributes ia = new ImageAttributes())
                    {
                        ColorMatrix cm = new ColorMatrix();
                        cm.Matrix33 = 0.42f;
                        ia.SetColorMatrix(cm);
                        Rectangle dstI = Rectangle.Round(dst);
                        g.DrawImage(img, dstI, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, ia);
                    }
                }
            }
            g.Restore(saved);

            using (Pen ring = new Pen(Color.FromArgb(enabled ? 185 : 115, p.Hairline), 0.9f))
                g.DrawEllipse(ring, iconRect);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (activeRoot == this) activeRoot = null;
                if (watchedOwner != null && ownerDisposedHandler != null)
                {
                    try { watchedOwner.Disposed -= ownerDisposedHandler; } catch { }
                    watchedOwner = null;
                    ownerDisposedHandler = null;
                }
                hoverSubmenuTimer.Stop();
                hoverSubmenuTimer.Dispose();
                closeSubmenuTimer.Stop();
                closeSubmenuTimer.Dispose();
                scrollTimer.Stop();
                scrollTimer.Dispose();
                sfLeft.Dispose();
                sfRight.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Tactile daylight paper container card for hosting RichTextBox / ListBox cleanly.
    internal sealed class RoundCardBox : Panel
    {
        public float CornerRadius = 14f;
        public int Pad = 10;
        public bool IsDark = false;
        public Color FillColor = WarmPalette.Default.Surface;
        public Color BorderColor = WarmPalette.Default.Hairline;

        Control hosted;

        public RoundCardBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        public void Host(Control child)
        {
            hosted = child;
            Controls.Add(child);
            LayoutHosted();
        }

        public void ApplyPalette(WarmPalette pal)
        {
            ApplyTheme(false, pal.Surface, pal.Hairline);
        }

        public void ApplyTheme(bool dark, Color fill, Color border)
        {
            IsDark = false;
            FillColor = fill;
            BorderColor = border;
            if (hosted != null) hosted.BackColor = fill;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutHosted();
        }

        public void LayoutHosted()
        {
            if (hosted == null) return;
            int p = Math.Max(4, Pad);
            int height = Math.Max(10, Height - p * 2);
            TextBox text = hosted as TextBox;
            int top = p;
            if (text != null && text.Multiline)
            {
                height = UiFonts.WholeRows(text, height);
                // 预留卡片底部阴影，整行显示后均分剩下的上下留白。
                top = Math.Max(4, (Height - 4 - height) / 2);
            }
            hosted.SetBounds(p, top, Math.Max(10, Width - p * 2), height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle cardRect = (Width >= 24 && Height >= 24)
                ? new Rectangle(1, 0, Width - 2, Height - 4)
                : ClientRectangle;
            UiPaint.FillSoftSurface(e.Graphics, cardRect, CornerRadius, FillColor, BorderColor, BorderColor, false, false);
        }
    }

    // Custom tactile porcelain pet picker button (circular 3D avatar + bold name + right vector chevron)
    // powered by TactilePopupMenu.ShowBelow(...) — zero native ComboBox!
    internal sealed class TactilePetPickerButton : Control
    {
        readonly WarmPalette pal;
        readonly float uiScale;
        readonly List<PetSpec> pets;
        readonly Func<PetSpec, Image> getThumb;
        readonly Font fName;
        readonly Font fSub;
        readonly StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        int selectedIndex;
        bool hovered;
        bool menuOpen;
        int lastMenuCloseTick;
        bool hasDeactivateMenuClose;

        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (pets.Count == 0) { selectedIndex = -1; return; }
                int clamped = Math.Max(0, Math.Min(pets.Count - 1, value));
                if (clamped != selectedIndex)
                {
                    selectedIndex = clamped;
                    Invalidate();
                    EventHandler cb = SelectedIndexChanged;
                    if (cb != null) cb(this, EventArgs.Empty);
                }
                else
                {
                    Invalidate();
                }
            }
        }

        public PetSpec SelectedPet
        {
            get { return (selectedIndex >= 0 && selectedIndex < pets.Count) ? pets[selectedIndex] : null; }
        }

        public TactilePetPickerButton(WarmPalette palette, float dpiScale, List<PetSpec> petList, Func<PetSpec, Image> thumbProvider, int initialIndex)
        {
            pal = palette ?? WarmPalette.Default;
            uiScale = TactileModalForm.NormalizeDpi(dpiScale);
            pets = (petList != null && petList.Count > 0) ? petList : new List<PetSpec>(PetSpec.BuiltIn);
            getThumb = thumbProvider;
            selectedIndex = Math.Max(0, Math.Min(pets.Count - 1, initialIndex));

            fName = UiFonts.Medium(15f * uiScale);
            fSub = UiFonts.GetPx(12.0f * uiScale, FontStyle.Regular);

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = fName;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            if (menuOpen)
            {
                TactilePopupMenu.CloseActive();
                return;
            }
            if (hasDeactivateMenuClose && unchecked((uint)(Environment.TickCount - lastMenuCloseTick)) < 200u)
                return;
            Capture = false;
            OpenMenu();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Down)
            {
                e.SuppressKeyPress = true;
                OpenMenu();
            }
        }

        public void OpenMenu()
        {
            if (pets.Count == 0) return;
            hasDeactivateMenuClose = false;

            List<TactileMenuItem> items = new List<TactileMenuItem>(pets.Count + 1);
            items.Add(TactileMenuItem.Header(I18n.T("选择专属桌宠外形", "Choose a pet")));
            for (int i = 0; i < pets.Count; i++)
            {
                int capturedIdx = i;
                PetSpec spec = pets[i];
                if (spec == null) continue;
                Image thumb = SafeGetThumb(spec);
                string label = !string.IsNullOrEmpty(spec.NameZh) ? spec.NameZh : (spec.NameEn ?? spec.Id ?? I18n.T("桌宠", "Pet"));
                string sub = !string.IsNullOrEmpty(spec.SubtitleZh) ? spec.SubtitleZh : null;
                items.Add(TactileMenuItem.Action(
                    label,
                    delegate
                    {
                        SelectedIndex = capturedIdx;
                    },
                    isChecked: (i == selectedIndex),
                    icon: thumb,
                    rightHint: sub,
                    isEnabled: true,
                    isDanger: false,
                    bold: (i == selectedIndex)));
            }

            menuOpen = true;
            Invalidate();

            Rectangle anchor = RectangleToScreen(ClientRectangle);
            TactilePopupMenu pop = TactilePopupMenu.ShowBelow(this, anchor, items, pal, uiScale, Width);
            if (pop != null)
            {
                pop.FormClosed += delegate
                {
                    if (pop.ClosedByDeactivate)
                    {
                        lastMenuCloseTick = Environment.TickCount;
                        hasDeactivateMenuClose = true;
                    }
                    menuOpen = false;
                    if (!IsDisposed) Invalidate();
                };
            }
            else
            {
                menuOpen = false;
                Invalidate();
            }
        }

        Image SafeGetThumb(PetSpec spec)
        {
            if (spec == null || getThumb == null) return null;
            try { return getThumb(spec); }
            catch { return null; }
        }

        static Color RgbFromInt(int rgb)
        {
            return Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintPicker(e.Graphics, ClientRectangle);
        }

        internal void PaintPicker(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            float rad = 11f * uiScale;
            UiPaint.FillTactileInputWell(g, bounds, rad, pal.Surface, pal.Hairline, pal.Accent, menuOpen || Focused, hovered);

            PetSpec pet = SelectedPet;
            float avatarDiam = Math.Max(18f, Math.Min(30f * uiScale, bounds.Height - 12f * uiScale));
            float avatarX = bounds.X + 11f * uiScale;
            float avatarY = bounds.Y + (bounds.Height - avatarDiam) * 0.5f;
            RectangleF avatarR = new RectangleF(avatarX, avatarY, avatarDiam, avatarDiam);

            Image thumb = SafeGetThumb(pet);
            if (thumb != null)
            {
                TactilePopupMenu.DrawCircularMenuIcon(g, thumb, avatarR, pal, Enabled);
            }
            else
            {
                Color fallbackTint = (pet != null && pet.BodyBase != 0)
                    ? RgbFromInt(pet.BodyBase)
                    : UiPaint.Blend(pal.AccentSoft, pal.Accent, 0.35f);
                using (SolidBrush fb = new SolidBrush(UiPaint.Blend(fallbackTint, Color.White, 0.28f)))
                    g.FillEllipse(fb, avatarR);
                using (Pen ring = new Pen(Color.FromArgb(185, pal.Hairline), 1.0f))
                    g.DrawEllipse(ring, avatarR);
            }

            float textLeft = avatarR.Right + 10f * uiScale;
            float chevronAreaW = 34f * uiScale;
            float textRight = bounds.Right - chevronAreaW;
            float availW = Math.Max(20f, textRight - textLeft);

            string name = (pet != null && !string.IsNullOrEmpty(pet.NameZh))
                ? pet.NameZh
                : ((pet != null && !string.IsNullOrEmpty(pet.NameEn)) ? pet.NameEn : I18n.T("默认桌宠", "Default pet"));
            string sub = (pet != null && !string.IsNullOrEmpty(pet.SubtitleZh)) ? pet.SubtitleZh : "";

            SizeF nameSz = g.MeasureString(name, fName, new SizeF(availW, bounds.Height), sfLeft);
            float nameW = Math.Min(availW, (float)Math.Ceiling(nameSz.Width) + 4f * uiScale);
            RectangleF nameR = new RectangleF(textLeft, bounds.Y, nameW, bounds.Height);
            using (SolidBrush nb = new SolidBrush(pal.Text))
                g.DrawString(name, fName, nb, nameR, sfLeft);

            float remW = textRight - (nameR.Right + 6f * uiScale);
            if (!string.IsNullOrEmpty(sub) && remW >= 54f * uiScale)
            {
                RectangleF subR = new RectangleF(nameR.Right + 6f * uiScale, bounds.Y + 0.5f * uiScale, remW, bounds.Height);
                using (SolidBrush sb = new SolidBrush(pal.Muted))
                    g.DrawString(sub, fSub, sb, subR, sfLeft);
            }

            float cx = bounds.Right - 18f * uiScale;
            float cy = bounds.Y + bounds.Height * 0.5f;
            UiPaint.DrawVectorChevronDown(g, cx, cy, 4.6f * uiScale, menuOpen ? pal.Accent : pal.SubText, 1.65f * uiScale);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sfLeft.Dispose();
            base.Dispose(disposing);
        }
    }

    // Museum-grade 100% HiDPI-scaled porcelain modal dialog base (AutoScaleMode.None + UiFonts.GetPx everywhere).
    // Eliminates all raw WinForms Form/ComboBox/Button/MessageBox DPI mismatches at the root cause.
    internal class TactileModalForm : Form
    {
        protected struct PaintedLabelSlot
        {
            public Rectangle Rect;
            public string Text;
            public Font Font;
            public Color Color;
            public bool Wrap;
        }

        protected readonly WarmPalette pal;
        protected readonly float uiScale;
        protected readonly Font fTitle;
        protected readonly Font fSubtitle;
        protected readonly Font fFieldLabel;
        protected readonly Font fInput;
        protected readonly Font fBody;
        protected readonly Font fBtn;
        protected readonly Font fBtnBold;

        protected readonly StringFormat sfLeftNoWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        protected readonly StringFormat sfLeftWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisWord };

        protected string DialogTitle = "";
        protected bool ShowDangerBadge;
        protected int HeaderHeightPx;
        protected int FooterHeightPx;
        protected int FooterTopPx;
        protected Rectangle TitleRect;
        protected Rectangle DangerBadgeRect;
        protected Rectangle CloseBtnRect;
        protected readonly List<PaintedLabelSlot> PaintedLabels = new List<PaintedLabelSlot>();
        protected readonly List<Control> BodyControls = new List<Control>();
        protected readonly List<Control> FooterControls = new List<Control>();
        protected Action PrimarySubmitAction;

        bool closeHovered;
        bool closePressed;
        bool draggingHeader;
        Point dragStartCursor;
        Point dragStartForm;
        IWin32Window modalOwner;
        bool hasVisibleOwner;
        internal static bool ProtectCaptures;
        static readonly List<TactileModalForm> dialogs = new List<TactileModalForm>();
        internal static bool DialogOpen { get { return dialogs.Count > 0; } }

        [DllImport("user32.dll")]
        static extern bool ShowOwnedPopups(IntPtr owner, bool visible);

        // 只隐藏顶层窗口会露出编辑器。由系统一起收起从属窗口，保留模态循环和未保存文字。
        internal static void CoverDialogs(bool hide)
        {
            TactileModalForm[] views = dialogs.ToArray();
            if (hide) Array.Reverse(views);
            foreach (TactileModalForm view in views)
            {
                if (view.IsDisposed || !view.IsHandleCreated) continue;
                Control owner = view.modalOwner as Control;
                Form host = owner == null ? null : owner.FindForm();
                if (!view.hasVisibleOwner || host == null || host.IsDisposed || !host.IsHandleCreated)
                {
                    if (hide && view.Visible) view.CancelAndClose();
                    continue;
                }
                if (hide)
                {
                    view.coveredByBoss = view.Visible;
                    if (view.coveredByBoss && !ShowOwnedPopups(host.Handle, false)) view.CancelAndClose();
                }
                else if (view.coveredByBoss)
                {
                    view.coveredByBoss = false;
                    if (!host.Visible && !host.Modal) host.Show();
                    ShowOwnedPopups(host.Handle, true);
                }
            }
        }
        bool coveredByBoss;

        public TactileModalForm(WarmPalette palette, float dpiScale, string title)
        {
            pal = palette ?? WarmPalette.Default;
            uiScale = NormalizeDpi(dpiScale);
            DialogTitle = title ?? "";

            fTitle = UiFonts.Heading(uiScale);
            fSubtitle = UiFonts.GetPx(12.5f * uiScale, FontStyle.Regular);
            fFieldLabel = UiFonts.ActionText(uiScale);
            fInput = UiFonts.GetPx(15.5f * uiScale, FontStyle.Regular);
            fBody = UiFonts.GetPx(14.5f * uiScale, FontStyle.Regular);
            fBtn = UiFonts.GetPx(14.0f * uiScale, FontStyle.Regular);
            fBtnBold = UiFonts.ActionText(uiScale);

            // CRITICAL HiDPI RULE: disable WinForms implicit font-based auto-scaling forever!
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            BackColor = pal.Surface;
            ForeColor = pal.Text;
            Font = fBody;
            Text = DialogTitle;

            HeaderHeightPx = S(56);
            FooterHeightPx = S(64);
        }

        internal static float NormalizeDpi(float dpiScale)
        {
            if (dpiScale <= 0f || float.IsNaN(dpiScale) || float.IsInfinity(dpiScale)) return 1.0f;
            return Math.Max(0.75f, Math.Min(3.0f, dpiScale));
        }

        protected int S(int px)
        {
            return Math.Max(1, (int)Math.Round(px * uiScale));
        }

        protected int S0(int px)
        {
            return (int)Math.Round(px * uiScale);
        }

        protected float Sf(float px)
        {
            return px * uiScale;
        }

        protected void ConfigureDialogSize(int widthPx, int heightPx)
        {
            int w = Math.Max(S(260), widthPx);
            int h = Math.Max(HeaderHeightPx + FooterHeightPx + S(48), heightPx);
            ClientSize = new Size(w, h);
            FooterTopPx = h - FooterHeightPx;

            int closeSz = S(28);
            int closeX = w - S(16) - closeSz;
            int closeY = (HeaderHeightPx - closeSz) / 2;
            CloseBtnRect = new Rectangle(closeX, closeY, closeSz, closeSz);

            int titleX = S(24);
            if (ShowDangerBadge)
            {
                int badgeSz = S(20);
                DangerBadgeRect = new Rectangle(titleX, (HeaderHeightPx - badgeSz) / 2, badgeSz, badgeSz);
                titleX = DangerBadgeRect.Right + S(9);
            }
            else
            {
                DangerBadgeRect = Rectangle.Empty;
            }
            int titleW = Math.Max(S(40), CloseBtnRect.Left - titleX - S(10));
            int titleH = S(28);
            TitleRect = new Rectangle(titleX, (HeaderHeightPx - titleH) / 2, titleW, titleH);
        }

        protected void AddPaintedLabel(Rectangle rect, string text, Font font, Color color, bool wrap)
        {
            PaintedLabelSlot slot = new PaintedLabelSlot();
            slot.Rect = rect;
            slot.Text = text ?? "";
            slot.Font = font ?? fBody;
            slot.Color = color;
            slot.Wrap = wrap;
            PaintedLabels.Add(slot);
        }

        protected void AddBodyControl(Control ctrl)
        {
            if (ctrl == null) return;
            BodyControls.Add(ctrl);
            Controls.Add(ctrl);
        }

        protected PillButton CreateDialogButton(string text, PillVariant variant, bool bold, bool isDangerPrimary)
        {
            PillButton btn = new PillButton();
            btn.Text = text ?? "";
            btn.Variant = variant;
            btn.CornerRadius = Sf(10f);
            btn.Font = bold ? fBtnBold : fBtn;
            btn.TabStop = true;
            if (isDangerPrimary)
            {
                btn.ApplyTheme(false, pal.Surface, pal.Danger, pal.Danger, pal.AccentSoft, pal.Text, Color.White, pal.SubText);
            }
            else
            {
                btn.ApplyPalette(pal);
            }
            FooterControls.Add(btn);
            Controls.Add(btn);
            return btn;
        }

        protected int MeasureButtonWidth(string text, Font font, int minLogicalPx)
        {
            int minW = S(minLogicalPx);
            if (string.IsNullOrEmpty(text)) return minW;
            SizeF sz = MeasureTextSingleLine(text, font ?? fBtn);
            int pad = S(34);
            return Math.Max(minW, (int)Math.Ceiling(sz.Width) + pad);
        }

        protected static SizeF MeasureTextSingleLine(string text, Font font)
        {
            if (string.IsNullOrEmpty(text)) return new SizeF(0f, font != null ? font.Height : 14f);
            using (Bitmap bmp = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (StringFormat fmt = new StringFormat { FormatFlags = StringFormatFlags.NoWrap })
            {
                g.TextRenderingHint = UiFonts.Rendering;
                return g.MeasureString(text, font, 4000, fmt);
            }
        }

        protected SizeF MeasureWrappedText(string text, Font font, int maxWidthPx)
        {
            string normalized = NormalizeNewlines(text);
            if (string.IsNullOrEmpty(normalized))
                return new SizeF(0f, Math.Max(S(22), font != null ? font.Height : S(22)));

            using (Bitmap bmp = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.TextRenderingHint = UiFonts.Rendering;
                SizeF sz = g.MeasureString(normalized, font, new SizeF(Math.Max(S(40), maxWidthPx), 4000f), sfLeftWrap);
                return new SizeF(sz.Width, sz.Height + S(4));
            }
        }

        protected static string NormalizeNewlines(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        public DialogResult ShowModal(IWin32Window owner)
        {
            modalOwner = owner;
            Control ownerCtrl = owner as Control;
            hasVisibleOwner = (ownerCtrl != null && !ownerCtrl.IsDisposed && ownerCtrl.Visible && ownerCtrl.Width > 0 && ownerCtrl.Height > 0);
            StartPosition = hasVisibleOwner ? FormStartPosition.CenterParent : FormStartPosition.Manual;
            if (!hasVisibleOwner)
            {
                PositionCenteredOnCurrentMonitor();
            }
            dialogs.Add(this);
            try { return hasVisibleOwner ? ShowDialog(ownerCtrl) : ShowDialog(); }
            finally { dialogs.Remove(this); }
        }

        void PositionCenteredOnCurrentMonitor()
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (wa.Height - Height) / 2;
            Location = ClampToWorkArea(x, y, wa);
        }

        Point ClampToWorkArea(int x, int y, Rectangle wa)
        {
            int margin = S(10);
            int maxX = Math.Max(wa.Left + margin, wa.Right - Width - margin);
            int maxY = Math.Max(wa.Top + margin, wa.Bottom - Height - margin);
            int cx = Math.Max(wa.Left + margin, Math.Min(maxX, x));
            int cy = Math.Max(wa.Top + margin, Math.Min(maxY, y));
            return new Point(cx, cy);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Control ownerCtrl = modalOwner as Control;
            if (hasVisibleOwner && ownerCtrl != null && !ownerCtrl.IsDisposed && ownerCtrl.Visible)
            {
                Rectangle ownerRect = ownerCtrl.RectangleToScreen(ownerCtrl.ClientRectangle);
                Rectangle wa = Screen.FromRectangle(ownerRect).WorkingArea;
                int x = ownerRect.Left + (ownerRect.Width - Width) / 2;
                int y = ownerRect.Top + (ownerRect.Height - Height) / 2;
                Location = ClampToWorkArea(x, y, wa);
            }
            else
            {
                PositionCenteredOnCurrentMonitor();
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= Win32Ui.CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32Ui.ApplyTactileWindowFrame(Handle);
            Win32Ui.SetWindowBorderColor(Handle, pal.Hairline);
            if (ProtectCaptures) Win32Ui.ApplyStealthAffinity(Handle, true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            TactilePopupMenu.CloseActive();
            RoundDropdown.CloseActive();
            base.OnFormClosing(e);
        }

        protected void CancelAndClose()
        {
            TactilePopupMenu.CloseActive();
            RoundDropdown.CloseActive();
            DialogResult = DialogResult.Cancel;
            Close();
        }

        protected virtual void TrySubmitPrimary()
        {
            Action act = PrimarySubmitAction;
            if (act != null) act();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key == Keys.Escape)
            {
                CancelAndClose();
                return true;
            }
            if (key == Keys.Enter && (keyData & (Keys.Control | Keys.Alt)) == Keys.None)
            {
                TextBox tb = ActiveControl as TextBox;
                if (tb != null && tb.Multiline)
                    return base.ProcessCmdKey(ref msg, keyData);
                if (ActiveControl is PillButton)
                    return base.ProcessCmdKey(ref msg, keyData);
                TrySubmitPrimary();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (CloseBtnRect.Contains(e.Location))
            {
                closePressed = true;
                Invalidate(CloseBtnRect);
                return;
            }
            if (e.Y >= 0 && e.Y < HeaderHeightPx)
            {
                draggingHeader = true;
                dragStartCursor = Cursor.Position;
                dragStartForm = Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (draggingHeader)
            {
                Point cur = Cursor.Position;
                Location = new Point(
                    dragStartForm.X + (cur.X - dragStartCursor.X),
                    dragStartForm.Y + (cur.Y - dragStartCursor.Y));
                return;
            }
            bool nowHover = CloseBtnRect.Contains(e.Location);
            if (nowHover != closeHovered)
            {
                closeHovered = nowHover;
                Cursor = nowHover ? Cursors.Hand : Cursors.Default;
                Invalidate(CloseBtnRect);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (draggingHeader)
            {
                draggingHeader = false;
                return;
            }
            if (closePressed)
            {
                bool hit = CloseBtnRect.Contains(e.Location);
                closePressed = false;
                Invalidate(CloseBtnRect);
                if (hit) CancelAndClose();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (closeHovered || closePressed)
            {
                closeHovered = false;
                closePressed = false;
                Cursor = Cursors.Default;
                Invalidate(CloseBtnRect);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintDialogSurface(e.Graphics, true);
        }

        internal void PaintDialogSurface(Graphics g, bool drawOuterBorder)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            int w = ClientSize.Width;
            int h = ClientSize.Height;

            // 1. Pure porcelain #FFFFFF dialog body
            using (SolidBrush bodyBg = new SolidBrush(pal.Surface))
                g.FillRectangle(bodyBg, 0, 0, w, h);

            // 2. Subtle top header surface + delicate hairline rule
            Color headerBg = UiPaint.Blend(pal.Surface, pal.WindowBg, 0.28f);
            using (SolidBrush hbr = new SolidBrush(headerBg))
                g.FillRectangle(hbr, 0, 0, w, HeaderHeightPx);
            using (Pen hsep = new Pen(Color.FromArgb(145, pal.Hairline), 1.0f))
                g.DrawLine(hsep, 0, HeaderHeightPx, w, HeaderHeightPx);

            // 3. Optional warm-cinnabar alert emblem for danger confirms
            if (ShowDangerBadge && !DangerBadgeRect.IsEmpty)
            {
                RectangleF br = new RectangleF(DangerBadgeRect.X, DangerBadgeRect.Y, DangerBadgeRect.Width, DangerBadgeRect.Height);
                using (SolidBrush softRose = new SolidBrush(Color.FromArgb(253, 236, 234)))
                    g.FillEllipse(softRose, br);
                using (Pen roseRim = new Pen(Color.FromArgb(165, pal.Danger), Math.Max(1.0f, 1.1f * uiScale)))
                    g.DrawEllipse(roseRim, br);
                float cx = br.X + br.Width * 0.5f;
                using (Pen exPen = new Pen(pal.Danger, Math.Max(1.5f, 1.9f * uiScale)))
                {
                    exPen.StartCap = LineCap.Round;
                    exPen.EndCap = LineCap.Round;
                    g.DrawLine(exPen, cx, br.Y + br.Height * 0.27f, cx, br.Y + br.Height * 0.56f);
                }
                float dotD = Math.Max(2.0f, 2.3f * uiScale);
                using (SolidBrush dotBr = new SolidBrush(pal.Danger))
                    g.FillEllipse(dotBr, cx - dotD * 0.5f, br.Y + br.Height * 0.68f, dotD, dotD);
            }

            // 4. 标题使用统一的文字渲染方式。
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(DialogTitle, fTitle, tb, TitleRect, sfLeftNoWrap);

            // 5. Crisp × close circle
            if (!CloseBtnRect.IsEmpty)
            {
                RectangleF cr = new RectangleF(CloseBtnRect.X, CloseBtnRect.Y, CloseBtnRect.Width, CloseBtnRect.Height);
                if (closeHovered || closePressed)
                {
                    int alpha = closePressed ? 28 : 15;
                    using (SolidBrush cbg = new SolidBrush(Color.FromArgb(alpha, pal.ShadowInk)))
                        g.FillEllipse(cbg, cr);
                }
                else
                {
                    using (SolidBrush cbg = new SolidBrush(Color.FromArgb(8, pal.ShadowInk)))
                        g.FillEllipse(cbg, cr);
                }
                float cx = cr.X + cr.Width * 0.5f;
                float cy = cr.Y + cr.Height * 0.5f;
                float arm = Math.Max(3.5f, 4.4f * uiScale);
                Color xCol = (closeHovered || closePressed) ? pal.Text : pal.SubText;
                using (Pen xp = new Pen(xCol, Math.Max(1.3f, 1.55f * uiScale)))
                {
                    xp.StartCap = LineCap.Round;
                    xp.EndCap = LineCap.Round;
                    g.DrawLine(xp, cx - arm, cy - arm, cx + arm, cy + arm);
                    g.DrawLine(xp, cx + arm, cy - arm, cx - arm, cy + arm);
                }
            }

            // 6. Painted labels / subtitles / wrapped body copy
            for (int i = 0; i < PaintedLabels.Count; i++)
            {
                PaintedLabelSlot slot = PaintedLabels[i];
                if (string.IsNullOrEmpty(slot.Text)) continue;
                using (SolidBrush lb = new SolidBrush(slot.Color))
                {
                    g.DrawString(slot.Text, slot.Font, lb, slot.Rect, slot.Wrap ? sfLeftWrap : sfLeftNoWrap);
                }
            }

            // 7. Grounded warm-stone footer tray with crisp top hairline divider
            using (SolidBrush fbg = new SolidBrush(pal.WindowBg))
                g.FillRectangle(fbg, 0, FooterTopPx, w, h - FooterTopPx);
            using (Pen fsep = new Pen(pal.Hairline, 1.0f))
                g.DrawLine(fsep, 0, FooterTopPx, w, FooterTopPx);

            // 8. Crisp 1px outer hairline border
            if (drawOuterBorder)
            {
                using (Pen bp = new Pen(pal.Hairline, 1.0f))
                    g.DrawRectangle(bp, 0, 0, w - 1, h - 1);
            }
        }

        internal void VerifyLayoutGeometry(out bool zeroOverlap, out bool allInsideBounds)
        {
            zeroOverlap = true;
            allInsideBounds = true;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 4 || h <= 4)
            {
                zeroOverlap = false;
                allInsideBounds = false;
                return;
            }

            Rectangle safeClient = new Rectangle(1, 1, w - 2, h - 2);
            List<Rectangle> allRegions = new List<Rectangle>();

            // Header chrome regions
            if (!TitleRect.IsEmpty)
            {
                if (!safeClient.Contains(TitleRect) || TitleRect.Bottom > HeaderHeightPx)
                    allInsideBounds = false;
                allRegions.Add(TitleRect);
            }
            if (!DangerBadgeRect.IsEmpty)
            {
                if (!safeClient.Contains(DangerBadgeRect) || DangerBadgeRect.Bottom > HeaderHeightPx)
                    allInsideBounds = false;
                allRegions.Add(DangerBadgeRect);
            }
            if (!CloseBtnRect.IsEmpty)
            {
                if (!safeClient.Contains(CloseBtnRect) || CloseBtnRect.Bottom > HeaderHeightPx)
                    allInsideBounds = false;
                allRegions.Add(CloseBtnRect);
            }

            // Painted body labels / subtitles / wrapped messages
            for (int i = 0; i < PaintedLabels.Count; i++)
            {
                Rectangle r = PaintedLabels[i].Rect;
                if (r.Width <= 0 || r.Height <= 0 || !safeClient.Contains(r) || r.Top <= HeaderHeightPx || r.Bottom >= FooterTopPx)
                    allInsideBounds = false;
                allRegions.Add(r);
            }

            // Body controls (do NOT check Control.Visible on an unshown Form, as WinForms inherits parent Form.Visible == false!)
            for (int i = 0; i < BodyControls.Count; i++)
            {
                Control c = BodyControls[i];
                if (c == null || c.IsDisposed) continue;
                Rectangle r = c.Bounds;
                if (r.Width <= 0 || r.Height <= 0 || !safeClient.Contains(r) || r.Top <= HeaderHeightPx || r.Bottom >= FooterTopPx)
                    allInsideBounds = false;
                RoundInputBox ib = c as RoundInputBox;
                if (ib != null)
                {
                    Rectangle ir = ib.Inner.Bounds;
                    if (ir.Width <= 0 || ir.Height <= 0 || ir.Left < 0 || ir.Top < 0 || ir.Right > ib.Width || ir.Bottom > ib.Height)
                        allInsideBounds = false;
                }
                allRegions.Add(r);
            }

            // Footer buttons
            if (FooterControls.Count == 0)
                allInsideBounds = false;
            for (int i = 0; i < FooterControls.Count; i++)
            {
                Control c = FooterControls[i];
                if (c == null || c.IsDisposed) continue;
                Rectangle r = c.Bounds;
                if (r.Width <= 0 || r.Height <= 0 || !safeClient.Contains(r) || r.Top <= FooterTopPx || r.Bottom > h - 1)
                    allInsideBounds = false;
                PillButton pb = c as PillButton;
                if (pb != null && !string.IsNullOrEmpty(pb.Text))
                {
                    SizeF tsz = MeasureTextSingleLine(pb.Text, pb.Font);
                    if (pb.Width < (int)Math.Ceiling(tsz.Width) + S(12) || pb.Height < (int)Math.Ceiling(tsz.Height) + S(6))
                        allInsideBounds = false;
                }
                allRegions.Add(r);
            }

            // Pairwise zero-overlap verification across ALL controls and painted labels
            for (int i = 0; i < allRegions.Count; i++)
            {
                for (int j = i + 1; j < allRegions.Count; j++)
                {
                    if (allRegions[i].IntersectsWith(allRegions[j]))
                    {
                        zeroOverlap = false;
                        return;
                    }
                }
            }
        }

        // Headless high-DPI specimen renderer matching live OnPaint + child controls with zero HWND creation.
        internal Bitmap RenderToPreviewBitmap()
        {
            int padSide = S(22);
            int padTop = S(18);
            int padBot = S(28);
            int cardW = ClientSize.Width;
            int cardH = ClientSize.Height;
            int bmpW = cardW + padSide * 2;
            int bmpH = cardH + padTop + padBot;
            float cardRad = 11f * uiScale;

            Bitmap bmp = new Bitmap(bmpW, bmpH, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = UiFonts.Rendering;
                g.Clear(pal.WindowBg);

                RectangleF cardRect = new RectangleF(padSide, padTop, cardW, cardH);
                Color shadowInk = Color.FromArgb(24, 20, 16);

                // Multi-stage Apple floating modal shadow
                using (GraphicsPath sh3 = UiPaint.MakeRoundRect(new RectangleF(cardRect.X - 4f * uiScale, cardRect.Y + 14f * uiScale, cardRect.Width + 8f * uiScale, cardRect.Height), cardRad + 4f * uiScale))
                using (SolidBrush b3 = new SolidBrush(Color.FromArgb(9, shadowInk)))
                    g.FillPath(b3, sh3);
                using (GraphicsPath sh2 = UiPaint.MakeRoundRect(new RectangleF(cardRect.X - 1.8f * uiScale, cardRect.Y + 7f * uiScale, cardRect.Width + 3.6f * uiScale, cardRect.Height), cardRad + 1.8f * uiScale))
                using (SolidBrush b2 = new SolidBrush(Color.FromArgb(14, shadowInk)))
                    g.FillPath(b2, sh2);
                using (GraphicsPath sh1 = UiPaint.MakeRoundRect(new RectangleF(cardRect.X - 0.6f * uiScale, cardRect.Y + 2.5f * uiScale, cardRect.Width + 1.2f * uiScale, cardRect.Height), cardRad + 0.6f * uiScale))
                using (SolidBrush b1 = new SolidBrush(Color.FromArgb(19, shadowInk)))
                    g.FillPath(b1, sh1);
                using (GraphicsPath sh0 = UiPaint.MakeRoundRect(new RectangleF(cardRect.X, cardRect.Y + 1f * uiScale, cardRect.Width, cardRect.Height), cardRad))
                using (SolidBrush b0 = new SolidBrush(Color.FromArgb(14, shadowInk)))
                    g.FillPath(b0, sh0);

                using (GraphicsPath clipGp = UiPaint.MakeRoundRect(cardRect, cardRad))
                {
                    GraphicsState saved = g.Save();
                    g.SetClip(clipGp, CombineMode.Intersect);
                    g.TranslateTransform(padSide, padTop);

                    PaintDialogSurface(g, false);

                    bool highlightedFirstInput = false;
                    for (int i = 0; i < Controls.Count; i++)
                    {
                        Control c = Controls[i];
                        if (c == null || c.IsDisposed) continue;
                        GraphicsState cs = g.Save();
                        g.TranslateTransform(c.Left, c.Top);

                        RoundInputBox ib = c as RoundInputBox;
                        if (ib != null)
                        {
                            ib.PaintPreview(g, !highlightedFirstInput);
                            highlightedFirstInput = true;
                        }
                        else
                        {
                            TactilePetPickerButton picker = c as TactilePetPickerButton;
                            if (picker != null)
                            {
                                picker.PaintPicker(g, new Rectangle(0, 0, picker.Width, picker.Height));
                            }
                            else
                            {
                                PillButton pb = c as PillButton;
                                if (pb != null)
                                    pb.PaintSurface(g);
                            }
                        }
                        g.Restore(cs);
                    }

                    g.Restore(saved);

                    using (Pen bp = new Pen(Color.FromArgb(230, pal.Hairline), 1.0f))
                        g.DrawPath(bp, clipGp);
                }
            }
            return bmp;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                sfLeftNoWrap.Dispose();
                sfLeftWrap.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Unified HiDPI porcelain dialog system replacing every raw WinForms Form, ComboBox, Button, and MessageBox.
    internal static class TactileDialog
    {
        sealed class CreateLeaderDialog : TactileModalForm
        {
            readonly RoundInputBox boxName;
            readonly RoundInputBox boxRole;
            readonly TactilePetPickerButton pickerPet;
            readonly PillButton btnCancel;
            readonly PillButton btnOk;

            public bool Confirmed;
            public string ResultName = "";
            public string ResultRole = "";
            public string ResultPetId = "";

            public CreateLeaderDialog(WarmPalette pal, float dpi, List<PetSpec> pets, Func<PetSpec, Image> getThumb, int initialPetIndex)
                : base(pal, dpi, I18n.T("添加助手", "Add assistant"))
            {
                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);

                int wCancel = MeasureButtonWidth(I18n.T("取消", "Cancel"), fBtn, 96);
                int wOk = MeasureButtonWidth(I18n.T("添加助手", "Add assistant"), fBtnBold, 126);
                int minWForButtons = padX * 2 + wCancel + btnGap + wOk + S(16);
                int dlgW = Math.Max(S(468), minWForButtons);
                int dlgH = S(396);
                ConfigureDialogSize(dlgW, dlgH);

                int contentW = dlgW - padX * 2;
                int inputH = S(40);
                int pickerH = S(46);
                int labelH = S(19);
                int labelGap = S(5);
                int fieldGap = S(12);

                // Subtitle right below the porcelain header bar
                int y = HeaderHeightPx + S(10);
                int subH = S(18);
                AddPaintedLabel(
                    new Rectangle(padX, y, contentW, subH),
                    I18n.T("新助手有独立的对话和记忆，默认停在屏幕边缘。", "Each assistant has its own chats and memory. It starts at the edge."),
                    fSubtitle,
                    pal.SubText,
                    false);
                y += subH + S(11);

                // Field 1: 领导名字
                Color labelInk = UiPaint.Blend(pal.Text, pal.SubText, 0.22f);
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("助手名称", "Name"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                boxName = new RoundInputBox();
                boxName.CornerRadius = Sf(10f);
                boxName.PadX = S(12);
                boxName.PadY = S(6);
                boxName.Font = fInput;
                boxName.ApplyPalette(pal);
                boxName.PlaceholderText = I18n.T("例如：调研总管、写作搭档", "e.g. Researcher, writing partner");
                boxName.RealText = I18n.T("调研总管", "Researcher");
                boxName.SetBounds(padX, y, contentW, inputH);
                AddBodyControl(boxName);
                y += inputH + fieldGap;

                // Field 2: 负责什么活
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("负责什么活", "Role"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                boxRole = new RoundInputBox();
                boxRole.CornerRadius = Sf(10f);
                boxRole.PadX = S(12);
                boxRole.PadY = S(6);
                boxRole.Font = fInput;
                boxRole.ApplyPalette(pal);
                boxRole.PlaceholderText = I18n.T("例如：搜集资料、对比整理并带回清晰结论", "e.g. Compare sources and summarize the findings");
                boxRole.RealText = I18n.T("搜集资料、对比整理并带回清晰结论", "Compare sources and summarize the findings");
                boxRole.SetBounds(padX, y, contentW, inputH);
                AddBodyControl(boxRole);
                y += inputH + fieldGap;

                // Field 3: 专属桌宠外形
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("专属桌宠外形", "Appearance"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                pickerPet = new TactilePetPickerButton(pal, uiScale, pets, getThumb, initialPetIndex);
                pickerPet.SetBounds(padX, y, contentW, pickerH);
                AddBodyControl(pickerPet);

                // Grounded footer tray buttons
                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                btnOk = CreateDialogButton(I18n.T("添加助手", "Add assistant"), PillVariant.Primary, true, false);
                btnOk.SetBounds(dlgW - padX - wOk, btnY, wOk, btnH);

                btnCancel = CreateDialogButton(I18n.T("取消", "Cancel"), PillVariant.Secondary, false, false);
                btnCancel.SetBounds(btnOk.Left - btnGap - wCancel, btnY, wCancel, btnH);

                PrimarySubmitAction = Submit;
                btnOk.Click += delegate { Submit(); };
                btnCancel.Click += delegate { CancelAndClose(); };
                Shown += delegate
                {
                    boxName.FocusEnd();
                    boxName.Inner.SelectAll();
                };
            }

            void Submit()
            {
                string nm = (boxName.RealText ?? "").Trim();
                if (string.IsNullOrEmpty(nm))
                {
                    boxName.FocusEnd();
                    return;
                }
                ResultName = nm;
                ResultRole = (boxRole.RealText ?? "").Trim();
                PetSpec picked = pickerPet.SelectedPet;
                ResultPetId = (picked != null && !string.IsNullOrEmpty(picked.Id)) ? picked.Id : "capy_classic";
                Confirmed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        sealed class EditLeaderDialog : TactileModalForm
        {
            readonly RoundInputBox boxName;
            readonly RoundInputBox boxRole;
            readonly PillButton btnCancel;
            readonly PillButton btnSave;

            public bool Confirmed;
            public string ResultName = "";
            public string ResultRole = "";

            public EditLeaderDialog(WarmPalette pal, float dpi, string currentName, string currentRole)
                : base(pal, dpi, I18n.T("修改名字与职责", "Edit name and role"))
            {
                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);

                int wCancel = MeasureButtonWidth(I18n.T("取消", "Cancel"), fBtn, 92);
                int wSave = MeasureButtonWidth(I18n.T("保存修改", "Save"), fBtnBold, 112);
                int minWForButtons = padX * 2 + wCancel + btnGap + wSave + S(16);
                int dlgW = Math.Max(S(456), minWForButtons);
                int dlgH = S(316);
                ConfigureDialogSize(dlgW, dlgH);

                int contentW = dlgW - padX * 2;
                int inputH = S(40);
                int labelH = S(20);
                int labelGap = S(7);
                Color labelInk = UiPaint.Blend(pal.Text, pal.SubText, 0.22f);

                // Field 1: 领导名字
                int y = HeaderHeightPx + S(20);
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("助手名称", "Name"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                boxName = new RoundInputBox();
                boxName.CornerRadius = Sf(10f);
                boxName.PadX = S(12);
                boxName.PadY = S(6);
                boxName.Font = fInput;
                boxName.ApplyPalette(pal);
                boxName.PlaceholderText = I18n.T("例如：调研总管、财务对账总管", "e.g. Researcher or accountant");
                boxName.RealText = currentName ?? "";
                boxName.SetBounds(padX, y, contentW, inputH);
                AddBodyControl(boxName);
                y += inputH + S(18);

                // Field 2: 岗位职责
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("岗位职责", "Responsibilities"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                boxRole = new RoundInputBox();
                boxRole.CornerRadius = Sf(10f);
                boxRole.PadX = S(12);
                boxRole.PadY = S(6);
                boxRole.Font = fInput;
                boxRole.ApplyPalette(pal);
                boxRole.PlaceholderText = I18n.T("用一句话说清它专门负责什么活", "Describe the assistant's specialty in one line.");
                boxRole.RealText = currentRole ?? "";
                boxRole.SetBounds(padX, y, contentW, inputH);
                AddBodyControl(boxRole);

                // Grounded footer tray buttons
                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                btnSave = CreateDialogButton(I18n.T("保存修改", "Save"), PillVariant.Primary, true, false);
                btnSave.SetBounds(dlgW - padX - wSave, btnY, wSave, btnH);

                btnCancel = CreateDialogButton(I18n.T("取消", "Cancel"), PillVariant.Secondary, false, false);
                btnCancel.SetBounds(btnSave.Left - btnGap - wCancel, btnY, wCancel, btnH);

                PrimarySubmitAction = Submit;
                btnSave.Click += delegate { Submit(); };
                btnCancel.Click += delegate { CancelAndClose(); };
                Shown += delegate { boxName.FocusEnd(); };
            }

            void Submit()
            {
                string nm = (boxName.RealText ?? "").Trim();
                if (string.IsNullOrEmpty(nm))
                {
                    boxName.FocusEnd();
                    return;
                }
                ResultName = nm;
                ResultRole = (boxRole.RealText ?? "").Trim();
                Confirmed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        sealed class ChoiceDialog : TactileModalForm
        {
            public int ChoiceIndex = -1;

            public ChoiceDialog(
                WarmPalette pal,
                float dpi,
                string title,
                string message,
                string primaryLabel,
                string secondaryLabel,
                string cancelLabel)
                : base(pal, dpi, string.IsNullOrEmpty(title) ? I18n.T("请选择", "Choose") : title)
            {
                string pLabel = string.IsNullOrEmpty(primaryLabel) ? I18n.T("确定", "OK") : primaryLabel;
                string sLabel = string.IsNullOrEmpty(secondaryLabel) ? I18n.T("另一个选项", "Other") : secondaryLabel;
                string cLabel = (cancelLabel == null) ? I18n.T("取消", "Cancel") : cancelLabel;
                bool showCancel = !string.IsNullOrEmpty(cLabel);

                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);
                int cancelGap = S(18);

                int wPrimary = MeasureButtonWidth(pLabel, fBtnBold, 108);
                int wSecondary = MeasureButtonWidth(sLabel, fBtn, 104);
                int wCancel = showCancel ? MeasureButtonWidth(cLabel, fBtn, 84) : 0;

                int footerNeedW = padX * 2 + wPrimary + btnGap + wSecondary + (showCancel ? (wCancel + cancelGap) : 0);
                int dlgW = Math.Max(S(468), footerNeedW);

                string normMsg = NormalizeNewlines(message);
                int contentW = dlgW - padX * 2;
                SizeF msgSz = MeasureWrappedText(normMsg, fBody, contentW);
                int msgH = Math.Max(S(24), (int)Math.Ceiling(msgSz.Height));
                int topPad = S(22);
                int botPad = S(24);
                int bodyH = Math.Max(S(74), topPad + msgH + botPad);
                int dlgH = HeaderHeightPx + bodyH + FooterHeightPx;
                ConfigureDialogSize(dlgW, dlgH);

                Color msgInk = UiPaint.Blend(pal.Text, pal.SubText, 0.25f);
                AddPaintedLabel(new Rectangle(padX, HeaderHeightPx + topPad, contentW, msgH), normMsg, fBody, msgInk, true);

                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                PillButton btnPrimary = CreateDialogButton(pLabel, PillVariant.Primary, true, false);
                btnPrimary.SetBounds(dlgW - padX - wPrimary, btnY, wPrimary, btnH);

                PillButton btnSecondary = CreateDialogButton(sLabel, PillVariant.Secondary, false, false);
                btnSecondary.SetBounds(btnPrimary.Left - btnGap - wSecondary, btnY, wSecondary, btnH);

                if (showCancel)
                {
                    PillButton btnCancel = CreateDialogButton(cLabel, PillVariant.Ghost, false, false);
                    btnCancel.SetBounds(padX, btnY, wCancel, btnH);
                    btnCancel.Click += delegate { ChoiceIndex = -1; CancelAndClose(); };
                }

                Action pickPrimary = delegate
                {
                    ChoiceIndex = 0;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                PrimarySubmitAction = pickPrimary;
                btnPrimary.Click += delegate { pickPrimary(); };
                btnSecondary.Click += delegate
                {
                    ChoiceIndex = 1;
                    DialogResult = DialogResult.OK;
                    Close();
                };
            }
        }

        sealed class ConfirmDialog : TactileModalForm
        {
            public bool Confirmed;

            public ConfirmDialog(
                WarmPalette pal,
                float dpi,
                string title,
                string message,
                string okLabel,
                string cancelLabel,
                bool isDanger)
                : base(pal, dpi, string.IsNullOrEmpty(title) ? I18n.T("请确认", "Confirm") : title)
            {
                ShowDangerBadge = isDanger;

                string okText = string.IsNullOrEmpty(okLabel) ? I18n.T("确定", "OK") : okLabel;
                string cancelText = string.IsNullOrEmpty(cancelLabel) ? I18n.T("取消", "Cancel") : cancelLabel;

                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);

                int wOk = MeasureButtonWidth(okText, fBtnBold, 100);
                int wCancel = MeasureButtonWidth(cancelText, fBtn, 88);
                int footerNeedW = padX * 2 + wOk + btnGap + wCancel + S(16);
                int dlgW = Math.Max(S(440), footerNeedW);

                string normMsg = NormalizeNewlines(message);
                int contentW = dlgW - padX * 2;
                SizeF msgSz = MeasureWrappedText(normMsg, fBody, contentW);
                int msgH = Math.Max(S(24), (int)Math.Ceiling(msgSz.Height));
                int topPad = S(22);
                int botPad = S(24);
                int bodyH = Math.Max(S(72), topPad + msgH + botPad);
                int dlgH = HeaderHeightPx + bodyH + FooterHeightPx;
                ConfigureDialogSize(dlgW, dlgH);

                Color msgInk = UiPaint.Blend(pal.Text, pal.SubText, 0.25f);
                AddPaintedLabel(new Rectangle(padX, HeaderHeightPx + topPad, contentW, msgH), normMsg, fBody, msgInk, true);

                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                PillButton btnOk = CreateDialogButton(okText, PillVariant.Primary, true, isDanger);
                btnOk.SetBounds(dlgW - padX - wOk, btnY, wOk, btnH);

                PillButton btnCancel = CreateDialogButton(cancelText, PillVariant.Secondary, false, false);
                btnCancel.SetBounds(btnOk.Left - btnGap - wCancel, btnY, wCancel, btnH);

                Action doConfirm = delegate
                {
                    Confirmed = true;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                // 破坏性操作默认聚焦取消，避免上一个窗口的回车连按触发删除。
                if (isDanger)
                {
                    btnCancel.TabIndex = 0;
                    btnOk.TabIndex = 1;
                    ActiveControl = btnCancel;
                    PrimarySubmitAction = CancelAndClose;
                }
                else PrimarySubmitAction = doConfirm;
                btnOk.Click += delegate { doConfirm(); };
                btnCancel.Click += delegate { CancelAndClose(); };
            }
        }

        sealed class InfoDialog : TactileModalForm
        {
            public InfoDialog(
                WarmPalette pal,
                float dpi,
                string title,
                string message,
                string okLabel)
                : base(pal, dpi, string.IsNullOrEmpty(title) ? I18n.T("提示", "Note") : title)
            {
                string okText = string.IsNullOrEmpty(okLabel) ? I18n.T("知道了", "OK") : okLabel;

                int padX = S(24);
                int btnH = S(38);
                int wOk = MeasureButtonWidth(okText, fBtnBold, 96);
                int dlgW = Math.Max(S(420), padX * 2 + wOk + S(16));

                string normMsg = NormalizeNewlines(message);
                int contentW = dlgW - padX * 2;
                SizeF msgSz = MeasureWrappedText(normMsg, fBody, contentW);
                int msgH = Math.Max(S(24), (int)Math.Ceiling(msgSz.Height));
                int topPad = S(22);
                int botPad = S(24);
                int bodyH = Math.Max(S(70), topPad + msgH + botPad);
                int dlgH = HeaderHeightPx + bodyH + FooterHeightPx;
                ConfigureDialogSize(dlgW, dlgH);

                Color msgInk = UiPaint.Blend(pal.Text, pal.SubText, 0.25f);
                AddPaintedLabel(new Rectangle(padX, HeaderHeightPx + topPad, contentW, msgH), normMsg, fBody, msgInk, true);

                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                PillButton btnOk = CreateDialogButton(okText, PillVariant.Primary, true, false);
                btnOk.SetBounds(dlgW - padX - wOk, btnY, wOk, btnH);

                Action doOk = delegate
                {
                    DialogResult = DialogResult.OK;
                    Close();
                };
                PrimarySubmitAction = doOk;
                btnOk.Click += delegate { doOk(); };
            }
        }

        public static bool ShowCreateLeader(
            IWin32Window owner,
            WarmPalette pal,
            float dpi,
            List<PetSpec> pets,
            Func<PetSpec, Image> getThumb,
            int initialPetIndex,
            out string leaderName,
            out string leaderRole,
            out string petId)
        {
            leaderName = "";
            leaderRole = "";
            petId = "";
            using (CreateLeaderDialog dlg = new CreateLeaderDialog(pal, dpi, pets, getThumb, initialPetIndex))
            {
                dlg.ShowModal(owner);
                if (!dlg.Confirmed) return false;
                leaderName = dlg.ResultName;
                leaderRole = dlg.ResultRole;
                petId = dlg.ResultPetId;
                return true;
            }
        }

        public static bool ShowEditLeader(
            IWin32Window owner,
            WarmPalette pal,
            float dpi,
            string currentName,
            string currentRole,
            out string newName,
            out string newRole)
        {
            newName = "";
            newRole = "";
            using (EditLeaderDialog dlg = new EditLeaderDialog(pal, dpi, currentName, currentRole))
            {
                dlg.ShowModal(owner);
                if (!dlg.Confirmed) return false;
                newName = dlg.ResultName;
                newRole = dlg.ResultRole;
                return true;
            }
        }

        public static int ShowChoice(
            IWin32Window owner,
            WarmPalette pal,
            float dpi,
            string title,
            string message,
            string primaryLabel,
            string secondaryLabel,
            string cancelLabel)
        {
            using (ChoiceDialog dlg = new ChoiceDialog(pal, dpi, title, message, primaryLabel, secondaryLabel, cancelLabel))
            {
                dlg.ShowModal(owner);
                return dlg.ChoiceIndex;
            }
        }

        public static bool ShowConfirm(
            IWin32Window owner,
            WarmPalette pal,
            float dpi,
            string title,
            string message,
            string okLabel,
            string cancelLabel,
            bool isDanger = false)
        {
            using (ConfirmDialog dlg = new ConfirmDialog(pal, dpi, title, message, okLabel, cancelLabel, isDanger))
            {
                dlg.ShowModal(owner);
                return dlg.Confirmed;
            }
        }

        public static void ShowInfo(
            IWin32Window owner,
            WarmPalette pal,
            float dpi,
            string title,
            string message,
            string okLabel = null)
        {
            using (InfoDialog dlg = new InfoDialog(pal, dpi, title, message, okLabel ?? I18n.T("知道了", "OK")))
            {
                dlg.ShowModal(owner);
            }
        }

        public static Bitmap RenderCreateLeaderPreview(
            WarmPalette pal,
            float dpi,
            List<PetSpec> pets,
            Func<PetSpec, Image> getThumb,
            out bool zeroOverlap,
            out bool allInsideBounds)
        {
            using (CreateLeaderDialog dlg = new CreateLeaderDialog(pal, dpi, pets, getThumb, 0))
            {
                dlg.VerifyLayoutGeometry(out zeroOverlap, out allInsideBounds);
                return dlg.RenderToPreviewBitmap();
            }
        }

        public static Bitmap RenderEditLeaderPreview(
            WarmPalette pal,
            float dpi,
            string name,
            string role,
            out bool zeroOverlap,
            out bool allInsideBounds)
        {
            using (EditLeaderDialog dlg = new EditLeaderDialog(pal, dpi, name, role))
            {
                dlg.VerifyLayoutGeometry(out zeroOverlap, out allInsideBounds);
                return dlg.RenderToPreviewBitmap();
            }
        }

        public static Bitmap RenderConfirmPreview(
            WarmPalette pal,
            float dpi,
            string title,
            string message,
            string okLabel,
            string cancelLabel,
            bool isDanger,
            out bool zeroOverlap,
            out bool allInsideBounds)
        {
            using (ConfirmDialog dlg = new ConfirmDialog(pal, dpi, title, message, okLabel, cancelLabel, isDanger))
            {
                dlg.VerifyLayoutGeometry(out zeroOverlap, out allInsideBounds);
                return dlg.RenderToPreviewBitmap();
            }
        }
    }
}
