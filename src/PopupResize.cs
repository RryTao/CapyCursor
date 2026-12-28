using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapyCursor
{
    // 尺寸使用 100% 屏幕缩放时的逻辑像素。0 表示沿用初始值。
    internal static class PopupSizing
    {
        public const int MinWidth = 560;
        public const int MinHeight = 480;

        internal static int Read(string raw, int minimum)
        {
            int value;
            return int.TryParse(raw, out value) && value >= minimum && value <= 16384 ? value : 0;
        }

        internal static Rectangle Fit(Rectangle bounds, Rectangle work, Size minimum, int margin)
        {
            Rectangle allowed = Rectangle.Inflate(work, -margin, -margin);
            int w = Math.Min(allowed.Width, Math.Max(bounds.Width, minimum.Width));
            int h = Math.Min(allowed.Height, Math.Max(bounds.Height, minimum.Height));
            return new Rectangle(Math.Max(allowed.Left, Math.Min(allowed.Right - w, bounds.X)),
                Math.Max(allowed.Top, Math.Min(allowed.Bottom - h, bounds.Y)), w, h);
        }

        // 固定抓取边的对边。按起点计算，避免碰到最小尺寸后再拖回来时跳动。
        internal static Rectangle Drag(Rectangle start, AnchorStyles edges, Point delta, Rectangle work, Size minimum, int margin)
        {
            int left = start.Left, top = start.Top, right = start.Right, bottom = start.Bottom;
            if ((edges & AnchorStyles.Left) != 0)
                left = Math.Max(Math.Min(left, work.Left + margin), Math.Min(left + delta.X, right - minimum.Width));
            if ((edges & AnchorStyles.Right) != 0)
                right = Math.Min(Math.Max(right, work.Right - margin), Math.Max(right + delta.X, left + minimum.Width));
            if ((edges & AnchorStyles.Top) != 0)
                top = Math.Max(Math.Min(top, work.Top + margin), Math.Min(top + delta.Y, bottom - minimum.Height));
            if ((edges & AnchorStyles.Bottom) != 0)
                bottom = Math.Min(Math.Max(bottom, work.Bottom - margin), Math.Max(bottom + delta.Y, top + minimum.Height));
            return Rectangle.FromLTRB(left, top, right, bottom);
        }
    }

    internal sealed partial class AiPopupWindow
    {
        AnchorStyles resizeEdges;
        Rectangle resizeOrigin, resizeWork;
        Point resizeStart;
        bool resizeHover;
        bool ResizingPopup { get { return resizeEdges != AnchorStyles.None; } }

        Size PopupMinimum(Rectangle work)
        {
            return new Size(Math.Min(S(PopupSizing.MinWidth), work.Width - 2 * WorkingAreaMargin),
                Math.Min(S(PopupSizing.MinHeight), work.Height - 2 * WorkingAreaMargin));
        }

        void SetPreferredSize(float scale, Rectangle work)
        {
            // 只改变阅读空间。保留基准尺寸用于跨屏缩放，拖大窗口不会缩小字体。
            uiScale = (float)MathUtil.Clamp(scale, .75, 3.0);
            baseCardW = BaseDialogW;
            baseCardH = BaseDialogH;
            int w = settings.QuickAskWidth > 0 ? settings.QuickAskWidth : BaseDialogW;
            int h = settings.QuickAskHeight > 0 ? settings.QuickAskHeight : BaseDialogH;
            Size wanted = new Size(S(w), S(h));
            if (!work.IsEmpty) wanted = PopupSizing.Fit(new Rectangle(Location, wanted), work, PopupMinimum(work), WorkingAreaMargin).Size;
            if (Size != wanted) Size = wanted;
        }

        AnchorStyles HitResize(Point p)
        {
            if (!ClientRectangle.Contains(p)) return AnchorStyles.None;
            int edge = Math.Max(5, S(6)), corner = Math.Max(14, S(18));
            AnchorStyles sides = AnchorStyles.None;
            bool atEnd = p.Y < corner || p.Y >= Height - corner;
            int dx = atEnd ? corner : edge;
            if (p.X < dx) sides |= AnchorStyles.Left;
            else if (p.X >= Width - dx) sides |= AnchorStyles.Right;
            int dy = sides == AnchorStyles.None ? edge : corner;
            if (p.Y < dy) sides |= AnchorStyles.Top;
            else if (p.Y >= Height - dy) sides |= AnchorStyles.Bottom;
            return rClose.Contains(p) ? AnchorStyles.None : sides;
        }

        static Cursor EdgeCursor(AnchorStyles sides)
        {
            if (sides == AnchorStyles.Top || sides == AnchorStyles.Bottom) return Cursors.SizeNS;
            if (sides == AnchorStyles.Left || sides == AnchorStyles.Right) return Cursors.SizeWE;
            if (sides == (AnchorStyles.Left | AnchorStyles.Top) || sides == (AnchorStyles.Right | AnchorStyles.Bottom)) return Cursors.SizeNWSE;
            return Cursors.SizeNESW;
        }

        Rectangle ResizeGrip { get { return new Rectangle(Width - S(20), Height - S(20), S(20), S(20)); } }

        void PaintResizeGrip(Graphics g)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(resizeHover || ResizingPopup ? pal.Accent : pal.Muted, Math.Max(1.2f, uiScale * 1.35f)))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                for (int i = 0; i < 3; i++)
                    g.DrawLine(pen, Width - S(16 - i * 4), Height - S(5), Width - S(5), Height - S(16 - i * 4));
            }
            g.Restore(state);
        }

        bool StartPopupResize(MouseEventArgs e)
        {
            AnchorStyles sides = HitResize(e.Location);
            if (sides == AnchorStyles.None) return false;
            resizeOrigin = Bounds;
            resizeWork = Screen.FromControl(this).WorkingArea;
            if (e.Clicks > 1)
            {
                Rectangle target = PopupSizing.Fit(new Rectangle(Location, new Size(S(BaseDialogW), S(BaseDialogH))),
                    resizeWork, PopupMinimum(resizeWork), WorkingAreaMargin);
                UpdatePopupBounds(target);
                SavePopupSize(0, 0);
                return true;
            }
            resizeStart = PointToScreen(e.Location);
            resizeEdges = sides;
            Cursor = EdgeCursor(sides);
            Capture = true;
            return true;
        }

        bool MovePopupResize(Point at)
        {
            if (ResizingPopup)
            {
                Point now = PointToScreen(at);
                Point delta = new Point(now.X - resizeStart.X, now.Y - resizeStart.Y);
                UpdatePopupBounds(PopupSizing.Drag(resizeOrigin, resizeEdges, delta, resizeWork,
                    PopupMinimum(resizeWork), WorkingAreaMargin));
                return true;
            }
            AnchorStyles sides = HitResize(at);
            bool hover = sides != AnchorStyles.None;
            if (resizeHover != hover)
            {
                resizeHover = hover;
                Invalidate(ResizeGrip);
                if (!hover) Cursor = Cursors.Default;
            }
            if (hover)
            {
                if (hoveredHeaderBtn != 0) { hoveredHeaderBtn = 0; hoverClose = false; Invalidate(); }
                Cursor = EdgeCursor(sides);
            }
            return hover;
        }

        void UpdatePopupBounds(Rectangle bounds)
        {
            if (Bounds == bounds || IsDisposed || Disposing) return;
            SuspendLayout();
            try
            {
                Bounds = bounds;
                ReflowPopup();
            }
            finally { ResumeLayout(false); }
            Invalidate(true);
        }

        void ReflowPopup()
        {
            LayoutTopChrome();
            // 宽度变化后，原生输入框才知道新的自动换行位置。
            if (rHeroBar.Height != QuickBarHeight()) LayoutTopChrome();
            LayoutMainBody();
        }

        void SavePopupSize(int width, int height)
        {
            if (settings.QuickAskWidth == width && settings.QuickAskHeight == height) return;
            settings.QuickAskWidth = width;
            settings.QuickAskHeight = height;
            settings.Save();
            if (settings.LastSaveFailed)
                statusLabel.Text = I18n.T("窗口大小已调整，但未能保存。", "Window resized for this session only.");
        }

        void FinishPopupResize(bool commit)
        {
            if (!ResizingPopup) return;
            resizeEdges = AnchorStyles.None;
            resizeHover = false;
            if (Capture) Capture = false;
            Cursor = Cursors.Default;
            if (Disposing || IsDisposed) return;
            Invalidate(ResizeGrip);
            if (!commit) { UpdatePopupBounds(resizeOrigin); return; }
            // 单边调整只保存对应方向，不用小屏临时裁短的值覆盖大屏偏好。
            int w = Width == resizeOrigin.Width ? settings.QuickAskWidth : (int)Math.Round(Width / uiScale);
            int h = Height == resizeOrigin.Height ? settings.QuickAskHeight : (int)Math.Round(Height / uiScale);
            SavePopupSize(w, h);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ResizingPopup)
            {
                MovePopupResize(e.Location);
                FinishPopupResize(true);
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (ResizingPopup && !Capture) FinishPopupResize(false);
            base.OnMouseCaptureChanged(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (!ResizingPopup && resizeHover)
            {
                resizeHover = false;
                Cursor = Cursors.Default;
                Invalidate(ResizeGrip);
            }
            base.OnMouseLeave(e);
        }
    }
}
