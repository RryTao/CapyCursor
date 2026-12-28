using System;
using System.Collections.Generic;

namespace CapyCursor
{
    internal enum TaskChange { Save, Run, Remove }

    internal sealed class RoutineNotice
    {
        internal string BotId, ConversationId, Title, MessageId, Detail;
        internal bool Demo, Success;
    }

    internal sealed partial class HiveEngineHost
    {
        readonly object routineEditLock = new object();
        readonly Dictionary<string, AutomaticTurn> automaticTurns = new Dictionary<string, AutomaticTurn>();
        internal event Action<RoutineNotice> TaskNotice;

        List<RoutineItemDto> ReadTasks(string bot)
        {
            JsonValue payload = JsonValue.Object();
            if (!string.IsNullOrEmpty(bot)) payload.Set("botId", bot);
            JsonValue data = InvokeSync("routine.list", payload, 12000);
            if (data == null || data.Kind != JsonKind.Array || data.ArrVal == null)
                throw new Exception(I18n.T("未能读取计划，请刷新后重试", "Could not load tasks. Refresh and try again."));
            List<RoutineItemDto> tasks = new List<RoutineItemDto>();
            foreach (JsonValue raw in data.ArrVal)
            {
                RoutineItemDto t = ParseRoutineItem(raw);
                if (t == null || t.Id.Length == 0 || (!string.IsNullOrEmpty(bot) && t.BotId != bot)) continue;
                tasks.Add(t);
            }
            lock (stateLock)
            {
                foreach (KeyValuePair<string, AutomaticTurn> pair in automaticTurns)
                {
                    RoutineItemDto t = MatchTurn(tasks, pair.Key, pair.Value);
                    if (t == null) continue;
                    t.Running = true;
                    foreach (AssistantApprovalView approval in pendingApprovals.Values)
                        if (approval.Automatic && approval.ConversationId == pair.Key)
                        { t.PendingApprovalId = approval.Id; break; }
                }
            }
            return tasks;
        }

        internal void LoadTasksAsync(string bot, Action<List<RoutineItemDto>, string> callback)
        {
            QueueReady(I18n.T("助理连接中，稍后再试", "Connecting. Try again shortly."), delegate { SafeInvoke(callback, ReadTasks((bot ?? "").Trim()), ""); },
                delegate(string error) { SafeInvoke(callback, null, error); });
        }

        static bool SamePlan(RoutineItemDto a, RoutineItemDto b)
        {
            return a != null && b != null && a.BotId == b.BotId && a.ConversationId == b.ConversationId &&
                a.Id == b.Id && a.Title == b.Title && a.Enabled == b.Enabled && a.Advanced == b.Advanced &&
                a.DayMask == b.DayMask && a.At == b.At && a.Sources == b.Sources && a.Prompt == b.Prompt &&
                a.ScheduleText == b.ScheduleText;
        }

        // 先重读，防止把已删除的旧编号当成新增，或用过期的窗口覆盖另一个入口的修改。
        internal void ChangeTaskAsync(RoutineItemDto original, RoutineItemDto draft, TaskChange action, Action<bool, string> callback)
        {
            RoutineItemDto before = original == null ? null : original.Copy();
            RoutineItemDto next = draft == null ? null : draft.Copy();
            RunBoolAsync(true, I18n.T("助理连接中，稍后再试", "Connecting. Try again shortly."), delegate
            {
                string bot = before != null ? before.BotId : next != null ? next.BotId : "";
                if (string.IsNullOrEmpty(bot)) throw new Exception(I18n.T("请先选择一个助手", "Select an assistant first."));
                lock (routineEditLock)
                {
                    List<RoutineItemDto> tasks = ReadTasks(bot);
                    if (before != null)
                    {
                        RoutineItemDto current = tasks.Find(delegate(RoutineItemDto t) { return t.Id == before.Id; });
                        if (!SamePlan(current, before)) throw new Exception(I18n.T("计划已变更，请刷新后重试", "Task changed. Refresh and try again."));
                        if (action == TaskChange.Run && current.LastRunAt != before.LastRunAt)
                            throw new Exception(I18n.T("计划已执行过，请刷新并核对最新记录", "Already run. Refresh to check the latest status."));
                    }
                    if (action == TaskChange.Save) return SaveTask(bot, tasks, before, next);
                    if (before == null) throw new Exception(I18n.T("请先选择一项任务", "Select a task first."));
                    JsonValue payload = JsonValue.Object().Set("id", before.Id);
                    if (action == TaskChange.Remove)
                    {
                        JsonValue removed = InvokeSync("routine.remove", payload, 12000);
                        if (removed == null || !removed.GetBool("ok", false)) throw new Exception(I18n.T("未能删除，请刷新核对", "Could not delete. Refresh to check."));
                        return I18n.T("已删除计划，保留了原对话", "Task deleted. Chat kept.");
                    }
                    if (before.Advanced) throw new Exception(I18n.T("请在原工作流中执行这项任务", "Run it in the original workflow."));
                    if (IsConversationBusy(bot, before.ConversationId)) throw new Exception(I18n.T("该对话正在处理其他内容，请稍后再试", "This chat is busy. Try again shortly."));
                    if (!TaskTargetAvailable(bot, before.ConversationId)) throw new Exception(I18n.T("原对话已不可用，请核对接收助手", "Chat unavailable. Check the recipient."));
                    return RunTaskNow(before.Id);
                }
            }, callback);
        }

