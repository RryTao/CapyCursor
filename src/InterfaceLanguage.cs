using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    // 只翻译程序自带的文字。用户输入、历史记录、文件名和服务返回的原文均原样保留。
    internal static class I18n
    {
        static volatile bool english;
        internal static bool English { get { return english; } }
        internal static void Use(int language) { english = language == 1; }
        internal static string T(string zh, string en) { return english ? en : zh; }

        internal static string Characters(int length)
        {
            return length + T(" 字符", length == 1 ? " character" : " characters");
        }

        internal static bool IsPaused(string text)
        {
            return !string.IsNullOrEmpty(text) && (text.Contains("暂停") || text.IndexOf("pause", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal static List<TactileMenuItem> Languages(int language, Action<int> change)
        {
            return new List<TactileMenuItem> {
                TactileMenuItem.Action("简体中文", delegate { change(0); }, isChecked: language == 0),
                TactileMenuItem.Action("English", delegate { change(1); }, isChecked: language == 1)
            };
        }
    }

    internal sealed partial class HiveEngineHost
    {
        // 只在本机引擎内切换默认表达。切换不写对话、不改历史，也不调用模型。
        readonly object languageGate = new object();
        volatile bool repliesInEnglish;

        internal void RefreshReplyLanguage()
        {
            if (!ready) return;
            QueueReady("", SyncReplyLanguage, null);
        }

        void SyncReplyLanguage()
        {
            lock (languageGate)
            {
                if (!ready || disposed) return;
                bool requested = I18n.English;
                if (repliesInEnglish == requested) return;
                JsonValue reply = InvokeSync("system.capyLanguage", JsonValue.Object().Set("english", requested), 2500);
                if (reply == null || reply.GetBool("english", !requested) != requested)
                    throw new InvalidOperationException(I18n.T("未能切换回复语言。", "Couldn’t switch the reply language."));
                repliesInEnglish = requested;
            }
        }

        // 切换后立即发送时，发送线程先等语言设置完成，避免第一条消息仍按之前的语言回复。
        void EnsureReplyLanguage()
        {
            try { SyncReplyLanguage(); }
            catch (Exception) { /* 与旧版引擎配合时，保留原本的发消息能力。 */ }
        }
    }

    internal sealed partial class DesktopPet
    {
        void ChangeLanguage(int language)
        {
            if (shuttingDown || settings.Language == language || (language != 0 && language != 1)) return;
            settings.Language = language;
            I18n.Use(language);
            if (hiveEngine != null) hiveEngine.RefreshReplyLanguage();
            settings.Save();
            RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.RefreshLanguage();
            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshLanguage();
            if (clipWindow != null && !clipWindow.IsDisposed) clipWindow.RefreshLanguage();
            RefreshEdgeDock(null);
        }
    }

    internal sealed partial class StudioWindow
    {
        internal event Action<int> LanguageRequested;
        Rectangle languageButton;

        void DrawLanguageButton(Graphics g, int lang)
        {
            Rectangle r = languageButton;
            bool hover = hoveredId == -16;
            if (hover)
                using (var bg = UiPaint.MakeRoundRect(r, S(9)))
                using (var fill = new SolidBrush(Color.FromArgb(18, pal.Text))) g.FillPath(fill, bg);
            Color ink = hover ? pal.Text : pal.SubText;
            int x = r.Left + S(14), y = r.Top + r.Height / 2, radius = S(7);
            using (var pen = new Pen(ink, Math.Max(1f, 1.12f * uiScale)))
            {
                g.DrawEllipse(pen, x - radius, y - radius, radius * 2, radius * 2);
                g.DrawEllipse(pen, x - S(3), y - radius, S(3) * 2, radius * 2);
                g.DrawLine(pen, x - radius, y, x + radius, y);
                int cx = r.Right - S(10);
                g.DrawLine(pen, cx - S(3), y - S(1), cx, y + S(2));
                g.DrawLine(pen, cx, y + S(2), cx + S(3), y - S(1));
            }
            using (var fg = new SolidBrush(ink))
                g.DrawString(lang == 1 ? "EN" : "中文", fMicro, fg,
                    new Rectangle(r.Left + S(22), r.Top, r.Width - S(37), r.Height), sfCenter);
        }

        void ShowLanguages()
        {
            var choices = I18n.Languages(settings.Language, delegate(int language)
            {
                if (LanguageRequested != null) LanguageRequested(language);
                else
                {
                    settings.Language = language;
                    I18n.Use(language);
                    RefreshLanguage();
                }
            });
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(languageButton), choices, pal, uiScale, S(166));
        }

        internal void RefreshLanguage()
        {
            // 同步固定标题，保留未发送的消息、输入中的设置和当前滚动位置。
            Text = Strings.StudioTitle(settings.Language);
            lastFontScale = -1;
            ApplyCaptions();
            btnToggleKeyVis.Text = showApiKeyPlain ? I18n.T("隐藏", "Hide") : I18n.T("显示", "Show");
            if (!testingModel) btnTestAi.Text = I18n.T("测试并启用", "Test & use");
            for (int i = 0; i < installedVoices.Count && i < cbVoiceName.Items.Count; i++)
                cbVoiceName.Items[i] = i == 0 ? I18n.T("自动挑选中文音色", "Automatic voice") : VoiceEngine.FriendlyVoiceName(installedVoices[i]);
            if (offlineSpeech.HasValue)
            {
                offlineSpeech = null;
                lblVoiceHint.Text = I18n.T("正在检查离线识别…", "Checking for offline English…");
                LoadVoicesOffThreadAsync();
            }
            for (int i = 0; i < cbProvider.Items.Count && i < AiProviderPreset.All.Length; i++)
                cbProvider.Items[i] = AiProviderPreset.All[i].NameZh;
            if (cbProvider.SelectedIndex >= 0 && cbProvider.SelectedIndex < AiProviderPreset.All.Length)
                lblAiTip.Text = AiProviderPreset.All[cbProvider.SelectedIndex].TipZh;
            if (!paintSampleEdited && (tbPaintPrompt.RealText == PaintSampleZh || tbPaintPrompt.RealText == PaintSampleEn))
                tbPaintPrompt.RealText = I18n.T(PaintSampleZh, PaintSampleEn);
            if (lblPaintStatus.Text == PaintHintZh || lblPaintStatus.Text == PaintHintEn)
                lblPaintStatus.Text = I18n.T(PaintHintZh, PaintHintEn);
            string[] tags = PaintIdeas();
            for (int i = 0; i < wsTagBtns.Length; i++) wsTagBtns[i].Text = tags[i];
            UpdateSpeechHint();
            UpdateModelLabels();
            UpdateChatInputPlaceholder();
            submitLabel = ReminderEngine.SubmitLabel(chatInput.Text);
            RefreshAssistantStatus();
            RefreshTodoList();
            UpdateAlarmLabel();
            RebuildLayout(uiScale);
            Invalidate(true);
        }
    }

    internal sealed partial class AiPopupWindow
    {
        internal void RefreshLanguage()
        {
            agendaBtn.Text = I18n.T("提醒待办  ›", "Agenda  ›");
            voiceBtn.Text = voiceBtn.Variant == PillVariant.Primary ? I18n.T("听完", "Done") : I18n.T("语音", "Voice");
            textToolsBtn.Text = I18n.T("随手记 ▾", "Notes ▾");
            pinPictureBtn.Text = I18n.T("钉住", "Pin");
            addFileBtn.Text = I18n.T("加文件", "Attach");
            btnQuickWin.Text = I18n.T("截窗口", "Window");
            btnQuickSnip.Text = I18n.T("框选", "Snip");
            btnNewChat.Text = I18n.T("新对话", "New chat");
            copyBtn.Text = I18n.T("复制", "Copy");
            speakBtn.Text = I18n.T("朗读", "Listen");
            openArtifactBtn.Text = I18n.T("打开文件", "Open file");
            fillBackBtn.Text = I18n.T("填回原窗口", "Paste back");
            submitLabel = reminders == null ? I18n.T("发送", "Send") : ReminderEngine.SubmitLabel(inputBox.RealText);
            RefreshAttachmentLanguage();
            RebuildLayout(uiScale);
            RefreshAgenda();
            UpdateDraftButton();
            UpdateMainViewVisibility();
            Invalidate(true);
        }

        void RefreshAttachmentLanguage()
        {
            if (attachedFiles != null)
            {
                string[] chips;
                if (FileChipLabels.TryGetValue(activeFileCategory, out chips))
                    for (int i = 0; i < chipBtns.Length; i++) chipBtns[i].Text = chips[i];
                contextLabel.Text = I18n.T("管理附件 ▾   ", "Files ▾   ") + BuildDroppedFilesSummary(GetLeaderNameById(attachedTargetBotId), fileInfo);
            }
            else if (attachedText != null)
                contextLabel.Text = I18n.T("选中的文字  ·  ", "Selection · ") + I18n.Characters(attachedText.Length);
            else if (attachedPng != null) UpdateCopyAction();
        }
    }

    internal sealed partial class ClipboardWindow
    {
        internal void RefreshLanguage()
        {
            searchBox.PlaceholderText = I18n.T("搜索剪贴板历史", "Search clipboard history");
            RebuildLayout(uiScale);
            Invalidate(true);
        }
    }
}
