using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CapyCursor
{
    internal sealed partial class ReminderEngine
    {
        // 一次性提醒与周期委托共用时钟读法，分别核对用途。
        const string ClockDigits = "0-9０-９零〇一二两三四五六七八九十";
        static readonly Regex RxClock = new Regex(
            @"^(?>(?:请|麻烦|帮我|给我|在|\s)*)(?<lead>提醒我|叫我|喊我|(?:设置?|定)(?:一个|个)?闹钟|闹钟)?(?>[\s:：]*)(?:在)?(?>\s*)" +
            @"(?<day>今天|今日|明天|明日|后天|后日|[今明](?=[早晚]))?(?>\s*)" +
            @"(?<period>凌晨|清晨|早上?|上午|中午|下午|傍晚|晚上?)?(?>\s*)" +
            @"(?<hour>[" + ClockDigits + @"]+)\s*(?:" +
            @"(?<colon>[:：])\s*(?<minute>[" + ClockDigits + @"]*)|" +
            @"[点时]\s*(?:钟|(?<part>半|一刻|三刻)|(?<minute>[" + ClockDigits + @"]+)\s*分|" +
            @"(?<minute>[0-9０-９]{2}|[零〇][一二三四五六七八九]|[一二两三四五六七八九]?十[一二三四五六七八九]?)(?![" + ClockDigits + @"]))?)" +
            @"[\s,，]*(?:(?:请|帮我)?(?<action>提醒我|叫我|喊我|定个?闹钟|提醒(?=[\s:：，,]|$)))?",
            RegexOptions.Compiled);
        static readonly Regex RxTodoQuestion = new Regex(
            @"^(?:有哪|有什么|还有|清单|列表|怎么|怎样|如何|是什么|在哪里|在哪|功能|能不能|可以吗|有多少|有几|有没有|剩下|剩几|剩多|查询|的用法|有什么用)",
            RegexOptions.Compiled);
        static readonly Regex RxListQuery = new Regex(
            @"^(?:请|帮我|给我)?(?:查看|看看|看一下|显示|列出|查询|打开|查一下)?(?:我的|我)?(?:有哪[几些]|有什么|还有哪些|还有什么|有几个|还有几个|有多少|还有多少)?(?:未完成的?)?" +
            @"(?<list>提醒|闹钟|待办(?:事项)?)(?:清单|列表|有哪些|有什么|还有哪些|还有什么|有几个|还有几个|有多少|还有多少|还有几项|在哪[里儿]?|查询)?$",
            RegexOptions.Compiled);

        static bool ReadClockNumber(string token, out int number)
        {
            number = -1;
            if (token.Length < 1 || token.Length > 3) return false;
            string s = token.Normalize(NormalizationForm.FormKC).Replace('〇', '零').Replace('两', '二');
            if (s.Length <= 2 && int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out number)) return true;
            const string digits = "零一二三四五六七八九";
            if (s.Length == 1 && (number = digits.IndexOf(s[0])) >= 0) return true;
            if (s.Length == 2 && s[0] == '零') return (number = digits.IndexOf(s[1])) >= 0;
            int ten = s.IndexOf('十');
            if ((ten != 0 && ten != 1) || s.Length - ten > 2) return false;
            int tens = ten == 0 ? 1 : digits.IndexOf(s[0]);
            int ones = s.Length == ten + 1 ? 0 : digits.IndexOf(s[ten + 1]);
            if (tens < 1 || ones < 0) return false;
            number = tens * 10 + ones;
            return true;
        }

        static bool AdjustClockHour(string period, ref int hour)
        {
            if (hour < 0 || hour > 23) return false;
            if (period.Length == 0) return true;
            if (period == "凌晨") { if (hour == 12) hour = 0; return hour < 7; }
            if (period == "中午")
            {
                if (hour == 1 || hour == 2) hour += 12;
                return hour >= 11 && hour <= 14;
            }
            if (period == "下午" || period == "傍晚" || period.StartsWith("晚"))
            {
                if (hour == 0 || (period != "下午" && hour == 12)) return false;
                if (hour < 12) hour += 12;
                return true;
            }
            return hour < 12;
        }

        static bool ReadMatchedClock(Match m, out int hour, out int minute)
        {
            string minuteText = m.Groups["minute"].Value, part = m.Groups["part"].Value;
            minute = part == "半" ? 30 : part == "一刻" ? 15 : part == "三刻" ? 45 : 0;
            return ReadClockNumber(m.Groups["hour"].Value, out hour) &&
                AdjustClockHour(m.Groups["period"].Value, ref hour) &&
                (!m.Groups["colon"].Success || minuteText.Length == 2) &&
                (minuteText.Length == 0 || (ReadClockNumber(minuteText, out minute) && minute <= 59));
        }

        // error 非空表示用户明确要提醒，但时间不成立。保留输入，不能静默顺延或转发。
        internal static bool TryParseClockReminder(string input, DateTime now, out DateTime due, out string label, out string error)
        {
            due = DateTime.MinValue;
            label = error = "";
            if (string.IsNullOrWhiteSpace(input) || input.Length > 1000) return false;
            string s = input.Trim();
            if (s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0) return false;
            if (s.StartsWith("remind ", StringComparison.OrdinalIgnoreCase) || s.StartsWith("please ", StringComparison.OrdinalIgnoreCase))
                return EnglishReminder(s, now, out due, out label, out error);
            Match m = RxClock.Match(s);
            if (!m.Success || !(m.Groups["lead"].Success || m.Groups["action"].Success)) return false;
            string tail = s.Substring(m.Length);
            int hour, minute;
            if (!ReadMatchedClock(m, out hour, out minute) ||
                (!m.Groups["action"].Success && Regex.IsMatch(tail, @"^(?:[:：][0-9０-９]|[0-9０-９]+分|左右|多钟?|半|一刻|三刻|钟|后提醒|和.+点提醒|(?:am|pm)\b)", RegexOptions.IgnoreCase)))
            {
                error = I18n.T("请确认时间，例如“明天 14:30 提醒我交稿”", "Check the time. Try “Remind me tomorrow at 14:30 to submit the draft.”");
                return false;
            }
            string day = m.Groups["day"].Value;
            int days = day.StartsWith("明") ? 1 : day.StartsWith("后") ? 2 : 0;
            DateTime time = now.Date.AddDays(days).AddMinutes(hour * 60 + minute);
            if (time <= now)
            {
                error = I18n.T("今天这个时间已过，请换个时间或写明“明天”", "That time has passed. Choose a later time or specify tomorrow.");
                return false;
            }
            if (TimeZoneInfo.Local.IsInvalidTime(time) || TimeZoneInfo.Local.IsAmbiguousTime(time))
            {
                error = I18n.T("本地时钟将在这时切换，请换一个时间", "The clocks change at that time. Choose a different time.");
                return false;
            }
            due = time;
            label = tail.TrimStart(' ', '：', ':', ',', '，', '、').Trim();
            if (label.Length == 0) label = I18n.T("到时间啦", "Time's up!");
            return true;
        }

        internal static string DescribeTime(DateTime due)
        {
            int days = (due.Date - DateTime.Today).Days;
            string date = days == 0 ? I18n.T("今天", "Today") : days == 1 ? I18n.T("明天", "Tomorrow") : days == 2 ? I18n.T("后天", "In two days") : due.ToString(I18n.T("MM月dd日", "MMM d"), CultureInfo.InvariantCulture);
            return date + I18n.T(" ", " at ") + due.ToString(due.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture);
        }

        internal int OpenTodoCount
        {
            get
            {
                int count = 0;
                foreach (TodoItem item in todos) if (!item.Done) count++;
                return count;
            }
        }

        internal static string SubmitLabel(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return I18n.T("发送", "Send");
            RoutineItemDto task;
            if (TryRoutineRequest(text, out task)) return task == null ? I18n.T("查看", "View") : I18n.T("核对计划", "Review");
            if (IsAgendaQuery(text) || LocalHelp(text).Length > 0) return I18n.T("查看", "View");
            if (MissingTodo(text)) return I18n.T("核对", "Check");
            string body;
            if (TryParseOfflineTodo(text, out body)) return I18n.T("记待办", "To-do");
            if (text.Length > 1000) return I18n.T("发送", "Send");
            DateTime time;
            string error;
            if (TryParseClockReminder(text, DateTime.Now, out time, out body, out error)) return I18n.T("设提醒", "Remind");
            if (error != "") return I18n.T("核对", "Check");
            double seconds;
            return TryParseDurationReminder(text, out seconds, out body) ? I18n.T("设提醒", "Remind") : I18n.T("发送", "Send");
        }

        static bool MissingTodo(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return false;
            string intent = input.Trim().TrimEnd(' ', '：', ':', '，', ',', '、');
            foreach (string prefix in TodoPrefixes)
                if (string.Equals(intent, prefix, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string LocalHelp(string input)
        {
            if (string.IsNullOrEmpty(input) || input.Length > 50) return "";
            string q = input.Trim().TrimEnd('？', '?', '。');
            if (q.Equals("How do I add a to-do", StringComparison.OrdinalIgnoreCase) || q == "待办怎么用" || q == "怎么添加待办" || q == "怎么记待办")
                return I18n.T("输入“待办：核对报名表”添加，再输入“我的待办”查看。", "Enter “To-do: check registration” to save it. Type “My to-dos” to see your list.");
            if (q.Equals("How do I set a reminder", StringComparison.OrdinalIgnoreCase) || q == "提醒怎么用" || q == "怎么设置提醒")
                return I18n.T("输入“15 分钟后提醒我喝水”或“明天 9 点提醒我开会”。退出程序后提醒失效。", "Try “Remind me in 15 minutes to drink water” or “Remind me tomorrow at 9 am to call Sam”. These reminders clear on exit.");
            return "";
        }

        static string QueryKind(string input)
        {
            if (string.IsNullOrWhiteSpace(input) || input.Length > 50) return "";
            Match english = LocalList.Match(input.Trim());
            if (english.Success) return english.Groups["items"].Value.StartsWith("to", StringComparison.OrdinalIgnoreCase) ? "todo" : "timer";
            string q = input.Trim().TrimEnd('？', '?', '。', '！', '!', '呢', '呀', '啊').Replace(" ", "");
            if (q == "提醒" || q == "闹钟" || q == "待办" || q == "待办事项") return "";
            return RxListQuery.Match(q).Groups["list"].Value;
        }

        internal static bool IsAgendaQuery(string input) { return QueryKind(input).Length > 0; }

        static string ShortItem(string value)
        {
            string line = (value ?? "").Replace("\r", " ").Replace("\n", " ");
            return line.Length > 56 ? line.Substring(0, 55) + "…" : line;
        }

        bool TryAnswerLocalQuery(string input, out string result)
        {
            result = "";
            string kind = QueryKind(input);
            if (kind == "")
            {
                result = LocalHelp(input);
                return result.Length > 0;
            }
            bool todo = kind == "todo" || kind.StartsWith("待办");
            int count = todo ? OpenTodoCount : active.Count;
            if (count == 0)
            {
                result = todo ? I18n.T("没有未完成的待办。输入“待办：核对报名表”即可添加。", "No open to-dos. Try “To-do: check registration”.") : I18n.T("暂无提醒。试试“明天9点提醒我开会”。", "No reminders. Try “Remind me tomorrow at 9 am to call Sam”.");
                return true;
            }
            StringBuilder sb = new StringBuilder(todo ? I18n.T("待办 · ", "To-dos · ") + count + I18n.T(" 项未完成", " open") : I18n.T("本机提醒 · ", "Reminders · ") + count + I18n.T(" 项", count == 1 ? " item" : " items"));
            int n = 0;
            if (todo)
            {
                foreach (TodoItem item in todos)
                {
                    if (item.Done) continue;
                    sb.AppendLine().Append(++n).Append(".  ").Append(ShortItem(item.Text));
                    if (n == 5) break;
                }
            }
            else foreach (ReminderItem item in active)
            {
                sb.AppendLine().Append(DescribeTime(item.FireAt)).Append("  ").Append(ShortItem(item.Label));
                if (++n == 5) break;
            }
            if (count > n) sb.AppendLine().Append(I18n.T("另有 ", "See Agenda for ")).Append(count - n).Append(I18n.T(" 项，可在「提醒待办」查看。", " more."));
            result = sb.ToString();
            return true;
        }
    }
}