        string RunTaskNow(string id)
        {
            JsonValue res = InvokeSync("routine.runNow", JsonValue.Object().Set("id", id), 20000);
            if (res == null || !res.GetBool("ok", false))
                throw new Exception(res == null ? I18n.T("未收到执行结果", "No result received.") : res.GetString("error", I18n.T("未能安排执行", "Could not schedule the task.")));
            return res.GetString("conversationId");
        }

        internal void RunMissedTaskAsync(MissedRoutineView missed, Action<bool, string> callback)
        {
            RunBoolAsync(missed != null && missed.Plan != null, I18n.T("找不到计划", "Task not found."), delegate
            {
                lock (routineEditLock)
                {
                    RoutineItemDto current = ReadTasks(missed.BotId).Find(delegate(RoutineItemDto t) { return t.Id == missed.RoutineId; });
                    if (!SamePlan(current, missed.Plan) || !current.Enabled || current.LastRunAt != missed.Plan.LastRunAt ||
                        !TaskTargetAvailable(current.BotId, current.ConversationId) || IsConversationBusy(current.BotId, current.ConversationId))
                        throw new Exception(I18n.T("此计划已变化或对话正忙，未重复补做", "Task changed or chat busy. Skipped the catch-up run."));
                    if (current.Sources == 0) return RunTaskNow(current.Id);
                    DateTimeOffset expected;
                    if (!DateTimeOffset.TryParse(missed.LastExpectedAt, out expected))
                        throw new Exception(I18n.T("无法确认漏跑日期，请核对当天材料", "Run date unknown. Check your notes."));
                    lock (stateLock) { catchUpReportId = current.Id; catchUpReportDay = expected.LocalDateTime.Date; }
                    try { return RunTaskNow(current.Id); }
                    finally { lock (stateLock) catchUpReportId = ""; }
                }
            }, callback);
        }

        bool TaskTargetAvailable(string bot, string cid)
        {
            lock (stateLock)
            {
                ConversationEntry chat;
                return allBots.ContainsKey(bot) && (string.IsNullOrEmpty(cid) ||
                    (knownChats.TryGetValue(cid, out chat) && chat.BotId == bot));
            }
        }

        string SaveTask(string bot, List<RoutineItemDto> tasks, RoutineItemDto before, RoutineItemDto next)
        {
            if (next == null || next.Advanced || (before != null && before.Advanced) ||
                next.Id != (before == null ? "" : before.Id) || next.BotId != bot ||
                (before != null && next.ConversationId != before.ConversationId))
                throw new Exception(I18n.T("任务类型或所属对话已变化，请重新打开", "Task or chat changed. Reopen to check."));
            next.At = RoutineSchedule.NormalizeTime(next.At);
            next.Title = next.Title.Trim();
            next.Prompt = next.Prompt.Trim();
            if (next.DayMask <= 0 || next.DayMask > 127 || next.At.Length == 0)
                throw new Exception(I18n.T("请选择重复日期，并用 09:30 这样的格式填写时间", "Choose repeat days and enter a time like 09:30."));
            if (next.Title.Length == 0 || next.Prompt.Length == 0) throw new Exception(I18n.T("请写下任务名称和交付要求", "Enter a name and instructions."));
            if (next.Enabled && !TaskTargetAvailable(bot, next.ConversationId)) throw new Exception(I18n.T("原对话已不可用，请重新选择", "Original chat unavailable. Choose another."));
            if (before == null && string.IsNullOrEmpty(next.ConversationId))
                next.ConversationId = EnsureConversationForSpecificBotSync(bot);
            foreach (RoutineItemDto t in tasks)
                if (!t.Advanced && t.Id != next.Id && t.ConversationId == next.ConversationId &&
                    (t.DayMask & next.DayMask) != 0 && t.At == next.At && t.Prompt == next.Prompt)
                    throw new Exception(I18n.T("已有相同时间和内容的任务，请在列表里查看", "A matching task already exists. Check the list."));
            JsonValue days = JsonValue.Array();
            if (next.DayMask != 127)
                for (int i = 0; i < 7; i++) if ((next.DayMask & (1 << i)) != 0) days.Add(JsonValue.FromNumber(i));
            JsonValue plan = JsonValue.Object().Set("botId", bot).Set("title", next.Title).Set("prompt", next.Prompt)
                .Set("at", next.At).Set("weekdays", days).Set("enabled", next.Enabled);
            if (next.Sources != 0)
            {
                string ticket = ReportInput.Seal(next);
                JsonValue support = InvokeSync("routine.capyReply", JsonValue.Object().Set("probe", true), 5000);
                if (support == null || support.GetInt("version", 0) != 1) throw new Exception(I18n.T("请使用配套的新版引擎保存日报", "Use the matching engine to save reports."));
                plan.Set("capyDaily", ticket);
            }
            else if (before != null && before.Sources != 0) plan.Set("capyDaily", "");
            if (before != null) plan.Set("id", next.Id);
            if (!string.IsNullOrEmpty(next.ConversationId)) plan.Set("conversationId", next.ConversationId);
            RoutineItemDto saved = ParseRoutineItem(InvokeSync("routine.save", JsonValue.Object().Set("routine", plan), 12000));
            if (saved == null || saved.Id.Length == 0 || saved.BotId != bot || saved.Sources != next.Sources || (before != null && saved.Id != before.Id))
                throw new Exception(I18n.T("没有收到保存确认，请先刷新核对", "Save not confirmed. Refresh to check."));
            DateTime? due = RoutineSchedule.Next(saved, DateTime.Now);
            return due.HasValue ? I18n.T("已安排，下次 ", "Scheduled · Next ") + ReminderEngine.DescribeTime(due.Value) : I18n.T("已保存，当前暂停", "Saved · Paused");
        }

