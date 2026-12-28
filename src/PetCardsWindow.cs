using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    // Tracks simultaneously visible bottom-right DaylightCardForm cards so 2+ cards stack cleanly upward
    // with S(12) gaps, column-shift left when tall (or gentle left cascade on small screens), and reflow on hide/close.
    internal static class DaylightCardStack
    {
        static readonly List<DaylightCardForm> ActiveCards = new List<DaylightCardForm>();

        public static int ActiveCount
        {
            get
            {
                PruneDead();
                int cnt = 0;
                for (int i = 0; i < ActiveCards.Count; i++)
                {
                    DaylightCardForm c = ActiveCards[i];
                    if (c.InBottomRightStack && !c.UserManuallyMoved) cnt++;
                }
                return cnt;
            }
        }

        public static void RegisterAndReflow(DaylightCardForm card, Rectangle workingArea)
        {
            if (card == null || card.IsDisposed) return;
            PruneDead();
            card.StackWorkingArea = workingArea;
            card.InBottomRightStack = true;
            card.UserManuallyMoved = false;
            if (!ActiveCards.Contains(card))
                ActiveCards.Add(card);
            ReflowForWorkingArea(workingArea, card);
        }

        public static void UnregisterAndReflow(DaylightCardForm card)
        {
            if (card == null) return;
            Rectangle wa = card.StackWorkingArea;
            bool wasIn = card.InBottomRightStack;
            card.InBottomRightStack = false;
            ActiveCards.Remove(card);
            PruneDead();
            if (wasIn && wa.Width > 0 && wa.Height > 0)
                ReflowForWorkingArea(wa, null);
        }

        public static void ReflowAll()
        {
            PruneDead();
            List<Rectangle> seen = new List<Rectangle>();
            for (int i = 0; i < ActiveCards.Count; i++)
            {
                Rectangle wa = ActiveCards[i].StackWorkingArea;
                if (wa.Width <= 0 || wa.Height <= 0) continue;
                bool exists = false;
                for (int j = 0; j < seen.Count; j++) { if (seen[j] == wa) { exists = true; break; } }
                if (!exists) seen.Add(wa);
            }
            for (int i = 0; i < seen.Count; i++)
                ReflowForWorkingArea(seen[i], null);
        }

        public static void ReflowForWorkingArea(Rectangle workingArea, DaylightCardForm includePending)
        {
            if (workingArea.Width <= 0 || workingArea.Height <= 0) return;
            PruneDead();
            List<DaylightCardForm> batch = new List<DaylightCardForm>();
            for (int i = 0; i < ActiveCards.Count; i++)
            {
                DaylightCardForm c = ActiveCards[i];
                if (c == null || c.IsDisposed) continue;
                if (!c.InBottomRightStack || c.UserManuallyMoved) continue;
                if (c.StackWorkingArea != workingArea) continue;
                if (c != includePending && !c.Visible) continue;
                batch.Add(c);
            }
            if (batch.Count == 0) return;

            Rectangle[] placements = ComputeStackedBounds(batch, workingArea);
            for (int i = 0; i < batch.Count; i++)
            {
                Point target = placements[i].Location;
                if (batch[i].Location != target)
                    batch[i].Location = target;
            }
        }

        internal static Rectangle[] ComputeStackedBounds(IList<DaylightCardForm> cards, Rectangle wa)
        {
            Rectangle[] result = new Rectangle[cards != null ? cards.Count : 0];
            if (cards == null || cards.Count == 0) return result;

            int topMargin = 16;
            int colRight = wa.Right - Math.Max(14, cards[0].ScalePx(22));
            int curBottom = wa.Bottom - Math.Max(14, cards[0].ScalePx(22));
            int colMinLeft = colRight;
            int colCount = 0;
            bool cascadeMode = false;
            int cascadeIndex = 0;

            for (int i = 0; i < cards.Count; i++)
            {
                DaylightCardForm c = cards[i];
                int w = Math.Max(120, c.Width);
                int h = Math.Max(100, c.Height);
                int gap = Math.Max(8, c.ScalePx(12));
                int edgePad = Math.Max(14, c.ScalePx(22));

                if (!cascadeMode)
                {
                    int x = colRight - w;
                    int y = curBottom - h;

                    if (colCount > 0 && y < wa.Top + topMargin)
                    {
                        // Start a clean non-overlapping column to the left with S(12) horizontal gap
                        int nextColRight = colMinLeft - gap;
                        int nextX = nextColRight - w;
                        if (nextX >= wa.Left + topMargin)
                        {
                            colRight = nextColRight;
                            colMinLeft = colRight;
                            curBottom = wa.Bottom - edgePad;
                            colCount = 0;
                            x = colRight - w;
                            y = curBottom - h;
                        }
                        else
                        {
                            // Narrow viewport fallback: clamp to WorkingArea.Top and cascade gently left
                            cascadeMode = true;
                        }
                    }

                    if (!cascadeMode)
                    {
                        if (x < wa.Left + topMargin) x = wa.Left + topMargin;
                        if (y < wa.Top + topMargin) y = wa.Top + topMargin;
                        if (x + w > wa.Right - topMargin) x = Math.Max(wa.Left + topMargin, wa.Right - topMargin - w);
                        if (y + h > wa.Bottom - topMargin) y = Math.Max(wa.Top + topMargin, wa.Bottom - topMargin - h);

                        result[i] = new Rectangle(x, y, w, h);
                        if (x < colMinLeft) colMinLeft = x;
                        curBottom = y - gap;
                        colCount++;
                        continue;
                    }
                }

                // Gentle left cascade clamped cleanly inside working area
                int stepX = Math.Max(24, c.ScalePx(34));
                int stepY = Math.Max(22, c.ScalePx(28));
                cascadeIndex++;
                int cx = wa.Right - edgePad - w - cascadeIndex * stepX;
                int cy = wa.Top + topMargin + (cascadeIndex - 1) * stepY;
                if (cx < wa.Left + topMargin) cx = wa.Left + topMargin + ((cascadeIndex * 18) % Math.Max(1, Math.Min(120, Math.Max(1, wa.Width - w - topMargin * 2))));
                if (cy + h > wa.Bottom - topMargin) cy = Math.Max(wa.Top + topMargin, wa.Bottom - topMargin - h);
                result[i] = new Rectangle(cx, cy, w, h);
            }

            return result;
        }

        static void PruneDead()
        {
            for (int i = ActiveCards.Count - 1; i >= 0; i--)
            {
                if (ActiveCards[i] == null || ActiveCards[i].IsDisposed)
                    ActiveCards.RemoveAt(i);
            }
        }
    }

    // Shared sunlit Japanese stationery base window for all desktop floating popups/cards.
    // Native Win11 DWM anti-aliased rounded corners + real desktop drop shadow (zero jagged SetWindowRgn),
    // CS_DROPSHADOW + crisp 1px outer hairline fallback for Win10, WorkingArea DPI clamp, live WM_DPICHANGED,
    // simultaneous bottom-right stacking via DaylightCardStack, and Windows shutdown safety.
    internal abstract class DaylightCardForm : FramedToolWindow
    {
        protected const float CardHeadlineFontPx = 15.6f;
        protected const float CardBodyFontPx = 16.5f;
        protected const float CardHintFontPx = 13.5f;

        protected static readonly StringFormat SfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        protected static readonly StringFormat SfLeftWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };
        protected static readonly StringFormat SfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        protected static readonly StringFormat SfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        readonly Func<int> getThemeMode;
        protected WarmPalette pal = WarmPalette.CreateForMode(0);
        protected float uiScale = 1.0f;
        protected int baseCardW = 544;
        protected int baseCardH = 412;
        protected Rectangle rClose;
        protected bool hoverClose;
        protected bool allowRealClose;
        protected int dragHeaderHeight = 52;

        internal Rectangle StackWorkingArea;
        internal bool InBottomRightStack;
        internal bool UserManuallyMoved;

        bool dragging;
        Point dragStart;
        bool handlingDpiChanged;

        protected DaylightCardForm(Func<int> themeModeProvider, Icon appIcon)
        {
            getThemeMode = themeModeProvider;
            Icon = appIcon;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
        }

        protected int S(int px) { return (int)Math.Round(px * uiScale); }
        internal int ScalePx(int px) { return (int)Math.Round(px * uiScale); }

        protected virtual int ResolveThemeMode()
        {
            return getThemeMode != null ? getThemeMode() : 0;
        }

        protected static float ClampScaleToWorkingArea(float rawScale, int baseW, int baseH, Rectangle wa, int marginPx)
        {
            float clampedRaw = (float)MathUtil.Clamp(rawScale, 0.75, 3.0);
            if (wa.Width <= marginPx * 2 || wa.Height <= marginPx * 2 || baseW <= 0 || baseH <= 0)
                return (float)MathUtil.Clamp(clampedRaw, 1.0, 3.0);
            float maxFitW = (wa.Width - marginPx * 2f) / baseW;
            float maxFitH = (wa.Height - marginPx * 2f) / baseH;
            float maxFit = Math.Min(maxFitW, maxFitH);
            float fitScale = Math.Min(clampedRaw, maxFit);
            float minScale = maxFit < 1.0f ? Math.Max(0.75f, maxFit) : 1.0f;
            return (float)MathUtil.Clamp(fitScale, minScale, 3.0);
        }

        protected float DetectClampedDpi(int baseW, int baseH)
        {
            return DetectClampedDpi(baseW, baseH, Cursor.Position, 16);
        }

        protected float DetectClampedDpi(int baseW, int baseH, Point screenPt, int marginPx)
        {
            Rectangle wa = Screen.FromPoint(screenPt).WorkingArea;
            return ClampScaleToWorkingArea(DesktopPet.DetectDpi(screenPt), baseW, baseH, wa, marginPx);
        }

        protected void EnsureCardSize(int baseW, int baseH, float scale)
        {
            EnsureCardSize(baseW, baseH, scale, 12);
        }

        protected void EnsureCardSize(int baseW, int baseH, float scale, int closeTopPx)
        {
            baseCardW = Math.Max(200, baseW);
            baseCardH = Math.Max(140, baseH);
            uiScale = (float)MathUtil.Clamp(scale, 0.75, 3.0);
            int w = S(baseCardW), h = S(baseCardH);
            if (Width != w || Height != h)
                Size = new Size(w, h);
            rClose = new Rectangle(w - S(42), S(closeTopPx), S(28), S(28));
            dragHeaderHeight = S(52);
        }

        protected void PositionBottomRight()
        {
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            DaylightCardStack.RegisterAndReflow(this, wa);
        }

        protected void PositionCentered()
        {
            DaylightCardStack.UnregisterAndReflow(this);
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (wa.Height - Height) / 2;
            int margin = 12;
            int maxX = Math.Max(wa.Left + margin, wa.Right - Width - margin);
            int maxY = Math.Max(wa.Top + margin, wa.Bottom - Height - margin);
            Location = new Point(
                Math.Min(maxX, Math.Max(wa.Left + margin, x)),
                Math.Min(maxY, Math.Max(wa.Top + margin, y)));
        }

        protected virtual bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            return false;
        }

        protected void ApplyRescaledBounds(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea, Action<float> rebuildFn)
        {
            float oldScale = Math.Max(0.5f, uiScale);
            if (rebuildFn != null) rebuildFn(newScale);
            float ratio = uiScale / oldScale;
            if (dragging && Math.Abs(ratio - 1.0f) > 0.005f)
            {
                dragStart = new Point(
                    Math.Max(0, Math.Min(Width - 1, (int)Math.Round(dragStart.X * ratio))),
                    Math.Max(0, Math.Min(Height - 1, (int)Math.Round(dragStart.Y * ratio))));
            }

            int margin = 12;
            int minX = targetWorkingArea.Left + margin;
            int maxX = Math.Max(minX, targetWorkingArea.Right - Width - margin);
            int minY = targetWorkingArea.Top + margin;
            int maxY = Math.Max(minY, targetWorkingArea.Bottom - Height - margin);
            Location = new Point(
                Math.Min(maxX, Math.Max(minX, suggestedRect.Left)),
                Math.Min(maxY, Math.Max(minY, suggestedRect.Top)));
            Invalidate(true);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Ui.WM_DPICHANGED && !handlingDpiChanged)
            {
                int dpiX = (int)(m.WParam.ToInt64() & 0xFFFF);
                if (dpiX >= 72 && dpiX <= 480)
                {
                    handlingDpiChanged = true;
                    try
                    {
                        Rectangle suggested = Bounds;
                        if (m.LParam != IntPtr.Zero)
                        {
                            NativeRect nr = (NativeRect)Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
                            suggested = Rectangle.FromLTRB(nr.Left, nr.Top, nr.Right, nr.Bottom);
                        }
                        Point probe = new Point(
                            suggested.Left + Math.Max(1, suggested.Width / 2),
                            suggested.Top + Math.Min(24, Math.Max(1, suggested.Height / 2)));
                        Rectangle wa = Screen.FromPoint(probe).WorkingArea;
                        float newScale = ClampScaleToWorkingArea(dpiX / 96.0f, baseCardW, baseCardH, wa, 16);
                        if (OnDpiScaleChanged(newScale, suggested, wa))
                        {
                            m.Result = IntPtr.Zero;
                            return;
                        }
                    }
                    catch { }
                    finally { handlingDpiChanged = false; }
                }
            }
            base.WndProc(ref m);
        }

        public void ApplyPalette()
        {
            ApplyPaletteForMode(ResolveThemeMode());
        }

        public void ApplyPalette(bool isDark)
        {
            ApplyPalette();
        }

        public void ApplyTheme(bool dark)
        {
            ApplyPaletteForMode(0);
        }

        public void ApplyPaletteForMode(int themeMode)
        {
            pal = WarmPalette.CreateForMode(themeMode);
            BackColor = pal.WindowBg;
            OnPaletteApplied();
            Invalidate(true);
        }

        protected abstract void OnPaletteApplied();

        protected virtual void OnRequestDismiss()
        {
            TactilePopupMenu.CloseActive();
            Hide();
        }

        public virtual void CloseForQuit()
        {
            TactilePopupMenu.CloseActive();
            DaylightCardStack.UnregisterAndReflow(this);
            allowRealClose = true;
            Close();
        }

        protected void PaintCloseButton(Graphics g, bool hovered)
        {
            if (hovered)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(20, pal.Text)))
                    g.FillEllipse(br, rClose);
            }
            float cx = rClose.Left + rClose.Width * 0.5f;
            float cy = rClose.Top + rClose.Height * 0.5f;
            float d = S(4);
            using (Pen xp = new Pen(hovered ? pal.Text : pal.SubText, Math.Max(1.5f, 1.6f * uiScale)))
            {
                xp.StartCap = LineCap.Round;
                xp.EndCap = LineCap.Round;
                g.DrawLine(xp, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(xp, cx + d, cy - d, cx - d, cy + d);
            }
        }

        protected void PaintFooterTray(Graphics g, int topY)
        {
            if (topY <= 0 || topY >= Height - 2) return;
            Color trayCol = UiPaint.Blend(pal.WindowBg, pal.SidebarBg, 0.50f);
            using (SolidBrush br = new SolidBrush(trayCol))
                g.FillRectangle(br, 1, topY, Width - 2, Height - topY - 1);
            UiPaint.DrawInsetDivider(g, 1, Width - 1, topY, pal.Hairline);
        }

        protected void PaintOuterHairline(Graphics g, Color borderCol)
        {
            if (Width < 4 || Height < 4) return;
            using (Pen sheen = new Pen(Color.FromArgb(185, 255, 255, 255), 1.0f))
                g.DrawLine(sheen, 1, 1, Width - 2, 1);
            using (Pen pen = new Pen(borderCol, 1.0f))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected void PaintCardHeader(
            Graphics g, Color accentBar, string title,
            string badgeText, Color badgeBg, Color badgeFg)
        {
            PaintCardHeaderInternal(g, accentBar, title, badgeText, badgeBg, badgeFg, false);
        }

        protected void PaintEnvelopeCardHeader(
            Graphics g, Color emblemColor, string title,
            string badgeText, Color badgeBg, Color badgeFg)
        {
            PaintCardHeaderInternal(g, emblemColor, title, badgeText, badgeBg, badgeFg, true);
        }

        void PaintCardHeaderInternal(
            Graphics g, Color accentCol, string title,
            string badgeText, Color badgeBg, Color badgeFg, bool useEnvelopeEmblem)
        {
            g.TextRenderingHint = UiFonts.Rendering;
            int pad = S(22);
            Font fTitle = UiFonts.Heading(uiScale);
            Font fBadge = UiFonts.Medium(12.4f * uiScale);

            using (SolidBrush hdrBr = new SolidBrush(Color.FromArgb(110, pal.SurfaceLift)))
                g.FillRectangle(hdrBr, 1, 1, Width - 2, S(55));

            int titleX;
            if (useEnvelopeEmblem)
            {
                RectangleF embR = new RectangleF(pad, 13f * uiScale, 30f * uiScale, 30f * uiScale);
                using (GraphicsPath ep = UiPaint.MakeRoundRect(embR, 9f * uiScale))
                using (LinearGradientBrush ebr = new LinearGradientBrush(embR, UiPaint.Shift(accentCol, 14), UiPaint.Shift(accentCol, -10), LinearGradientMode.Vertical))
                    g.FillPath(ebr, ep);

                // Crisp white vector envelope inside warm honey-coral seal
                float ex = embR.X + embR.Width * 0.20f;
                float ey = embR.Y + embR.Height * 0.27f;
                float ew = embR.Width * 0.60f;
                float eh = embR.Height * 0.46f;
                using (Pen ePen = new Pen(Color.FromArgb(255, 253, 249), Math.Max(1.4f, 1.55f * uiScale)))
                {
                    ePen.StartCap = ePen.EndCap = LineCap.Round;
                    ePen.LineJoin = LineJoin.Round;
                    using (GraphicsPath rectP = UiPaint.MakeRoundRect(new RectangleF(ex, ey, ew, eh), Math.Max(1.8f, 2.2f * uiScale)))
                        g.DrawPath(ePen, rectP);
                    g.DrawLines(ePen, new PointF[]
                    {
                        new PointF(ex + ew * 0.08f, ey + eh * 0.14f),
                        new PointF(ex + ew * 0.50f, ey + eh * 0.56f),
                        new PointF(ex + ew * 0.92f, ey + eh * 0.14f)
                    });
                }
                titleX = pad + S(38);
            }
            else
            {
                using (GraphicsPath barPath = UiPaint.MakeRoundRect(new RectangleF(pad, 17f * uiScale, 4f * uiScale, 22f * uiScale), 2f * uiScale))
                using (SolidBrush bar = new SolidBrush(accentCol))
                    g.FillPath(bar, barPath);
                titleX = pad + S(12);
            }

            int bw = (int)Math.Ceiling(g.MeasureString(badgeText ?? "", fBadge).Width) + S(22);
            Rectangle badgeRect = new Rectangle(rClose.Left - S(10) - bw, S(15), bw, S(26));

            int titleW = Math.Max(S(110), badgeRect.Left - titleX - S(10));
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title ?? "", fTitle, tb, new RectangleF(titleX, 11f * uiScale, titleW, 34f * uiScale), SfLeft);

            if (!string.IsNullOrEmpty(badgeText))
            {
                using (GraphicsPath bp = UiPaint.MakeRoundRect(badgeRect, S(13)))
                {
                    using (SolidBrush bb = new SolidBrush(badgeBg))
                        g.FillPath(bb, bp);
                    using (Pen bpen = new Pen(Color.FromArgb(62, badgeFg), 0.95f))
                        g.DrawPath(bpen, bp);
                }
                using (SolidBrush bt = new SolidBrush(badgeFg))
                    g.DrawString(badgeText, fBadge, bt, badgeRect, SfCenter);
            }

            PaintCloseButton(g, hoverClose);
            UiPaint.DrawInsetDivider(g, 1, Width - 1, S(56), pal.Hairline);
        }

        protected int DrawKeycapHint(Graphics g, int x, int y, string key, string label, Font fMicro)
        {
            Font keyFont = UiFonts.Keycap(13f * uiScale);
            int kh = Math.Max(S(20), (int)Math.Ceiling(keyFont.GetHeight(g)) + S(5));
            int kw = Math.Max(S(24), (int)Math.Ceiling(g.MeasureString(key, keyFont).Width) + S(10));
            Rectangle kr = new Rectangle(x, y, kw, kh);
            UiPaint.DrawKeycap(g, kr, key, keyFont, pal, false);
            int lw = (int)Math.Ceiling(g.MeasureString(label, fMicro).Width) + S(4);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(label, fMicro, sb, new RectangleF(kr.Right + S(5), y, lw, kh), SfLeft);
            return kr.Right + S(5) + lw;
        }

        protected static string NormalizeCrlf(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");
        }

        protected static Color HostedSheetBackColor(WarmPalette p)
        {
            Color s = (p ?? WarmPalette.Default).Surface;
            return Color.FromArgb(s.A, Math.Max(0, s.R - 1), Math.Max(0, s.G - 2), Math.Max(0, s.B - 3));
        }

        protected static TextBox CreateReadOnlyBox()
        {
            return new UiTextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                BorderStyle = BorderStyle.None,
                ScrollBars = ScrollBars.None,
                TabStop = false
            };
        }

        protected static void SyncReadOnlyScrollBars(TextBox box)
        {
            if (box == null || box.IsDisposed) return;
            string txt = box.Text ?? "";
            bool needsScroll = false;
            if (box.Width > 28 && box.Height > 16 && txt.Length > 0)
            {
                int availW = Math.Max(24, box.ClientSize.Width - 4);
                Size measured = TextRenderer.MeasureText(
                    txt, box.Font, new Size(availW, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                needsScroll = measured.Height > box.ClientSize.Height - 2;
            }
            ScrollBars desired = needsScroll ? ScrollBars.Vertical : ScrollBars.None;
            if (box.ScrollBars != desired)
            {
                Color bg = box.BackColor, fg = box.ForeColor;
                int selStart = box.SelectionStart;
                box.ScrollBars = desired;
                box.BackColor = bg;
                box.ForeColor = fg;
                if (selStart >= 0 && selStart <= box.TextLength)
                {
                    box.SelectionStart = selStart;
                    box.SelectionLength = 0;
                }
            }
        }

        protected static void SetReadOnlyText(TextBox box, string text)
        {
            string norm = NormalizeCrlf(text);
            box.Text = norm;
            box.SelectionStart = 0;
            box.SelectionLength = 0;
            SyncReadOnlyScrollBars(box);
        }

        protected static void DrawLeftText(Graphics g, string text, Font font, Color color, RectangleF bounds)
        {
            using (SolidBrush br = new SolidBrush(color))
                g.DrawString(text ?? "", font, br, bounds, SfLeft);
        }

        protected static void DrawWrappedText(Graphics g, string text, Font font, Color color, RectangleF bounds)
        {
            using (SolidBrush br = new SolidBrush(color))
                g.DrawString(text ?? "", font, br, bounds, SfLeftWrap);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                if (InBottomRightStack) DaylightCardStack.UnregisterAndReflow(this);
            }
            else if (InBottomRightStack && !UserManuallyMoved)
            {
                DaylightCardStack.ReflowForWorkingArea(StackWorkingArea, this);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (!e.Handled && e.KeyCode == Keys.Escape) { OnRequestDismiss(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowRealClose && !Modal &&
                e.CloseReason != CloseReason.WindowsShutDown &&
                e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                OnRequestDismiss();
                return;
            }
            DaylightCardStack.UnregisterAndReflow(this);
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DaylightCardStack.UnregisterAndReflow(this);
            base.Dispose(disposing);
        }

        protected void BeginHeaderDrag(Point pt)
        {
            dragging = true;
            dragStart = pt;
            if (InBottomRightStack && !UserManuallyMoved)
            {
                UserManuallyMoved = true;
                DaylightCardStack.UnregisterAndReflow(this);
            }
        }

        protected bool StepHeaderDrag(Point pt)
        {
            if (!dragging) return false;
            Location = new Point(Location.X + pt.X - dragStart.X, Location.Y + pt.Y - dragStart.Y);
            return true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (rClose.Contains(e.Location)) { OnRequestDismiss(); return; }
            if (e.Y < dragHeaderHeight) BeginHeaderDrag(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (StepHeaderDrag(e.Location)) return;
            bool hc = rClose.Contains(e.Location);
            if (hc != hoverClose) { hoverClose = hc; Cursor = hc ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }
    }

    // ── Card 1: Collaboration Approval Card (招人 / 编组 / 派活点头卡) ───────────
    internal sealed class CollaborationCardWindow : DaylightCardForm
    {
        const int BaseW = 544;
        const int BaseH = 412;

        public event Action<string, string> DecisionSubmitted; // (intentId, "approve" | "reject")
        public event Action RequestOpenWorkbench;

        readonly RoundCardBox detailCard = new RoundCardBox();
        readonly TextBox detailBox = CreateReadOnlyBox();
        readonly Label hintLabel = new UiLabel();
        readonly PillButton btnOpenBoard = new PillButton();
        readonly PillButton btnReject = new PillButton();
        readonly PillButton btnApprove = new PillButton();

        CollaborationCardView current;
        public string CurrentIntentId { get { return current != null ? current.Id : null; } }

        public CollaborationCardWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            detailCard.Host(detailBox);
            Controls.Add(detailCard);

            hintLabel.AutoEllipsis = true;
            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(hintLabel);

            btnOpenBoard.Text = I18n.T("在工作台查看", "View in Studio");
            btnOpenBoard.Variant = PillVariant.Secondary;
            btnOpenBoard.Click += delegate { Action cb = RequestOpenWorkbench; if (cb != null) cb(); };
            Controls.Add(btnOpenBoard);

            btnReject.Text = I18n.T("先不用", "Skip");
            btnReject.Variant = PillVariant.Secondary;
            btnReject.Click += delegate { Submit("reject"); };
            Controls.Add(btnReject);

            btnApprove.Text = I18n.T("同意放手去干", "Approve");
            btnApprove.Variant = PillVariant.Primary;
            btnApprove.Click += delegate { Submit("approve"); };
            Controls.Add(btnApprove);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowCard(CollaborationCardView card)
        {
            if (card == null) return;
            current = card;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            SetReadOnlyText(detailBox, string.IsNullOrWhiteSpace(card.Detail)
                ? (card.Summary ?? I18n.T("请确认是否同意助理执行此协作安排。", "Review the proposed assignment before continuing."))
                : card.Detail);
            hintLabel.Text = I18n.T("同意后才会执行。关闭可稍后处理，点「先不用」会取消。", "Close to decide later. Skip cancels this request.");

            PositionBottomRight();
            Show();
            Activate();
            Invalidate();
        }

        public void DismissIfMatches(string intentId)
        {
            if (current != null && (string.IsNullOrEmpty(intentId) || current.Id == intentId))
            {
                current = null;
                if (Visible) Hide();
            }
        }

        void Submit(string decision)
        {
            if (current == null) return;
            string id = current.Id;
            btnApprove.Enabled = btnReject.Enabled = false;
            hintLabel.Text = I18n.T("正在传达你的决定...", "Sending your decision…");

            Action<string, string> cb = DecisionSubmitted;
            current = null;
            Hide();
            btnApprove.Enabled = btnReject.Enabled = true;
            if (cb != null) cb(id, decision);
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            detailBox.Font = UiFonts.GetPx(CardBodyFontPx * uiScale);
            hintLabel.Font = UiFonts.GetPx(CardHintFontPx * uiScale);
            btnOpenBoard.Font = UiFonts.ControlText(uiScale);
            Font fBtn = UiFonts.ActionText(uiScale);
            btnReject.Font = btnApprove.Font = fBtn;

            int pad = S(22);
            detailCard.CornerRadius = S(12);
            detailCard.Pad = S(18);
            detailCard.SetBounds(pad, S(118), Width - pad * 2, S(164));
            detailCard.LayoutHosted();
            SyncReadOnlyScrollBars(detailBox);

            hintLabel.SetBounds(pad, S(290), Width - pad * 2, S(34));
            int btnY = S(354), btnH = S(40);
            btnOpenBoard.CornerRadius = btnApprove.CornerRadius = btnReject.CornerRadius = S(9);
            btnOpenBoard.SetBounds(pad, btnY, S(128), btnH);
            btnApprove.SetBounds(Width - pad - S(146), btnY, S(146), btnH);
            btnReject.SetBounds(btnApprove.Left - S(98), btnY, S(90), btnH);
        }

        protected override void OnPaletteApplied()
        {
            detailCard.ApplyPalette(pal);
            detailBox.BackColor = HostedSheetBackColor(pal);
            detailBox.ForeColor = pal.Text;
            hintLabel.ForeColor = pal.SubText;
            hintLabel.BackColor = pal.WindowBg;
            btnOpenBoard.ApplyPalette(pal);
            btnReject.ApplyPalette(pal);
            btnApprove.ApplyPalette(pal);
        }

        static string KindBadgeLabel(string kind)
        {
            switch (kind)
            {
                case "hire": return I18n.T("协作 · 招新帮手", "Team · Add helper");
                case "section": return I18n.T("协作 · 组建编组", "Team · Create group");
                case "delegate": return I18n.T("协作 · 分工派活", "Team · Assign work");
                default: return I18n.T("协作点头", "Team approval");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            string botName = current != null && !string.IsNullOrEmpty(current.FromBotName) ? current.FromBotName : I18n.T("私人助理", "Personal assistant");
            string kind = current != null ? current.Kind : "delegate";
            bool isSection = kind == "section";
            Color accentBar = isSection ? pal.Success : pal.Accent;
            Color badgeBg = isSection ? Color.FromArgb(234, 246, 237) : pal.AccentSoft;

            PaintCardHeader(g, accentBar, botName + I18n.T(" 想请你点个头", " needs approval"), KindBadgeLabel(kind), badgeBg, accentBar);

            string headline = current != null && !string.IsNullOrEmpty(current.Title)
                ? current.Title
                : (current != null ? current.Summary : I18n.T("等待你点头确认", "Waiting for approval"));
            DrawWrappedText(g, headline, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(S(22), S(64), Width - S(44), S(48)));

            PaintFooterTray(g, S(334));
            PaintOuterHairline(g, pal.Hairline);
        }
    }

    // ── Card 2: Task Acceptance Card (交差验收卡) ─────────────────────────────
    internal sealed class AcceptanceCardWindow : DaylightCardForm
    {
        const int BaseW = 552;
        const int BaseH = 474;

        public event Action<string, bool, string> DecisionSubmitted; // (taskId, approve, note)
        public event Action<string, string> RequestOpenArtifact;     // (botId, artifactPath)

        readonly RoundCardBox summaryCard = new RoundCardBox();
        readonly TextBox summaryBox = CreateReadOnlyBox();
        readonly RoundInputBox noteInput = new RoundInputBox();
        readonly Label hintLabel = new UiLabel();
        readonly PillButton btnOpenArtifact = new PillButton();
        readonly PillButton btnRevise = new PillButton();
        readonly PillButton btnAccept = new PillButton();

        AcceptanceCardView current;
        public string CurrentTaskId { get { return current != null ? current.TaskId : null; } }

        public AcceptanceCardWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            summaryCard.Host(summaryBox);
            Controls.Add(summaryCard);

            noteInput.PlaceholderText = I18n.T("补充验收说明（选填）", "Review note (optional)");
            noteInput.InputKeyDown += OnNoteInputKeyDown;
            Controls.Add(noteInput);

            hintLabel.AutoEllipsis = true;
            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(hintLabel);

            btnOpenArtifact.Text = I18n.T("打开成果文件", "Open files");
            btnOpenArtifact.Variant = PillVariant.SoftAccent;
            btnOpenArtifact.Click += OnOpenArtifactClick;
            Controls.Add(btnOpenArtifact);

            btnRevise.Text = I18n.T("拒绝验收", "Reject");
            btnRevise.Variant = PillVariant.Secondary;
            btnRevise.Click += delegate { SubmitRevision(); };
            Controls.Add(btnRevise);

            btnAccept.Text = I18n.T("验收通过", "Accept");
            btnAccept.Variant = PillVariant.Primary;
            btnAccept.Click += delegate { Submit(true); };
            Controls.Add(btnAccept);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowCard(AcceptanceCardView card)
        {
            if (card == null) return;
            bool sameTask = current != null && current.TaskId == card.TaskId;
            current = card;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            StringBuilder sb = new StringBuilder();
            sb.Append(string.IsNullOrWhiteSpace(card.Summary) ? I18n.T("助理已完成这项分工，请你过目确认。", "The result is ready. Please review it.") : card.Summary.Trim());
            if (card.ArtifactPaths != null && card.ArtifactPaths.Count > 0)
            {
                sb.AppendLine().AppendLine().AppendLine(I18n.T("成果文件（共 ", "Files (") + card.ArtifactPaths.Count + I18n.T(" 份）：", ") · "));
                for (int i = 0; i < card.ArtifactPaths.Count; i++)
                    sb.AppendLine("· " + card.ArtifactPaths[i]);
            }
            SetReadOnlyText(summaryBox, sb.ToString());
            if (!sameTask) noteInput.RealText = card.DraftNote ?? "";

            bool hasArts = card.ArtifactPaths != null && card.ArtifactPaths.Count > 0;
            btnOpenArtifact.Visible = hasArts;
            btnOpenArtifact.Text = (hasArts && card.ArtifactPaths.Count > 1)
                ? (I18n.T("打开成果文件 (", "Open files (") + card.ArtifactPaths.Count + ")")
                : I18n.T("打开成果文件", "Open files");
            hintLabel.Text = I18n.T("通过或拒绝都会结束这项任务。关闭后可从托盘继续处理。", "Accept or reject to end the task. Close to review later from the tray.");

            PositionBottomRight();
            Show();
            Activate();
            Invalidate();
        }

        public void DismissIfMatches(string taskId)
        {
            if (current != null && (string.IsNullOrEmpty(taskId) || current.TaskId == taskId))
            {
                current = null;
                if (Visible) Hide();
            }
        }

        void OnNoteInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift && !string.IsNullOrWhiteSpace(noteInput.RealText))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                btnAccept.Focus();
            }
        }

        void SubmitRevision()
        {
            if (current != null && TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("拒绝验收并结束任务", "Reject and end task?"),
                I18n.T("这项任务会以拒绝状态结束，助手不会自动重做。若要修改成果，可先关闭卡片，在对话里说明修改要求。", "Rejected tasks end without a retry. For revisions, close this card first and ask for changes in the chat."),
                I18n.T("拒绝并结束", "Reject & end"), I18n.T("返回检查", "Back"), true)) Submit(false);
        }

        void OnOpenArtifactClick(object sender, EventArgs e)
        {
            if (current == null || current.ArtifactPaths == null || current.ArtifactPaths.Count == 0) return;
            if (current.ArtifactPaths.Count == 1)
            {
                Action<string, string> cb = RequestOpenArtifact;
                if (cb != null) cb(current.BotId, current.ArtifactPaths[0]);
                return;
            }
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            string botId = current.BotId;
            for (int i = 0; i < current.ArtifactPaths.Count; i++)
            {
                string capturedPath = current.ArtifactPaths[i];
                string label = Path.GetFileName(capturedPath);
                if (string.IsNullOrEmpty(label)) label = capturedPath;
                items.Add(TactileMenuItem.Action(
                    label,
                    delegate { Action<string, string> cb = RequestOpenArtifact; if (cb != null) cb(botId, capturedPath); },
                    rightHint: I18n.T("打开", "Open")));
            }
            Rectangle anchorScreenRect = btnOpenArtifact.RectangleToScreen(btnOpenArtifact.ClientRectangle);
            TactilePopupMenu.ShowBelow(this, anchorScreenRect, items, pal, uiScale, S(200));
        }

        void Submit(bool approve)
        {
            if (current == null) return;
            string taskId = current.TaskId;
            string note = noteInput.RealText.Trim();
            current.DraftNote = noteInput.RealText;
            btnAccept.Enabled = btnRevise.Enabled = false;
            hintLabel.Text = approve ? I18n.T("正在提交验收…", "Submitting…") : I18n.T("正在提交拒绝原因…", "Sending reason…");

            Action<string, bool, string> cb = DecisionSubmitted;
            current = null;
            Hide();
            btnAccept.Enabled = btnRevise.Enabled = true;
            if (cb != null) cb(taskId, approve, note);
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            Font fBody = UiFonts.GetPx(CardBodyFontPx * uiScale);
            Font fSmall = UiFonts.ControlText(uiScale);
            Font fBtn = UiFonts.ActionText(uiScale);

            summaryBox.Font = noteInput.Font = fBody;
            hintLabel.Font = UiFonts.GetPx(CardHintFontPx * uiScale);
            btnOpenArtifact.Font = fSmall;
            btnRevise.Font = btnAccept.Font = fBtn;

            int pad = S(22);
            summaryCard.CornerRadius = S(12);
            summaryCard.Pad = S(18);
            summaryCard.SetBounds(pad, S(118), Width - pad * 2, S(160));
            summaryCard.LayoutHosted();
            SyncReadOnlyScrollBars(summaryBox);

            noteInput.CornerRadius = S(10);
            noteInput.PadX = S(14);
            noteInput.PadY = S(10);
            noteInput.SetBounds(pad, S(290), Width - pad * 2, S(48));

            hintLabel.SetBounds(pad, S(348), Width - pad * 2, S(34));
            int btnY = S(416), btnH = S(40);
            btnOpenArtifact.CornerRadius = btnRevise.CornerRadius = btnAccept.CornerRadius = S(9);
            btnOpenArtifact.SetBounds(pad, btnY, S(160), btnH);
            btnAccept.SetBounds(Width - pad - S(118), btnY, S(118), btnH);
            btnRevise.SetBounds(btnAccept.Left - S(116), btnY, S(108), btnH);
        }

        protected override void OnPaletteApplied()
        {
            summaryCard.ApplyPalette(pal);
            summaryBox.BackColor = HostedSheetBackColor(pal);
            summaryBox.ForeColor = pal.Text;
            noteInput.ApplyPalette(pal);
            hintLabel.ForeColor = pal.SubText;
            hintLabel.BackColor = pal.WindowBg;
            btnOpenArtifact.ApplyPalette(pal);
            btnRevise.ApplyPalette(pal);
            btnAccept.ApplyPalette(pal);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            string botName = current != null && !string.IsNullOrEmpty(current.BotName) ? current.BotName : I18n.T("私人助理", "Personal assistant");
            PaintCardHeader(g, pal.Success, botName + I18n.T(" 提交了任务结果", " submitted a result"), I18n.T("成果待验收", "Ready for review"), Color.FromArgb(234, 246, 237), pal.Success);

            string obj = current != null && !string.IsNullOrEmpty(current.Objective) ? current.Objective : I18n.T("已完成指定任务", "Task complete");
            DrawWrappedText(g, obj, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(S(22), S(64), Width - S(44), S(48)));

            PaintFooterTray(g, S(396));
            PaintOuterHairline(g, pal.Hairline);
        }
    }

    // ── Card 3: Pet Egg Inspection & Adoption Card (萌宠蛋安检与领养卡) ───────
    internal sealed class PetEggAdoptWindow : DaylightCardForm
    {
        const int BaseW = 596;
        const int BaseH = 558;

        public event Action<string> AdoptConfirmed; // (filePath)
        public event Action AdoptCancelled;

        readonly RoundCardBox checklistCard = new RoundCardBox();
        readonly TextBox checklistBox = CreateReadOnlyBox();
        readonly Label hintLabel = new UiLabel();
        readonly PillButton btnCancel = new PillButton();
        readonly PillButton btnConfirm = new PillButton();

        readonly Timer previewTimer = new Timer();
        readonly Stopwatch animClock = new Stopwatch();
        CapyRenderer previewRenderer;

        PetEggInspection current;
        string currentFilePath = "";
        Rectangle rStage;
        Rectangle rMetaCard;

        public PetEggAdoptWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            checklistCard.Host(checklistBox);
            Controls.Add(checklistCard);

            hintLabel.AutoEllipsis = true;
            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(hintLabel);

            btnCancel.Text = I18n.T("取消", "Cancel");
            btnCancel.Variant = PillVariant.Secondary;
            btnCancel.Click += delegate { CancelAdopt(); };
            Controls.Add(btnCancel);

            btnConfirm.Text = I18n.T("确认领养并派驻右边缘", "Adopt & dock");
            btnConfirm.Variant = PillVariant.Primary;
            btnConfirm.Click += delegate { ConfirmAdopt(); };
            Controls.Add(btnConfirm);

            previewTimer.Interval = 33;
            previewTimer.Tick += delegate
            {
                if (Visible && current != null) Invalidate(rStage);
                else StopPreviewAnim();
            };

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowInspection(PetEggInspection inspection, string filePath)
        {
            PrepareInspection(inspection, filePath);
            PositionBottomRight();
            Show();
            Activate();
            StartPreviewAnim();
            Invalidate();
        }

        public DialogResult ShowInspectionDialog(IWin32Window owner, PetEggInspection inspection, string filePath)
        {
            PrepareInspection(inspection, filePath);
            PositionCentered();
            StartPreviewAnim();
            try { return owner != null ? ShowDialog(owner) : ShowDialog(); }
            finally { StopPreviewAnim(); }
        }

        void PrepareInspection(PetEggInspection inspection, string filePath)
        {
            current = inspection ?? new PetEggInspection { Ok = false, Error = I18n.T("未提供萌宠蛋内容", "No pet egg provided.") };
            currentFilePath = filePath ?? "";

            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            int renderPx = Math.Max(180, Math.Min(360, S(220)));
            if (previewRenderer == null) previewRenderer = new CapyRenderer(renderPx);
            else previewRenderer.Resize(renderPx);

            StringBuilder sb = new StringBuilder();
            if (current.PermissionLines != null && current.PermissionLines.Count > 0)
            {
                for (int i = 0; i < current.PermissionLines.Count; i++)
                {
                    if (i > 0) sb.AppendLine();
                    sb.Append(current.PermissionLines[i]);
                }
            }
            else if (!current.Ok)
            {
                sb.Append(I18n.T("未通过安检：", "Check failed · ") + (string.IsNullOrEmpty(current.Error) ? I18n.T("该萌宠蛋文件不完整或不可信", "Incomplete or untrusted pet egg") : current.Error));
            }
            else
            {
                sb.Append(I18n.T("未发现高风险权限，领养后将在独立隔离工位运行", "No high-risk permissions detected. This pet uses a separate workspace."));
            }
            SetReadOnlyText(checklistBox, sb.ToString());

            btnConfirm.Enabled = current.Ok;
            hintLabel.Text = current.Ok
                ? I18n.T("确认后将领养这位桌宠总管并派驻右边缘，随时可暂停或移出", "The new pet will dock on the right. Pause or remove it anytime.")
                : (string.IsNullOrEmpty(current.Error) ? I18n.T("安全体检未通过，已禁止领养", "Adoption blocked. Safety check failed.") : current.Error);
            hintLabel.ForeColor = current.Ok ? pal.SubText : pal.Danger;
        }

        void StartPreviewAnim() { animClock.Restart(); previewTimer.Start(); }
        void StopPreviewAnim() { previewTimer.Stop(); animClock.Stop(); }

        void ConfirmAdopt()
        {
            if (current == null || !current.Ok) return;
            string fp = currentFilePath;
            StopPreviewAnim();
            if (Modal) DialogResult = DialogResult.OK;
            else Hide();
            Action<string> cb = AdoptConfirmed;
            if (cb != null) cb(fp);
        }

        void CancelAdopt()
        {
            StopPreviewAnim();
            if (Modal) DialogResult = DialogResult.Cancel;
            else Hide();
            Action cb = AdoptCancelled;
            if (cb != null) cb();
        }

        protected override void OnRequestDismiss() { CancelAdopt(); }

        public override void CloseForQuit()
        {
            StopPreviewAnim();
            base.CloseForQuit();
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
                int renderPx = Math.Max(180, Math.Min(360, S(220)));
                if (previewRenderer != null) previewRenderer.Resize(renderPx);
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            checklistBox.Font = UiFonts.GetPx(CardBodyFontPx * uiScale);
            hintLabel.Font = UiFonts.GetPx(CardHintFontPx * uiScale);
            Font fBtn = UiFonts.ActionText(uiScale);
            btnCancel.Font = btnConfirm.Font = fBtn;

            int pad = S(22);
            rStage = new Rectangle(pad, S(68), S(162), S(168));
            int metaLeft = rStage.Right + S(16);
            rMetaCard = new Rectangle(metaLeft, S(68), Width - pad - metaLeft, S(168));

            checklistCard.CornerRadius = S(12);
            checklistCard.Pad = S(18);
            checklistCard.SetBounds(pad, S(276), Width - pad * 2, S(154));
            checklistCard.LayoutHosted();
            SyncReadOnlyScrollBars(checklistBox);

            hintLabel.SetBounds(pad, S(438), Width - pad * 2, S(34));
            int btnY = S(500), btnH = S(40);
            btnCancel.CornerRadius = btnConfirm.CornerRadius = S(9);
            btnConfirm.SetBounds(Width - pad - S(224), btnY, S(224), btnH);
            btnCancel.SetBounds(btnConfirm.Left - S(94), btnY, S(86), btnH);
        }

        protected override void OnPaletteApplied()
        {
            checklistCard.ApplyPalette(pal);
            checklistBox.BackColor = HostedSheetBackColor(pal);
            checklistBox.ForeColor = pal.Text;
            hintLabel.BackColor = pal.WindowBg;
            hintLabel.ForeColor = (current != null && !current.Ok) ? pal.Danger : pal.SubText;
            btnCancel.ApplyPalette(pal);
            btnConfirm.ApplyPalette(pal);
        }

        internal static string FormatFriendlyOrigin(PetEggInspection ins)
        {
            if (ins == null) return I18n.T("来源：未知来源", "Source unknown");
            string pub = (ins.PublisherName ?? "").Trim();
            bool isOfficial = pub.IndexOf("官方", StringComparison.OrdinalIgnoreCase) >= 0
                || pub.IndexOf("HiveNex", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isOfficial)
            {
                return ins.Verified
                    ? I18n.T("来源：官方工坊 · 已通过安全防篡改核验", "Official workshop · Signature verified")
                    : I18n.T("来源：官方工坊 · 待签名核验", "Official workshop · Verification pending");
            }
            if (string.IsNullOrEmpty(pub) || pub == "未知来源")
            {
                return ins.Verified
                    ? I18n.T("来源：好友分享 · 已通过防篡改核验", "Shared by a friend · Integrity verified")
                    : I18n.T("来源：好友分享 · 未签名（仅建议接收熟人分享）", "Shared by a friend · Unsigned. Check the sender.");
            }
            return ins.Verified
                ? (I18n.T("来源：", "Source · ") + pub + I18n.T(" · 已通过防篡改核验", " · Integrity verified"))
                : (I18n.T("来源：", "Source · ") + pub + I18n.T(" · 未签名（仅限熟人分享）", " · Unsigned. Verify the sender."));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            bool ok = current != null && current.Ok;
            bool verified = current != null && current.Verified;
            Color accentBar = !ok ? pal.Danger : (verified ? pal.Success : pal.Accent);
            string badgeText = !ok ? I18n.T("安检未通过", "Check failed") : (verified ? I18n.T("已验签名 · 可信来源", "Signature verified") : I18n.T("未签名 · 仅限熟人", "Unsigned · Verify sender"));
            Color badgeBg = !ok ? Color.FromArgb(253, 238, 236) : (verified ? Color.FromArgb(234, 246, 237) : pal.AccentSoft);

            PaintCardHeader(g, accentBar, I18n.T("萌宠蛋安检与领养", "Review pet egg"), badgeText, badgeBg, accentBar);

            // Left: Sunlit Japanese oak desk stage with live 3D pet figurine
            UiPaint.FillSunlitDeskStage(g, rStage, pal, S(14));
            if (previewRenderer != null)
            {
                PetSpec spec = (current != null && current.LookSpec != null) ? current.LookSpec : PetSpec.BuiltIn[0];
                double t = animClock.IsRunning ? animClock.Elapsed.TotalSeconds : 0.4;
                CapyPose pose = CapyMoves.Idle(t);
                pose.Yaw = Math.Sin(t * 0.8) * 0.28;
                pose.LookYaw = Math.Sin(t * 1.1) * 0.14;
                pose.Happy = 0.25 + 0.15 * Math.Sin(t * 2.0);
                pose.FxTime = t;
                Bitmap bmp = previewRenderer.Render(pose, spec);
                if (bmp != null)
                {
                    int drawSize = S(224);
                    int originX = (int)Math.Round(drawSize * (CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits));
                    int originY = (int)Math.Round(drawSize * (CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits));
                    int px = rStage.Left + rStage.Width / 2 - originX;
                    int py = rStage.Bottom - S(18) - originY;
                    using (GraphicsPath clipPath = UiPaint.MakeRoundRect(new RectangleF(rStage.X + 0.5f, rStage.Y + 0.5f, rStage.Width - 1f, rStage.Height - 1f), S(14)))
                    {
                        GraphicsState st = g.Save();
                        g.SetClip(clipPath, CombineMode.Intersect);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(bmp, new Rectangle(px, py, drawSize, drawSize));
                        g.Restore(st);
                    }
                }
            }

            // Right: Elevated 3-layer white porcelain identity card
            UiPaint.FillSoftSurface(g, rMetaCard, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);
            int tx = rMetaCard.Left + S(16);
            int tw = Math.Max(S(80), rMetaCard.Width - S(32));
            string petName = (current != null && !string.IsNullOrEmpty(current.PetName)) ? current.PetName : I18n.T("待领养萌宠", "New pet");
            string role = (current != null && !string.IsNullOrEmpty(current.Role)) ? current.Role : I18n.T("桌面私人助理总管", "Personal assistant");
            string rawVoice = current != null ? current.VoiceName : "";
            string voice = string.IsNullOrWhiteSpace(rawVoice) ? I18n.T("跟随系统默认音色", "System voice") : VoiceEngine.FriendlyVoiceName(rawVoice);
            string originLine = FormatFriendlyOrigin(current);
            string summary = (current != null && !string.IsNullOrEmpty(current.Summary)) ? current.Summary : "";

            Font fMeta = UiFonts.ControlText(uiScale);
            DrawLeftText(g, petName, UiFonts.Heading(uiScale), pal.Text, new RectangleF(tx, rMetaCard.Top + S(12), tw, S(26)));
            DrawLeftText(g, role, UiFonts.GetPx(14.8f * uiScale), pal.SubText, new RectangleF(tx, rMetaCard.Top + S(41), tw, S(24)));
            UiPaint.DrawInsetDivider(g, tx, rMetaCard.Right - S(16), rMetaCard.Top + S(70), pal.Hairline);

            DrawLeftText(g, originLine, fMeta, pal.SubText, new RectangleF(tx, rMetaCard.Top + S(78), tw, S(24)));
            DrawLeftText(g, I18n.T("语音音色：", "Voice · ") + voice, fMeta, pal.SubText, new RectangleF(tx, rMetaCard.Top + S(104), tw, S(24)));
            if (!string.IsNullOrEmpty(summary))
                DrawLeftText(g, summary, fMeta, accentBar, new RectangleF(tx, rMetaCard.Top + S(130), tw, S(24)));

            DrawLeftText(g, I18n.T("安全体检与权限说明", "Permissions & safety"), UiFonts.Medium(15.2f * uiScale), pal.Text, new RectangleF(S(22), S(246), Width - S(44), S(24)));

            PaintFooterTray(g, S(480));
            PaintOuterHairline(g, !ok ? Color.FromArgb(165, pal.Danger) : pal.Hairline);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) StopPreviewAnim();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopPreviewAnim();
                previewTimer.Dispose();
                if (previewRenderer != null) previewRenderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ── Card 4: Peer Contact & Cross-Machine A2A Card (好友宠来找你 / 跨机协作通知卡) ──
    internal sealed class PeerContactCardPayload
    {
        public string AlertId = "";
        public string Kind = "team_handoff"; // "team_handoff" | "team_admit" | "team_message" | "board_wake" | "delegation_in" | "local_handoff"
        public string PeerName = "";
        public string TargetPetName = "";
        public string Title = "";
        public string Summary = "";
        public string RiskText = "";
        public string MetaText = "";
    }

    internal sealed class PeerContactCardWindow : DaylightCardForm
    {
        const int BaseW = 548;
        const int BaseH = 428;

        public event Action<PeerContactCardPayload, string> DecisionSelected; // (payload, "accept" | "decline" | "open" | "dismiss")

        readonly RoundCardBox detailCard = new RoundCardBox();
        readonly TextBox detailBox = CreateReadOnlyBox();
        readonly PillButton btnLeft = new PillButton();
        readonly PillButton btnSecondary = new PillButton();
        readonly PillButton btnPrimary = new PillButton();

        PeerContactCardPayload current;
        string leftAction = "open";
        string secondaryAction = "decline";
        string primaryAction = "accept";
        Rectangle rRiskBanner;

        public string CurrentAlertId { get { return current != null ? current.AlertId : null; } }

        public PeerContactCardWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            detailCard.Host(detailBox);
            Controls.Add(detailCard);

            btnLeft.Text = I18n.T("在工作台看", "Open Studio");
            btnLeft.Variant = PillVariant.Secondary;
            btnLeft.Click += delegate { SubmitDecision(leftAction); };
            Controls.Add(btnLeft);

            btnSecondary.Text = I18n.T("婉拒", "Decline");
            btnSecondary.Variant = PillVariant.Secondary;
            btnSecondary.Click += delegate { SubmitDecision(secondaryAction); };
            Controls.Add(btnSecondary);

            btnPrimary.Text = I18n.T("接下这单", "Accept");
            btnPrimary.Variant = PillVariant.Primary;
            btnPrimary.Click += delegate { SubmitDecision(primaryAction); };
            Controls.Add(btnPrimary);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowCard(PeerContactCardPayload payload)
        {
            if (payload == null) return;
            current = payload;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            ConfigureButtonsForKind(payload.Kind);
            SetReadOnlyText(detailBox, BuildDetailBody(payload));

            PositionBottomRight();
            Show();
            Activate();
            Invalidate();
        }

        public void DismissIfAlert(string alertId)
        {
            if (current != null && (string.IsNullOrEmpty(alertId) || string.Equals(current.AlertId, alertId, StringComparison.Ordinal)))
            {
                current = null;
                if (Visible) Hide();
            }
        }

        void ConfigureButtonsForKind(string kind)
        {
            string k = (kind ?? "").Trim().ToLowerInvariant();
            if (k == "team_admit")
            {
                btnLeft.Visible = true;
                btnLeft.Text = I18n.T("查看详情", "Details");
                leftAction = "open";
                btnSecondary.Text = I18n.T("婉拒", "Decline");
                secondaryAction = "decline";
                btnPrimary.Text = I18n.T("允许加入", "Allow");
                primaryAction = "accept";
            }
            else if (k == "board_wake")
            {
                btnLeft.Visible = false;
                btnSecondary.Text = I18n.T("知道了", "OK");
                secondaryAction = "dismiss";
                btnPrimary.Text = I18n.T("打开协作板", "Open board");
                primaryAction = "open";
            }
            else if (k == "team_message")
            {
                btnLeft.Visible = false;
                btnSecondary.Text = I18n.T("知道了", "OK");
                secondaryAction = "dismiss";
                btnPrimary.Text = I18n.T("去看看", "View");
                primaryAction = "open";
            }
            else
            {
                // team_handoff | delegation_in | local_handoff
                btnLeft.Visible = true;
                btnLeft.Text = I18n.T("在工作台看", "Open Studio");
                leftAction = "open";
                btnSecondary.Text = I18n.T("婉拒", "Decline");
                secondaryAction = "decline";
                btnPrimary.Text = I18n.T("接下这单", "Accept");
                primaryAction = "accept";
            }
            LayoutActionButtons();
        }

        static string BuildDetailBody(PeerContactCardPayload p)
        {
            StringBuilder sb = new StringBuilder();
            string summary = (p.Summary ?? "").Trim();
            if (!string.IsNullOrEmpty(summary))
                sb.Append(summary);
            else
                sb.Append(I18n.T("好友桌宠发来协作请求，请你过目并决定是否接收。", "A pet sent you a request. Review it before accepting."));

            if (!string.IsNullOrWhiteSpace(p.TargetPetName))
                sb.AppendLine().AppendLine().Append(I18n.T("接收桌宠：", "Recipient · ")).Append(p.TargetPetName.Trim());
            if (!string.IsNullOrWhiteSpace(p.MetaText))
                sb.AppendLine().Append(I18n.T("协作说明：", "Details · ")).Append(p.MetaText.Trim());
            return sb.ToString();
        }

        void SubmitDecision(string action)
        {
            if (current == null) return;
            PeerContactCardPayload payload = current;
            btnLeft.Enabled = btnSecondary.Enabled = btnPrimary.Enabled = false;
            current = null;
            Hide();
            btnLeft.Enabled = btnSecondary.Enabled = btnPrimary.Enabled = true;
            Action<PeerContactCardPayload, string> cb = DecisionSelected;
            if (cb != null) cb(payload, action);
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            detailBox.Font = UiFonts.GetPx(CardBodyFontPx * uiScale);
            btnLeft.Font = UiFonts.ControlText(uiScale);
            Font fBtn = UiFonts.ActionText(uiScale);
            btnSecondary.Font = btnPrimary.Font = fBtn;

            int pad = S(22);
            detailCard.CornerRadius = S(12);
            detailCard.Pad = S(18);
            detailCard.SetBounds(pad, S(118), Width - pad * 2, S(162));
            detailCard.LayoutHosted();
            SyncReadOnlyScrollBars(detailBox);

            rRiskBanner = new Rectangle(pad, S(290), Width - pad * 2, S(44));
            LayoutActionButtons();
        }

        void LayoutActionButtons()
        {
            int pad = S(22), y = S(368), h = S(40);
            btnLeft.CornerRadius = btnSecondary.CornerRadius = btnPrimary.CornerRadius = S(9);
            btnLeft.SetBounds(pad, y, S(124), h);
            int primaryW = (btnPrimary.Text != null && btnPrimary.Text.Length >= 5) ? S(132) : S(118);
            int secW = (btnSecondary.Text != null && btnSecondary.Text.Length >= 3) ? S(92) : S(82);
            btnPrimary.SetBounds(Width - pad - primaryW, y, primaryW, h);
            btnSecondary.SetBounds(btnPrimary.Left - secW - S(8), y, secW, h);
        }

        protected override void OnPaletteApplied()
        {
            detailCard.ApplyPalette(pal);
            detailBox.BackColor = HostedSheetBackColor(pal);
            detailBox.ForeColor = pal.Text;
            btnLeft.ApplyPalette(pal);
            btnSecondary.ApplyPalette(pal);
            btnPrimary.ApplyPalette(pal);
        }

        static string ResolveHeaderTitle(PeerContactCardPayload p)
        {
            if (p == null) return I18n.T("好友桌宠来找你", "A friend is here");
            string peer = (p.PeerName ?? "").Trim();
            string target = (p.TargetPetName ?? "").Trim();
            string k = (p.Kind ?? "").Trim().ToLowerInvariant();
            switch (k)
            {
                case "team_handoff":
                case "local_handoff":
                    return string.IsNullOrEmpty(peer) ? I18n.T("好友宠递来一单活", "New task request") : (peer + I18n.T(" 递来一单活", " sent you a task"));
                case "team_admit":
                    return string.IsNullOrEmpty(peer) ? I18n.T("好友宠申请加入团队", "Join request") : (peer + I18n.T(" 申请加入团队", " wants to join"));
                case "team_message":
                    return string.IsNullOrEmpty(peer) ? I18n.T("好友宠给你捎来一句话", "Pet message") : (peer + I18n.T(" 给你捎来一句话", " sent a message"));
                case "board_wake":
                    return string.IsNullOrEmpty(target) ? I18n.T("协作板有人 @ 你的桌宠", "Your pet was mentioned") : (I18n.T("协作板有人 @ ", "Mention · ") + target);
                case "delegation_in":
                    return string.IsNullOrEmpty(peer) ? I18n.T("收到跨机加密委托", "Encrypted request") : (I18n.T("收到 ", "Request from ") + peer + I18n.T(" 的加密委托", " "));
                default:
                    return string.IsNullOrEmpty(peer) ? I18n.T("好友桌宠来找你", "A friend is here") : (peer + I18n.T(" 发来协作通知", " sent an update"));
            }
        }

        static string ResolveKindBadge(string kind)
        {
            string k = (kind ?? "").Trim().ToLowerInvariant();
            switch (k)
            {
                case "team_handoff": return I18n.T("跨机交接", "Remote task");
                case "local_handoff": return I18n.T("本机交接", "Local task");
                case "team_admit": return I18n.T("入队申请", "Join request");
                case "team_message": return I18n.T("好友传话", "Message");
                case "board_wake": return I18n.T("协作板 @提醒", "Mention");
                case "delegation_in": return I18n.T("加密委托", "Encrypted request");
                default: return I18n.T("好友协作", "Collaboration");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            Color honeyCoral = Color.FromArgb(219, 106, 62);
            Color softCoral = Color.FromArgb(253, 240, 232);
            string headerTitle = ResolveHeaderTitle(current);
            string badge = ResolveKindBadge(current != null ? current.Kind : "");

            PaintEnvelopeCardHeader(g, honeyCoral, headerTitle, badge, softCoral, honeyCoral);

            string headline = current != null && !string.IsNullOrWhiteSpace(current.Title)
                ? current.Title.Trim()
                : (current != null && !string.IsNullOrWhiteSpace(current.Summary) ? current.Summary.Trim() : I18n.T("等待你查看并决定如何处理", "Waiting for you"));
            DrawWrappedText(g, headline, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(S(22), S(64), Width - S(44), S(48)));

            // Warm porcelain risk/budget strip
            string risk = current != null && !string.IsNullOrWhiteSpace(current.RiskText)
                ? current.RiskText.Trim()
                : I18n.T("安全提示：仅在你点头确认后才会接单或加入团队，随时可婉拒", "Accepting work or adding a teammate requires your approval.");
            bool hasExplicitRisk = current != null && !string.IsNullOrWhiteSpace(current.RiskText);
            Color riskBg = hasExplicitRisk ? Color.FromArgb(254, 244, 236) : pal.SurfaceLift;
            Color riskBorder = hasExplicitRisk ? Color.FromArgb(145, honeyCoral) : pal.Hairline;
            using (GraphicsPath rp = UiPaint.MakeRoundRect(new RectangleF(rRiskBanner.X + 0.5f, rRiskBanner.Y + 0.5f, rRiskBanner.Width - 1f, rRiskBanner.Height - 1f), S(10)))
            {
                using (SolidBrush rbr = new SolidBrush(riskBg))
                    g.FillPath(rbr, rp);
                using (Pen rpen = new Pen(riskBorder, 1.0f))
                    g.DrawPath(rpen, rp);
            }
            float dotSz = Math.Max(7f, 8f * uiScale);
            using (SolidBrush dbr = new SolidBrush(hasExplicitRisk ? honeyCoral : pal.Success))
                g.FillEllipse(dbr, rRiskBanner.Left + S(12), rRiskBanner.Top + (rRiskBanner.Height - dotSz) * 0.5f, dotSz, dotSz);

            DrawLeftText(g, risk, UiFonts.GetPx(CardHintFontPx * uiScale), hasExplicitRisk ? Color.FromArgb(156, 68, 32) : pal.SubText,
                new RectangleF(rRiskBanner.Left + S(28), rRiskBanner.Top + S(2), rRiskBanner.Width - S(40), rRiskBanner.Height - S(4)));

            PaintFooterTray(g, S(348));
            PaintOuterHairline(g, pal.Hairline);
        }
    }

    // ── Card 5: Local Multi-Pet Relay Trace Card (本机多宠接力小卡) ─────────────
    internal sealed class DelegationTraceNodeItem
    {
        public string BotId = "";
        public string BotName = "";
        public string Objective = "";
        public string StatusText = "";
        public int Depth = 0;
        public bool IsPaused = false;
    }

    internal sealed class DelegationTraceCardPayload
    {
        public string WorkRootId = "";
        public string Objective = "";
        public string OwnerName = "";
        public string StatusText = "";
        public string SpendText = "";
        public List<DelegationTraceNodeItem> Nodes = new List<DelegationTraceNodeItem>();
    }

    internal sealed class DelegationTracePopupWindow : DaylightCardForm
    {
        const int BaseW = 564;
        const int BaseH = 482;

        public event Action<string, bool> RequestToggleBotPause; // (botId, wantPaused)
        public event Action<string> RequestOpenBotChat;          // (botId)

        readonly Panel chainPanel = new Panel();
        readonly PillButton btnCloseFooter = new PillButton();

        DelegationTraceCardPayload current;
        int scrollOffset;
        int hoveredNodeIdx = -1;
        int hoveredBtnKind; // 0=none, 1=pause/resume, 2=openChat
        Rectangle[] rPauseBtns = new Rectangle[0];
        Rectangle[] rChatBtns = new Rectangle[0];

        public string CurrentWorkRootId { get { return current != null ? current.WorkRootId : null; } }

        public DelegationTracePopupWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            Win32Ui.EnableDoubleBuffer(chainPanel);
            chainPanel.Paint += OnChainPaint;
            chainPanel.MouseMove += OnChainMouseMove;
            chainPanel.MouseLeave += delegate { if (hoveredNodeIdx != -1 || hoveredBtnKind != 0) { hoveredNodeIdx = -1; hoveredBtnKind = 0; chainPanel.Cursor = Cursors.Default; chainPanel.Invalidate(); } };
            chainPanel.MouseDown += OnChainMouseDown;
            chainPanel.MouseWheel += OnChainMouseWheel;
            Controls.Add(chainPanel);

            btnCloseFooter.Text = I18n.T("收起", "Hide");
            btnCloseFooter.Variant = PillVariant.Secondary;
            btnCloseFooter.Click += delegate { OnRequestDismiss(); };
            Controls.Add(btnCloseFooter);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowCard(DelegationTraceCardPayload payload)
        {
            if (payload == null) return;
            current = payload;
            scrollOffset = 0;
            hoveredNodeIdx = -1;
            hoveredBtnKind = 0;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            PositionBottomRight();
            Show();
            Activate();
            chainPanel.Invalidate();
            Invalidate();
        }

        public void UpdateTrace(DelegationTraceCardPayload payload)
        {
            if (payload == null) return;
            current = payload;
            ClampScroll();
            chainPanel.Invalidate();
            Invalidate();
        }

        public void DismissIfWorkRoot(string workRootId)
        {
            if (current != null && (string.IsNullOrEmpty(workRootId) || string.Equals(current.WorkRootId, workRootId, StringComparison.Ordinal)))
            {
                current = null;
                if (Visible) Hide();
            }
        }

        int RowStepPx() { return S(82); }

        int ContentHeightPx(int count)
        {
            if (count <= 0) return 0;
            return S(20) + (count - 1) * RowStepPx() + S(72);
        }

        void ClampScroll()
        {
            int count = (current != null && current.Nodes != null) ? current.Nodes.Count : 0;
            int contentH = ContentHeightPx(count);
            int maxScroll = Math.Max(0, contentH - chainPanel.Height);
            if (scrollOffset > maxScroll) scrollOffset = maxScroll;
            if (scrollOffset < 0) scrollOffset = 0;
        }

        void OnChainMouseWheel(object sender, MouseEventArgs e)
        {
            scrollOffset -= Math.Sign(e.Delta) * S(42);
            ClampScroll();
            chainPanel.Invalidate();
        }

        void OnChainMouseMove(object sender, MouseEventArgs e)
        {
            int ni = -1, bk = 0;
            for (int i = 0; i < rPauseBtns.Length; i++)
            {
                if (rPauseBtns[i].Contains(e.Location)) { ni = i; bk = 1; break; }
                if (rChatBtns[i].Contains(e.Location)) { ni = i; bk = 2; break; }
            }
            if (ni != hoveredNodeIdx || bk != hoveredBtnKind)
            {
                hoveredNodeIdx = ni;
                hoveredBtnKind = bk;
                chainPanel.Cursor = bk > 0 ? Cursors.Hand : Cursors.Default;
                chainPanel.Invalidate();
            }
        }

        void OnChainMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || current == null || current.Nodes == null) return;
            for (int i = 0; i < current.Nodes.Count && i < rPauseBtns.Length; i++)
            {
                DelegationTraceNodeItem node = current.Nodes[i];
                if (rPauseBtns[i].Contains(e.Location))
                {
                    bool wantPaused = !node.IsPaused;
                    node.IsPaused = wantPaused;
                    if (wantPaused && !I18n.IsPaused(node.StatusText))
                        node.StatusText = I18n.T("已暂停", "Paused");
                    else if (!wantPaused && I18n.IsPaused(node.StatusText))
                        node.StatusText = I18n.T("继续执行中", "Resuming");
                    chainPanel.Invalidate();
                    Action<string, bool> cb = RequestToggleBotPause;
                    if (cb != null) cb(node.BotId ?? "", wantPaused);
                    return;
                }
                if (rChatBtns[i].Contains(e.Location))
                {
                    Action<string> cb = RequestOpenBotChat;
                    if (cb != null) cb(node.BotId ?? "");
                    return;
                }
            }
        }

        Color ResolveStatusDotColor(DelegationTraceNodeItem node)
        {
            if (node == null) return pal.Muted;
            if (node.IsPaused) return pal.Accent;
            string st = (node.StatusText ?? "").Trim();
            if (st.Contains("Problem") || st.IndexOf(I18n.T("失败", "Failed")) >= 0 || st.IndexOf(I18n.T("出错", "Error")) >= 0 || st.IndexOf(I18n.T("异常", "error")) >= 0) return pal.Danger;
            if (st.IndexOf(I18n.T("等待", "Waiting")) >= 0 || st.IndexOf(I18n.T("暂停", "Pause")) >= 0 || st.IndexOf(I18n.T("待确认", "Review")) >= 0) return pal.Accent;
            return pal.Success;
        }

        void OnChainPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            g.Clear(pal.WindowBg);

            Rectangle outer = new Rectangle(0, 0, chainPanel.Width, chainPanel.Height);
            UiPaint.FillSoftSurface(g, outer, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);

            List<DelegationTraceNodeItem> nodes = (current != null && current.Nodes != null) ? current.Nodes : null;
            int count = nodes != null ? nodes.Count : 0;
            if (rPauseBtns.Length != count)
            {
                rPauseBtns = new Rectangle[count];
                rChatBtns = new Rectangle[count];
            }

            if (count == 0)
            {
                using (SolidBrush br = new SolidBrush(pal.SubText))
                    g.DrawString(I18n.T("暂无进行中的多宠接力分工", "No team tasks in progress"), UiFonts.GetPx(14.5f * uiScale), br, outer, SfCenter);
                return;
            }

            Font fName = UiFonts.Medium(15.2f * uiScale);
            Font fObj = UiFonts.GetPx(13.6f * uiScale);
            Font fPill = UiFonts.Medium(12.2f * uiScale);
            Font fBtn = UiFonts.Medium(12.6f * uiScale);

            using (GraphicsPath clip = UiPaint.MakeRoundRect(new RectangleF(1f, 1f, chainPanel.Width - 2f, chainPanel.Height - 2f), S(11)))
            {
                GraphicsState st = g.Save();
                g.SetClip(clip, CombineMode.Intersect);

                int step = RowStepPx();
                int rowH = S(72);
                int padX = S(14);
                int topPad = S(10);

                // Draw crisp vertical relay connector rail behind status dots
                if (count > 1)
                {
                    using (Pen railPen = new Pen(pal.Hairline, Math.Max(1.6f, 1.8f * uiScale)))
                    {
                        for (int i = 0; i < count - 1; i++)
                        {
                            int d0 = Math.Max(0, Math.Min(3, nodes[i].Depth));
                            int d1 = Math.Max(0, Math.Min(3, nodes[i + 1].Depth));
                            int x0 = padX + d0 * S(18) + S(8);
                            int x1 = padX + d1 * S(18) + S(8);
                            int y0 = topPad + i * step - scrollOffset + S(28);
                            int y1 = topPad + (i + 1) * step - scrollOffset + S(22);
                            if (d1 > d0)
                            {
                                g.DrawLine(railPen, x0, y0, x0, y1);
                                g.DrawLine(railPen, x0, y1, x1, y1);
                            }
                            else
                            {
                                g.DrawLine(railPen, x1, y0, x1, y1);
                            }
                        }
                    }
                }

                for (int i = 0; i < count; i++)
                {
                    DelegationTraceNodeItem node = nodes[i];
                    int ry = topPad + i * step - scrollOffset;
                    rPauseBtns[i] = Rectangle.Empty;
                    rChatBtns[i] = Rectangle.Empty;
                    if (ry + rowH < -S(10) || ry > chainPanel.Height + S(10)) continue;

                    int depth = Math.Max(0, Math.Min(3, node.Depth));
                    int indent = depth * S(18);
                    int dotCx = padX + indent + S(8);
                    int dotCy = ry + S(22);

                    Rectangle cardR = new Rectangle(padX + indent + S(20), ry, chainPanel.Width - (padX + indent + S(20)) - S(14), rowH);
                    Color rowBg = node.IsPaused ? Color.FromArgb(253, 245, 238) : pal.SurfaceLift;
                    Color rowBorder = node.IsPaused ? Color.FromArgb(145, pal.Accent) : pal.Hairline;
                    using (GraphicsPath rp = UiPaint.MakeRoundRect(new RectangleF(cardR.X + 0.5f, cardR.Y + 0.5f, cardR.Width - 1f, cardR.Height - 1f), S(10)))
                    {
                        using (SolidBrush rbr = new SolidBrush(rowBg))
                            g.FillPath(rbr, rp);
                        using (Pen rpen = new Pen(rowBorder, 0.95f))
                            g.DrawPath(rpen, rp);
                    }

                    // Live status dot with soft outer ring
                    Color dotCol = ResolveStatusDotColor(node);
                    float haloR = S(8);
                    float coreR = S(4);
                    using (SolidBrush hbr = new SolidBrush(Color.FromArgb(36, dotCol)))
                        g.FillEllipse(hbr, dotCx - haloR, dotCy - haloR, haloR * 2f, haloR * 2f);
                    using (SolidBrush cbr = new SolidBrush(dotCol))
                        g.FillEllipse(cbr, dotCx - coreR, dotCy - coreR, coreR * 2f, coreR * 2f);

                    // Action pills on right of each node row
                    int btnH = S(30);
                    int btnY = cardR.Top + (cardR.Height - btnH) / 2;
                    int chatW = S(78);
                    int pauseW = S(58);
                    Rectangle chatR = new Rectangle(cardR.Right - S(10) - chatW, btnY, chatW, btnH);
                    Rectangle pauseR = new Rectangle(chatR.Left - S(8) - pauseW, btnY, pauseW, btnH);
                    rPauseBtns[i] = pauseR;
                    rChatBtns[i] = chatR;

                    bool hovPause = (hoveredNodeIdx == i && hoveredBtnKind == 1);
                    bool hovChat = (hoveredNodeIdx == i && hoveredBtnKind == 2);

                    Color pauseFill = node.IsPaused ? pal.AccentSoft : pal.Surface;
                    Color pauseBorder = node.IsPaused ? pal.Accent : pal.Hairline;
                    Color pauseInk = node.IsPaused ? pal.Accent : pal.Text;
                    UiPaint.FillTactileButton(g, pauseR, S(8), pauseFill, pauseBorder, false, hovPause, false);
                    using (SolidBrush ptb = new SolidBrush(pauseInk))
                        g.DrawString(node.IsPaused ? I18n.T("继续", "Resume") : I18n.T("暂停", "Pause"), fBtn, ptb, pauseR, SfCenter);

                    UiPaint.FillTactileButton(g, chatR, S(8), pal.Surface, pal.Hairline, false, hovChat, false);
                    using (SolidBrush ctb = new SolidBrush(hovChat ? pal.Accent : pal.Text))
                        g.DrawString(I18n.T("打开对话", "Open chat"), fBtn, ctb, chatR, SfCenter);

                    // Node name + live status micro-pill + objective line
                    int textX = cardR.Left + S(12);
                    int textMaxW = Math.Max(S(70), pauseR.Left - textX - S(10));
                    string botName = string.IsNullOrWhiteSpace(node.BotName) ? I18n.T("帮手桌宠", "Helper") : node.BotName.Trim();
                    string stText = node.IsPaused ? I18n.T("已暂停", "Paused") : (string.IsNullOrWhiteSpace(node.StatusText) ? I18n.T("执行中", "Running") : node.StatusText.Trim());

                    int nameW = Math.Min(textMaxW, (int)Math.Ceiling(g.MeasureString(botName, fName).Width) + S(4));
                    DrawLeftText(g, botName, fName, pal.Text, new RectangleF(textX, cardR.Top + S(10), nameW, S(24)));

                    int pillW = (int)Math.Ceiling(g.MeasureString(stText, fPill).Width) + S(16);
                    int pillX = textX + nameW + S(8);
                    if (pillX + pillW <= pauseR.Left - S(6))
                    {
                        Rectangle pillR = new Rectangle(pillX, cardR.Top + S(11), pillW, S(22));
                        Color pillBg = Color.FromArgb(26, dotCol);
                        using (GraphicsPath pp = UiPaint.MakeRoundRect(pillR, S(11)))
                        using (SolidBrush pbr = new SolidBrush(pillBg))
                            g.FillPath(pbr, pp);
                        using (SolidBrush pt = new SolidBrush(dotCol))
                            g.DrawString(stText, fPill, pt, pillR, SfCenter);
                    }

                    string objText = string.IsNullOrWhiteSpace(node.Objective) ? I18n.T("正在跟进当前接力分工", "Working on this task") : node.Objective.Trim();
                    DrawLeftText(g, objText, fObj, pal.SubText, new RectangleF(textX, cardR.Top + S(38), textMaxW, S(24)));
                }

                // Subtle porcelain scrollbar thumb when overflowing
                int totalH = ContentHeightPx(count);
                if (totalH > chainPanel.Height)
                {
                    int trackH = chainPanel.Height - S(16);
                    int thumbH = Math.Max(S(28), trackH * chainPanel.Height / totalH);
                    int maxSc = Math.Max(1, totalH - chainPanel.Height);
                    int thumbY = S(8) + (trackH - thumbH) * scrollOffset / maxSc;
                    using (GraphicsPath tp = UiPaint.MakeRoundRect(new RectangleF(chainPanel.Width - S(7), thumbY, S(4), thumbH), S(2)))
                    using (SolidBrush tbr = new SolidBrush(Color.FromArgb(145, pal.SubText)))
                        g.FillPath(tbr, tp);
                }

                g.Restore(st);
            }
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            btnCloseFooter.Font = UiFonts.Medium(13.6f * uiScale);

            int pad = S(22);
            chainPanel.SetBounds(pad, S(150), Width - pad * 2, S(260));
            ClampScroll();

            btnCloseFooter.CornerRadius = S(9);
            btnCloseFooter.SetBounds(Width - pad - S(82), S(432), S(82), S(36));
        }

        protected override void OnPaletteApplied()
        {
            chainPanel.BackColor = pal.WindowBg;
            btnCloseFooter.ApplyPalette(pal);
            chainPanel.Invalidate();
        }

        string BuildRelayBreadcrumb()
        {
            if (current == null || current.Nodes == null || current.Nodes.Count == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < current.Nodes.Count; i++)
            {
                if (i > 0) sb.Append(" → ");
                string nm = string.IsNullOrWhiteSpace(current.Nodes[i].BotName) ? I18n.T("帮手", "Helper") : current.Nodes[i].BotName.Trim();
                sb.Append(nm);
            }
            return sb.ToString();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            string owner = (current != null && !string.IsNullOrWhiteSpace(current.OwnerName)) ? current.OwnerName.Trim() : I18n.T("小蜜", "Honey");
            string status = (current != null && !string.IsNullOrWhiteSpace(current.StatusText)) ? current.StatusText.Trim() : I18n.T("接力协作中", "Team at work");
            bool isPausedAll = I18n.IsPaused(status);
            Color accentBar = isPausedAll ? pal.Accent : pal.Success;
            Color badgeBg = isPausedAll ? pal.AccentSoft : Color.FromArgb(234, 246, 237);

            PaintCardHeader(g, accentBar, owner + I18n.T(" · 多宠接力小卡", " · Team"), status, badgeBg, accentBar);

            int pad = S(22);
            string spend = (current != null && !string.IsNullOrWhiteSpace(current.SpendText)) ? current.SpendText.Trim() : "";
            int spendW = 0;
            if (!string.IsNullOrEmpty(spend))
            {
                Font fSpend = UiFonts.Medium(12.6f * uiScale);
                spendW = (int)Math.Ceiling(g.MeasureString(spend, fSpend).Width) + S(20);
                Rectangle spendR = new Rectangle(Width - pad - spendW, S(66), spendW, S(28));
                using (GraphicsPath sp = UiPaint.MakeRoundRect(spendR, S(14)))
                {
                    using (SolidBrush sbr = new SolidBrush(pal.AccentSoft))
                        g.FillPath(sbr, sp);
                    using (Pen spen = new Pen(Color.FromArgb(80, pal.Accent), 0.95f))
                        g.DrawPath(spen, sp);
                }
                using (SolidBrush st = new SolidBrush(pal.Accent))
                    g.DrawString(spend, fSpend, st, spendR, SfCenter);
            }

            int headW = Width - pad * 2 - (spendW > 0 ? (spendW + S(12)) : 0);
            string obj = (current != null && !string.IsNullOrWhiteSpace(current.Objective)) ? current.Objective.Trim() : I18n.T("本机多只桌宠正在接力协作完成你的任务", "Your pets are working together on this task.");
            DrawWrappedText(g, obj, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(pad, S(64), Math.Max(S(140), headW), S(48)));

            string chainText = BuildRelayBreadcrumb();
            if (!string.IsNullOrEmpty(chainText))
                DrawLeftText(g, I18n.T("接力路线：", "Steps · ") + chainText, UiFonts.GetPx(CardHintFontPx * uiScale), pal.SubText, new RectangleF(pad, S(118), Width - pad * 2, S(24)));

            PaintFooterTray(g, S(420));
            DrawLeftText(g, I18n.T("可单点「暂停 / 继续」某只帮手，或点「打开对话」随时插话", "Pause or resume a helper, or open the chat to add a message."), UiFonts.GetPx(CardHintFontPx * uiScale), pal.SubText, new RectangleF(pad, S(434), Width - pad * 2 - S(94), S(30)));
            PaintOuterHairline(g, pal.Hairline);
        }
    }

    // ── Card 6: Browser Permission & Human Login Takeover Card (网页放行 & 接管登录卡) ──
    internal sealed class BrowserGateCardPayload
    {
        public string BotId = "";
        public string BotName = "";
        public string Host = "";
        public bool NeedsTakeover = false;
        public bool ManualTakeover;
        public string SessionId = "";
        public string Url = "";
        public string ReasonText = "";
    }

    internal sealed class BrowserGateCardWindow : DaylightCardForm
    {
        const int BaseW = 544;
        const int BaseH = 424;

        public event Action<string, string, bool> SiteDecisionSelected; // (botId, host, allow)
        public event Action<string, string> TakeoverDecisionSelected;

        readonly RoundCardBox detailCard = new RoundCardBox();
        readonly TextBox detailBox = CreateReadOnlyBox();
        readonly Label hintLabel = new UiLabel();
        readonly PillButton btnDeny = new PillButton();
        readonly PillButton btnAllow = new PillButton();

        BrowserGateCardPayload current;

        public string CurrentBotId { get { return current != null ? current.BotId : null; } }
        public string CurrentHost { get { return current != null ? current.Host : null; } }
        public bool CurrentNeedsTakeover { get { return current != null && current.NeedsTakeover; } }

        public BrowserGateCardWindow(Func<int> themeModeProvider, Icon appIcon)
            : base(themeModeProvider, appIcon)
        {
            detailCard.Host(detailBox);
            Controls.Add(detailCard);

            hintLabel.AutoEllipsis = true;
            hintLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(hintLabel);

            btnDeny.Text = I18n.T("拒绝", "Deny");
            btnDeny.Variant = PillVariant.Secondary;
            btnDeny.Click += delegate
            {
                if (current != null && current.NeedsTakeover) { Hide(); return; }
                SubmitDecision(false);
            };
            Controls.Add(btnDeny);

            btnAllow.Text = I18n.T("允许访问", "Allow");
            btnAllow.Variant = PillVariant.Primary;
            btnAllow.Click += delegate { SubmitDecision(true); };
            Controls.Add(btnAllow);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowCard(BrowserGateCardPayload payload)
        {
            if (payload == null) return;
            current = payload;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            bool takeover = payload.NeedsTakeover;
            string botName = string.IsNullOrWhiteSpace(payload.BotName) ? I18n.T("小蜜", "Honey") : payload.BotName.Trim();
            string host = string.IsNullOrWhiteSpace(payload.Host) ? I18n.T("目标网站", "Website") : payload.Host.Trim();

            StringBuilder sb = new StringBuilder();
            if (takeover)
            {
                sb.Append(I18n.T("目标网站：", "Website · ")).Append(host);
                if (!string.IsNullOrWhiteSpace(payload.Url))
                    sb.AppendLine().Append(I18n.T("页面地址：", "Page · ")).Append(payload.Url.Trim());
                sb.AppendLine().AppendLine();
                sb.Append(payload.ManualTakeover
                    ? I18n.T("请在浏览器中完成登录或验证，再交还给助手。", "Finish signing in or verifying in your browser, then hand back control.")
                    : botName + I18n.T(" 的登录已失效。请先接管浏览器，再在网站中亲自登录。", " needs a fresh login. Take control and sign in yourself."));
                btnAllow.Text = payload.ManualTakeover ? I18n.T("已登录，交还助手", "Hand back") : I18n.T("由我接管", "Take control");
                btnDeny.Text = I18n.T("稍后处理", "Later");
                hintLabel.Text = I18n.T("请勿把密码或验证码发给助手。关闭后可从托盘继续。", "Keep passwords and codes private. Reopen from the tray.");
            }
            else
            {
                sb.Append(I18n.T("申请访问的网站  ", "Requested site  ")).AppendLine(host).AppendLine();
                sb.Append(I18n.T("确认后会将这个网站加入所有助手共用的允许列表，今后访问时可能不再询问。", "All assistants may access this site without asking again."));
                btnAllow.Text = I18n.T("加入允许列表", "Allow site");
                btnDeny.Text = I18n.T("拒绝", "Deny");
                hintLabel.Text = I18n.T("请先核对域名。关闭只会暂缓处理，不会放行。", "Check the domain first. Closing defers the request.");
            }

            SetReadOnlyText(detailBox, sb.ToString());
            LayoutButtons();
            PositionBottomRight();
            Show();
            Activate();
            Invalidate();
        }

        public void DismissIfMatches(string botId, string host)
        {
            if (current == null) return;
            bool botOk = string.IsNullOrEmpty(botId) || string.Equals(current.BotId, botId, StringComparison.Ordinal);
            bool hostOk = string.IsNullOrEmpty(host) || string.Equals(current.Host, host, StringComparison.OrdinalIgnoreCase);
            if (botOk && hostOk)
            {
                current = null;
                if (Visible) Hide();
            }
        }

        void SubmitDecision(bool allow)
        {
            if (current == null) return;
            BrowserGateCardPayload payload = current;
            btnAllow.Enabled = btnDeny.Enabled = false;
            current = null;
            Hide();
            btnAllow.Enabled = btnDeny.Enabled = true;

            if (payload.NeedsTakeover)
            {
                Action<string, string> cb = TakeoverDecisionSelected;
                if (allow && cb != null) cb(payload.BotId ?? "", payload.ManualTakeover ? "resume" : "request");
            }
            else
            {
                Action<string, string, bool> cb = SiteDecisionSelected;
                if (cb != null) cb(payload.BotId ?? "", payload.Host ?? "", allow);
            }
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                RebuildLayout(sc);
                ApplyPalette();
            });
            return true;
        }

        void RebuildLayout(float scale)
        {
            EnsureCardSize(BaseW, BaseH, scale, 14);
            dragHeaderHeight = S(56);
            detailBox.Font = UiFonts.GetPx(CardBodyFontPx * uiScale);
            hintLabel.Font = UiFonts.GetPx(CardHintFontPx * uiScale);
            Font fBtn = UiFonts.ActionText(uiScale);
            btnDeny.Font = btnAllow.Font = fBtn;

            int pad = S(22);
            detailCard.CornerRadius = S(12);
            detailCard.Pad = S(18);
            detailCard.SetBounds(pad, S(118), Width - pad * 2, S(176));
            detailCard.LayoutHosted();
            SyncReadOnlyScrollBars(detailBox);

            hintLabel.SetBounds(pad, S(302), Width - pad * 2, S(34));
            LayoutButtons();
        }

        void LayoutButtons()
        {
            int pad = S(22), y = S(366), h = S(40);
            btnDeny.CornerRadius = btnAllow.CornerRadius = S(9);
            bool takeover = current != null && current.NeedsTakeover;
            int allowW = takeover ? S(162) : S(118);
            int denyW = takeover ? S(104) : S(84);
            btnAllow.SetBounds(Width - pad - allowW, y, allowW, h);
            btnDeny.SetBounds(btnAllow.Left - denyW - S(10), y, denyW, h);
        }

        protected override void OnPaletteApplied()
        {
            detailCard.ApplyPalette(pal);
            detailBox.BackColor = HostedSheetBackColor(pal);
            detailBox.ForeColor = pal.Text;
            hintLabel.ForeColor = pal.SubText;
            hintLabel.BackColor = pal.WindowBg;
            btnDeny.ApplyPalette(pal);
            btnAllow.ApplyPalette(pal);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            bool takeover = current != null && current.NeedsTakeover;
            string botName = (current != null && !string.IsNullOrWhiteSpace(current.BotName)) ? current.BotName.Trim() : I18n.T("小蜜", "Honey");
            string host = (current != null && !string.IsNullOrWhiteSpace(current.Host)) ? current.Host.Trim() : I18n.T("目标网站", "Website");

            Color accentBar = takeover ? pal.Success : pal.Accent;
            Color badgeBg = takeover ? Color.FromArgb(234, 246, 237) : pal.AccentSoft;
            string headerTitle = takeover ? I18n.T("请你亲自在浏览器里登录", "Sign in using your browser") : I18n.T("网页访问先问你一声", "Review site access");
            string badgeText = takeover ? I18n.T("人工接管登录", "Sign in") : I18n.T("网页放行", "Site access");

            PaintCardHeader(g, accentBar, headerTitle, badgeText, badgeBg, accentBar);

            string headline = takeover
                ? (current.ManualTakeover ? I18n.T("请在浏览器完成登录，再交还给助手", "Sign in, then hand back control.") : I18n.T("需要你接管浏览器并登录", "Take control of the browser to sign in."))
                : (botName + I18n.T("想访问 ", "Wants to visit ") + host);
            DrawWrappedText(g, headline, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(S(22), S(64), Width - S(44), S(48)));

            PaintFooterTray(g, S(346));
            PaintOuterHairline(g, pal.Hairline);
        }
    }
}
