using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class StudioWindow
    {
        // 下标跟随页面编号。视觉次序由 NavVisualOrder 统一确定。
        static readonly string[] TabNames = { "助手对话", "萌宠市场", "桌宠装扮", "偏好设置", "好友互联" };
        static readonly string[] TabShortNames = { "对话", "市场", "装扮", "设置", "好友" };
        static readonly string[] TabEnglish = { "Chat", "Store", "Style", "Prefs", "Team" };
        static readonly Color[] Papers = {
            Color.FromArgb(165, 216, 201), Color.FromArgb(171, 201, 247), Color.FromArgb(252, 178, 151),
            Color.FromArgb(204, 188, 239), Color.FromArgb(250, 210, 146)
        };
        static readonly Color[] Inks = {
            Color.FromArgb(26, 92, 80), Color.FromArgb(45, 83, 145), Color.FromArgb(147, 63, 41),
            Color.FromArgb(90, 66, 141), Color.FromArgb(131, 78, 22)
        };
        Color PageInk { get { return Inks[activeTab]; } }
        Color PagePaper { get { return Papers[activeTab]; } }

        Rectangle drawerFace, drawerBounds, sectionBounds;
        int rosterRowH;
        readonly float[] lift = new float[5];
        readonly float[] liftFrom = new float[5];
        long liftStartMs;
        bool drawerMoving;

        void LayoutRail()
        {
            bool compact = winH < S(690);
            int w = rSidebar.Width;
            int faceH = S(compact ? 26 : 30);
            int drawerH = faceH + S(68);
            int toolsH = S(compact ? 52 : 60);
            int bottom = winH - S(56);
            int drawerTop = bottom - drawerH;
            int toolsTop = drawerTop - S(12) - toolsH;
            sectionBounds = Rectangle.FromLTRB(0, S(compact ? 64 : 76), w, toolsTop - S(12));
            drawerFace = new Rectangle(S(16), drawerTop + drawerH - faceH, w - S(32), faceH);
            drawerBounds = new Rectangle(S(6), drawerTop - S(12), w - S(12), drawerH + S(26));
            SettleDrawer();

            int gap = S(4), area = w - S(24);
            for (int i = 0; i < rCommonActions.Length; i++)
                rCommonActions[i] = new Rectangle(S(12) + area * i / 3 + gap / 2, toolsTop,
                    area * (i + 1) / 3 - area * i / 3 - gap, toolsH);
            int y = winH - S(29);
            for (int i = 0; i < 3; i++)
                rMoodSwatches[i] = new Rectangle(S(22 + 32 * i), y - S(10), S(20), S(20));
            rPauseBtn = new Rectangle(w - S(128), y - S(16), S(56), S(32));
            rQuitBtn = new Rectangle(w - S(68), y - S(16), S(52), S(32));
        }

        void SettleDrawer()
        {
            drawerMoving = false;
            for (int i = 0; i < lift.Length; i++)
                lift[i] = NavVisualOrder[i] == activeTab ? 1f : 0f;
            PositionBookmarks();
        }

        void PositionBookmarks()
        {
            int side = S(8), gap = S(3);
            int total = drawerFace.Width - 2 * side + gap;
            for (int i = 0; i < rNavItems.Length; i++)
            {
                int x = drawerFace.Left + side + i * total / 5;
                int width = (i + 1) * total / 5 - i * total / 5 - gap;
                int height = S(39) + (int)Math.Round(S(29) * lift[i]);
                rNavItems[i] = new Rectangle(x, drawerFace.Top - height, width, height);
            }
        }

        // 先切换内容，再从刚才屏幕上的位置过渡。快速连点不排队，也不阻塞输入。
        void ChooseBookmark(int slot)
        {
            if (NavVisualOrder[slot] == activeTab) return;
            Array.Copy(lift, liftFrom, lift.Length);
            SelectTab(NavVisualOrder[slot]);
            if (!Visible || WindowState == FormWindowState.Minimized ||
                !SystemInformation.IsMenuAnimationEnabled || SystemInformation.HighContrast) return;
            liftStartMs = clock.ElapsedMilliseconds;
            drawerMoving = true;
            StepDrawer(liftStartMs);
            WakeAnimTimer();
        }

        void StepDrawer(long nowMs)
        {
            float t = Math.Min(1f, Math.Max(0f, (nowMs - liftStartMs) / 210f));
            if (t >= 1f) SettleDrawer();
            else
            {
                float ease = t * t * (3f - 2f * t);
                for (int i = 0; i < lift.Length; i++)
                {
                    float target = NavVisualOrder[i] == activeTab ? 1f : 0f;
                    lift[i] = liftFrom[i] + (target - liftFrom[i]) * ease;
                }
                PositionBookmarks();
            }
            Invalidate(drawerBounds);
        }

        static void FillRound(Graphics g, RectangleF rect, float radius, Color fill)
        {
            using (GraphicsPath p = UiPaint.MakeRoundRect(rect, radius))
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
        }

        void DrawPaper(Graphics g, Rectangle rect, int radius, Color top, Color bottom, Color rim)
        {
            using (GraphicsPath p = UiPaint.MakeRoundRect(rect, radius))
            using (LinearGradientBrush b = new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical))
            using (Pen edge = new Pen(rim, Math.Max(1f, uiScale * 0.8f)))
            {
                b.WrapMode = WrapMode.TileFlipXY;
                g.FillPath(b, p);
                g.DrawPath(edge, p);
            }
        }

        Rectangle UnreadBadge(int count)
        {
            if (count <= 0) return Rectangle.Empty;
            Rectangle tag = rNavItems[Array.IndexOf(NavVisualOrder, 4)];
            int width = S(count > 9 ? 23 : 18);
            return new Rectangle(tag.Right + S(2) - width, tag.Top - S(7), width, S(18));
        }

        int BookmarkAt(Point point)
        {
            if (!drawerBounds.Contains(point)) return -1;
            for (int i = 0; i < rNavItems.Length; i++)
                if (rNavItems[i].Contains(point)) return i;
            return UnreadBadge(ComputeA2AUnreadCount()).Contains(point) ? Array.IndexOf(NavVisualOrder, 4) : -1;
        }

        void DrawPageMark(Graphics g, int x)
        {
            Rectangle tag = new Rectangle(x, S(20), S(46), S(50));
            DrawPaper(g, tag, S(11), UiPaint.Blend(PagePaper, pal.Surface, 0.3f),
                PagePaper, Color.FromArgb(46, PageInk));
            FillRound(g, new Rectangle(x + S(15), tag.Top + S(6), S(16), S(2)), S(1), Color.FromArgb(80, PageInk));
            DrawNavIcon4(g, activeTab, x + S(12), tag.Top + S(16), S(22), PageInk);
        }

        void DrawDrawer(Graphics g, int lang)
        {
            int unread = ComputeA2AUnreadCount();
            int hot = -20 - hoveredId;
            Rectangle well = new Rectangle(drawerFace.Left + S(2), drawerFace.Top - S(28),
                drawerFace.Width - S(4), S(43));
            DrawPaper(g, well, S(11), Color.FromArgb(167, 162, 151), Color.FromArgb(84, 79, 70), Color.FromArgb(40, pal.ShadowInk));
            for (int slot = 0; slot < rNavItems.Length; slot++)
            {
                int tab = NavVisualOrder[slot];
                Rectangle card = rNavItems[slot];
                int cx = card.Left + card.Width / 2;
                Rectangle full = new Rectangle(card.Left, card.Top, card.Width, S(78));
                GraphicsState state = g.Save();
                g.SetClip(new Rectangle(0, drawerBounds.Top, rSidebar.Width, drawerFace.Top - drawerBounds.Top + S(2)), CombineMode.Intersect);
                Color paper = Papers[tab];
                Color ink = UiPaint.Blend(pal.Text, Inks[tab], 0.46f);
                FillRound(g, new Rectangle(full.X + S(1), full.Y + S(2), full.Width + S(1), full.Height),
                    S(8), Color.FromArgb(32, pal.ShadowInk));
                DrawPaper(g, full, S(8), UiPaint.Blend(paper, Color.White, hot == slot ? 0.38f : 0.2f),
                    UiPaint.Shift(paper, -10), Color.FromArgb(hot == slot ? 150 : 40, Inks[tab]));
                FillRound(g, new RectangleF(cx - S(8), card.Top + S(5), S(16), S(2)), S(1), Color.FromArgb(77, Inks[tab]));
                DrawNavIcon4(g, tab, cx - S(10), card.Top + S(13), S(20), ink);
                if (lift[slot] > 0)
                {
                    Font label = lang == 1 ? fMicro : UiFonts.ActionText(uiScale);
                    using (SolidBrush b = new SolidBrush(ink))
                        g.DrawString(lang == 1 ? TabEnglish[tab] : TabShortNames[tab], label, b,
                            new Rectangle(cx - S(28), card.Top + S(36), S(56), S(22)), sfCenter);
                }
                g.Restore(state);
            }
            if (unread > 0)
            {
                Rectangle pill = UnreadBadge(unread);
                FillRound(g, Rectangle.Inflate(pill, S(1), S(1)), S(10), pal.SidebarBg);
                FillRound(g, pill, S(9), Color.FromArgb(191, 63, 47));
                using (SolidBrush b = new SolidBrush(Color.White))
                    g.DrawString(Math.Min(unread, 99).ToString(), fMicro, b, pill, sfCenter);
            }

            for (int i = 1; i <= 5; i++)
            {
                Rectangle shadow = Rectangle.Inflate(drawerFace, S(i), 0);
                shadow.Offset(0, S(i + 2));
                FillRound(g, shadow, S(9 + i), Color.FromArgb(11 - i * 2, pal.ShadowInk));
            }
            DrawPaper(g, drawerFace, S(8), Color.White, UiPaint.Blend(pal.Surface, pal.SidebarBg, 0.49f), Color.FromArgb(100, pal.Hairline));
            int mid = drawerFace.Top + drawerFace.Height / 2;
            if (hot >= 0 && hot < NavVisualOrder.Length)
            {
                int tab = NavVisualOrder[hot];
                string label = lang == 1 ? TabEnglish[tab] : TabNames[tab];
                using (SolidBrush b = new SolidBrush(Inks[tab]))
                    g.DrawString(label + "    Alt+" + (hot + 1), fSmall, b, drawerFace, sfCenter);
            }
            else if (hoveredId == -60 || hoveredId == -61)
            {
                int key = hoveredId == -60 ? HotkeySet.IdAskAi : HotkeySet.IdClipboard;
                string hint = settings.Hotkeys.Hint(key);
                string state = hint.Length == 0 ? I18n.T("快捷键已停用", "Shortcut off") : hotkeyOk[key] ? hint : hint + I18n.T(" 已被占用", " is in use");
                using (SolidBrush b = new SolidBrush(hint.Length > 0 && !hotkeyOk[key] ? pal.Danger : pal.SubText))
                    g.DrawString(state, fSmall, b, drawerFace, sfCenter);
            }
            else if (hoveredId <= -30 && hoveredId >= -32)
            {
                using (SolidBrush b = new SolidBrush(pal.SubText))
                    g.DrawString(WarmPalette.MoodNames(lang)[-30 - hoveredId], fSmall, b, drawerFace, sfCenter);
            }
            else
            {
                FillRound(g, new RectangleF(drawerFace.Left + (drawerFace.Width - S(32)) / 2, mid - S(1),
                    S(32), Math.Max(2f, uiScale * 2.6f)), S(2), Color.FromArgb(162, pal.SubText));
            }
        }

        static string[][] Groups { get { return I18n.English ? GroupsEn : GroupsZh; } }
        static readonly string[][] GroupsZh = {
            new string[0],
            new[] { "全部", "办公效率", "内容创作", "财务数据", "研发巡检" },
            new[] { "选造型", "动作秀", "造宠与指针" },
            new[] { "大模型", "语音", "日常与陪伴", "快捷键" },
            new[] { "好友团队", "协作板", "名片委托", "定时与网页" }
        };
        static readonly string[][] GroupsEn = {
            new string[0],
            new[] { "All", "Productivity", "Writing", "Finance", "Development" },
            new[] { "Appearance", "Actions", "Create & cursor" },
            new[] { "Models", "Voice", "Daily tools", "Shortcuts" },
            new[] { "Members", "Activity", "Delegation", "Tasks & web" }
        };
        static string[][] Details { get { return I18n.English ? DetailsEn : DetailsZh; } }
        static readonly string[][] DetailsZh = {
            new string[0],
            new[] { "浏览所有精选助手", "文档、报表与日程", "文案与选题", "对账与数据整理", "代码与运行状态" },
            new[] { "更换当前助手的外形", "预览动作与表情", "捏桌宠，换指针" },
            new[] { "连接服务，管理密钥", "朗读与听写", "提醒、待办与桌面行为", "修改或停用组合键" },
            new[] { "成员与入队邀请", "任务与协作进度", "分配任务与确认请求", "定时任务与网页授权" }
        };
        static readonly string[][] DetailsEn = {
            new string[0],
            new[] { "Explore all assistants", "Docs and schedules", "Drafts and ideas", "Review the numbers", "Code and health checks" },
            new[] { "Choose a new look", "Preview animations", "Make a pet or cursor" },
            new[] { "Providers and API keys", "Dictation and playback", "Reminders, to-dos and pets", "Change or disable hotkeys" },
            new[] { "People and invitations", "Shared progress", "Review requests", "Tasks and web access" }
        };
        static readonly string[] PreferenceLabels = { "Models", "Voice", "Agenda & pet", "Hotkeys" };
        static readonly string[] PreferenceDetails = { "Providers and keys", "Read aloud and dictate", "Reminders and desktop", "Change shortcuts" };
        static string[] GroupTitles { get { return I18n.English ? GroupTitlesEn : GroupTitlesZh; } }
        static readonly string[] GroupTitlesZh = { "我的助手", "官方助手分类", "装扮选项", "设置分类", "团队协作" };
        static readonly string[] GroupTitlesEn = { "My assistants", "Categories", "Customize", "Settings", "Teamwork" };
        static readonly ActionSymbol[][] GroupIcons = {
            new ActionSymbol[0],
            new[] { ActionSymbol.Chat, ActionSymbol.Document, ActionSymbol.Pen, ActionSymbol.Clipboard, ActionSymbol.Check },
            new[] { ActionSymbol.Pen, ActionSymbol.Timer, ActionSymbol.Send },
            new[] { ActionSymbol.Chat, ActionSymbol.Mic, ActionSymbol.Calendar, ActionSymbol.Keyboard },
            new[] { ActionSymbol.People, ActionSymbol.Clipboard, ActionSymbol.Document, ActionSymbol.Timer }
        };

        Rectangle LayoutSections(Rectangle[] buttons)
        {
            int top = sectionBounds.Top + S(50);
            int step = Math.Min(S(78), (sectionBounds.Bottom - top) / buttons.Length);
            int gap = step >= S(56) ? S(7) : S(3);
            for (int i = 0; i < buttons.Length; i++)
                buttons[i] = new Rectangle(S(14), top + i * step, rSidebar.Width - S(28), step - gap);
            return Rectangle.Union(buttons[0], buttons[buttons.Length - 1]);
        }

        void DrawSections(Graphics g)
        {
            if (activeTab == 0) return;
            Rectangle[] rows = activeTab == 1 ? rMarketCatBtns : activeTab == 2 ? rDressSubBtns
                : activeTab == 3 ? rPrefsJumpBtns : rA2AJumpBtns;
            int selected = activeTab == 1 ? marketCategoryFilter : activeTab == 2 ? dressSubView :
                activeTab == 3 ? GetActivePrefsJumpIndex() : GetActiveA2AJumpIndex();
            bool english = activeTab == 3 && settings.Language == 1;
            string[] titles = english ? PreferenceLabels : Groups[activeTab];
            string[] hints = english ? PreferenceDetails : Details[activeTab];
            int startId = activeTab == 1 ? 2050 : activeTab == 2 ? 3000 : activeTab == 3 ? 4000 : 4110;
            using (SolidBrush text = new SolidBrush(pal.SubText))
                g.DrawString(english ? "Sections" : GroupTitles[activeTab], fNav, text, new Rectangle(S(23), sectionBounds.Top, rSidebar.Width - S(40), S(44)), sfLeft);
            for (int i = 0; i < rows.Length; i++)
            {
                bool current = selected == i;
                bool hover = hoveredId == startId + i;
                Rectangle row = rows[i];
                if (current || hover)
                {
                    Color shade = current ? UiPaint.Blend(pal.Surface, PagePaper, hover ? 0.52f : 0.36f) : Color.FromArgb(172, pal.Surface);
                    FillRound(g, row, S(13), shade);
                }
                int cx = row.Left + S(26), cy = row.Top + row.Height / 2;
                bool detail = row.Height >= S(54);
                int left = row.Left + S(52), width = row.Right - left - S(18);
                Color ink = current || hover ? PageInk : pal.Text;
                if (detail)
                    FillRound(g, new Rectangle(cx - S(17), cy - S(17), S(34), S(34)),
                        S(10), current ? UiPaint.Blend(PagePaper, pal.Surface, 0.18f) : Color.FromArgb(155, pal.Surface));
                ActionIcons.Draw(g, GroupIcons[activeTab][i], new Rectangle(cx - S(10), cy - S(10), S(20), S(20)),
                    current || hover ? PageInk : pal.SubText);
                using (SolidBrush b = new SolidBrush(ink))
                    g.DrawString(titles[i], current ? fCardTitle : fNav, b, new Rectangle(left, cy - S(detail ? 23 : 12), width, S(24)), sfLeft);
                if (detail)
                    using (SolidBrush b = new SolidBrush(pal.SubText))
                        g.DrawString(hints[i], fMicro, b, new Rectangle(left, cy + S(2), width, S(21)), sfLeft);
                if (current) FillRound(g, new Rectangle(row.Right - S(16), cy - S(9), S(3), S(18)), S(2), PageInk);
            }
        }
    }
}
