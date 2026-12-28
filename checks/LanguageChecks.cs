using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        // 托盘和更多工具都在用户出手前说明下一步，常用操作应能在普通屏幕上一屏显示。
        static void CheckBilingualTray()
        {
            for (int lang = 0; lang < 2; lang++)
            {
                string hide = Strings.TrayVisibility(lang, false);
                string show = Strings.TrayVisibility(lang, true);
                if (hide != (lang == 1 ? "Hide all windows" : "隐藏所有窗口") ||
                    show != (lang == 1 ? "Show assistant" : "显示助手") ||
                    show == Strings.TrayPause(lang, true))
                    throw new Exception("恢复助手与暂停桌宠的提示不正确。");
                var rows = new System.Collections.Generic.List<TactileMenuItem>();
                rows.Add(TactileMenuItem.Action("Toggle", delegate { }, isChecked: true, revealChecked: false));
                if (!rows[0].IsChecked || TactilePopupMenu.FindFirstCheckedIndex(rows) != -1)
                    throw new Exception("底部开关错误地改变了菜单的初始滚动位置。");
                rows.Add(TactileMenuItem.Action("Choice", delegate { }, isChecked: true));
                if (TactilePopupMenu.FindFirstCheckedIndex(rows) != 1)
                    throw new Exception("选项列表仍应自动显示当前选择。");
                rows.Clear();
                for (int i = 0; i < 12; i++)
                {
                    if (i == 6) rows.Add(TactileMenuItem.Separator());
                    rows.Add(TactileMenuItem.Action(i == 0 ? Strings.TrayOpen(lang) : hide, delegate { }));
                }
                foreach (float scale in new[] { 1.0f, 2.5f })
                {
                    using (var shot = TactilePopupMenu.RenderPreviewBitmap(rows, WarmPalette.Default, scale, 200, 0))
                    {
                        // 预览图另含阴影的上下留白，只核对能否容纳全部 12 行。
                        int content = shot.Height - (int)Math.Round(18 * scale) - (int)Math.Round(28 * scale);
                        if (content < 12 * (int)Math.Round(38 * scale)) throw new Exception("可用的工作区足够，操作菜单仍有截断。");
                    }
                }
            }
        }

        // 真实控件来回切换，不能把切换语言当作一次编辑或提交。
        internal static void BilingualWindows()
        {
            int original = I18n.English ? 1 : 0;
            try
            {
                I18n.Use(0);
                CheckBilingualTray();
                var settings = new UserSettings { Language = 0, ThemeMode = 0, AiProviderIndex = 6 };
                var history = new ClipboardManager();
                using (var reminders = new ReminderEngine())
                using (Icon icon = DesktopPet.CreateCapybaraIcon())
                using (var sound = new AudioEngine(true))
                using (var studio = new StudioWindow(settings, new PetLibrary(), sound, reminders, icon))
                using (var quick = new AiPopupWindow(settings, reminders, history, icon))
                using (var clips = new ClipboardWindow(history, icon))
                {
                    studio.Show();
                    CheckTeamScrollTargets(studio);
                    studio.SelectTab(3);
                    quick.OpenFresh();
                    Application.DoEvents();
                    var paint = Field<RoundInputBox>(studio, "tbPaintPrompt");
                    var provider = Field<RoundDropdown>(studio, "cbProvider");
                    int chosen = provider.SelectedIndex;
                    var persona = Field<RoundSegmented>(studio, "segPersona");
                    int style = persona.SelectedIndex;
                    var model = Field<RoundInputBox>(studio, "tbModel");
                    var todo = Field<RoundInputBox>(studio, "tbTodo");
                    var chat = Field<Control>(studio, "chatInput");
                    var query = Field<RoundInputBox>(quick, "inputBox");
                    var search = Field<RoundInputBox>(clips, "searchBox");
                    chat.Text = "未发送 · sample";
                    query.RealText = "To-do: check 团队";
                    model.RealText = "local-test-model";
                    todo.RealText = "草稿 · to-do";
                    search.RealText = "检索";
                    var bot = new LeaderBotView { Defaults = BuiltInCopy.For("secretary"), Name = "小蜜", Role = "自定义职责" };
                    var renamed = new LeaderBotView { Defaults = BuiltInCopy.For("secretary"), Name = "我的小蜜" };
                    var market = new OfficialMarketItem { Id = "playbook:pb-weekly", Name = "周报整理", Pitch = "原始介绍" };
                    foreach (int language in new[] { 1, 0, 1, 0 })
                    {
                        settings.Language = language;
                        I18n.Use(language);
                        studio.RefreshLanguage();
                        quick.RefreshLanguage();
                        clips.RefreshLanguage();
                        Application.DoEvents();
                        bool en = language == 1;
                        if (paint.RealText != "Shared draft" && !(en ? paint.RealText.StartsWith("A round") : paint.RealText.StartsWith("一只")))
                            throw new Exception("造宠示例没有跟随语言");
                        if (en) paint.Inner.Text = "Shared draft";
                        if (paint.RealText != "Shared draft") throw new Exception("切换时覆盖了用户的造宠描述");
                        if (provider.SelectedIndex != chosen || persona.SelectedIndex != style || model.RealText != "local-test-model" ||
                            chat.Text != "未发送 · sample" || query.RealText != "To-do: check 团队" ||
                            todo.RealText != "草稿 · to-do" || search.RealText != "检索")
                            throw new Exception("切换语言重置了草稿、搜索或未应用的模型设置");
                        if (Field<Control>(studio, "btnInbox").Text != (en ? "Inbox" : "今日收集箱") ||
                            Field<Control>(studio, "btnAddTodo").Text != (en ? "Add" : "添加") ||
                            Field<Control>(quick, "sendBtn").Text != ReminderEngine.SubmitLabel(query.RealText) ||
                            search.PlaceholderText != (en ? "Search clipboard history" : "搜索剪贴板历史"))
                            throw new Exception("切换后的操作文字不一致 " + Field<Control>(quick, "sendBtn").Text);
                        if (bot.Name != (en ? "Honey" : "小蜜") || bot.Role != "自定义职责" || renamed.Name != "我的小蜜" ||
                            market.Name != (en ? "Weekly recap" : "周报整理") || market.OriginalName != "周报整理")
                            throw new Exception("内置助手的显示名称或自定义名称发生意外变化");
                    }
                    I18n.Use(1);
                    settings.Language = 1;
                    quick.RefreshLanguage();
                    Call(quick, "SubmitPrompt", "Please translate this text. ");
                    if (Field<Control>(quick, "statusLabel").Text != "Paste the text to translate.")
                        throw new Exception("空翻译被当作正常提问");
                    if (!Field<Control>(studio, "lblAssistCost").Text.StartsWith("今日")) throw new Exception("中文用量标签不正确");
                    studio.RefreshLanguage();
                    if (!Field<Control>(studio, "lblAssistCost").Text.StartsWith("Today"))
                        throw new Exception("用量标签仍是中文");
                    CheckDraftLanguage(quick, settings);
                    quick.Hide();
                    studio.Hide();
                }
                var raw = JsonValue.Object().Set("role","assistant").Set("parts", JsonValue.Array().Add(
                    JsonValue.Object().Set("type","text").Set("text","在。")));
                I18n.Use(1);
                if (HiveEngineHost.ParseMessage("sample", raw).Text != "在。")
                    throw new Exception("翻译不能修改真实回复");
                raw.Set("modelRoute", JsonValue.Object().Set("providerId", "mock"));
                if (!HiveEngineHost.ParseMessage("sample", raw).Text.StartsWith("Hi!"))
                    throw new Exception("演示消息没有使用界面语言");
            }
            finally { I18n.Use(original); }
        }

        static void CheckDraftLanguage(AiPopupWindow quick, UserSettings settings)
        {
            // 一份带文件夹的草稿跨语言恢复后，提示仍准确，文件本身没有改动。
            string folder = Path.Combine(VerificationSession.Root, "local-sample");
            Directory.CreateDirectory(folder);
            try
            {
                I18n.Use(0);
                settings.Language = 0;
                quick.OpenWithDroppedFiles(null, new[] { folder });
                object draft = Call(quick, "CapturePopupDraft");
                if (!Field<Control>(quick, "attachNoticeLabel").Text.Contains("顶层"))
                    throw new Exception("文件夹提示缺失");
                I18n.Use(1);
                settings.Language = 1;
                quick.RefreshLanguage();
                Call(quick, "RestorePopupDraft", draft);
                string caption = Field<Control>(quick, "contextLabel").Text;
                if (!caption.Contains("1 folder") || caption.Contains("folders") ||
                    !Field<Control>(quick, "attachNoticeLabel").Text.Contains("top-level") ||
                    Field<string[]>(quick, "attachedFiles")[0] != folder)
                    throw new Exception("恢复后附件提示不是英文或文件夹已经变更 " + caption);
                Call(quick, "ClearAttachment");
                quick.OpenWithText("A", "Selection");
                if (!Field<Control>(quick, "contextLabel").Text.EndsWith("1 character"))
                    throw new Exception("单字符选区的数量提示不正确");
                Call(quick, "ClearAttachment");
            }
            finally
            {
                I18n.Use(1);
                settings.Language = 1;
            }
        }

        static void CheckTeamScrollTargets(StudioWindow studio)
        {
            studio.SelectTab(4);
            TactileScrollState scroll = Field<TactileScrollState>(studio, "a2aScroll");
            foreach (int section in new[] { 0, 3, 1, 2, 0 })
            {
                Call(studio, "ScrollA2AToSection", section, false);
                studio.Refresh();
                Rectangle view = Field<Rectangle>(studio, "rA2AViewport");
                var hits = Field<System.Collections.IList>(studio, "a2aHitRegions");
                string firstAction = new[] { "team.invite", "board.create", "deleg.copycard", "workbench.open" }[section];
                bool found = false;
                for (int i = 0; i < hits.Count; i++)
                {
                    object hit = hits[i];
                    Type t = hit.GetType();
                    string action = (string)t.GetField("Action").GetValue(hit);
                    Rectangle box = (Rectangle)t.GetField("Rect").GetValue(hit);
                    var point = new Point(box.Left + box.Width / 2, box.Top + box.Height / 2);
                    if (!view.Contains(point)) continue;
                    if ((int)Call(studio, "HitTestHover", point) != (int)t.GetField("HoverId").GetValue(hit))
                        throw new Exception("好友互联按钮和滚动位置不匹配 " + action);
                    if (action == firstAction) found = true;
                }
                if (!found) throw new Exception("好友互联跳转后缺少可点击入口 " + firstAction + " " + scroll.OffsetPx);
            }
        }

        static string ExportBook(HiveEngineHost host, string bot)
        {
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                string path = "", error = "";
                host.OpenOrExportLeaderHandbookAsync(bot, false, delegate(string file, string issue)
                { path = file; error = issue; done.Set(); });
                if (!done.WaitOne(30000) || !File.Exists(path)) throw new Exception("守则导出失败 " + error);
                return path;
            }
        }

        // 用独立角色往返编辑两种语言的守则，核对最后一项技能和带括号的适用条件。
        static void CheckHandbookLanguages(HiveEngineHost host)
        {
            int original = I18n.English ? 1 : 0;
            try
            {
                string id = host.InvokeSync("bot.create", JsonValue.Object().Set("name", "Dana").Set("role", "Review"), 15000).GetString("id");
                I18n.Use(1);
                Call(host, "SyncReplyLanguage");
                if (!Field<bool>(host, "repliesInEnglish")) throw new Exception("本机引擎没有切换至英文");
                string file = ExportBook(host, id);
                string en = File.ReadAllText(file), error;
                if (!en.Contains("## Role") || !en.Contains("## Instructions and tone") || !en.Contains("## Skills") ||
                    !en.Contains("## Long-term memory") || !en.Contains("### Preferences") ||
                    !en.Contains("### Project context") || !en.Contains("### Recent facts"))
                    throw new Exception("英文守则栏目缺失");
                StringBuilder skills = new StringBuilder();
                for (int i = 1; i <= 8; i++)
                    skills.AppendLine("- **Review " + i + "** (On request (P" + i + "))").AppendLine("  1. Check item " + i);
                en = en.Replace("## Skills", "## Skills\r\n" + skills)
                       .Replace("### Preferences", "### Preferences\r\n- Plain language")
                       .Replace("### Project context", "### Project context\r\n- 项目 A")
                       .Replace("### Recent facts", "### Recent facts\r\n- Week 1");
                I18n.Use(0);
                Call(host, "SyncReplyLanguage");
                if (Field<bool>(host, "repliesInEnglish")) throw new Exception("本机引擎没有切回中文");
                File.WriteAllText(file, en, new UTF8Encoding(true));
                if (!host.SyncLeaderHandbookFromFile(file, out error)) throw new Exception(error);
                if (ExportBook(host, id) != file) throw new Exception("同一角色的两种语言必须使用同一个文件");
                string zh = File.ReadAllText(file);
                if (!zh.Contains("## 掌握的做法") || !zh.Contains("适用时机：On request (P8)）") ||
                    !zh.Contains("1. Check item 8") || !zh.Contains("Plain language") || !zh.Contains("项目 A") || !zh.Contains("Week 1"))
                    throw new Exception("英文守则转成中文后丢失了技能步骤、条件或记忆");
                I18n.Use(1);
                File.WriteAllText(file, zh.Replace("Check item 1", "Review the brief").Replace("Week 1", "Week 2"), new UTF8Encoding(true));
                if (!host.SyncLeaderHandbookFromFile(file, out error)) throw new Exception(error);
                en = File.ReadAllText(ExportBook(host, id));
                if (!en.Contains("**Review 1** (On request (P1))") || !en.Contains("1. Review the brief") ||
                    !en.Contains("1. Check item 8") || !ReadSegment(host, id, "preference").Contains("Plain language") ||
                    !ReadSegment(host, id, "context").Contains("项目 A") || !ReadSegment(host, id, "fact").Contains("Week 2"))
                    throw new Exception("中文守则转回英文后丢失了条件、步骤或记忆");
                Console.WriteLine("[PASS] 中英文守则双向编辑、括号与第八项技能");
            }
            finally { I18n.Use(original); }
        }

        internal static void EnglishActions()
        {
            int original = I18n.English ? 1 : 0;
            try
            {
                I18n.Use(1);
                VoiceCommand command;
                if (!VoiceEngine.TryParseVoiceCommand("Please go to the edge.", out command) || command.Kind != VoiceCommandKind.DockToEdge ||
                    !VoiceEngine.TryParseVoiceCommand("Follow me", out command) || command.Kind != VoiceCommandKind.FollowMouse ||
                    !VoiceEngine.TryParseVoiceCommand("Stay here!", out command) || command.Kind != VoiceCommandKind.StayPut ||
                    !VoiceEngine.TryParseVoiceCommand("Open Studio", out command) || command.Kind != VoiceCommandKind.OpenWorkbench ||
                    !VoiceEngine.TryParseVoiceCommand("Switch to assistant River Otter", out command) || command.TargetName != "River Otter" ||
                    !VoiceEngine.TryParseVoiceCommand("Stop working", out command) || command.Kind != VoiceCommandKind.StopWork ||
                    VoiceEngine.TryParseVoiceCommand("Stop working?", out command) ||
                    VoiceEngine.TryParseVoiceCommand("Why did it stop working", out command) ||
                    VoiceEngine.TryParseVoiceCommand("Switch to English", out command) ||
                    VoiceEngine.TryParseVoiceCommand("Please stay here until five", out command) ||
                    VoiceEngine.FriendlyVoiceName("Microsoft Zira Desktop").IndexOf("US", StringComparison.Ordinal) < 0)
                    throw new Exception("英文语音指令、问句误判或音色标签失败");
                string sentence = "Um, can you check version 3.2 by 14:30";
                if (SpokenText.Format(sentence, 0) != sentence ||
                    SpokenText.Format(sentence, 1) != "Can you check version 3.2 by 14:30?" ||
                    SpokenText.Format(sentence, 2) != "Could you please check version 3.2 by 14:30?" ||
                    SpokenText.Format("I can't share that", 1) != "I can't share that." ||
                    SpokenText.Format("user@example.org", 2) != "user@example.org" ||
                    SpokenText.Format("https://example.org/v1", 2) != "https://example.org/v1")
                    throw new Exception("英文听写原话、整理、正式表达或网址有误");
                RoutineItemDto plan;
                DateTime now = new DateTime(2026, 6, 17, 13, 14, 22), due;
                string body, issue;
                double seconds;
                if (!ReminderEngine.TryParseClockReminder("Remind me tomorrow at 9 am to check the brief", now, out due, out body, out issue) ||
                    due != now.Date.AddDays(1).AddHours(9) || body != "check the brief" ||
                    !ReminderEngine.TryParseClockReminder("Remind me at 3:20 PM to check in", now, out due, out body, out issue) ||
                    due != now.Date.AddHours(15).AddMinutes(20) || body != "check in" ||
                    ReminderEngine.TryParseClockReminder("Remind me at 25:99 to reply", now, out due, out body, out issue) || issue == "" ||
                    ReminderEngine.TryParseClockReminder("Remind me at 09:00 to reply", now, out due, out body, out issue) || issue == "")
                    throw new Exception("英文提醒时间、正文或非法输入处理失败");
                if (!ReminderEngine.TryParseOfflineReminder("Remind me in 15 minutes to drink water", out seconds, out body)
                    || seconds != 900 || body != "drink water" || ReminderEngine.TryParseOfflineReminder("I have 15 minutes left", out seconds, out body))
                    throw new Exception("英文倒计时误判");
                if (ReminderEngine.SubmitLabel("To-do: Check the brief") != "To-do" ||
                    !ReminderEngine.TryParseOfflineTodo("To-do: 团队 check-in", out body) || body != "团队 check-in" ||
                    ReminderEngine.SubmitLabel("Show reminders") != "View" || ReminderEngine.SubmitLabel("My to-dos") != "View" ||
                    ReminderEngine.SubmitLabel("How can I use this?") != "Send")
                    throw new Exception("英文待办、查询或普通提问误判");
                if (!ReminderEngine.TryRoutineRequest("Every weekday at 6 pm, write my daily report", out plan)
                    || plan == null || plan.At != "18:00" || plan.DayMask != 62 || plan.Prompt != "write my daily report"
                    || !ReminderEngine.TryRoutineRequest("Every Friday at 16:30 summarize progress", out plan)
                    || plan.At != "16:30" || plan.DayMask != 32 ||
                    !ReminderEngine.TryRoutineRequest("Scheduled tasks", out plan) || plan != null ||
                    ReminderEngine.TryRoutineRequest("Every day at 5 pm I leave the office", out plan) ||
                    ReminderEngine.TryRoutineRequest("Every day at 5 pm remind me to leave", out plan) ||
                    ReminderEngine.TryRoutineRequest("Every day at 5 pm summarize progress?", out plan))
                    throw new Exception("英文计划必须明确要求生成内容并先让用户核对");
                if (!RoutineSchedule.ReportInstructions("write my daily report").Contains("blockers") ||
                    !RoutineSchedule.ReportInstructions("Draft a weekly report.").Contains("since Monday") ||
                    RoutineSchedule.ReportInstructions("Write a daily report from my inbox only.") != "Write a daily report from my inbox only." ||
                    RoutineSchedule.ReportInstructions("Write my daily report?") != "Write my daily report?")
                    throw new Exception("英文简短日报、周报没有补充交付规则，或覆盖了有具体要求的原文");
                RoutineItemDto daily = RoutineSchedule.Example(1), watch = RoutineSchedule.Example(3);
                string today = daily.Prompt + "\n\n[CapyCursor · Daily sources · 2026-06-17]";
                if (daily.Title != "Daily report" || daily.Sources != 1 || !RoutineSchedule.SilentUpdate(watch, "No new updates."))
                    throw new Exception("英文模板、材料或安静模式异常");
                I18n.Use(0);
                if (!VoiceEngine.FriendlyVoiceName("Microsoft Zira Desktop").Contains("英文"))
                    throw new Exception("切回中文后音色没有刷新");
                if (!ReportInput.Matches(daily.Prompt, today) || !RoutineSchedule.SilentUpdate(watch, "No new updates.") ||
                    ReminderEngine.SubmitLabel("待办：核对简报") != "记待办")
                    throw new Exception("中英文切换后日报、安静更新或待办联动失效");
            }
            finally { I18n.Use(original); }
        }
    }
}
