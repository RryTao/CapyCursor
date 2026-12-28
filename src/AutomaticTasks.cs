using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CapyCursor
{
    internal sealed partial class ReminderEngine
    {
        static readonly Regex RoutinePrefix = new Regex(
            @"^(?:请|麻烦|帮我|请你|请帮我)?在?\s*(?<repeat>每天|每日|每个?工作日|工作日|每周末|(?:每个?)?周一[到至]周五|每个?(?:周|星期)[一二三四五六日天](?:[、,，和](?:周|星期)?[一二三四五六日天])*)[\s，,]*");
        static readonly Regex RoutineAction = new Regex(
            @"^(?:给我|为我|帮我|发我|整理|汇总|总结|生成|[做写](?:一份|个|[日周月晨晚简]报)|检查|追踪|跟踪|分析|收集|监测|查看|查询|列出|准备|挑选|梳理|推送|更新|复盘|搜集|搜索|提炼|输出|制作|撰写|对比|盘点|筛选|回顾|阅读)");

        // 只把明确的周期委托送进核对页。附件、提醒和普通提问保留原有处理方式。
        internal static bool TryRoutineRequest(string input, out RoutineItemDto draft)
        {
            draft = null;
            if (string.IsNullOrWhiteSpace(input) || input.Length > 2000) return false;
            string s = input.Trim();
            if (s.Length <= 20 && Regex.IsMatch(s, @"^(?:查看|打开|列出|看看|管理)?(?:我的)?自动任务(?:列表|清单|有哪些)?[？?。]?$")) return true;
            if (s[0] < 128 && char.IsLetter(s[0])) return EnglishSchedule(s, out draft);
            Match period = RoutinePrefix.Match(s);
            if (!period.Success || s.IndexOfAny(new[] { '\n', '\r' }) >= 0) return false;
            string rest = s.Substring(period.Length);
            Match clock = RxClock.Match(rest);
            if (!clock.Success || clock.Groups["lead"].Success || clock.Groups["day"].Success ||
                clock.Groups["action"].Success) return false;

            string prompt = rest.Substring(clock.Length).TrimStart(' ', '：', ':', ',', '，', '、');
            if (prompt.StartsWith("请")) prompt = prompt.Substring(1).TrimStart();
            if (prompt.StartsWith("自动")) prompt = prompt.Substring(2).TrimStart();
            if (Regex.IsMatch(prompt, @"(?:[?？]|有哪些|有必要吗|可以吗|怎么办|怎么样|好不好|是什么|怎么做)[。！!]*$")) return false;
            if (!RoutineAction.IsMatch(prompt)) return false;
            if (prompt.StartsWith("帮我") && prompt.Length > 2) prompt = prompt.Substring(2).TrimStart();
            if (prompt.Length == 0 || prompt.StartsWith("提醒") || prompt.StartsWith("叫我")) return false;
            string days = period.Groups["repeat"].Value;
            int mask = 0;
            if (days == "每日" || days == "每天") mask = 127;
            else if (days == "每周末") mask = 65;
            else if (days.EndsWith("工作日") || days.Contains("到") || days.Contains("至")) mask = 62;
            else foreach (char c in days.Replace('天', '日'))
            {
                int d = "日一二三四五六".IndexOf(c);
                if (d >= 0) mask |= 1 << d;
            }
            int hour, minute;
            string at = ReadMatchedClock(clock, out hour, out minute)
                ? string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", hour, minute) : "";
            draft = new RoutineItemDto {
                Enabled = true, At = at, DayMask = mask, Title = RoutineSchedule.TitleOf(prompt), Prompt = prompt
            };
            return true;
        }
    }

    internal static class RoutineSchedule
    {
        const string NoChange = "本次没有新进展";
        const string CheckUpdate = "仅在已核对材料、确实没有变化时，单独回复“" + NoChange + "”，此时桌宠不提醒。";

        const string NoChangeEn = "No new updates.";
        const string CheckUpdateEn = " If and only if you verified there are no changes, reply with exactly “" + NoChangeEn + "” to skip the notification.";

        internal static bool SilentUpdate(RoutineItemDto task, string answer)
        {
            string reply = (answer ?? "").Trim();
            return (reply == NoChange && task.Prompt.EndsWith(CheckUpdate, StringComparison.Ordinal)) ||
                (reply == NoChangeEn && task.Prompt.EndsWith(CheckUpdateEn, StringComparison.Ordinal));
        }

        internal static string ReportInstructions(string request)
        {
            // 简短委托先补上可编辑的交付格式。已有资料范围、输出要求时保留原话。
            if (string.IsNullOrWhiteSpace(request)) return request;
            Match english = Regex.Match(request,
                @"^(?:(?:write|draft|prepare|create|generate|compile)\s+)?(?:(?:me\s+)?(?:a|my|the)\s+)?(daily|weekly)\s+report[.!]?$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (english.Success)
            {
                string template = english.Groups[1].Value.Equals("daily", StringComparison.OrdinalIgnoreCase)
                    ? I18n.T("仅根据这段对话中我提供的材料，", "Use only the material I provided in this chat. ") + Example(1).Prompt
                    : Example(2).Prompt;
                return request.TrimEnd('.', '!') + ".\r\n" + template;
            }
            Match report = Regex.Match(request, @"^(?:帮我|给我|为我)?(?:整理|做|写|生成|汇总|准备|撰写)?(?:一份|一下|个)?(?:今天的?|本周的?)?([日周]报)[。！!]?$");
            if (!report.Success) return request;
            string instruction = report.Groups[1].Value == "日报" ?
                I18n.T("仅根据这段对话中我提供的材料，", "Use only the material I provided in this chat. ") + Example(1).Prompt : Example(2).Prompt;
            return request.TrimEnd('。', '！', '!') + "。\r\n" + instruction;
        }

        internal static RoutineItemDto Example(int index)
        {
            string context = I18n.T("仅根据这段对话中我提供的材料，", "Use only the material I provided in this chat. ");
            string limits = I18n.T("没有足够材料时写清缺什么，不编造进度。只在对话中回复，不外发、不改动文件。", "If anything is missing, say so. Do not invent progress, send anything externally or change files. Reply in this chat only.");
            if (index == 0) return new RoutineItemDto { Title = I18n.T("晨间清单", "Morning priorities"), At = "09:00", DayMask = 62, Enabled = true,
                Prompt = context + I18n.T("整理今天最值得先做的三件事，注明截止时间和下一步。未给日期的单独列出。", "List my three priorities for today with deadlines and next steps. Separate items with no deadline. ") + limits };
            if (index == 1) return new RoutineItemDto { Title = I18n.T("下班日报", "Daily report"), At = "18:00", DayMask = 62, Enabled = true, Sources = 1,
                Prompt = I18n.T("按已完成、待解决、次日计划写 200 字内的日报。没有足够材料时注明缺口，不编造进度。仅在对话中回复，不外发、不改文件。", "In 150 words or fewer, summarize today's progress, blockers and plans for tomorrow. Flag gaps and do not invent progress. Reply only in this chat. Never send anything externally or change files.") };
            if (index == 3) return new RoutineItemDto { Title = I18n.T("项目进展追踪", "Project watch"), At = "16:30", DayMask = 62, Enabled = true,
                Prompt = context + I18n.T("对照上次追踪，列出新增进展、风险和下一步。首次先简述当前情况。", "Compare with the previous report. List changes, risks and next steps. If this is the first report, summarize the current state. ") + limits + I18n.T(CheckUpdate, CheckUpdateEn) };
            return new RoutineItemDto { Title = I18n.T("周五摘要", "Friday brief"), At = "17:00", DayMask = 32, Enabled = true,
                Prompt = context + I18n.T("总结本周一至今的关键进展、决定、风险和下周行动。每一项用一句话，注明依据。", "Summarize progress, decisions, risks and next week's actions since Monday. Use one sentence per item and give the source. ") + limits };
        }

        internal static double SecondsApart(string first, string second)
        {
            DateTimeOffset a, b;
            return DateTimeOffset.TryParse(first, CultureInfo.InvariantCulture, DateTimeStyles.None, out a) &&
                DateTimeOffset.TryParse(second, CultureInfo.InvariantCulture, DateTimeStyles.None, out b)
                ? Math.Abs((a - b).TotalSeconds) : double.MaxValue;
        }

        internal static string TriggerText(string value)
        {
            DateTimeOffset date;
            if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) return I18n.T("尚未触发", "No runs yet");
            return I18n.T("上次触发 ", "Last run ") + date.LocalDateTime.ToString("MM/dd HH:mm", CultureInfo.InvariantCulture);
        }

        internal static string TitleOf(string prompt)
        {
            string s = (prompt ?? "").Trim();
            int n = s.IndexOfAny(new[] { '。', '，', '、', ',', '\n', '\r' });
            if (n > 1) s = s.Substring(0, n);
            if (s.Length <= 18) return s;
            return s.Substring(0, char.IsHighSurrogate(s[17]) ? 17 : 18) + "…";
        }

        // 引擎用 0 表示星期日，空列表表示每天。界面中周一排在最前。
        internal static int ReadDays(List<JsonValue> days)
        {
            if (days == null || days.Count == 0) return 127;
            int mask = 0;
            foreach (JsonValue day in days)
                if (day != null && day.Kind == JsonKind.Number && day.NumVal >= 0 && day.NumVal <= 6)
                    mask |= 1 << (int)day.NumVal;
            return mask;
        }

        internal static string NormalizeTime(string value)
        {
            DateTime time;
            return DateTime.TryParseExact((value ?? "").Trim().Replace('：', ':'), "H:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out time)
                ? time.ToString("HH:mm", CultureInfo.InvariantCulture) : "";
        }

        internal static DateTime? Next(RoutineItemDto t, DateTime now)
        {
            if (t == null || !t.Enabled || t.Advanced || t.DayMask <= 0 || t.DayMask > 127) return null;
            string at = NormalizeTime(t.At);
            if (at.Length == 0) return null;
            DateTime next = now.Date.Add(TimeSpan.ParseExact(at, @"hh\:mm", CultureInfo.InvariantCulture));
            for (int i = 0; i <= 7; i++, next = next.AddDays(1))
                if (next > now && (t.DayMask & (1 << (int)next.DayOfWeek)) != 0 &&
                    !TimeZoneInfo.Local.IsInvalidTime(next)) return next;
            return null;
        }
    }
}
