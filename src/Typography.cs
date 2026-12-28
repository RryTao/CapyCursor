using System;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class UiFonts
    {
        // 从已安装的字体中按实际可用的字形选择。只在首次使用时探测，不加载外部字库。
        internal const TextRenderingHint Rendering = TextRenderingHint.AntiAliasGridFit;
        public static string DefaultFamily { get { return I18n.English ? LatinFamily : ChineseFamily; } }
        static readonly string ChineseFamily = Choose("Noto Sans SC", "Source Han Sans CN Normal", "思源黑体", "Microsoft YaHei UI", "Microsoft YaHei", "DengXian");
        static readonly string MediumFamily = ChineseFamily == "Noto Sans SC" && Available("Noto Sans SC Medium") ? "Noto Sans SC Medium" : null;
        static readonly string LatinFamily = Choose("Segoe UI Variable Text", "Segoe UI");
        static readonly string LatinMedium = Available("Segoe UI Semibold") ? "Segoe UI Semibold" : null;

        static bool Available(string name)
        {
            try
            {
                using (FontFamily family = new FontFamily(name))
                    return family.IsStyleAvailable(FontStyle.Regular);
            }
            catch (ArgumentException) { return false; }
        }

        static string Choose(params string[] choices)
        {
            foreach (string choice in choices) if (Available(choice)) return choice;
            return SystemFonts.MessageBoxFont.Name;
        }

        // 标题、操作、辅助说明分别设置字重，避免把小字号全部模拟加粗。
        internal static Font Medium(float pixels)
        {
            string family = I18n.English ? LatinMedium : MediumFamily;
            return family != null ? GetPx(family, pixels) : GetPx(pixels, FontStyle.Bold);
        }

        // 正文、行标题和说明采用独立的字号，随当前窗口缩放，不改动原文。
        internal static Font Reading(float scale) { return GetPx(17f * scale); }
        internal static Font RowTitle(float scale) { return Medium(15f * scale); }
        internal static Font Note(float scale) { return GetPx(13.5f * scale); }
        internal static Font Heading(float scale) { return Medium(18f * scale); }
        internal static Font ControlText(float scale) { return GetPx(14f * scale); }
        internal static Font ActionText(float scale) { return Medium(14f * scale); }
        internal static Font Caption(float scale) { return GetPx(12.5f * scale); }
        internal static Font Keycap(float pixels) { return GetPx(LatinFamily, pixels); }

        // 原生编辑框按整数像素排版，混合缩放下真实行距可能与 Font.Height 相差 1 像素。
        internal static int LineHeight(TextBox box)
        {
            int line = Math.Max(1, box.PreferredHeight);
            if (box.IsHandleCreated && box.TextLength > 1)
            {
                int second = box.GetFirstCharIndexFromLine(1);
                if (second > 0 && second < box.TextLength)
                {
                    int actual = box.GetPositionFromCharIndex(second).Y - box.GetPositionFromCharIndex(0).Y;
                    if (actual > 0 && Math.Abs(actual - line) <= 3) line = actual;
                }
            }
            return line;
        }

        internal static int WholeRows(TextBox box, int available)
        {
            int line = LineHeight(box);
            return available < line ? available : available / line * line;
        }
    }

    internal sealed class UiLabel : Label
    {
        public UiLabel() { UseMnemonic = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.TextRenderingHint = UiFonts.Rendering;
            base.OnPaint(e);
        }
    }

    // Windows 编辑框不走 GDI+。保留原生输入法、选区、撤销和滚动，只为当前控件应用灰度抗锯齿。
    internal class UiTextBox : TextBox
    {
        const int WmSetFont = 0x0030;
        const byte AntialiasedQuality = 4;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct LogFont
        {
            public int Height, Width, Escapement, Orientation, Weight;
            public byte Italic, Underline, Strikeout, CharacterSet, OutPrecision, ClipPrecision, Quality, PitchAndFamily;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string FaceName;
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetObjectW(IntPtr font, int bytes, out LogFont info);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern IntPtr CreateFontIndirectW(ref LogFont info);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll")]
        static extern bool ShowScrollBar(IntPtr window, int bar, bool show);

        IntPtr localFont;
        bool? editingScrollBar;

        internal void SyncEditorScrollBar(bool vertical)
        {
            // 更改 WinForms 的 ScrollBars 属性会重建编辑框，丢掉本轮撤销记录和输入法选区。
            // 只在加载新内容时设置控件样式，实际编辑期间直接切换原生滚动条。
            ScrollBars style = vertical ? ScrollBars.Vertical : ScrollBars.None;
            if (IsHandleCreated && (Modified || CanUndo || (editingScrollBar.HasValue && ScrollBars == style)))
            {
                if ((editingScrollBar ?? (ScrollBars == ScrollBars.Vertical)) != vertical)
                {
                    const int SbVert = 1;
                    if (ShowScrollBar(Handle, SbVert, vertical)) editingScrollBar = vertical;
                }
                return;
            }
            if (ScrollBars == style) return;
            int start = SelectionStart, length = SelectionLength;
            bool focused = Focused;
            ScrollBars = style;
            Select(start, length);
            if (focused && !Focused) Focus();
        }


        protected override void WndProc(ref Message m)
        {
            if (m.Msg != WmSetFont) { base.WndProc(ref m); return; }
            IntPtr previous = localFont;
            LogFont info;
            if (m.WParam != IntPtr.Zero && GetObjectW(m.WParam, Marshal.SizeOf(typeof(LogFont)), out info) != 0)
            {
                info.Quality = AntialiasedQuality;
                IntPtr replacement = CreateFontIndirectW(ref info);
                if (replacement != IntPtr.Zero) m.WParam = localFont = replacement;
            }
            if (m.WParam != localFont) localFont = IntPtr.Zero;
            base.WndProc(ref m);
            if (previous != IntPtr.Zero && previous != localFont) DeleteObject(previous);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            editingScrollBar = null;
            base.OnHandleDestroyed(e);
            if (localFont != IntPtr.Zero) { DeleteObject(localFont); localFont = IntPtr.Zero; }
        }
    }
}
