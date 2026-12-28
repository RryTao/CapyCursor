using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static void CheckPopupResize()
        {
            if (PopupSizing.Read("999999999", 560) != 0 || PopupSizing.Read("-2", 480) != 0 ||
                PopupSizing.Read("abc", 560) != 0 || PopupSizing.Read("795", 560) != 795)
                throw new Exception("异常窗口尺寸未回退到默认值");
            Rectangle work = new Rectangle(-1920, -200, 1920, 1040);
            Rectangle origin = new Rectangle(-1600, 0, 710, 601);
            Size minimum = new Size(PopupSizing.MinWidth, PopupSizing.MinHeight);
            foreach (AnchorStyles edge in new[] { AnchorStyles.Left, AnchorStyles.Right, AnchorStyles.Top, AnchorStyles.Bottom,
                AnchorStyles.Top | AnchorStyles.Left, AnchorStyles.Top | AnchorStyles.Right,
                AnchorStyles.Bottom | AnchorStyles.Left, AnchorStyles.Bottom | AnchorStyles.Right })
            {
                foreach (int shift in new[] { -3500, -50, 0, 100, 3500 })
                {
                    Rectangle r = PopupSizing.Drag(origin, edge, new Point(shift, shift), work, minimum, 16);
                    if (!Rectangle.Inflate(work, -16, -16).Contains(r) || r.Width < minimum.Width || r.Height < minimum.Height ||
                        ((edge & AnchorStyles.Left) == 0 && r.Left != origin.Left) ||
                        ((edge & AnchorStyles.Top) == 0 && r.Top != origin.Top) ||
                        ((edge & AnchorStyles.Right) == 0 && r.Right != origin.Right) ||
                        ((edge & AnchorStyles.Bottom) == 0 && r.Bottom != origin.Bottom))
                        throw new Exception("拖动边角时越界或改变了对边");
                }
            }
            using (var reminders = new ReminderEngine())
            using (var icon = DesktopPet.CreateCapybaraIcon())
            {
                var settings = new UserSettings { PetSizeAdjust = -13, BubbleSizeAdjust = 21 };
                using (var window = new AiPopupWindow(settings, reminders, new ClipboardManager(), icon))
                {
                    string source = new string('文', 1600);
                    window.OpenWithText(source, "选中文字");
                    Rectangle area = Screen.FromControl(window).WorkingArea;
                    window.Location = new Point(area.Left + 25, area.Top + 25);
                    window.RebuildLayout(1f);
                    var edit = Field<TextBox>(window, "excerptEditor");
                    var input = Field<RoundInputBox>(window, "inputBox");
                    input.RealText = "保留草稿";
                    edit.Select(45, 13);
                    Rectangle start = window.Bounds;
                    var down = new MouseEventArgs(MouseButtons.Left, 1, start.Width - 9, start.Height - 8, 0);
                    var move = new MouseEventArgs(MouseButtons.Left, 1, start.Width - 81, start.Height - 66, 0);
                    Call(window, "OnMouseDown", down);
                    Call(window, "OnMouseMove", move);
                    if (window.Width >= start.Width || window.Height >= start.Height || settings.QuickAskWidth != 0 || settings.QuickAskHeight != 0)
                        throw new Exception("拖动右下角没有实时调整，或提前保存了临时尺寸");
                    Call(window, "ProcessCmdKey", new Message(), Keys.Escape);
                    if (!window.Visible || window.Bounds != start || settings.QuickAskWidth != 0)
                        throw new Exception("取消缩放后窗口未恢复");
                    Call(window, "OnMouseDown", down);
                    Call(window, "OnMouseMove", move);
                    Call(window, "OnMouseUp", move);
                    UserSettings saved = UserSettings.Load();
                    if (saved.QuickAskWidth != window.Width || saved.QuickAskHeight != window.Height ||
                        saved.PetSizeAdjust != -13 || saved.BubbleSizeAdjust != 21)
                        throw new Exception("未单独保存快捷提问窗口宽高");
                    if (edit.Text != source || edit.SelectionLength != 13 || edit.SelectionStart != 45 || input.RealText != "保留草稿")
                        throw new Exception("窗口缩放丢失草稿、选文或选区");
                    if (window.CurrentDialogFontPx < 16 || Field<Control>(window, "welcomePanel").Bottom > window.Height - 42)
                        throw new Exception("缩放改变了阅读字号或遮住底部操作");
                    window.Hide();
                }
                var restored = UserSettings.Load();
                using (var second = new AiPopupWindow(restored, reminders, new ClipboardManager(), icon))
                {
                    Size expected = new Size(restored.QuickAskWidth, restored.QuickAskHeight);
                    Call(second, "BuildPopupLayout", 1f, work);
                    if (second.Size != expected) throw new Exception("重新打开后快捷窗口尺寸丢失");
                    restored.QuickAskWidth = 1120; restored.QuickAskHeight = 850;
                    Call(second, "BuildPopupLayout", 1f, new Rectangle(0, 0, 800, 650));
                    if (second.Width > 768 || second.Height > 618 || restored.QuickAskWidth != 1120 || restored.QuickAskHeight != 850)
                        throw new Exception("小屏裁剪覆盖了大屏尺寸");
                    Call(second, "BuildPopupLayout", 1.5f, new Rectangle(0, 0, 2560, 1440));
                    if (second.Width != 1680 || second.Height != 1275) throw new Exception("跨屏恢复没有按逻辑像素换算");
                    Call(second, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 2, second.Width - 6, second.Height - 6, 0));
                    if (UserSettings.Load().QuickAskWidth != 0 || restored.QuickAskHeight != 0)
                        throw new Exception("双击边角未清除自定义大小");
                }
            }
            Console.WriteLine("[PASS] 提问窗口八向缩放、取消、保存、选区、跨屏夹取和恢复默认");
        }

        static void CheckInlineLinks()
        {
            var parse = typeof(StudioWindow).GetMethod("ParseInlineSpans",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            const string sample = "编号 [1] 和 [2]，见 [说明](https://example.org/a) 与 [第 [2] 版](https://example.org/b)。";
            var spans = (System.Collections.IList)parse.Invoke(null, new object[] { sample });
            string[] parts = { "编号 [1] 和 [2]，见 ", "说明", " 与 ", "第 [2] 版", "。" };
            if (spans.Count != parts.Length) throw new Exception("引用编号被误识别为链接");
            for (int i = 0; i < parts.Length; i++)
            {
                object span = spans[i];
                Type type = span.GetType();
                if ((string)type.GetField("Text").GetValue(span) != parts[i] ||
                    (type.GetField("Kind").GetValue(span).ToString() == "Link") != (i == 1 || i == 3))
                    throw new Exception("文字或链接范围错误 " + i);
            }
            if (AiPopupWindow.FormatReadableMarkdown(sample) !=
                "编号 [1] 和 [2]，见 说明 (https://example.org/a) 与 第 [2] 版 (https://example.org/b)。")
                throw new Exception("提问框错误处理带括号的链接标题");
            const string incomplete = "表格 [1,2]，[3,4]，见 [未完成](";
            if (AiPopupWindow.FormatReadableMarkdown(incomplete) != incomplete)
                throw new Exception("仍在生成的链接丢失原文");
            spans = (System.Collections.IList)parse.Invoke(null, new object[] {
                "[普通](invalid) 和 [示例](https://example.org) 以及 `[代码](https://example.org)`" });
            if (spans.Count != 4 || spans[1].GetType().GetField("Kind").GetValue(spans[1]).ToString() != "Link" ||
                spans[3].GetType().GetField("Kind").GetValue(spans[3]).ToString() != "InlineCode")
                throw new Exception("未能区分链接、普通文字和代码");
        }

        static void CheckTextLayout()
        {
            CheckInlineLinks();
            CheckPopupResize();
            using (var reminders = new ReminderEngine())
            using (var icon = DesktopPet.CreateCapybaraIcon())
            using (var window = new AiPopupWindow(new UserSettings(), reminders, new ClipboardManager(), icon))
            {
                // 第一次直接划词时，原生编辑框此时才创建。不要预先调 OpenFresh。
                string source = new string('字', 2400) + "，最后一行。";
                window.OpenWithText(source, "选中文字");
                TextBox editor = Field<TextBox>(window, "excerptEditor");
                if (editor.ClientSize.Width >= editor.Width || editor.Text != source)
                    throw new Exception("首次划词长文应有可见滚动条并保留原文");
                Control panel = Field<Control>(window, "welcomePanel");
                Control actions = Field<Control>(window, "attachCard");
                PillButton[] buttons = Field<PillButton[]>(window, "chipBtns");
                foreach (float scale in new[] { 1f, 1.25f, 1.5f })
                {
                    window.RebuildLayout(scale);
                    int line = UiFonts.LineHeight(editor);
                    if (editor.Top < 48 * scale || editor.Left < 20 * scale || editor.Height % line != 0 ||
                        !panel.ClientRectangle.Contains(editor.Bounds) || editor.Text != source)
                        throw new Exception("划词正文未保留边距、整行或原文");
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        if (buttons[i].Height < 32 * scale || !actions.ClientRectangle.Contains(buttons[i].Bounds) ||
                            (i > 0 && buttons[i].Left < buttons[i - 1].Right + 7 * scale))
                            throw new Exception("快捷操作按钮过密或超出了卡片");
                    }
                }
                Call(window, "ClearAttachment");
                window.RebuildLayout(1f);
                Rectangle[] rows = Field<Rectangle[]>(window, "rActionRows");
                Rectangle[] tools = Field<Rectangle[]>(window, "rOfflineChips");
                if (rows[0].Top < 24 || rows[0].Height < 60 || tools[0].Top - rows[3].Bottom < 32 ||
                    !panel.ClientRectangle.Contains(tools[2]))
                    throw new Exception("快捷窗口的说明与本机工具没有足够的间隔");
                window.Hide();
            }
            Console.WriteLine("[PASS] 首次划词长文滚动条、整行显示、操作间隔与多档缩放");
        }
    }
}
