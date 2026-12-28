using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class StudioWindow
    {
        // 不把草稿、文件路径写入磁盘。退出前可从同一位助理的「更多」找回旧草稿。
        sealed class ChatDraft
        {
            public string Bot, Conversation, Text, Error;
            public string[] Files;
            public ClipboardManager.PastedAttachment Picture;
        }

        readonly List<ChatDraft> drafts = new List<ChatDraft>();
        readonly HashSet<string> openingConversations = new HashSet<string>(StringComparer.Ordinal);
        Rectangle rManageAttachments;
        const int ManageAttachmentsHit = 1027;

        ClipboardManager.PastedAttachment pendingPicture;
        int AttachmentCount { get { return pendingAttachments.Count + (pendingPicture == null ? 0 : 1); } }

        // 贴入的图片只在草稿中保留，排在文件之前，不创建临时文件。
        string AttachmentPath(int index)
        {
            return pendingPicture == null ? pendingAttachments[index] : index == 0 ? null : pendingAttachments[index - 1];
        }

        void PasteIntoChat(ClipboardManager.PastedAttachment pasted)
        {
            if (pasted.Error != null) { SetComposerHint(pasted.Error, true); return; }
            if (pasted.Files != null) { AddPendingAttachments(pasted.Files); return; }
            if (pendingPicture != null) { SetComposerHint(I18n.T("已保留原图，移除后可粘贴新图", "Original kept. Remove it to paste another image."), true); return; }
            if (AttachmentCount >= 8) { SetComposerHint(I18n.T("一次最多 8 项，请先移除一项", "Up to 8 attachments. Remove one first."), true); return; }
            pendingPicture = pasted;
            SetComposerHint(I18n.T("已粘贴图片，点击图片标签可放大", "Image pasted. Click to enlarge."), false);
            RebuildLayout(uiScale);
            chatLayoutDirty = true;
            Invalidate();
            chatInput.Focus();
        }

        void ClearPendingAttachments()
        {
            pendingAttachments.Clear();
            pendingPicture = null;
            rAttachmentChipDel.Clear();
            rAttachmentChips.Clear();
            rManageAttachments = Rectangle.Empty;
        }

        ChatDraft CaptureDraft()
        {
            if (chatInput.TextLength == 0 && AttachmentCount == 0) return null;
            return new ChatDraft { Bot = selectedLeaderId, Conversation = selectedConvId,
                Text = chatInput.Text, Files = pendingAttachments.ToArray(), Picture = pendingPicture };
        }

        void RestoreDraft(ChatDraft draft)
        {
            bool hadFiles = AttachmentCount > 0;
            ClearPendingAttachments();
            if (draft != null) { pendingAttachments.AddRange(draft.Files); pendingPicture = draft.Picture; }
            chatInput.Text = draft == null ? "" : draft.Text;
            chatInput.SelectionStart = chatInput.TextLength;
            if (hadFiles != (AttachmentCount > 0)) RebuildLayout(uiScale);
            SyncChatInputScrollBars();
            bool failed = draft != null && !string.IsNullOrEmpty(draft.Error);
            SetComposerHint(failed ? draft.Error : (draft == null ? "" : I18n.T("已恢复本对话的草稿", "Chat draft restored.")), failed);
            chatLayoutDirty = true;
            Invalidate();
        }

        void SwitchChatTarget(string bot, string conversation)
        {
            conversation = conversation ?? "";
            if (selectedLeaderId == bot && selectedConvId == conversation) return;
            bool firstConversation = string.IsNullOrEmpty(selectedLeaderId) ||
                (selectedLeaderId == bot && string.IsNullOrEmpty(selectedConvId));
            ChatDraft old = CaptureDraft();
            reportConversation = reportMessage = reportPrompt = reportRun = null;
            selectedLeaderId = bot;
            selectedConvId = conversation;
            historyLoadSeq++;
            chatLoading = false;
            if (firstConversation) return;
            if (old != null) drafts.Add(old);
            ChatDraft restore = drafts.FindLast(delegate(ChatDraft d) {
                return d.Bot == bot && d.Conversation == conversation;
            });
            if (restore != null) drafts.Remove(restore);
            RestoreDraft(restore);
            if (restore == null && HasStoredDraft(bot))
                SetComposerHint(I18n.T("旧草稿已保留，可在「更多」中找回", "Previous draft kept under More."), false);
        }

        bool HasStoredDraft(string bot)
        {
            return drafts.Exists(delegate(ChatDraft d) { return d.Bot == bot; });
        }

        void RecoverFailedSend(ChatDraft sent, string error)
        {
            sent.Error = I18n.T("未发送 · ", "Not sent · ") + (string.IsNullOrWhiteSpace(error) ? I18n.T("请稍后重试", "Try again shortly.") : error);
            if (selectedLeaderId == sent.Bot && (selectedConvId == sent.Conversation || string.IsNullOrEmpty(sent.Conversation)))
            {
                if (CaptureDraft() == null) { RestoreDraft(sent); return; }
                SetComposerHint(I18n.T("未发送 · 可在「更多」找回原稿", "Not sent · Recover from More."), true);
            }
            drafts.Add(sent);
        }

        void AddDraftMenuItems(List<TactileMenuItem> items, string bot)
        {
            if (!HasStoredDraft(bot)) return;
            items.Add(TactileMenuItem.Header(I18n.T("找回草稿 · 仅本次运行", "Drafts · This session only")));
            for (int i = drafts.Count - 1; i >= 0; i--)
            {
                ChatDraft draft = drafts[i];
                if (draft.Bot != bot) continue;
                string label = TruncateInline(draft.Text.Replace("\r", " ").Replace("\n", " "), 12);
                if (draft.Picture != null) label += I18n.T("  ·  粘贴的图片", "  ·  Pasted image");
                if (draft.Files.Length > 0) label += "  ·  " + draft.Files.Length + I18n.T(" 项附件", " attachments");
                items.Add(TactileMenuItem.Action(I18n.T("恢复 ", "Restore ") + label, delegate
                {
                    if (selectedLeaderId != bot || !drafts.Remove(draft)) return;
                    ChatDraft current = CaptureDraft();
                    if (current != null) drafts.Add(current);
                    RestoreDraft(draft);
                    SetComposerHint(I18n.T("草稿已放入当前对话，请核对后发送", "Draft restored. Check before sending."), false);
                    chatInput.Focus();
                }));
            }
        }

        void RemoveAttachment(string path)
        {
            if (path == null) pendingPicture = null;
            else if (!pendingAttachments.Remove(path)) return;
            rAttachmentChips.Clear();
            rAttachmentChipDel.Clear();
            SetComposerHint("", false);
            RebuildLayout(uiScale);
            chatLayoutDirty = true;
            Invalidate();
        }

        void ManageAttachments()
        {
            string bot = selectedLeaderId, cid = selectedConvId;
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            if (pendingAttachments.Count > 0)
            {
                items.Add(TactileMenuItem.Action(I18n.T("查看本机清单", "View local list"), delegate
                {
                    if (bot != selectedLeaderId || cid != selectedConvId) return;
                    FileListPreview.Open(this, chatInput, pal, uiScale, pendingAttachments.ToArray(),
                        pendingPicture == null ? Size.Empty : pendingPicture.ImageSize);
                }, rightHint: I18n.T("无需模型", "Offline")));
                if (pendingAttachments.Count > 1)
                    items.Add(TactileMenuItem.Action(I18n.T("请助手分类汇总", "Group files with AI"), delegate
                    {
                        if (bot != selectedLeaderId || cid != selectedConvId || pendingAttachments.Count == 0) return;
                        string prompt = AttachmentInfo.OrganizePrompt;
                        if (!chatInput.Text.StartsWith(prompt, StringComparison.Ordinal))
                            chatInput.Text = prompt + (chatInput.TextLength == 0 ? "" : "\r\n" + chatInput.Text);
                        chatInput.SelectionStart = chatInput.TextLength;
                        chatInput.Focus();
                        SetComposerHint(I18n.T("请核对内容，按 Enter 发送", "Check the content. Press Enter to send."), false);
                    }, rightHint: I18n.T("填入提问", "Add prompt")));
            }
            items.Add(TactileMenuItem.Header(I18n.T("点击移除附件，原文件保留", "Click to remove an attachment. Originals stay.")));
            for (int i = 0; i < AttachmentCount; i++)
            {
                string path = AttachmentPath(i);
                if (path == null)
                {
                    ClipboardManager.PastedAttachment picture = pendingPicture;
                    items.Add(TactileMenuItem.Action(I18n.T("1.  粘贴的图片  ", "1.  Pasted image   ") + picture.ImageSize.Width + " × " + picture.ImageSize.Height,
                        delegate { if (bot == selectedLeaderId && cid == selectedConvId && picture == pendingPicture) RemoveAttachment(null); },
                        rightHint: I18n.T("移除", "Remove")));
                    continue;
                }
                AttachmentInfo info = AttachmentInfo.Inspect(path);
                string name = info.Name;
                string hint = info.Detail;
                items.Add(TactileMenuItem.Action((i + 1) + ".  " + name, delegate
                {
                    if (bot == selectedLeaderId && cid == selectedConvId) RemoveAttachment(path);
                }, rightHint: hint));
            }
            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(I18n.T("移除全部附件", "Remove all attachments"), delegate
            {
                if (bot != selectedLeaderId || cid != selectedConvId) return;
                ClearPendingAttachments();
                SetComposerHint("", false);
                RebuildLayout(uiScale);
                chatLayoutDirty = true;
                Invalidate();
            }));
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(rManageAttachments), items, pal, uiScale, S(386));
        }
    }
}
