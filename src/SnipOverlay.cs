using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    // 拖动期间只读取冻结画面，关闭后释放整屏图像，仅保留选区。
    internal sealed class SnipOverlay : Form
    {
        readonly Bitmap frozenScreen;
        readonly Rectangle virtualBounds;
        readonly WarmPalette pal;
        bool dragging, retrySelection;
        Point startPt, curPt;
        Rectangle selection;
        Rectangle activeMonitor;
        float scale = 1f;
        int S(int px) { return (int)Math.Round(px * scale); }

        void RefreshMonitor(Point point)
        {
            if (activeMonitor.Contains(point)) return;
            activeMonitor = Screen.FromPoint(point).Bounds;
            scale = Math.Max(1f, Math.Min(3f, DesktopPet.DetectDpi(point)));
        }

        public byte[] CapturedPng { get; private set; }
        public Size CapturedSize { get; private set; }

        public SnipOverlay() : this(0) { }

        public SnipOverlay(int themeMode) : this(themeMode, SystemInformation.VirtualScreen, null) { }

        internal SnipOverlay(int themeMode, Rectangle bounds, Bitmap snapshot)
        {
            pal = WarmPalette.CreateForMode(themeMode);
            virtualBounds = bounds;
            frozenScreen = snapshot ?? new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            if (snapshot == null)
            {
                try
                {
                    using (Graphics g = Graphics.FromImage(frozenScreen))
                        g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                }
                catch { frozenScreen.Dispose(); throw; }
            }
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = virtualBounds;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            KeyPreview = true;
            Cursor = Cursors.Cross;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                dragging = true;
                retrySelection = false;
                Capture = true;
                startPt = curPt = e.Location;
                selection = Rectangle.Empty;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging)
            {
                if (!activeMonitor.Contains(Cursor.Position)) Invalidate();
                return;
            }
            UpdateSelection(e.Location);
        }

        void UpdateSelection(Point location)
        {
            curPt = new Point(Math.Max(0, Math.Min(frozenScreen.Width, location.X)),
                Math.Max(0, Math.Min(frozenScreen.Height, location.Y)));
            selection = new Rectangle(
                Math.Min(startPt.X, curPt.X),
                Math.Min(startPt.Y, curPt.Y),
                Math.Abs(curPt.X - startPt.X),
                Math.Abs(curPt.Y - startPt.Y));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left) return;
            UpdateSelection(e.Location);
            dragging = false;
            Capture = false;
            if (selection.Width >= 16 && selection.Height >= 16)
            {
                Rectangle clip = Rectangle.Intersect(selection, new Rectangle(0, 0, frozenScreen.Width, frozenScreen.Height));
                if (clip.Width >= 16 && clip.Height >= 16)
                {
                    using (Bitmap crop = frozenScreen.Clone(clip, PixelFormat.Format24bppRgb))
                    {
                        CapturedPng = ClipboardManager.CompressImageToPng(crop, ClipboardManager.ScreenshotLimit);
                        CapturedSize = ClipboardManager.FitImageSize(clip.Size, ClipboardManager.ScreenshotLimit);
                    }
                    DialogResult = DialogResult.OK;
                    Close();
                    return;
                }
            }
            // 鼠标误点或拖动过小，沿用当前冻结画面，直接重新拖动即可。
            retrySelection = true;
            selection = Rectangle.Empty;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RefreshMonitor(Cursor.Position);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            g.DrawImageUnscaled(frozenScreen, 0, 0);

            // 选区外覆盖一层浅色遮罩。
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(84, pal.ShadowInk)))
                g.FillRectangle(dim, ClientRectangle);

            if (selection.Width > 2 && selection.Height > 2)
            {
                g.DrawImage(frozenScreen, selection, selection, GraphicsUnit.Pixel);
                using (Pen p = new Pen(pal.Accent, 2.2f))
                    g.DrawRectangle(p, selection);

                string tag = string.Format("{0} × {1}  {2}", selection.Width, selection.Height,
                    selection.Width < 16 || selection.Height < 16 ? I18n.T("选区太小，请继续拖动", "Too small. Keep dragging.") : I18n.T("松开后可复制、保存或问助手", "Release to copy, save or ask."));
                int y = selection.Top > S(36) ? selection.Top - S(35) : selection.Bottom + S(8);
                PaintHint(g, tag, selection.Left, y, false);
            }
            else
            {
                int x = activeMonitor.Left - virtualBounds.Left + activeMonitor.Width / 2;
                string tip = retrySelection ? I18n.T("选区太小，请重新拖动", "Too small. Drag again.") : I18n.T("拖动框选，松开预览", "Drag to select, release to preview");
                PaintHint(g, tip + I18n.T("   ·   右键或 Esc 取消", "   ·   Right-click or Esc to cancel"), x, activeMonitor.Top - virtualBounds.Top + S(24), true);
            }
        }

        void PaintHint(Graphics g, string text, int x, int y, bool centered)
        {
            Font font = UiFonts.Medium((centered ? 14f : 13f) * scale);
            SizeF size = g.MeasureString(text, font);
            int w = (int)Math.Ceiling(size.Width) + S(centered ? 32 : 20);
            int h = (int)Math.Ceiling(size.Height) + S(centered ? 14 : 8);
            if (centered) x -= w / 2;
            Rectangle pill = new Rectangle(Math.Max(0, Math.Min(x, Width - w - S(4))),
                Math.Max(0, Math.Min(y, Height - h - S(4))), w, h);
            UiPaint.FillSoftSurface(g, pill, S(centered ? 12 : 8), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush fg = new SolidBrush(pal.Text))
                g.DrawString(text, font, fg, pill.Left + (w - size.Width) / 2f, pill.Top + (h - size.Height) / 2f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && frozenScreen != null) frozenScreen.Dispose();
            base.Dispose(disposing);
        }
    }
}
