using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class AiPopupWindow
    {
        // 发送失败时，正在写的新内容和上一份草稿都留在原会话，不合并、不重发。
        readonly PillButton savedDraftBtn = new PillButton();
        readonly Dictionary<string, List<PopupDraft>> failedDrafts =
            new Dictionary<string, List<PopupDraft>>(StringComparer.Ordinal);
        PopupDraft pendingPopupDraft;
        string PopupDraftKey { get { return TargetBotId + "\n" + attachedConversationId; } }

        void UpdateDraftButton()
        {
            List<PopupDraft> list;
            bool hasSaved = failedDrafts.TryGetValue(PopupDraftKey, out list) && list.Count > 0;
            savedDraftBtn.Visible = hasSaved;
            if (hasSaved) savedDraftBtn.Text = list.Count == 1 ? I18n.T("找回草稿", "Drafts") : I18n.T("草稿 ", "Drafts ") + list.Count;
        }

        void RecoverPopupDraft(PopupDraft original, string message)
        {
            if (original == null) { statusLabel.Text = message; return; }
            if (!HasPopupDraft())
            {
                RestorePopupDraft(original);
                statusLabel.Text = message;
                return;
            }
            KeepPopupDraft(original);
            statusLabel.Text = I18n.T("原稿已保留，点上方「草稿」找回", "Original saved in Drafts.");
            Invalidate();
        }

        void KeepPopupDraft(PopupDraft original)
        {
            List<PopupDraft> list;
            if (!failedDrafts.TryGetValue(PopupDraftKey, out list))
                failedDrafts[PopupDraftKey] = list = new List<PopupDraft>();
            list.Add(original);
            UpdateDraftButton();
        }

        void SwapFailedPopupDraft()
        {
            if (savingKnowledge || hiveBusy || openingConversation || activeReq != null)
            { statusLabel.Text = I18n.T("请等当前操作完成后再切换草稿", "Wait for the current action to finish before switching."); return; }
            List<PopupDraft> list;
            if (!failedDrafts.TryGetValue(PopupDraftKey, out list) || list.Count == 0) return;
            if (list.Count == 1) { LoadSavedDraft(list[0]); return; }
            List<TactileMenuItem> menu = new List<TactileMenuItem>();
            menu.Add(TactileMenuItem.Header(I18n.T("当前对话草稿 · 仅本次运行", "Drafts in this chat · This session only")));
            for (int i = list.Count - 1; i >= 0; i--)
            {
                PopupDraft draft = list[i];
                string title = (draft.Text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                if (title.Length == 0 && !string.IsNullOrEmpty(draft.Excerpt))
                    title = draft.Excerpt.Replace("\r", " ").Replace("\n", " ").Trim();
                if (title.Length > 18) title = title.Substring(0, char.IsHighSurrogate(title[17]) ? 17 : 18) + "…";
                if (draft.Files != null) title += "  " + draft.Files.Length + I18n.T(" 个文件", draft.Files.Length == 1 ? " file" : " files");
                if (draft.Image != null) title += I18n.T("  截图", "  Screenshot");
                if (!string.IsNullOrEmpty(draft.Excerpt)) title += I18n.T("  选中文字", "  Selection");
                menu.Add(TactileMenuItem.Action(title.Trim(), delegate { LoadSavedDraft(draft); }));
            }
            TactilePopupMenu.ShowBelow(this, savedDraftBtn.RectangleToScreen(savedDraftBtn.ClientRectangle), menu, pal, uiScale, S(320));
        }

        void LoadSavedDraft(PopupDraft draft)
        {
            List<PopupDraft> list;
            if (savingKnowledge || hiveBusy || openingConversation || activeReq != null ||
                !failedDrafts.TryGetValue(PopupDraftKey, out list) || !list.Remove(draft)) return;
            if (HasPopupDraft()) list.Add(CapturePopupDraft());
            if (list.Count == 0) failedDrafts.Remove(PopupDraftKey);
            RestorePopupDraft(draft);
            UpdateDraftButton();
            statusLabel.Text = I18n.T("已恢复草稿，请核对后发送", "Draft restored. Review before sending.");
            inputBox.FocusEnd();
            Invalidate();
        }

        AttachmentInfo[] fileInfo;
        bool savingKnowledge, loadingExcerpt;
        string lastExcerpt, attachmentIssue;

        void ShowAttachmentIssue(string issue)
        {
            attachmentIssue = statusLabel.Text = issue;
        }

        internal enum AttachmentNotice { None, FirstEight, Folder, FirstEightWithFolder, PendingPicture, AlreadyAttached }

        // 保存提示的类型。切换语言或者切回另一个对话后，提示和操作按钮仍然一致。
        AttachmentNotice attachmentNotice;
        string AttachmentNoticeText()
        {
            if (attachmentNotice == AttachmentNotice.PendingPicture)
                return I18n.T("还有未处理的截图。可点「重新框选」替换当前图片，或先复制、保存后移除。", "A screenshot is pending. Choose Retake or save and remove it.");
            if (attachmentNotice == AttachmentNotice.AlreadyAttached)
                return I18n.T("已保留原附件。请先发送或移除，再添加新内容。", "Original kept. Send or remove it before adding more.");
            string limit = attachmentNotice == AttachmentNotice.FirstEight || attachmentNotice == AttachmentNotice.FirstEightWithFolder
                ? I18n.T("一次最多 8 项，已保留前 8 项。 ", "First 8 items kept. ") : "";
            return attachmentNotice == AttachmentNotice.Folder || attachmentNotice == AttachmentNotice.FirstEightWithFolder
                ? limit + I18n.T("文件夹只发顶层清单，最多 40 项。", "Folders send up to 40 top-level names.") : limit;
        }

        void ResetAttachmentIssue()
        {
            if (attachmentIssue != null && statusLabel.Text == attachmentIssue) statusLabel.Text = "";
            attachmentIssue = null;
        }

        readonly UiTextBox excerptEditor = new UiTextBox
        {
            Multiline = true, BorderStyle = BorderStyle.None, AcceptsReturn = true,
            WordWrap = true, MaxLength = 0, Visible = false, AccessibleName = I18n.T("待发送的摘录，可编辑", "Editable excerpt")
        };

        int excerptLayoutWidth, excerptInset;

        void SyncExcerptEditor()
        {
            bool active = attachedText != null;
            if (!object.ReferenceEquals(lastExcerpt, attachedText))
            {
                loadingExcerpt = true;
                try
                {
                    excerptLayoutWidth = excerptInset = 0;
                    excerptEditor.Text = NormalizeCrlf(attachedText);
                    lastExcerpt = attachedText;
                    excerptEditor.Select(0, 0);
                    excerptEditor.ScrollToCaret();
                }
                finally { loadingExcerpt = false; }
            }
            excerptEditor.ReadOnly = savingKnowledge;
            excerptEditor.Visible = active;
        }

        void OnExcerptEdited(object sender, EventArgs e)
        {
            if (loadingExcerpt || savingKnowledge || attachedText == null) return;
            lastExcerpt = attachedText = excerptEditor.Text;
            contextLabel.Text = I18n.T("编辑后的文字   ·   ", "Edited text   ·   ") + I18n.Characters(attachedText.Length);
            saveCtxBtn.Enabled = !string.IsNullOrWhiteSpace(attachedText);
            if (saveCtxBtn.Enabled) ResetAttachmentIssue();
            foreach (PillButton chip in chipBtns) chip.Enabled = saveCtxBtn.Enabled;
            LayoutExcerptEditor();
        }

        void LayoutExcerptEditor()
        {
            if (attachedText == null) return;
            int available = Math.Max(1, welcomePanel.Height - S(65));
            int height = UiFonts.WholeRows(excerptEditor, available);
            // 把剩余不足一行的空间分给上下两边，避免底部留下半行或头重脚轻。
            int top = S(50) + (available - height) / 2;
            int width = Math.Max(1, welcomePanel.Width - S(46));
            bool reflow = width != excerptLayoutWidth;
            if (reflow) excerptInset = 0;
            excerptEditor.SetBounds(S(24) + excerptInset, top, width - excerptInset * 2, height);
            if (!excerptEditor.IsHandleCreated) return;
            int lines = 1 + excerptEditor.GetLineFromCharIndex(excerptEditor.TextLength);
            int rows = height / UiFonts.LineHeight(excerptEditor);
            excerptEditor.SyncEditorScrollBar(lines > rows);
            if (!reflow) return;
            excerptLayoutWidth = width;
            if (!excerptEditor.Focused && !excerptEditor.Modified && !excerptEditor.CanUndo)
                FitExcerptPunctuation(rows);
        }

        // 只看首屏软换行，不改原文。若缩进约半个汉字能减少行首标点且不增加滚动条，就采用新边距。
        void FitExcerptPunctuation(int rows)
        {
            if (rows < 2 || excerptEditor.TextLength < 2 || excerptEditor.TextLength > 16384) return;
            string text = excerptEditor.Text;
            int before = AwkwardLineBreaks(text, rows);
            if (before == 0) return;
            int dx = S(9);
            Rectangle original = excerptEditor.Bounds;
            if (original.Width < dx * 8) return;
            excerptEditor.Bounds = Rectangle.Inflate(original, -dx, 0);
            int lines = 1 + excerptEditor.GetLineFromCharIndex(excerptEditor.TextLength);
            if ((lines <= rows || excerptEditor.ClientSize.Width < excerptEditor.Width) &&
                AwkwardLineBreaks(text, rows) < before) excerptInset = dx;
            else excerptEditor.Bounds = original;
        }

        int AwkwardLineBreaks(string text, int rows)
        {
            int count = 0;
            for (int i = 1; i < rows; i++)
            {
                int at = excerptEditor.GetFirstCharIndexFromLine(i);
                if (at < 1 || at >= text.Length) break;
                if (text[at - 1] == '\n' || text[at - 1] == '\r') continue;
                if ("，。、；：！？）》」』】”’".IndexOf(text[at]) >= 0 ||
                    "（《「『【“‘".IndexOf(text[at - 1]) >= 0) count++;
            }
            return count;
        }

        Bitmap attachedPreview;
        Size previewSpace;
        readonly List<Rectangle> removeFileButtons = new List<Rectangle>();
        int removeHover = -1;
        public Func<bool> CanPresent;

        // 先检查能否接收，避免用户框好选区后才发现没有空间。
        internal bool CanStartDirectSnip(string bot)
        {
            return CanOpenAttachment(bot, false, true);
        }

        bool CanOpenAttachment(string bot, bool appendFiles, bool directSnip = false)
        {
            if (IsDisposed || (CanPresent != null && !CanPresent())) return false;
            if (savingKnowledge || openingConversation || hiveBusy || activeReq != null)
            {
                PresentPopup(!Visible);
                statusLabel.Text = I18n.T("请先完成当前操作，再添加附件", "Finish this action before attaching files.");
                return false;
            }
            if (!ChoosePopupTarget(bot)) return false;
            // 窗口已收起时允许另截一张。每个对话只占用一个空闲的草稿位置。
            if (directSnip && !Visible && attachedPng != null && !failedDrafts.ContainsKey(PopupDraftKey)) return true;
            if ((!appendFiles && attachedFiles != null) || attachedPng != null || attachedText != null)
            {
                PresentPopup(!Visible);
                attachmentNotice = directSnip && attachedPng != null ? AttachmentNotice.PendingPicture : AttachmentNotice.AlreadyAttached;
                UpdateMainViewVisibility();
                return false;
            }
            return true;
        }

        void SetFileList(string[] paths, bool tooMany)
        {
            if (paths == null || paths.Length == 0) { ClearAttachment(); return; }
            ResetAttachmentIssue();
            if (attachedFiles == null) attachmentOrigin = previousForeground;
            attachedFiles = paths;
            fileInfo = AttachmentInfo.InspectAll(paths);
            bool folder = Array.Exists(fileInfo, x => x.IsFolder);
            attachmentNotice = tooMany ? (folder ? AttachmentNotice.FirstEightWithFolder : AttachmentNotice.FirstEight)
                : folder ? AttachmentNotice.Folder : AttachmentNotice.None;
            contextLabel.Text = I18n.T("管理附件 ▾   ", "Files ▾   ") + BuildDroppedFilesSummary(GetLeaderNameById(attachedTargetBotId), fileInfo);
            activeFileCategory = ClassifyDroppedFiles(fileInfo, attachedTargetBotId);
            string[] labels;
            if (!FileChipLabels.TryGetValue(activeFileCategory, out labels)) labels = FileChipLabels["doc"];
            for (int i = 0; i < 4; i++) chipBtns[i].Text = labels[i];
            removeHover = -1;
            UpdateMainViewVisibility();
        }

        void RemoveFile(string path)
        {
            if (savingKnowledge || attachedFiles == null) return;
            List<string> files = new List<string>(attachedFiles);
            files.Remove(path);
            SetFileList(files.ToArray(), false);
        }

        void ShowFileMenu()
        {
            if (attachedFiles == null || savingKnowledge) return;
            List<TactileMenuItem> menu = new List<TactileMenuItem>();
            menu.Add(TactileMenuItem.Header(I18n.T("点选要移除的附件，原文件保留", "Click a file to remove it here only.")));
            foreach (string entry in attachedFiles)
            {
                string path = entry;
                menu.Add(TactileMenuItem.Action(Path.GetFileName(path), delegate { RemoveFile(path); }, rightHint: I18n.T("移除", "Remove")));
            }
            if (attachedFiles.Length < MaxAttachedFiles)
                menu.Add(TactileMenuItem.Action(I18n.T("＋ 添加附件", "+ Attach"), PickFiles, rightHint: "Alt+O"));
            TactilePopupMenu.ShowBelow(this, contextLabel.RectangleToScreen(contextLabel.ClientRectangle), menu, pal, uiScale, S(360));
        }

        void PickFiles()
        {
            if (savingKnowledge || openingConversation || hiveBusy || activeReq != null) return;
            string bot = GetEffectiveTargetBotId();
            using (OpenFileDialog dlg = new OpenFileDialog { Multiselect = true, CheckFileExists = true, Title = I18n.T("添加附件，核对后发送", "Attach and review before sending") })
                if (dlg.ShowDialog(this) == DialogResult.OK) OpenWithDroppedFiles(bot, dlg.FileNames);
        }

        void ReleaseAttachedPreview()
        {
            if (attachedPreview != null) { attachedPreview.Dispose(); attachedPreview = null; }
            removeFileButtons.Clear();
        }

        void DrawAttachmentPreview(Graphics g)
        {
            int w = welcomePanel.Width, h = welcomePanel.Height;
            if (w < S(120) || h < S(60)) return;
            removeFileButtons.Clear();
            Font body = UiFonts.GetPx(15f * uiScale);
            Font small = UiFonts.Note(uiScale);
            bool files = attachedFiles != null && attachedFiles.Length > 0;
            bool tight = files && h < S(190);
            int header = tight ? S(4) : S(36);
            if (!tight)
            {
                DrawLeftText(g, files ? I18n.T("确认附件", "Check files") : I18n.T("发送前预览", "Preview"), UiFonts.Medium(16f * uiScale), pal.Text, new RectangleF(S(4), S(1), S(106), S(27)));
                int invalid = files && fileInfo != null ? Array.FindAll(fileInfo, x => x.Invalid).Length : 0;
                string hint = invalid > 0 ? invalid + I18n.T(" 项需要检查，请先移除或重选", invalid == 1 ? " item to remove or reselect" : " items to remove or reselect") :
                    files ? I18n.T("每个文件最多 20 MB，移除不会改动原文件", "Up to 20 MB each. Originals are unchanged.") :
                    attachedPng != null ? I18n.T("点击图片放大   ·   看图需要模型支持图片输入", "Click to zoom · Requires a model that supports images") : I18n.T("可直接编辑原文，只发送修改后的内容", "Edit below. Only the revised text will be sent.");
                DrawLeftText(g, hint, small, invalid > 0 ? pal.Danger : pal.SubText, new RectangleF(S(116), S(1), w - S(122), S(27)));
            }
            if (h < S(100)) return;
            Rectangle area = new Rectangle(1, header, w - 2, h - header - S(4));
            UiPaint.FillSoftSurface(g, area, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);
            Rectangle inner = Rectangle.Inflate(area, -S(16), -S(10));
            if (files)
            {
                // 草稿、顶部通知和 8 个文件同时出现时分两列，避免缩小行高和点击区域。
                bool twoColumns = inner.Height < attachedFiles.Length * S(32);
                int rows = twoColumns ? (attachedFiles.Length + 1) / 2 : attachedFiles.Length;
                int gap = twoColumns ? S(20) : 0;
                int columnW = twoColumns ? (inner.Width - gap) / 2 : inner.Width;
                int rowH = Math.Min(S(44), inner.Height / rows);
                int buttonW = S(twoColumns && !I18n.English ? 40 : 58);
                int detailW = S(twoColumns ? (I18n.English ? 62 : 80) : 90);
                int indent = S(twoColumns ? 21 : 28);
                if (twoColumns)
                {
                    body = UiFonts.ControlText(uiScale);
                    small = UiFonts.Caption(uiScale);
                    int lineX = inner.Left + columnW + gap / 2;
                    using (Pen pen = new Pen(pal.Hairline)) g.DrawLine(pen, lineX, inner.Top, lineX, inner.Top + rows * rowH);
                }
                for (int i = 0; i < attachedFiles.Length; i++)
                {
                    int x = inner.Left + (i / rows) * (columnW + gap);
                    int y = inner.Top + (i % rows) * rowH;
                    Rectangle btn = new Rectangle(x + columnW - buttonW, y, buttonW, rowH);
                    removeFileButtons.Add(btn);
                    AttachmentInfo info = fileInfo[i];
                    ActionIcons.Draw(g, ActionSymbol.Document, new Rectangle(x, y + rowH / 2 - S(9), S(18), S(18)), info.Invalid ? pal.Danger : pal.Accent);
                    DrawLeftText(g, info.Name, body, info.Invalid ? pal.Danger : pal.Text,
                        new RectangleF(x + indent, y, columnW - indent - buttonW - detailW - S(6), rowH));
                    DrawLeftText(g, info.Detail, small, info.Invalid ? pal.Danger : pal.SubText,
                        new RectangleF(btn.Left - detailW, y, detailW, rowH));
                    using (SolidBrush br = new SolidBrush(removeHover == i ? pal.Danger : pal.SubText)) g.DrawString(I18n.T("移除", "Remove"), small, br, btn, SfCenter);
                    if (i % rows > 0) UiPaint.DrawInsetDivider(g, x, x + columnW, y, pal.Hairline);
                }
            }
            else if (attachedPng != null)
            {
                if (attachedPreview == null || previewSpace != inner.Size)
                {
                    ReleaseAttachedPreview();
                    previewSpace = inner.Size;
                    try
                    {
                        using (MemoryStream ms = new MemoryStream(attachedPng))
                        using (Image src = Image.FromStream(ms))
                        {
                            double ratio = Math.Min(1.0, Math.Min(inner.Width / (double)src.Width, inner.Height / (double)src.Height));
                            attachedPreview = new Bitmap(src, Math.Max(1, (int)(ratio * src.Width)), Math.Max(1, (int)(ratio * src.Height)));
                        }
                    }
                    catch { DrawLeftText(g, I18n.T("图片预览不可用", "Preview unavailable"), small, pal.SubText, inner); return; }
                }
                g.DrawImageUnscaled(attachedPreview, inner.Left + (inner.Width - attachedPreview.Width) / 2,
                    inner.Top + (inner.Height - attachedPreview.Height) / 2);
            }
        }
    }
}
