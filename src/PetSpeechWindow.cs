using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapyCursor
{
    // 头顶文字有自己的画布，既不扩大宠物的鼠标命中区，也不需要独立计时器。
    internal sealed class PetSpeechWindow : Form
    {
        LayeredDibSurface surface;
        string caption;
        float fontSize;
        Rectangle screen, workArea;
        Size box;
        int margin, inset, tail, lastTail;
        Point lastPosition;
        byte lastAlpha;
        bool below;

        public PetSpeechWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TOOLWINDOW |
                    Win32Ui.WS_EX_NOACTIVATE | Win32Ui.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        internal static float TextPixels(float dpi, int adjust = 0)
        {
            return Math.Max(26f, Math.Min(56f, (float)Math.Round(22f * dpi))) * PetSizing.BubbleFactor(adjust);
        }

        static StringFormat CaptionFormat()
        {
            return new StringFormat {
                Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit
            };
        }

        void Measure(Graphics metrics)
        {
            Font font = UiFonts.Medium(fontSize);
            margin = (int)Math.Ceiling(fontSize * .25f);
            inset = (int)Math.Ceiling(fontSize * .55f);
            tail = (int)Math.Ceiling(fontSize * .32f);
            int maxText = Math.Max(1, Math.Min((int)(fontSize * 16f), workArea.Width - 2 * (margin + inset + 4)));
            using (StringFormat fmt = CaptionFormat())
            {
                SizeF natural = metrics.MeasureString(caption, font, maxText, fmt);
                int textWidth = Math.Min(maxText, (int)Math.Ceiling(natural.Width) + 3);
                int available = workArea.Height - 2 * margin - inset - tail;
                int textHeight = Math.Min(Math.Min(font.Height * 3 + 3, available), (int)Math.Ceiling(natural.Height) + 3);
                box = new Size(textWidth + 2 * inset, textHeight + inset);
            }
        }

        // 位置限定在宠物当前所在屏幕的工作区，也适用于左侧副屏的负坐标。
        internal static Point Place(Rectangle work, Rectangle pet, Size size, out bool putBelow)
        {
            int x = pet.Left + (pet.Width - size.Width) / 2;
            int above = pet.Top - size.Height;
            int under = pet.Bottom;
            putBelow = above < work.Top && under + size.Height - work.Bottom < work.Top - above;
            return new Point(Math.Max(work.Left, Math.Min(work.Right - size.Width, x)),
                Math.Max(work.Top, Math.Min(work.Bottom - size.Height, putBelow ? under : above)));
        }

        public void Present(Graphics metrics, string text, float dpi, Rectangle pet, byte alpha, bool refreshScreen, int adjust = 0)
        {
            Point center = new Point(pet.Left + pet.Width / 2, pet.Top + pet.Height / 2);
            float px = TextPixels(dpi, adjust);
            bool measure = surface == null || caption != text;
            if (refreshScreen || measure || !screen.Contains(center))
            {
                Screen display = Screen.FromPoint(center);
                screen = display.Bounds;
                Rectangle area = display.WorkingArea;
                measure |= area.Size != workArea.Size;
                workArea = area;
            }
            // 极小工作区内至少留下完整的一行和气泡边距。
            px = Math.Min(px, Math.Max(8f, Math.Min(workArea.Width / 5f, workArea.Height / 3.5f)));
            measure |= Math.Abs(fontSize - px) > .001f;
            if (measure)
            {
                caption = text;
                fontSize = px;
                Measure(metrics);
                if (surface == null) surface = new LayeredDibSurface();
                surface.EnsureSize(box.Width + 2 * margin, box.Height + 2 * margin + tail);
                if (!surface.IsReady) { Dismiss(); return; }
            }
            bool under;
            Point pos = Place(workArea, pet, new Size(surface.Width, surface.Height), out under);
            int limit = margin + inset + tail;
            int pointer = Math.Max(limit, Math.Min(surface.Width - limit, center.X - pos.X));
            bool repaint = measure || under != below || pointer != lastTail;
            if (repaint)
            {
                below = under;
                lastTail = pointer;
                DrawCaption(pointer);
            }
            if (!repaint && Visible && lastPosition == pos && lastAlpha == alpha) return;
            if (!surface.Present(Handle, pos.X, pos.Y, alpha)) { Dismiss(); return; }
            lastPosition = pos;
            lastAlpha = alpha;
            if (!Visible) Show();
        }

        void DrawCaption(int pointer)
        {
            surface.ClearTransparent();
            DrawBubble(surface.Graphics, caption, fontSize, box, margin, inset, tail, below, pointer);
        }

        // 设置页只绘制短样例，不创建额外窗口或计时器。缩放同一个字体，避免拖动时缓存 101 套字体。
        internal static void DrawSample(Graphics g, Rectangle bounds, float dpi, int adjust)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            float px = TextPixels(dpi);
            string text = I18n.T("咕噜", "Hi!");
            int pad = (int)Math.Ceiling(px * .25f), gap = (int)Math.Ceiling(px * .55f);
            int tip = (int)Math.Ceiling(px * .32f);
            SizeF measured;
            using (var fmt = CaptionFormat()) measured = g.MeasureString(text, UiFonts.Medium(px), 1000, fmt);
            Size box = new Size((int)Math.Ceiling(measured.Width) + 3 + 2 * gap, (int)Math.Ceiling(measured.Height) + 3 + gap);
            int w = box.Width + 2 * pad, h = box.Height + 2 * pad + tip;
            float fit = Math.Min(1f, Math.Min(bounds.Width / (w * 1.5f), bounds.Height / (h * 1.5f)));
            float scale = fit * PetSizing.BubbleFactor(adjust);
            var saved = g.Save();
            g.TranslateTransform(bounds.X + (bounds.Width - w * scale) / 2f, bounds.Y + (bounds.Height - h * scale) / 2f);
            g.ScaleTransform(scale, scale);
            DrawBubble(g, text, px, box, pad, gap, tip, false, w / 2);
            g.Restore(saved);
        }

        static void DrawBubble(Graphics g, string caption, float fontSize, Size box, int margin, int inset, int tail, bool below, int pointer)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            float x = margin, y = margin + (below ? tail : 0), w = box.Width, h = box.Height;
            float d = 2f * inset, edge = below ? y : y + h;
            float tip = edge + (below ? -tail : tail);
            using (GraphicsPath path = new GraphicsPath())
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(17, 83, 52, 25)))
            using (Pen border = new Pen(Color.FromArgb(215, 184, 150), Math.Max(1.2f, fontSize / 20f)))
            using (StringFormat fmt = CaptionFormat())
            {
                path.AddArc(x, y, d, d, 180, 90);
                if (below) path.AddBezier(pointer - tail, edge, pointer, tip, pointer, tip, pointer + tail, edge);
                path.AddArc(x + w - d, y, d, d, 270, 90);
                path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
                if (!below) path.AddBezier(pointer + tail, edge, pointer, tip, pointer, tip, pointer - tail, edge);
                path.AddArc(x, y + h - d, d, d, 90, 90);
                path.CloseFigure();
                var saved = g.Save();
                g.TranslateTransform(0, margin * .40f);
                g.FillPath(brush, path);
                g.Restore(saved);
                brush.Color = Color.FromArgb(255, 251, 243);
                g.FillPath(brush, path);
                g.DrawPath(border, path);
                brush.Color = Color.FromArgb(62, 41, 29);
                g.DrawString(caption, UiFonts.Medium(fontSize), brush,
                    new RectangleF(x + inset, y, w - 2 * inset, h), fmt);
            }
        }

        public void Dismiss()
        {
            if (Visible) Hide();
            if (surface != null) { surface.Dispose(); surface = null; }
            caption = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && surface != null) { surface.Dispose(); surface = null; }
            base.Dispose(disposing);
        }
    }
}
