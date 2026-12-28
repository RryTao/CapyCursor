using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed class ConversationEntry
    {
        internal string Id, BotId, Updated;
        string label;
        internal string Label
        {
            get { return string.IsNullOrWhiteSpace(label) || label == "新对话" || label == "New chat" ? I18n.T("新对话", "New chat") : label; }
            set { label = value; }
        }
    }

    internal static class ConversationAnswer
    {
        // 通知指向当时的报告。清单则从最近一次无人值守的委托找起，避免跳到后续手动问答。
        internal static string FindReport(List<AssistantMessageView> messages, string messageId, string prompt, string lastRunAt = "")
        {
            if (messages == null) return "";
            if (!string.IsNullOrEmpty(messageId))
                return messages.Exists(delegate(AssistantMessageView m) { return m.Id == messageId; }) ? messageId : "";
            if (string.IsNullOrWhiteSpace(prompt)) return "";
            int index = -1;
            // 触发时间与委托消息在同一次本地提交时写入。记录不在已加载的历史中时，不跳到别的同名任务。
            double closest = 60;
            string request = prompt.Trim();
            for (int i = messages.Count - 1; i >= 0; i--)
            {
                AssistantMessageView m = messages[i];
                if (m.Role != "user" || !m.Automatic || !ReportInput.Matches(request, m.Text)) continue;
                if (string.IsNullOrEmpty(lastRunAt)) { index = i; break; }
                double gap = RoutineSchedule.SecondsApart(lastRunAt, m.CreatedAt);
                if (gap < closest) { index = i; closest = gap; }
            }
            if (index < 0) return "";
            for (int i = index + 1; i < messages.Count && messages[i].Role != "user"; i++)
                if (messages[i].Role == "assistant" && !string.IsNullOrWhiteSpace(messages[i].Text)) return messages[i].Id;
            return messages[index].Id;
        }

        // 同一轮可能有多条助手消息。只合并最后一条用户消息之后、指定结束消息之前的正文。
        internal static string ReadTurn(List<AssistantMessageView> messages, string through)
        {
            int last = messages.FindLastIndex(delegate(AssistantMessageView m) { return m.Id == through; });
            if (last < 0 || messages[last].Role != "assistant") return "";
            int start = last;
            while (start > 0 && messages[start - 1].Role == "assistant" &&
                messages[start - 1].ConversationId == messages[last].ConversationId) start--;
            List<string> parts = new List<string>();
            for (int i = start; i <= last; i++)
                if (!string.IsNullOrWhiteSpace(messages[i].Text))
                    parts.Add(AiPopupWindow.FormatReadableMarkdown(messages[i].Text.Trim()));
            return string.Join("\r\n", parts.ToArray());
        }
    }

    // 消息可能还在准备附件。发送前允许取消，已提交的由确认回调按原会话停止。
    internal sealed class MessageDispatch
    {
        readonly object gate = new object();
        volatile bool stopRequested;
        Action onStop;

        public void CheckPending()
        {
            if (stopRequested) throw new OperationCanceledException(I18n.T("已取消发送", "Send canceled."));
        }

        // 界面请求停止和后台确认接收可以任意先后发生。只发一次停止指令，不等待窗口重绘。
        public void RequestStop()
        {
            Action stop;
            lock (gate)
            {
                if (stopRequested) return;
                stopRequested = true;
                stop = onStop;
                onStop = null;
            }
            if (stop != null) stop();
        }

        public void OnAccepted(Action stop)
        {
            lock (gate)
            {
                if (!stopRequested) { onStop = stop; return; }
            }
            stop();
        }
    }

    internal sealed partial class HiveEngineHost
    {
        // 发送要经历附件准备、引擎接收、分段回复。三处入口共用这个状态，互不抢收上一轮答复。
        readonly Dictionary<string, object> submittingBots = new Dictionary<string, object>(StringComparer.Ordinal);
        readonly HashSet<string> startedTurns = new HashSet<string>(StringComparer.Ordinal);
        internal static string BusyDraftHint { get { return I18n.T("此对话正在回复，草稿已保留，请稍后再发", "Still replying. Your draft is safe."); } }

        internal bool IsConversationBusy(string bot, string cid)
        {
            lock (stateLock)
                return (!string.IsNullOrEmpty(bot) && submittingBots.ContainsKey(bot)) ||
                    (!string.IsNullOrEmpty(cid) && activeTurnConvs.Contains(cid));
        }

        void EndSubmission(string bot, object token)
        {
            lock (stateLock)
            {
                object current;
                if (submittingBots.TryGetValue(bot, out current) && current == token) submittingBots.Remove(bot);
            }
        }

        // 只缓存元数据，不为列出历史而加载每段对话的全文。
        readonly Dictionary<string, ConversationEntry> knownChats = new Dictionary<string, ConversationEntry>(StringComparer.Ordinal);

        void RememberChatLocked(JsonValue value)
        {
            string id = value.GetString("id"), bot = value.GetString("botId");
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(bot)) return;
            if (value.GetBool("archived", false) || value.GetString("purpose", "chat") != "chat")
            { knownChats.Remove(id); return; }
            knownChats[id] = new ConversationEntry
            {
                Id = id, BotId = bot, Label = value.GetString("title", I18n.T("新对话", "New chat")),
                Updated = value.GetString("updatedAt", value.GetString("createdAt"))
            };
        }

        internal string CurrentChat(string bot)
        {
            string cid;
            lock (stateLock) return !string.IsNullOrEmpty(bot) && botToConv.TryGetValue(bot, out cid) ? cid : "";
        }

        internal List<ConversationEntry> GetChats(string bot)
        {
            List<ConversationEntry> entries = new List<ConversationEntry>();
            lock (stateLock)
                foreach (ConversationEntry item in knownChats.Values)
                    if (item.BotId == bot) entries.Add(item);
            entries.Sort(delegate(ConversationEntry a, ConversationEntry b) {
                return string.CompareOrdinal(b.Updated, a.Updated);
            });
            return entries;
        }

        internal bool SelectChat(string bot, string id)
        {
            lock (stateLock)
            {
                ConversationEntry entry;
                if (!ready || !knownChats.TryGetValue(id, out entry) || entry.BotId != bot || !allBots.ContainsKey(bot))
                    return false;
                RegisterConvLocked(bot, id, true, true);
                if (activeBotId == bot) activeConversationId = id;
            }
            ScheduleEmit(true, false);
            return true;
        }
    }

    internal sealed partial class StudioWindow
    {
        string reportConversation, reportMessage, reportPrompt, reportRun;

        internal void LocateReport(string conversationId, string messageId, string prompt, string lastRunAt = "")
        {
            if (selectedConvId != conversationId || string.IsNullOrEmpty(conversationId)) return;
            reportConversation = conversationId;
            reportMessage = messageId;
            reportPrompt = prompt;
            reportRun = lastRunAt;
            if (!chatLoading)
            {
                RebuildChatLayouts();
                RevealReport();
                InvalidateChatStreamRegion();
            }
        }

        void RevealReport()
        {
            if (string.IsNullOrEmpty(reportConversation) || selectedConvId != reportConversation) return;
            string id = ConversationAnswer.FindReport(GetCurrentChatMessages(), reportMessage, reportPrompt, reportRun);
            reportConversation = reportMessage = reportPrompt = reportRun = null;
            ChatBubbleLayout layout = FindChatLayoutByMsgId(id);
            if (layout != null) chatScroll.SetOffsetImmediate(Math.Max(0, layout.Top - S(12)));
            else SetComposerHint(I18n.T("已打开原对话，暂时没有找到对应的报告", "Chat opened. The report could not be found."), false);
        }

        void ShowScheduledConversation(RoutineItemDto task)
        {
            if (task.PendingApprovalId.Length > 0)
            {
                if (RequestTaskApproval != null) RequestTaskApproval(task.PendingApprovalId);
                return;
            }
            OpenForLeader(task.BotId);
            LocateReport(task.ConversationId, "", task.Prompt, task.Running ? "" : task.LastRunAt);
        }

        void ShowChatHistory()
        {
            string bot = selectedLeaderId;
            if (hiveEngine == null || !hiveEngine.IsReady || string.IsNullOrEmpty(bot))
            { SetComposerHint(I18n.T("助手连接后可查看历史", "Connect to view history."), false); return; }
            List<ConversationEntry> list = hiveEngine.GetChats(bot);
            if (list.Count == 0) { SetComposerHint(I18n.T("还没有对话记录", "No chats yet."), false); return; }
            List<TactileMenuItem> menu = new List<TactileMenuItem>();
            menu.Add(TactileMenuItem.Header(I18n.T("对话历史  ·  ", "Chat history · ") + list.Count + I18n.T(" 段", list.Count == 1 ? " chat" : " chats")));
            foreach (ConversationEntry row in list)
            {
                string id = row.Id;
                string title = row.Label;
                List<AssistantMessageView> known;
                if (chatCache.TryGetValue(id, out known) && (string.IsNullOrWhiteSpace(title) || title == "新对话" || title == "New chat"))
                {
                    AssistantMessageView first = known.Find(delegate(AssistantMessageView m) {
                        return m.Role == "user" && !string.IsNullOrWhiteSpace(m.Text);
                    });
                    if (first != null) title = first.Text;
                }
                if (string.IsNullOrWhiteSpace(title) || title == "新对话" || title == "New chat") title = I18n.T("新对话", "New chat");
                DateTime when;
                string hint = DateTime.TryParse(row.Updated, out when) ? when.ToLocalTime().ToString("yy/MM/dd HH:mm") : "";
                if (drafts.Exists(delegate(ChatDraft d) { return d.Bot == bot && d.Conversation == id; }))
                    title = I18n.T("〔草稿〕", " [Draft] ") + title;
                menu.Add(TactileMenuItem.Action(TruncateInline(title, 21), delegate
                {
                    if (selectedLeaderId != bot || id == selectedConvId || activeTab != 0) return;
                    if (IsSelectedLeaderBusy() || openingConversations.Contains(bot))
                    { SetComposerHint(I18n.T("请等当前回复结束，或先停止回复", "Wait for the reply or stop it first."), false); return; }
                    if (!hiveEngine.SelectChat(bot, id))
                    { SetComposerHint(I18n.T("这段对话已不可用，请刷新后再试", "Chat unavailable. Refresh and try again."), true); return; }
                    SelectLeaderById(bot);
                    chatInput.Focus();
                }, isChecked: id == selectedConvId, rightHint: hint));
            }
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(rHistory), menu, pal, uiScale, S(396));
        }
    }
}
