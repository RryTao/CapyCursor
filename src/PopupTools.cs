using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class AiPopupWindow
    {
        readonly PillButton pinPictureBtn = new PillButton(), readPictureBtn = new PillButton(), textToolsBtn = new PillButton();
        QuickActions customSlots;
        QuickActions Slots { get { return customSlots ?? (customSlots = new QuickActions()); } }
        bool readingImage;

        void PinCurrent()
        {
            if (attachedPng == null) return;
            try
            {
                if (!PicturePin.Open(attachedPng, pal, uiScale, settings.StealthCapture))
                { statusLabel.Text = I18n.T("已钉住 5 张图，请先双击关闭一张", "Five images pinned. Double-click one to close it."); return; }
                if (FinishAfterCopy) { Hide(); ClearAttachment(); statusLabel.Text = ""; }
                else statusLabel.Text = I18n.T("已钉住，可拖动、滚轮缩放，双击关闭", "Pinned. Drag to move, scroll to zoom, double-click to close.");
            }
            catch { statusLabel.Text = I18n.T("这张图片暂时无法钉住，已保留原图", "Could not pin. The image is still here."); }
        }

        void ReadCurrent()
        {
            if (attachedPng == null || readingImage) return;
            byte[] image = attachedPng;
            readingImage = true;
            readPictureBtn.Enabled = false;
            statusLabel.Text = I18n.T("正在本机识别图片中的文字…", "Reading text on this PC…");
            ThreadPool.QueueUserWorkItem(delegate
            {
                string text = "", error = "";
                try { text = LocalOcr.Read(image); }
                catch { error = I18n.T("本机取字不可用，请检查 Windows 的文字识别语言。图片未上传", "Check your Windows OCR language pack. Nothing was uploaded."); }
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        readingImage = false;
                        readPictureBtn.Enabled = true;
                        if (image != attachedPng) return;
                        if (text.Length == 0)
                        { statusLabel.Text = error.Length > 0 ? error : I18n.T("没有读到文字，试试放大原文再截图", "No text found. Zoom in and try another snip."); return; }
                        statusLabel.Text = "";
                        if (!Visible || !ContainsFocus || (CanPresent != null && !CanPresent()))
                        { statusLabel.Text = I18n.T("已保留截图，回到此处可重新取字", "Screenshot kept. Return here to extract text."); return; }
                        using (TextReview view = new TextReview(pal, TextReview.Fit(this, uiScale), I18n.T("本机取字", "Local OCR"),
                            I18n.T("文字识别可能有误。可以直接修改，原图未上传。", "Check the text before using it. The image stayed on this PC."), text, I18n.T("复制文字", "Copy text"), I18n.T("用作摘录", "Use as text"), null))
                        {
                            view.ValidateContent = delegate(string value) {
                                return clipboard != null && clipboard.PutOnSystemClipboard(new ClipItem { Text = value }) ? "" : I18n.T("剪贴板正忙，请重试", "Clipboard busy. Try again.");
                            };
                            DialogResult result = view.ShowModal(this);
                            if (image != attachedPng || IsDisposed) return;
                            if (result == DialogResult.OK) statusLabel.Text = I18n.T("文字已复制，截图仍在", "Text copied. Screenshot kept.");
                            else if (result == DialogResult.Retry && !string.IsNullOrWhiteSpace(view.Content))
                            {
                                ReleaseAttachedPreview();
                                attachedPng = null;
                                attachedText = view.Content;
                                contextLabel.Text = I18n.T("本机取字  ·  ", "Local OCR · ") + attachedText.Length + I18n.T(" 字", " chars");
                                insertedInstruction = null;
                                UpdateMainViewVisibility();
                                LayoutMainBody();
                                Invalidate(true);
                            }
                        }
                    });
                }
                catch (InvalidOperationException) { }
            });
        }

        void ShowTextTools()
        {
            if (attachedText == null && attachedPng == null && attachedFiles == null) return;
            TactilePopupMenu.ShowBelow(this, textToolsBtn.RectangleToScreen(textToolsBtn.ClientRectangle), AttachmentNotes(), pal, uiScale, S(236));
        }

        internal List<TactileMenuItem> SelectionMenu()
        {
            string text = (attachedText ?? "").Trim(), owner = GetEffectiveTargetBotId();
            bool ready = text.Length > 0 && !savingKnowledge;
            List<TactileMenuItem> menu = new List<TactileMenuItem>();
            menu.Add(TactileMenuItem.Action(I18n.T("记为待办", "Add to-do"), delegate
            {
                if (text.Length > 1000) { statusLabel.Text = I18n.T("待办请保留在 1000 字内，可在预览里精简", "Limit to 1,000 characters. Shorten the preview."); return; }
                statusLabel.Text = reminders.AddTodo(text, owner) == null ? ReminderEngine.TodoWriteError : I18n.T("已记为待办，可在工作台查看", "To-do saved. Open Agenda to see it.");
            }, isEnabled: ready && reminders != null));
            menu.Add(TactileMenuItem.Submenu(I18n.T("设置提醒", "Remind me"), QuickNote.Later(delegate(DateTime due)
            {
                statusLabel.Text = QuickNote.Schedule(reminders, text, due, owner);
            }), isEnabled: ready && reminders != null));
            string collectionBot = string.IsNullOrEmpty(owner) ? settings.ActiveLeaderId ?? "" : owner;
            menu.Add(TactileMenuItem.Action(I18n.T("收进今日收集箱", "Save to Inbox"), delegate { statusLabel.Text = CaptureActions.Collect(collectionBot, text, null, false); }, isEnabled: ready));
            menu.Add(TactileMenuItem.Action(I18n.T("加入日报", "Add to daily report"), delegate { statusLabel.Text = CaptureActions.Collect(collectionBot, text, null, true); }, isEnabled: ready));
            menu.Add(TactileMenuItem.Action(I18n.T("帮我回复", "Draft reply"), delegate
            {
                if (owner == GetEffectiveTargetBotId() && text == (attachedText ?? "").Trim())
                    SendQuickInstruction(I18n.T("请根据下方消息拟一条简洁自然的回复。只给出能直接粘贴的正文，不替我承诺未知的时间或结果。", "Write a concise, natural reply to the message below. Return only the reply. Avoid promising dates or results not provided."));
            }, rightHint: "AI", isEnabled: ready));
            menu.Add(TactileMenuItem.Separator());
            menu.Add(TactileMenuItem.Action(I18n.T("查看收集箱", "Open Inbox"), OpenInbox));
            List<TactileMenuItem> edits = new List<TactileMenuItem>();
            for (int i = 0; i < 4; i++)
            {
                int ix = i;
                edits.Add(TactileMenuItem.Action(Slots.Caption(i, DefaultChipLabels[i]), delegate { EditChip(ix); },
                    rightHint: "Alt+" + (i + 1)));
            }
            menu.Add(TactileMenuItem.Submenu(I18n.T("自定义快捷动作", "Edit shortcuts"), edits));
            return menu;
        }

        void EditChip(int index)
        {
            if (attachedText == null || savingKnowledge) return;
            using (TextReview editor = new TextReview(pal, TextReview.Fit(this, uiScale), I18n.T("自定义划词动作  ·  Alt+", "Edit selection action · Alt+") + (index + 1),
                I18n.T("点动作会将选中文字与指令一起发给当前助手。已写提问时先核对。", "An action sends the text and prompt. Existing drafts wait for review."),
                Slots.Instruction(index) ?? "", I18n.T("保存动作", "Save action"), I18n.T("恢复默认", "Reset"), Slots.Caption(index, DefaultChipLabels[index])))
            {
                editor.ValidateContent = delegate(string value)
                {
                    try { Slots.Save(index, editor.CaptionText, value); return ""; }
                    catch { return I18n.T("未保存，请检查名称、指令长度或本机存储", "Check the name, prompt length or storage."); }
                };
                DialogResult result = editor.ShowModal(this);
                if (result == DialogResult.Retry)
                {
                    try { Slots.Save(index, null, null); }
                    catch { statusLabel.Text = I18n.T("无法保存更改，原动作保留", "Could not save. Original action kept."); return; }
                }
                if (result == DialogResult.OK || result == DialogResult.Retry)
                {
                    UpdateMainViewVisibility();
                    statusLabel.Text = result == DialogResult.Retry ? I18n.T("已恢复原来的动作", "Action reset.") : I18n.T("已保存，划词时可直接点这个动作", "Saved. Try it on selected text.");
                }
            }
        }
    }
}
