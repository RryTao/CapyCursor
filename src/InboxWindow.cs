using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    // 不常驻。只在打开、翻页或修改记录时读取一个日期，列表不解码原始截图。
    internal sealed class InboxWindow : TactileModalForm
    {
        const int PageSize = 4;
        readonly string bot;
        readonly bool stealth;
        readonly ReminderEngine reminders;
        readonly List<Rectangle> rows = new List<Rectangle>();
        List<InboxNote> notes;
        DateTime day = DateTime.Today;
        int page, reading;
        string notice = "", pageLabel = "";
        bool failed;
        internal bool PlanRequested;

        internal InboxWindow(WarmPalette palette, float dpi, string owner, string name, ReminderEngine manager, bool protect)
            : base(palette, dpi, I18n.T("今日收集箱  ·  ", "Inbox · ") + name)
        {
            bot = owner ?? "";
            reminders = manager;
            stealth = protect;
            ConfigureDialogSize(S(604), S(540));
            HandleCreated += delegate { Win32Ui.ApplyStealthAffinity(Handle, stealth); };
            RefreshItems();
        }

        internal static string Open(Control owner, WarmPalette palette, float dpi, string bot, ReminderEngine manager,
            HiveEngineHost engine, bool protect)
        {
            Rectangle area = Screen.FromControl(owner).WorkingArea;
            float scale = Math.Min(dpi, Math.Min(area.Width / 636f, area.Height / 572f));
            var leader = engine == null ? null : engine.GetLeaders().Find(b => b.Id == bot);
            string name = leader != null ? leader.Name : I18n.T("本机", "Local");
            using (InboxWindow view = new InboxWindow(palette, scale, bot, name, manager, protect))
            {
                view.ShowModal(owner);
                if (!view.PlanRequested || owner.IsDisposed || !owner.Visible) return "";
            }
            return AutomaticTaskForm.Open(owner, palette, scale, engine, bot, RoutineSchedule.Example(1), null);
        }

        void Explain(string message, bool error)
        {
            notice = message;
            failed = error;
            Invalidate();
        }

        PillButton Button(string label, int x, int y, int width, PillVariant variant, Action action)
        {
            PillButton b = new PillButton { Text = label, Font = variant == PillVariant.Primary ? fBtnBold : fBtn,
                Variant = variant, CornerRadius = S(10), AccessibleName = label };
            b.SetBounds(S(x), S(y), S(width), S(y > 476 ? 36 : 34));
            b.ApplyPalette(pal);
            b.Click += delegate { if (!IsDisposed) action(); };
            if (y > 476) { Controls.Add(b); FooterControls.Add(b); }
            else AddBodyControl(b);
            return b;
        }

        void Label(string text, int x, int y, int w, int h, Font font, Color color)
        {
            AddPaintedLabel(new Rectangle(S(x), S(y), S(w), S(h)), text, font, color, false);
        }

        internal void RefreshItems()
        {
            List<DateTime> dates;
            try { notes = DayInbox.List(bot, day); dates = DayInbox.Dates(); }
            catch
            {
                notes = new List<InboxNote>();
                dates = new List<DateTime> { DateTime.Today };
                Explain(I18n.T("无法读取本机收集箱，原记录已保留", "Could not load Inbox. Your notes are safe."), true);
            }
            int pages = Math.Max(1, (notes.Count + PageSize - 1) / PageSize);
            int included = notes.FindAll(n => n.Include).Count;
            page = Math.Max(0, Math.Min(page, pages - 1));
            pageLabel = pages > 1 ? (page + 1) + " / " + pages : "";
            SuspendLayout();
            while (Controls.Count > 0) Controls[0].Dispose();
            rows.Clear(); PaintedLabels.Clear(); FooterControls.Clear(); BodyControls.Clear();
            int pos = dates.IndexOf(day);
            Button("‹", 20, 71, 34, PillVariant.Ghost, delegate { PickDate(dates[pos + 1]); }).Enabled = pos >= 0 && pos + 1 < dates.Count;
            string title = day.Date == DateTime.Today ? I18n.T("今天  ", "Today  ") + day.ToString(I18n.T("M 月 d 日", "MMM d"), System.Globalization.CultureInfo.InvariantCulture) : day.ToString("yyyy.MM.dd");
            Button(title, 58, 71, 138, PillVariant.Secondary, delegate { PickDate(DateTime.Today); });
            Button("›", 200, 71, 34, PillVariant.Ghost, delegate { PickDate(dates[pos - 1]); }).Enabled = pos > 0;
            Label(I18n.English ? (notes.Count + (notes.Count == 1 ? " note" : " notes") + "   ·   " + included + " selected") : (notes.Count + " 条记录   ·   日报已选 " + included + " 条"), 253, 74, 203, 28, fBody, pal.SubText);
            Button(I18n.T("记一条", "Add note"), 482, 71, 98, PillVariant.Secondary, delegate { Edit(null, "", false); }).Enabled = day.Date == DateTime.Today;

            if (notes.Count == 0)
            {
                Label(I18n.T("把今天值得记下的事放在这里", "Keep useful things here"), 42, 197, 531, 38, fTitle, pal.Text);
                Label(I18n.T("点「记一条」写下文字或网址，也可以划词后点「随手记」。", "Save text and links, or select text and choose Notes."), 42, 252, 520, 28, fBody, pal.SubText);
                Label(I18n.T("截图可从提问框收进来。只有标记为「已选入」的文字才会用于日报。", "Save screenshots from Quick ask. Reports use only the text you select."), 42, 284, 540, 28, fBody, pal.SubText);
            }
            for (int i = 0; i < PageSize && page * PageSize + i < notes.Count; i++)
            {
                InboxNote item = notes[page * PageSize + i];
                int y = 122 + i * 77;
                rows.Add(new Rectangle(S(23), S(y), S(558), S(68)));
                string kind = item.Kind == "image" ? I18n.T("截图", "Screenshot") : item.Kind == "link" ? I18n.T("链接", "Link") : I18n.T("文字", "Text");
                string preview = item.Text.Length == 0 ? I18n.T("点击查看截图", "View screenshot") : item.Text.Replace('\r', ' ').Replace('\n', ' ');
                Label(preview, 39, y + 8, 324, 26, fInput, pal.Text);
                Label(item.Created.ToString("HH:mm") + "   ·   " + kind + (item.Kind == "image" ? I18n.T("   ·   原图仅存本机", "   ·   Image stays local") : ""),
                    39, y + 36, 326, 22, fSubtitle, pal.SubText);
                var toggle = Button(item.Include ? I18n.T("✓ 已选入", "✓ Selected") : I18n.T("加入日报", "Add to report"), 374, y + 17, 112,
                    item.Include ? PillVariant.SoftAccent : PillVariant.Secondary, delegate { Toggle(item); });
                toggle.Name = "report-" + i;
                toggle.AccessibleName = item.Include ? I18n.T("从日报移除", "Remove from report") : I18n.T("加入日报", "Add to daily report");
                PillButton more = null;
                more = Button(I18n.T("更多 ▾", "More ▾"), 494, y + 17, 74, PillVariant.Ghost, delegate { More(item, more); });
            }
            if (pages > 1)
            {
                Button(I18n.T("上一页", "Prev"), 20, 490, 78, PillVariant.Ghost, delegate { page--; RefreshItems(); }).Enabled = page > 0;
                var next = Button(I18n.T("下一页", "Next"), 178, 490, 78, PillVariant.Ghost, delegate { page++; RefreshItems(); });
                next.Name = "next"; next.Enabled = page + 1 < pages;
            }
            Button(I18n.T("刷新", "Refresh"), 366, 490, 78, PillVariant.Ghost, delegate { notice = ""; RefreshItems(); });
            Button(I18n.T("安排日报", "Schedule"), 453, 490, 127, PillVariant.Primary, delegate { PlanRequested = true; Close(); })
                .Enabled = !string.IsNullOrEmpty(bot);
            ResumeLayout(true);
            Invalidate(true);
        }

        void PickDate(DateTime value)
        {
            day = value.Date;
            page = 0; notice = "";
            RefreshItems();
        }

        void Change(Action job, string ok)
        {
            try { job(); Explain(ok, false); }
            catch (InvalidOperationException e) { Explain(e.Message, true); }
            catch { Explain(I18n.T("未能保存更改，请检查本机存储", "Could not save changes. Check storage."), true); }
            RefreshItems();
        }

        void Toggle(InboxNote note)
        {
            if (!note.Include && string.IsNullOrWhiteSpace(note.Text)) { ReadPicture(note); return; }
            Change(delegate { DayInbox.Change(note, note.Text, !note.Include); },
                note.Include ? I18n.T("已撤回，之后生成的日报不会附上这条", "Removed from future reports for this date.") : I18n.T("已选入，下次生成该日的日报时可用", "Included in the next report for this date."));
        }

        void Edit(InboxNote item, string text, bool include)
        {
            bool image = item != null && item.Kind == "image";
            using (TextReview view = new TextReview(pal, uiScale, item == null ? I18n.T("记一条", "Add note") : image ? I18n.T("核对截图文字", "Review text") : I18n.T("编辑记录", "Edit note"),
                image ? I18n.T("只将你核对过的文字用于日报，原图保留在本机。", "Only reviewed text goes into reports. The image stays on this PC.") :
                include ? I18n.T("这条文字已选入日报。保存后将使用修改过的内容。", "Included in reports. Saving replaces the selected text.") : I18n.T("先存在本机，想用在日报里时再勾选。", "Saved on this PC. Select it later to include it in a report."),
                text, include && image ? I18n.T("保存并选入", "Save & add") : I18n.T("保存", "Save"), null, null))
            {
                view.HandleCreated += delegate { Win32Ui.ApplyStealthAffinity(view.Handle, stealth); };
                view.ValidateContent = delegate(string content)
                {
                    if (content.Trim().Length > DayInbox.Limit) return I18n.T("每条最多 16000 字，请精简内容", "Shorten this note to 16,000 characters.");
                    try
                    {
                        if (item != null) DayInbox.Change(item, content, include);
                        else DayInbox.Add(bot, content, false);
                        return "";
                    }
                    catch (InvalidOperationException e) { return e.Message; }
                    catch { return I18n.T("未能保存，原文仍在，请检查本机存储", "Note kept. Check storage and try again."); }
                };
                if (view.ShowModal(this) != DialogResult.OK) return;
                if (item == null) PickDate(DateTime.Today); else RefreshItems();
                Explain(include ? I18n.T("文字已保存并选入日报", "Text saved and selected.") : I18n.T("已存到本机", "Saved on this PC."), false);
            }
        }

        void ReadPicture(InboxNote note)
        {
            if (reading != 0) { Explain(I18n.T("正在取字，请稍候", "Reading text…"), false); return; }
            reading = 1;
            Explain(I18n.T("正在本机取字，稍后可以核对内容", "Reading text on this PC. Review it when ready."), false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string text = "";
                try { text = LocalOcr.Read(DayInbox.Picture(note)); } catch { }
                if (IsDisposed || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        reading = 0;
                        if (IsDisposed || !Visible || !ContainsFocus || !notes.Exists(n => n.Id == note.Id))
                        { Explain(I18n.T("暂未选入，请回到原记录重试", "Not selected. Try again from the note."), false); return; }
                        Explain(string.IsNullOrWhiteSpace(text) ? I18n.T("未识别到文字，可以手动添加摘录", "No text found. Type an excerpt instead.") : "", false);
                        Edit(note, text ?? "", true);
                    });
                }
                catch (InvalidOperationException) { }
            });
        }

        void More(InboxNote item, PillButton anchor)
        {
            var menu = new List<TactileMenuItem>();
            if (item.Kind == "image")
                menu.Add(TactileMenuItem.Action(I18n.T("钉住原图", "Pin image"), delegate
                {
                    try
                    {
                        if (!PicturePin.Open(DayInbox.Picture(item), pal, uiScale, stealth))
                            Explain(I18n.T("已有 5 张钉图，请先关闭一张", "Close one of the five pinned images first."), true);
                        else Explain(I18n.T("已钉住原图，双击可关闭", "Pinned. Double-click to close."), false);
                    }
                    catch { Explain(I18n.T("暂时无法打开这张截图", "Could not open the screenshot."), true); }
                }));
            menu.Add(TactileMenuItem.Action(item.Kind == "image" ? I18n.T("编辑摘录", "Edit excerpt") : I18n.T("查看或编辑", "View or edit"),
                delegate { Edit(item, item.Text, item.Include); }));
            menu.Add(TactileMenuItem.Action(I18n.T("复制文字", "Copy text"), delegate
            {
                try { Clipboard.SetText(item.Text); Explain(I18n.T("已复制", "Copied"), false); }
                catch { Explain(I18n.T("剪贴板正忙，请稍后重试", "Clipboard busy. Try again."), true); }
            }, isEnabled: item.Text.Length > 0));
            menu.Add(TactileMenuItem.Submenu(I18n.T("稍后处理", "Later"), QuickNote.Later(delegate(DateTime due)
            {
                string tip = QuickNote.Schedule(reminders, item.Kind == "image" ? I18n.T("回看收集的截图", "Review screenshot") : item.Text, due, item.Owner, item);
                Explain(tip, !tip.StartsWith(I18n.T("将在", "Reminder · ")));
            }), isEnabled: reminders != null));
            menu.Add(TactileMenuItem.Action(I18n.T("记为待办", "Add to-do"), delegate
            {
                bool ok = reminders.AddTodo(item.Text, item.Owner) != null;
                Explain(ok ? I18n.T("已添加待办", "To-do saved") : ReminderEngine.TodoWriteError, !ok);
            }, isEnabled: reminders != null && item.Text.Length > 0 && item.Text.Length <= 1000));
            menu.Add(TactileMenuItem.Separator());
            menu.Add(TactileMenuItem.Action(I18n.T("删除记录", "Delete note"), delegate
            {
                if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("删除这条记录？", "Delete this note?"),
                    I18n.T("本机的这条记录和关联截图将删除，已生成的报告和原对话会保留。", "The local note and its image will be deleted. Existing reports and chats will stay."), I18n.T("删除", "Delete"), I18n.T("取消", "Cancel"), true))
                    Change(delegate { DayInbox.Remove(item); }, I18n.T("已删除记录", "Note deleted."));
            }, isDanger: true));
            TactilePopupMenu.ShowBelow(this, anchor.RectangleToScreen(anchor.ClientRectangle), menu, pal, uiScale, S(184));
        }

        int RowAt(Point p)
        {
            for (int i = 0; i < rows.Count; i++)
                if (p.X < S(368) && rows[i].Contains(p)) return page * PageSize + i;
            return -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = RowAt(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int ix = RowAt(e.Location);
            if (e.Button != MouseButtons.Left || ix < 0 || ix >= notes.Count) return;
            InboxNote item = notes[ix];
            if (item.Kind == "image") Preview(item);
            else Edit(item, item.Text, item.Include);
        }

        void Preview(InboxNote item)
        {
            try
            {
                using (var stream = new MemoryStream(DayInbox.Picture(item), false))
                using (Image image = Image.FromStream(stream, false, false))
                using (var preview = new InboxPicture(pal, uiScale, image, stealth))
                    if (preview.ShowModal(this) == DialogResult.OK)
                    {
                        if (item.Text.Length == 0) ReadPicture(item);
                        else Edit(item, item.Text, item.Include);
                    }
            }
            catch { Explain(I18n.T("无法读取原图，仍可以查看文字摘录", "Image unavailable. You can still read the text."), true); }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (pageLabel.Length > 0)
                using (var ink = new SolidBrush(pal.SubText))
                    g.DrawString(pageLabel, fBtn, ink, new Rectangle(S(116), S(490), S(63), S(36)), sfLeftNoWrap);
            using (Pen line = new Pen(pal.Hairline, Math.Max(1, uiScale)))
                foreach (Rectangle r in rows)
                    using (var path = UiPaint.MakeRoundRect(r, S(13))) g.DrawPath(line, path);
            using (var ink = new SolidBrush(notice.Length > 0 && failed ? pal.Danger : pal.SubText))
                g.DrawString(notice.Length == 0 ? I18n.T("点记录可编辑。左右切换日期，点日期回到今天。", "Click to edit. Use arrows for dates. Click the date for today.") : notice,
                    fSubtitle, ink, new Rectangle(S(25), S(435), S(554), S(26)), sfLeftNoWrap);
        }
    }

    internal sealed class InboxPicture : TactileModalForm
    {
        internal InboxPicture(WarmPalette colors, float scale, Image image, bool protect, bool canReview = true)
            : base(colors, scale, I18n.T("截图预览  ·  ", "Preview · ") + image.Width + " × " + image.Height)
        {
            ConfigureDialogSize(S(604), S(492));
            HandleCreated += delegate { Win32Ui.ApplyStealthAffinity(Handle, protect); };
            PictureBox box = new PictureBox { Image = image, BackColor = pal.SurfaceWell, SizeMode = PictureBoxSizeMode.Zoom };
            box.SetBounds(S(20), S(70), S(564), S(344));
            AddBodyControl(box);
            Action<string, int, int, PillVariant, Action> add = delegate(string label, int x, int width, PillVariant variant, Action act)
            {
                var b = new PillButton { Text = label, AccessibleName = label, Font = fBtn, Variant = variant };
                b.ApplyPalette(pal);
                b.SetBounds(S(x), S(442), S(width), S(36));
                b.Click += delegate { act(); };
                Controls.Add(b); FooterControls.Add(b);
            };
            add(I18n.T("复制图片", "Copy image"), 22, 108, PillVariant.Secondary, delegate
            {
                try { Clipboard.SetImage(image); Close(); }
                catch { TactileDialog.ShowInfo(this, pal, uiScale, I18n.T("未能复制", "Could not copy"), I18n.T("剪贴板正忙，请稍后重试", "Clipboard busy. Try again.")); }
            });
            add(I18n.T("关闭", "Close"), canReview ? 329 : 494, 86, PillVariant.Ghost, CancelAndClose);
            if (canReview) add(I18n.T("核对文字摘录", "Review text"), 426, 154, PillVariant.Primary, delegate { DialogResult = DialogResult.OK; Close(); });
        }
    }
}
