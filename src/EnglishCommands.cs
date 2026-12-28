using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CapyCursor
{
    internal sealed partial class ReminderEngine
    {
        // 英文的输入也只做本机意图识别。周期委托停在核对页，普通问题照常发送。
        const RegexOptions CommandOptions = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        const string EnglishTime = @"(?<h>\d{1,2})(?::(?<m>\d{1,2}))?(?:\s*(?<ap>am|pm))?(?=\s|,|$)";
        static readonly Regex AbsoluteReminder = new Regex(
            @"^(?:please\s+)?remind\s+me\s+(?:(?<day>today|tomorrow)\s+)?at\s+" + EnglishTime +
            @"(?:\s+(?<after>today|tomorrow)\b)?(?:[\s,]+(?:to\s+)?(?<body>.*))?$", CommandOptions);
        static readonly Regex EnglishTask = new Regex(
            @"^(?:please\s+)?(?<when>daily|weekdays|weekends|every\s+(?:day|weekday|weekend|monday|tuesday|wednesday|thursday|friday|saturday|sunday))" +
            @"\s+at\s+" + EnglishTime + @"[\s,]+(?:please\s+)?(?<body>(?:write|draft|prepare|summari[sz]e|list|review|create|generate|check|compare|track|report|send|give|compile|find|collect|monitor|analy[sz]e)\b.+)$", CommandOptions);
        static readonly Regex TaskList = new Regex(@"^(?:(?:show|view|open|list|manage)\s+)?(?:my\s+)?(?:scheduled|automatic|recurring)\s+tasks[.?!]?$", CommandOptions);
        static readonly Regex LocalList = new Regex(@"^(?:(?:show|view|open|list)\s+)?(?:my\s+)?(?<items>to-?dos|reminders|timers|alarms|(?:to-?do|reminder)\s+list)[.?!]?$", CommandOptions);

        static bool ReadEnglishClock(Match match, out int hour, out int minute)
        {
            minute = 0;
            if (!int.TryParse(match.Groups["h"].Value, out hour)) return false;
            string minutes = match.Groups["m"].Value;
            if (minutes.Length != 0 && (minutes.Length != 2 || !int.TryParse(minutes, out minute) || minute > 59)) return false;
            string marker = match.Groups["ap"].Value;
            if (marker.Length == 0) return minutes.Length == 2 && hour < 24;
            if (hour < 1 || hour > 12) return false;
            hour = hour % 12 + (marker.Equals("pm", StringComparison.OrdinalIgnoreCase) ? 12 : 0);
            return true;
        }

        static bool EnglishReminder(string input, DateTime now, out DateTime due, out string label, out string error)
        {
            due = DateTime.MinValue;
            label = error = "";
            Match m = AbsoluteReminder.Match(input);
            if (!m.Success || input.EndsWith("?", StringComparison.Ordinal)) return false;
            int hour, minute;
            string day = m.Groups["day"].Value + m.Groups["after"].Value;
            if (!ReadEnglishClock(m, out hour, out minute) || (m.Groups["day"].Success && m.Groups["after"].Success))
            {
                error = I18n.T("请核对时间，使用 09:30 或 9 am", "Check the time. Use 09:30 or 9 am.");
                return false;
            }
            DateTime at = now.Date.AddDays(day.Equals("tomorrow", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .AddHours(hour).AddMinutes(minute);
            if (at <= now || TimeZoneInfo.Local.IsAmbiguousTime(at) || TimeZoneInfo.Local.IsInvalidTime(at))
            {
                error = I18n.T("时间已过或当地时钟将切换，请重新选择", "Choose a future local time outside a clock change.");
                return false;
            }
            due = at;
            label = m.Groups["body"].Value.Trim();
            if (label.Length == 0) label = I18n.T("到时间啦", "Time's up!");
            return true;
        }

        static bool EnglishSchedule(string input, out RoutineItemDto draft)
        {
            draft = null;
            if (input.IndexOfAny(new[] { '\n', '\r' }) >= 0) return false;
            if (input.Length <= 50 && TaskList.IsMatch(input)) return true;
            Match m = EnglishTask.Match(input);
            if (!m.Success || input.EndsWith("?", StringComparison.Ordinal) || input.EndsWith("？", StringComparison.Ordinal)) return false;
            string when = m.Groups["when"].Value.ToLowerInvariant();
            int mask;
            if (when.EndsWith("weekday") || when == "weekdays") mask = 62;
            else if (when.EndsWith("weekend") || when == "weekends") mask = 65;
            else if (when.EndsWith(" day") || when == "daily") mask = 127;
            else
            {
                DayOfWeek day;
                if (!Enum.TryParse<DayOfWeek>(when.Substring(5).Trim(), true, out day)) return false;
                mask = 1 << (int)day;
            }
            int hour, minute;
            string at = ReadEnglishClock(m, out hour, out minute)
                ? string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hour, minute) : "";
            string prompt = m.Groups["body"].Value.Trim();
            draft = new RoutineItemDto { Enabled = true, At = at, DayMask = mask,
                Title = RoutineSchedule.TitleOf(prompt), Prompt = prompt };
            return true;
        }
    }
}
