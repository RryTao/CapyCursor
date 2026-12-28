using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    // 先展示本机结果，用户选择用途后才处理。关闭不会替换原文。
    internal sealed class TextReview : TactileModalForm
    {
        readonly RoundInputBox caption, body;
        readonly PillButton accept;
        internal string CaptionText { get { return caption == null ? "" : caption.RealText.Trim(); } }
        internal string Content { get { return body.RealText; } }
        internal Func<string, string> ValidateContent;
        string error = "";

        internal TextReview(WarmPalette palette, float scale, string title, string hint,
            string text, string primary, string other, string name)
            : base(palette, scale, title)
        {
            ConfigureDialogSize(S(516), S(398));
            int top = 106;
            AddPaintedLabel(new Rectangle(S(22), S(66), S(474), S(29)), hint, fSubtitle, pal.SubText, false);
            if (name != null)
            {
                caption = Field(I18n.T("动作名称", "Action name"), name, I18n.T("最多 6 个汉字或 12 个英文字母", "Label, up to 12 characters"), 104, 42, false);
                caption.Inner.MaxLength = 12;
                top = 156;
            }
            body = Field(I18n.T("正文", "Content"), text, name == null ? I18n.T("输入内容", "Enter text") : I18n.T("写下对选中文字的处理要求", "Describe what to do with the selection"), top, 294 - top, true);
            if (name != null) body.Inner.MaxLength = 2000;
            if (!string.IsNullOrEmpty(other))
                Button(other, 20, 140, PillVariant.Ghost, delegate { DialogResult = DialogResult.Retry; Close(); });
            Button(I18n.T("取消", "Cancel"), 268, 84, PillVariant.Secondary, CancelAndClose);
            accept = Button(primary, 364, 130, PillVariant.Primary, Submit);
            body.Inner.TextChanged += delegate { UpdateState(); };
            if (caption != null) caption.Inner.TextChanged += delegate { UpdateState(); };
            UpdateState();
            Shown += delegate { body.Inner.Select(0, 0); body.Inner.Focus(); };
        }

        internal static float Fit(Control owner, float dpi)
        {
            Rectangle wa = Screen.FromControl(owner).WorkingArea;
            return Math.Min(dpi, Math.Min(wa.Width / 540f, wa.Height / 422f));
        }
        RoundInputBox Field(string label, string value, string hint, int top, int height, bool multi)
        {
            RoundInputBox input = new RoundInputBox { Font = fInput, Multiline = multi, PadX = S(12), PadY = S(9),
                CornerRadius = S(10), PlaceholderText = hint };
            input.ApplyPalette(pal);
            input.Inner.AccessibleName = label;
            input.Inner.AcceptsReturn = multi;
            input.RealText = value ?? "";
            input.SetBounds(S(22), S(top), S(472), S(height));
            AddBodyControl(input);
            return input;
        }
        PillButton Button(string label, int left, int width, PillVariant variant, Action invoke)
        {
            PillButton b = new PillButton { Text = label, Font = variant == PillVariant.Primary ? fBtnBold : fBtn,
                Variant = variant, CornerRadius = S(10), AccessibleName = label };
            b.ApplyPalette(pal);
            b.SetBounds(S(left), S(348), S(width), S(36));
            b.Click += delegate { invoke(); };
            Controls.Add(b);
            FooterControls.Add(b);
            return b;
        }
        void UpdateState()
        {
            accept.Enabled = !string.IsNullOrWhiteSpace(Content) && (caption == null || CaptionText.Length > 0);
            if (error.Length > 0) { error = ""; Invalidate(); }
        }
        void Submit()
        {
            if (!accept.Enabled) return;
            error = ValidateContent == null ? "" : ValidateContent(Content) ?? "";
            if (error.Length > 0) { Invalidate(); return; }
            DialogResult = DialogResult.OK;
            Close();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (error.Length > 0)
                using (SolidBrush b = new SolidBrush(pal.Danger))
                    e.Graphics.DrawString(error, fSubtitle, b, new Rectangle(S(23), S(298), S(472), S(30)), sfLeftNoWrap);
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Enter && body.Inner.Focused) return false;
            return base.ProcessCmdKey(ref msg, key);
        }
    }
}
