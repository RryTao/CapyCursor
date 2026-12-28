using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class DesktopPet
    {
        sealed class TaskToast
        {
            internal string Key, Bot, Title, Body;
            internal Action Open;
        }

        readonly List<TaskToast> taskToasts = new List<TaskToast>();
        TaskToast activeTaskToast;

        void OnSnoozeFired(ReminderItem item)
        {
            if (shuttingDown || IsDisposed) return;
            QueueTaskToast("later/" + item.Id, item.Owner, I18n.T("稍后处理", "Later"), TruncateOneLine(item.Label, 17),
                delegate { ReopenNote(item); });
        }

        void ReopenNote(ReminderItem item)
        {
            try
            {
                string text = item.Details;
                if (!string.IsNullOrEmpty(item.NoteId))
                {
                    InboxNote note = DayInbox.List(item.Owner, item.NoteDay).Find(n => n.Id == item.NoteId);
                    if (note == null) { ShowFloatingStatus(I18n.T("这条记录已移除", "This note was removed.")); return; }
                    if (note.Kind == "image")
                    {
                        byte[] png = DayInbox.Picture(note);
                        using (var stream = new System.IO.MemoryStream(png, false))
                        using (Image image = Image.FromStream(stream, false, false))
                            EnsureAiWindow().ReturnToNote(item.Owner, null, png, image);
                        return;
                    }
                    text = note.Text;
                }
                if (!string.IsNullOrWhiteSpace(text)) EnsureAiWindow().ReturnToNote(item.Owner, text, null, null);
            }
            catch { ShowFloatingStatus(I18n.T("暂时无法打开这条记录，请在收集箱查看", "Could not open the note. Check your Inbox.")); }
        }

        void OnTaskNotice(RoutineNotice notice)
        {
            if (IsDisposed || shuttingDown || notice == null) return;
            BeginInvoke((Action)delegate
            {
                if (IsDisposed || shuttingDown) return;
                QueueTaskToast("reply/" + notice.ConversationId, notice.BotId, TruncateOneLine(notice.Title, 13),
                    notice.Detail, delegate
                    {
                        if (!hiveEngine.SelectChat(notice.BotId, notice.ConversationId))
                        { ShowFloatingStatus(I18n.T("原对话暂不可用，请在历史里查看", "Chat unavailable. Check history.")); return; }
                        OpenStudioForLeader(notice.BotId);
                        if (studio != null) studio.LocateReport(notice.ConversationId, notice.MessageId, "");
                    });
            });
        }

        void AlertTaskApproval(AssistantApprovalView approval)
        {
            string id = approval.Id;
            QueueTaskToast("approval/" + id, approval.BotId, I18n.T("自动任务", "Scheduled tasks"), I18n.T("有一步操作等你确认", "Needs approval"),
                delegate { OpenTaskApproval(id); });
        }

        void OpenTaskApproval(string id)
        {
            ForgetTaskToast("approval/" + id);
            AssistantApprovalView pending = hiveEngine.GetPendingApprovals().Find(delegate(AssistantApprovalView a)
                { return a.Id == id; });
            if (pending == null) { ShowFloatingStatus(I18n.T("这项操作已处理", "Already handled")); return; }
            EnsureApprovalWindow().ShowApproval(pending);
        }

        void ForgetTaskToast(string key)
        {
            taskToasts.RemoveAll(delegate(TaskToast t) { return t.Key == key; });
            if (activeTaskToast == null || activeTaskToast.Key != key) return;
            if (voiceBubble != null && !voiceBubble.IsDisposed && voiceBubble.IsRoutine) voiceBubble.HideQuietly();
            activeTaskToast = null;
        }

        // 同段对话在全屏期间只留最新一条。正文只在原对话中展示。
        void QueueTaskToast(string key, string bot, string title, string body, Action view)
        {
            if (shuttingDown || IsDisposed) return;
            taskToasts.RemoveAll(delegate(TaskToast t) { return t.Key == key; });
            if (taskToasts.Count >= 12) taskToasts.RemoveAt(0);
            taskToasts.Add(new TaskToast { Key = key, Bot = bot, Title = title, Body = body, Open = view });
            DeliverTaskToast();
        }

        void DeferTaskToast()
        {
            if (activeTaskToast == null) return;
            if (voiceBubble != null && !voiceBubble.IsDisposed && voiceBubble.IsRoutine)
            {
                voiceBubble.HideQuietly();
                if (!taskToasts.Exists(delegate(TaskToast t) { return t.Key == activeTaskToast.Key; }))
                    taskToasts.Insert(0, activeTaskToast);
            }
            activeTaskToast = null;
        }

        void DeliverTaskToast()
        {
            bool visibleBubble = voiceBubble != null && !voiceBubble.IsDisposed && voiceBubble.Visible;
            if (!visibleBubble || !voiceBubble.IsRoutine) activeTaskToast = null;
            if (bossHidden || settings.Paused || mainCovered || dockCovered || !coveringBounds.IsEmpty ||
                scurryActive || stayPutMouseDown || activeSnip != null || shuttingDown)
            { DeferTaskToast(); return; }
            if (taskToasts.Count == 0 || visibleBubble || voiceEngine.IsListening || voiceEngine.IsSpeaking || voiceDirectActive ||
                TactileModalForm.DialogOpen || (dictation != null && !dictation.IsDisposed)) return;
            bool atEdge = settings.FollowMode == (int)PetFollowMode.EdgeOnly || !Visible;
            if (atEdge && (edgeDockTrayHidden || edgeDock == null || edgeDock.IsDisposed || !edgeDock.Visible)) return;
            if (!ForegroundCoverage().IsEmpty) return;
            TaskToast item = taskToasts[0];
            Point anchor = atEdge ? edgeDock.GetSlotEntryPoint(string.IsNullOrEmpty(item.Bot) ? hiveEngine.ActiveBotId : item.Bot)
                : GetVoiceBubbleAnchor();
            taskToasts.RemoveAt(0);
            activeTaskToast = item;
            if (statusToastTimer != null) statusToastTimer.Stop();
            if (petSpeech != null && !petSpeech.IsDisposed) petSpeech.Dismiss();
            EnsureVoiceBubble().ShowRoutine(anchor, item.Title, item.Body, delegate
            {
                activeTaskToast = null;
                if (!shuttingDown && !bossHidden && item.Open != null) item.Open();
            });
        }
    }
}
