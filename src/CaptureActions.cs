using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static class CaptureActions
    {
        internal static string Collect(string owner, string text, byte[] image, bool report)
        {
            try
            {
                if (image != null)
                    return DayInbox.AddPicture(owner, image) ? I18n.T("截图已存到本机，可在今日收集箱核对文字", "Saved locally. Check the text in Inbox.") : I18n.T("今日收集箱中已有这张截图", "This screenshot is already in Inbox.");
                if (string.IsNullOrWhiteSpace(text)) return I18n.T("请先选择要收集的内容", "Choose something to save first.");
                if (text.Trim().Length > DayInbox.Limit) return I18n.T("每条最多收集 16000 字，请先精简内容", "Shorten to 16,000 characters per note.");
                string label = report ? I18n.T("日报素材", "daily report") : I18n.T("今日收集箱", "Inbox");
                return DayInbox.Add(owner, text, report) ? I18n.T("已加入", "Added to ") + label + I18n.T("，可在工作台查看", ". Open Studio to view.") : label + I18n.T("中已有这条内容", " already contains this note.");
            }
            catch { return I18n.T("暂时无法保存，已保留原内容", "Could not save. Original kept."); }
        }

        internal static List<TactileMenuItem> Menu(string owner, string text, byte[] image, ReminderEngine reminders,
            Action<string> feedback, Action open)
        {
            var items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Action(image == null ? I18n.T("收进今日收集箱", "Save to Inbox") : I18n.T("收集原图到本机", "Save image locally"),
                delegate { feedback(Collect(owner, text, image, false)); }));
            if (image == null) items.Add(TactileMenuItem.Action(I18n.T("加入日报", "Add to daily report"), delegate { feedback(Collect(owner, text, null, true)); }));
            items.Add(TactileMenuItem.Submenu(I18n.T("稍后处理", "Later"), QuickNote.Later(delegate(DateTime due)
            {
                if (image == null) { feedback(QuickNote.Schedule(reminders, text, due, owner)); return; }
                try
                {
                    InboxNote saved;
                    DayInbox.AddPicture(owner, image, out saved);
                    feedback(I18n.T("已收集截图，", "Screenshot saved. ") + QuickNote.Schedule(reminders, I18n.T("回看收集的截图", "Review screenshot"), due, owner, saved));
                }
                catch { feedback(I18n.T("未能在本机保存截图，请稍后重试", "Could not save the screenshot. Try again.")); }
            }), isEnabled: reminders != null));
            if (open != null)
            {
                items.Add(TactileMenuItem.Separator());
                items.Add(TactileMenuItem.Action(I18n.T("查看收集箱", "Open Inbox"), open));
            }
            return items;
        }
    }

    internal sealed partial class StudioWindow
    {
        string CollectionOwner(string bot)
        {
            if (!string.IsNullOrEmpty(bot)) return bot;
            if (hiveEngine != null && !string.IsNullOrEmpty(hiveEngine.ActiveBotId)) return hiveEngine.ActiveBotId;
            return settings.ActiveLeaderId ?? "";
        }
        void OpenInbox(string id)
        {
            string result = InboxWindow.Open(this, pal, uiScale, CollectionOwner(id), reminders, hiveEngine, settings.StealthCapture);
            if (result.Length > 0 && activeTab == 0) SetComposerHint(result, false);
        }
        TactileMenuItem CaptureMessage(string text, string id)
        {
            string bot = CollectionOwner(id);
            return TactileMenuItem.Submenu(I18n.T("随手记", "Notes"), CaptureActions.Menu(bot, text, null, reminders,
                delegate(string message) { SetComposerHint(message, false); }, delegate { OpenInbox(bot); }),
                isEnabled: !string.IsNullOrWhiteSpace(text));
        }
    }

    internal sealed partial class AiPopupWindow
    {
        // 气泡已由用户点开。原来的附件和问题作为独立草稿保留，绝不拼到提醒里发送。
        internal void ReturnToNote(string bot, string text, byte[] picture, Image image)
        {
            if (IsDisposed || (CanPresent != null && !CanPresent())) return;
            bool busy = savingKnowledge || openingConversation || hiveBusy || activeReq != null || choosingRegion;
            if (!busy && (string.IsNullOrEmpty(bot) || GetLeaderById(bot) != null) && ChoosePopupTarget(bot))
            {
                if (picture == null && text == attachedText)
                {
                    PresentPopup(!Visible);
                    return;
                }
                bool preserve = HasPopupDraft();
                List<PopupDraft> drafts;
                failedDrafts.TryGetValue(PopupDraftKey, out drafts);
                if (drafts != null && picture == null)
                {
                    PopupDraft same = drafts.Find(d => d.Excerpt == text && string.IsNullOrWhiteSpace(d.Text));
                    if (same != null) { LoadSavedDraft(same); PresentPopup(!Visible); return; }
                }
                if (!preserve || drafts == null || drafts.Count < 4)
                {
                    if (preserve)
                    {
                        KeepPopupDraft(CapturePopupDraft());
                        RestorePopupDraft(null);
                    }
                    if (picture != null) OpenImageFor(bot, picture, image.Size, I18n.T("稍后处理", "Later"), null);
                    else OpenWithDroppedText(bot, text);
                    if (preserve) statusLabel.Text = I18n.T("上一份内容已保留，可从上方草稿找回", "Previous content saved in Drafts.");
                    return;
                }
            }
            // 助手正忙、已被移除或有多份未发的草稿时，仍允许查看、复制原内容。
            PresentPopup(!Visible);
            float scale = TextReview.Fit(this, uiScale);
            if (picture != null)
            {
                using (var preview = new InboxPicture(pal, scale, image, settings.StealthCapture, false))
                    preview.ShowModal(this);
                return;
            }
            using (var preview = new TextReview(pal, scale, I18n.T("稍后处理", "Later"), I18n.T("可先查看或复制，原对话保持不变。", "View or copy here without changing the chat."), text, I18n.T("复制文字", "Copy text"), null, null))
            {
                preview.ValidateContent = value => clipboard != null && clipboard.PutOnSystemClipboard(new ClipItem { Text = value })
                    ? "" : I18n.T("剪贴板正忙，请重试", "Clipboard busy. Try again.");
                preview.ShowModal(this);
            }
        }

        void OpenInbox()
        {
            string bot = GetEffectiveTargetBotId();
            if (string.IsNullOrEmpty(bot)) bot = settings.ActiveLeaderId ?? "";
            string result = InboxWindow.Open(this, pal, uiScale, bot, reminders, hiveEngine, settings.StealthCapture);
            if (result.Length > 0) statusLabel.Text = result;
        }

        List<TactileMenuItem> AttachmentNotes()
        {
            if (attachedText != null) return SelectionMenu();
            string owner = GetEffectiveTargetBotId();
            if (string.IsNullOrEmpty(owner)) owner = settings.ActiveLeaderId ?? "";
            Action<string> feedback = delegate(string value) { statusLabel.Text = value; };
            if (attachedPng != null)
            {
                var items = CaptureActions.Menu(owner, null, attachedPng, reminders, feedback, OpenInbox);
                if (!savePictureBtn.Visible) items.Add(TactileMenuItem.Action(I18n.T("图片另存为", "Save image as"), SavePicture));
                if (!retakeBtn.Visible && RequestScreenSnipWithPrompt != null)
                    items.Add(TactileMenuItem.Action(I18n.T("重新框选", "Retake"), delegate { RequestRegion(null); }));
                return items;
            }
            // 文件只记录显示名称。点击稍后不会在后台重新读取文件或发送附件。
            var labels = new List<string>();
            if (attachedFiles != null)
                foreach (string file in attachedFiles)
                    try { labels.Add(System.IO.Path.GetFileName(file)); } catch { }
            return CaptureActions.Menu(owner, I18n.T("处理文件  ", "Review file  ") + string.Join("、", labels.ToArray()), null, reminders, feedback, OpenInbox);
        }
    }
}
