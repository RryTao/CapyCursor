using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        internal static Action<Form, string> WindowProof { get; set; }
        internal static void PeekInPlace()
        {
            foreach (double reach in new[] { .56, .78, .96 })
                if (Math.Abs(EdgeDockWindow.BodyReveal(reach) - EdgeDockWindow.BodyReveal(.44)) > .001)
                    throw new Exception("探头、来消息或投喂时整只宠物滑了出来");
            using (CapyRenderer r = new CapyRenderer(205))
            foreach (bool left in new[] { true, false })
            foreach (PetSpec spec in PetSpec.BuiltIn)
            {
                CapyPose idle = CapyMoves.EdgePeek(.2, PetWorkState.None, 0, 0, 0, left);
                CapyPose alert = CapyMoves.EdgePeek(.2, PetWorkState.None, 0, 0, 1, left);
                r.Render(idle, spec);
                double hip = Field<Vec3>(r, "worldHips").X, head = Field<Vec3>(r, "worldHead").X;
                r.Render(alert, spec);
                double hipShift = Math.Abs(Field<Vec3>(r, "worldHips").X - hip);
                double headShift = (Field<Vec3>(r, "worldHead").X - head) * (left ? 1 : -1);
                if (hipShift > 1 || headShift < 8 || headShift > 17)
                    throw new Exception("边缘探头时身体不稳，或头部没有独立探出 " + spec.Id + " " + hipShift + "/" + headShift);
            }
        }
        internal static void DropTools()
        {
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (ReminderEngine reminders = new ReminderEngine())
            using (AiPopupWindow f = new AiPopupWindow(new UserSettings(), reminders, new ClipboardManager(), icon))
            using (Bitmap picture = new Bitmap(96, 84))
            {
                DataObject data = new DataObject();
                data.SetImage(picture);
                DragEventArgs drag = new DragEventArgs(data, 1, 5, 10, DragDropEffects.Copy, DragDropEffects.None);
                Call(f, "HandlePopupDragOver", drag);
                if (drag.Effect != DragDropEffects.Copy) throw new Exception("拖来的原始图片未被识别");
                Call(f, "HandlePopupDragDrop", drag);
                Application.DoEvents();
                if (!f.Visible || Field<byte[]>(f, "attachedPng") == null) throw new Exception("拖图后未提供操作选项");
                Call(f, "ClearAttachment");
                data = new DataObject();
                data.SetText("下班前核对报价");
                drag = new DragEventArgs(data, 1, 5, 10, DragDropEffects.Copy, DragDropEffects.None);
                Call(f, "HandlePopupDragDrop", drag);
                Application.DoEvents();
                if (Field<string>(f, "attachedText") != "下班前核对报价") throw new Exception("拖拽文字遗失");
            }
        }
        internal static void SelectionNotes()
        {
            DateTime late = new DateTime(2026, 10, 25, 17, 40, 0);
            if (QuickNote.Due(late, 0) != late.AddMinutes(10) || QuickNote.Due(late, 1) != late.Date.AddDays(1).AddHours(17.5)
                || QuickNote.Due(late, 2) != late.Date.AddDays(1).AddHours(9))
                throw new Exception("稍后时间落到过去或日期错误");
            string text = "下班核对表格 " + Guid.NewGuid().ToString("N");
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (ReminderEngine r = new ReminderEngine())
            using (AiPopupWindow f = new AiPopupWindow(new UserSettings(), r, new ClipboardManager(), icon))
            {
                f.OpenWithDroppedText("b-notes", text);
                List<TactileMenuItem> menu = f.SelectionMenu();
                menu.Find(m => m.Text == "记为待办").OnClick();
                if (r.Todos[0].Text != text || r.Todos[0].OwnerBotId != "b-notes") throw new Exception("划词待办来源错误");
                menu.Find(m => m.Text == "设置提醒").SubItems[0].OnClick();
                if (r.ActiveReminders.Count != 1 || r.ActiveReminders[0].Label != text) throw new Exception("划词提醒遗失");
                using (ReminderEngine afterRestart = new ReminderEngine())
                    if (afterRestart.ActiveReminders.Count != 1 || afterRestart.ActiveReminders[0].Label != text)
                        throw new Exception("重启后遗失稍后提醒");
                TactileMenuItem daily = menu.Find(m => m.Text == "加入日报");
                daily.OnClick();
                daily.OnClick();
                if (DayInbox.List("b-notes", DateTime.Today).FindAll(n => n.Text == text && n.Include).Count != 1 ||
                    DayInbox.List("b-other", DateTime.Today).Exists(n => n.Text == text) ||
                    DayInbox.List("b-notes", DateTime.Today.AddDays(-1)).Exists(n => n.Text == text))
                    throw new Exception("收集箱重复记录或跨日、跨助手读到了材料");
                Field<RoundInputBox>(f, "inputBox").RealText = "别太客套";
                menu.Find(m => m.Text == "帮我回复").OnClick();
                if (!Field<RoundInputBox>(f, "inputBox").RealText.EndsWith("别太客套") ||
                    Field<string>(f, "attachedText") != text) throw new Exception("帮我回复丢失草稿或原文");
                r.RemoveTodo(r.Todos[0].Id);
                r.ClearAll();
                using (ReminderEngine afterCancel = new ReminderEngine())
                    if (afterCancel.ActiveReminders.Count != 0 || afterCancel.IsTimerRunning)
                        throw new Exception("已取消的提醒在重启后仍触发");
            }
        }
        internal static void DictationTools()
        {
            string speech = "嗯，那个，请问请问你今天 14:30 能发 3.2 版吗";
            string smart = SpokenText.Format(speech, 1);
            if (SpokenText.Format(speech, 0) != speech + "？" || smart != "请问你今天 14:30 能发 3.2 版吗？" ||
                SpokenText.Format(speech, 2) != "请问您今天 14:30 能发 3.2 版吗？" ||
                SpokenText.Format("那个文件不能发", 1) != "那个文件不能发。" ||
                SpokenText.Format("https://example.org/part-3", 1) != "https://example.org/part-3" ||
                SpokenText.Format("去吗？不去。", 2) != "去吗？不去。") throw new Exception("听写模式改错正文或数字 " + smart + "/" + SpokenText.Format(speech, 2) + "/" + SpokenText.Format("那个文件不能发", 1) + "/" + SpokenText.Format("去吗？不去。", 2));
            ClipboardManager manager = new ClipboardManager();
            using (Form original = new Form())
            {
            IntPtr target = original.Handle;
            manager.TestForeground = delegate { return target; };
            bool same = true;
            using (DictationStrip f = new DictationStrip(manager, target, WarmPalette.Default, 1, delegate { return same; }))
            {
                f.Show();
                f.Heard(speech, true);
                f.Mode = 2;
                Proof(f, "two-voice");
                same = false;
                if (f.Insert()) throw new Exception("听写写到另一个控件");
                same = true; target = new IntPtr(100);
                if (f.Insert()) throw new Exception("听写写到另一个程序");
                target = original.Handle;
                if (!f.Insert() || Clipboard.GetText() != SpokenText.Format(speech, 2)) throw new Exception("听写未写入核对的原文");
            }
            }
        }
        static void Proof(Form window, string name)
        {
            if (WindowProof != null) WindowProof(window, name);
        }

        static void Push(Control button)
        {
            if (!button.Visible || !button.Enabled) throw new Exception("按钮不可用 " + button.Text);
            Call(button, "OnClick", new MouseEventArgs(MouseButtons.Left, 1, 7, 7, 0));
        }

        static void CheckActionsPanel(AiPopupWindow f)
        {
            Control bar = Field<Control>(f, "attachCard");
            foreach (Control a in bar.Controls)
            {
                if (!a.Visible) continue;
                if (!bar.ClientRectangle.Contains(a.Bounds)) throw new Exception("附件操作越界 " + a.Text);
                foreach (Control b in bar.Controls)
                    if (b.Visible && b != a && b.Bounds.IntersectsWith(a.Bounds))
                        throw new Exception("附件操作重叠 " + a.Text + "/" + b.Text);
            }
        }

        internal static void DailyWindows()
        {
            ClipboardManager clips = new ClipboardManager();
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (ReminderEngine reminders = new ReminderEngine())
            using (AiPopupWindow f = new AiPopupWindow(new UserSettings(), reminders, clips, icon))
            using (ClipboardWindow c = new ClipboardWindow(clips, icon))
            {
                f.RequestScreenSnipWithPrompt = delegate { };
                byte[] png = SamplePicture();
                f.OpenWithImage(png, new Size(690, 148), "框选截图", null);
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2.5f })
                { f.RebuildLayout(scale); CheckActionsPanel(f); }
                f.RebuildLayout(1f);
                Proof(f, "one-picture");
                RoundInputBox prompt = Field<RoundInputBox>(f, "inputBox");
                prompt.RealText = "保留草稿";
                Push(Field<PillButton>(f, "pinPictureBtn"));
                PicturePin pin = null;
                foreach (Form p in Application.OpenForms) if (p is PicturePin) pin = (PicturePin)p;
                if (pin == null || !pin.Visible || !f.Visible || Field<byte[]>(f, "attachedPng") != png || prompt.RealText != "保留草稿")
                    throw new Exception("钉图时原稿丢失");
                try
                {
                    Proof(pin, "one-pin");
                    PicturePin.Cover(true, Rectangle.Empty);
                    if (pin.Visible) throw new Exception("隐身仍显示钉图");
                    PicturePin.Cover(false, pin.Bounds);
                    if (pin.Visible) throw new Exception("全屏仍显示钉图");
                    PicturePin.Cover(false, Rectangle.Empty);
                    if (!pin.Visible) throw new Exception("钉图未恢复");
                    Call(pin, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 2, 40, 45, 0));
                    if (!pin.IsDisposed) throw new Exception("双击未关闭");
                }
                finally { PicturePin.CloseAll(); }
                Call(f, "ClearAttachment");
                QuickActions actions = new QuickActions();
                actions.Save(1, "提取日期", "只列出日期");
                using (AiPopupWindow second = new AiPopupWindow(new UserSettings(), reminders, clips, icon))
                {
                    second.OpenWithText("下周三完成排期", "划词");
                    CheckActionsPanel(second);
                    RoundInputBox draft = Field<RoundInputBox>(second, "inputBox");
                    draft.RealText = "还有哪些风险";
                    PillButton b = Field<PillButton[]>(second, "chipBtns")[1];
                    Push(b);
                    if (b.Text != "提取日期" || !draft.RealText.StartsWith("只列出日期") || !draft.RealText.EndsWith("还有哪些风险"))
                        throw new Exception("自定义划词动作未保留原文");
                    actions.Save(1, null, null);
                    second.Hide();
                }
                clips.AddTextItem("核对本周的里程碑");
                clips.AddTextItem("周报摘要\n\n记录已完成事项");
                c.ShowAtCursor();
                c.RebuildLayout(1f);
                Rectangle btn = Field<Rectangle[]>(c, "rActionBtns")[5];
                Call(c, "OnSplitMouseDown", c, new MouseEventArgs(MouseButtons.Left, 1, btn.X + 3, btn.Y + 3, 0));
                Call(c, "OnSplitMouseDown", c, new MouseEventArgs(MouseButtons.Left, 1, 55, 95, 0));
                Call(c, "ApplyBatch", 1);
                if (Field<string>(c, "merged") != "周报摘要\r\n记录已完成事项\r\n核对本周的里程碑") throw new Exception("多选合并或顺序错误");
                Proof(c, "one-batch");
                clips.Remove(clips.Items[0].Id);
                if (Field<string>(c, "merged") != "核对本周的里程碑") throw new Exception("已删除记录仍出现在多选里");
                if (clips.PasteNext(IntPtr.Zero, "拒绝无目标")) throw new Exception("错误的粘贴目标");
                c.Hide();
                IntPtr active = f.Handle;
                clips.TestForeground = delegate { return active; };
                using (PasteStrip strip = new PasteStrip(clips, new[] { "甲", "乙" }, active, WarmPalette.Default, 1))
                {
                    strip.Show();
                    MouseEventArgs press = new MouseEventArgs(MouseButtons.Left, 1, 282, 24, 0);
                    Call(strip, "OnMouseDown", press);
                    if (Clipboard.GetText() != "甲") throw new Exception("逐条粘贴未按顺序");
                    active = c.Handle;
                    Call(strip, "OnMouseDown", press);
                    if (Clipboard.GetText() != "甲" || strip.IsDisposed) throw new Exception("目标切换仍粘贴");
                    active = f.Handle;
                    Call(strip, "OnMouseDown", press);
                    if (Clipboard.GetText() != "乙" || !strip.IsDisposed) throw new Exception("逐条粘贴没有自动结束");
                }
                clips.TestForeground = null;
                if (Field<ClipBatch>(c, "batch").Count != 0) throw new Exception("关闭窗口后未清理选择");
                clips.ClearAll();
            }
        }
        internal static byte[] SamplePicture()
        {
            using (Bitmap image = new Bitmap(690, 148))
            using (Graphics g = Graphics.FromImage(image))
            using (Font caption = new Font("Microsoft YaHei UI", 44, FontStyle.Regular, GraphicsUnit.Pixel))
            using (System.IO.MemoryStream png = new System.IO.MemoryStream())
            {
                g.Clear(Color.White);
                g.DrawString("周报测试  2026", caption, Brushes.Black, 48, 38);
                image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
                return png.ToArray();
            }
        }

        internal static void LocalReading()
        {
            if (LocalOcr.Read(new byte[5]).Length != 0) throw new Exception("坏图不应生成文字");
            string text = LocalOcr.Read(SamplePicture());
            Console.WriteLine("本机 OCR " + text);
            if (!text.Replace(" ", "").Contains("2026")) throw new Exception("未能识别合成截图中的数字");
        }

        internal static void DailyTools()
        {
            if (ClipBatch.TrimGaps("甲\r\n \n乙\n\n \t\n丙") != "甲\r\n乙\r\n丙") throw new Exception("清除空行错误");
            ClipItem a = new ClipItem { Id = "a", Text = "一" }, b = new ClipItem { Id = "b", Text = "二" };
            ClipBatch batch = new ClipBatch();
            batch.Toggle(b); batch.Toggle(a); batch.Toggle(new ClipItem { IsImage = true, Id = "img" });
            if (batch.Combined != "二\r\n一" || batch.Position("b") != 1) throw new Exception("合并顺序错误");
            batch.Prune(new List<ClipItem> { a });
            if (batch.Combined != "一" || batch.Position("b") != 0) throw new Exception("删除的文字仍在待粘贴列表");
            QuickActions actions = new QuickActions();
            actions.Save(2, "改标题", "请拟三个标题\n保留数字");
            QuickActions second = new QuickActions();
            if (second.Caption(2, "默认") != "改标题" || second.Instruction(2) != "请拟三个标题\n保留数字" ||
                second.Instruction(1) != null) throw new Exception("快捷动作未独立保存");
            actions.Save(2, null, null);
            if (new QuickActions().Caption(2, "默认") != "默认") throw new Exception("快捷动作未恢复");
            using (PicturePin pin = new PicturePin(SamplePicture(), WarmPalette.Default, 1))
            {
                pin.Place(Screen.PrimaryScreen.WorkingArea, new Point(15, 45));
                int before = pin.Width;
                pin.Zoom(-1, new Point(60, 50));
                if (pin.Width >= before || !Screen.PrimaryScreen.WorkingArea.Contains(pin.Bounds)) throw new Exception("钉图缩放越界");
                pin.ChangeOpacity();
                if (pin.Opacity >= 1 || pin.Opacity < .2) throw new Exception("钉图透明度未生效");
            }
        }
    }
}
