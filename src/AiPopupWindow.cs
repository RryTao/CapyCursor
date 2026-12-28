using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    // Sunlit Japanese stationery Quick Command-Palette Assistant (Alt+Q / Alt+W / Alt+T / Alt+S).
    // Inherits DaylightCardForm for native Win11 anti-aliased rounded corners + real DWM drop shadow,
    // zero RichTextBox Msftedit.dll lag, direct drag-and-drop file/text attachment & unified Studio routing.
    internal sealed partial class AiPopupWindow : DaylightCardForm
    {
        public event Action<bool> ThinkingChanged;
        public event Action RequestOpenAiSettings;
        public Func<PetSpec, string, string> SaveCreatedPet;
        public event Action RequestCreateLeader;
        public event Action RequestOpenApproval;
        public event Action RequestOpenWorkbench;
        public event Action RequestOpenAgenda;
        internal event Action<RoutineItemDto> RequestTaskResult;
        readonly PillButton agendaBtn = new PillButton();
        readonly PillButton addFileBtn = new PillButton();
        string agendaSummary = "";
        string submitLabel = I18n.T("发送", "Send");
        public Func<IntPtr, Tuple<byte[], Size>> CaptureWindowFunc = null;
        public Func<PetSpec> GetActivePetFunc = null;
        public Action<string> RequestScreenSnipWithPrompt = null;

        static string[] DefaultChipLabels { get { return I18n.English ? DefaultChipLabelsEn : DefaultChipLabelsZh; } }
        static readonly string[] DefaultChipLabelsZh = { "提炼要点", "通俗解释", "中英互译", "润色回复" };
        static readonly string[] DefaultChipLabelsEn = { "Summarize", "Explain", "Translate", "Polish" };
        static string[] PictureChipLabels { get { return I18n.English ? PictureChipLabelsEn : PictureChipLabelsZh; } }
        static readonly string[] PictureChipLabelsZh = { "AI 取字", "看懂界面", "翻译图片", "帮写回复" };
        static readonly string[] PictureChipLabelsEn = { "Read text", "Explain UI", "Translate", "Draft reply" };

        static Dictionary<string, string[]> FileChipLabels { get { return I18n.English ? FileChipLabelsEn : FileChipLabelsZh; } }
        static readonly Dictionary<string, string[]> FileChipLabelsZh = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "batch",   new[] { "分类汇总", "对比差异", "提取待办", "存为资料" } },
            { "sheet",   new[] { "对账汇总", "揪出异常", "做成简报", "存为资料" } },
            { "image",   new[] { "看图解释", "帮写回复", "提取文字", "存为资料" } },
            { "folder",  new[] { "盘点目录", "提炼重点", "整理归档", "存为资料" } },
            { "creator", new[] { "改写种草稿", "拆解爆点", "拟好标题", "存为资料" } },
            { "office",  new[] { "精排通知", "整理台账", "提炼要点", "存为资料" } },
            { "doc",     new[] { "提炼要点", "风险检查", "提炼大纲", "存为资料" } }
        };
        static readonly Dictionary<string, string[]> FileChipLabelsEn = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "batch",   new[] { "Group", "Compare", "Tasks", "Save notes" } },
            { "sheet",   new[] { "Reconcile", "Find issues", "Brief", "Save notes" } },
            { "image",   new[] { "Explain", "Draft reply", "Read text", "Save notes" } },
            { "folder",  new[] { "Inventory", "Key points", "Organize", "Save notes" } },
            { "creator", new[] { "Rewrite", "Find angles", "Headlines", "Save notes" } },
            { "office",  new[] { "Format", "Ledger", "Summarize", "Save notes" } },
            { "doc",     new[] { "Summarize", "Review", "Outline", "Save notes" } }
        };

        static Dictionary<string, string[]> FileChipPrompts { get { return I18n.English ? FileChipPromptsEn : FileChipPromptsZh; } }
        static readonly Dictionary<string, string[]> FileChipPromptsZh = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "batch", new[] {
                AttachmentInfo.OrganizePromptZh,
                "请逐项对比附件，按主题列出共同点、差异和需要核实的地方，注明来源文件。无法读取的部分请标明，不推测内容，不改动文件。",
                "请从资料中提取行动清单，列出任务、负责人、时间和来源文件。没有写明的项目请标为待确认。只输出建议，不创建任务、不改动文件。" } },
            { "sheet", new[] {
                "请帮我把投喂的表格数据做一份清晰的对账与汇总统计，把关键数字用大白话列出来：",
                "请逐笔帮我检查投喂的表格，揪出异常数字、重复记录、缺漏项或对不上的差额：",
                "请把这份表格的核心数据和结论整理成一份 30 秒就能看懂的简报摘要：" } },
            { "image", new[] {
                "请看我投喂的图片，用最简单好懂的大白话解释画面里的重点内容：",
                "请根据我投喂的图片内容，帮我直接拟一条自然得体、拿来就能用的回复：",
                "请把图片里出现的主要文字和关键信息准确提取出来，排版清晰：" } },
            { "folder", new[] {
                "请先帮我盘点这个文件夹里的所有内容，按类型与用途分组列出大白话清单：",
                "请从这个目录结构里提炼核心重点，告诉我最值得先看哪几份文件：",
                "请给我一套清晰好执行的整理归档方案（先说明怎么分类，不要擅自改动原文件）：" } },
            { "creator", new[] {
                "请把投喂的素材改写成自然有网感的种草初稿（开头前 3 秒给强钩子）：",
                "请拆解这份素材里最容易火的爆点、情绪价值和互动切入点：",
                "请根据这份素材拟 5 个高点击率的自然标题（适配小红书/抖音/视频号）：" } },
            { "office", new[] {
                "请把投喂的碎片内容精排成一份正式规范的通知或会议纪要：",
                "请把投喂的记录整理成清晰的台账表格清单（含责任项与节点）：",
                "请用 30 秒能看完的大白话帮我划出这份材料的核心重点：" } },
            { "doc", new[] {
                "请用 30 秒能看完的大白话帮我划出这份文档的核心重点与行动建议：",
                "请仔细审阅这份文档，把容易踩坑的条款、风险点或模糊处挑出来提醒我：",
                "请帮我把这份文档提炼成条理清晰的结构化大纲：" } }
        };
        static readonly Dictionary<string, string[]> FileChipPromptsEn = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "batch", new[] {
                AttachmentInfo.OrganizePromptEn,
                "Compare the attachments by topic. List similarities, differences and points to verify. Cite the source file for each item, flag unreadable parts, avoid speculation and leave all files unchanged.",
                "Extract action items, owners, deadlines and source files. Flag anything missing as unconfirmed. Only propose actions. Do not create tasks or modify files." } },
            { "sheet", new[] {
                "Reconcile and summarize the attached spreadsheets. Explain the key figures in plain English.",
                "Check the attached spreadsheets for anomalies, duplicates, missing data and discrepancies.",
                "Turn the main figures and findings into a brief I can read in 30 seconds." } },
            { "image", new[] {
                "Explain the key details in the attached images in plain English.",
                "Draft a natural, appropriate reply based on the image. Return only the reply.",
                "Extract the main text and key information from the image, preserving the original wording and layout." } },
            { "folder", new[] {
                "List the items in the provided folder summary. Group them by file type and purpose.",
                "Based on the directory listing, which files should I read first and why?",
                "Suggest a practical filing plan. Explain the categories and leave the files unchanged." } },
            { "creator", new[] {
                "Write a natural product recommendation that grabs attention in the first three seconds.",
                "Identify the strongest talking points, emotional appeal and ways to engage readers.",
                "Suggest five natural, compelling titles for this content on social media." } },
            { "office", new[] {
                "Turn the material into a clear formal notice or meeting minutes.",
                "Organize the records into a table with owners, responsibilities and milestones.",
                "Summarize the key points in plain English for a 30-second read." } },
            { "doc", new[] {
                "Summarize the key points and next steps in plain English for a 30-second read.",
                "Review this document for risky clauses, pitfalls or unclear wording. Explain what to check.",
                "Turn this document into a clear outline with headings and subheadings." } }
        };

        const int BaseDialogW = 680;
        const int BaseDialogH = 584;
        const int WorkingAreaMargin = 16;
        const int MaxAttachedFiles = 8;

        readonly UserSettings settings;
        readonly ReminderEngine reminders;
        readonly ClipboardManager clipboard;
        readonly HiveEngineHost hiveEngine;
        readonly VoiceEngine voiceEngine;
        readonly List<ChatTurn> history = new List<ChatTurn>();
        Font fChat;
        readonly FocusedCueHelper inputCueHelper;

        internal float CurrentDialogFontPx { get { return fChat != null ? fChat.Size : 0f; } }

        readonly Panel welcomePanel = new Panel();
        Rectangle rHeroBar, rActionListGroup;
        readonly Rectangle[] rActionRows = new Rectangle[4];
        readonly Rectangle[] rOfflineChips = new Rectangle[3];
        int hoveredRow = -1, hoveredChip = -1;

        readonly RoundCardBox swarmCard = new RoundCardBox();
        readonly Label swarmLabel = new UiLabel();
        readonly PillButton swarmActionBtn = new PillButton();

        readonly RoundCardBox attachCard = new RoundCardBox();
        readonly Label contextLabel = new UiLabel();
        readonly Label attachNoticeLabel = new UiLabel();
        readonly PillButton saveCtxBtn = new PillButton();
        readonly PillButton clearCtxBtn = new PillButton();
        readonly PillButton[] chipBtns = new PillButton[4];

        readonly RoundInputBox inputBox = new RoundInputBox();
        readonly PillButton voiceBtn = new PillButton();
        readonly PillButton sendBtn = new PillButton();
        readonly RoundCardBox outputCard = new RoundCardBox();
        readonly TextBox outputBox = CreateReadOnlyBox();
        readonly Label statusLabel = new UiLabel();
        readonly PillButton fillBackBtn = new PillButton();
        readonly PillButton copyBtn = new PillButton();
        readonly PillButton speakBtn = new PillButton();
        readonly PillButton openArtifactBtn = new PillButton();
        readonly PillButton btnQuickWin = new PillButton();
        readonly PillButton btnQuickSnip = new PillButton();
        readonly PillButton btnNewChat = new PillButton();

        IntPtr previousForeground = IntPtr.Zero;
        IntPtr attachmentOrigin, replyOrigin;
        string attachedText, attachedTargetBotId;
        int hiveTurnSequence, directRequestId;
        string attachedConversationId = "";
        MessageDispatch activeDispatch;
        internal string VoiceDestination { get { return TargetBotId + "/" + ResolveConversationIdForBot(TargetBotId); } }
        bool waitingForAccept, stopping, openingConversation, demoTurn;

        sealed class PopupDraft
        {
            public string Text, Excerpt, Context, Category, Instruction;
            public AttachmentNotice Notice;
            public bool English, DesigningPet;
            public IntPtr Origin;
            public byte[] Image;
            public string[] Files;
        }

        const string TranslateZh = "请帮我翻译这段文字：";
        const string TranslateEn = "Please translate this text.";
        static string TranslationPrefix { get { return I18n.T(TranslateZh, TranslateEn + " "); } }
        string insertedInstruction;
        readonly Dictionary<string, PopupDraft> popupDrafts = new Dictionary<string, PopupDraft>(StringComparer.Ordinal);

        PopupDraft CapturePopupDraft()
        {
            return new PopupDraft { Text = inputBox.RealText, Excerpt = attachedText, Image = attachedPng, DesigningPet = petDesignMode,
                Files = attachedFiles, Origin = attachmentOrigin, Instruction = insertedInstruction, Context = contextLabel.Text, Category = activeFileCategory, Notice = attachmentNotice, English = I18n.English };
        }

        bool HasPopupDraft()
        {
            return !string.IsNullOrWhiteSpace(inputBox.RealText) || attachedFiles != null ||
                attachedText != null || attachedPng != null;
        }

        void RestorePopupDraft(PopupDraft draft)
        {
            ClearAttachment();
            petDesignMode = draft != null && draft.DesigningPet;
            inputBox.RealText = draft != null ? draft.Text : "";
            if (draft == null) return;
            insertedInstruction = draft.Instruction;
            attachmentOrigin = draft.Origin;
            attachedText = draft.Excerpt;
            attachedPng = draft.Image;
            attachedFiles = draft.Files;
            if (attachedFiles != null) fileInfo = AttachmentInfo.InspectAll(attachedFiles);
            contextLabel.Text = draft.Context;
            activeFileCategory = draft.Category;
            attachmentNotice = draft.Notice;
            if (draft.English != I18n.English || attachedFiles != null) RefreshAttachmentLanguage();
            UpdateMainViewVisibility();
        }

        public string TargetBotId { get { return GetEffectiveTargetBotId(); } }

        bool ChoosePopupTarget(string bot)
        {
            string target = string.IsNullOrWhiteSpace(bot) ? (hiveEngine == null ? "" : hiveEngine.ActiveBotId) : bot.Trim();
            string previous = GetEffectiveTargetBotId();
            string cid = ResolveConversationIdForBot(target);
            if (target == previous && string.IsNullOrEmpty(cid)) cid = attachedConversationId;
            bool sameBot = previous == target;
            bool switchedChat = sameBot && attachedConversationId.Length > 0 && cid != attachedConversationId;
            if (!sameBot || switchedChat)
            {
                if (savingKnowledge || hiveBusy || activeReq != null || openingConversation)
                {
                    statusLabel.Text = I18n.T("当前对话正在处理，请先停止或稍后切换", "Wait for this chat to finish or stop it before switching.");
                    PresentPopup(!Visible);
                    return false;
                }
                bool kept = HasPopupDraft();
                string oldKey = previous + "\n" + attachedConversationId;
                if (kept) popupDrafts[oldKey] = CapturePopupDraft();
                else popupDrafts.Remove(oldKey);
                ClearConversationView();
                string key = target + "\n" + cid;
                PopupDraft draft;
                popupDrafts.TryGetValue(key, out draft);
                popupDrafts.Remove(key);
                RestorePopupDraft(draft);
                if (draft != null) statusLabel.Text = I18n.T("已恢复这段对话的草稿", "Draft restored.");
                else if (switchedChat) statusLabel.Text = kept ? I18n.T("已切换对话，草稿保留在原对话中", "Your draft is safe in the previous chat.") : I18n.T("已切换到工作台所选的对话", "Switched to the chat open in Studio.");
            }
            attachedTargetBotId = target;
            attachedConversationId = cid;
            UpdateDraftButton();
            return true;
        }
        byte[] attachedPng;
        string[] attachedFiles;
        string activeFileCategory = "", currentTurnBotId = "", currentTurnConvId = "", lastReplyBotId = "", lastAssistantReply = "", lastArtifactPath = "", activeSwarmSummary = "";
        string turnPrefixText = "";
        readonly StringBuilder directStreamRaw = new StringBuilder();
        int hoveredHeaderBtn;
        AiClient.RequestHandle activeReq;
        bool hiveBusy, petDesignMode, dragOverActive;
        bool showSwarmBanner, showAttachCard, showSaveCtx, showOpenArtifact, statusShown;
        readonly List<string> turnMsgOrder = new List<string>();
        readonly Dictionary<string, AssistantMessageView> turnMsgs = new Dictionary<string, AssistantMessageView>(StringComparer.Ordinal);
        Rectangle rHeaderSettings, rHeaderWorkbench, rHeaderLeaders;

        public AiPopupWindow(UserSettings userSettings, ReminderEngine reminderEngine, ClipboardManager clipMgr, Icon appIcon)
            : this(userSettings, reminderEngine, clipMgr, null, null, appIcon) { }

        public AiPopupWindow(UserSettings userSettings, ReminderEngine reminderEngine, ClipboardManager clipMgr, HiveEngineHost engine, VoiceEngine voice, Icon appIcon)
            : base(delegate { return userSettings != null ? userSettings.ThemeMode : 0; }, appIcon)
        {
            settings = userSettings; I18n.Use(settings.Language); submitLabel = I18n.T("发送", "Send"); reminders = reminderEngine; clipboard = clipMgr; hiveEngine = engine; voiceEngine = voice;

            inputBox.Multiline = true;
            inputBox.Borderless = true;
            inputBox.PlaceholderText = I18n.T("提问，或粘贴截图、拖入文件…", "Ask, paste a screenshot or drop a file…");
            inputBox.InputKeyDown += OnInputKeyDown;
            inputBox.Inner.AcceptsReturn = true;
            inputBox.Inner.TextChanged += delegate
            {
                if (IsDisposed) return;
                submitLabel = reminders == null ? I18n.T("发送", "Send") : ReminderEngine.SubmitLabel(inputBox.RealText);
                RefreshSendAction();
                if (showAttachCard && attachedFiles == null)
                {
                    if (attachedPng != null) UpdateCopyAction();
                    Invalidate(new Rectangle(0, Height - S(44), Width, S(44)));
                }
                if (rHeroBar.IsEmpty || rHeroBar.Height == QuickBarHeight()) return;
                LayoutTopChrome();
                LayoutMainBody();
                if (inputBox.Inner.Focused) inputBox.Inner.ScrollToCaret();
                Invalidate();
            };
            inputBox.Inner.GotFocus += delegate { Invalidate(Rectangle.Inflate(rHeroBar, S(6), S(6))); };
            inputBox.Inner.LostFocus += delegate { Invalidate(Rectangle.Inflate(rHeroBar, S(6), S(6))); };
            inputCueHelper = new FocusedCueHelper(inputBox.Inner, delegate { return inputBox.PlaceholderText; }, PlaceholderInk);
            Controls.Add(inputBox);

            AddPill(this, savedDraftBtn, I18n.T("找回草稿", "Drafts"), PillVariant.Secondary, delegate { SwapFailedPopupDraft(); });
            savedDraftBtn.Visible = false;
            AddPill(this, voiceBtn, I18n.T("语音", "Voice"), PillVariant.Secondary, delegate { if (voiceEngine != null) voiceEngine.ToggleListening(); });
            AddPill(this, sendBtn, I18n.T("发送", "Send"), PillVariant.Primary, delegate { if (activeReq != null || hiveBusy) CancelRequest(); else SubmitPrompt(inputBox.RealText); });

            swarmCard.Visible = false;
            swarmLabel.AutoEllipsis = true;
            swarmLabel.TextAlign = ContentAlignment.MiddleLeft;
            swarmCard.Controls.Add(swarmLabel);
            AddPill(swarmCard, swarmActionBtn, I18n.T("去处理", "Review"), PillVariant.Primary, delegate
            {
                if (hiveEngine != null && hiveEngine.GetPendingApprovals().Count > 0) { Action cb = RequestOpenApproval; if (cb != null) cb(); }
                else { Action cb = RequestOpenWorkbench; if (cb != null) cb(); }
            });
            Controls.Add(swarmCard);

            attachCard.Visible = false;
            contextLabel.AutoEllipsis = true;
            contextLabel.Click += delegate { ShowFileMenu(); };
            contextLabel.TextAlign = ContentAlignment.MiddleLeft;
            attachCard.Controls.Add(contextLabel);
            attachNoticeLabel.AutoEllipsis = true;
            attachNoticeLabel.TextAlign = ContentAlignment.MiddleLeft;
            attachNoticeLabel.Visible = false;
            attachCard.Controls.Add(attachNoticeLabel);
            CreatePictureActions();
            AddPill(attachCard, textToolsBtn, I18n.T("随手记 ▾", "Notes ▾"), PillVariant.Ghost, delegate { ShowTextTools(); });
            saveCtxBtn.Visible = false;
            AddPill(attachCard, saveCtxBtn, I18n.T("存资料", "Save"), PillVariant.Tag, delegate
            {
                if (attachedFiles != null) FileListPreview.Open(this, inputBox.Inner, pal, uiScale, attachedFiles, Size.Empty);
                else SaveAttachedTextToKnowledge();
            });
            AddPill(attachCard, clearCtxBtn, "×", PillVariant.Ghost, delegate { if (!savingKnowledge) ClearAttachment(); });

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                chipBtns[i] = new PillButton();
                AddPill(attachCard, chipBtns[i], DefaultChipLabels[i], PillVariant.Tag, delegate { RunQuickChip(idx); });
                chipBtns[i].MouseUp += delegate(object sender, MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Right && attachedText != null) EditChip(idx);
                };
            }
            Controls.Add(attachCard);

            replyRefreshTimer.Tick += delegate { FlushReplyRefresh(); };
            VisibleChanged += delegate
            {
                if (!Visible) { FinishPopupResize(false); replyRefreshTimer.Stop(); }
                else if (pendingReply != null || directReplyDirty) FlushReplyRefresh();
            };
            outputBox.TabStop = true;
            outputCard.Host(outputBox);
            outputCard.Visible = false;
            Controls.Add(outputCard);

            excerptEditor.TextChanged += OnExcerptEdited;
            excerptEditor.GotFocus += delegate { Invalidate(); };
            excerptEditor.LostFocus += delegate { Invalidate(); };
            welcomePanel.Controls.Add(excerptEditor);
            Win32Ui.EnableDoubleBuffer(welcomePanel);
            welcomePanel.Paint += OnWelcomePaint;
            welcomePanel.MouseMove += OnWelcomeMouseMove;
            welcomePanel.MouseLeave += delegate { hoveredRow = hoveredChip = -1; welcomePanel.Invalidate(); };
            welcomePanel.MouseDown += OnWelcomeMouseDown;
            Controls.Add(welcomePanel);

            AddPill(this, agendaBtn, I18n.T("提醒待办  ›", "Agenda  ›"), PillVariant.Ghost, delegate
            {
                if (RequestOpenAgenda != null) RequestOpenAgenda();
            });
            if (reminders != null)
            {
                reminders.ListChanged += RefreshAgenda;
                reminders.TodosChanged += RefreshAgenda;
                RefreshAgenda();
            }
            AddPill(this, addFileBtn, I18n.T("加文件", "Attach"), PillVariant.Ghost, delegate { PickFiles(); });
            AddPill(this, btnQuickWin, I18n.T("截窗口", "Window"), PillVariant.Ghost, delegate { CapturePreviousWindow(null); });
            AddPill(this, btnQuickSnip, I18n.T("框选", "Snip"), PillVariant.Ghost, delegate { RequestRegion(null); });
            AddPill(this, btnNewChat, I18n.T("新对话", "New chat"), PillVariant.Ghost, delegate { ResetToWelcome(); });

            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.AutoEllipsis = true;
            Controls.Add(statusLabel);
            statusLabel.TextChanged += delegate
            {
                if (IsDisposed) return;
                bool show = !string.IsNullOrWhiteSpace(statusLabel.Text);
                if (show != statusShown) { LayoutMainBody(); Invalidate(); }
            };

            AddPill(this, copyBtn, I18n.T("复制", "Copy"), PillVariant.Ghost, delegate
            {
                if (string.IsNullOrWhiteSpace(lastAssistantReply)) { statusLabel.Text = I18n.T("还没有可复制的回复", "No reply to copy yet."); return; }
                try { Clipboard.SetText(lastAssistantReply); statusLabel.Text = I18n.T("已复制本轮回复", "Reply copied."); }
                catch { statusLabel.Text = I18n.T("剪贴板被占用，请重试", "Clipboard busy. Try again."); }
            });
            AddPill(this, speakBtn, I18n.T("朗读", "Listen"), PillVariant.Ghost, delegate
            {
                if (voiceEngine == null) return;
                if (voiceEngine.IsSpeaking) voiceEngine.StopSpeaking();
                else if (!string.IsNullOrWhiteSpace(lastAssistantReply)) SpeakReplyWithLeaderVoice(lastAssistantReply);
            });
            openArtifactBtn.Visible = false;
            AddPill(this, openArtifactBtn, I18n.T("打开文件", "Open file"), PillVariant.Ghost, delegate
            {
                if (hiveEngine != null && !string.IsNullOrEmpty(lastArtifactPath)) hiveEngine.OpenWorkspaceArtifact(lastArtifactPath);
            });
            AddPill(this, fillBackBtn, I18n.T("填回原窗口", "Paste back"), PillVariant.Secondary, delegate { FillBackToPreviousWindow(); });

            EnableDropRecursive(this);

            if (hiveEngine != null) { hiveEngine.MessageUpdated += OnHiveMessageUpdated; hiveEngine.TurnFinished += OnHiveTurnFinished; hiveEngine.ReadyChanged += OnHiveReady; }

            RebuildLayout(DetectDpi());
            ApplyPalette();
            UpdateMainViewVisibility();
        }

        static void AddPill(Control parent, PillButton btn, string text, PillVariant variant, EventHandler onClick)
        {
            btn.Text = text;
            btn.Variant = variant;
            btn.Click += onClick;
            parent.Controls.Add(btn);
        }

        void EnableDropRecursive(Control root)
        {
            if (root == null) return;
            root.AllowDrop = true;
            if (root != this)
            {
                root.DragEnter += OnChildDragEnter;
                root.DragOver += OnChildDragOver;
                root.DragLeave += OnChildDragLeave;
                root.DragDrop += OnChildDragDrop;
            }
            for (int i = 0; i < root.Controls.Count; i++)
                EnableDropRecursive(root.Controls[i]);
        }

        void HandlePopupDragOver(DragEventArgs e)
        {
            if (!ClipboardManager.AcceptsDrop(e))
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            e.Effect = DragDropEffects.Copy;
            if (!dragOverActive) { dragOverActive = true; Invalidate(); }
        }

        void ClearDragHighlightIfLeftWindow()
        {
            if (!dragOverActive) return;
            if (Visible && Bounds.Contains(Cursor.Position)) return;
            dragOverActive = false;
            Invalidate();
        }

        void HandlePopupDragDrop(DragEventArgs e)
        {
            if (dragOverActive) { dragOverActive = false; Invalidate(); }
            ClipboardManager.PastedAttachment item = ClipboardManager.ReadDrop(e);
            if (item == null) return;
            string targetBot = GetEffectiveTargetBotId();
            Action apply = delegate
            {
                if (IsDisposed || (CanPresent != null && !CanPresent())) return;
                if (!string.IsNullOrEmpty(item.Error)) statusLabel.Text = item.Error;
                else if (item.Files != null) OpenWithDroppedFiles(targetBot, item.Files);
                else if (item.ImagePng != null) OpenImageFor(targetBot, item.ImagePng, item.ImageSize, I18n.T("拖入的图片", "Dropped image"), null);
                else OpenWithDroppedText(targetBot, item.Text);
            };
            if (IsHandleCreated) BeginInvoke(apply); else apply();
        }

        protected override void OnDragEnter(DragEventArgs drgevent) { base.OnDragEnter(drgevent); HandlePopupDragOver(drgevent); }
        protected override void OnDragOver(DragEventArgs drgevent) { base.OnDragOver(drgevent); HandlePopupDragOver(drgevent); }
        protected override void OnDragLeave(EventArgs e) { base.OnDragLeave(e); ClearDragHighlightIfLeftWindow(); }
        protected override void OnDragDrop(DragEventArgs drgevent) { base.OnDragDrop(drgevent); HandlePopupDragDrop(drgevent); }

        void OnChildDragEnter(object sender, DragEventArgs e) { HandlePopupDragOver(e); }
        void OnChildDragOver(object sender, DragEventArgs e) { HandlePopupDragOver(e); }
        void OnChildDragLeave(object sender, EventArgs e) { ClearDragHighlightIfLeftWindow(); }
        void OnChildDragDrop(object sender, DragEventArgs e) { HandlePopupDragDrop(e); }

        void ResetToWelcome()
        {
            if (savingKnowledge || hiveBusy || activeReq != null || openingConversation) { statusLabel.Text = I18n.T("请先停止当前处理", "Stop the current request first."); return; }
            if (HasPopupDraft()) { statusLabel.Text = I18n.T("请先发送或清空当前草稿和附件", "Send or clear the draft and attachments first."); return; }
            if (hiveEngine == null) { ClearConversationView(); return; }
            if (!hiveEngine.IsReady) { statusLabel.Text = I18n.T("助理还在连接中，请稍后再试", "Connecting. Try again in a moment."); return; }
            string bot = GetEffectiveTargetBotId();
            openingConversation = true;
            statusLabel.Text = I18n.T("正在新建对话…", "Starting a chat…");
            hiveEngine.StartNewConversationForLeaderAsync(bot, delegate(string cid, string error)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)delegate
                {
                    openingConversation = false;
                    if (string.IsNullOrEmpty(cid)) { statusLabel.Text = I18n.T("新建失败 · ", "Could not start chat · ") + error; return; }
                    if (bot == GetEffectiveTargetBotId()) { attachedConversationId = cid; ClearConversationView(); }
                });
            });
        }

        void ClearConversationView()
        {
            history.Clear(); turnMsgOrder.Clear(); turnMsgs.Clear();
            replyOrigin = IntPtr.Zero;
            lastAssistantReply = lastArtifactPath = currentTurnBotId = currentTurnConvId = lastReplyBotId = turnPrefixText = "";
            petDesignMode = false;
            SetOutputText("", false);
            statusLabel.Text = "";
            UpdateMainViewVisibility();
        }

        void RefreshSendAction()
        {
            string next = hiveBusy || activeReq != null ? I18n.T("停止", "Stop") : showAttachCard ? I18n.T("发送", "Send") : submitLabel;
            if (sendBtn.Text == next) return;
            bool resize = (sendBtn.Text.Length > 3) != (next.Length > 3);
            sendBtn.Text = next;
            if (resize && Width > 0 && rHeroBar.Width > 0) LayoutTopChrome();
            Invalidate();
        }

        void RefreshAgenda()
        {
            if (IsDisposed || reminders == null) return;
            if (IsHandleCreated && InvokeRequired) { BeginInvoke((Action)RefreshAgenda); return; }
            int todoCount = reminders.OpenTodoCount;
            agendaSummary = todoCount == 0 ? "" : "   ·   " + todoCount + I18n.T(" 项待办", todoCount == 1 ? " to-do" : " to-dos");
            if (reminders.ActiveReminders.Count > 0)
                agendaSummary += I18n.T("   ·   下次提醒 ", "   ·   Next   ") + ReminderEngine.DescribeTime(reminders.ActiveReminders[0].FireAt);
            if (welcomePanel.Visible) welcomePanel.Invalidate();
        }

        void UpdateMainViewVisibility()
        {
            UpdateDraftButton();
            bool hasFiles = attachedFiles != null && attachedFiles.Length > 0;
            bool hasAttach = attachedPng != null || attachedText != null || hasFiles;
            bool hasChat = outputBox.TextLength > 0 && !hasAttach;
            int pendingCnt = hiveEngine != null ? hiveEngine.GetPendingApprovals().Count : 0;

            if (pendingCnt > 0) { swarmLabel.Text = I18n.T("有 ", "Pending · ") + pendingCnt + I18n.T(" 项重要操作等你点头确认", " awaiting review"); swarmActionBtn.Text = I18n.T("立即处理", "Review"); }
            else if (!string.IsNullOrEmpty(activeSwarmSummary)) { swarmLabel.Text = activeSwarmSummary; swarmActionBtn.Text = I18n.T("看详情", "Details"); }

            showSwarmBanner = pendingCnt > 0 || !string.IsNullOrEmpty(activeSwarmSummary);
            showAttachCard = hasAttach;
            RefreshSendAction();
            addFileBtn.Visible = hasChat;
            contextLabel.Cursor = hasFiles ? Cursors.Hand : Cursors.Default;
            if (hasAttach)
            {
                if (!hasFiles)
                {
                    for (int i = 0; i < 4; i++)
                        chipBtns[i].Text = attachedPng != null ? PictureChipLabels[i] : Slots.Caption(i, DefaultChipLabels[i]);
                }
                clearCtxBtn.Enabled = !savingKnowledge;
                saveCtxBtn.Enabled = !savingKnowledge && (hasFiles || !string.IsNullOrWhiteSpace(attachedText));
                saveCtxBtn.Text = hasFiles ? I18n.T("本机清单", "File list") : I18n.T("存资料", "Save");
                foreach (PillButton chip in chipBtns) chip.Enabled = !savingKnowledge && (attachedText == null || saveCtxBtn.Enabled);
            }
            UpdateAskHint();
            showSaveCtx = hasFiles || attachedText != null;
            SyncExcerptEditor();
            showOpenArtifact = hasChat && !string.IsNullOrEmpty(lastArtifactPath);

            swarmCard.Visible = showSwarmBanner;
            attachCard.Visible = showAttachCard;
            attachNoticeLabel.Visible = showAttachCard && attachmentNotice != AttachmentNotice.None;
            attachNoticeLabel.Text = AttachmentNoticeText();
            saveCtxBtn.Visible = showSaveCtx;
            textToolsBtn.Visible = hasAttach;
            textToolsBtn.Enabled = !savingKnowledge;
            textToolsBtn.Text = hasFiles ? I18n.T("记文件名 ▾", "File note ▾") : I18n.T("随手记 ▾", "Notes ▾");
            welcomePanel.Visible = !hasChat;
            outputCard.Visible = btnQuickWin.Visible = btnQuickSnip.Visible = btnNewChat.Visible = copyBtn.Visible = fillBackBtn.Visible = hasChat;
            speakBtn.Visible = hasChat && voiceEngine != null;
            openArtifactBtn.Visible = showOpenArtifact;

            LayoutMainBody();
            Invalidate();
            welcomePanel.Invalidate();
        }

        public void RefreshSwarmHeader()
        {
            if (IsDisposed) return;
            if (Visible && !savingKnowledge && !hiveBusy && activeReq == null && !openingConversation &&
                hiveEngine != null && hiveEngine.IsReady) ChoosePopupTarget(TargetBotId);
            UpdateMainViewVisibility();
        }

        public void OnSwarmStatusChanged(SwarmStatusSnapshot snap)
        {
            if (IsDisposed || snap == null) return;
            activeSwarmSummary = snap.ActiveHelperCount > 0 ? snap.HelperSummary : "";
            if (hiveBusy && !string.IsNullOrEmpty(snap.StatusText)) statusLabel.Text = snap.StatusText;
            UpdateMainViewVisibility();
        }

        public void OnLeaderSwitched(string leaderName)
        {
            if (IsDisposed || hiveBusy || activeReq != null || !ChoosePopupTarget(null)) return;
            turnMsgOrder.Clear(); turnMsgs.Clear(); lastArtifactPath = "";
            statusLabel.Text = I18n.T("已切换到「", "Now chatting with ") + leaderName + I18n.T("」来接待你", "!");
            UpdateMainViewVisibility();
            Invalidate();
        }

        public void SetVoiceListeningUi(bool listening)
        {
            if (IsDisposed) return;
            voiceBtn.Text = listening ? I18n.T("听完", "Done") : I18n.T("语音", "Voice");
            voiceBtn.Variant = listening ? PillVariant.Primary : PillVariant.Secondary;
            voiceBtn.ApplyPalette(pal);
            if (listening) statusLabel.Text = I18n.T("正在听你说话...", "Listening…");
            Invalidate();
        }

        public void SetVoiceSpeakingUi(bool speaking) { if (!IsDisposed) { speakBtn.Text = speaking ? I18n.T("静音", "Mute") : I18n.T("朗读", "Listen"); speakBtn.Invalidate(); } }
        public void OnVoiceInterim(string text) { if (!IsDisposed && !string.IsNullOrWhiteSpace(text)) statusLabel.Text = I18n.T("听写：", "Dictation · ") + text; }

        public void OnVoiceFinal(string text, bool autoSend)
        {
            if (IsDisposed || string.IsNullOrWhiteSpace(text)) return;
            if (autoSend && activeReq == null && !hiveBusy && !HasPopupDraft())
            {
                inputBox.RealText = text;
                SubmitPrompt(text);
                return;
            }
            string existing = inputBox.RealText.Trim();
            inputBox.RealText = string.IsNullOrEmpty(existing) ? text : (existing + " " + text);
            inputBox.FocusEnd();
            statusLabel.Text = I18n.T("已听写进输入框，确认后按回车发送", "Dictation ready. Review and press Enter to send.");
        }

        public void OnVoiceError(string err)
        {
            if (IsDisposed || string.IsNullOrWhiteSpace(err)) return;
            statusLabel.Text = err;
            if (outputBox.TextLength == 0) AppendTranscript(I18n.T("语音提示", "Voice notes"), err);
        }

        float DetectDpi()
        {
            return DetectClampedDpi(BaseDialogW, BaseDialogH, Cursor.Position, WorkingAreaMargin);
        }

        protected override bool OnDpiScaleChanged(float newScale, Rectangle suggestedRect, Rectangle targetWorkingArea)
        {
            FinishPopupResize(false);
            ApplyRescaledBounds(newScale, suggestedRect, targetWorkingArea, delegate(float sc)
            {
                BuildPopupLayout(sc, targetWorkingArea);
                ApplyPalette();
                UpdateMainViewVisibility();
            });
            return true;
        }

        public void RebuildLayout(float scale)
        {
            Rectangle work = (settings.QuickAskWidth > 0 || settings.QuickAskHeight > 0)
                ? (Visible ? Screen.FromControl(this) : Screen.FromPoint(Cursor.Position)).WorkingArea : Rectangle.Empty;
            BuildPopupLayout(scale, work);
        }

        void BuildPopupLayout(float scale, Rectangle work)
        {
            SetPreferredSize(scale, work);
            dragHeaderHeight = S(52);

            fChat = UiFonts.Reading(uiScale);
            Font fBtn = UiFonts.ControlText(uiScale);
            Font fBtnBold = UiFonts.Medium(15f * uiScale);
            Font fSmall = UiFonts.ControlText(uiScale);
            Font fMicro = UiFonts.Caption(uiScale);

            outputBox.Font = inputBox.Font = fChat;
            excerptEditor.Font = UiFonts.Reading(uiScale);
            copyPictureBtn.Font = savePictureBtn.Font = retakeBtn.Font = UiFonts.Note(uiScale);
            copyBtn.Font = fBtn;
            addFileBtn.Font = agendaBtn.Font = fSmall;
            clearCtxBtn.Font = sendBtn.Font = fillBackBtn.Font = fBtnBold;
            voiceBtn.Font = swarmLabel.Font = speakBtn.Font = openArtifactBtn.Font = btnQuickWin.Font = btnQuickSnip.Font = btnNewChat.Font = fSmall;
            pinPictureBtn.Font = readPictureBtn.Font = textToolsBtn.Font = fSmall;
            savedDraftBtn.Font = saveCtxBtn.Font = swarmActionBtn.Font = statusLabel.Font = attachNoticeLabel.Font = fMicro;
            contextLabel.Font = UiFonts.RowTitle(uiScale);
            for (int i = 0; i < chipBtns.Length; i++) chipBtns[i].Font = UiFonts.ActionText(uiScale);

            ReflowPopup();
        }

        void UpdateAskHint()
        {
            bool narrow = inputBox.Width < S(365);
            string hint;
            if (showAttachCard)
                hint = narrow ? I18n.T("输入问题，或点下方操作…", "Ask or pick an action below…") :
                    I18n.T("输入问题，或点「", "Ask a question or click “") + chipBtns[0].Text + I18n.T("」直接发送", "” to send.");
            else
                hint = narrow ? I18n.T("提问、粘贴截图或拖入文件…", "Ask, paste or drop a file…") :
                    I18n.T("提问，或粘贴截图、拖入文件…", "Ask, paste a screenshot or drop a file…");
            if (inputBox.PlaceholderText != hint) inputBox.PlaceholderText = hint;
        }

        int QuickBarHeight()
        {
            TextBox input = inputBox.Inner;
            if (!input.IsHandleCreated || input.TextLength == 0) return S(62);
            // 窄屏调整时保留附件、操作区和底部工具，输入内容始终可以滚动。
            int limit = Height < S(505) ? 1 : Height < S(540) ? 2 : Height < S(565) ? 3 : 4;
            int lines = Math.Min(limit, 1 + input.GetLineFromCharIndex(input.TextLength));
            int line = Math.Max(S(22), UiFonts.LineHeight(input));
            return lines <= 1 ? S(62) : S(50) + (lines - 1) * line;
        }

        void LayoutTopChrome()
        {
            int pad = S(22), innerW = Width - pad * 2;
            rClose = new Rectangle(Width - S(42), S(12), S(28), S(28));
            rHeaderSettings = new Rectangle(rClose.Left - S(84), S(11), S(80), S(30));
            rHeaderWorkbench = new Rectangle(rHeaderSettings.Left - S(66), S(11), S(62), S(30));
            rHeaderLeaders = new Rectangle(rHeaderWorkbench.Left - S(104), S(11), S(98), S(30));
            savedDraftBtn.SetBounds(rHeaderLeaders.Left - S(90), S(11), S(82), S(30));

            rHeroBar = new Rectangle(pad, S(62), innerW, QuickBarHeight());
            voiceBtn.CornerRadius = sendBtn.CornerRadius = S(10);
            int btnH = S(40), btnY = rHeroBar.Top + (rHeroBar.Height - btnH) / 2;
            int sendWidth = sendBtn.Text.Length > 3 ? S(96) : S(72);
            sendBtn.SetBounds(rHeroBar.Right - S(10) - sendWidth, btnY, sendWidth, btnH);
            voiceBtn.SetBounds(sendBtn.Left - S(72), btnY, S(64), btnH);
            int inputLeft = rHeroBar.Left + S(46);
            int inputH = rHeroBar.Height - S(10);
            int lineH = Math.Max(S(22), UiFonts.LineHeight(inputBox.Inner));
            inputBox.PadX = S(4);
            inputBox.PadY = Math.Max(4, ((inputH <= S(52) ? inputH : S(40)) - lineH - S(2)) / 2);
            inputBox.SetBounds(inputLeft, rHeroBar.Top + (rHeroBar.Height - inputH) / 2, Math.Max(S(120), voiceBtn.Left - S(10) - inputLeft), inputH);

            UpdateAskHint();
            swarmCard.CornerRadius = S(10);
            swarmLabel.SetBounds(S(12), S(5), innerW - S(98), S(28));
            swarmActionBtn.CornerRadius = S(7);
            swarmActionBtn.SetBounds(innerW - S(80), S(6), S(70), S(28));

            attachCard.CornerRadius = S(11);
            saveCtxBtn.CornerRadius = clearCtxBtn.CornerRadius = S(7);
            outputCard.CornerRadius = S(12);
            outputCard.Pad = S(22);
        }

        void LayoutMainBody()
        {
            int w = Width, h = Height, pad = S(22), innerW = w - pad * 2;
            bool hasChat = outputBox.TextLength > 0 && !showAttachCard;
            bool showStatus = !string.IsNullOrWhiteSpace(statusLabel.Text);
            bool footerStatus = hasChat || h < S(545);

            // 多行问题、协作提示与附件同时出现时先保障预览和文件操作区。
            bool compact = showAttachCard && (showSwarmBanner || rHeroBar.Height > S(98) || h < S(540));
            int topY = rHeroBar.Bottom + S(compact ? 10 : 14);
            if (showSwarmBanner) { swarmCard.SetBounds(pad, topY, innerW, S(40)); topY += S(48); }
            if (showAttachCard)
            {
                bool hasNotice = attachmentNotice != AttachmentNotice.None;
                int inset = S(compact ? 12 : 16), chipGap = S(compact ? 8 : 10);
                int head = S(compact ? 4 : 8);
                int chipTop = S(compact ? 38 : 46) + (hasNotice ? S(24) : 0);
                int chipH = S(compact ? 30 : 36);
                int attachH = chipTop + chipH + S(compact ? 10 : 14);
                attachCard.SetBounds(pad, topY, innerW, attachH);
                saveCtxBtn.SetBounds(innerW - S(128), head, S(86), S(30));
                textToolsBtn.SetBounds(innerW - S(218), head, S(86), S(30));
                clearCtxBtn.SetBounds(innerW - S(34), head + S(1), S(26), S(26));
                int labelWidth = Math.Max(1, PictureActionsLeft(innerW, head) - inset - chipGap);
                contextLabel.Visible = attachedPng == null || labelWidth >= S(78);
                contextLabel.SetBounds(inset, head + S(1), labelWidth, S(27));
                int chipSpace = innerW - inset * 2 - chipGap * 3;
                for (int i = 0; i < 4; i++)
                {
                    int x = inset + chipSpace * i / 4 + chipGap * i;
                    chipBtns[i].CornerRadius = S(8);
                    chipBtns[i].SetBounds(x, chipTop, chipSpace * (i + 1) / 4 - chipSpace * i / 4, chipH);
                }
                if (hasNotice)
                    attachNoticeLabel.SetBounds(inset, chipTop - S(26), innerW - inset * 2, S(22));
                topY += attachH + S(compact ? 6 : 10);
            }

            int footerH = S(42), chatBarH = hasChat ? S(46) : 0;
            outputCard.SetBounds(pad, topY, innerW, Math.Max(S(140), h - topY - footerH - chatBarH - S(10)));
            outputCard.LayoutHosted();
            if (hasChat) SyncReplyScrollBar();
            welcomePanel.SetBounds(pad, topY, innerW, Math.Max(S(100), h - topY - footerH - S(8) - (!footerStatus && showStatus ? S(28) : 0)));

            LayoutExcerptEditor();
            bool roomy = welcomePanel.Height >= S(368);
            int listTop = S(roomy ? 30 : 24);
            int toolsGap = S(roomy ? 42 : 34);
            int rowH = Math.Max(S(32), Math.Min(S(Height > S(680) ? 84 : 68), (welcomePanel.Height - listTop - toolsGap - S(46)) / 4));
            rActionListGroup = new Rectangle(0, listTop, innerW, rowH * 4);
            for (int i = 0; i < 4; i++) rActionRows[i] = new Rectangle(0, listTop + i * rowH, innerW, rowH);

            int chipY = rActionListGroup.Bottom + toolsGap, gap = S(10);
            int chipAvail = Math.Max(S(180), innerW - gap * 2);
            int c0 = chipAvail * 37 / 100;
            int c1 = chipAvail * 33 / 100;
            rOfflineChips[0] = new Rectangle(0, chipY, c0, S(38));
            rOfflineChips[1] = new Rectangle(c0 + gap, chipY, c1, S(38));
            rOfflineChips[2] = new Rectangle(c0 + c1 + gap * 2, chipY, innerW - c0 - c1 - gap * 2, S(38));

            int barY = outputCard.Bottom + S(6);
            bool tightBar = w < S(644) && showOpenArtifact;
            int barPad = tightBar ? S(12) : pad;
            agendaBtn.CornerRadius = addFileBtn.CornerRadius = S(8);
            agendaBtn.SetBounds(w - pad - S(108), h - S(37), S(108), S(32));
            btnQuickWin.CornerRadius = btnQuickSnip.CornerRadius = btnNewChat.CornerRadius = speakBtn.CornerRadius = openArtifactBtn.CornerRadius = copyBtn.CornerRadius = S(8);
            fillBackBtn.CornerRadius = S(8);
            bool en = I18n.English;
            int buttonGap = S(4), barHeight = S(34);
            btnQuickWin.SetBounds(barPad, barY, S(en ? 72 : 60), barHeight);
            btnQuickSnip.SetBounds(btnQuickWin.Right + buttonGap, barY, S(48), barHeight);
            addFileBtn.SetBounds(btnQuickSnip.Right + buttonGap, barY, S(62), barHeight);
            btnNewChat.Text = en ? (tightBar ? "New" : "New chat") : "新对话";
            btnNewChat.SetBounds(addFileBtn.Right + buttonGap, barY, S(en ? (tightBar ? 46 : 76) : 62), barHeight);
            speakBtn.SetBounds(btnNewChat.Right + buttonGap, barY, S(en ? 54 : 50), barHeight);
            int leftEnd = (voiceEngine != null ? speakBtn.Right : btnNewChat.Right) + buttonGap;
            if (showOpenArtifact) openArtifactBtn.SetBounds(leftEnd, barY, S(76), barHeight);
            int pasteWidth = S(tightBar ? 94 : 116);
            fillBackBtn.SetBounds(w - barPad - pasteWidth, barY, pasteWidth, S(35));
            copyBtn.SetBounds(fillBackBtn.Left - S(62), barY, S(56), S(34));
            statusShown = statusLabel.Visible = showStatus;
            statusLabel.BackColor = footerStatus ? UiPaint.Blend(pal.WindowBg, pal.SidebarBg, 0.50f) : pal.WindowBg;
            if (footerStatus) statusLabel.SetBounds(pad, h - S(37), Math.Max(S(36), agendaBtn.Left - pad - S(8)), S(32));
            else statusLabel.SetBounds(pad, h - footerH - S(33), innerW, S(28));
        }

        Color PlaceholderInk()
        {
            return UiPaint.Blend(pal.SubText, pal.Muted, 0.42f);
        }

        protected override void OnPaletteApplied()
        {
            welcomePanel.BackColor = pal.WindowBg;
            statusLabel.BackColor = (Height < S(545) || (outputBox.TextLength > 0 && !showAttachCard)) ? UiPaint.Blend(pal.WindowBg, pal.SidebarBg, 0.50f) : pal.WindowBg;
            attachCard.ApplyPalette(pal);
            swarmCard.ApplyTheme(false, pal.AccentSoft, Color.FromArgb(140, pal.Accent));
            swarmLabel.ForeColor = contextLabel.ForeColor = outputBox.ForeColor = pal.Text;
            swarmLabel.BackColor = contextLabel.BackColor = attachNoticeLabel.BackColor = Color.Transparent;
            attachNoticeLabel.ForeColor = pal.Accent;
            outputCard.ApplyPalette(pal);
            outputBox.BackColor = HostedSheetBackColor(pal);
            excerptEditor.BackColor = pal.Surface;
            excerptEditor.ForeColor = pal.Text;
            inputBox.ApplyTheme(false, pal.Surface, pal.Hairline, pal.Accent, pal.Text, PlaceholderInk());
            statusLabel.ForeColor = UiPaint.Blend(pal.SubText, pal.Text, 0.32f);

            PillButton[] allPills = { agendaBtn, addFileBtn, savedDraftBtn, voiceBtn, sendBtn, swarmActionBtn, fillBackBtn, copyBtn, speakBtn, openArtifactBtn, btnQuickWin, btnQuickSnip, btnNewChat, clearCtxBtn, copyPictureBtn, savePictureBtn, retakeBtn, pinPictureBtn, readPictureBtn, textToolsBtn };
            for (int i = 0; i < allPills.Length; i++) allPills[i].ApplyPalette(pal);
            saveCtxBtn.ApplyTheme(false, pal.SurfaceWell, pal.Hairline, pal.PrimaryFill, pal.AccentSoft, pal.Text, pal.PrimaryText, UiPaint.Blend(pal.SubText, pal.Text, 0.5f));
            for (int i = 0; i < chipBtns.Length; i++)
                chipBtns[i].ApplyTheme(false, pal.SurfaceWell, pal.Hairline, pal.PrimaryFill, pal.AccentSoft, pal.Text, pal.PrimaryText, UiPaint.Blend(pal.SubText, pal.Text, 0.5f));

            welcomePanel.Invalidate();
        }

        void OnWelcomePaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            g.Clear(pal.WindowBg);

            Font fBody = UiFonts.Medium(16f * uiScale);
            Font fSmall = UiFonts.ControlText(uiScale), fMicro = UiFonts.Caption(uiScale);

            if (showAttachCard) { DrawAttachmentPreview(g); return; }
            using (SolidBrush lb = new SolidBrush(pal.SubText))
            {
                g.DrawString(I18n.T("常用操作", "Quick actions"), fMicro, lb, S(4), S(1));
                string select = settings.Hotkeys.AvailableHint(HotkeySet.IdSelectHelper).Replace(" + ", "+");
                string snip = settings.Hotkeys.AvailableHint(HotkeySet.IdSnipScreen).Replace(" + ", "+");
                string direct = (select.Length == 0 ? "" : select + I18n.T(" 划词", " Select")) +
                    (select.Length > 0 && snip.Length > 0 ? "    ·    " : "") + (snip.Length == 0 ? "" : snip + I18n.T(" 框选", " Snip"));
                if (direct.Length > 0)
                {
                    direct = I18n.T("在其他窗口也能用    ", "Available in other apps    ") + direct;
                    float hintWidth = g.MeasureString(direct, fMicro).Width;
                    if (hintWidth < welcomePanel.Width - S(90))
                        g.DrawString(direct, fMicro, lb, welcomePanel.Width - S(4) - hintWidth, S(1));
                }
            }
            UiPaint.FillSoftSurface(g, rActionListGroup, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);

            string[] titles = { I18n.T("截取上个窗口", "Capture a window"), I18n.T("框选屏幕", "Snip a region"), I18n.T("翻译文字", "Translate text"), I18n.T("添加文件", "Attach a file") };
            string[] descs = { I18n.T("预览原窗口截图，再让助手解释表格或报错", "Review a screenshot, then ask about a table or error."), I18n.T("只选需要的区域，核对截图后发送", "Select an area and check the image before sending."), I18n.T("先填入翻译要求，再粘贴原文", "Add a translation request, then paste the text."), I18n.T("选择文档、表格或图片，一次最多 8 项", "Choose up to 8 documents, spreadsheets or images.") };
            string[] keys = { "Alt+1", "Alt+2", "Alt+3", "Alt+4" };
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = rActionRows[i];
                bool hov = (hoveredRow == i);
                if (i > 0) UiPaint.DrawInsetDivider(g, rActionListGroup.Left + S(16), rActionListGroup.Right - S(16), r.Top, pal.Hairline);
                if (hov)
                {
                    using (GraphicsPath hp = UiPaint.MakeRoundRect(new Rectangle(r.Left + S(6), r.Top + S(4), r.Width - S(12), r.Height - S(8)), S(8)))
                    using (SolidBrush hb = new SolidBrush(pal.SurfaceLift)) g.FillPath(hb, hp);
                }

                int icoSz = S(22);
                int markSize = Math.Min(S(36), r.Height - S(6));
                Rectangle mark = new Rectangle(r.Left + S(32) - markSize / 2, r.Top + (r.Height - markSize) / 2, markSize, markSize);
                Color tint = i == 0 ? pal.Accent : i == 1 ? Color.FromArgb(59, 99, 152) : i == 2 ? pal.Success : Color.FromArgb(117, 78, 143);
                using (GraphicsPath ip = UiPaint.MakeRoundRect(mark, S(10)))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(hov ? 37 : 21, tint))) g.FillPath(brush, ip);
                int glyphX = mark.Left + (mark.Width - icoSz) / 2, glyphY = mark.Top + (mark.Height - icoSz) / 2;
                if (i < 3) DrawStarterIcon(g, i, glyphX, glyphY, icoSz, tint);
                else ActionIcons.Draw(g, ActionSymbol.Document, new Rectangle(glyphX, glyphY, icoSz, icoSz), tint);
                int tx = r.Left + S(68), tw = r.Width - S(160);
                bool oneLine = r.Height < S(50);
                int labelTop = r.Top + (r.Height - S(oneLine ? 23 : 46)) / 2;
                DrawLeftText(g, titles[i], fBody, pal.Text, new RectangleF(tx, labelTop, tw, S(23)));
                if (!oneLine) DrawLeftText(g, descs[i], fSmall, pal.SubText, new RectangleF(tx, labelTop + S(26), tw, S(21)));
                UiPaint.DrawKeycap(g, new Rectangle(r.Right - S(74), r.Top + (r.Height - S(24)) / 2, S(60), S(24)), keys[i], UiFonts.Keycap(13f * uiScale), pal, hov);
            }

            if (rOfflineChips[0].Bottom <= welcomePanel.Height - S(2))
            {
                DrawLeftText(g, I18n.T("本机工具 · 无需连接模型", "On this PC · No model required") + agendaSummary, fMicro, pal.SubText,
                    new RectangleF(S(4), rOfflineChips[0].Y - S(29), welcomePanel.Width - S(8), S(26)));
                string[] chipLabels = { I18n.T("15 分钟后提醒我喝水", "Water break in 15 min"), I18n.T("25 分钟番茄专注", "Focus for 25 min"), I18n.T("记一条待办", "Add a to-do") };
                for (int i = 0; i < 3; i++)
                {
                    bool hov = (hoveredChip == i);
                    Rectangle cr = new Rectangle(rOfflineChips[i].X, rOfflineChips[i].Y, rOfflineChips[i].Width, Math.Max(16, rOfflineChips[i].Height - 2));
                    UiPaint.FillTactileButton(g, cr, S(9), pal.Surface, pal.Hairline, false, hov, false);
                    using (SolidBrush tb = new SolidBrush(hov ? pal.Text : pal.SubText)) g.DrawString(chipLabels[i], fSmall, tb, cr, SfCenter);
                }
            }
        }

        void DrawStarterIcon(Graphics g, int idx, int x, int y, int sz, Color col)
        {
            using (Pen p = new Pen(col, Math.Max(1.5f, 1.6f * uiScale)))
            using (SolidBrush br = new SolidBrush(col))
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                if (idx == 0)
                {
                    using (GraphicsPath wp = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.08f, y + sz * 0.14f, sz * 0.84f, sz * 0.72f), sz * 0.16f)) g.DrawPath(p, wp);
                    g.DrawLine(p, x + sz * 0.08f, y + sz * 0.36f, x + sz * 0.92f, y + sz * 0.36f);
                }
                else if (idx == 1)
                {
                    float d = sz * 0.24f, l = x + sz * 0.12f, t = y + sz * 0.12f, r = x + sz * 0.88f, b = y + sz * 0.88f;
                    g.DrawLines(p, new[] { new PointF(l, t + d), new PointF(l, t), new PointF(l + d, t) });
                    g.DrawLines(p, new[] { new PointF(r - d, t), new PointF(r, t), new PointF(r, t + d) });
                    g.DrawLines(p, new[] { new PointF(l, b - d), new PointF(l, b), new PointF(l + d, b) });
                    g.DrawLines(p, new[] { new PointF(r - d, b), new PointF(r, b), new PointF(r, b - d) });
                }
                else if (idx == 2)
                {
                    g.DrawEllipse(p, x + sz * 0.12f, y + sz * 0.12f, sz * 0.76f, sz * 0.76f);
                    g.DrawLine(p, x + sz * 0.14f, y + sz * 0.50f, x + sz * 0.86f, y + sz * 0.50f);
                    g.DrawEllipse(p, x + sz * 0.34f, y + sz * 0.12f, sz * 0.32f, sz * 0.76f);
                }
                else
                {
                    g.FillEllipse(br, x + sz * 0.25f, y + sz * 0.48f, sz * 0.50f, sz * 0.40f);
                    g.FillEllipse(br, x + sz * 0.10f, y + sz * 0.24f, sz * 0.22f, sz * 0.22f);
                    g.FillEllipse(br, x + sz * 0.39f, y + sz * 0.12f, sz * 0.22f, sz * 0.22f);
                    g.FillEllipse(br, x + sz * 0.68f, y + sz * 0.24f, sz * 0.22f, sz * 0.22f);
                }
            }
        }

        void OnWelcomeMouseMove(object sender, MouseEventArgs e)
        {
            if (showAttachCard)
            {
                int index = removeFileButtons.FindIndex(delegate(Rectangle r) { return r.Contains(e.Location); });
                if (index != removeHover) { removeHover = index; welcomePanel.Invalidate(); }
                welcomePanel.Cursor = index >= 0 || (attachedPng != null && e.Y >= S(34)) ? Cursors.Hand : Cursors.Default;
                return;
            }
            int hr = -1, hc = -1;
            for (int i = 0; i < 4; i++) if (rActionRows[i].Contains(e.Location)) { hr = i; break; }
            if (rOfflineChips[0].Bottom <= welcomePanel.Height - S(2))
                for (int i = 0; i < 3; i++) if (rOfflineChips[i].Contains(e.Location)) { hc = i; break; }
            if (hr != hoveredRow || hc != hoveredChip)
            {
                hoveredRow = hr; hoveredChip = hc;
                welcomePanel.Cursor = (hr >= 0 || hc >= 0) ? Cursors.Hand : Cursors.Default;
                welcomePanel.Invalidate();
            }
        }

        void TriggerStarter(int i)
        {
            if (savingKnowledge || activeReq != null || hiveBusy || openingConversation) return;
            if (i == 3 && (attachedFiles != null || !showAttachCard)) { PickFiles(); return; }
            if (showAttachCard) { ShowAttachmentIssue(I18n.T("请先发送或移除当前附件，再开始其他操作", "Send or remove this attachment first.")); return; }
            if (i == 0) CapturePreviousWindow(null);
            else if (i == 1) RequestRegion(null);
            else if (i == 2)
            {
                if (!inputBox.RealText.StartsWith(TranslateZh, StringComparison.Ordinal) &&
                    !inputBox.RealText.StartsWith(TranslateEn, StringComparison.Ordinal))
                    inputBox.RealText = TranslationPrefix + inputBox.RealText;
                inputBox.FocusEnd();
            }
        }

        void OnWelcomeMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (showAttachCard)
            {
                int index = removeFileButtons.FindIndex(delegate(Rectangle r) { return r.Contains(e.Location); });
                if (index >= 0 && attachedFiles != null && index < attachedFiles.Length) RemoveFile(attachedFiles[index]);
                else if (attachedPng != null && e.Y >= S(34) && !PictureInspector.Open(this, inputBox.Inner, attachedPng, pal, uiScale))
                    statusLabel.Text = I18n.T("无法预览，请重新粘贴图片", "Cannot preview. Paste the image again.");
                return;
            }
            for (int i = 0; i < 4; i++) if (rActionRows[i].Contains(e.Location)) { TriggerStarter(i); return; }
            if (rOfflineChips[0].Bottom > welcomePanel.Height - S(2)) return;
            string kept = inputBox.RealText;
            if (rOfflineChips[0].Contains(e.Location)) SubmitPrompt(I18n.T("15分钟后提醒我喝水", "Remind me in 15 minutes to drink water"));
            else if (rOfflineChips[1].Contains(e.Location)) SubmitPrompt(I18n.T("25分钟后提醒我番茄专注完成", "Remind me in 25 minutes to take a break"));
            else if (rOfflineChips[2].Contains(e.Location))
            {
                if (!kept.StartsWith(I18n.T("待办：", "To-do: "), StringComparison.Ordinal)) inputBox.RealText = I18n.T("待办：", "To-do: ") + kept;
                inputBox.FocusEnd();
                return;
            }
            if (kept.Length > 0) { inputBox.RealText = kept; inputBox.FocusEnd(); }
        }

        internal void RememberForegroundWindow()
        {
            IntPtr fg = Win32Ui.GetForegroundWindowHandle();
            if (!choosingRegion && fg != Handle) previousForeground = fg;
        }

        public void OpenFresh()
        {
            RememberForegroundWindow();
            if (!hiveBusy && activeReq == null)
            {
                bool resume = HasPopupDraft() && GetLeaderById(attachedTargetBotId) != null;
                ChoosePopupTarget(resume ? attachedTargetBotId : null);
            }
            PresentPopup(true);
        }

        public void OpenForLeader(string botId)
        {
            RememberForegroundWindow();
            if (ChoosePopupTarget(botId)) PresentPopup(!Visible);
        }

        public void OpenWithDroppedFiles(string targetBotId, string[] paths)
        {
            bool wasVisible = Visible;
            RememberForegroundWindow();
            if (!CanOpenAttachment(targetBotId, true)) return;
            List<string> clean = attachedFiles == null ? new List<string>() : new List<string>(attachedFiles);
            HashSet<string> unique = new HashSet<string>(clean, StringComparer.OrdinalIgnoreCase);
            if (paths != null) foreach (string source in paths)
                if (!string.IsNullOrWhiteSpace(source) && unique.Add(source.Trim())) clean.Add(source.Trim());
            if (clean.Count == 0) { OpenForLeader(targetBotId); return; }
            bool trimmedByCap = clean.Count > MaxAttachedFiles;
            if (trimmedByCap) clean.RemoveRange(MaxAttachedFiles, clean.Count - MaxAttachedFiles);
            SetFileList(clean.ToArray(), trimmedByCap);
            PresentPopup(!wasVisible);
        }

        public void OpenWithDroppedText(string targetBotId, string text)
        {
            bool wasVisible = Visible;
            RememberForegroundWindow();
            if (string.IsNullOrWhiteSpace(text) || !CanOpenAttachment(targetBotId, false)) return;
            string bid = attachedTargetBotId;
            attachmentOrigin = previousForeground;
            attachedText = text ?? "";
            string preview = attachedText.Replace("\r\n", " ").Replace('\n', ' ').Trim();
            if (preview.Length > 36) preview = preview.Substring(0, 35) + "…";
            contextLabel.Text = string.IsNullOrEmpty(bid) ? (I18n.T("选中文本：", "Selection · ") + preview) : (I18n.T("发给「", "For ") + GetLeaderNameById(bid) + I18n.T("」：", " · ") + preview);
            UpdateMainViewVisibility();
            PresentPopup(!wasVisible);
        }

        public void OpenForPetDesign(string targetBotId = null)
        {
            RememberForegroundWindow();
            if (!CanOpenAttachment(targetBotId, false)) return;
            if (HasPopupDraft()) { PresentPopup(!Visible); return; }
            petDesignMode = true;
            PresentPopup(true);
            inputBox.RealText = I18n.T("帮我设计一只新桌宠：想要软萌抹茶垂耳兔，头顶小草莓，性格元气爱鼓励人", "Design a new desktop pet for me. Make it a friendly, energetic matcha-green lop bunny with a little strawberry on its head.");
            inputBox.FocusEnd();
        }

        public void OpenWithText(string text, string sourceTag)
        {
            AttachText(text, sourceTag, false);
        }

        public void OpenAndAutoTranslate(string text, string sourceTag)
        {
            AttachText(text, sourceTag, true);
        }

        void AttachText(string text, string sourceTag, bool translate)
        {
            RememberForegroundWindow();
            if (string.IsNullOrWhiteSpace(text) || !CanOpenAttachment(Visible ? GetEffectiveTargetBotId() : null, false)) return;
            attachmentOrigin = previousForeground;
            attachedText = text;
            contextLabel.Text = sourceTag + "   ·   " + I18n.Characters(text.Length);
            PresentPopup(!Visible);
            if (translate && string.IsNullOrWhiteSpace(inputBox.RealText))
                SubmitPrompt(I18n.T("请在中文和英文之间自然翻译，直接输出译文。", "Translate Chinese into natural English and English into natural Chinese. Return only the translation."));
        }

        public void OpenWithImage(byte[] pngBytes, Size imgSize, string sourceTag, string autoPrompt)
        {
            OpenImageFor(Visible ? GetEffectiveTargetBotId() : null, pngBytes, imgSize, sourceTag, autoPrompt);
        }

        internal void OpenImageFor(string bot, byte[] pngBytes, Size imgSize, string sourceTag, string autoPrompt, bool directSnip = false)
        {
            RememberForegroundWindow();
            if (pngBytes == null) return;
            // 重新框选时先保留旧图，只有拿到新图且仍在原助手中才替换。
            if (choosingRegion && replacingPicture != null && replacingPicture == attachedPng)
            {
                if (bot != TargetBotId || IsDisposed || (CanPresent != null && !CanPresent())) return;
                ReleaseAttachedPreview();
                ResetAttachmentIssue();
                attachmentNotice = AttachmentNotice.None;
                statusLabel.Text = "";
            }
            else
            {
                if (!CanOpenAttachment(bot, false, directSnip)) return;
                if (directSnip && attachedPng != null)
                {
                    // 拿到新图才暂存上一份，避免把旧问题一起发出。取消框选不会改动原稿。
                    KeepPopupDraft(CapturePopupDraft());
                    ClearAttachment();
                    inputBox.RealText = "";
                    statusLabel.Text = I18n.T("上一张截图已保留，点「找回草稿」查看", "Your last screenshot is in Drafts.");
                }
            }
            attachmentOrigin = previousForeground;
            attachedPng = pngBytes;
            contextLabel.Text = string.Format("{0}×{1}", imgSize.Width, imgSize.Height);
            PresentPopup(!Visible);
            if (!string.IsNullOrWhiteSpace(autoPrompt) && string.IsNullOrWhiteSpace(inputBox.RealText)) SubmitPrompt(autoPrompt);
        }

        void ClampToWorkingArea(Rectangle wa, bool moveNearCursor, Point cur)
        {
            int margin = WorkingAreaMargin;
            int maxW = Math.Max(360, wa.Width - margin * 2);
            int maxH = Math.Max(320, wa.Height - margin * 2);
            if (Width > maxW || Height > maxH)
            {
                Size = new Size(Math.Min(Width, maxW), Math.Min(Height, maxH));
                LayoutTopChrome();
                LayoutMainBody();
            }

            int targetX = (moveNearCursor || !Visible) ? (cur.X - Width / 2) : Left;
            int targetY = (moveNearCursor || !Visible) ? (cur.Y - Height / 2) : Top;
            int minX = wa.Left + margin;
            int maxX = Math.Max(minX, wa.Right - Width - margin);
            int minY = wa.Top + margin;
            int maxY = Math.Max(minY, wa.Bottom - Height - margin);
            Location = new Point(
                Math.Min(maxX, Math.Max(minX, targetX)),
                Math.Min(maxY, Math.Max(minY, targetY)));
        }

        void PresentPopup(bool moveNearCursor)
        {
            RefreshAgenda();
            Point cur = Cursor.Position;
            Point anchor = Visible && !moveNearCursor ? new Point(Left + Width / 2, Top + Height / 2) : cur;
            Rectangle wa = Screen.FromPoint(anchor).WorkingArea;
            BuildPopupLayout(DetectClampedDpi(BaseDialogW, BaseDialogH, anchor, WorkingAreaMargin), wa);
            ApplyPalette();
            UpdateMainViewVisibility();
            ClampToWorkingArea(wa, moveNearCursor, cur);
            Show();
            // 首次从外部直接划词时，编辑框在 Show 后才有实际字宽和滚动范围。
            if (attachedText != null) LayoutExcerptEditor();
            Activate(); inputBox.Inner.Focus(); Invalidate();
        }

        bool choosingRegion;
        internal void RequestRegion(string autoPrompt)
        {
            if (choosingRegion || RequestScreenSnipWithPrompt == null || IsDisposed) return;
            if (hiveBusy || activeReq != null || openingConversation || savingKnowledge)
            { statusLabel.Text = I18n.T("请先完成当前操作，再框选截图", "Finish the current action before taking a screenshot."); return; }
            if (showAttachCard && attachedPng == null) { statusLabel.Text = I18n.T("请先发送或移除已有附件", "Send or remove existing attachments first."); return; }
            bool restore = Visible;
            string prompt = inputBox.RealText;
            int caret = inputBox.Inner.SelectionStart, length = inputBox.Inner.SelectionLength;
            RememberForegroundWindow();
            replacingPicture = attachedPng;
            choosingRegion = true;
            Hide();
            try { RequestScreenSnipWithPrompt(autoPrompt); }
            finally
            {
                choosingRegion = false;
                replacingPicture = null;
                if (restore && !IsDisposed && !Visible && (CanPresent == null || CanPresent()))
                {
                    Show();
                    Activate();
                    inputBox.Inner.Focus();
                }
                // 系统重新聚焦时有时会全选问题，继续打字就会覆盖原稿。
                if (!IsDisposed && Visible && prompt.Length > 0 && prompt == inputBox.RealText)
                    inputBox.Inner.Select(caret, length);
            }
        }

        void CapturePreviousWindow(string autoPrompt)
        {
            if (CaptureWindowFunc == null) return;
            IntPtr target = previousForeground;
            string targetBot = GetEffectiveTargetBotId();
            if (showAttachCard || hiveBusy || activeReq != null || savingKnowledge) return;
            Hide();
            Timer t = new Timer { Interval = 90 };
            t.Tick += delegate
            {
                t.Stop(); t.Dispose();
                if (IsDisposed || (CanPresent != null && !CanPresent())) return;
                Tuple<byte[], Size> shot = CaptureWindowFunc(target);
                if (shot != null && shot.Item1 != null) OpenImageFor(targetBot, shot.Item1, shot.Item2, I18n.T("窗口截图", "Window capture"), autoPrompt);
                else { PresentPopup(false); statusLabel.Text = I18n.T("原窗口不可用或焦点已变化，请用框选截图", "Window unavailable or focus changed. Try Snip."); }
            };
            t.Start();
        }

        void FillBackToPreviousWindow()
        {
            if (string.IsNullOrWhiteSpace(lastAssistantReply)) { statusLabel.Text = I18n.T("还没有可填回的回复", "No reply to paste yet."); return; }
            if (clipboard == null || !clipboard.PutOnSystemClipboard(new ClipItem { Text = lastAssistantReply.Trim() }))
            { statusLabel.Text = I18n.T("无法复制，请稍后重试", "Could not copy. Please try again."); return; }
            if (replyOrigin == IntPtr.Zero || replyOrigin != previousForeground || Control.FromHandle(replyOrigin) != null)
            {
                statusLabel.Text = I18n.T("回复已复制，请切到目标窗口按 Ctrl+V 粘贴", "Reply copied. Press Ctrl+V in the destination window.");
                return;
            }
            clipboard.PasteTo(replyOrigin, this);
        }

        void ClearAttachment()
        {
            ResetAttachmentIssue();
            ReleaseAttachedPreview();
            insertedInstruction = null;
            attachmentOrigin = IntPtr.Zero;
            fileInfo = null;
            attachedText = null; attachedPng = null; attachedFiles = null; activeFileCategory = ""; attachmentNotice = AttachmentNotice.None;
            for (int i = 0; i < 4; i++) chipBtns[i].Text = DefaultChipLabels[i];
            UpdateMainViewVisibility();
        }

        static string BuildDroppedFilesSummary(string leaderName, AttachmentInfo[] info)
        {
            int dirs = Array.FindAll(info, x => x.IsFolder).Length;
            string unit = dirs == info.Length ? I18n.T(" 个文件夹", dirs == 1 ? " folder" : " folders") : dirs > 0 ? I18n.T(" 项附件", " attachments") : I18n.T(" 个文件", info.Length == 1 ? " file" : " files");
            return I18n.T("发给「", "For ") + leaderName + I18n.T("」  ·  ", "  ·  ") + info.Length + unit;
        }

        static string BuildDroppedFilesShortTag(string[] paths)
        {
            if (paths == null || paths.Length == 0) return I18n.T("附件", "Attachments");
            string first = paths[0].TrimEnd('\\', '/');
            string firstName = Path.GetFileName(first);
            if (string.IsNullOrEmpty(firstName)) firstName = first;
            return paths.Length == 1 ? (I18n.T("附件：", "Files · ") + firstName) : string.Format(I18n.T("附件 {0} 项：{1} 等", "{0} attachments including {1}"), paths.Length, firstName);
        }

        string ClassifyDroppedFiles(AttachmentInfo[] info, string targetBotId)
        {
            if (Array.TrueForAll(info, x => x.IsFolder)) return "folder";
            if (Array.TrueForAll(info, x => x.Kind == AttachmentKind.Sheet)) return "sheet";
            if (Array.TrueForAll(info, x => x.Kind == AttachmentKind.Image)) return "image";
            if (info.Length > 1) return "batch";
            if (info[0].Kind == AttachmentKind.Document) return "doc";

            LeaderBotView lb = GetLeaderById(targetBotId);
            string roleHint = lb != null ? ((lb.OriginalName ?? "") + " " + (lb.OriginalRole ?? "")).ToLowerInvariant() : "";
            if (roleHint.Contains("finance") || roleHint.Contains("reconcil") || roleHint.Contains("accounting") || roleHint.Contains("财务") || roleHint.Contains("对账") || roleHint.Contains("账")) return "sheet";
            if (roleHint.Contains("publisher") || roleHint.Contains("social media") || roleHint.Contains("发布") || roleHint.Contains("选题") || roleHint.Contains("爆款") || roleHint.Contains("自媒体")) return "creator";
            if (roleHint.Contains("office") || roleHint.Contains("meeting notes") || roleHint.Contains("公文") || roleHint.Contains("台账") || roleHint.Contains("纪要")) return "office";
            return "doc";
        }

        void SaveAttachedFilesToKnowledge()
        {
            if (savingKnowledge || attachedFiles == null || attachedFiles.Length == 0) return;
            if (hiveEngine == null || !hiveEngine.IsReady) { ShowAttachmentIssue(I18n.T("助手尚未就绪，附件已保留", "Not connected yet. Your files are safe.")); return; }
            string bot = GetEffectiveTargetBotId(), name = GetLeaderNameById(bot);
            string[] files = (string[])attachedFiles.Clone();
            savingKnowledge = true;
            UpdateMainViewVisibility();
            List<string> failed = new List<string>();
            int saved = 0;
            string error = "";
            Action<int> saveNext = null;
            saveNext = delegate(int idx)
            {
                if (IsDisposed || !IsHandleCreated) return;
                if (idx >= files.Length)
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed) return;
                        savingKnowledge = false;
                        SetFileList(failed.ToArray(), false);
                        string summary = saved > 0 ? I18n.T("已向「", "Saved to ") + name + I18n.T("」的资料库保存 ", " · ") + saved + I18n.T(" 项。", saved == 1 ? " item. " : " items. ") : "";
                        if (failed.Count > 0) summary += I18n.T("还有 ", "Remaining · ") + failed.Count + I18n.T(" 项未完成，已保留。 ", failed.Count == 1 ? " item kept. " : " items kept. ") + error;
                        if (failed.Count == 0) statusLabel.Text = I18n.T("已保存到资料库", "Saved to sources.");
                        else ShowAttachmentIssue(I18n.T("还有 ", "Remaining · ") + failed.Count + I18n.T(" 项未完成。 ", failed.Count == 1 ? " item left. " : " items left. ") + error);
                        AppendTranscript(I18n.T("本机", "Local"), summary);
                    });
                    return;
                }
                string path = files[idx];
                string title = Path.GetFileName(path);
                hiveEngine.SaveFileToLeaderKnowledgeAsync(bot, title, path, delegate(bool ok, string msg)
                {
                    if (ok) saved++;
                    else { failed.Add(path); if (error.Length == 0) error = msg ?? ""; }
                    saveNext(idx + 1);
                });
            };
            saveNext(0);
        }

        void SaveAttachedTextToKnowledge()
        {
            if (savingKnowledge || string.IsNullOrWhiteSpace(attachedText)) return;
            if (hiveEngine == null || !hiveEngine.IsReady) { ShowAttachmentIssue(I18n.T("助手尚未就绪，文字已保留", "Not connected yet. Your text is safe.")); return; }
            string bot = GetEffectiveTargetBotId(), text = attachedText;
            savingKnowledge = true;
            UpdateMainViewVisibility();
            hiveEngine.SaveToLeaderKnowledgeAsync(bot, I18n.T("摘录资料", "Excerpt"), text, delegate(bool ok, string msg)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed) return;
                    savingKnowledge = false;
                    if (ok) ClearAttachment();
                    if (ok) statusLabel.Text = I18n.T("已保存到资料库", "Saved to sources."); else ShowAttachmentIssue(I18n.T("文字已保留。 ", "Your text is safe. ") + msg);
                    AppendTranscript(I18n.T("本机", "Local"), ok ? msg : (I18n.T("文字已保留。 ", "Your text is safe. ") + msg));
                });
            });
        }

        public override void CloseForQuit()
        {
            CancelRequest();
            base.CloseForQuit();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (ResizingPopup && e.KeyCode == Keys.Escape)
            {
                FinishPopupResize(false);
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            if (PictureInspector.RouteKey(this, e) || FileListPreview.RouteKey(this, e)) return;
            if (RunPopupShortcut(e.KeyData))
            {
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            base.OnKeyDown(e);
        }

        void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (inputCueHelper.Composing) return;
            ClipboardManager.PastedAttachment pasted = ClipboardManager.ReadAttachment(e);
            if (pasted != null)
            {
                if (pasted.Error != null) statusLabel.Text = pasted.Error;
                else if (pasted.Files != null) OpenWithDroppedFiles(TargetBotId, pasted.Files);
                else OpenImageFor(TargetBotId, pasted.ImagePng, pasted.ImageSize, I18n.T("粘贴的图片", "Pasted image"), null);
                return;
            }
            if (e.KeyData != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (activeReq == null && !hiveBusy) SubmitPrompt(inputBox.RealText);
            else statusLabel.Text = I18n.T("当前回复尚未结束，输入已保留", "A reply is in progress. Your input is safe.");
        }

        void RunQuickChip(int idx)
        {
            if (activeReq != null || hiveBusy || savingKnowledge) return;
            if (attachedFiles != null && attachedFiles.Length > 0)
            {
                if (idx == 3) { SaveAttachedFilesToKnowledge(); return; }
                string[] prompts;
                if (!FileChipPrompts.TryGetValue(activeFileCategory, out prompts)) prompts = FileChipPrompts["doc"];
                SendQuickInstruction(prompts[idx % 3]);
                return;
            }
            if (attachedText != null && Slots.Instruction(idx) != null)
            { SendQuickInstruction(Slots.Instruction(idx)); return; }
            string[] textPrompts =
            {
                I18n.T("请用一句话概括原文，再列出关键结论和需要我处理的事项。保留原文中的姓名、时间和数字：", "Summarize this in one sentence. Then list the main conclusions and my next steps. Keep all names, dates and figures intact."),
                I18n.T("请用最简单好懂的大白话解释一下这是什么意思、有没有需要注意的坑：", "Explain this in plain English and flag any important caveats."),
                I18n.T("请智能识别语言并翻译：如果是外文请翻译成自然流畅的中文大白话；如果是中文请翻译成地道自然的英文。直接输出译文：", "Translate into natural English. If the text is already in English, translate it into Chinese. Return only the translation."),
                I18n.T("请帮我直接写出自然得体、拿来就能用的回复或润色后的正文（只输出可直接粘贴的内容）：", "Polish this text or draft a natural, appropriate reply. Return only the text I can paste.")
            };
            string[] imgPrompts =
            {
                I18n.T("请按阅读顺序提取图中可见的文字，保留段落、数字和表格结构。看不清的地方标为[不清晰]，不要补写：", "Extract the visible text in reading order. Preserve paragraphs, numbers and table structure. Mark illegible parts as [unclear] and do not guess."),
                I18n.T("请用通俗的话解释这张图中的界面、表格或报错，说明下一步点哪里、怎么填写或排查。看不清时请明确指出：", "Explain this screen, table or error in plain English. Tell me what to click, enter or check next. Point out anything you cannot read."),
                I18n.T("请识别并翻译这张截图里的主要文字内容，直接输出清晰译文：", "Translate the main text in this screenshot into English. Return only the translation."),
                I18n.T("请根据这张截图里的聊天/邮件内容，帮我直接拟一条自然得体的回复：", "Draft an appropriate, natural reply to the message or email in this screenshot.")
            };
            SendQuickInstruction(attachedPng != null ? imgPrompts[idx] : textPrompts[idx]);
        }

        void SendQuickInstruction(string instruction)
        {
            if (!string.IsNullOrWhiteSpace(inputBox.RealText))
            {
                string existing = inputBox.RealText;
                if (!string.IsNullOrEmpty(insertedInstruction) && existing.StartsWith(insertedInstruction, StringComparison.Ordinal))
                    existing = existing.Substring(insertedInstruction.Length);
                insertedInstruction = instruction + " ";
                inputBox.RealText = existing.StartsWith(instruction, StringComparison.Ordinal) ? existing : insertedInstruction + existing;
                inputBox.FocusEnd();
                statusLabel.Text = I18n.T("已加入提问，确认后按 Enter 发送", "Added to the draft. Review and press Enter to send.");
                return;
            }
            SubmitPrompt(instruction);
        }

        string ResolveAttachedPrompt(string userText)
        {
            if (!string.IsNullOrEmpty(attachedText))
                return string.IsNullOrEmpty(userText) ? (I18n.T("请帮我处理或解释下面这段内容：\n\n", "Help me understand the following.\n\n") + attachedText) : (userText + "\n\n---\n" + attachedText);
            if (attachedPng != null && string.IsNullOrEmpty(userText))
                return I18n.T("请帮我看看这张截图里的内容，用简洁大白话说明重点、怎么填写或下一步怎么操作。", "Explain this screenshot in plain English and suggest what to do next.");
            return userText;
        }

        bool HasOtherTurn()
        {
            return hiveEngine != null && hiveEngine.IsReady &&
                hiveEngine.IsConversationBusy(TargetBotId, ResolveConversationIdForBot(TargetBotId));
        }

        void SubmitPrompt(string rawInput)
        {
            if (savingKnowledge || hiveBusy || activeReq != null || openingConversation) { statusLabel.Text = I18n.T("请稍候，当前请求还在处理", "Please wait for the current request to finish."); return; }
            string latest = ResolveConversationIdForBot(TargetBotId);
            if (hiveEngine != null && hiveEngine.IsReady && latest.Length > 0 &&
                attachedConversationId.Length > 0 && attachedConversationId != latest)
            {
                ChoosePopupTarget(TargetBotId);
                statusLabel.Text = I18n.T("对话已切换，未发送。回到原对话可继续编辑。", "Chat changed. Your unsent draft is in the original chat.");
                return;
            }
            string userText = (rawInput ?? "").Trim();
            if (attachedText != null && string.IsNullOrWhiteSpace(attachedText))
            {
                ShowAttachmentIssue(I18n.T("摘录是空的，请补充文字或移除摘录", "The excerpt is empty. Add text or remove it."));
                excerptEditor.Focus();
                return;
            }
            if (!showAttachCard && (userText == TranslateZh || userText == TranslateEn))
            { statusLabel.Text = I18n.T("请粘贴要翻译的文字", "Paste the text to translate."); inputBox.FocusEnd(); return; }
            bool hasFiles = attachedFiles != null && attachedFiles.Length > 0;
            if (string.IsNullOrEmpty(userText) && string.IsNullOrEmpty(attachedText) && attachedPng == null && !hasFiles) return;

            string petLabel = GetPetDisplayName();
            if (hasFiles && HasOtherTurn()) { statusLabel.Text = HiveEngineHost.BusyDraftHint; return; }
            if (hasFiles)
            {
                fileInfo = AttachmentInfo.InspectAll(attachedFiles);
                string problem = AttachmentInfo.FirstProblem(fileInfo);
                welcomePanel.Invalidate();
                if (problem.Length > 0) { ShowAttachmentIssue(problem); return; }
                if (hiveEngine == null || !hiveEngine.IsReady) { ShowAttachmentIssue(I18n.T("助手正在连接，文件已保留，请稍后再发", "Connecting. Your files are safe. Try again shortly.")); return; }
                SubmitDroppedFilesToHive(userText);
                return;
            }

            string localReply;
            bool applied;
            if (attachedPng == null && string.IsNullOrEmpty(attachedText) &&
                AutomaticTaskForm.HandleRequest(this, pal, uiScale, hiveEngine, TargetBotId, userText,
                    RequestTaskResult, out localReply, out applied))
            {
                if (applied && inputBox.RealText.Trim() == userText) inputBox.RealText = "";
                if (localReply.Length > 0 && applied) AppendTranscript(I18n.T("本机", "Local"), localReply);
                statusLabel.Text = localReply;
                if (Visible) inputBox.FocusEnd();
                return;
            }
            if (attachedPng == null && string.IsNullOrEmpty(attachedText) && reminders != null &&
                reminders.TryHandleLocalMessage(userText, GetEffectiveTargetBotId(), out localReply, out applied))
            {
                if (!applied) { statusLabel.Text = localReply; inputBox.FocusEnd(); return; }
                inputBox.RealText = "";
                AppendTranscript(I18n.T("你", "You"), userText);
                AppendTranscript(I18n.T("本机", "Local"), localReply);
                lastAssistantReply = localReply;
                replyOrigin = previousForeground;
                statusLabel.Text = localReply.StartsWith(I18n.T("已设提醒", "Reminder set")) ? I18n.T("退出程序后提醒失效，可在右侧「提醒待办」管理", "Clears on exit. Manage it in Agenda.") :
                    I18n.T("在右侧「提醒待办」查看或管理", "View or manage in Agenda.");
                return;
            }

            if (HasOtherTurn()) { statusLabel.Text = HiveEngineHost.BusyDraftHint; return; }
            bool wantsPetSculpt = PetDesign.IsRequest(userText, petDesignMode);
            if (hiveEngine != null && !hiveEngine.IsReady && !wantsPetSculpt)
            {
                statusLabel.Text = I18n.T("助手正在连接，草稿已保留，请稍后再发", "Connecting. Your draft is safe. Try again shortly.");
                return;
            }
            if (hiveEngine != null && hiveEngine.IsReady && !wantsPetSculpt)
            {
                SubmitToHiveEngine(userText);
                return;
            }

            bool useCustomVision = attachedPng != null && !string.IsNullOrWhiteSpace(settings.AiVisionModel);
            string reqUrl = useCustomVision && !string.IsNullOrWhiteSpace(settings.AiVisionUrl) ? settings.AiVisionUrl : settings.AiBaseUrl;
            if (settings.AiProviderIndex == 5 && string.IsNullOrWhiteSpace(reqUrl)) reqUrl = AiProviderPreset.All[5].BaseUrl;
            string reqModel = useCustomVision ? settings.AiVisionModel : settings.AiModel;
            string reqKey = useCustomVision ? AiClient.ServiceKey(reqUrl, settings.AiVisionKey, settings) : settings.AiApiKey;

            if (string.IsNullOrWhiteSpace(reqKey) && !HiveEngineHost.IsLocalModel(settings.AiProviderIndex, reqUrl))
            {
                statusLabel.Text = I18n.T("请先在右上角连接模型。提醒和待办可以直接使用", "Connect a model first. Reminders and to-dos work offline.");
                return;
            }

            string fullPrompt = ResolveAttachedPrompt(userText);
            byte[] imgToSend = attachedPng;
            PopupDraft directDraft = CapturePopupDraft();
            petDesignMode = false;
            replyOrigin = showAttachCard ? attachmentOrigin : previousForeground;
            string designTarget = TargetBotId;
            lastAssistantReply = "";
            inputBox.RealText = "";
            ClearAttachment();

            AppendTranscript(I18n.T("你", "You"), string.IsNullOrEmpty(userText) ? (imgToSend != null ? I18n.T("[窗口截图]", "[Window capture]") : I18n.T("[选中文本]", "[Selection]")) : userText);
            AppendOutputText(petLabel + "：");
            turnPrefixText = outputBox.Text;
            directStreamRaw.Length = 0;

            sendBtn.Text = I18n.T("停止", "Stop");
            statusLabel.Text = petLabel + I18n.T("正在思考...", "Thinking…");
            if (ThinkingChanged != null) ThinkingChanged(true);

            PetSpec curPet = GetActivePetFunc != null ? GetActivePetFunc() : null;
            int request = ++directRequestId;
            activeReq = AiClient.StreamChatAsync(
                reqUrl, reqKey, reqModel, settings.AiPersona, curPet, history, fullPrompt, imgToSend, wantsPetSculpt,
                delegate(string chunk)
                {
                    if (IsDisposed) return;
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || request != directRequestId || activeReq == null) return;
                        directStreamRaw.Append(chunk);
                        directReplyDirty = true;
                        ScheduleReplyRefresh();
                    });
                },
                delegate(string finalReply)
                {
                    if (IsDisposed) return;
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || request != directRequestId || activeReq == null) return;
                        directReplyDirty = false;
                        replyRefreshTimer.Stop();
                        activeReq = null; RefreshSendAction();
                        if (ThinkingChanged != null) ThinkingChanged(false);

                        int alarms = 0, todosAdded = 0;
                        PetSpec createdPet = null;
                        string cleaned;
                        if (wantsPetSculpt)
                        {
                            cleaned = AiClient.ExtractAiPetSpec(finalReply, out createdPet);
                            if (createdPet == null)
                            {
                                string error = I18n.T("造型信息不完整，已保留描述和原造型", "Incomplete design. Your draft and current look are safe.");
                                SetOutputText(turnPrefixText + error + "\r\n\r\n", true);
                                RecoverPopupDraft(directDraft, error);
                                return;
                            }
                            if (string.IsNullOrWhiteSpace(cleaned))
                                cleaned = createdPet.GetName(settings.Language) + I18n.T("会追着鼠标看，也会探头和撒娇。", " can watch your cursor, peek and cuddle.");
                        }
                        else
                        {
                            cleaned = ReminderEngine.ExtractAndScheduleAiAlarms(finalReply, reminders, out alarms);
                            cleaned = ReminderEngine.ExtractAndAddAiTodos(cleaned, reminders, out todosAdded);
                        }
                        string readable = FormatReadableMarkdown(cleaned);
                        SetOutputText(turnPrefixText + readable, true);

                        lastAssistantReply = readable;
                        history.Add(new ChatTurn { Role = "user", Text = fullPrompt });
                        history.Add(new ChatTurn { Role = "assistant", Text = cleaned });
                        if (history.Count > 12) history.RemoveRange(0, 2);

                        AppendOutputText("\r\n\r\n", true);
                        List<string> notes = new List<string>();
                        if (createdPet != null && SaveCreatedPet != null)
                            notes.Add(SaveCreatedPet(createdPet, designTarget));
                        if (alarms > 0) notes.Add(I18n.T("已挂好闹钟", "Timer set"));
                        if (todosAdded > 0) notes.Add(I18n.T("已加入待办", "To-do saved"));
                        if (notes.Count > 0) { string joined = string.Join(" · ", notes.ToArray()); AppendOutputText(joined + "\r\n\r\n", true); statusLabel.Text = joined; }
                        else statusLabel.Text = I18n.T("回答完成", "Reply complete");

                        if (Visible && settings.VoiceAutoSpeak && voiceEngine != null && !string.IsNullOrWhiteSpace(cleaned)) SpeakReplyWithLeaderVoice(cleaned);
                        Invalidate();
                    });
                },
                delegate(string errMsg)
                {
                    if (IsDisposed) return;
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || request != directRequestId || activeReq == null) return;
                        FlushReplyRefresh();
                        activeReq = null; RefreshSendAction();
                        if (ThinkingChanged != null) ThinkingChanged(false);
                        AppendOutputText(I18n.T("\r\n[提示] ", "\r\n[Note] ") + errMsg + "\r\n\r\n", true);
                        RecoverPopupDraft(directDraft, errMsg.Length <= 32 ? errMsg : I18n.T("回复未完成，请核对后重试", "Reply incomplete. Check before retrying."));
                    });
                });
        }

        void BeginHiveTurn(string targetBot, string userDisplay, string busyStatus, out Action<string, string> onNotice, out Action<string> onError, string failStatus)
        {
            int turn = ++hiveTurnSequence;
            MessageDispatch dispatch = activeDispatch = new MessageDispatch();
            waitingForAccept = true;
            demoTurn = hiveEngine != null && hiveEngine.IsDemoMode;
            stopping = false;
            pendingPopupDraft = CapturePopupDraft();
            replyOrigin = showAttachCard ? attachmentOrigin : previousForeground;
            lastAssistantReply = "";
            string leaderLabel = GetLeaderNameById(targetBot);
            inputBox.RealText = "";
            ClearAttachment();
            petDesignMode = false; lastArtifactPath = "";
            turnMsgOrder.Clear(); turnMsgs.Clear();

            currentTurnBotId = targetBot;
            currentTurnConvId = attachedConversationId.Length > 0 ? attachedConversationId : ResolveConversationIdForBot(targetBot);
            lastReplyBotId = targetBot;

            AppendTranscript(I18n.T("你", "You"), userDisplay);
            AppendOutputText(leaderLabel + (demoTurn ? I18n.T("（演示）：", " (demo) · ") : I18n.T("：", " · ")));
            turnPrefixText = outputBox.Text;

            hiveBusy = true;
            sendBtn.Text = I18n.T("停止", "Stop");
            statusLabel.Text = leaderLabel + busyStatus;
            if (ThinkingChanged != null) ThinkingChanged(true);

            onNotice = delegate(string cid, string notice)
            {
                dispatch.OnAccepted(delegate { RequestStopTurn(turn, cid); });
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)delegate
                {
                    if (turn != hiveTurnSequence || !hiveBusy) return;
                    attachedConversationId = currentTurnConvId = cid;
                    pendingPopupDraft = null;
                    waitingForAccept = false;
                    if (!stopping && !string.IsNullOrWhiteSpace(notice)) statusLabel.Text = notice;
                });
            };
            onError = delegate(string errMsg)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)delegate
                {
                    if (turn != hiveTurnSequence || !hiveBusy) return;
                    PopupDraft draft = pendingPopupDraft;
                    EndPopupTurn();
                    RecoverPopupDraft(draft, string.IsNullOrWhiteSpace(errMsg) ? failStatus : errMsg);
                    AppendOutputText(I18n.T("\r\n[提示] ", "\r\n[Note] ") + errMsg + "\r\n\r\n", true);
                });
            };
        }

        void EndPopupTurn()
        {
            FlushReplyRefresh();
            pendingPopupDraft = null;
            activeDispatch = null;
            hiveBusy = waitingForAccept = stopping = false;
            turnMsgOrder.Clear();
            turnMsgs.Clear();
            RefreshSendAction();
            if (ThinkingChanged != null) ThinkingChanged(false);
        }

        void OnHiveReady(bool ready, string message)
        {
            if (ready || IsDisposed || !IsHandleCreated) return;
            BeginInvoke((Action)delegate
            {
                if (!hiveBusy) return;
                PopupDraft draft = pendingPopupDraft;
                EndPopupTurn();
                RecoverPopupDraft(draft, I18n.T("连接中断，请先查看历史再决定是否重发", "Connection lost. Check chat history before resending."));
            });
        }

        void SubmitDroppedFilesToHive(string userText)
        {
            string[] filesToSend = (string[])attachedFiles.Clone();
            string targetBot = GetEffectiveTargetBotId();
            string shortTag = BuildDroppedFilesShortTag(filesToSend);
            string display = string.IsNullOrEmpty(userText) ? ("[" + shortTag + "]") : (userText + " [" + shortTag + "]");

            Action<string, string> onNotice;
            Action<string> onError;
            BeginHiveTurn(targetBot, display, I18n.T("正在读取文件…", "Reading files…"), out onNotice, out onError, I18n.T("文件未发送，请检查后重试", "Files not sent. Check them and try again."));
            hiveEngine.SendToConversationAsync(targetBot, currentTurnConvId, userText, null, filesToSend, onNotice, onError, activeDispatch);
        }

        void SubmitToHiveEngine(string userText)
        {
            string fullPrompt = ResolveAttachedPrompt(userText);
            byte[] imgToSend = attachedPng;
            string targetBot = GetEffectiveTargetBotId();
            string display = string.IsNullOrEmpty(userText) ? (imgToSend != null ? I18n.T("[窗口截图]", "[Window capture]") : I18n.T("[选中文本]", "[Selection]")) : userText;

            Action<string, string> onNotice;
            Action<string> onError;
            BeginHiveTurn(targetBot, display, I18n.T("正在安排处理...", "Preparing…"), out onNotice, out onError, I18n.T("发送未成功，请检查连接", "Not sent. Check the connection."));

            hiveEngine.SendToConversationAsync(targetBot, currentTurnConvId, fullPrompt, imgToSend, null, onNotice, onError, activeDispatch);
        }

        bool MatchesCurrentTurn(string convId, string botId)
        {
            if (!hiveBusy || string.IsNullOrEmpty(convId)) return false;
            if (!string.IsNullOrEmpty(currentTurnConvId)) return convId == currentTurnConvId;
            if (!string.IsNullOrEmpty(botId) && botId != currentTurnBotId) return false;
            return convId == ResolveConversationIdForBot(currentTurnBotId);
        }

        void OnHiveMessageUpdated(AssistantMessageView mv)
        {
            if (IsDisposed || !IsHandleCreated || mv == null || mv.Role != "assistant" || !hiveBusy) return;
            int turn = hiveTurnSequence;
            BeginInvoke((Action)delegate
            {
                if (IsDisposed || turn != hiveTurnSequence || !MatchesCurrentTurn(mv.ConversationId, mv.BotId)) return;
                if (string.IsNullOrEmpty(currentTurnConvId)) currentTurnConvId = mv.ConversationId;
                if (!turnMsgs.ContainsKey(mv.Id)) turnMsgOrder.Add(mv.Id);
                turnMsgs[mv.Id] = mv;

                pendingReply = mv;
                if (mv.Status == "awaiting_approval" || mv.Status == "error") FlushReplyRefresh();
                else ScheduleReplyRefresh();
            });
        }

        void RenderTurnMessages(AssistantMessageView mv)
        {
            StringBuilder display = new StringBuilder();
            StringBuilder reply = new StringBuilder();
            for (int m = 0; m < turnMsgOrder.Count; m++)
            {
                AssistantMessageView item = turnMsgs[turnMsgOrder[m]];
                if (!string.IsNullOrWhiteSpace(item.Text))
                {
                    string formatted = FormatReadableMarkdown(item.Text.Trim());
                    if (display.Length > 0) display.Append("\r\n");
                    display.Append(formatted);
                    if (reply.Length > 0) reply.Append("\r\n");
                    reply.Append(formatted);
                }
                if (!string.IsNullOrEmpty(item.ActiveToolTitle)) { if (display.Length > 0) display.Append("\r\n"); display.Append(I18n.T("正在处理：", "Working on ")).Append(item.ActiveToolTitle); }
                if (!string.IsNullOrEmpty(item.ErrorText)) { if (display.Length > 0) display.Append("\r\n"); display.Append(I18n.T("[提示] ", "[Note] ")).Append(item.ErrorText); }
                for (int i = 0; i < item.ArtifactTitles.Count; i++)
                {
                    if (display.Length > 0) display.Append("\r\n");
                    display.Append(I18n.T("已生成文件：", "File created · ")).Append(item.ArtifactTitles[i]);
                    if (i < item.ArtifactPaths.Count && !string.IsNullOrEmpty(item.ArtifactPaths[i])) lastArtifactPath = item.ArtifactPaths[i];
                }
            }

            SetOutputText(turnPrefixText + display.ToString(), true);
            lastAssistantReply = reply.ToString();

            if (stopping) return;
            if (mv.Status == "awaiting_approval") statusLabel.Text = I18n.T("有一步操作等你点头确认...", "Waiting for approval…");
            else if (mv.Status == "tool_running") statusLabel.Text = string.IsNullOrEmpty(mv.ActiveToolTitle) ? I18n.T("幕后帮手正在动手...", "Using a tool…") : (I18n.T("正在动手：", "Running ") + mv.ActiveToolTitle);
            else if (mv.Status == "thinking") statusLabel.Text = I18n.T("正在思考与分工...", "Planning…");
            else if (mv.Status == "streaming") statusLabel.Text = I18n.T("正在汇报结果...", "Preparing results…");
            bool hasFile = !showAttachCard && !string.IsNullOrEmpty(lastArtifactPath);
            if (showOpenArtifact != hasFile) UpdateMainViewVisibility();
        }

        void OnHiveTurnFinished(string convId, string msgId, string status)
        {
            if (IsDisposed || !IsHandleCreated) return;
            int turn = hiveTurnSequence;
            BeginInvoke((Action)delegate
            {
                if (IsDisposed || turn != hiveTurnSequence) return;
                if (!hiveBusy && convId == attachedConversationId && statusLabel.Text == HiveEngineHost.BusyDraftHint)
                    statusLabel.Text = HasPopupDraft() ? I18n.T("上一轮已结束，可发送当前草稿", "Ready to send your draft.") : "";
                if (!MatchesCurrentTurn(convId, null)) return;
                bool hasWarning = false;
                foreach (AssistantMessageView part in turnMsgs.Values)
                    if (part.HasWarning) { hasWarning = true; break; }
                EndPopupTurn();

                AppendOutputText("\r\n\r\n", true);
                statusLabel.Text = status == "done" ? (demoTurn ? I18n.T("演示回复 · 未调用 AI", "Demo reply · No AI call") : I18n.T("处理完成", "Done")) :
                    (status == "error" ? I18n.T("处理失败，请检查连接", "Could not finish. Check your connection.") : I18n.T("已停止", "Stopped"));
                if (status == "done" && hasWarning) statusLabel.Text = I18n.T("请核对回复中的注意事项", "Check the notes in the reply.");
                if (Visible && status == "done" && settings.VoiceAutoSpeak && voiceEngine != null && !string.IsNullOrWhiteSpace(lastAssistantReply))
                    SpeakReplyWithLeaderVoice(lastAssistantReply);
                UpdateMainViewVisibility();
                Invalidate();
            });
        }

        string GetEffectiveTargetBotId()
        {
            return !string.IsNullOrEmpty(attachedTargetBotId)
                ? attachedTargetBotId
                : ((hiveEngine != null && !string.IsNullOrEmpty(hiveEngine.ActiveBotId)) ? hiveEngine.ActiveBotId : "");
        }

        void SpeakReplyWithLeaderVoice(string text)
        {
            if (voiceEngine == null || string.IsNullOrWhiteSpace(text)) return;
            string bid = !string.IsNullOrEmpty(lastReplyBotId) ? lastReplyBotId : GetEffectiveTargetBotId();
            voiceEngine.SpeakWithVoice(text, settings != null ? settings.GetVoiceForLeader(bid) : "", settings != null ? settings.GetVoiceRateForLeader(bid) : 0);
        }

        LeaderBotView GetLeaderById(string botId)
        {
            if (hiveEngine == null || string.IsNullOrEmpty(botId)) return null;
            List<LeaderBotView> list = hiveEngine.GetLeaders();
            for (int i = 0; i < list.Count; i++) if (list[i].Id == botId) return list[i];
            return null;
        }

        string ResolveConversationIdForBot(string botId)
        {
            if (hiveEngine == null) return "";
            return string.IsNullOrEmpty(botId) ? (hiveEngine.ActiveConversationId ?? "") : hiveEngine.CurrentChat(botId);
        }

        string GetLeaderNameById(string botId)
        {
            if (hiveEngine != null && !string.IsNullOrEmpty(botId)) { string nm = hiveEngine.GetBotName(botId); if (!string.IsNullOrWhiteSpace(nm)) return nm; }
            return GetHeaderLeaderName();
        }

        string GetHeaderLeaderName()
        {
            if (!string.IsNullOrEmpty(attachedTargetBotId) && hiveEngine != null) { string nm = hiveEngine.GetBotName(attachedTargetBotId); if (!string.IsNullOrWhiteSpace(nm)) return nm; }
            if (hiveEngine != null && hiveEngine.IsReady) { LeaderBotView lb = hiveEngine.GetActiveLeader(); if (lb != null && !string.IsNullOrWhiteSpace(lb.Name)) return lb.Name; }
            return GetPetDisplayName();
        }

        string GetPetDisplayName()
        {
            PetSpec p = GetActivePetFunc != null ? GetActivePetFunc() : null;
            return (p != null && !string.IsNullOrWhiteSpace(p.NameZh)) ? p.GetName(settings.Language) : I18n.T("小蜜", "Honey");
        }

        void CancelRequest()
        {
            if (activeReq != null) { FlushReplyRefresh(); directRequestId++; activeReq.Cancel(); activeReq = null; }
            if (hiveBusy && hiveEngine != null)
            {
                if (stopping) return;
                stopping = true;
                statusLabel.Text = I18n.T("正在停止「", "Stopping ") + GetLeaderNameById(currentTurnBotId) + I18n.T("」…", "…");
                if (waitingForAccept && activeDispatch != null) activeDispatch.RequestStop();
                else RequestStopTurn(hiveTurnSequence, currentTurnConvId);
                return;
            }
            RefreshSendAction();
            statusLabel.Text = I18n.T("已停止", "Stopped");
            if (ThinkingChanged != null) ThinkingChanged(false);
        }

        void RequestStopTurn(int turn, string conversation)
        {
            hiveEngine.StopConversationAsync(conversation, delegate(bool ok)
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke((Action)delegate
                {
                    if (turn != hiveTurnSequence || !hiveBusy) return;
                    stopping = false;
                    if (ok) EndPopupTurn();
                    statusLabel.Text = ok ? I18n.T("已停止", "Stopped") : I18n.T("未确认停止，请检查处理状态", "Could not confirm. Check the request status.");
                });
            });
        }

        void ShowLeadersDropdown()
        {
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            if (hiveEngine != null && hiveEngine.IsReady)
            {
                string currentBotId = GetEffectiveTargetBotId();
                List<LeaderBotView> leaders = hiveEngine.GetLeaders();
                for (int i = 0; i < leaders.Count; i++)
                {
                    LeaderBotView lb = leaders[i];
                    string name = string.IsNullOrWhiteSpace(lb.Name) ? I18n.T("助手", "Assistant") : lb.Name.Trim();
                    string rightHint = null;
                    if (lb.IsPaused)
                    {
                        rightHint = I18n.T("已暂停", "Paused");
                    }
                    else if (!string.IsNullOrWhiteSpace(lb.Role))
                    {
                        string roleTrim = lb.Role.Trim();
                        rightHint = roleTrim.Length > 10 ? (roleTrim.Substring(0, 9) + "…") : roleTrim;
                    }
                    string capturedId = lb.Id;
                    items.Add(TactileMenuItem.Action(
                        name,
                        delegate { OpenForLeader(capturedId); },
                        isChecked: (lb.Id == currentBotId),
                        rightHint: rightHint));
                }
                if (leaders.Count > 0) items.Add(TactileMenuItem.Separator());
                items.Add(TactileMenuItem.Action(
                    I18n.T("+ 添加助手", "+ Add assistant"),
                    delegate { Action cb = RequestCreateLeader; if (cb != null) cb(); }));
            }
            else
            {
                items.Add(TactileMenuItem.Action(I18n.T("助手正在启动，请稍候…", "Starting assistants…"), null, isEnabled: false));
            }
            Rectangle anchorScreenRect = RectangleToScreen(rHeaderLeaders);
            TactilePopupMenu.ShowBelow(this, anchorScreenRect, items, pal, uiScale, S(216));
        }

        void AppendTranscript(string who, string text)
        {
            string body = string.Equals(who, I18n.T("你", "You"), StringComparison.Ordinal) ? (text ?? "") : FormatReadableMarkdown(text);
            AppendOutputText(who + "：" + body + "\r\n\r\n");
            UpdateMainViewVisibility();
        }

        // Lightweight Markdown-to-readable-plain-text formatter for non-technical desktop reading:
        // turns ### Headings -> 【标题】, **bold** -> clean emphasis without raw **,
        // - / * lists -> • bullets, ```code``` -> indented framed blocks, and [text](url) -> text (url).
        internal static string FormatReadableMarkdown(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string norm = raw.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = norm.Split('\n');
            StringBuilder sb = new StringBuilder(norm.Length + 32);
            bool inCodeBlock = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) sb.Append("\r\n");
                string line = lines[i];
                string trimmed = line.Trim();

                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                {
                    if (!inCodeBlock)
                    {
                        string lang = trimmed.Substring(3).Trim();
                        sb.Append(string.IsNullOrEmpty(lang) ? I18n.T("─── 代码 ───", "─── Code ───") : (I18n.T("─── 代码 · ", "─── Code · ") + lang + " ───"));
                        inCodeBlock = true;
                    }
                    else
                    {
                        sb.Append("──────────");
                        inCodeBlock = false;
                    }
                    continue;
                }

                if (inCodeBlock)
                {
                    sb.Append("  ").Append(line);
                    continue;
                }

                if (IsHorizontalRule(trimmed))
                {
                    sb.Append("────────────");
                    continue;
                }

                // ATX Heading (# .. ######)
                int hashCount = 0;
                while (hashCount < trimmed.Length && hashCount < 6 && trimmed[hashCount] == '#') hashCount++;
                if (hashCount > 0 && hashCount < trimmed.Length && (trimmed[hashCount] == ' ' || trimmed[hashCount] == '\t'))
                {
                    string hText = trimmed.Substring(hashCount).Trim().TrimEnd('#').Trim();
                    hText = FormatInlineMarkdown(hText);
                    if (!string.IsNullOrEmpty(hText))
                        sb.Append(I18n.T("【", "[")).Append(hText).Append(I18n.T("】", "]"));
                    continue;
                }

                // Blockquote (> ...)
                if (trimmed.StartsWith(">", StringComparison.Ordinal))
                {
                    string qBody = trimmed.Substring(1);
                    if (qBody.StartsWith(" ", StringComparison.Ordinal)) qBody = qBody.Substring(1);
                    sb.Append("│ ").Append(FormatInlineMarkdown(qBody));
                    continue;
                }

                // Markdown table separator & rows
                if (trimmed.Length >= 3 && trimmed[0] == '|' && trimmed[trimmed.Length - 1] == '|')
                {
                    if (IsTableSeparatorRow(trimmed))
                    {
                        sb.Append("────────────");
                        continue;
                    }
                    sb.Append(FormatTableRow(trimmed));
                    continue;
                }

                // Unordered bullet (- item / * item / + item)
                int leadSpaces = 0;
                while (leadSpaces < line.Length && (line[leadSpaces] == ' ' || line[leadSpaces] == '\t')) leadSpaces++;
                if (leadSpaces + 1 < line.Length &&
                    (line[leadSpaces] == '-' || line[leadSpaces] == '*' || line[leadSpaces] == '+') &&
                    (line[leadSpaces + 1] == ' ' || line[leadSpaces + 1] == '\t'))
                {
                    string itemBody = line.Substring(leadSpaces + 2).TrimStart();
                    string bulletPrefix = leadSpaces >= 2 ? "  ◦ " : "• ";
                    sb.Append(bulletPrefix).Append(FormatInlineMarkdown(itemBody));
                    continue;
                }

                sb.Append(FormatInlineMarkdown(line));
            }
            return sb.ToString();
        }

        static bool IsHorizontalRule(string trimmed)
        {
            if (trimmed.Length < 3) return false;
            char ch = trimmed[0];
            if (ch != '-' && ch != '*' && ch != '_') return false;
            int count = 0;
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] == ch) count++;
                else if (trimmed[i] != ' ' && trimmed[i] != '\t') return false;
            }
            return count >= 3;
        }

        static bool IsTableSeparatorRow(string trimmed)
        {
            bool hasDash = false;
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (c == '-') hasDash = true;
                else if (c != '|' && c != ':' && c != ' ' && c != '\t') return false;
            }
            return hasDash;
        }

        static string FormatTableRow(string trimmed)
        {
            string inner = trimmed.Substring(1, trimmed.Length - 2);
            string[] cells = inner.Split('|');
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < cells.Length; i++)
            {
                if (i > 0) sb.Append("  ｜  ");
                sb.Append(FormatInlineMarkdown(cells[i].Trim()));
            }
            return sb.ToString();
        }

        static string FormatInlineMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder(text.Length);
            int n = text.Length;
            int i = 0;
            var links = new InlineLinks();

            while (i < n)
            {
                // Inline code `...`
                if (text[i] == '`')
                {
                    int end = text.IndexOf('`', i + 1);
                    if (end > i + 1)
                    {
                        sb.Append(text, i + 1, end - i - 1);
                        i = end + 1;
                        continue;
                    }
                }

                // Markdown image ![alt](url) or link [label](url)
                if ((text[i] == '!' && i + 1 < n && text[i + 1] == '[') || text[i] == '[')
                {
                    bool isImg = (text[i] == '!');
                    int openBr = isImg ? i + 1 : i;
                    int closeBr, closePar;
                    if (links.TryRead(text, openBr, out closeBr, out closePar))
                    {
                        string url = text.Substring(closeBr + 2, closePar - closeBr - 2).Trim();
                        if (url.IndexOf(' ') < 0 && (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                            url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                            url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                            url.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ||
                            url.IndexOf('.') > 0))
                        {
                            string label = text.Substring(openBr + 1, closeBr - openBr - 1).Trim();
                            string cleanLabel = FormatInlineMarkdown(label);
                            if (string.IsNullOrEmpty(cleanLabel))
                                sb.Append(url);
                            else
                                sb.Append(cleanLabel).Append(" (").Append(url).Append(')');
                            i = closePar + 1;
                            continue;
                        }
                    }
                }

                // Bold+italic ***...*** or bold **...** or __...__ or ~~...~~
                if (i + 2 < n && text[i] == '*' && text[i + 1] == '*' && text[i + 2] == '*')
                {
                    int end = text.IndexOf("***", i + 3, StringComparison.Ordinal);
                    if (end > i + 3)
                    {
                        sb.Append(FormatInlineMarkdown(text.Substring(i + 3, end - i - 3)));
                        i = end + 3;
                        continue;
                    }
                }
                if (i + 1 < n && text[i] == '*' && text[i + 1] == '*')
                {
                    int end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (end > i + 2)
                    {
                        sb.Append(FormatInlineMarkdown(text.Substring(i + 2, end - i - 2)));
                        i = end + 2;
                        continue;
                    }
                }
                if (i + 1 < n && text[i] == '_' && text[i + 1] == '_')
                {
                    int end = text.IndexOf("__", i + 2, StringComparison.Ordinal);
                    if (end > i + 2)
                    {
                        sb.Append(FormatInlineMarkdown(text.Substring(i + 2, end - i - 2)));
                        i = end + 2;
                        continue;
                    }
                }
                if (i + 1 < n && text[i] == '~' && text[i + 1] == '~')
                {
                    int end = text.IndexOf("~~", i + 2, StringComparison.Ordinal);
                    if (end > i + 2)
                    {
                        sb.Append(FormatInlineMarkdown(text.Substring(i + 2, end - i - 2)));
                        i = end + 2;
                        continue;
                    }
                }

                // Single-asterisk *italic* (only when tightly wrapping non-space content so math like 3 * 4 stays intact)
                if (text[i] == '*' && i + 1 < n && !char.IsWhiteSpace(text[i + 1]) && text[i + 1] != '*')
                {
                    int end = text.IndexOf('*', i + 1);
                    if (end > i + 1 && !char.IsWhiteSpace(text[end - 1]) && (end + 1 >= n || text[end + 1] != '*'))
                    {
                        sb.Append(FormatInlineMarkdown(text.Substring(i + 1, end - i - 1)));
                        i = end + 1;
                        continue;
                    }
                }

                sb.Append(text[i]);
                i++;
            }
            return sb.ToString();
        }

        void PaintHeroCapsule(Graphics g)
        {
            RectangleF rf = new RectangleF(rHeroBar.X + 0.5f, rHeroBar.Y + 0.5f, rHeroBar.Width - 1.0f, rHeroBar.Height - 1.0f);
            float rad = S(13);
            bool focused = inputBox.Inner.Focused;

            // 3-layer warm ambient shadow
            using (GraphicsPath sp1 = UiPaint.MakeRoundRect(new RectangleF(rf.X - 1.0f, rf.Y + 3.6f, rf.Width + 2.0f, rf.Height), rad + 1.0f))
            using (SolidBrush sb1 = new SolidBrush(Color.FromArgb(9, pal.ShadowInk)))
                g.FillPath(sb1, sp1);
            using (GraphicsPath sp2 = UiPaint.MakeRoundRect(new RectangleF(rf.X - 0.4f, rf.Y + 1.8f, rf.Width + 0.8f, rf.Height), rad + 0.4f))
            using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(14, pal.ShadowInk)))
                g.FillPath(sb2, sp2);
            using (GraphicsPath sp3 = UiPaint.MakeRoundRect(new RectangleF(rf.X, rf.Y + 0.9f, rf.Width, rf.Height), rad))
            using (SolidBrush sb3 = new SolidBrush(Color.FromArgb(18, pal.ShadowInk)))
                g.FillPath(sb3, sp3);

            // Solid pal.Surface interior so borderless inputBox blends 100% seamlessly
            using (GraphicsPath gp = UiPaint.MakeRoundRect(rf, rad))
            {
                using (SolidBrush fill = new SolidBrush(pal.Surface))
                    g.FillPath(fill, gp);

                if (focused)
                {
                    float spread = Math.Max(1.4f, 1.5f * uiScale);
                    RectangleF haloRect = new RectangleF(rf.X - spread, rf.Y - spread, rf.Width + spread * 2f, rf.Height + spread * 2f);
                    using (GraphicsPath hgp = UiPaint.MakeRoundRect(haloRect, rad + spread))
                    using (Pen halo = new Pen(Color.FromArgb(48, pal.Accent), Math.Max(2.6f, 2.8f * uiScale)))
                        g.DrawPath(halo, hgp);
                    using (Pen pen = new Pen(Color.FromArgb(228, pal.Accent), Math.Max(1.3f, 1.35f * uiScale)))
                        g.DrawPath(pen, gp);
                }
                else
                {
                    Color crispBorder = UiPaint.Blend(pal.Hairline, pal.SubText, 0.16f);
                    using (Pen pen = new Pen(crispBorder, Math.Max(1.2f, 1.2f * uiScale)))
                        g.DrawPath(pen, gp);
                }
            }

            CursorToys.DrawSvgCursor(g, CursorToys.Tangerine, rHeroBar.Left + S(13), rHeroBar.Top + (rHeroBar.Height - S(24)) / 2, S(24));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            // Subtle warm top header sheen
            using (SolidBrush hdrBr = new SolidBrush(Color.FromArgb(110, pal.SurfaceLift)))
                g.FillRectangle(hdrBr, 1, 1, Width - 2, S(51));

            Font fTitle = UiFonts.GetPx(18f * uiScale, FontStyle.Bold);
            Font fSmall = UiFonts.ControlText(uiScale);
            Font fMicro = UiFonts.Caption(uiScale);

            string leaderName = GetHeaderLeaderName();
            bool demo = hiveEngine != null && hiveEngine.IsReady && hiveEngine.IsDemoMode;
            string modeTag = demo ? I18n.T(" · 演示模式，尚未连接 AI", " · Demo mode") :
                (hiveEngine != null && !hiveEngine.IsReady ? I18n.T(" · 正在连接…", " · Connecting…") : "");
            int titleEnd = savedDraftBtn.Visible ? savedDraftBtn.Left : rHeaderLeaders.Left;
            int maxTitleW = Math.Max(S(72), titleEnd - S(28));
            int measNameW = Math.Min(maxTitleW, (int)Math.Ceiling(g.MeasureString(leaderName, fTitle).Width) + S(2));
            DrawLeftText(g, leaderName, fTitle, pal.Text, new RectangleF(S(20), S(11), measNameW, S(30)));
            if (!string.IsNullOrEmpty(modeTag) && S(20) + measNameW < titleEnd - S(24))
                DrawLeftText(g, modeTag, fSmall, pal.Muted, new RectangleF(S(20) + measNameW, S(12), titleEnd - S(26) - measNameW, S(30)));

            // Tactile ceramic leader switcher dropdown pill with crisp vector chevron
            bool hovLeaders = (hoveredHeaderBtn == 3);
            Rectangle ldrKeycap = new Rectangle(rHeaderLeaders.X, rHeaderLeaders.Y + S(1), rHeaderLeaders.Width, Math.Max(16, rHeaderLeaders.Height - S(3)));
            UiPaint.FillTactileButton(g, ldrKeycap, S(8), hovLeaders ? pal.AccentSoft : pal.Surface, hovLeaders ? pal.Accent : pal.Hairline, false, hovLeaders, false);
            Color ldrInk = hovLeaders ? pal.Accent : pal.SubText;
            using (SolidBrush lt = new SolidBrush(ldrInk))
                g.DrawString(I18n.T("切换助手", "Switch"), fSmall, lt, new RectangleF(ldrKeycap.X + S(6), ldrKeycap.Y, ldrKeycap.Width - S(20), ldrKeycap.Height), SfCenter);
            float cvX = ldrKeycap.Right - S(11), cvY = ldrKeycap.Top + ldrKeycap.Height * 0.5f, cvD = Math.Max(2.6f, 2.8f * uiScale);
            using (Pen cvPen = new Pen(ldrInk, Math.Max(1.3f, 1.45f * uiScale)))
            {
                cvPen.StartCap = cvPen.EndCap = LineCap.Round; cvPen.LineJoin = LineJoin.Round;
                g.DrawLines(cvPen, new[] { new PointF(cvX - cvD, cvY - cvD * 0.45f), new PointF(cvX, cvY + cvD * 0.55f), new PointF(cvX + cvD, cvY - cvD * 0.45f) });
            }

            DrawHeaderGhost(g, rHeaderWorkbench, I18n.T("工作台", "Studio"), fSmall, hoveredHeaderBtn == 4);
            if (demo)
            {
                UiPaint.FillTactileButton(g, rHeaderSettings, S(8), pal.AccentSoft, pal.Accent, false, hoveredHeaderBtn == 1, false);
                using (SolidBrush ink = new SolidBrush(pal.Accent))
                    g.DrawString(I18n.T("连接模型", "Connect AI"), fSmall, ink, rHeaderSettings, SfCenter);
            }
            else DrawHeaderGhost(g, rHeaderSettings, I18n.T("模型设置", "Models"), fSmall, hoveredHeaderBtn == 1);
            PaintCloseButton(g, hoveredHeaderBtn == 2);
            UiPaint.DrawInsetDivider(g, 1, Width - 1, S(52), pal.Hairline);

            // Elevated #FFFFFF Spotlight Command Capsule
            PaintHeroCapsule(g);

            // Grounded 3-layer stoneware keycap footer
            PaintFooterTray(g, Height - S(42));
            bool statusInTray = Height < S(545) && statusLabel.Visible;
            if (!statusInTray && excerptEditor.Focused)
            {
                int fy = Height - S(32);
                int kx = DrawKeycapHint(g, S(20), fy, "↵", I18n.T("换行", "New line"), fMicro);
                kx = DrawKeycapHint(g, kx + S(14), fy, "Ctrl+Z", I18n.T("撤销", "Undo"), fMicro);
                kx = DrawKeycapHint(g, kx + S(14), fy, "Ctrl+A", I18n.T("全选", "Select all"), fMicro);
                DrawKeycapHint(g, kx + S(14), fy, "Esc", I18n.T("收起", "Hide"), fMicro);
            }
            else if (!statusInTray && (outputBox.TextLength == 0 || showAttachCard || string.IsNullOrWhiteSpace(statusLabel.Text)))
            {
                int fy = Height - S(32), kx = S(20);
                kx = DrawKeycapHint(g, kx, fy, "↵", sendBtn.Text == I18n.T("停止", "Stop") ? I18n.T("发送", "Send") : sendBtn.Text, fMicro);
                string voiceHint = settings.Hotkeys.AvailableHint(HotkeySet.IdVoice);
                if (showAttachCard && attachedFiles == null)
                    kx = DrawKeycapHint(g, kx + S(12), fy, "Alt+1–4", string.IsNullOrWhiteSpace(inputBox.RealText) ? I18n.T("选一项发送", "Click to send") : I18n.T("填入指令", "Add prompt"), fMicro);
                else if (Width >= S(625) && voiceHint.Length > 0)
                    kx = DrawKeycapHint(g, kx + S(12), fy, voiceHint, I18n.T("语音", "Voice"), fMicro);
                if (((!showAttachCard && outputBox.TextLength > 0) || attachedFiles != null) && kx + S(126) < agendaBtn.Left) kx = DrawKeycapHint(g, kx + S(12), fy, "Alt+O", I18n.T("选文件", "Attach"), fMicro);
                if (kx + S(146) < agendaBtn.Left) kx = DrawKeycapHint(g, kx + S(12), fy, "Shift+Enter", I18n.T("换行", "New line"), fMicro);
                if (kx + S(90) < agendaBtn.Left) DrawKeycapHint(g, kx + S(12), fy, "Esc", I18n.T("收起", "Hide"), fMicro);
            }

            if (dragOverActive)
            {
                using (Pen dropPen = new Pen(Color.FromArgb(215, pal.Accent), 2.0f))
                    g.DrawRectangle(dropPen, 1, 1, Width - 3, Height - 3);
            }
            PaintResizeGrip(g);
            PaintOuterHairline(g, dragOverActive ? pal.Accent : pal.Hairline);
        }

        void DrawHeaderGhost(Graphics g, Rectangle rect, string text, Font font, bool hovered)
        {
            if (hovered)
            {
                using (GraphicsPath gp = UiPaint.MakeRoundRect(rect, S(7)))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(18, pal.Text)))
                    g.FillPath(br, gp);
            }
            using (SolidBrush tb = new SolidBrush(hovered ? pal.Text : pal.SubText))
                g.DrawString(text, font, tb, rect, SfCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (StartPopupResize(e)) return;
            if (rClose.Contains(e.Location)) { Hide(); return; }
            if (rHeaderLeaders.Contains(e.Location)) { ShowLeadersDropdown(); return; }
            if (rHeaderWorkbench.Contains(e.Location)) { Action cb = RequestOpenWorkbench; if (cb != null) cb(); return; }
            if (rHeaderSettings.Contains(e.Location)) { Hide(); Action cb = RequestOpenAiSettings; if (cb != null) cb(); return; }
            if (e.Y < S(52)) BeginHeaderDrag(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (StepHeaderDrag(e.Location) || MovePopupResize(e.Location)) return;
            int hh = rHeaderSettings.Contains(e.Location) ? 1 : (rClose.Contains(e.Location) ? 2 : (rHeaderLeaders.Contains(e.Location) ? 3 : (rHeaderWorkbench.Contains(e.Location) ? 4 : 0)));
            if (hh != hoveredHeaderBtn)
            {
                hoveredHeaderBtn = hh;
                hoverClose = (hh == 2);
                Cursor = hh > 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (reminders != null) { reminders.ListChanged -= RefreshAgenda; reminders.TodosChanged -= RefreshAgenda; }
                ReleaseAttachedPreview();
                if (inputCueHelper != null) inputCueHelper.Cleanup();
                if (hiveEngine != null) { hiveEngine.MessageUpdated -= OnHiveMessageUpdated; hiveEngine.TurnFinished -= OnHiveTurnFinished; hiveEngine.ReadyChanged -= OnHiveReady; }
                CancelRequest();
                replyRefreshTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // Keeps the placeholder cue visible even when the multiline input box has focus and is empty,
        // while stepping aside cleanly on typing or Chinese IME composition.
        sealed class FocusedCueHelper : NativeWindow
        {
            const int WM_PAINT = 0x000F;
            const int WM_PRINTCLIENT = 0x0318;
            const int WM_SETFOCUS = 0x0007;
            const int WM_KILLFOCUS = 0x0008;
            const int WM_IME_STARTCOMPOSITION = 0x010D;
            const int WM_IME_ENDCOMPOSITION = 0x010E;

            readonly TextBox inner;
            readonly Func<string> getPlaceholder;
            readonly Func<Color> getPlaceholderColor;
            bool attached;
            bool cueDrawn;
            bool imeComposing;
            public bool Composing { get { return imeComposing; } }

            public FocusedCueHelper(TextBox textBox, Func<string> placeholderProvider, Func<Color> colorProvider)
            {
                inner = textBox;
                getPlaceholder = placeholderProvider;
                getPlaceholderColor = colorProvider;
                inner.HandleCreated += OnHandleCreated;
                inner.HandleDestroyed += OnHandleDestroyed;
                inner.TextChanged += OnTextChanged;
                if (inner.IsHandleCreated) Attach();
            }

            void Attach()
            {
                if (attached || inner.IsDisposed || !inner.IsHandleCreated) return;
                AssignHandle(inner.Handle);
                attached = true;
            }

            void Detach()
            {
                if (!attached) return;
                ReleaseHandle();
                attached = false;
            }

            void OnHandleCreated(object sender, EventArgs e) { Attach(); }
            void OnHandleDestroyed(object sender, EventArgs e) { cueDrawn = false; imeComposing = false; Detach(); }

            void OnTextChanged(object sender, EventArgs e)
            {
                if (inner.IsDisposed || !inner.IsHandleCreated) return;
                if (cueDrawn && inner.TextLength > 0)
                {
                    cueDrawn = false;
                    inner.Invalidate();
                }
                else if (inner.Focused && inner.TextLength == 0 && !imeComposing)
                {
                    inner.Invalidate();
                }
            }

            public void Cleanup()
            {
                inner.HandleCreated -= OnHandleCreated;
                inner.HandleDestroyed -= OnHandleDestroyed;
                inner.TextChanged -= OnTextChanged;
                Detach();
            }

            void DrawCue(Graphics g)
            {
                if (g == null || !inner.Focused || inner.TextLength > 0 || imeComposing) return;
                string cue = getPlaceholder != null ? getPlaceholder() : "";
                if (string.IsNullOrEmpty(cue)) return;
                Color col = getPlaceholderColor != null ? getPlaceholderColor() : WarmPalette.Default.Muted;
                Rectangle r = new Rectangle(2, 0, Math.Max(1, inner.ClientSize.Width - 4), Math.Max(1, inner.ClientSize.Height));
                g.TextRenderingHint = UiFonts.Rendering;
                TextRenderer.DrawText(g, cue, inner.Font, r, col,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                cueDrawn = true;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_IME_STARTCOMPOSITION)
                {
                    imeComposing = true;
                    cueDrawn = false;
                    if (!inner.IsDisposed && inner.IsHandleCreated) inner.Invalidate();
                }
                else if (m.Msg == WM_IME_ENDCOMPOSITION || m.Msg == WM_KILLFOCUS)
                {
                    imeComposing = false;
                    if (!inner.IsDisposed && inner.IsHandleCreated) inner.Invalidate();
                }

                base.WndProc(ref m);

                if (m.Msg == WM_PAINT)
                {
                    if (inner.Focused && inner.TextLength == 0 && !imeComposing)
                    {
                        using (Graphics g = Graphics.FromHwnd(inner.Handle))
                            DrawCue(g);
                    }
                    else if (inner.TextLength > 0)
                    {
                        cueDrawn = false;
                    }
                }
                else if (m.Msg == WM_PRINTCLIENT && m.WParam != IntPtr.Zero)
                {
                    if (inner.Focused && inner.TextLength == 0 && !imeComposing)
                    {
                        using (Graphics g = Graphics.FromHdc(m.WParam))
                            DrawCue(g);
                    }
                }
                else if (m.Msg == WM_SETFOCUS)
                {
                    if (!inner.IsDisposed && inner.IsHandleCreated) inner.Invalidate();
                }
                else if (m.Msg == WM_KILLFOCUS)
                {
                    cueDrawn = false;
                    imeComposing = false;
                    if (!inner.IsDisposed && inner.IsHandleCreated) inner.Invalidate();
                }
            }
        }
    }
}
