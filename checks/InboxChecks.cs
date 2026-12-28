using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        internal static void InboxWindows()
        {
            using (ReminderEngine reminders = new ReminderEngine())
            {
                string bot = "today-" + Guid.NewGuid().ToString("N");
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2.5f })
                using (InboxWindow f = new InboxWindow(WarmPalette.Default, scale, bot, "小蜜", reminders, false))
                {
                    if (scale == 1f)
                    {
                        f.Show();
                        Proof(f, "three-empty");
                        DayInbox.Add(bot, "补充会议记录", false);
                        DayInbox.Add(bot, "https://example.org/review", false);
                        DayInbox.AddPicture(bot, SamplePicture());
                        DayInbox.Add(bot, "下周一提交新方案，周五前确认排期。", false);
                        DayInbox.Add(bot, "今天已与设计组确认首页改版范围，周三联调。", true);
                    }
                    f.RefreshItems();
                    foreach (Control a in f.Controls)
                    {
                        if (!f.ClientRectangle.Contains(a.Bounds)) throw new Exception("收集箱控件越界 " + a.Text);
                        foreach (Control b in f.Controls)
                            if (a != b && a.Bounds.IntersectsWith(b.Bounds)) throw new Exception("收集箱控件重叠");
                    }
                    if (scale != 1f) continue;
                    Proof(f, "three-inbox");
                    Push(f.Controls.Find("report-1", true)[0]);
                    if (!DayInbox.List(bot, DateTime.Today)[1].Include) throw new Exception("勾选未保存");
                    Push(f.Controls.Find("report-1", true)[0]);
                    if (DayInbox.List(bot, DateTime.Today)[1].Include) throw new Exception("撤销未保存");
                    Push(f.Controls.Find("next", true)[0]);
                    if (Field<int>(f, "page") != 1) throw new Exception("收集箱翻页失败");
                }
            }
        }
        internal static void SnoozedItems()
        {
            string body = new string('字', 1300) + "末尾";
            using (var engine = new ReminderEngine())
            {
                QuickNote.Schedule(engine, body, DateTime.Now.AddMinutes(10), "owner");
                if (engine.ActiveReminders.Count != 1) throw new Exception("稍后未安排长文本");
            }
            using (var engine = new ReminderEngine())
            {
                int fired = 0;
                engine.SnoozeFired += delegate(ReminderItem item)
                {
                    if (item.Details != body || item.Owner != "owner") throw new Exception("提醒失去原文或归属");
                    ++fired;
                };
                engine.ActiveReminders[0].FireAt = DateTime.Now.AddSeconds(-1);
                Call(engine, "OnTick", null, EventArgs.Empty);
                Call(engine, "OnTick", null, EventArgs.Empty);
                if (fired != 1 || engine.IsTimerRunning) throw new Exception("稍后重复触发或持续唤醒");
            }
            using (var engine = new ReminderEngine())
                if (engine.ActiveReminders.Count != 0) throw new Exception("重启后重复发送到期提醒");
        }
        internal static void InboxItems()
        {
            string bot = "owner-" + Guid.NewGuid().ToString("N");
            DateTime today = DateTime.Today;
            byte[] image = SamplePicture();
            DayInbox.Add(bot, "https://example.org/report", false);
            DayInbox.AddPicture(bot, image);
            DayInbox.AddPicture(bot, image);
            List<InboxNote> rows = DayInbox.List(bot, today);
            if (rows.Count != 2 || rows[0].Kind != "image" || rows[1].Kind != "link" || rows[0].Include ||
                DayInbox.Picture(rows[0]).Length != image.Length) throw new Exception("截图未安全保存或重复收集");
            InboxNote original = rows[0];
            DayInbox.Change(original, "只分享我核对过的摘录", true);
            bool refused = false;
            try { DayInbox.Change(original, "过期页面", true); }
            catch (InvalidOperationException) { refused = true; }
            if (!refused) throw new Exception("过期窗口覆盖了新内容");
            RoutineItemDto t = new RoutineItemDto { BotId = bot, ConversationId = "here", Sources = 1, Prompt = "日报" };
            string report = ReportInput.Build(t, today);
            if (report.Contains("https:") || !report.Contains("只分享我核对过的摘录") || report.Length > 500)
                throw new Exception("截图未按确认过的文字进入日报");
            rows = DayInbox.List(bot, today);
            DayInbox.Remove(rows[0]);
            if (DayInbox.List(bot, today).Count != 1 || !string.IsNullOrEmpty(ReportInput.Build(t, today)))
                throw new Exception("移除素材后日报仍包含该项");
            DayInbox.Remove(rows[1]);
        }
        internal static void DailyScope()
        {
            DateTime day = DateTime.Today;
            string bot = "daily-" + Guid.NewGuid().ToString("N");
            RoutineItemDto t = new RoutineItemDto { BotId = bot, ConversationId = "daily-chat", Prompt = "请写简报",
                At = "18:00", DayMask = 62, Sources = 1 };
            string seal = ReportInput.Seal(t);
            if (ReportInput.Open(t, seal) != 1) throw new Exception("素材范围未能保留");
            t.ConversationId = "switched";
            if (ReportInput.Open(t, seal) >= 0) throw new Exception("换对话后仍允许沿用原范围");
            t.ConversationId = "daily-chat";
            if (!string.IsNullOrEmpty(ReportInput.Build(t, day))) throw new Exception("没有材料应跳过模型调用");
            DayInbox.Add(bot, "私密草稿不可用", false);
            DayInbox.Add(bot + "-other", "其他伙伴的记录", true);
            DayInbox.Add(bot, "核对报价 715", true);
            using (ReminderEngine engine = new ReminderEngine())
            {
                TodoItem note = engine.AddTodo("今日完成测试", bot);
                if (note == null || !engine.ToggleTodo(note.Id)) throw new Exception("保存完成日期失败");
                string packet = ReportInput.Build(t, day);
                if (!packet.Contains("核对报价 715") || packet.Contains("私密草稿") || packet.Contains("今日完成") ||
                    packet.Contains("其他伙伴") || !ReportInput.Matches(t.Prompt, packet) ||
                    ReportInput.Matches(t.Prompt, t.Prompt + "别的计划") || !string.IsNullOrEmpty(ReportInput.Build(t, day.AddDays(-1))))
                    throw new Exception("收集箱材料范围有误");
                t.Sources = 2;
                if (!ReportInput.Build(t, day).Contains("已完成") || !ReportInput.Build(t, day).Contains("今日完成测试"))
                    throw new Exception("日报没有带上本助手的完成事项");
                engine.ToggleTodo(note.Id);
                if (!ReportInput.Build(t, day).Contains("未完成") || ReportInput.Build(t, day).Contains("已完成"))
                    throw new Exception("撤销完成仍记为已完成");
                engine.RemoveTodo(note.Id);
                if (ReportInput.Build(t, day).Contains("今日完成测试")) throw new Exception("删除的待办仍被使用");
            }
            t.Sources = 0;
            if (!string.IsNullOrEmpty(ReportInput.Build(t, day))) throw new Exception("普通任务扩展了资料范围");
            if (Encoding.UTF8.GetString(File.ReadAllBytes(DayInbox.Index(day))).Contains("私密草稿"))
                throw new Exception("私人资料以明文写入了收集箱");
        }
    }
}
