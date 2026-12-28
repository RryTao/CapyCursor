using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapyCursor
{
    // 设置页和桌面快捷菜单共用同一个调节器。拖动只更新预览，松手提交一次。
    internal sealed class PetSizeSlider : Control
    {
        internal event Action<int> Committed;
        internal event Action CloseRequested;
        WarmPalette palette = WarmPalette.Default;
        float dpi = 1;
        PetSpec pet;
        readonly bool bubble;
        Bitmap preview;
        int value, saved, hover;
        bool dragging;
        Rectangle minus, plus, track, reset, sample, close;
        internal int Value { get { return value; } }
        int S(int n) { return (int)Math.Round(n * dpi); }

        string Title { get { return bubble ? I18n.T("气泡大小", "Bubble size") : I18n.T("桌宠大小", "Pet size"); } }

        internal PetSizeSlider(bool bubble = false)
        {
            this.bubble = bubble;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AccessibleName = Title;
            AccessibleRole = AccessibleRole.Slider;
            TabStop = true;
        }

        internal void Configure(int initial, PetSpec current, float scale, WarmPalette colors)
        {
            if (pet != current || dpi != scale) ReleasePreview();
            pet = current;
            AccessibleName = Title;
            dpi = scale;
            palette = colors;
            BackColor = colors.Surface;
            if (!dragging) saved = value = PetSizing.Clamp(initial);
            LayoutSlider();
            Invalidate();
        }

        void LayoutSlider()
        {
            int w = Math.Min(S(154), Width / 3);
            sample = new Rectangle(Width - w, 0, w, Height);
            int right = sample.Left - S(14);
            int cy = Height / 2 + S(6), side = S(32);
            minus = new Rectangle(0, cy - side / 2, side, side);
            plus = new Rectangle(right - side, minus.Top, side, side);
            track = Rectangle.FromLTRB(minus.Right + S(17), minus.Top, plus.Left - S(17), minus.Bottom);
            reset = new Rectangle(right - S(74), S(11), S(74), S(28));
            close = CloseRequested == null ? Rectangle.Empty : new Rectangle(Width - S(25), S(2), S(25), S(25));
        }

        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); LayoutSlider(); }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        Rectangle StopLabel(int index)
        {
            int center = index == 0 ? track.Left : index == 1 ? track.Left + track.Width / 2 : track.Right;
            return new Rectangle(center - S(30), track.Top + track.Height / 2 + S(18), S(60), S(24));
        }

        int Hit(Point p)
        {
            if (minus.Contains(p)) return 1;
            if (plus.Contains(p)) return 2;
            if (Rectangle.Inflate(track, S(12), S(3)).Contains(p)) return 3;
            if (reset.Contains(p)) return 4;
            if (close.Contains(p)) return 5;
            for (int i = 0; i < 3; i++) if (StopLabel(i).Contains(p)) return 6 + i;
            return 0;
        }

        int At(int x)
        {
            return PetSizing.Clamp((int)Math.Round(100.0 * (x - track.Left) / Math.Max(1, track.Width)) - 50);
        }

        void Change(int next, bool commit)
        {
            next = PetSizing.Clamp(next);
            if (value != next) { value = next; Invalidate(); }
            if (!commit || value == saved) return;
            saved = value;
            if (Committed != null) Committed(value);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            switch (Hit(e.Location))
            {
                case 1: Change(value - 1, true); break;
                case 2: Change(value + 1, true); break;
                case 3: dragging = true; Capture = true; Change(At(e.X), false); break;
                case 4: Change(0, true); break;
                case 5: if (CloseRequested != null) CloseRequested(); break;
                case 6: Change(-50, true); break;
                case 7: Change(0, true); break;
                case 8: Change(50, true); break;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int next = dragging ? 3 : Hit(e.Location);
            if (hover != next) { hover = next; Cursor = hover > 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            if (dragging) Change(At(e.X), false);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = 0; Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging && e.Button == MouseButtons.Left)
            {
                dragging = false;
                Capture = false;
                Change(At(e.X), true);
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (dragging && !Capture) { dragging = false; Change(saved, false); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape && dragging) { Capture = false; return true; }
            int target;
            if (key == Keys.Left || key == Keys.Down) target = value - 1;
            else if (key == Keys.Right || key == Keys.Up) target = value + 1;
            else if (key == Keys.Home || key == Keys.End) target = key == Keys.Home ? -50 : 50;
            else if (key == Keys.D0 || key == Keys.NumPad0) target = 0;
            else return base.ProcessCmdKey(ref msg, key);
            if (!dragging) Change(target, true);
            return true;
        }

        internal void ReleasePreview()
        {
            if (preview != null) { preview.Dispose(); preview = null; }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            if (!Visible) ReleasePreview();
            base.OnVisibleChanged(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ReleasePreview();
            base.Dispose(disposing);
        }

        static void Label(Graphics g, string text, Font font, Color ink, Rectangle rect, StringAlignment align)
        {
            using (var brush = new SolidBrush(ink))
            using (var fmt = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(text, font, brush, rect, fmt);
        }

        void StepButton(Graphics g, Rectangle rect, bool increase)
        {
            bool enabled = increase ? value < 50 : value > -50;
            bool hot = hover == (increase ? 2 : 1) && enabled;
            using (var fill = new SolidBrush(hot ? palette.AccentSoft : palette.SurfaceWell))
            using (var pen = new Pen(enabled ? palette.Text : palette.Muted, Math.Max(1.5f, dpi * 1.7f)))
            {
                g.FillEllipse(fill, rect);
                int x = rect.Left + rect.Width / 2, y = rect.Top + rect.Height / 2;
                g.DrawLine(pen, x - S(6), y, x + S(6), y);
                if (increase) g.DrawLine(pen, x, y - S(6), x, y + S(6));
            }
        }

        void DrawSample(Graphics g)
        {
            if (bubble) { PetSpeechWindow.DrawSample(g, sample, dpi, value); return; }
            if (pet == null || sample.Width <= 0) return;
            // 预览仅供比较大小。缓存同一姿势，避免拖动每经过一个刻度就重新生成模型。
            if (preview == null)
            {
                using (var renderer = new CapyRenderer(Math.Min(480, PetSizing.Adjust(118 * dpi, 50))))
                    preview = (Bitmap)renderer.Render(CapyMoves.Idle(.45), pet).Clone();
            }
            int n = PetSizing.Adjust(118 * dpi, value);
            var state = g.Save();
            g.SetClip(sample, CombineMode.Intersect);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(preview, sample.Left + (sample.Width - n) / 2,
                sample.Top + sample.Height / 2 - PetSizing.IdleCenterY(n, pet), n, n);
            g.Restore(state);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (track.Width < S(64)) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            Font title = UiFonts.Medium(16f * dpi), small = UiFonts.GetPx(13f * dpi);
            int nameWidth = Math.Min(reset.Left - S(50), S(bubble && I18n.English ? 100 : 82));
            Label(g, Title, title, palette.Text, new Rectangle(0, reset.Top, nameWidth, reset.Height), StringAlignment.Near);
            Label(g, PetSizing.Label(value), title, palette.Accent, new Rectangle(nameWidth, reset.Top, reset.Left - nameWidth, reset.Height), StringAlignment.Near);
            Label(g, I18n.T("恢复默认", "Reset"), small, hover == 4 ? palette.Accent : palette.SubText, reset, StringAlignment.Far);
            StepButton(g, minus, false);
            StepButton(g, plus, true);
            int y = track.Top + track.Height / 2, center = track.Left + track.Width / 2;
            int x = track.Left + (int)Math.Round(track.Width * (value + 50) / 100.0);
            using (var line = new Pen(palette.Hairline, S(5)))
            using (var paper = new SolidBrush(palette.Surface))
            {
                line.StartCap = line.EndCap = LineCap.Round;
                g.DrawLine(line, track.Left, y, track.Right, y);
                line.Color = palette.Accent;
                if (x > track.Left) g.DrawLine(line, track.Left, y, x, y);
                line.Width = Math.Max(1.3f, dpi * 1.6f);
                g.DrawLine(line, center, y - S(6), center, y + S(6));
                int radius = hover == 3 || dragging ? S(10) : S(9);
                if (Focused || dragging)
                    using (var halo = new SolidBrush(Color.FromArgb(40, palette.Accent)))
                        g.FillEllipse(halo, x - radius - S(4), y - radius - S(4), 2 * radius + S(8), 2 * radius + S(8));
                var thumb = new Rectangle(x - radius, y - radius, 2 * radius, 2 * radius);
                g.FillEllipse(paper, thumb);
                line.Width = Math.Max(2, S(3));
                g.DrawEllipse(line, thumb);
            }
            for (int i = 0; i < 3; i++)
                Label(g, PetSizing.Label(i * 50 - 50), small, hover == 6 + i ? palette.Accent : palette.SubText,
                    StopLabel(i), StringAlignment.Center);
            DrawSample(g);
            if (!close.IsEmpty)
                Label(g, "×", UiFonts.GetPx(20f * dpi), hover == 5 ? palette.Accent : palette.SubText, close, StringAlignment.Center);
            base.OnPaint(e);
        }
    }

    internal sealed class PetSizePopup : Form
    {
        readonly PetSizeSlider slider = new PetSizeSlider();
        readonly PetSizeSlider bubbleSlider = new PetSizeSlider(true);
        readonly WarmPalette palette;
        readonly int radius;
        public PetSizePopup(Point at, UserSettings settings, PetSpec pet, Action<int> commit, Action<int> commitBubble)
        {
            var area = Screen.FromPoint(at).WorkingArea;
            float scale = Math.Min(DesktopPet.DetectDpi(at), Math.Min(area.Width / 534f, area.Height / 342f));
            palette = WarmPalette.CreateForMode(settings.ThemeMode);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = palette.Surface;
            DoubleBuffered = true;
            ClientSize = new Size((int)(510 * scale), (int)(308 * scale));
            int pad = (int)(16 * scale);
            radius = (int)(15 * scale);
            Location = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, at.X - Width / 2)),
                Math.Max(area.Top, at.Y + Height + pad <= area.Bottom ? at.Y + pad : at.Y - Height - pad));
            using (var clip = UiPaint.MakeRoundRect(ClientRectangle, radius)) Region = new Region(clip);
            int rowHeight = (Height - 2 * pad) / 2;
            slider.SetBounds(pad, pad / 2, Width - pad * 2, rowHeight);
            slider.CloseRequested += Close;
            slider.Committed += commit;
            slider.Configure(settings.PetSizeAdjust, pet, scale, palette);
            Controls.Add(slider);
            bubbleSlider.SetBounds(pad, slider.Bottom + pad, slider.Width, rowHeight);
            bubbleSlider.Committed += commitBubble;
            bubbleSlider.Configure(settings.BubbleSizeAdjust, null, scale, palette);
            Controls.Add(bubbleSlider);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            UiPaint.DrawInsetDivider(e.Graphics, slider.Left, slider.Right, Height / 2, palette.Hairline);
            using (var outline = UiPaint.MakeRoundRect(new RectangleF(1, 1, Width - 2, Height - 2), radius))
            using (var pen = new Pen(palette.Hairline, 2)) e.Graphics.DrawPath(pen, outline);
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); slider.Focus(); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (Visible && !Disposing) Close(); }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape || key == Keys.Enter) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, key);
        }
    }
}