        sealed class AutomaticTurn
        {
            internal string BotId, Prompt, Started, OutputId, ShortAnswer;
            internal bool Demo, Declined;
        }

        // 引擎的无人值守消息没有计划编号。同一对话同一内容分时执行时，用触发时间区分。
        static RoutineItemDto MatchTurn(List<RoutineItemDto> tasks, string cid, AutomaticTurn turn)
        {
            RoutineItemDto best = null;
            double distance = double.MaxValue;
            foreach (RoutineItemDto t in tasks)
            {
                if (t.Advanced || t.BotId != turn.BotId || !ReportInput.Matches(t.Prompt, turn.Prompt) ||
                    (t.ConversationId.Length > 0 && t.ConversationId != cid)) continue;
                double gap = RoutineSchedule.SecondsApart(t.LastRunAt, turn.Started);
                if (best == null || gap < distance || (gap == distance && t.ConversationId == cid))
                { best = t; distance = gap; }
            }
            return best;
        }

        internal bool IsAutomaticTurn(string cid)
        {
            lock (stateLock) return !string.IsNullOrEmpty(cid) && automaticTurns.ContainsKey(cid);
        }

        void TrackAutomaticTurn(AssistantMessageView message, JsonValue raw)
        {
            string cid = message.ConversationId;
            if (string.IsNullOrEmpty(cid)) return;
            lock (stateLock)
            {
                // 引擎显式标记无人值守的消息。同样措辞的手动提问、转发或内部事件不触发。
                if (message.Role == "user")
                {
                    if (!message.Automatic || raw.GetObject("forwardedFrom") != null || string.IsNullOrEmpty(message.BotId))
                    { automaticTurns.Remove(cid); return; }
                    automaticTurns[cid] = new AutomaticTurn {
                        BotId = message.BotId, Prompt = message.Text.Trim(), Started = message.CreatedAt, Demo = demoMode
                    };
                }
                else if (message.Role == "assistant")
                {
                    AutomaticTurn pending;
                    if (automaticTurns.TryGetValue(cid, out pending) && message.Status == "done" &&
                        (!string.IsNullOrWhiteSpace(message.Text) || message.ArtifactTitles.Count != 0))
                    {
                        pending.OutputId = message.Id;
                        pending.ShortAnswer = message.ArtifactTitles.Count == 0 && message.Text.Length < 32 ? message.Text : null;
                    }
                }
            }
        }

        void FinishAutomaticTurn(string cid, string mid, string status, bool warning)
        {
            AutomaticTurn pending;
            lock (stateLock)
            {
                if (!automaticTurns.TryGetValue(cid, out pending)) return;
                automaticTurns.Remove(cid);
            }
            if (TaskNotice == null) return;
            // 仅在无人值守的一轮结束后读取一次元数据。通知不携带正文、附件或原始报错。
            LoadTasksAsync(pending.BotId, delegate(List<RoutineItemDto> tasks, string error)
            {
                if (tasks == null) return;
                RoutineItemDto match = MatchTurn(tasks, cid, pending);
                if (match == null) return;
                bool ok = status == "done" && !string.IsNullOrEmpty(pending.OutputId) && pending.OutputId == mid &&
                    !warning && !pending.Demo && !pending.Declined;
                if (ok && RoutineSchedule.SilentUpdate(match, pending.ShortAnswer)) return;
                SafeInvoke(TaskNotice, new RoutineNotice {
                    BotId = pending.BotId, ConversationId = cid, Title = match.Title, MessageId = mid,
                    Success = ok, Demo = pending.Demo,
                    Detail = pending.Declined ? I18n.T("已拒绝操作，请核对回复", "Denied. Review reply.") :
                        status == "error" ? I18n.T("执行遇到问题", "Run failed") : status != "done" ? I18n.T("任务已停止", "Task stopped") :
                        pending.Demo ? I18n.T("演示回复 · 请连接模型", "Demo · Connect AI") : ok ? I18n.T("已有新结果", "Result ready") : I18n.T("请核对回复", "Check reply")
                });
            });
        }
    }
}
