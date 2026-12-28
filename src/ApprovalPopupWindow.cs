using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed class AssistantApprovalView
    {
        public bool Automatic;
        public string ConversationId = "";
        public string Id = "";
        public string BotId = "";
        public string BotName = I18n.T("小蜜", "Honey");
        public string ToolName = "";
        public string ToolTitle = "";
        public string ActionClass = "change"; // look | change | send | spend | delete
        public string Summary = "";
        public string Detail = "";
        public bool RequiresHold;             // True for delete / shell_run / irrevocable actions (1.5s hold!)
    }

    // Tactile daylight warm-cinnabar 1.5-second hold-to-confirm ceramic keycap for irrevocable safety gates.
    internal sealed class HoldConfirmButton : Control
    {
        public const int HoldDurationMs = 1500;

        public event Action HoldCompleted;
        public event Action HoldCancelledEarly;

        readonly Timer holdTimer = new Timer();
        readonly Stopwatch sw = new Stopwatch();
        readonly StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

        bool holding, hovered, completed;
        float progress;
        WarmPalette pal = WarmPalette.CreateForMode(0);

        public int CornerRadius = 9;
        public string IdleText = I18n.T("按住 1.5 秒确认删除", "Hold 1.5s to delete");

        public HoldConfirmButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            holdTimer.Interval = 16;
            holdTimer.Tick += OnTick;
        }

        public void ApplyPalette(WarmPalette p)
        {
            pal = p ?? WarmPalette.Default;
            Invalidate();
        }

        public void ResetHold()
        {
            holding = completed = false;
            progress = 0f;
            holdTimer.Stop();
            sw.Reset();
            Invalidate();
        }

        void OnTick(object sender, EventArgs e)
        {
            if (!holding) { holdTimer.Stop(); return; }
            progress = Math.Min(1f, (float)sw.ElapsedMilliseconds / HoldDurationMs);
            Invalidate();
            if (progress >= 1f && !completed)
            {
                completed = true;
                holding = false;
                holdTimer.Stop();
                Action cb = HoldCompleted;
                if (cb != null) cb();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; CancelEarlyIfHolding(); Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); CancelEarlyIfHolding(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            completed = false;
            holding = true;
            progress = 0f;
            sw.Restart();
            holdTimer.Start();
            Invalidate();
        }

        void CancelEarlyIfHolding()
        {
            if (!holding) return;
            bool wasPartial = progress > 0.04f && !completed;
            holding = false;
            holdTimer.Stop();
            sw.Reset();
            progress = 0f;
            Invalidate();
            if (wasPartial) { Action cb = HoldCancelledEarly; if (cb != null) cb(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            // Match PillButton's 3px bottom contact-shadow allowance so keycaps align identically
            float h = Math.Max(10f, Height - 3.0f);
            RectangleF rc = new RectangleF(1.0f, holding ? 1.5f : 0.5f, Math.Max(10f, Width - 2.0f), h);
            Color cinnabar = pal.Danger;
            Color topFill = (hovered || holding) ? Color.FromArgb(255, 240, 237) : Color.FromArgb(255, 248, 246);
            Color botFill = (hovered || holding) ? Color.FromArgb(248, 224, 219) : Color.FromArgb(252, 235, 231);

            if (!holding)
            {
                using (GraphicsPath shAmb = UiPaint.MakeRoundRect(new RectangleF(rc.X - 0.4f, rc.Y + 2.3f, rc.Width + 0.8f, rc.Height), CornerRadius + 0.4f))
                using (SolidBrush sbAmb = new SolidBrush(Color.FromArgb(hovered ? 12 : 9, pal.ShadowInk)))
                    g.FillPath(sbAmb, shAmb);
                using (GraphicsPath shCon = UiPaint.MakeRoundRect(new RectangleF(rc.X, rc.Y + 1.4f, rc.Width, rc.Height), CornerRadius))
                using (SolidBrush sbCon = new SolidBrush(Color.FromArgb(hovered ? 22 : 17, pal.ShadowInk)))
                    g.FillPath(sbCon, shCon);
            }

            using (GraphicsPath gp = UiPaint.MakeRoundRect(rc, CornerRadius))
            {
                using (LinearGradientBrush bg = new LinearGradientBrush(new RectangleF(rc.X, rc.Y - 0.5f, rc.Width, rc.Height + 1.0f), topFill, botFill, LinearGradientMode.Vertical))
                {
                    bg.WrapMode = WrapMode.TileFlipXY;
                    g.FillPath(bg, gp);
                }

                if (progress > 0.001f)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(gp, CombineMode.Intersect);
                    using (LinearGradientBrush progBr = new LinearGradientBrush(rc, UiPaint.Shift(cinnabar, 10), UiPaint.Shift(cinnabar, -8), LinearGradientMode.Vertical))
                        g.FillRectangle(progBr, rc.X, rc.Y, rc.Width * progress, rc.Height);
                    g.Restore(st);
                }

                float sheenInset = Math.Min(CornerRadius * 0.78f, rc.Width * 0.3f);
                if (rc.Right - sheenInset > rc.Left + sheenInset)
                {
                    using (Pen hi = new Pen(Color.FromArgb(progress > 0.1f ? 90 : 210, 255, 255, 255), 1.0f))
                        g.DrawLine(hi, rc.Left + sheenInset, rc.Top + 1.0f, rc.Right - sheenInset, rc.Top + 1.0f);
                }

                using (Pen pen = new Pen(Color.FromArgb(hovered || holding ? 225 : 175, cinnabar), 1.1f))
                    g.DrawPath(pen, gp);
            }

            string label = holding
                ? string.Format(I18n.T("继续按住 ({0:0.0}秒)...", "Keep holding ({0:0.0}s)"), Math.Max(0.1, (HoldDurationMs - sw.ElapsedMilliseconds) / 1000.0))
                : IdleText;
            Color textCol = (progress > 0.45f) ? Color.FromArgb(255, 253, 249) : Color.FromArgb(164, 52, 46);
            using (SolidBrush tb = new SolidBrush(textCol))
                g.DrawString(label, Font, tb, rc, sf);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { holdTimer.Stop(); holdTimer.Dispose(); sf.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Sunlit Japanese stationery Desktop Approval Card ("先问再做") — calm 3-layer porcelain safety gate.
    internal sealed class ApprovalPopupWindow : DaylightCardForm
    {
        const int BaseW = 544;
        const int BaseH = 412;

        public event Action<string, string> DecisionSubmitted; // (approvalId, allow_once | allow_session | deny)
        public event Action RequestOpenWorkbench;

        readonly RoundCardBox detailCard = new RoundCardBox();
        readonly TextBox detailBox = CreateReadOnlyBox();
        readonly Label hintLabel = new UiLabel();
        readonly PillButton btnDeny = new PillButton();
        readonly PillButton btnSession = new PillButton();
        readonly PillButton btnAllow = new PillButton();
        readonly HoldConfirmButton btnHoldDelete = new HoldConfirmButton();
        readonly PillButton btnOpenBoard = new PillButton();

        AssistantApprovalView current;
        bool showDangerHold;
        bool showSessionBtn;
        public string CurrentApprovalId { get { return current != null ? current.Id : null; } }

        public ApprovalPopupWindow(Func<int> themeModeProvider, Icon appIcon)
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

            btnDeny.Text = I18n.T("拒绝", "Deny");
            btnDeny.Variant = PillVariant.Secondary;
            btnDeny.Click += delegate { Submit("deny"); };
            Controls.Add(btnDeny);

            btnSession.Text = I18n.T("这次会话不用问", "Allow this session");
            btnSession.Variant = PillVariant.Secondary;
            btnSession.Click += delegate { Submit("allow_session"); };
            Controls.Add(btnSession);

            btnAllow.Text = I18n.T("允许一次", "Allow once");
            btnAllow.Variant = PillVariant.Primary;
            btnAllow.Click += delegate { Submit("allow_once"); };
            Controls.Add(btnAllow);

            btnHoldDelete.HoldCompleted += delegate { Submit("allow_once"); };
            btnHoldDelete.HoldCancelledEarly += delegate { hintLabel.Text = I18n.T("松手已取消：安全保护要求连续按住 1.5 秒", "Canceled. Hold for 1.5 seconds without releasing."); };
            Controls.Add(btnHoldDelete);

            RebuildLayout(1.0f);
            ApplyPalette();
        }

        public void ShowApproval(AssistantApprovalView approval)
        {
            if (approval == null) return;
            current = approval;
            RebuildLayout(DetectClampedDpi(BaseW, BaseH));
            ApplyPalette();

            SetReadOnlyText(detailBox, string.IsNullOrWhiteSpace(approval.Detail)
                ? (approval.Summary ?? I18n.T("请确认是否允许助理执行此操作。", "Allow this assistant to perform the action?"))
                : approval.Detail);

            showDangerHold = approval.RequiresHold || approval.ActionClass == "delete";
            showSessionBtn = !showDangerHold && approval.ActionClass == "change";

            btnHoldDelete.ResetHold();
            btnHoldDelete.Visible = showDangerHold;
            btnAllow.Visible = !showDangerHold;
            btnSession.Visible = showSessionBtn;

            if (showDangerHold)
            {
                btnHoldDelete.IdleText = approval.ActionClass == "delete" ? I18n.T("按住 1.5 秒确认删除", "Hold 1.5s to delete") : I18n.T("按住 1.5 秒确认执行", "Hold 1.5s to run");
                hintLabel.Text = I18n.T("请先核对操作对象。按住 1.5 秒才会执行，关闭可稍后处理。", "Check the target. Hold for 1.5 seconds to run. Close to decide later.");
            }
            else if (approval.ActionClass == "send" || approval.ActionClass == "spend")
            {
                btnAllow.Text = I18n.T("确认执行", "Confirm");
                hintLabel.Text = I18n.T("请核对接收方和费用。确认后才会执行本次操作。", "Check the recipient and cost. Only this action will run.");
            }
            else
            {
                btnAllow.Text = I18n.T("允许一次", "Allow once");
                hintLabel.Text = I18n.T("关闭可稍后处理，点「拒绝」会取消。可从托盘重新打开。", "Close to review later in the tray. Deny cancels this request.");
            }

            LayoutButtons();
            PositionBottomRight();
            Show();
            Activate();
            Invalidate();
        }

        public void DismissIfMatches(string approvalId)
        {
            if (current != null && (string.IsNullOrEmpty(approvalId) || current.Id == approvalId))
            {
                current = null;
                btnHoldDelete.ResetHold();
                if (Visible) Hide();
            }
        }

        void Submit(string decision)
        {
            if (current == null) return;
            string id = current.Id;
            btnAllow.Enabled = btnSession.Enabled = btnDeny.Enabled = btnHoldDelete.Enabled = false;
            hintLabel.Text = I18n.T("正在提交你的决定...", "Sending decision…");

            Action<string, string> cb = DecisionSubmitted;
            if (cb != null) cb(id, decision);

            current = null;
            Hide();
            btnAllow.Enabled = btnSession.Enabled = btnDeny.Enabled = btnHoldDelete.Enabled = true;
            btnHoldDelete.ResetHold();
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
            Font fBtn = UiFonts.ActionText(uiScale);
            Font fSmall = UiFonts.ControlText(uiScale);

            detailBox.Font = fBody;
            hintLabel.Font = UiFonts.GetPx(CardHintFontPx * uiScale);
            btnSession.Font = btnOpenBoard.Font = fSmall;
            btnDeny.Font = btnAllow.Font = btnHoldDelete.Font = fBtn;

            int pad = S(22);
            detailCard.CornerRadius = S(12);
            detailCard.Pad = S(18);
            detailCard.SetBounds(pad, S(118), Width - pad * 2, S(164));
            detailCard.LayoutHosted();
            SyncReadOnlyScrollBars(detailBox);

            hintLabel.SetBounds(pad, S(290), Width - pad * 2, S(34));
            btnOpenBoard.CornerRadius = S(9);
            btnOpenBoard.SetBounds(pad, S(354), S(128), S(40));
            LayoutButtons();
        }

        void LayoutButtons()
        {
            int pad = S(22), y = S(354), h = S(40);
            btnDeny.CornerRadius = btnSession.CornerRadius = btnAllow.CornerRadius = btnHoldDelete.CornerRadius = S(9);

            if (showDangerHold)
            {
                btnHoldDelete.SetBounds(Width - pad - S(222), y, S(222), h);
                btnDeny.SetBounds(btnHoldDelete.Left - S(86), y, S(78), h);
            }
            else if (showSessionBtn)
            {
                btnAllow.SetBounds(Width - pad - S(90), y, S(90), h);
                btnSession.SetBounds(btnAllow.Left - S(148), y, S(140), h);
                btnDeny.SetBounds(btnSession.Left - S(82), y, S(74), h);
            }
            else
            {
                btnAllow.SetBounds(Width - pad - S(112), y, S(112), h);
                btnDeny.SetBounds(btnAllow.Left - S(86), y, S(78), h);
            }
        }

        protected override void OnPaletteApplied()
        {
            detailCard.ApplyPalette(pal);
            detailBox.BackColor = HostedSheetBackColor(pal);
            detailBox.ForeColor = pal.Text;
            hintLabel.ForeColor = pal.SubText;
            hintLabel.BackColor = pal.WindowBg;
            btnDeny.ApplyPalette(pal);
            btnSession.ApplyPalette(pal);
            btnAllow.ApplyPalette(pal);
            btnOpenBoard.ApplyPalette(pal);
            btnHoldDelete.ApplyPalette(pal);
        }

        static string ActionClassLabel(string cls)
        {
            switch (cls)
            {
                case "delete": return I18n.T("高风险 · 删除", "High risk · Delete");
                case "spend": return I18n.T("需确认 · 费用", "Confirm cost");
                case "send": return I18n.T("需确认 · 外发", "Confirm sending");
                case "change": return I18n.T("修改操作", "Edit");
                default: return I18n.T("待你确认", "Review");
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            string botName = current != null && !string.IsNullOrEmpty(current.BotName) ? current.BotName : I18n.T("私人助理", "Personal assistant");
            string cls = current != null ? current.ActionClass : "change";
            bool isDanger = (current != null && current.RequiresHold) || cls == "delete";

            Color accentBar = isDanger ? pal.Danger : pal.Accent;
            Color badgeBg = isDanger ? Color.FromArgb(253, 238, 236) : pal.AccentSoft;
            Color badgeFg = isDanger ? Color.FromArgb(168, 52, 46) : pal.Accent;
            Color frameCol = isDanger ? Color.FromArgb(155, pal.Danger) : pal.Hairline;

            PaintCardHeader(g, accentBar, botName + I18n.T(" 想先问你一声", " needs approval"), ActionClassLabel(cls), badgeBg, badgeFg);

            string summary = current != null && !string.IsNullOrEmpty(current.Summary)
                ? current.Summary
                : (current != null && !string.IsNullOrEmpty(current.ToolTitle) ? current.ToolTitle : I18n.T("等待你确认此操作", "Waiting for approval"));
            DrawWrappedText(g, summary, UiFonts.Medium(CardHeadlineFontPx * uiScale), pal.Text, new RectangleF(S(22), S(64), Width - S(44), S(48)));

            PaintFooterTray(g, S(334));
            PaintOuterHairline(g, frameCol);
        }
    }
}
