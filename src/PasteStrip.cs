using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class ClipboardManager
    {
#if INCLUDE_VERIFY
        internal Func<IntPtr> TestForeground { get; set; }
#endif
        internal IntPtr PasteTarget()
        {
#if INCLUDE_VERIFY
            if (TestForeground != null) return TestForeground();
#endif
            return Win32Ui.GetForegroundWindowHandle();
        }

        // 用户每次点一下才贴一条，不抢回焦点，也不发回车。
        internal bool PasteNext(IntPtr target, string text, Func<bool> sameControl = null)
        {
            if (target == IntPtr.Zero || target != PasteTarget() ||
                (IsSuspended != null && IsSuspended()) || Control.ModifierKeys != Keys.None ||
                (sameControl != null && !sameControl())) return false;
            if (!PutOnSystemClipboard(new ClipItem { Text = text })) return false;
            if (ownWrite == 0 || ownWrite != SequenceNumber || PasteTarget() != target ||
                (sameControl != null && !sameControl()) || Control.ModifierKeys != Keys.None) return false;
#if !INCLUDE_VERIFY
            SendCtrlKey((byte)Keys.V);
#endif
            return true;
        }
    }

    internal sealed class PasteStrip : Form
    {
        readonly string[] items;
        readonly IntPtr target;
        readonly ClipboardManager manager;
        readonly WarmPalette palette;
        readonly float dpi;
        int index;
        bool inactive;
        Point start;
        bool moving;
        int S(int x) { return (int)Math.Round(x * dpi); }
        Rectangle ActionArea { get { return new Rectangle(Width - S(146), S(8), S(103), Height - S(16)); } }
        Rectangle CloseArea { get { return new Rectangle(Width - S(39), 0, S(39), Height); } }
        internal PasteStrip(ClipboardManager history, string[] text, IntPtr window, WarmPalette colors, float scale)
        {
            items = text;
            target = window;
            manager = history;
            palette = colors;
            dpi = scale;
            Text = I18n.T("逐条粘贴", "One by one");
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = palette.Surface;
            Rectangle work = Screen.FromHandle(window).WorkingArea;
            Size = new Size(Math.Min(S(396), work.Width), S(66));
            Location = new Point(work.Right - Width - S(12), work.Bottom - Height - S(14));
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }
            base.WndProc(ref m);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (index >= items.Length) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            using (Pen edge = new Pen(palette.Hairline)) g.DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
            using (StringFormat align = new StringFormat { LineAlignment = StringAlignment.Center,
                FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            using (SolidBrush ink = new SolidBrush(palette.Text))
            using (SolidBrush note = new SolidBrush(inactive ? palette.Danger : palette.SubText))
            using (SolidBrush label = new SolidBrush(palette.PrimaryText))
            {
                int w = ActionArea.Left - S(30);
                string preview = items[index].Replace('\n', ' ').Replace('\r', ' ');
                g.DrawString(inactive ? I18n.T("请先回到原窗口，再点粘贴", "Return to the original window first.") : I18n.T("逐条粘贴   ", "Paste in order    ") + (index + 1) + " / " + items.Length,
                    UiFonts.Caption(dpi), note, new Rectangle(S(16), S(7), w, S(23)), align);
                g.DrawString(preview, UiFonts.ActionText(dpi), ink, new Rectangle(S(16), S(30), w, S(28)), align);
                align.Alignment = StringAlignment.Center;
                UiPaint.FillTactileButton(g, ActionArea, S(10), palette.PrimaryFill, Color.Transparent, true, false, false);
                g.DrawString(index == items.Length - 1 ? I18n.T("粘贴并结束", "Paste last") : I18n.T("粘贴这条", "Paste"), UiFonts.ActionText(dpi), label, ActionArea, align);
                g.DrawString("×", UiFonts.ActionText(dpi), ink, CloseArea, align);
            }
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (CloseArea.Contains(e.Location)) { Close(); return; }
            if (ActionArea.Contains(e.Location))
            {
                if (index >= items.Length || e.Clicks > 1) return;
                inactive = !manager.PasteNext(target, items[index]);
                if (!inactive && ++index >= items.Length) { Close(); return; }
                Invalidate();
                return;
            }
            start = e.Location;
            moving = Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!moving || !Capture) { Cursor = e.X >= ActionArea.Left ? Cursors.Hand : Cursors.SizeAll; return; }
            Point point = PointToScreen(e.Location);
            Rectangle wa = Screen.FromPoint(point).WorkingArea;
            Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - Width, point.X - start.X)),
                Math.Max(wa.Top, Math.Min(wa.Bottom - Height, point.Y - start.Y)));
        }
        protected override void OnMouseUp(MouseEventArgs e) { moving = Capture = false; }
    }
}
