using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace CapyCursor
{
    // 快捷提问和工作台共用同一份核对页。只有主动按下按钮才写入计划或执行。
    internal sealed class AutomaticTaskForm : TactileModalForm
    {
        const int ItemsPerPage = 3;
        const int RowHeight = 99;
        readonly HiveEngineHost engine;
        readonly string bot, ownerName;
        readonly List<Rectangle> rows = new List<Rectangle>();
        readonly List<PillButton> days = new List<PillButton>();
        List<RoutineItemDto> tasks = new List<RoutineItemDto>();
        RoutineItemDto original, editing, openChat;
        RoundInputBox name, at, prompt;
        PillButton submit, sourceButton;
        int page, mask, request, footerLift;
        bool fromChat, saving, failed;
        string hint = "", next = "", savedText = "", pageText = "";

        internal AutomaticTaskForm(WarmPalette palette, float scale, HiveEngineHost host, string botId)
            : base(palette, scale, I18n.T("自动任务", "Scheduled tasks"))
        {
            engine = host;
            bot = botId;
            LeaderBotView leader = engine == null ? null : engine.GetLeaders().Find(delegate(LeaderBotView b) { return b.Id == bot; });
            ownerName = leader != null ? leader.Name : I18n.T("当前助手", "Current assistant");
            ConfigureDialogSize(S(608), S(534));
        }

        internal static string Open(Control owner, WarmPalette palette, float scale, HiveEngineHost host,
            string bot, RoutineItemDto draft, Action<RoutineItemDto> showChat)
        {
            if (host == null || !host.IsReady || string.IsNullOrEmpty(bot)) return I18n.T("助手连接中，请稍后再试", "Connecting. Try again in a moment.");
            Rectangle work = Screen.FromControl(owner).WorkingArea;
            float fit = Math.Min(work.Width / 640f, work.Height / 566f);
            using (AutomaticTaskForm f = new AutomaticTaskForm(palette, Math.Min(scale, fit), host, bot))
            {
                f.fromChat = draft != null;
                if (draft != null) f.Edit(null, draft);
                else f.Shown += delegate { f.Reload(); };
                f.ShowModal(owner);
                if (f.openChat != null && showChat != null) showChat(f.openChat);
                return f.savedText;
            }
        }

        internal static bool HandleRequest(Control owner, WarmPalette palette, float scale, HiveEngineHost host,
            string bot, string message, Action<RoutineItemDto> showChat, out string feedback, out bool clear)
        {
            clear = false;
            feedback = "";
            RoutineItemDto draft;
            if (!ReminderEngine.TryRoutineRequest(message, out draft)) return false;
            if (host == null || !host.IsReady || string.IsNullOrEmpty(bot))
            { feedback = I18n.T("助手连接中，原文已保留", "Connecting. Your text is safe."); return true; }
            feedback = Open(owner, palette, scale, host, bot, draft, showChat);
            clear = draft == null || feedback.Length > 0;
            if (!clear) feedback = I18n.T("未保存计划，原文已保留", "Task not saved. Your text is safe.");
            return true;
        }

        bool Demo { get { return engine == null || engine.IsDemoMode; } }

        void ResetPage(string title, int itemCount = 0)
        {
            request++;
            SuspendLayout();
            DialogTitle = Text = title;
            while (Controls.Count > 0) Controls[0].Dispose();
            FooterControls.Clear();
            BodyControls.Clear();
            PaintedLabels.Clear();
            rows.Clear();
            days.Clear();
            hint = next = pageText = "";
            failed = false;
            // 项目少时收起空行。加载和翻页保持窗口稳定，编辑时恢复全部空间。
            if (itemCount < 0) return;
            int lift = itemCount == 0 ? 0 : Math.Max(0, ItemsPerPage - itemCount) * RowHeight;
            if (lift == footerLift) return;
            footerLift = lift;
            int center = Top + Height / 2;
            ConfigureDialogSize(S(608), S(534 - lift));
            if (Visible)
            {
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                Top = Math.Max(wa.Top + S(8), Math.Min(center - Height / 2, wa.Bottom - Height - S(8)));
            }
        }

        void EndPage()
        {
            ResumeLayout(true);
            Invalidate(true);
        }

        void LabelAt(string text, int x, int y, int w, int h, Font font, Color color)
        {
            AddPaintedLabel(new Rectangle(S(x), S(y), S(w), S(h)), text, font, color, false);
        }

        PillButton ButtonAt(string text, int x, int y, int w, int h, PillVariant style, Action action)
        {
            PillButton b = new PillButton { Text = text, Variant = style, Font = style == PillVariant.Primary ? fBtnBold : fBtn,
                CornerRadius = S(10), AccessibleName = text };
            b.ApplyPalette(pal);
            bool footer = y >= 470;
            b.SetBounds(S(x), S(footer ? y - footerLift : y), S(w), S(h));
            b.Click += delegate { if (!saving) action(); };
            if (footer) { FooterControls.Add(b); Controls.Add(b); }
            else AddBodyControl(b);
            return b;
        }

        RoundInputBox Field(string label, string value, string placeholder, int x, int y, int w, int h, bool multiline)
        {
            RoundInputBox input = new RoundInputBox { Font = fInput, Multiline = multiline, PadX = S(11), PadY = S(9),
                CornerRadius = S(10), PlaceholderText = placeholder };
            input.ApplyPalette(pal);
            input.Inner.AccessibleName = label;
            input.Inner.AcceptsReturn = multiline;
            input.RealText = value;
            input.SetBounds(S(x), S(y), S(w), S(h));
            AddBodyControl(input);
            return input;
        }

        void Feedback(string text, bool error)
        {
            hint = (text ?? "").Replace('\n', ' ').Replace('\r', ' ');
            failed = error;
            Invalidate();
        }

        void OnUi(int version, Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((MethodInvoker)delegate { if (!IsDisposed && version == request) action(); }); }
            catch (InvalidOperationException) { }
        }

        void Reload()
        {
            ResetPage(I18n.T("自动任务  ·  ", "Tasks  ·  ") + ownerName, -1);
            editing = null;
            LabelAt(I18n.T("正在读取计划…", "Loading tasks…"), 24, 76, 550, 32, fBody, pal.SubText);
            EndPage();
            int version = request;
            engine.LoadTasksAsync(bot, delegate(List<RoutineItemDto> list, string error)
            {
                OnUi(version, delegate
                {
                    if (list == null)
                    {
                        ResetPage(I18n.T("自动任务  ·  ", "Tasks  ·  ") + ownerName, 1);
                        LabelAt(I18n.T("暂时读不到计划，原有任务不受影响", "Could not load tasks. Existing schedules are unchanged."), 24, 76, 550, 32, fBody, pal.Text);
                        ButtonAt(I18n.T("重新加载", "Reload"), 468, 484, 116, 36, PillVariant.Secondary, Reload);
                        EndPage();
                        Feedback(error, true);
                        return;
                    }
                    ShowTasks(list);
                    if (savedText.Length > 0) Feedback(savedText, false);
                });
            });
        }

        internal void ShowTasks(List<RoutineItemDto> list)
        {
            ResetPage(I18n.T("自动任务  ·  ", "Tasks  ·  ") + ownerName, list.Count);
            editing = null;
            fromChat = false;
            DateTime now = DateTime.Now;
            tasks = list;
            tasks.Sort(delegate(RoutineItemDto a, RoutineItemDto b)
            {
                int priority = (b.PendingApprovalId.Length != 0).CompareTo(a.PendingApprovalId.Length != 0);
                if (priority != 0) return priority;
                DateTime left = RoutineSchedule.Next(a, now) ?? DateTime.MaxValue;
                DateTime right = RoutineSchedule.Next(b, now) ?? DateTime.MaxValue;
                int order = left.CompareTo(right);
                return order == 0 ? string.CompareOrdinal(a.Title, b.Title) : order;
            });
            int count = tasks.Count;
            int pages = Math.Max(1, (count + ItemsPerPage - 1) / ItemsPerPage);
            page = Math.Min(Math.Max(0, page), pages - 1);
            LabelAt(count == 0 ? I18n.T("选一个模板开始", "Choose a template") : I18n.T("接下来的安排  ·  ", "Upcoming  ·  ") + count + I18n.T(" 项", count == 1 ? " task" : " tasks"),
                24, 75, 322, 27, fInput, pal.Text);
            LabelAt(Demo ? I18n.T("演示模式  ·  连接模型后可启用", "Demo · Connect a model to enable") : I18n.T("按电脑本地时间执行", "Uses local time"), 374, 76, 214, 24, fSubtitle, pal.SubText);
            for (int i = 0; i < ItemsPerPage; i++)
            {
                int j = page * ItemsPerPage + i;
                if (count > 0 && j >= count) break;
                int y = 117 + i * RowHeight;
                RoutineItemDto t = count == 0 ? RoutineSchedule.Example(i) : tasks[j];
                rows.Add(new Rectangle(S(24), S(y), S(560), S(86)));
                if (count == 0)
                {
                    LabelAt(t.Title, 42, y + 13, I18n.English ? 169 : 117, 25, fFieldLabel, pal.Text);
                    LabelAt((i == 2 ? I18n.T("每周五  ", "Fridays  ") : I18n.T("工作日  ", "Weekdays  ")) + t.At, I18n.English ? 218 : 164, y + 13, 235, 25, fBody, pal.SubText);
                    string note = i == 0 ? I18n.T("从对话里找出今天最重要的三件事", "Pick today's three priorities from this chat.") :
                        i == 1 ? I18n.T("汇总今天勾选的日报素材，可关联今日待办", "Summarize selected notes and optional to-dos.") : I18n.T("整理本周进展、风险和下周行动", "Progress, risks and next steps for the week.");
                    LabelAt(note, 42, y + 45, 407, 24, fBody, pal.SubText);
                    ButtonAt(I18n.T("用这个", "Use"), 472, y + 25, 94, 36, PillVariant.Secondary, delegate { Edit(null, t); });
                }
                else
                {
                    DateTime? due = RoutineSchedule.Next(t, now);
                    bool pending = t.PendingApprovalId.Length > 0;
                    string when = pending ? I18n.T("等待确认", "Review") : t.Running ? I18n.T("正在执行", "Running") : !t.Enabled ? I18n.T("已暂停", "Paused") : due.HasValue ? I18n.T("下次 ", "Next ") + ReminderEngine.DescribeTime(due.Value) :
                        t.Advanced ? I18n.T("事件任务", "Event") : I18n.T("请核对时间", "Check time");
                    LabelAt(t.Title, 40, y + 12, 193, 26, fFieldLabel, pal.Text);
                    LabelAt(when, 240, y + 12, 159, 26, fSubtitle, pending ? pal.Accent : !t.Enabled ? pal.SubText : pal.Success);
                    string last = t.SkippedEmpty ? I18n.T("上次无素材，已跳过", "Skipped · No sources") : RoutineSchedule.TriggerText(t.LastRunAt);
                    LabelAt((t.Sources == 0 ? "" : ReportInput.Label(t.Sources) + "  ·  ") + t.ScheduleText + "   ·   " + last, 40, y + 44, 350, 25, fSubtitle, pal.SubText);
                    if (!t.Advanced)
                    {
                        ButtonAt(t.Enabled ? I18n.T("暂停", "Pause") : I18n.T("启用", "Enable"), 398, y + 25, 50, 35, PillVariant.Ghost, delegate { Toggle(t); });
                        ButtonAt(I18n.T("编辑", "Edit"), 451, y + 25, 50, 35, PillVariant.Ghost, delegate { Edit(t, null); });
                    }
                    else ButtonAt(I18n.T("删除", "Delete"), 451, y + 25, 50, 35, PillVariant.Ghost, delegate { Remove(t); });
                    ButtonAt(pending ? I18n.T("核对", "Check") : I18n.T("查看", "View"), 506, y + 25, 62, 35,
                        pending ? PillVariant.Primary : PillVariant.Secondary, delegate { View(t); });
                }
            }
            LabelAt(I18n.T("请保持豚豚运行。结果会留在对话里，桌宠会轻轻提醒你。", "Keep CapyCursor open. Results stay in the chat. Your pet will let you know."), 24, 411 - footerLift, 560, 24, fSubtitle, pal.SubText);
            if (pages > 1)
            {
                ButtonAt(I18n.T("上一页", "Prev"), 22, 484, 72, 36, PillVariant.Ghost, delegate { page--; ShowTasks(tasks); }).Enabled = page > 0;
                pageText = (page + 1) + " / " + pages;
                ButtonAt(I18n.T("下一页", "Next"), 167, 484, 72, 36, PillVariant.Ghost, delegate { page++; ShowTasks(tasks); }).Enabled = page < pages - 1;
            }
            PillButton choose = null;
            choose = ButtonAt(count == 0 ? I18n.T("更多模板", "More") : I18n.T("选模板", "Templates"), 275, 484, 100, 36, PillVariant.Ghost, delegate
            {
                List<TactileMenuItem> menu = new List<TactileMenuItem>();
                for (int i = 0; i < 4; i++)
                {
                    RoutineItemDto seed = RoutineSchedule.Example(i);
                    menu.Add(TactileMenuItem.Action(seed.Title, delegate { Edit(null, seed); }));
                }
                TactilePopupMenu.ShowBelow(this, choose.RectangleToScreen(choose.ClientRectangle), menu, pal, uiScale, S(162));
            });
            ButtonAt(I18n.T("刷新", "Refresh"), 381, 484, 70, 36, PillVariant.Ghost, delegate { savedText = ""; Reload(); });
            ButtonAt(I18n.T("新建任务", "New task"), 463, 484, 121, 36, PillVariant.Primary, delegate { Edit(null, null); });
            EndPage();
        }

        internal void Edit(RoutineItemDto existing, RoutineItemDto seed)
        {
            ResetPage(existing != null ? I18n.T("编辑自动任务", "Edit task") : seed != null ? I18n.T("核对计划", "Review schedule") : I18n.T("新建自动任务", "New task"));
            original = existing;
            editing = (existing ?? seed ?? new RoutineItemDto { Enabled = true, At = "09:00", DayMask = 62 }).Copy();
            if (existing == null)
            {
                if (seed != null) editing.Prompt = RoutineSchedule.ReportInstructions(seed.Prompt);
                editing.BotId = bot;
                editing.ConversationId = engine != null ? engine.CurrentChat(bot) : "";
                if (Demo) editing.Enabled = false;
            }
            mask = editing.DayMask;
            LabelAt(I18n.T("任务名称", "Task name"), 24, 69, 316, 24, fFieldLabel, pal.Text);
            LabelAt(I18n.T("执行时间  ·  本地", "Local time"), 436, 69, 155, 24, fFieldLabel, pal.Text);
            name = Field(I18n.T("任务名称", "Task name"), editing.Title, I18n.T("例如  项目日报", "e.g. Daily report"), 24, 100, 398, 40, false);
            at = Field(I18n.T("执行时间", "Run time"), editing.At, "09:30", 436, 100, 148, 40, false);
            at.InputTextChanged += delegate { UpdatePreview(); };
            LabelAt(I18n.T("重复日期", "Repeat"), 24, 153, 150, 22, fFieldLabel, pal.Text);
            for (int i = 0; i < 7; i++)
            {
                int bit = 1 << ((i + 1) % 7);
                PillButton day = ButtonAt(I18n.English ? CultureInfo.InvariantCulture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((i + 1) % 7)) : "一二三四五六日"[i].ToString(), 24 + 54 * i, 182, 46, 36,
                    PillVariant.Secondary, delegate { mask ^= bit; UpdatePreview(); });
                days.Add(day);
            }
            ButtonAt(I18n.T("周一至五", "Weekdays"), 411, 182, 94, 36, PillVariant.Secondary, delegate { mask = 62; UpdatePreview(); });
            ButtonAt(I18n.T("每天", "Daily"), 515, 182, 69, 36, PillVariant.Secondary, delegate { mask = 127; UpdatePreview(); });
            LabelAt(I18n.T("交给助手做什么", "Instructions"), 24, 233, 168, 23, fFieldLabel, pal.Text);
            string dest = I18n.T("当前对话", "This chat");
            if (engine != null)
            {
                ConversationEntry target = engine.GetChats(bot).Find(delegate(ConversationEntry c) { return c.Id == editing.ConversationId; });
                dest = target == null ? (existing != null ? I18n.T("最近的对话", "Latest chat") : I18n.T("当前对话", "This chat")) : target.Label;
            }
            LabelAt(I18n.T("回复到  ", "Reply in  ") + ownerName + "  /  " + dest, 200, 233, 383, 23, fSubtitle, pal.SubText);
            prompt = Field(I18n.T("交付要求", "Instructions"), editing.Prompt, I18n.T("写明参考哪些内容、希望收到什么结果、缺少材料时怎么办。", "Describe the sources, the desired result and what to do if information is missing."), 24, 264, 560, 84, true);
            sourceButton = ButtonAt(I18n.T("材料范围", "Sources"), 24, 358, 177, 34, PillVariant.Secondary, ShowSources);
            RefreshSourceLabel();
            LabelAt(Demo ? I18n.T("演示模式下新计划会暂停，连接模型后可以手动启用。", "Demo tasks start paused. Connect a model, then enable the task.") :
                I18n.T("请保持豚豚运行。执行可能消耗模型额度，工具沿用现有授权。", "Keep CapyCursor open. Runs may use credits. Existing tool permissions apply."), 24, 420, 562, 24, fSubtitle, pal.SubText);
            if (existing != null)
            {
                PillButton remove = ButtonAt(I18n.T("删除", "Delete"), 20, 484, 66, 36, PillVariant.Ghost, delegate { Remove(existing); });
                remove.SubTextColor = pal.Danger;
                ButtonAt(Demo ? I18n.T("演示一次", "Preview") : I18n.T("执行一次", "Run now"), 98, 484, 106, 36, PillVariant.Secondary, Run);
            }
            ButtonAt(I18n.T("取消", "Cancel"), 346, 484, 92, 36, PillVariant.Secondary, Back);
            string verb = existing != null ? I18n.T("保存修改", "Save") : editing.Enabled ? I18n.T("保存并启用", "Schedule") : I18n.T("暂存计划", "Save draft");
            submit = ButtonAt(verb, 450, 484, 134, 36, PillVariant.Primary, Save);
            UpdatePreview();
            EndPage();
            if (Visible) name.FocusEnd();
        }

        void RefreshSourceLabel()
        {
            sourceButton.Text = I18n.T("材料  ·  ", "Use · ") + ReportInput.Label(editing.Sources) + " ▾";
            sourceButton.AccessibleName = sourceButton.Text;
            sourceButton.Invalidate();
        }

        void ShowSources()
        {
            List<TactileMenuItem> options = new List<TactileMenuItem>();
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                options.Add(TactileMenuItem.Action(ReportInput.Label(i), delegate { ChooseSources(index); },
                    isChecked: editing.Sources == i));
            }
            TactilePopupMenu.ShowBelow(this, sourceButton.RectangleToScreen(sourceButton.ClientRectangle), options, pal, uiScale, S(210));
        }

        void ChooseSources(int sources)
        {
            editing.Sources = sources;
            RefreshSourceLabel();
            UpdatePreview();
        }

        internal RoutineItemDto Draft()
        {
            RoutineItemDto t = editing.Copy();
            t.Prompt = prompt.RealText.Trim();
            t.Title = name.RealText.Trim();
            if (t.Title.Length == 0) t.Title = RoutineSchedule.TitleOf(t.Prompt);
            t.At = RoutineSchedule.NormalizeTime(at.RealText);
            t.DayMask = mask;
            return t;
        }

        void UpdatePreview()
        {
            for (int i = 0; i < days.Count; i++)
            {
                bool on = (mask & (1 << ((i + 1) % 7))) != 0;
                days[i].Variant = on ? PillVariant.Primary : PillVariant.Secondary;
                days[i].AccessibleName = I18n.T("周", "") + days[i].Text + (on ? I18n.T(" 已选", " selected") : I18n.T(" 未选", " off"));
                days[i].Invalidate();
            }
            RoutineItemDto t = Draft();
            DateTime? due = RoutineSchedule.Next(t, DateTime.Now);
            next = mask == 0 ? I18n.T("请选择至少一天", "Choose at least one day.") : t.At.Length == 0 ? I18n.T("请使用 24 小时制，例如 17:30", "Use a 24-hour time, such as 17:30.") :
                !t.Enabled ? I18n.T("已暂停，不会自动执行", "Paused · No scheduled runs") : due.HasValue ? I18n.T("下次执行  ", "Next run  ·  ") + ReminderEngine.DescribeTime(due.Value) : I18n.T("请核对时间", "Check time");
            if (original != null) next += "   ·   " + RoutineSchedule.TriggerText(original.LastRunAt);
            submit.Enabled = mask > 0 && t.At.Length != 0 && t.Sources >= 0;
            Feedback("", false);
        }

        void Save()
        {
            RoutineItemDto t = Draft();
            if (t.Sources < 0) { Feedback(I18n.T("请重新选择材料范围", "Choose your sources again."), true); return; }
            if (t.Prompt.Length == 0) { Feedback(I18n.T("请先写下要交给助手的事", "Tell the assistant what to do."), true); prompt.FocusEnd(); return; }
            if (t.At.Length == 0 || t.DayMask == 0) { UpdatePreview(); return; }
            Change(original, t, TaskChange.Save);
        }

        void Toggle(RoutineItemDto t)
        {
            if (!t.Enabled)
            {
                if (Demo) { Feedback(I18n.T("请先在模型设置里连接 AI，再来启用这个计划", "Connect a model in Settings before enabling this task."), true); return; }
                if (!TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("启用「", "Enable “") + t.Title + I18n.T("」", "”"),
                    t.ScheduleText + I18n.T(" 自动执行，材料范围为「", ". Use “") + ReportInput.Label(t.Sources) + I18n.T("」。可能消耗模型额度。工具沿用现有授权。\n\n", "”. This may use credits. Current tool permissions apply.\n\n") + t.Prompt, I18n.T("启用", "Enable"), I18n.T("取消", "Cancel"))) return;
            }
            RoutineItemDto updated = t.Copy();
            updated.Enabled = !t.Enabled;
            Change(t, updated, TaskChange.Save);
        }

        void Remove(RoutineItemDto t)
        {
            if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("删除「", "Delete “") + t.Title + I18n.T("」", "”"),
                I18n.T("将停止以后的安排。已开始的工作会继续，原对话和结果会保留。", "Future runs will stop. Active work will continue. The chat and results will stay."), I18n.T("删除计划", "Delete task"), I18n.T("取消", "Cancel"), true))
                Change(t, null, TaskChange.Remove);
        }

        void Run()
        {
            RoutineItemDto updated = Draft();
            if (original.Title != updated.Title || original.Prompt != updated.Prompt || original.Sources != updated.Sources ||
                original.DayMask != updated.DayMask || original.At != updated.At)
            { Feedback(I18n.T("请先保存刚才的修改，再执行新内容", "Save your changes before running."), true); return; }
            string message = Demo ? I18n.T("仅生成演示回复，无法产出真实报告。", "This creates a demo reply only.") :
                I18n.T("将立即调用当前模型，可能消耗额度并按现有权限使用工具。结果写入原对话。", "This will use your current model and its tool permissions. Charges may apply. The result will appear in the original chat.");
            if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("现在执行一次？", "Run this task now?"), message + I18n.T("\n不会改变计划的启用状态。", "\nThe schedule will stay as it is."),
                Demo ? I18n.T("演示一次", "Preview") : I18n.T("执行一次", "Run now"), I18n.T("取消", "Cancel"))) Change(original, null, TaskChange.Run);
        }

        void Change(RoutineItemDto before, RoutineItemDto after, TaskChange operation)
        {
            if (saving || engine == null) return;
            saving = true;
            foreach (Control c in Controls) c.Enabled = false;
            Feedback(operation == TaskChange.Run ? I18n.T("正在提交…", "Submitting…") : I18n.T("正在保存…", "Saving…"), false);
            int version = request;
            engine.ChangeTaskAsync(before, after, operation, delegate(bool ok, string note)
            {
                OnUi(version, delegate
                {
                    saving = false;
                    foreach (Control c in Controls) c.Enabled = true;
                    if (!ok) { Feedback(note, true); return; }
                    savedText = operation == TaskChange.Run ? I18n.T("已提交，请在对话里查看回复", "Submitted. Check the chat for results.") : note;
                    if (fromChat) { DialogResult = DialogResult.OK; Close(); }
                    else Reload();
                });
            });
        }

        void View(RoutineItemDto t)
        {
            string id = t.ConversationId;
            if (t.PendingApprovalId.Length == 0)
            {
                if (t.SkippedEmpty && !t.Running)
                { Feedback(I18n.T("上次没有可用素材，未调用模型。添加后可点「编辑」再执行一次。", "No sources last time. Add notes, then choose Edit and Run now."), false); return; }
                if (!t.Advanced && !t.Running && string.IsNullOrEmpty(t.LastRunAt))
                { Feedback(I18n.T("还没有执行记录。可以点「编辑」，再点「", "No runs yet. Select Edit, then “") + (Demo ? I18n.T("演示一次", "Preview") : I18n.T("执行一次", "Run now")) + I18n.T("」。", "”."), false); return; }
                if (string.IsNullOrEmpty(id)) { Feedback(I18n.T("此项没有指定对话，请在助手的历史里查看", "No linked chat. Check this assistant's history."), true); return; }
                if (!engine.SelectChat(bot, id)) { Feedback(I18n.T("原对话已不可用，请查看历史记录", "Chat unavailable. Check your history."), true); return; }
            }
            openChat = t;
            DialogResult = DialogResult.OK;
            Close();
        }

        void Back()
        {
            if (fromChat) CancelAndClose();
            else ShowTasks(tasks);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (saving && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; DialogResult = DialogResult.None; return; }
            request++;
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (saving && (keyData == Keys.Escape || keyData == Keys.Enter)) return true;
            if (editing != null && keyData == Keys.Escape && !fromChat) { Back(); return true; }
            if (editing != null && keyData == Keys.Enter && prompt.Inner.Focused) return false;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (pageText.Length > 0)
                using (SolidBrush ink = new SolidBrush(pal.SubText))
                    g.DrawString(pageText, fBtn, ink, new Rectangle(S(108), S(484), S(58), S(36)), sfLeftNoWrap);
            using (Pen rim = new Pen(pal.Hairline, Math.Max(1f, uiScale)))
                foreach (Rectangle r in rows)
                    using (var path = UiPaint.MakeRoundRect(r, S(13))) g.DrawPath(rim, path);
            if (editing != null && sourceButton != null && !sourceButton.IsDisposed)
            {
                string scope = editing.Sources == 0 ? I18n.T("不附加本机收集箱或待办。", "Use the chat alone. No Inbox or to-dos.") :
                    editing.Sources == 1 ? I18n.T("仅附加当日勾选的文字，无素材时跳过。", "Uses today’s selected notes. Skips empty days.") :
                    editing.Sources == 2 ? I18n.T("勾选的文字，以及此助手当日新增和完成的待办。", "Selected text and this assistant's new or completed to-dos.") : I18n.T("请重新选择此计划可以使用的材料。", "Choose which sources this task can use.");
                using (SolidBrush detail = new SolidBrush(pal.SubText))
                    g.DrawString(scope, fSubtitle, detail, new Rectangle(S(214), S(358), S(371), S(34)), sfLeftNoWrap);
            }
            if (next.Length > 0)
                using (SolidBrush ink = new SolidBrush(submit.Enabled ? pal.Text : pal.Danger))
                    g.DrawString(next, fBody, ink, new Rectangle(S(24), S(397), S(560), S(23)), sfLeftNoWrap);
            if (hint.Length > 0)
                using (SolidBrush ink = new SolidBrush(failed ? pal.Danger : pal.SubText))
                    g.DrawString(hint, fSubtitle, ink, new Rectangle(S(24), S((editing == null ? 437 : 443) - footerLift), S(562), S(22)), sfLeftNoWrap);
        }
    }
}
