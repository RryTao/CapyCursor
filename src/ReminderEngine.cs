using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static class AtomicFile
    {
        static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string BackupPath(string path)
        {
            return (path ?? "") + ".bak";
        }

        public static void WriteAllTextAtomic(string path, string content, bool keepBackup)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmpPath = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                using (FileStream fs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (StreamWriter sw = new StreamWriter(fs, Utf8NoBom))
                {
                    sw.Write(content ?? "");
                    sw.Flush();
                    fs.Flush(true);
                }
                CommitTempFile(tmpPath, path, keepBackup);
            }
            finally
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            }
        }

        public static void WriteAllBytesAtomic(string path, byte[] data, bool keepBackup)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmpPath = path + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            try
            {
                using (FileStream fs = new FileStream(tmpPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    if (data != null && data.Length > 0)
                        fs.Write(data, 0, data.Length);
                    fs.Flush(true);
                }
                CommitTempFile(tmpPath, path, keepBackup);
            }
            finally
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            }
        }

        public static bool TryReadNonEmptyLines(string path, out string[] lines)
        {
            lines = null;
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists || fi.Length <= 0) return false;
                string raw = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrEmpty(raw) || raw.IndexOf('\0') >= 0) return false;
                lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                return true;
            }
            catch
            {
                return false;
            }
        }

        static void CommitTempFile(string tmpPath, string targetPath, bool keepBackup)
        {
            string bakPath = keepBackup ? BackupPath(targetPath) : null;
            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tmpPath, targetPath, bakPath, true);
                    return;
                }
                catch
                {
                    if (keepBackup)
                    {
                        try { File.Copy(targetPath, bakPath, true); } catch { }
                    }
                    try
                    {
                        File.Replace(tmpPath, targetPath, null, true);
                        return;
                    }
                    catch
                    {
                        File.Copy(tmpPath, targetPath, true);
                        try { File.Delete(tmpPath); } catch { }
                        return;
                    }
                }
            }

            File.Move(tmpPath, targetPath);
            if (keepBackup)
            {
                try { File.Copy(targetPath, bakPath, true); } catch { }
            }
        }
    }

    internal sealed class ReminderItem
    {
        public string Id;
        public string Label;
        public DateTime FireAt;
        public bool Persistent;
        public string Owner, Details, NoteId;
        public DateTime NoteDay;

        public string RemainingText()
        {
            TimeSpan rem = FireAt - DateTime.Now;
            if (rem.TotalSeconds <= 0) return I18n.T("即将提醒", "Due soon");
            if (rem.TotalHours >= 1.0) return string.Format(I18n.T("{0} 小时 {1} 分钟", "{0}h {1}m"), (int)rem.TotalHours, rem.Minutes);
            if (rem.TotalMinutes >= 1.0)
                return string.Format(I18n.T("{0}分{1:00}秒", "{0}m {1:00}s"), (int)rem.TotalMinutes, rem.Seconds);
            return string.Format(I18n.T("{0}秒", "{0}s"), Math.Max(1, (int)Math.Ceiling(rem.TotalSeconds)));
        }
    }

    internal sealed class TodoItem
    {
        public string Id;
        public string Text;
        public bool Done;
        public string OwnerBotId = "";
        public DateTime CreatedAt;
        public DateTime CompletedAt;
    }

    // Ultra-lightweight reminder scheduler & local quick-todo checklist.
    // Timer stops completely (0% CPU / 0 wakeups) when no reminders exist and throttles adaptively up to 30s when waiting.
    internal sealed partial class ReminderEngine : IDisposable
    {
        const string TodoFileHeader = "# capy-todos-v1";
        const int MinTickMs = 100;
        const int MaxTickMs = 30000;

        static readonly Regex RxReminderStart = new Regex(
            @"^(?:请|麻烦|帮我|给我|再过|过|在|\s)*(?<intent>提醒我|叫我|喊我|(?:设置?|定|开)(?:一个|个)?(?:闹钟|倒计时)|闹钟|倒计时|remind\s+me|set\s+(?:a\s+)?timer|timer|alarm)?\s*(?:在|过|in\s+|for\s+)?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex RxDuration = new Regex(
            @"\G\s*(?:半个?小时|(?<value>[0-9]+(?:\.[0-9]+)?|[一二两三四五六七八九]?十[一二三四五六七八九]?|[一二两三四五六七八九])" +
            @"\s*(?<unit>个?半小时|个?小时半?|秒钟?|分钟?|天|(?:seconds?|secs?|minutes?|mins?|hours?|hrs?)(?![a-z])))",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex RxReminderAction = new Regex(
            @"^(?:(?:之|以)?后)?[\s,，:：]*(?:请|帮我)?(?:提醒我?|叫我|喊我|定个?闹钟|倒计时)", RegexOptions.Compiled);
        static readonly Regex RxAiAlarm = new Regex(@"\[\[ALARM:(\d+(?:\.\d+)?)\|([^\]]+)\]\]", RegexOptions.Compiled);
        static readonly Regex RxAiTodo = new Regex(@"\[\[TODO:([^\]]+)\]\]", RegexOptions.Compiled);

        static readonly string[] TodoPrefixes = { "记个待办", "加个待办", "新增待办", "添加待办", "帮我记待办", "待办事项", "待办", "to-do", "todo" };
        static readonly Regex RxReminderSuffix = new Regex(@"^(?:(?:之|以)?后)?[\s,，:：]*", RegexOptions.Compiled);

        readonly List<ReminderItem> active = new List<ReminderItem>();
        readonly List<TodoItem> todos = new List<TodoItem>();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

        public event Action<string> ReminderFired;
        internal event Action<ReminderItem> SnoozeFired;
        public event Action ListChanged;
        public event Action TodosChanged;
        public event Action<TodoItem> TodoCompleted;
        public event Action<string> TodoSaveFailed;
        internal static string TodoWriteError { get { return I18n.T("待办未保存，请检查文件占用或磁盘空间", "To-do not saved. Check available space and file access."); } }
        public Func<string> ResolveOwnerBotId;

        public IList<ReminderItem> ActiveReminders { get { return active; } }
        public IList<TodoItem> Todos { get { return todos; } }
        public bool IsTimerRunning { get { return timer.Enabled; } }

        public static string TodoFilePath
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "todos.dat");
            }
        }

        public ReminderEngine()
        {
            timer.Interval = 1000;
            timer.Tick += OnTick;
            LoadTodos();
            RestoreSnoozes();
        }

        void RescheduleTimer()
        {
            if (active.Count == 0)
            {
                if (timer.Enabled) timer.Stop();
                return;
            }
            double remMs = (active[0].FireAt - DateTime.Now).TotalMilliseconds;
            int nextMs = remMs <= MinTickMs ? MinTickMs : (remMs >= MaxTickMs ? MaxTickMs : (int)Math.Ceiling(remMs));
            if (timer.Interval != nextMs) timer.Interval = nextMs;
            if (!timer.Enabled) timer.Start();
        }

        public ReminderItem AddAfterSeconds(double seconds, string label)
        {
            if (seconds < 1.0) seconds = 1.0;
            DateTime now = DateTime.Now;
            if (double.IsNaN(seconds) || seconds > (DateTime.MaxValue - now).TotalSeconds - 1) return null;
            return AddAt(now.AddSeconds(seconds), label);
        }

        ReminderItem AddAt(DateTime time, string label, ReminderItem saved = null)
        {
            string clean = string.IsNullOrWhiteSpace(label) ? I18n.T("休息一下喝口水~", "Take a water break.") : label.Trim();

            ReminderItem item = saved ?? new ReminderItem
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 6),
                Label = clean,
                FireAt = time
            };
            if (item.Persistent)
            {
                item.Id = Guid.NewGuid().ToString("N");
                if (!SaveSnoozes(null, item, false)) return null;
            }
            active.Add(item);
            active.Sort(delegate(ReminderItem a, ReminderItem b) { return a.FireAt.CompareTo(b.FireAt); });

            RescheduleTimer();
            if (ListChanged != null) ListChanged();
            return item;
        }

        public void Cancel(string id)
        {
            if (active.Exists(r => r.Persistent && r.Id == id) && !SaveSnoozes(id, null, false)) return;
            for (int i = active.Count - 1; i >= 0; i--)
                if (active[i].Id == id) active.RemoveAt(i);
            RescheduleTimer();
            if (ListChanged != null) ListChanged();
        }

        public void ClearAll()
        {
            if (active.Exists(r => r.Persistent) && !SaveSnoozes(null, null, true)) return;
            active.Clear();
            RescheduleTimer();
            if (ListChanged != null) ListChanged();
        }

        // --- Quick Todo Checklist ---
        public TodoItem AddTodo(string text, string owner = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string clean = text.Trim().Replace("\r", " ").Replace("\n", " ");
            if (string.IsNullOrEmpty(owner) && ResolveOwnerBotId != null) owner = ResolveOwnerBotId();

            TodoItem item = new TodoItem
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                Text = clean,
                OwnerBotId = owner ?? "",
                Done = false,
                CreatedAt = DateTime.Now
            };
            todos.Insert(0, item);

            if (!SaveTodos()) { todos.Remove(item); return null; }
            if (TodosChanged != null) TodosChanged();
            return item;
        }

        public bool ToggleTodo(string id)
        {
            for (int i = 0; i < todos.Count; i++)
            {
                TodoItem t = todos[i];
                if (t.Id == id)
                {
                    DateTime previous = t.CompletedAt;
                    t.Done = !t.Done;
                    t.CompletedAt = t.Done ? DateTime.Now : DateTime.MinValue;
                    if (!SaveTodos()) { t.Done = !t.Done; t.CompletedAt = previous; return false; }
                    if (TodosChanged != null) TodosChanged();
                    if (t.Done && TodoCompleted != null) TodoCompleted(t);
                    return t.Done;
                }
            }
            return false;
        }

        public void RemoveTodo(string id)
        {
            RemoveMatchingTodos(delegate(TodoItem item) { return item.Id == id; });
        }

        public void ClearDoneTodos()
        {
            RemoveMatchingTodos(delegate(TodoItem item) { return item.Done; });
        }

        void RemoveMatchingTodos(Predicate<TodoItem> match)
        {
            TodoItem[] before = todos.ToArray();
            if (todos.RemoveAll(match) == 0) return;
            if (!SaveTodos()) { todos.Clear(); todos.AddRange(before); return; }
            if (TodosChanged != null) TodosChanged();
        }

        public void LoadTodos()
        {
            todos.Clear();
            List<TodoItem> loaded = new List<TodoItem>();
            if (!TryLoadTodosFromFile(TodoFilePath, loaded))
            {
                loaded.Clear();
                TryLoadTodosFromFile(AtomicFile.BackupPath(TodoFilePath), loaded);
            }
            todos.AddRange(loaded);
        }

        static DateTime RecordedTime(string[] fields, int column)
        {
            long ticks;
            if (fields.Length <= column || !long.TryParse(fields[column], out ticks) ||
                ticks <= 0 || ticks > DateTime.MaxValue.Ticks) return DateTime.MinValue;
            return new DateTime(ticks, DateTimeKind.Local);
        }

        internal static List<TodoItem> ReadReportTodos(string bot, DateTime date)
        {
            List<TodoItem> loaded = new List<TodoItem>();
            if (string.IsNullOrEmpty(bot) || !File.Exists(TodoFilePath)) return loaded;
            // 日报只取当前文件。读取失败时不用旧备份，避免把已删除、已撤回的事项交给模型。
            if (!TryLoadTodosFromFile(TodoFilePath, loaded)) throw new IOException();
            return loaded.FindAll(t => t.OwnerBotId == bot &&
                (t.Done ? t.CompletedAt.Date == date.Date : t.CreatedAt.Date == date.Date));
        }

        static bool TryLoadTodosFromFile(string filePath, List<TodoItem> target)
        {
            string[] lines;
            if (!AtomicFile.TryReadNonEmptyLines(filePath, out lines)) return false;

            bool sawHeader = false;
            int nonEmptyLines = 0;
            int validItems = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                nonEmptyLines++;
                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    if (string.Equals(line.Trim(), TodoFileHeader, StringComparison.Ordinal))
                        sawHeader = true;
                    continue;
                }
                string[] p = line.Split('|');
                if (p.Length < 3) continue;
                try
                {
                    string txt = Encoding.UTF8.GetString(Convert.FromBase64String(p[2]));
                    if (string.IsNullOrWhiteSpace(txt)) continue;
                    // 旧文件只有三列。归属不明的待办仍留在本地，避免完成时写给无关助理。
                    string owner = "";
                    if (p.Length > 3)
                    {
                        try { owner = Encoding.UTF8.GetString(Convert.FromBase64String(p[3])); }
                        catch (FormatException) { }
                    }
                    target.Add(new TodoItem { Done = p[0] == "1", Id = p[1], Text = txt, OwnerBotId = owner,
                        CreatedAt = RecordedTime(p, 4), CompletedAt = RecordedTime(p, 5) });
                    validItems++;
                }
                catch { }
            }
            if (nonEmptyLines == 0) return false;
            return sawHeader || validItems > 0;
        }

        public bool SaveTodos()
        {
            try
            {
                StringBuilder sb = new StringBuilder(256);
                sb.AppendLine(TodoFileHeader);
                for (int i = 0; i < todos.Count; i++)
                {
                    TodoItem t = todos[i];
                    sb.Append(t.Done ? "1|" : "0|");
                    sb.Append(t.Id);
                    sb.Append('|');
                    sb.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(t.Text ?? ""))).Append('|');
                    sb.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(t.OwnerBotId ?? ""))).Append('|');
                    sb.Append(t.CreatedAt.Ticks).Append('|').Append(t.CompletedAt.Ticks).AppendLine();
                }
                AtomicFile.WriteAllTextAtomic(TodoFilePath, sb.ToString(), true);
                return true;
            }
            catch
            {
                if (TodoSaveFailed != null) TodoSaveFailed(TodoWriteError);
                return false;
            }
        }

        void OnTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            bool changed = false, firedSaved = false;
            // 睡眠唤醒后可能同时到期多项，按原到期顺序提醒。
            while (active.Count > 0 && active[0].FireAt <= now)
            {
                ReminderItem due = active[0];
                string lbl = due.Label;
                firedSaved |= active[0].Persistent;
                active.RemoveAt(0);
                changed = true;
                if (due.Persistent && SnoozeFired != null) SnoozeFired(due);
                else if (ReminderFired != null) ReminderFired("⏰ " + lbl);
            }
            if (firedSaved) SaveSnoozes(null, null, false);
            RescheduleTimer();
            if (changed && ListChanged != null) ListChanged();
        }

        public bool TryHandleLocalMessage(string message, string owner, out string result, out bool applied)
        {
            applied = false;
            if (TryAnswerLocalQuery(message, out result)) { applied = true; return true; }
            if (MissingTodo(message)) { result = I18n.T("请在待办后面补充内容", "Add some text after “To-do”."); return true; }
            DateTime due;
            string label, issue;
            if (TryParseClockReminder(message, DateTime.Now, out due, out label, out issue))
            {
                ReminderItem exact = AddAt(due, label);
                applied = true;
                result = I18n.T("已设提醒 · ", "Reminder set · ") + DescribeTime(exact.FireAt) + "  " + exact.Label;
                return true;
            }
            if (issue.Length > 0) { result = issue; return true; }
            double seconds;
            if (TryParseDurationReminder(message, out seconds, out label))
            {
                ReminderItem alarm = AddAfterSeconds(seconds, label);
                applied = alarm != null;
                result = alarm == null ? I18n.T("未能设置提醒，请缩短时长", "Could not set reminder. Try a shorter duration.") :
                    I18n.T("已设提醒 · ", "Reminder set · ") + alarm.FireAt.ToString(alarm.FireAt.Date == DateTime.Today ? "HH:mm:ss" : I18n.T("MM月dd日 HH:mm", "MMM d HH:mm"), System.Globalization.CultureInfo.InvariantCulture) +
                    "  " + alarm.Label;
                return true;
            }
            string todo;
            if (TryParseOfflineTodo(message, out todo))
            {
                applied = AddTodo(todo, owner) != null;
                result = applied ? I18n.T("已加入待办 · ", "To-do saved · ") + todo : TodoWriteError;
                return true;
            }
            result = "";
            return false;
        }

        // 只接受明确的提醒请求，避免把聊天中的时长误当作倒计时。
        public static bool TryParseOfflineReminder(string input, out double seconds, out string label)
        {
            DateTime now = DateTime.Now, due;
            string error;
            if (TryParseClockReminder(input, now, out due, out label, out error))
            { seconds = (due - now).TotalSeconds; return true; }
            seconds = 0;
            return error.Length == 0 && TryParseDurationReminder(input, out seconds, out label);
        }

        static bool TryParseDurationReminder(string input, out double seconds, out string label)
        {
            seconds = 0;
            label = "";
            if (string.IsNullOrWhiteSpace(input)) return false;
            string s = input.Trim();

            if (s.Length > 1000 || s.IndexOf('\n') >= 0) return false;
            Match start = RxReminderStart.Match(s);
            int pos = start.Length;
            double total = 0;
            for (int part = 0; part < 4; part++)
            {
                Match unit = RxDuration.Match(s, pos);
                if (!unit.Success) break;
                pos += unit.Length;
                if (!unit.Groups["value"].Success) { total += 1800; continue; }
                double amount;
                if (!TryReadDurationAmount(unit.Groups["value"].Value, out amount)) return false;
                string kind = unit.Groups["unit"].Value;
                if (kind.Contains("半")) amount += 0.5;
                char ch = char.ToLowerInvariant(kind[0]);
                double factor = ch == '天' ? 86400 : (ch == '小' || ch == '个' || ch == '半' || ch == 'h') ? 3600 :
                    (ch == '分' || ch == 'm') ? 60 : 1;
                total += amount * factor;
            }
            if (total <= 0 || total > (DateTime.MaxValue - DateTime.Now).TotalSeconds - 1) return false;
            string tail = s.Substring(pos).Trim();
            Match action = RxReminderAction.Match(tail);
            if (!start.Groups["intent"].Success && !action.Success) return false;
            seconds = total;
            int prefix = action.Success ? action.Length : RxReminderSuffix.Match(tail).Length;
            label = tail.Substring(prefix).TrimStart(' ', '：', ':', ',', '，');
            if (label.StartsWith("to ", StringComparison.OrdinalIgnoreCase)) label = label.Substring(3).Trim();
            if (label.Length == 0) label = I18n.T("到时间啦", "Time's up!");
            return true;
        }

        // Instant offline todo shortcut: "记个待办 交周报", "待办：买牛奶", "todo: send report"
        public static bool TryParseOfflineTodo(string input, out string todoText)
        {
            todoText = "";
            if (string.IsNullOrWhiteSpace(input)) return false;
            string s = input.Trim();
            for (int i = 0; i < TodoPrefixes.Length; i++)
            {
                string p = TodoPrefixes[i];
                if (s.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    if ((p == "todo" || p == "to-do") && s.Length > p.Length && char.IsLetterOrDigit(s[p.Length])) return false;
                    string tail = s.Substring(p.Length).TrimStart();
                    if (p == "to-do" && !tail.StartsWith(":") && !tail.StartsWith("：")) return false;
                    bool explicitAdd = tail.StartsWith("：") || tail.StartsWith(":") || p.StartsWith("记") ||
                        p.StartsWith("加") || p.StartsWith("新增") || p.StartsWith("添加") || p.StartsWith("帮我");
                    string rest = tail.TrimStart(' ', '：', ':', '，', ',', '、');
                    if (!explicitAdd && (RxTodoQuestion.IsMatch(rest) || rest.EndsWith("？") || rest.EndsWith("?"))) return false;
                    if (!string.IsNullOrWhiteSpace(rest))
                    {
                        todoText = rest;
                        return true;
                    }
                }
            }
            return false;
        }

        public static string ExtractAndScheduleAiAlarms(string reply, ReminderEngine engine, out int scheduledCount)
        {
            scheduledCount = 0;
            if (string.IsNullOrEmpty(reply)) return reply;

            MatchCollection matches = RxAiAlarm.Matches(reply);
            for (int i = 0; i < matches.Count; i++)
            {
                Match m = matches[i];
                double mins;
                if (double.TryParse(m.Groups[1].Value, out mins) && mins > 0 && engine != null)
                {
                    if (engine.AddAfterSeconds(mins * 60.0, m.Groups[2].Value.Trim()) != null) scheduledCount++;
                }
            }
            return scheduledCount > 0 ? RxAiAlarm.Replace(reply, "").Trim() : reply;
        }

        public static string ExtractAndAddAiTodos(string reply, ReminderEngine engine, out int addedCount)
        {
            addedCount = 0;
            if (string.IsNullOrEmpty(reply)) return reply;

            MatchCollection matches = RxAiTodo.Matches(reply);
            for (int i = 0; i < matches.Count; i++)
            {
                string txt = matches[i].Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(txt) && engine != null)
                {
                    if (engine.AddTodo(txt) != null) addedCount++;
                }
            }
            return addedCount > 0 ? RxAiTodo.Replace(reply, "").Trim() : reply;
        }

        // 只转换已匹配的时长，保留正文中的中文数字。
        static bool TryReadDurationAmount(string value, out double amount)
        {
            if (double.TryParse(value, System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture, out amount)) return true;
            const string digits = "零一二三四五六七八九";
            value = value.Replace('两', '二');
            int tens = value.IndexOf('十');
            if (tens < 0) amount = digits.IndexOf(value[0]);
            else
            {
                amount = (tens == 0 ? 1 : digits.IndexOf(value[0])) * 10;
                if (tens + 1 < value.Length) amount += digits.IndexOf(value[tens + 1]);
            }
            return amount > 0;
        }

        public void Dispose()
        {
            timer.Stop();
            timer.Dispose();
        }
    }
}
