using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapyCursor
{
    // 非激活式听写条。鼠标点选模式、复制、填入均不会把原应用的输入焦点抢走。
    internal sealed class DictationStrip : Form
    {
        readonly ClipboardManager clipboard;
        readonly IntPtr target;
        readonly WarmPalette pal;
        readonly float dpi;
        readonly Func<bool> sameField;
        static string[] labels { get { return I18n.English ? labelsEn : labelsZh; } }
        static readonly string[] labelsZh = { "原话输入", "智能整理", "正式表达" };
        static readonly string[] labelsEn = { "Verbatim", "Clean up", "Formal" };
        internal Action StopInput;
        internal Action<string> ToAssistant;
        internal bool Direct;
        internal bool Ready { get; private set; }
        string source = "", shown = "", error = "";
        bool moving;
        bool waitingForKeyUp;
        Point grip;
        int mode;
        internal int Mode
        {
            get { return mode; }
            set { mode = Math.Max(0, Math.Min(value, 2)); RefreshWords(); }
        }
        int S(int x) { return (int)Math.Round(x * dpi); }
        Rectangle Tab(int index) { return new Rectangle(S(16 + index * 106), S(12), S(101), S(32)); }
        Rectangle CloseArea { get { return new Rectangle(Width - S(45), S(8), S(36), S(36)); } }
        Rectangle Primary { get { return new Rectangle(Width - S(110), Height - S(49), S(95), S(35)); } }
        Rectangle CopyArea { get { return new Rectangle(Primary.Left - S(66), Primary.Top, S(58), Primary.Height); } }
        Rectangle Other { get { return new Rectangle(CopyArea.Left - S(92), Primary.Top, S(84), Primary.Height); } }
        Rectangle Inline { get { return new Rectangle(S(16), S(53), Width - S(32), S(57)); } }

        internal DictationStrip(ClipboardManager history, IntPtr hwnd, WarmPalette colors, float scale, Func<bool> match)
        {
            target = hwnd;
            clipboard = history;
            pal = colors;
            sameField = match;
            Rectangle work = Screen.FromHandle(target).WorkingArea;
            if (work.Width < 300) work = Screen.PrimaryScreen.WorkingArea;
            dpi = Math.Max(.65f, Math.Min(scale, work.Width / 482f));
            Text = I18n.T("语音输入", "Dictate");
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = pal.Surface;
            DoubleBuffered = TopMost = true;
            ClientSize = new Size(S(454), S(172));
            Location = new Point(work.Left + (work.Width - Width) / 2, work.Bottom - Height - S(26));
            using (GraphicsPath path = UiPaint.MakeRoundRect(ClientRectangle, S(17))) Region = new Region(path);
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= Win32Ui.WS_EX_NOACTIVATE | Win32Ui.WS_EX_TOOLWINDOW;
                p.ClassStyle |= Win32Ui.CS_DROPSHADOW; return p; }
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Ui.WM_MOUSEACTIVATE) { m.Result = new IntPtr(Win32Ui.MA_NOACTIVATE); return; }
            base.WndProc(ref m);
        }

        internal void Heard(string text, bool final)
        {
            if (IsDisposed || Ready) return;
            source = (text ?? "").Trim();
            Ready = final && source.Length != 0;
            RefreshWords();
            if (Ready && Direct) Insert();
        }
        void RefreshWords()
        {
            shown = Ready ? SpokenText.Format(source, Mode) : source;
            Invalidate();
        }
        internal void InsertFromKey()
        {
            if (!Ready || waitingForKeyUp) return;
            if (Control.ModifierKeys == Keys.None) { Insert(); return; }
            // 让用户先松开自己的快捷键。仅本次按键短暂等待，不占用空闲帧。
            Timer wait = new Timer { Interval = 35 };
            int attempts = 0;
            waitingForKeyUp = true;
            wait.Tick += delegate
            {
                if (!IsDisposed && Visible && Control.ModifierKeys != Keys.None && ++attempts < 24) return;
                wait.Stop();
                wait.Dispose();
                waitingForKeyUp = false;
                if (!IsDisposed && Visible) Insert();
            };
            wait.Start();
        }
        internal bool Insert()
        {
            if (!Ready || !Visible || IsDisposed || string.IsNullOrEmpty(shown)) return false;
            if (!clipboard.PasteNext(target, shown, sameField))
            {
                error = I18n.T("未填入，检查原输入框", "Check the original field.");
                Invalidate();
                return false;
            }
            Close();
            return true;
        }
        void Label(Graphics g, string text, Rectangle bounds, bool selected, bool primary)
        {
            if (selected) UiPaint.FillTactileButton(g, bounds, S(10), primary ? pal.PrimaryFill : pal.SurfaceWell,
                Color.Transparent, primary, false, false);
            using (SolidBrush brush = new SolidBrush(primary ? pal.PrimaryText : selected ? pal.Text : pal.SubText))
            using (StringFormat alignment = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(text, UiFonts.ActionText(dpi), brush, bounds, alignment);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            using (GraphicsPath border = UiPaint.MakeRoundRect(new Rectangle(0, 0, Width - 1, Height - 1), S(17)))
            using (Pen pen = new Pen(pal.Hairline)) g.DrawPath(pen, border);
            for (int i = 0; i < labels.Length; i++) Label(g, labels[i], Tab(i), i == mode, false);
            Label(g, "×", CloseArea, false, false);
            using (SolidBrush ink = new SolidBrush(pal.Text))
            using (SolidBrush note = new SolidBrush(error.Length > 0 ? pal.Danger : pal.SubText))
            using (StringFormat align = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit })
            {
                g.DrawString(shown.Length == 0 ? I18n.T("正在听你说…", "Listening…") : shown, UiFonts.ActionText(dpi), ink, Inline, align);
                string tip = Ready ? I18n.T("只填入，不发送", "Pastes only") : Direct ? I18n.T("说完自动填入 · 点此先核对", "Auto-paste · Click to review") : I18n.T("说完先核对 · 点此改为直接填", "Review first · Click for auto-paste");
                g.DrawString(error.Length > 0 ? error : tip, UiFonts.Caption(dpi), note,
                    new Rectangle(S(17), Primary.Top, (Ready ? Other.Left : Primary.Left) - S(20), Primary.Height), align);
            }
            if (Ready)
            {
                Label(g, I18n.T("交给助手", "Ask AI"), Other, false, false);
                Label(g, I18n.T("复制", "Copy"), CopyArea, true, false);
            }
            Label(g, Ready ? I18n.T("填入原处", "Paste back") : I18n.T("说完了", "Done"), Primary, true, true);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.Clicks > 1) return;
            if (CloseArea.Contains(e.Location)) { Close(); return; }
            for (int i = 0; i < labels.Length; i++) if (Tab(i).Contains(e.Location)) { Mode = i; return; }
            if (Primary.Contains(e.Location))
            {
                if (Ready) Insert();
                else if (StopInput != null) StopInput();
                return;
            }
            if (Ready && CopyArea.Contains(e.Location))
            {
                if (clipboard.PutOnSystemClipboard(new ClipItem { Text = shown })) Close();
                else { error = I18n.T("复制失败，请重试", "Could not copy. Try again."); Invalidate(); }
                return;
            }
            if (Ready && Other.Contains(e.Location))
            {
                if (ToAssistant != null) { Close(); ToAssistant(shown); }
                return;
            }
            if (!Ready && e.Y >= Primary.Top) { Direct = !Direct; Invalidate(); return; }
            grip = e.Location;
            moving = Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (moving && Capture)
            {
                Point point = PointToScreen(e.Location);
                Rectangle b = Screen.FromPoint(point).WorkingArea;
                Location = new Point(Math.Max(b.Left, Math.Min(b.Right - Width, point.X - grip.X)),
                    Math.Max(b.Top, Math.Min(b.Bottom - Height, point.Y - grip.Y)));
            }
            Cursor = Inline.Contains(e.Location) ? Cursors.SizeAll : Cursors.Hand;
        }
        protected override void OnMouseUp(MouseEventArgs e) { moving = Capture = false; }
    }
}
