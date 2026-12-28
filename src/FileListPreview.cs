using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    // 文件清单不依赖模型。读取目录可能耗时，放到后台执行，不阻塞输入。
    internal sealed class FileListPreview : Panel
    {
        readonly TextBox body = new UiTextBox { Multiline = true, ReadOnly = true, WordWrap = true,
            BorderStyle = BorderStyle.None, ScrollBars = ScrollBars.Vertical, AccessibleName = I18n.T("附件分类清单", "Attachment list") };
        readonly PillButton back = new PillButton { Text = I18n.T("返回  Esc", "Back  Esc"), Variant = PillVariant.Ghost };
        readonly PillButton copy = new PillButton { Text = I18n.T("复制清单", "Copy list"), Variant = PillVariant.Primary, Enabled = false };
        readonly Label note = new UiLabel { TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        readonly Control editor;
        readonly float scale;

        FileListPreview(Control input, WarmPalette pal, float uiScale)
        {
            Name = "FileListPreview";
            Dock = DockStyle.Fill;
            BackColor = pal.WindowBg;
            scale = uiScale;
            headerLine = pal.Hairline;
            editor = input;
            DoubleBuffered = true;
            Label title = new UiLabel { Text = I18n.T("本机清单", "Local file list"), Font = UiFonts.Heading(scale),
                ForeColor = pal.Text, TextAlign = ContentAlignment.MiddleLeft };
            title.SetBounds(S(23), S(10), S(180), S(36));
            note.Font = UiFonts.GetPx(13 * scale);
            note.ForeColor = pal.SubText;
            note.Text = I18n.T("按类型整理文件名，文件夹只列顶层，最多 40 项", "Grouped by type. Up to 40 top-level names per folder.");
            body.Font = UiFonts.Reading(scale);
            body.BackColor = pal.Surface;
            body.ForeColor = pal.Text;
            body.Text = I18n.T("正在读取本机清单…", "Reading local list…");
            copy.Font = UiFonts.ActionText(scale);
            back.Font = UiFonts.ControlText(scale);
            back.ApplyPalette(pal);
            copy.ApplyPalette(pal);
            back.Click += delegate { Dismiss(); };
            copy.Click += delegate
            {
                try { Clipboard.SetText(body.Text); note.Text = I18n.T("清单已复制，可粘贴到其他应用", "List copied. Paste into another app."); }
                catch { note.Text = I18n.T("剪贴板正被占用，请重试", "Clipboard busy. Try again."); }
            };
            Controls.AddRange(new Control[] { title, note, body, back, copy });
            Resize += delegate
            {
                back.SetBounds(Width - S(127), S(10), S(106), S(35));
                LayoutList();
                note.SetBounds(S(24), Height - S(52), Width - S(172), S(36));
                copy.SetBounds(Width - S(135), Height - S(54), S(112), S(38));
            };
        }

        void LayoutList()
        {
            body.SetBounds(S(38), S(74), Math.Max(1, Width - S(76)), UiFonts.WholeRows(body, Math.Max(1, Height - S(146))));
        }

        // 清单覆盖主窗口时，Tab 和 Shift+Tab 只在可见控件内切换。
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData != Keys.Tab && keyData != (Keys.Shift | Keys.Tab)) return base.ProcessDialogKey(keyData);
            Control current = back.Focused ? back : copy.Focused ? copy : (Control)body;
            SelectNextControl(current, keyData == Keys.Tab, true, false, true);
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle box = new Rectangle(S(16), S(54), Width - S(32), Height - S(116));
            UiPaint.FillSoftSurface(e.Graphics, box, S(12), body.BackColor, headerLine, body.ForeColor, false, false);
        }

        readonly Color headerLine;
        int S(int n) { return (int)Math.Round(n * scale); }

        internal static void Open(Form owner, Control input, WarmPalette pal, float scale, string[] paths, Size picture)
        {
            if (owner.Controls["FileListPreview"] != null) return;
            FileListPreview view = new FileListPreview(input, pal, scale);
            owner.Controls.Add(view);
            owner.VisibleChanged += view.OnOwnerVisibility;
            view.BringToFront();
            view.body.Focus();
            string[] current = (string[])paths.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                string list;
                try { list = AttachmentInfo.LocalList(current, picture); }
                catch { list = ""; }
                if (view.IsDisposed || !view.IsHandleCreated) return;
                try
                {
                    view.BeginInvoke((Action)delegate
                    {
                        if (view.IsDisposed) return;
                        view.body.Text = list.Length == 0 ? I18n.T("未能读取清单，请核对附件后重试", "Could not read the list. Check the files.") : list;
                        view.LayoutList();
                        view.body.Select(0, 0);
                        view.body.ScrollToCaret();
                        view.copy.Enabled = list.Length > 0;
                    });
                }
                catch (InvalidOperationException) { } // 窗口已关闭。
            });
        }

        void Dismiss()
        {
            Dispose();
            if (editor.CanFocus) editor.Focus();
        }

        internal static bool RouteKey(Form owner, KeyEventArgs e)
        {
            FileListPreview view = owner.Controls["FileListPreview"] as FileListPreview;
            if (view == null) return false;
            if (e.KeyCode == Keys.Escape) { e.Handled = e.SuppressKeyPress = true; view.Dismiss(); }
            else if (!view.ContainsFocus) { e.Handled = e.SuppressKeyPress = true; view.body.Focus(); }
            return true;
        }

        void OnOwnerVisibility(object sender, EventArgs e)
        {
            if (!((Form)sender).Visible) Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Parent != null) Parent.VisibleChanged -= OnOwnerVisibility;
            base.Dispose(disposing);
        }
    }
}
