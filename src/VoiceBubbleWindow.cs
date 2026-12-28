using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    // Compact, non-activating frosted porcelain-white floating subtitle pill for live voice listening, speaking & status.
    // Renders via LayeredDibSurface for anti-aliased edges and soft warm drop shadow; stops animTimer whenever hidden or idle.
    internal sealed class VoiceBubbleWindow : Form
    {
        enum BubbleMode { Status = 0, Listening = 1, Speaking = 2, Routine = 3 }
        Action openRoutine;
        internal bool IsRoutine { get { return mode == BubbleMode.Routine && Visible; } }

        const int AutoHideMs = 4500;
        const int MaxBubbleW = 348;
        const int MinBubbleW = 248;
        const int BaseBubbleH = 78;
        const int ShadowPad = 10;
        const float SubtitleBasePx = 15f;
        const float SpeakerBasePx = 13f;

        static readonly Color PorcelainWhite = Color.FromArgb(255, 253, 249); // #FFFDF9
        static readonly Color HairlineRest = Color.FromArgb(232, 226, 217, 203); // #E2D9CB
        static readonly Color EspressoInk = Color.FromArgb(46, 39, 34); // #2E2722
        static readonly Color TerracottaDot = Color.FromArgb(217, 102, 86);
        static readonly Color MatchaBar = Color.FromArgb(76, 146, 110);
        static readonly Color HoneyBar = Color.FromArgb(214, 134, 52);

        public event Action RequestExpandChat;
        public event Action RequestStopVoice;

        readonly LayeredDibSurface surface = new LayeredDibSurface();
        readonly Timer animTimer = new Timer();
        readonly Timer hideTimer = new Timer();
        readonly StringFormat sfSingle = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };
        readonly StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        WarmPalette pal = WarmPalette.CreateForMode(0);
        bool stealthCapture = true;
        float uiScale = 1.0f;
        int sizeAdjust;
        Point lastAnchor;
        int winX, winY;

        BubbleMode mode = BubbleMode.Status;
        string leaderLabel = "";
        string primaryText = "";
        double animPhase;

        Rectangle rPill, rBadge, rSpeaker, rBody, rExpand, rStop;
        bool hoverExpand, hoverStop, pressExpand, pressStop, isHovered, speakingActive, allowRealClose;

        internal float CurrentSubtitleFontPx { get { return Math.Max(12f, SubtitleBasePx * uiScale); } }
        internal float CurrentSpeakerFontPx { get { return Math.Max(11f, SpeakerBasePx * uiScale); } }
        internal int MaxBubbleWidthPx { get { return Math.Max(200, S(MaxBubbleW)); } }

        public VoiceBubbleWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            ShowInTaskbar = false;
            DoubleBuffered = true;

            animTimer.Interval = 33;
            animTimer.Tick += OnAnimTick;
            hideTimer.Interval = AutoHideMs;
            hideTimer.Tick += OnHideTimerTick;

            ApplyPaletteForMode(0);
            RebuildLayout(1.0f);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TOOLWINDOW | Win32Ui.WS_EX_NOACTIVATE | Win32Ui.WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Ui.WM_MOUSEACTIVATE) { m.Result = new IntPtr(Win32Ui.MA_NOACTIVATE); return; }
            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
            surface.EnsureSize(Width, Height);
            if (Visible) PresentNow();
        }

        public void SetStealth(bool stealth)
        {
            stealthCapture = stealth;
            if (IsHandleCreated) Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
        }

        public void ApplyPaletteForMode(int themeMode) { pal = WarmPalette.CreateForMode(themeMode); PresentIfVisible(); }
        public void ApplyTheme(int themeMode) { ApplyPaletteForMode(themeMode); }
        public void ApplyTheme(bool dark) { ApplyPaletteForMode(0); }

        public void ShowListening(Point anchor, string leaderName, string text)
        {
            if (IsDisposed) return;
            if (mode != BubbleMode.Listening) { hoverExpand = hoverStop = pressExpand = pressStop = false; }
            mode = BubbleMode.Listening;
            openRoutine = null;
            speakingActive = false;
            leaderLabel = (leaderName ?? "").Trim();
            primaryText = NormalizeSingleLine(text);
            hideTimer.Stop();
            PositionAndShowNoActivate(anchor);
            if (!animTimer.Enabled) animTimer.Start();
            PresentNow();
        }

        public void ShowSpeaking(Point anchor, string leaderName, string text)
        {
            if (IsDisposed) return;
            if (mode != BubbleMode.Speaking) { hoverExpand = hoverStop = pressExpand = pressStop = false; }
            mode = BubbleMode.Speaking;
            openRoutine = null;
            leaderLabel = (leaderName ?? "").Trim();
            primaryText = NormalizeSingleLine(text);
            PositionAndShowNoActivate(anchor);
            if (!animTimer.Enabled) animTimer.Start();
            if (!isHovered && !speakingActive) RestartAutoHide();
            else hideTimer.Stop();
            PresentNow();
        }

        public void ShowStatus(Point anchor, string text)
        {
            if (IsDisposed) return;
            if (mode != BubbleMode.Status) { hoverExpand = hoverStop = pressExpand = pressStop = false; }
            mode = BubbleMode.Status;
            openRoutine = null;
            speakingActive = false;
            leaderLabel = "";
            primaryText = NormalizeSingleLine(text);
            animTimer.Stop();
            PositionAndShowNoActivate(anchor);
            if (!isHovered) RestartAutoHide();
            else hideTimer.Stop();
            PresentNow();
        }

        internal void ShowRoutine(Point anchor, string title, string detail, Action view)
        {
            if (IsDisposed) return;
            hoverExpand = hoverStop = pressExpand = pressStop = speakingActive = false;
            mode = BubbleMode.Routine;
            openRoutine = view;
            leaderLabel = NormalizeSingleLine(title);
            primaryText = NormalizeSingleLine(detail);
            animTimer.Stop();
            PositionAndShowNoActivate(anchor);
            if (!isHovered) RestartAutoHide();
            PresentNow();
        }

        public void SetSpeakingActive(bool active)
        {
            if (IsDisposed || mode == BubbleMode.Routine) return;
            bool changed = (speakingActive != active);
            speakingActive = active;
            if (active)
            {
                hideTimer.Stop();
                if (Visible && mode == BubbleMode.Speaking)
                {
                    if (changed) RebuildLayout(uiScale);
                    if (!animTimer.Enabled) animTimer.Start();
                    PresentNow();
                }
            }
            else if (Visible && mode == BubbleMode.Speaking)
            {
                animTimer.Stop();
                if (changed) RebuildLayout(uiScale);
                PresentNow();
                if (!isHovered) RestartAutoHide();
            }
        }

        public void HideQuietly()
        {
            if (IsDisposed) return;
            speakingActive = false;
            hideTimer.Stop();
            animTimer.Stop();
            if (Visible) Hide();
        }

        public void CloseForQuit()
        {
            allowRealClose = true;
            hideTimer.Stop();
            animTimer.Stop();
            if (!IsDisposed) Close();
        }

        int S(int px) { return (int)Math.Round(px * uiScale); }
        void RestartAutoHide() { hideTimer.Stop(); hideTimer.Interval = AutoHideMs; hideTimer.Start(); }

        void OnAnimTick(object sender, EventArgs e)
        {
            if (!Visible || (mode != BubbleMode.Listening && mode != BubbleMode.Speaking)) { animTimer.Stop(); return; }
            animPhase += 0.14;
            if (animPhase > Math.PI * 200.0) animPhase = 0.0;
            PresentNow();
        }

        void OnHideTimerTick(object sender, EventArgs e)
        {
            hideTimer.Stop();
            if (isHovered || mode == BubbleMode.Listening || speakingActive) return;
            animTimer.Stop();
            if (Visible) Hide();
        }

        string ResolveSpeakerHeaderText()
        {
            if (mode == BubbleMode.Listening)
                return string.IsNullOrEmpty(leaderLabel) ? I18n.T("正在听你说...", "Listening…") : (I18n.T("正在听你说 · ", "Listening · ") + leaderLabel);
            if (mode == BubbleMode.Speaking)
            {
                string who = string.IsNullOrEmpty(leaderLabel) ? I18n.T("桌宠助理", "Desktop assistant") : leaderLabel;
                return speakingActive ? (who + I18n.T(" · 播报中", " · Reading")) : who;
            }
            return string.IsNullOrEmpty(leaderLabel) ? I18n.T("桌宠提示", "CapyCursor") : leaderLabel;
        }

        string ResolvePrimaryBodyText()
        {
            if (mode == BubbleMode.Listening)
                return string.IsNullOrEmpty(primaryText) ? I18n.T("直接说话即可吩咐或下达语音口令", "Ask a question or say a pet command.") : TailFit(primaryText, 76);
            if (mode == BubbleMode.Speaking)
                return string.IsNullOrEmpty(primaryText) ? I18n.T("正在播报回复...", "Reading reply…") : primaryText;
            return string.IsNullOrEmpty(primaryText) ? I18n.T("已就绪", "Ready") : primaryText;
        }

        internal void SetSizeAdjustment(int percent)
        {
            percent = PetSizing.Clamp(percent);
            if (IsDisposed || percent == sizeAdjust) return;
            sizeAdjust = percent;
            if (!Visible) return;
            PositionAndShowNoActivate(lastAnchor);
            PresentNow();
        }

        internal void RebuildLayout(float scale)
        {
            LayoutForScreen(scale, Size.Empty);
        }

        void LayoutForScreen(float scale, Size area)
        {
            float requested = (float)MathUtil.Clamp(scale, 1.0, 2.5) * PetSizing.BubbleFactor(sizeAdjust);
            if (!area.IsEmpty)
            {
                // 给边距、阴影和最多三行文字留够空间。窗口受限时不改写用户的比例。
                requested = Math.Min(requested, Math.Min(area.Width / (MaxBubbleW + 2 * ShadowPad + 12f), area.Height / 186f));
            }
            uiScale = Math.Max(0.5f, requested);
            int pad = S(ShadowPad);
            int padX = S(18);
            int topPad = S(14);
            int botPad = S(16);
            int badgeSz = S(26);
            int headerH = Math.Max(24, S(28));
            int btnH = Math.Max(22, S(26));
            bool isStatus = (mode == BubbleMode.Status);
            int btnExpandW = isStatus ? 0 : Math.Max(38, S(46));
            int btnStopW = isStatus ? Math.Max(22, S(26)) : Math.Max(30, S(32));
            int btnGap = isStatus ? 0 : S(6);
            int gapHeaderBody = S(10);
            int maxBw = MaxBubbleWidthPx;
            int minBw = Math.Max(180, S(MinBubbleW));

            Font fSpeaker = UiFonts.Medium(CurrentSpeakerFontPx);
            Font fBody = UiFonts.GetPx(CurrentSubtitleFontPx);
            string headText = ResolveSpeakerHeaderText();
            string maxHeadText = (mode == BubbleMode.Speaking)
                ? ((string.IsNullOrEmpty(leaderLabel) ? I18n.T("桌宠助理", "Desktop assistant") : leaderLabel) + I18n.T(" · 播报中", " · Reading"))
                : headText;
            string bodyText = ResolvePrimaryBodyText();

            int bw = maxBw;
            int bodyH = Math.Max(S(22), (int)Math.Ceiling(fBody.GetHeight()));
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            {
                g.TextRenderingHint = UiFonts.Rendering;
                float headW = g.MeasureString(maxHeadText, fSpeaker, maxBw, sfSingle).Width;
                float singleBodyW = g.MeasureString(bodyText, fBody, maxBw * 2, sfSingle).Width;

                int chromeHeaderW = padX + badgeSz + S(8) + (int)Math.Ceiling(headW) + S(12) + btnExpandW + btnGap + btnStopW + S(12);
                int desiredBodyW = padX * 2 + (int)Math.Ceiling(singleBodyW) + S(6);
                if (mode == BubbleMode.Listening)
                    bw = maxBw;
                else
                    bw = Math.Max(minBw, Math.Min(maxBw, Math.Max(chromeHeaderW, desiredBodyW)));

                int textAvailW = Math.Max(S(120), bw - padX * 2);
                int oneLineH = Math.Max(S(21), (int)Math.Ceiling(fBody.GetHeight(g)));
                int maxLines = (mode == BubbleMode.Listening) ? 2 : 3;
                int maxBodyH = oneLineH * maxLines + S(4);
                using (StringFormat sfMeasure = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near })
                {
                    SizeF measured = g.MeasureString(bodyText, fBody, new SizeF(textAvailW, maxBodyH), sfMeasure);
                    bodyH = Math.Max(oneLineH, Math.Min(maxBodyH, (int)Math.Ceiling(measured.Height) + S(2)));
                }
            }

            int bh = Math.Max(S(BaseBubbleH), topPad + headerH + gapHeaderBody + bodyH + botPad);
            int w = bw + pad * 2;
            int h = bh + pad * 2;
            if (Width != w || Height != h) Size = new Size(w, h);

            rPill = new Rectangle(pad, Math.Max(2, pad - S(2)), bw, bh);
            int headerY = rPill.Top + topPad;
            int btnY = headerY + (headerH - btnH) / 2;
            rStop = new Rectangle(rPill.Right - S(12) - btnStopW, btnY, btnStopW, btnH);
            rExpand = isStatus ? Rectangle.Empty : new Rectangle(rStop.Left - btnGap - btnExpandW, btnY, btnExpandW, btnH);
            rBadge = new Rectangle(rPill.Left + padX, headerY + (headerH - badgeSz) / 2, badgeSz, badgeSz);

            int spLeft = rBadge.Right + S(8);
            int spRightLimit = isStatus ? rStop.Left : rExpand.Left;
            rSpeaker = new Rectangle(spLeft, headerY, Math.Max(S(48), spRightLimit - S(8) - spLeft), headerH);
            rBody = new Rectangle(rPill.Left + padX, headerY + headerH + gapHeaderBody, Math.Max(S(100), rPill.Width - padX * 2), bodyH);
        }

        void PositionAndShowNoActivate(Point anchor)
        {
            bool hasAnchor = (anchor.X != 0 || anchor.Y != 0);
            Point probe = hasAnchor ? anchor : Cursor.Position;
            lastAnchor = anchor;
            Rectangle wa = Screen.FromPoint(probe).WorkingArea;
            LayoutForScreen(DesktopPet.DetectDpi(probe), wa.Size);
            int pad = S(ShadowPad), mx = S(14), my = S(16);
            int x, y;
            if (!hasAnchor) { x = wa.Right - Width - S(86); y = wa.Bottom - Height - S(66); }
            else if (anchor.X >= wa.Right - S(150)) { x = Math.Min(anchor.X - Width - S(44), wa.Right - Width - S(88)); y = anchor.Y - Height / 2; }
            else if (anchor.X <= wa.Left + S(150)) { x = Math.Max(anchor.X + S(44), wa.Left + S(88)); y = anchor.Y - Height / 2; }
            else { x = anchor.X - Width / 2; y = anchor.Y - Height - S(86); if (y < wa.Top + my - pad) y = anchor.Y + S(24); }

            winX = Math.Max(wa.Left + mx - pad, Math.Min(Math.Max(wa.Left + mx - pad, wa.Right - Width - mx + pad), x));
            winY = Math.Max(wa.Top + my - pad, Math.Min(Math.Max(wa.Top + my - pad, wa.Bottom - Height - my + pad), y));

            if (!Visible)
            {
                Location = new Point(winX, winY);
                Show();
                Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
            }
            Win32Ui.SetTopMostNoActivate(Handle, winX, winY, Width, Height);
        }

        static string NormalizeSingleLine(string raw)
        {
            return string.IsNullOrWhiteSpace(raw) ? "" : raw.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        void PresentIfVisible() { if (Visible) PresentNow(); else Invalidate(); }

        void PresentNow()
        {
            if (IsDisposed || !IsHandleCreated) return;
            surface.EnsureSize(Width, Height);
            if (!surface.IsReady) return;
            surface.ClearTransparent();
            PaintBubble(surface.Graphics);
            surface.Present(Handle, winX, winY);
        }

        // Ensures DrawToBitmap renders the full porcelain speech bubble during automated verification.
        protected override void OnPaint(PaintEventArgs e) { PaintBubble(e.Graphics); }

        void PaintBubble(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            RectangleF outer = new RectangleF(rPill.X + 0.5f, rPill.Y + 0.5f, rPill.Width - 1.0f, rPill.Height - 1.0f);
            float rad = S(16);

            // Soft 3-layer warm daylight shadow
            DrawSoftShadow(g, outer, rad, S(4), 10, 1.5f);
            DrawSoftShadow(g, outer, rad, S(2), 16, 0.4f);
            DrawSoftShadow(g, outer, rad, S(1), 14, 0f);

            Color fillCol = Color.FromArgb(250, UiPaint.Blend(PorcelainWhite, pal.Surface, 0.25f));
            using (GraphicsPath bgPath = UiPaint.MakeRoundRect(outer, rad))
            {
                using (SolidBrush bg = new SolidBrush(fillCol))
                    g.FillPath(bg, bgPath);

                Color washColor = mode == BubbleMode.Listening
                    ? Color.FromArgb(18, TerracottaDot)
                    : (mode == BubbleMode.Speaking ? Color.FromArgb(18, MatchaBar) : Color.FromArgb(14, pal.Accent));

                GraphicsState st = g.Save();
                g.SetClip(bgPath);
                RectangleF washRect = new RectangleF(outer.Left, outer.Top, S(118), outer.Height);
                using (LinearGradientBrush lgb = new LinearGradientBrush(washRect, washColor, Color.FromArgb(0, washColor), LinearGradientMode.Horizontal))
                    g.FillRectangle(lgb, washRect);
                using (Pen sheen = new Pen(Color.FromArgb(205, 255, 255, 255), 1.0f))
                    g.DrawLine(sheen, outer.Left + rad * 0.8f, outer.Top + 1.0f, outer.Right - rad * 0.8f, outer.Top + 1.0f);
                g.Restore(st);

                Color rimColor = mode == BubbleMode.Listening
                    ? Color.FromArgb(215, 224, 162, 152)
                    : (mode == BubbleMode.Speaking ? Color.FromArgb(210, 198, 206, 188) : HairlineRest);
                using (Pen rim = new Pen(rimColor, Math.Max(1.0f, 1.1f * uiScale)))
                    g.DrawPath(rim, bgPath);
            }

            DrawLeftBadge(g, new RectangleF(rBadge.X, rBadge.Y, rBadge.Width, rBadge.Height));
            DrawTextBlock(g);

            if (mode == BubbleMode.Status || mode == BubbleMode.Routine)
            {
                if (mode == BubbleMode.Routine)
                    DrawActionPill(g, rExpand, I18n.T("查看", "View"), hoverExpand, pressExpand, false);
                DrawDismissPill(g, rStop, hoverStop, pressStop);
            }
            else
            {
                DrawActionPill(g, rExpand, I18n.T("展开", "Open"), hoverExpand, pressExpand, false);
                DrawActionPill(g, rStop, I18n.T("停", "Stop"), hoverStop, pressStop, true);
            }
        }

        void DrawSoftShadow(Graphics g, RectangleF outer, float rad, float offsetY, int alpha, float inflate)
        {
            RectangleF sr = new RectangleF(outer.X - inflate, outer.Y + offsetY, outer.Width + inflate * 2f, outer.Height);
            using (GraphicsPath sp = UiPaint.MakeRoundRect(sr, rad + inflate * 0.5f))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(alpha, pal.ShadowInk)))
                g.FillPath(sb, sp);
        }

        void DrawLeftBadge(Graphics g, RectangleF r)
        {
            float cx = r.Left + r.Width * 0.5f, cy = r.Top + r.Height * 0.5f, u = r.Width / 34f;
            if (mode == BubbleMode.Listening)
            {
                double wave = 0.5 + 0.5 * Math.Sin(animPhase * 1.55);
                float haloR = (float)(r.Width * (0.34 + 0.16 * wave));
                float dotR = (float)(r.Width * (0.19 + 0.025 * wave));
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(24, TerracottaDot))) g.FillEllipse(bg, r);
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(Math.Max(10, (int)(66 - 40 * wave)), TerracottaDot)))
                    g.FillEllipse(halo, cx - haloR, cy - haloR, haloR * 2f, haloR * 2f);
                using (SolidBrush dot = new SolidBrush(TerracottaDot))
                    g.FillEllipse(dot, cx - dotR, cy - dotR, dotR * 2f, dotR * 2f);
                using (SolidBrush glint = new SolidBrush(Color.FromArgb(165, 255, 245, 240)))
                    g.FillEllipse(glint, cx - dotR * 0.44f, cy - dotR * 0.46f, dotR * 0.42f, dotR * 0.42f);
            }
            else if (mode == BubbleMode.Speaking)
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(24, MatchaBar))) g.FillEllipse(bg, r);
                float barW = Math.Max(2.0f, 2.4f * u), gap = 4.3f * u, startX = cx - gap * 2f;
                bool activeAnim = animTimer.Enabled;
                for (int i = 0; i < 5; i++)
                {
                    double env = (i == 2) ? 1.0 : ((i == 1 || i == 3) ? 0.82 : 0.58);
                    double w = activeAnim ? (0.42 + 0.58 * Math.Abs(Math.Sin(animPhase * 1.65 + i * 0.85))) : (0.48 + 0.25 * env);
                    float bh = (float)Math.Max(4.2 * u, 16.5 * u * env * w);
                    float bx = startX + i * gap;
                    using (Pen bp = new Pen((i % 2 == 0) ? MatchaBar : HoneyBar, barW))
                    {
                        bp.StartCap = bp.EndCap = LineCap.Round;
                        g.DrawLine(bp, bx, cy - bh * 0.5f, bx, cy + bh * 0.5f);
                    }
                }
            }
            else if (mode == BubbleMode.Routine)
            {
                // 演示、待确认和未完成的任务都不能使用代表完成的对勾。
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(26, pal.Accent))) g.FillEllipse(fill, r);
                using (Pen clock = new Pen(pal.Accent, Math.Max(1.45f, 2.0f * u)))
                {
                    clock.StartCap = clock.EndCap = LineCap.Round;
                    g.DrawEllipse(clock, cx - 9f * u, cy - 9f * u, 18f * u, 18f * u);
                    g.DrawLine(clock, cx, cy - 5f * u, cx, cy);
                    g.DrawLine(clock, cx, cy, cx + 4f * u, cy + 2f * u);
                }
            }
            else
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(22, pal.Success))) g.FillEllipse(bg, r);
                using (Pen ck = new Pen(pal.Success, Math.Max(1.8f, 2.1f * u)))
                {
                    ck.StartCap = ck.EndCap = LineCap.Round;
                    ck.LineJoin = LineJoin.Round;
                    g.DrawLines(ck, new PointF[] { new PointF(cx - 5.4f * u, cy + 0.2f * u), new PointF(cx - 1.3f * u, cy + 4.3f * u), new PointF(cx + 6.0f * u, cy - 4.2f * u) });
                }
            }
        }

        void DrawTextBlock(Graphics g)
        {
            Font fSpeaker = UiFonts.Medium(CurrentSpeakerFontPx);
            Font fBody = UiFonts.GetPx(CurrentSubtitleFontPx);

            string head = ResolveSpeakerHeaderText();
            string body = ResolvePrimaryBodyText();
            Color headCol = mode == BubbleMode.Listening
                ? Color.FromArgb(186, 76, 62)
                : (mode == BubbleMode.Speaking ? Color.FromArgb(52, 118, 84) : pal.SubText);
            Color bodyCol = (mode == BubbleMode.Listening && string.IsNullOrEmpty(primaryText)) ? pal.Muted : EspressoInk;

            using (SolidBrush hb = new SolidBrush(headCol))
                g.DrawString(head, fSpeaker, hb, new RectangleF(rSpeaker.X, rSpeaker.Y, rSpeaker.Width, rSpeaker.Height), sfSingle);
            using (SolidBrush bb = new SolidBrush(bodyCol))
                g.DrawString(body, fBody, bb, new RectangleF(rBody.X, rBody.Y, rBody.Width, rBody.Height), sfWrap);
        }

        static string TailFit(string text, int maxUnits)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int total = 0;
            for (int i = 0; i < text.Length; i++) total += text[i] > 127 ? 2 : 1;
            if (total <= maxUnits) return text;

            int acc = 0, start = text.Length;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                int w = text[i] > 127 ? 2 : 1;
                if (acc + w > maxUnits - 2) break;
                acc += w;
                start = i;
            }
            return "…" + text.Substring(start);
        }

        void DrawDismissPill(Graphics g, Rectangle bounds, bool hovered, bool pressed)
        {
            RectangleF rf = new RectangleF(bounds.X + 0.5f, bounds.Y + (pressed ? 1.1f : 0.5f), bounds.Width - 1.0f, bounds.Height - 1.0f);
            float rad = Math.Min(rf.Height * 0.45f, S(9));

            Color fill = (hovered || pressed)
                ? Color.FromArgb(pressed ? 242 : 248, 243, 236, 226)
                : Color.FromArgb(165, 248, 244, 236);
            Color bdr = hovered
                ? Color.FromArgb(200, 212, 200, 184)
                : Color.FromArgb(135, 224, 215, 201);

            using (GraphicsPath gp = UiPaint.MakeRoundRect(rf, rad))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (Pen pen = new Pen(bdr, 0.9f)) g.DrawPath(pen, gp);
            }

            float cx = rf.Left + rf.Width * 0.5f;
            float cy = rf.Top + rf.Height * 0.5f;
            float arm = Math.Max(3.2f, 3.8f * uiScale);
            Color fg = hovered ? pal.Text : pal.Muted;
            using (Pen xp = new Pen(fg, Math.Max(1.4f, 1.55f * uiScale)))
            {
                xp.StartCap = xp.EndCap = LineCap.Round;
                g.DrawLine(xp, cx - arm, cy - arm, cx + arm, cy + arm);
                g.DrawLine(xp, cx + arm, cy - arm, cx - arm, cy + arm);
            }
        }

        void DrawActionPill(Graphics g, Rectangle bounds, string label, bool hovered, bool pressed, bool isDanger)
        {
            Font fBtn = UiFonts.Medium(Math.Max(11f, 12.5f * uiScale));
            RectangleF rf = new RectangleF(bounds.X + 0.5f, bounds.Y + (pressed ? 1.1f : 0.5f), bounds.Width - 1.0f, bounds.Height - 1.0f);
            float rad = Math.Min(rf.Height * 0.45f, S(9));

            Color fill = (hovered || pressed)
                ? (isDanger ? Color.FromArgb(pressed ? 44 : 26, pal.Danger) : Color.FromArgb(pressed ? 245 : 250, 245, 237, 226))
                : Color.FromArgb(230, 250, 246, 239);
            Color bdr = hovered
                ? (isDanger ? Color.FromArgb(165, pal.Danger) : Color.FromArgb(215, 212, 200, 184))
                : Color.FromArgb(185, 226, 217, 203);

            using (GraphicsPath gp = UiPaint.MakeRoundRect(rf, rad))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (Pen pen = new Pen(bdr, 0.95f)) g.DrawPath(pen, gp);
            }
            Color fg = isDanger ? (hovered ? pal.Danger : pal.SubText) : (hovered ? pal.Text : pal.SubText);
            using (SolidBrush tb = new SolidBrush(fg)) g.DrawString(label, fBtn, tb, rf, sfCenter);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); isHovered = true; hideTimer.Stop(); }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovered = false;
            bool dirty = hoverExpand || hoverStop || pressExpand || pressStop;
            hoverExpand = hoverStop = pressExpand = pressStop = false;
            Cursor = Cursors.Default;
            if (dirty) PresentIfVisible();
            if (Visible && mode != BubbleMode.Listening && !speakingActive) RestartAutoHide();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool he = (mode != BubbleMode.Status) && !rExpand.IsEmpty && rExpand.Contains(e.Location);
            bool hs = rStop.Contains(e.Location);
            if (he != hoverExpand || hs != hoverStop)
            {
                hoverExpand = he; hoverStop = hs;
                Cursor = (he || hs) ? Cursors.Hand : Cursors.Default;
                PresentIfVisible();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (mode != BubbleMode.Status && !rExpand.IsEmpty && rExpand.Contains(e.Location)) { pressExpand = true; PresentIfVisible(); }
            else if (rStop.Contains(e.Location)) { pressStop = true; PresentIfVisible(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            bool fireExpand = (mode != BubbleMode.Status) && pressExpand && !rExpand.IsEmpty && rExpand.Contains(e.Location);
            bool fireStop = pressStop && rStop.Contains(e.Location);
            if (pressExpand || pressStop) { pressExpand = pressStop = false; PresentIfVisible(); }
            if (fireExpand)
            {
                Action cb = mode == BubbleMode.Routine ? openRoutine : RequestExpandChat;
                HideQuietly();
                if (cb != null) cb();
            }
            else if (fireStop)
            {
                HideQuietly();
                if (mode == BubbleMode.Listening || mode == BubbleMode.Speaking)
                {
                    Action cb = RequestStopVoice;
                    if (cb != null) cb();
                }
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                openRoutine = null;
                animTimer.Stop();
                hideTimer.Stop();
                hoverExpand = hoverStop = pressExpand = pressStop = isHovered = false;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!allowRealClose &&
                e.CloseReason != CloseReason.WindowsShutDown &&
                e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                HideQuietly();
                return;
            }
            hideTimer.Stop();
            animTimer.Stop();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop(); animTimer.Dispose();
                hideTimer.Stop(); hideTimer.Dispose();
                surface.Dispose();
                sfSingle.Dispose(); sfWrap.Dispose(); sfCenter.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
