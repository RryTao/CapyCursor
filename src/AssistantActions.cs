using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CapyCursor
{
    internal enum ActionSymbol { Chat, Clipboard, Calendar, Check, Document, Timer, Pen, Mic, Send, People, Keyboard }

    internal static class ActionIcons
    {
        public static void Draw(Graphics g, ActionSymbol symbol, Rectangle bounds, Color ink)
        {
            GraphicsState state = g.Save();
            g.TranslateTransform(bounds.Left, bounds.Top);
            g.ScaleTransform(bounds.Width / 24f, bounds.Height / 24f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(ink, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (symbol == ActionSymbol.Chat)
                {
                    g.DrawLines(pen, new Point[] { new Point(4,4), new Point(20,4), new Point(21,5), new Point(21,16),
                        new Point(20,17),new Point(11,17),new Point(6,21),new Point(6,17),new Point(4,17),new Point(3,16),new Point(3,5),new Point(4,4) });
                    g.DrawLine(pen, 8, 9, 16, 9);
                    g.DrawLine(pen, 8, 13, 12, 13);
                }
                else if (symbol == ActionSymbol.Clipboard || symbol == ActionSymbol.Calendar)
                {
                    using (GraphicsPath p = UiPaint.MakeRoundRect(new Rectangle(4, 5, 16, 16), 3)) g.DrawPath(pen, p);
                    if (symbol == ActionSymbol.Clipboard)
                    {
                        using (GraphicsPath p = UiPaint.MakeRoundRect(new Rectangle(9, 2, 6, 5), 1)) g.DrawPath(pen, p);
                        g.DrawLine(pen, 8, 12, 16, 12);
                        g.DrawLine(pen, 8, 16, 13, 16);
                    }
                    else
                    {
                        g.DrawLine(pen, 4, 10, 20, 10);
                        g.DrawLine(pen, 8, 3, 8, 7);
                        g.DrawLine(pen, 16, 3, 16, 7);
                        g.DrawLines(pen, new Point[] { new Point(9,15), new Point(11,17), new Point(15,13) });
                    }
                }
                else if (symbol == ActionSymbol.Document)
                {
                    g.DrawLines(pen, new Point[] { new Point(5,3), new Point(14,3), new Point(19,8), new Point(19,21),
                        new Point(5,21),new Point(5,3) });
                    g.DrawLine(pen, 14, 3, 14, 8);
                    g.DrawLine(pen, 14, 8, 19, 8);
                    g.DrawLine(pen, 9, 12, 15, 12);
                    g.DrawLine(pen, 9, 16, 13, 16);
                }
                else if (symbol == ActionSymbol.Check)
                {
                    using (GraphicsPath p = UiPaint.MakeRoundRect(new Rectangle(3, 3, 18, 18), 5)) g.DrawPath(pen, p);
                    g.DrawLines(pen, new Point[] { new Point(8,12), new Point(11,15), new Point(16,9) });
                }
                else if (symbol == ActionSymbol.Timer)
                {
                    g.DrawEllipse(pen, 3, 3, 18, 18);
                    g.DrawLines(pen, new Point[] { new Point(12,7), new Point(12,12), new Point(15,14) });
                }
                else if (symbol == ActionSymbol.Keyboard)
                {
                    using (GraphicsPath box = UiPaint.MakeRoundRect(new Rectangle(2, 5, 20, 14), 3)) g.DrawPath(pen, box);
                    for (int x = 6; x <= 18; x += 4)
                    {
                        g.DrawLine(pen, x, 9, x + 0.3f, 9);
                        g.DrawLine(pen, x, 12, x + 0.3f, 12);
                    }
                    g.DrawLine(pen, 9, 15, 15, 15);
                }
                else if (symbol == ActionSymbol.People)
                {
                    g.DrawEllipse(pen, 5, 4, 7, 7);
                    g.DrawArc(pen, 2, 14, 13, 10, 182, 176);
                    g.DrawArc(pen, 12, 4, 7, 7, -64, 128);
                    g.DrawArc(pen, 11, 14, 11, 10, 282, 76);
                }
                else if (symbol == ActionSymbol.Mic)
                {
                    using (GraphicsPath p = UiPaint.MakeRoundRect(new Rectangle(9, 2, 6, 12), 3)) g.DrawPath(pen, p);
                    g.DrawArc(pen, 5, 3, 14, 15, 0, 180);
                    g.DrawLine(pen, 12, 18, 12, 22);
                }
                else if (symbol == ActionSymbol.Send)
                {
                    g.DrawLine(pen, 12, 20, 12, 4);
                    g.DrawLines(pen, new Point[] { new Point(5,11), new Point(12,4), new Point(19,11) });
                }
                else if (symbol == ActionSymbol.Pen)
                {
                    g.DrawPolygon(pen, new Point[] { new Point(4,20), new Point(5,15), new Point(17,3), new Point(21,7), new Point(9,19) });
                    g.DrawLine(pen, 14, 6, 18, 10);
                }
            }
            g.Restore(state);
        }
    }

    internal sealed partial class StudioWindow
    {
        static string[] CommonActions { get { return I18n.English ? CommonActionsEn : CommonActionsZh; } }
        static readonly string[] CommonActionsZh = { "快捷提问", "剪贴板", "提醒待办" };
        static readonly string[] CommonActionsEn = { "Quick ask", "Clipboard", "Agenda" };
        static string[] StarterTitles { get { return I18n.English ? StarterTitlesEn : StarterTitlesZh; } }
        static readonly string[] StarterTitlesZh = { "记一条待办", "总结一份文件", "15 分钟后提醒我喝水" };
        static readonly string[] StarterTitlesEn = { "Add a to-do", "Summarize a file", "Water break" };
        static string[] StarterHints { get { return I18n.English ? StarterHintsEn : StarterHintsZh; } }
        static readonly string[] StarterHintsZh = { "本机", "选择文件", "本机" };
        static readonly string[] StarterHintsEn = { "Local", "Pick a file", "Local" };
        static readonly ActionSymbol[] StarterSymbols = { ActionSymbol.Check, ActionSymbol.Document, ActionSymbol.Timer };

        void DrawCommonActions(Graphics g)
        {
            UiPaint.DrawInsetDivider(g, S(19), rSidebar.Width - S(19), rCommonActions[0].Top - S(6), pal.Hairline);
            for (int i = 0; i < rCommonActions.Length; i++)
            {
                Rectangle r = rCommonActions[i];
                bool hover = hoveredId == -60 - i;
                string label = CommonActions[i];
                if (hover) FillRound(g, r, S(10), pal.Surface);
                int cy = r.Top + r.Height / 2;
                Color ink = hover ? PageInk : pal.SubText;
                ActionIcons.Draw(g, (ActionSymbol)i, new Rectangle(r.Left + (r.Width - S(20)) / 2, cy - S(21), S(20), S(20)), ink);
                using (SolidBrush b = new SolidBrush(ink))
                    g.DrawString(label, fSmall, b, new Rectangle(r.Left, cy + S(1), r.Width, S(22)), sfCenter);
            }
        }

        bool WideStarters
        {
            get { return rChatStreamViewport.Width >= S(688) && rChatStreamViewport.Height >= S(230); }
        }

        static string[] CardHints { get { return I18n.English ? CardHintsEn : CardHintsZh; } }
        static readonly string[] CardHintsZh = { "输入内容，保存到本机", "选好文件后可补充要求", "在本机设置提醒" };
        static readonly string[] CardHintsEn = { "Save a task on this PC", "Choose a file to start", "Remind me in 15 minutes" };
        static readonly int[] CardColors = { 0, 1, 4 };

        void DrawStarterCard(Graphics g, int index, bool compact)
        {
            Rectangle r = rChatStarterBtns[index];
            bool hover = hoveredId == 1040 + index;
            int tone = CardColors[index];
            Color ink = Inks[tone];
            Color paper = Papers[tone];
            int left = r.Left + S(15);
            UiPaint.FillSoftSurface(g, r, S(15), UiPaint.Blend(pal.Surface, paper, hover ? 0.23f : 0.06f),
                hover ? UiPaint.Blend(pal.Hairline, ink, 0.52f) : pal.Hairline, ink, false, false);
            int top = r.Top + S(compact ? 9 : 12);
            FillRound(g, new Rectangle(left, top, S(30), S(30)), S(9), UiPaint.Blend(paper, pal.Surface, 0.32f));
            ActionIcons.Draw(g, StarterSymbols[index], new Rectangle(left + S(5), top + S(5), S(20), S(20)), ink);
            UiPaint.DrawVectorChevronRight(g, r.Right - S(19), top + S(15), S(8), hover ? ink : pal.Muted, 1.45f * uiScale);
            using (SolidBrush b = new SolidBrush(hover ? ink : pal.Text))
                g.DrawString(StarterTitles[index], fNav, b,
                    new Rectangle(left, r.Bottom - S(compact ? 48 : 55), r.Width - S(22), S(24)), sfLeft);
            using (SolidBrush b = new SolidBrush(pal.SubText))
                g.DrawString(CardHints[index], fMicro, b,
                    new Rectangle(left, r.Bottom - S(compact ? 26 : 30), r.Width - S(22), S(20)), sfLeft);
        }

        void PaintChatEmptyState(Graphics g, LeaderBotView lb, PetSpec leaderSpec)
        {
            Rectangle viewport = rChatStreamViewport;
            int cx = viewport.Left + viewport.Width / 2;
            int top = rChatStarterBtns[0].Top;
            bool compact = viewport.Height < S(325);
            int size = compact ? S(54) : S(WideStarters ? 86 : 76);
            int y = top - (compact ? S(55) : S(WideStarters ? 95 : 76)) - size;
            if (chatLoading) y = viewport.Top + (viewport.Height - size - S(52)) / 2;
            DrawPetAvatar(g, leaderSpec, cx - size / 2, y, size);
            string title = chatLoading ? I18n.T("正在读取对话…", "Loading chat…") : I18n.T("今天想做点什么？", "How can I help?");
            if (lb == null && !chatLoading) title = I18n.T("先从一件小事开始", "Try a quick task");
            using (SolidBrush b = new SolidBrush(pal.Text))
                g.DrawString(title, fPageTitle, b, new Rectangle(viewport.Left, y + size + S(7), viewport.Width, S(31)), sfCenter);
            if (chatLoading) return;
            if (!compact)
            {
                using (SolidBrush b = new SolidBrush(pal.SubText))
                    g.DrawString(I18n.T("直接输入问题，或从下面开始", "Ask a question or choose a shortcut"), fSmall, b,
                        new Rectangle(viewport.Left, top - S(WideStarters ? 50 : 36), viewport.Width, S(23)), sfCenter);
            }
            for (int i = 0; i < 3; i++)
            {
                if (WideStarters) { DrawStarterCard(g, i, compact); continue; }
                Rectangle r = rChatStarterBtns[i];
                bool hover = hoveredId == 1040 + i;
                Color ink = i == 0 ? pal.Success : (i == 1 ? Color.FromArgb(65, 94, 147) : pal.Accent);
                using (GraphicsPath p = UiPaint.MakeRoundRect(r, S(11)))
                using (SolidBrush b = new SolidBrush(hover ? UiPaint.Blend(pal.Surface, ink, 0.06f) : pal.Surface))
                using (Pen pen = new Pen(hover ? ink : pal.Hairline))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                }
                int cy = r.Top + r.Height / 2;
                ActionIcons.Draw(g, StarterSymbols[i], new Rectangle(r.Left + S(14), cy - S(10), S(20), S(20)), ink);
                using (SolidBrush b = new SolidBrush(hover ? ink : pal.Text))
                    g.DrawString(StarterTitles[i], fBody, b, new Rectangle(r.Left + S(44), r.Top, r.Width - S(139), r.Height), sfLeft);
                using (SolidBrush b = new SolidBrush(pal.Muted))
                    g.DrawString(StarterHints[i], fMicro, b, new Rectangle(r.Right - S(96), r.Top, S(72), r.Height), sfCenter);
                UiPaint.DrawVectorChevronRight(g, r.Right - S(16), cy, S(7), hover ? ink : pal.Muted, 1.4f * uiScale);
            }
        }
    }
}
