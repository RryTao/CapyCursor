using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static List<RoutineItemDto> TasksFor(HiveEngineHost engine)
        {
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                List<RoutineItemDto> result = null;
                string error = "";
                engine.LoadTasksAsync(engine.ActiveBotId, delegate(List<RoutineItemDto> list, string issue)
                { result = list; error = issue; done.Set(); });
                if (!done.WaitOne(15000) || result == null || !string.IsNullOrEmpty(error))
                    throw new Exception("读取自动任务失败 " + error);
                return result;
            }
        }

        static string Change(HiveEngineHost engine, RoutineItemDto before, RoutineItemDto after, TaskChange action, bool expected)
        {
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                bool ok = false;
                string reply = "";
                engine.ChangeTaskAsync(before, after, action, delegate(bool success, string message)
                { ok = success; reply = message; done.Set(); });
                if (!done.WaitOne(35000) || ok != expected)
                    throw new Exception("自动任务操作异常 " + action + " " + reply);
                return reply;
            }
        }

        internal static void TaskEngineSmoke()
        {
            using (HiveEngineHost engine = new HiveEngineHost(System.IO.Path.Combine(VerificationSession.Root, "task-" + Guid.NewGuid().ToString("N"))))
            using (ManualResetEvent notified = new ManualResetEvent(false))
            using (ManualResetEvent finished = new ManualResetEvent(false))
            {
                if (!engine.StartBlocking(20000) || !engine.IsDemoMode) throw new Exception("需要隔离的演示引擎 " + engine.LastError);
                string bot = engine.ActiveBotId, cid = engine.CurrentChat(bot);
                if (string.IsNullOrEmpty(cid)) throw new Exception("缺少任务所属对话");
                RoutineItemDto draft = new RoutineItemDto { Title = "自检周报", Prompt = "仅在对话中反馈测试摘要",
                    Enabled = false, At = "17:30", DayMask = 32, BotId = bot, ConversationId = cid };
                RoutineItemDto bad = draft.Copy();
                bad.DayMask = 0;
                Change(engine, null, bad, TaskChange.Save, false);
                Change(engine, null, draft, TaskChange.Save, true);
                Change(engine, null, draft, TaskChange.Save, false);
                List<RoutineItemDto> tasks = TasksFor(engine);
                if (tasks.Count != 1 || tasks[0].Enabled || tasks[0].LastRunAt.Length != 0 || tasks[0].DayMask != 32 ||
                    tasks[0].ConversationId != cid) throw new Exception("保存计划重复、丢失或意外执行");
                RoutineItemDto edit = tasks[0].Copy();
                edit.DayMask = 62;
                edit.At = DateTime.Now.AddHours(4).ToString("HH:mm");
                edit.Enabled = true;
                Change(engine, tasks[0], edit, TaskChange.Save, true);
                Change(engine, tasks[0], null, TaskChange.Remove, false);
                RoutineItemDto current = TasksFor(engine)[0];
                if (current.DayMask != 62 || current.At != edit.At || !current.Enabled || current.Id != tasks[0].Id)
                    throw new Exception("修改计划没有保留原任务");
                RoutineItemDto paused = current.Copy();
                paused.Enabled = false;
                Change(engine, current, paused, TaskChange.Save, true);
                RoutineNotice result = null;
                int notices = 0;
                engine.TaskNotice += delegate(RoutineNotice n) { result = n; Interlocked.Increment(ref notices); notified.Set(); };
                engine.TurnFinished += delegate(string c, string mid, string status) { if (c == cid) finished.Set(); };
                string target = Change(engine, paused, null, TaskChange.Run, true);
                if (target != cid || !finished.WaitOne(20000) || !notified.WaitOne(8000) || result == null ||
                    result.Success || !result.Demo || result.Title != draft.Title || result.ConversationId != cid)
                    throw new Exception("试跑结果未送达或误报真实 AI 已完成");
                current = TasksFor(engine)[0];
                if (current.Enabled || current.LastRunAt == "") throw new Exception("试跑不应重新启用计划");
                string firstMessage = result.MessageId;
                if (!Change(engine, paused, null, TaskChange.Run, false).Contains("已执行"))
                    throw new Exception("计划刚运行后，旧页面不应直接重复提交");
                finished.Reset();
                engine.SendMessageAsync(draft.Prompt, null, delegate { }, delegate(string e) { Console.WriteLine(e); });
                if (!finished.WaitOne(20000) || engine.IsAutomaticTurn(cid) || notices != 1)
                    throw new Exception("同内容手动提问被误判为自动任务");
                RoutineItemDto second = draft.Copy();
                second.At = current.At == "16:00" ? "15:00" : "16:00";
                second.Title = "同内容的另一项";
                Change(engine, null, second, TaskChange.Save, true);
                RoutineItemDto other = TasksFor(engine).Find(delegate(RoutineItemDto a) { return a.Title == second.Title; });
                finished.Reset();
                notified.Reset();
                Change(engine, other, null, TaskChange.Run, true);
                if (!finished.WaitOne(20000) || !notified.WaitOne(8000) || result.Title != second.Title || notices != 2)
                    throw new Exception("同内容不同时段的计划混用了通知标题");
                other = TasksFor(engine).Find(delegate(RoutineItemDto a) { return a.Id == other.Id; });
                List<AssistantMessageView> history = null;
                finished.Reset();
                engine.ListMessagesAsync(cid, delegate(List<AssistantMessageView> items, string issue) { history = items; finished.Set(); });
                if (!finished.WaitOne(15000) || history == null || firstMessage == result.MessageId ||
                    ConversationAnswer.FindReport(history, "", current.Prompt, current.LastRunAt) != firstMessage ||
                    ConversationAnswer.FindReport(history, "", other.Prompt, other.LastRunAt) != result.MessageId)
                    throw new Exception("同内容不同时段的计划跳到了错误的报告");
                Change(engine, other, null, TaskChange.Remove, true);
                Change(engine, current, null, TaskChange.Remove, true);
                Change(engine, current, paused, TaskChange.Save, false);
                if (TasksFor(engine).Count != 0) throw new Exception("已移除的任务被过期窗口恢复");
                RoutineItemDto daily = draft.Copy();
                daily.Title = "指定材料日报";
                daily.Sources = 1;
                Change(engine, null, daily, TaskChange.Save, true);
                daily = TasksFor(engine)[0];
                if (daily.Sources != 1) throw new Exception("保存计划丢失日报材料范围");
                if (!Change(engine, daily, null, TaskChange.Run, false).Contains("素材"))
                    throw new Exception("无材料时没有说明已跳过");
                DayInbox.Add(bot, "私密记录 62438", false);
                DayInbox.Add(bot, "已勾选 54321", true);
                finished.Reset();
                notified.Reset();
                Change(engine, daily, null, TaskChange.Run, true);
                if (!finished.WaitOne(20000) || !notified.WaitOne(8000) || result.Title != daily.Title || notices != 3)
                    throw new Exception("动态材料报告未发出对应的结果通知");
                daily = TasksFor(engine)[0];
                finished.Reset();
                engine.ListMessagesAsync(cid, delegate(List<AssistantMessageView> items, string issue) { history = items; finished.Set(); });
                if (!finished.WaitOne(15000) || history == null || daily.Prompt.Contains("54321") ||
                    !history.Exists(m => m.Automatic && m.Text.Contains("54321")) || history.Exists(m => m.Text.Contains("62438")) ||
                    ConversationAnswer.FindReport(history, "", daily.Prompt, daily.LastRunAt) != result.MessageId)
                    throw new Exception("日报串入私密材料、固化了当天资料或定位错误");
                RoutineItemDto localOnly = daily.Copy();
                localOnly.Sources = 0;
                Change(engine, daily, localOnly, TaskChange.Save, true);
                daily = TasksFor(engine)[0];
                if (daily.Sources != 0 || daily.SkippedEmpty) throw new Exception("关闭日报材料后仍持有收集箱范围");
                finished.Reset();
                notified.Reset();
                Change(engine, daily, null, TaskChange.Run, true);
                if (!finished.WaitOne(20000) || !notified.WaitOne(8000) || notices != 4)
                    throw new Exception("关闭日报材料后普通计划无法执行");
                finished.Reset();
                engine.ListMessagesAsync(cid, delegate(List<AssistantMessageView> items, string issue) { history = items; finished.Set(); });
                if (!finished.WaitOne(15000) || history == null || history.FindAll(m => m.Automatic && m.Text.Contains("54321")).Count != 1)
                    throw new Exception("关闭后仍附带日报材料");
                Change(engine, TasksFor(engine)[0], null, TaskChange.Remove, true);
                CheckHandbookLanguages(engine);
            }
        }

        public static void TaskRequests()
        {
            TaskBubble();
            List<AssistantMessageView> history = new List<AssistantMessageView> {
                new AssistantMessageView { Id = "job1", Role = "user", Text = "日报", Automatic = true, CreatedAt = "2026-02-02T09:00:00Z" },
                new AssistantMessageView { Id = "report1", Text = "第一份" },
                new AssistantMessageView { Id = "job2", Role = "user", Text = "日报", Automatic = true, CreatedAt = "2026-02-02T17:00:00Z" },
                new AssistantMessageView { Id = "report2", Text = "第二份" },
                new AssistantMessageView { Id = "owner", Role = "user", Text = "日报" },
                new AssistantMessageView { Id = "manual", Text = "手动问答" }
            };
            if (ConversationAnswer.FindReport(history, "", "日报") != "report2" ||
                ConversationAnswer.FindReport(history, "", "日报", "2026-02-02T09:00:00.015Z") != "report1" ||
                ConversationAnswer.FindReport(history, "", "日报", "2026-02-01T09:00:00Z") != "" ||
                ConversationAnswer.FindReport(history, "report1", "") != "report1" ||
                ConversationAnswer.FindReport(history, "", "另一个计划") != "")
                throw new Exception("任务定位应跳过相同内容的手动消息，并保留指定报告");
            RoutineItemDto tracker = RoutineSchedule.Example(3);
            if (!RoutineSchedule.SilentUpdate(tracker, "本次没有新进展") ||
                RoutineSchedule.SilentUpdate(tracker, "未能读取来源") ||
                RoutineSchedule.SilentUpdate(RoutineSchedule.Example(1), "本次没有新进展"))
                throw new Exception("只在追踪模板明确报告没有进展时静默");
            foreach (float scale in new float[] { 1f, 1.25f, 1.5f, 2.5f })
                using (AutomaticTaskForm form = new AutomaticTaskForm(WarmPalette.Default, scale, null, "preview"))
                {
                    form.ShowTasks(new List<RoutineItemDto>());
                    CheckTaskBounds(form);
                    int fullHeight = form.ClientSize.Height;
                    RoutineItemDto example = RoutineSchedule.Example(1);
                    form.ShowTasks(new List<RoutineItemDto> { example });
                    CheckTaskBounds(form);
                    int oneRow = form.ClientSize.Height;
                    form.ShowTasks(new List<RoutineItemDto> { example, example });
                    CheckTaskBounds(form);
                    if (!(oneRow < form.ClientSize.Height && form.ClientSize.Height < fullHeight))
                        throw new Exception("任务列表高度不匹配 " + scale + " 倍 " + oneRow + "/" + form.ClientSize.Height + "/" + fullHeight);
                    form.Edit(example, null);
                    if (form.ClientSize.Height != fullHeight) throw new Exception("从短列表打开编辑页时没有恢复高度");
                    form.ShowTasks(new List<RoutineItemDto> { example, example, example, example });
                    CheckTaskBounds(form);
                    if (form.ClientSize.Height != fullHeight) throw new Exception("翻页后任务列表高度错误");
                    form.Edit(null, example);
                    CheckTaskBounds(form);
                if (form.Draft().Sources != 1) throw new Exception("日报模板应明确启用已勾选的素材");
                Call(form, "ChooseSources", 2);
                if (form.Draft().Sources != 2) throw new Exception("日报待办联动选择未保存");
                Call(form, "ChooseSources", 1);
                    if (form.Draft().At != example.At || form.Draft().Prompt != example.Prompt ||
                        form.Draft().DayMask != example.DayMask) throw new Exception("计划预览未保留模板");
                    form.Edit(example, null);
                    CheckTaskBounds(form);
                }
            foreach (string s in new[] { "每周五下午五点帮我整理周报", "工作日 09:30 汇总今天待办", "每天早上九点半给我一份产品简报",
                "请在每周一到周五下午6点自动帮我写日报", "每个周五 17:30 整理本周摘要", "每天早上8点做一份晨报",
                "每个工作日下午六点帮我写日报" })
                if (ReminderEngine.SubmitLabel(s) != "核对计划")
                    throw new Exception("定期委托应先展示计划，不能当成普通消息直接发送：" + s);
            if (ReminderEngine.SubmitLabel("自动任务") != "查看" ||
                ReminderEngine.SubmitLabel("每天早上九点我都很困，怎么办？") != "发送" ||
                ReminderEngine.SubmitLabel("明天九点提醒我开会") != "设提醒")
                throw new Exception("自动任务与普通提问或本机提醒混淆");
            if (ReminderEngine.SubmitLabel("每天早上九点写日报有必要吗？") != "发送" ||
                ReminderEngine.SubmitLabel("每天早上九点整理日报的方法有哪些") != "发送")
                throw new Exception("普通问题被识别成了计划");
            RoutineItemDto t;
            if (!ReminderEngine.TryRoutineRequest("请每周五下午五点帮我整理周报", out t) ||
                t == null || t.At != "17:00" || t.DayMask != 32 || t.Prompt != "整理周报")
                throw new Exception("周五的负责人、时间或委托内容错误");
            DateTime friday = new DateTime(2026, 12, 25, 17, 0, 0);
            if (RoutineSchedule.Next(t, friday) != friday.AddDays(7) ||
                RoutineSchedule.Next(t, friday.AddMinutes(-1)) != friday)
                throw new Exception("定时任务过点后应安排下一次");
            t.Enabled = false;
            if (RoutineSchedule.Next(t, friday).HasValue) throw new Exception("暂停后不能显示下次执行");
            if (!ReminderEngine.TryRoutineRequest("每周一、三、五 08:45 给我一份晨报", out t) || t.DayMask != 42 ||
                !ReminderEngine.TryRoutineRequest("工作日 09:30 汇总今天待办", out t) || t.DayMask != 62 ||
                !ReminderEngine.TryRoutineRequest("每天早上九点半给我一份产品简报", out t) || t.At != "09:30" || t.DayMask != 127)
                throw new Exception("周期或时间识别错误");
            if (!ReminderEngine.TryRoutineRequest("每天 25:70 生成日报", out t) || t.At.Length != 0 ||
                ReminderEngine.TryRoutineRequest("每天九点提醒我吃药", out t) ||
                ReminderEngine.TryRoutineRequest("请解释每天九点生成日报的意思", out t))
                throw new Exception("有歧义的计划不应直接执行");
        }

        static void TaskBubble()
        {
            using (VoiceBubbleWindow bubble = new VoiceBubbleWindow())
            {
                int viewed = 0, interrupted = 0;
                bubble.RequestExpandChat += delegate { interrupted++; };
                bubble.RequestStopVoice += delegate { interrupted++; };
                Rectangle screen = Screen.PrimaryScreen.WorkingArea;
                Point[] anchors = { new Point(screen.Right - 8, screen.Bottom - 5),
                    new Point(screen.Left + screen.Width / 2, screen.Top + screen.Height / 2) };
                foreach (Point anchor in anchors)
                {
                    bubble.ShowRoutine(anchor, "周五摘要", "已有新结果", delegate { viewed++; });
                    if (!bubble.Visible || !bubble.IsRoutine || Field<System.Windows.Forms.Timer>(bubble, "animTimer").Enabled ||
                        !Field<System.Windows.Forms.Timer>(bubble, "hideTimer").Enabled || !screen.Contains(bubble.Bounds))
                        throw new Exception("任务气泡越界或在持续重绘");
                    Rectangle target = Field<Rectangle>(bubble, viewed == 0 ? "rExpand" : "rStop");
                    MouseEventArgs click = new MouseEventArgs(MouseButtons.Left, 1, target.Left + 3, target.Top + 3, 0);
                    Call(bubble, "OnMouseDown", click);
                    Call(bubble, "OnMouseUp", click);
                    if (viewed != 1 || interrupted != 0 || bubble.Visible || bubble.IsRoutine)
                        throw new Exception("查看结果或关闭任务误触语音");
                }
            }
        }

        static void CheckTaskBounds(AutomaticTaskForm form)
        {
            foreach (System.Windows.Forms.Control c in form.Controls)
            {
                if (!form.ClientRectangle.Contains(c.Bounds)) throw new Exception("自动任务按钮越界 " + c.Text);
                foreach (System.Windows.Forms.Control b in form.Controls)
                    if (b != c && b.Bounds.IntersectsWith(c.Bounds))
                        throw new Exception("自动任务控件重叠 " + c.Text + " / " + b.Text);
            }
        }
    }
}
