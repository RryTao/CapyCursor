using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    // 独立的原图副本。只在大小、位置或透明度改变时重绘，没有动画定时器。
    internal sealed class PicturePin : Form
    {
        static readonly List<PicturePin> open = new List<PicturePin>();
        readonly Bitmap picture;
        readonly WarmPalette theme;
        readonly float scale;
        float zoom;
        bool dragging, stealth;
        Point grab;
        int S(int n) { return (int)Math.Round(n * scale); }
        Rectangle CloseArea { get { return new Rectangle(Width - S(35), 1, S(34), S(32)); } }
        Rectangle OpacityArea { get { return new Rectangle(Width - S(118), 1, S(82), S(32)); } }

        internal PicturePin(byte[] png, WarmPalette palette, float dpi)
        {
            theme = palette;
            scale = Math.Max(.75f, Math.Min(3, dpi));
            using (MemoryStream ms = new MemoryStream(png, false))
            using (Image img = Image.FromStream(ms)) picture = new Bitmap(img);
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = theme.Surface;
            Text = I18n.T("钉在桌面 · 双击关闭", "Pinned · Double-click to close");
            AccessibleName = Text;
            Cursor = Cursors.SizeAll;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.StandardDoubleClick, true);
        }

        internal static bool Open(byte[] png, WarmPalette palette, float scale, bool privateView)
        {
            if (open.Count >= 5) return false;
            PicturePin pin = new PicturePin(png, palette, scale);
            try
            {
                pin.stealth = privateView;
                Point point = Cursor.Position;
                pin.Place(Screen.FromPoint(point).WorkingArea, new Point(point.X + pin.S(15), point.Y + pin.S(15)));
                open.Add(pin);
                pin.Show();
                return true;
            }
            catch { pin.Dispose(); throw; }
        }

        internal static void Cover(bool hidden, Rectangle covered)
        {
            foreach (PicturePin pin in open)
            {
                bool show = !hidden && !covered.IntersectsWith(pin.Bounds);
                if (pin.Visible != show) { pin.dragging = false; pin.Visible = show; }
            }
        }
        internal static void Protect(bool enabled)
        {
            foreach (PicturePin pin in open)
            {
                pin.stealth = enabled;
                if (pin.IsHandleCreated) Win32Ui.ApplyStealthAffinity(pin.Handle, enabled);
            }
        }
        internal static void CloseAll()
        {
            foreach (PicturePin pin in open.ToArray()) pin.Dispose();
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (stealth) Win32Ui.ApplyStealthAffinity(Handle, true);
        }
        internal void Place(Rectangle screen, Point point)
        {
            zoom = Math.Min(1f, .76f * Math.Min((screen.Width - 4f) / picture.Width, (screen.Height - S(36)) / (float)picture.Height));
            Fit(screen, point);
        }
        void Fit(Rectangle screen, Point point)
        {
            int top = S(34);
            float max = Math.Min((screen.Width - 4f) / picture.Width, (screen.Height - top - 4f) / picture.Height);
            zoom = Math.Min(Math.Min(5f, max), Math.Max(.06f, zoom));
            int w = Math.Min(screen.Width, Math.Max(S(218), (int)Math.Round(picture.Width * zoom) + 4));
            int h = Math.Min(screen.Height, Math.Max(S(18), (int)Math.Round(picture.Height * zoom)) + top + 3);
            Bounds = new Rectangle(Math.Min(Math.Max(point.X, screen.Left), screen.Right - w),
                Math.Min(Math.Max(point.Y, screen.Top), screen.Bottom - h), w, h);
            Invalidate();
        }
        internal void Zoom(int direction, Point center)
        {
            Rectangle work = Screen.FromControl(this).WorkingArea;
            float old = zoom;
            zoom *= direction > 0 ? 1.16f : 1f / 1.16f;
            zoom = Math.Min(5f, Math.Min((work.Width - 4f) / picture.Width, Math.Min(
                (work.Height - S(34) - 4f) / picture.Height, Math.Max(.06f, zoom))));
            float move = 1f - zoom / old;
            Fit(work, new Point(Left + (int)(center.X * move), Top + (int)((center.Y - S(34)) * move)));
        }
        internal void ChangeOpacity()
        {
            Opacity = Opacity > .9 ? .75 : Opacity > .65 ? .50 : 1;
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = UiFonts.Rendering;
            int head = S(34);
            using (Brush b = new SolidBrush(theme.SurfaceLift)) g.FillRectangle(b, 0, 0, Width, head);
            using (Pen p = new Pen(theme.Hairline, Math.Max(1, scale))) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (SolidBrush ink = new SolidBrush(theme.SubText))
            {
                g.DrawString(Math.Round(zoom * 100) + "%", UiFonts.ActionText(scale), ink, new Rectangle(1, 1, S(82), head - 2), center);
                if (Width >= S(420)) g.DrawString(I18n.T("拖动移动   ·   滚轮缩放   ·   双击关闭", "Drag to move · Scroll to zoom · Double-click to close"), UiFonts.Caption(scale), ink,
                    new Rectangle(S(80), 1, OpacityArea.Left - S(82), head - 2), center);
                g.DrawString(I18n.T("透明 ", "Opacity ") + (100 - Math.Round(Opacity * 100)) + "%", UiFonts.Caption(scale), ink, OpacityArea, center);
                g.DrawString("×", UiFonts.ActionText(scale), ink, CloseArea, center);
            }
            int w = Math.Max(1, (int)Math.Round(picture.Width * zoom)), h = Math.Max(1, (int)Math.Round(picture.Height * zoom));
            Rectangle target = new Rectangle((Width - w) / 2, head + (Height - head - h) / 2, w, h);
            if (w == picture.Width && h == picture.Height) g.DrawImageUnscaled(picture, target.Location);
            else
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(picture, target);
            }
        }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (e.Delta != 0) Zoom(e.Delta, e.Location);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (CloseArea.Contains(e.Location) || e.Clicks >= 2) { Close(); return; }
            if (OpacityArea.Contains(e.Location)) { ChangeOpacity(); return; }
            grab = e.Location;
            dragging = Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging || !Capture)
            {
                Cursor = OpacityArea.Contains(e.Location) || CloseArea.Contains(e.Location) ? Cursors.Hand : Cursors.SizeAll;
                return;
            }
            Point point = PointToScreen(e.Location);
            Rectangle a = Screen.FromPoint(point).WorkingArea;
            Location = new Point(Math.Max(a.Left, Math.Min(a.Right - Width, point.X - grab.X)),
                Math.Max(a.Top, Math.Min(a.Bottom - Height, point.Y - grab.Y)));
        }
        protected override void OnMouseUp(MouseEventArgs e) { dragging = Capture = false; }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { open.Remove(this); if (picture != null) picture.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
