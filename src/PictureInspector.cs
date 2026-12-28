using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    // 在原窗口内查看待发送的图片，沿用窗口的隐藏和防录屏设置，不写临时文件。
    internal sealed class PictureInspector : Control
    {
        readonly Bitmap picture;
        readonly Control editor;
        readonly WarmPalette palette;
        readonly float scale;
        readonly Rectangle[] buttons = new Rectangle[4];
        Rectangle viewport;
        float zoom = 1;
        PointF offset;
        Point anchor;
        bool dragging;
        int hover = -1;

        PictureInspector(Control input, byte[] png, WarmPalette pal, float uiScale)
        {
            using (MemoryStream buffer = new MemoryStream(png, false))
            using (Image source = Image.FromStream(buffer)) picture = new Bitmap(source);
            palette = pal;
            scale = uiScale;
            editor = input;
            Name = "PictureInspector";
            AccessibleName = I18n.T("图片预览，按 Esc 返回", "Image preview · Esc to return");
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            Dock = DockStyle.Fill;
            BackColor = palette.WindowBg;
        }

        internal static bool Open(Form owner, Control input, byte[] png, WarmPalette pal, float uiScale)
        {
            if (owner == null || owner.IsDisposed || png == null) return false;
            if (owner.Controls["PictureInspector"] != null) return true;
            PictureInspector view;
            try { view = new PictureInspector(input, png, pal, uiScale); }
            catch { return false; }
            owner.Controls.Add(view);
            view.BringToFront();
            owner.VisibleChanged += view.OnOwnerVisibility;
            view.Fit();
            view.Focus();
            return true;
        }

        internal static bool RouteKey(Form owner, KeyEventArgs e)
        {
            PictureInspector view = owner.Controls["PictureInspector"] as PictureInspector;
            if (view == null) return false;
            e.Handled = e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter) view.Dismiss();
            else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) view.Fit();
            else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) view.ZoomTo(1f / view.zoom, view.Center);
            else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) view.ZoomTo(1.25f, view.Center);
            else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) view.ZoomTo(0.8f, view.Center);
            return true;
        }

        void Dismiss()
        {
            Dispose();
            if (editor != null && editor.CanFocus) editor.Focus();
        }

        int S(int pixels) { return (int)Math.Round(pixels * scale); }
        Point Center { get { return new Point(viewport.Left + viewport.Width / 2, viewport.Top + viewport.Height / 2); } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (picture == null) return;
            viewport = new Rectangle(S(14), S(54), Math.Max(1, Width - S(28)), Math.Max(1, Height - S(110)));
            buttons[0] = new Rectangle(S(14), Height - S(44), S(38), S(30));
            buttons[1] = new Rectangle(S(116), buttons[0].Top, S(38), S(30));
            buttons[2] = new Rectangle(S(166), buttons[0].Top, S(82), S(30));
            buttons[3] = new Rectangle(Width - S(118), S(11), S(102), S(32));
            Constrain();
        }

        void Constrain()
        {
            float x = Math.Max(0, (picture.Width * zoom - viewport.Width) * 0.5f);
            float y = Math.Max(0, (picture.Height * zoom - viewport.Height) * 0.5f);
            offset.X = Math.Min(x, Math.Max(-x, offset.X));
            offset.Y = Math.Min(y, Math.Max(-y, offset.Y));
            Invalidate();
        }

        void Fit()
        {
            offset = PointF.Empty;
            zoom = Math.Min(1, Math.Min(viewport.Width / (float)picture.Width, viewport.Height / (float)picture.Height));
            Constrain();
        }

        void ZoomTo(float factor, Point pivot)
        {
            float next = Math.Max(0.1f, Math.Min(5, zoom * factor));
            float dx = pivot.X - Center.X, dy = pivot.Y - Center.Y;
            offset = new PointF(dx - (dx - offset.X) * next / zoom, dy - (dy - offset.Y) * next / zoom);
            zoom = next;
            Constrain();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (buttons[3].Contains(e.Location)) { Dismiss(); return; }
            if (buttons[0].Contains(e.Location)) ZoomTo(0.8f, Center);
            else if (buttons[1].Contains(e.Location)) ZoomTo(1.25f, Center);
            else if (buttons[2].Contains(e.Location)) Fit();
            else if (viewport.Contains(e.Location)) { dragging = Capture = true; anchor = e.Location; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging && Capture)
            {
                offset.X += e.X - anchor.X;
                offset.Y += e.Y - anchor.Y;
                anchor = e.Location;
                Constrain();
                return;
            }
            int index = Array.FindIndex(buttons, r => r.Contains(e.Location));
            Cursor = index >= 0 ? Cursors.Hand : viewport.Contains(e.Location) ? Cursors.SizeAll : Cursors.Default;
            if (hover != index) { hover = index; Invalidate(); }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !viewport.Contains(e.Location)) return;
            if (zoom >= 1.0f) Fit(); else ZoomTo(1f / zoom, e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e) { dragging = Capture = false; }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (viewport.Contains(e.Location)) ZoomTo(e.Delta > 0 ? 1.25f : 0.8f, e.Location);
        }

        void Caption(Graphics g, string s, Rectangle bounds, Color ink, bool center, Font font)
        {
            g.TextRenderingHint = UiFonts.Rendering;
            TextRenderer.DrawText(g, s, font, bounds, ink,
                TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | (center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(palette.WindowBg);
            Caption(g, I18n.T("发送前预览    ", "Preview     ") + picture.Width + " × " + picture.Height, new Rectangle(S(18), S(11), Width - S(148), S(32)), palette.Text, false, UiFonts.Heading(scale));
            using (SolidBrush br = new SolidBrush(palette.SurfaceWell)) g.FillRectangle(br, viewport);
            GraphicsState state = g.Save();
            g.SetClip(viewport);
            int w = (int)Math.Round(picture.Width * zoom), h = (int)Math.Round(picture.Height * zoom);
            int x = Center.X + (int)Math.Round(offset.X) - w / 2, y = Center.Y + (int)Math.Round(offset.Y) - h / 2;
            if (zoom == 1) g.DrawImageUnscaled(picture, x, y);
            else
            {
                g.InterpolationMode = zoom > 2 ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.DrawImage(picture, new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h)));
            }
            g.Restore(state);
            string[] captions = { "−", "＋", I18n.T("适应窗口", "Fit"), I18n.T("返回  Esc", "Back  Esc") };
            for (int i = 0; i < 4; i++)
            {
                UiPaint.FillTactileButton(g, buttons[i], S(8), i == 3 ? palette.PrimaryFill : palette.Surface,
                    palette.Hairline, i == 3, hover == i, false);
                Caption(g, captions[i], buttons[i], i == 3 ? palette.PrimaryText : palette.Text, true, UiFonts.ActionText(scale));
            }
            Caption(g, Math.Round(zoom * 100) + "%", new Rectangle(buttons[0].Right, buttons[0].Top, S(64), buttons[0].Height), palette.SubText, true, UiFonts.Keycap(14f * scale));
            if (Width >= S(550)) Caption(g, I18n.T("滚轮缩放  ·  拖动查看  ·  双击查看原图", "Scroll to zoom · Drag to pan · Double-click for actual size"), new Rectangle(Width - S(284), buttons[0].Top, S(272), S(30)), palette.SubText, true, UiFonts.GetPx(13.5f * scale));
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return (keyData & Keys.KeyCode) == Keys.Tab || base.IsInputKey(keyData);
        }

        void OnOwnerVisibility(object sender, EventArgs e)
        {
            if (!((Form)sender).Visible && !Disposing && !IsDisposed) Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Parent != null) Parent.VisibleChanged -= OnOwnerVisibility;
                if (picture != null) picture.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
