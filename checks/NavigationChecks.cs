using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static void CheckDrawerNavigation()
        {
            using (var rem = new ReminderEngine())
            using (var audio = new AudioEngine(true))
            using (var ico = DesktopPet.CreateCapybaraIcon())
            using (var sw = new StudioWindow(new UserSettings(), new PetLibrary(), audio, rem, ico))
            {
                int[] pages = { 0, 4, 1, 2, 3 };
                for (int selected = 0; selected < pages.Length; selected++)
                {
                    // 用实际窗口的绘制和鼠标命中逻辑，避免检查一份独立的模拟布局。
                    float scale = selected % 2 == 0 ? 1f : 1.5f;
                    using (Bitmap bmp = new Bitmap((int)(980 * scale), (int)(640 * scale)))
                        sw.RenderSnapshotToBitmap(bmp, false, scale, pages[selected]);
                    Rectangle rail = Field<Rectangle>(sw, "rSidebar");
                    Rectangle[] tabs = Field<Rectangle[]>(sw, "rNavItems");
                    Rectangle[] tools = Field<Rectangle[]>(sw, "rCommonActions");
                    if (tabs.Length != pages.Length || tabs[1].Left <= tabs[0].Right)
                        throw new Exception("五个入口应在抽屉内横排，并留出间隔");
                    for (int i = 0; i < tabs.Length; i++)
                    {
                        Rectangle tab = tabs[i];
                        if (!rail.Contains(tab) || tab.Width < 32 * scale || tab.Height < 34 * scale ||
                            tab.Bottom != tabs[0].Bottom || (i > 0 && tabs[i - 1].Right >= tab.Left) ||
                            (i != selected && tabs[selected].Top + 16 * scale > tab.Top))
                            throw new Exception("书签挤在一起、未升起或超出侧栏");
                        foreach (Rectangle tool in tools)
                            if (tab.IntersectsWith(tool)) throw new Exception("书签遮挡了工具");
                        foreach (int y in new[] { tab.Top + 2, tab.Bottom - 4 })
                            if ((int)Call(sw, "HitTestHover", new Point(tab.Left + tab.Width / 2, y)) != -20 - i)
                                throw new Exception("书签可见位置与点击位置不一致");
                    }
                    if (Field<int>(sw, "activeTab") != pages[selected])
                        throw new Exception("书签和显示页面不匹配");
                    if (selected == 0)
                    {
                        Rectangle composer = Field<Rectangle>(sw, "rComposerCard");
                        Rectangle latest = Field<Rectangle>(sw, "rChatScrollBottomBtn");
                        Rectangle stream = Field<Rectangle>(sw, "rChatStreamViewport");
                        if (composer.IntersectsWith(rail) || Field<Rectangle>(sw, "rChatPane").Width < 700 * scale ||
                            !composer.Contains(latest) || stream.IntersectsWith(latest))
                            throw new Exception("小窗口对话空间不足或按钮遮挡了消息");
                        foreach (Rectangle card in Field<Rectangle[]>(sw, "rChatStarterBtns"))
                            if (!stream.Contains(card)) throw new Exception("首页操作超出了对话区");
                    }
                }
                for (int slot = 0; slot < pages.Length; slot++)
                {
                    Rectangle tab = Field<Rectangle[]>(sw, "rNavItems")[slot];
                    int x = tab.Left + tab.Width / 2, y = tab.Bottom - 10;
                    Call(sw, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
                    Call(sw, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, x, y, 0));
                    if (Field<int>(sw, "activeTab") != pages[slot])
                        throw new Exception("鼠标点击打开了错误的工作台页面");
                }
                using (Bitmap constrained = new Bitmap(1342, 704))
                {
                    sw.RenderSnapshotToBitmap(constrained, false, 1.5f, 2);
                    using (Graphics graphics = Graphics.FromImage(constrained))
                    {
                        Font body = Field<Font>(sw, "fChatBody");
                        float width = (float)Call(sw, "MeasureInlineWidth", graphics, "本周完成）", body) + 0.5f;
                        object[] fit = { graphics, "本周完成），下周", 0, width, body, 0f };
                        int length = (int)Call(sw, "FitPrefixLength", fit);
                        if (length != 3) throw new Exception("连续句读被挤到下一行");
                        if ((float)fit[5] >= 0) throw new Exception("避开标点后沿用了截断前的宽度");
                        fit[1] = "本周完成）";
                        if ((int)Call(sw, "FitPrefixLength", fit) != 5 || Math.Abs((float)fit[5] - (width - 0.5f)) > 0.01f)
                            throw new Exception("整段排下时没有复用正确的文字宽度");
                    }
                    if (Field<Rectangle>(sw, "rStagePlay").Bottom + 90 >= Field<Rectangle[]>(sw, "rStageQuickBtns")[0].Top ||
                        Field<Rectangle>(sw, "rMarketOfficialCard").Bottom > constrained.Height)
                        throw new Exception("高缩放下的预览、描述和动作按钮重叠或列表超出窗口");
                }
            }
            Console.WriteLine("[PASS] 五色抽屉书签、选中状态、点击位置与小窗口留白");
        }
    }
}
