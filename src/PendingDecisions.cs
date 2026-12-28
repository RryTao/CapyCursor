using System;
using System.Collections.Generic;

namespace CapyCursor
{
    // 仅在界面线程操作。隐藏、稍后处理和已经提交是不同的状态。
    internal sealed partial class DesktopPet
    {
        readonly List<BrowserGateCardPayload> pendingBrowser = new List<BrowserGateCardPayload>();
        bool decidingBrowser, decidingAcceptance;

        void ShowPendingDecisions()
        {
            if (bossHidden || shuttingDown) return;
            List<AssistantApprovalView> approvals = hiveEngine.GetPendingApprovals();
            approvals.RemoveAll(delegate(AssistantApprovalView a) { return a.Automatic; });
            if (approvals.Count > 0 && (approvalWindow == null || approvalWindow.IsDisposed || !approvalWindow.Visible))
                EnsureApprovalWindow().ShowApproval(approvals[0]);
            List<CollaborationCardView> collabs = hiveEngine.GetPendingCollaborations();
            if (collabs.Count > 0 && (collabWindow == null || collabWindow.IsDisposed || !collabWindow.Visible))
                EnsureCollabWindow().ShowCard(collabs[0]);
            ShowPendingAcceptance();
            ShowPendingBrowser();
        }

        void ShowPendingAcceptance()
        {
            if (pendingAcceptances.Count == 0 || bossHidden || shuttingDown || decidingAcceptance) return;
            if (acceptanceWindow != null && !acceptanceWindow.IsDisposed && acceptanceWindow.Visible) return;
            EnsureAcceptanceWindow().ShowCard(pendingAcceptances.Peek());
        }

        void CloseAcceptance(string taskId)
        {
            for (int i = pendingAcceptances.Count; i > 0; i--)
            {
                AcceptanceCardView c = pendingAcceptances.Dequeue();
                if (c.TaskId != taskId) pendingAcceptances.Enqueue(c);
            }
            if (acceptanceWindow != null && !acceptanceWindow.IsDisposed) acceptanceWindow.DismissIfMatches(taskId);
            RefreshTrayMenu();
            ShowPendingAcceptance();
        }

        void OnAcceptanceDecision(string taskId, bool approve, string note)
        {
            if (decidingAcceptance || shuttingDown || string.IsNullOrEmpty(taskId)) return;
            decidingAcceptance = true;
            hiveEngine.DecideTaskOwnerAsync(taskId, approve, note, delegate(bool ok, string msg)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (shuttingDown || IsDisposed) return;
                    decidingAcceptance = false;
                    string message = msg ?? "";
                    if (ok || message.Contains("任务不存在") || message.Contains("不在等用户")) CloseAcceptance(taskId);
                    if (ok && approve) pendingWelcomeDemo = "spin";
                    pendingReminderText = ok ? message : I18n.T("验收未提交", "Review not sent.");
                    ShowFloatingStatus(ok ? message : I18n.T("验收未提交，", "Review not sent. ") + message, 4000);
                    WakeMainLoop();
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    ShowPendingAcceptance();
                });
            });
        }

        void ShowPendingBrowser()
        {
            if (pendingBrowser.Count == 0 || bossHidden || shuttingDown || decidingBrowser) return;
            if (browserGateCard != null && !browserGateCard.IsDisposed && browserGateCard.Visible) return;
            EnsureBrowserGateCard().ShowCard(pendingBrowser[0]);
        }

        void QueueBrowserCard(BrowserGateCardPayload card)
        {
            int pos = pendingBrowser.FindIndex(delegate(BrowserGateCardPayload p) {
                return card.NeedsTakeover ? p.NeedsTakeover && p.BotId == card.BotId : !p.NeedsTakeover;
            });
            if (pos >= 0)
            {
                if (pos == 0 && browserGateCard != null && !browserGateCard.IsDisposed)
                    browserGateCard.DismissIfMatches(pendingBrowser[pos].BotId, pendingBrowser[pos].Host);
                pendingBrowser[pos] = card;
            }
            else pendingBrowser.Add(card);
            RefreshTrayMenu();
            ShowPendingBrowser();
        }

        Action<bool, string> BrowserDecisionCallback()
        {
            BrowserGateCardPayload submitted = pendingBrowser.Count == 0 ? null : pendingBrowser[0];
            decidingBrowser = true;
            return delegate(bool ok, string msg)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    decidingBrowser = false;
                    bool stale = msg == HiveEngineHost.BrowserRequestExpired;
                    if ((ok || stale) && submitted != null) pendingBrowser.Remove(submitted);
                    ShowFloatingStatus(ok || stale ? msg : I18n.T("操作未提交，", "Decision not sent. ") + msg, 3500);
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    ShowPendingBrowser();
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                });
            };
        }
    }
}
