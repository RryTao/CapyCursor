using System;
using System.Collections.Generic;

namespace CapyCursor
{
    // 仅匹配当前版本内置的编号和原始默认值。重命名、编辑职责、导入角色都不依赖译文。
    internal sealed class BuiltInCopy
    {
        internal readonly string Name, Role, EnglishName, EnglishRole, Pitch;
        BuiltInCopy(string name, string role, string enName, string enRole, string pitch = "")
        {
            Name = name;
            Role = role;
            EnglishName = enName;
            EnglishRole = enRole;
            Pitch = pitch;
        }

        static readonly Dictionary<string, BuiltInCopy> items = new Dictionary<string, BuiltInCopy>(StringComparer.Ordinal)
        {
            { "secretary", new BuiltInCopy("小蜜", "帮你安排事，找对的同事来做", "Honey", "Plans tasks and coordinates your team.") },
            { "official-general", new BuiltInCopy("通用办公", "通用办公", "Office assistant", "General office tasks", "Turn a request into a checklist and work through it step by step.") },
            { "official-watch", new BuiltInCopy("盯单巡检", "盯单巡检", "Order tracker", "Order monitoring", "Check connected stores and flag order updates that need attention.") },
            { "official-ops", new BuiltInCopy("值班运维", "值班运维", "Service monitor", "Operations", "Run read-only checks and ask before sending anything.") },
            { "playbook:pb-publisher", new BuiltInCopy("小红书/抖音发布官", "矩阵发布官", "Social publisher", "Cross-platform publishing", "Prepare posts for RedNote, Douyin, Channels and Bilibili. Review before publishing.") },
            { "playbook:pb-selfmedia", new BuiltInCopy("自媒体一条龙", "内容操盘手", "Content planner", "Content production", "Plan a post from the first idea to a script, cover and performance review.") },
            { "playbook:pb-weekly", new BuiltInCopy("周报整理", "写作搭档", "Weekly recap", "Writing partner", "Turn scattered notes into a one-page weekly report.") },
            { "playbook:pb-meeting", new BuiltInCopy("会议纪要", "会议记录", "Meeting notes", "Meeting recorder", "Pull decisions, owners and deadlines from notes or a transcript.") },
            { "playbook:pb-monitor", new BuiltInCopy("竞品/舆情盯梢", "调研同事", "Page watcher", "Research assistant", "Review selected pages each morning and flag what changed.") },
            { "playbook:pb-support", new BuiltInCopy("客服回复草稿", "客服搭档", "Support replies", "Customer support", "Draft replies from your library and mark details that need a human check.") },
            { "playbook:pb-excel", new BuiltInCopy("表格清洗与汇总", "数据搭档", "Spreadsheet cleanup", "Data assistant", "Clean CSV or Excel exports, remove duplicates and explain the totals.") },
            { "playbook:pb-recruit", new BuiltInCopy("招聘初筛", "招聘搭档", "Résumé review", "Recruiting assistant", "Compare résumés with role requirements and show the reasons for each score.") },
            { "playbook:pb-content", new BuiltInCopy("内容改写分发", "内容搭档", "Post editor", "Content assistant", "Adapt one article for WeChat, RedNote and Moments.") },
            { "playbook:pb-admin", new BuiltInCopy("差旅与报销整理", "行政搭档", "Travel expenses", "Admin assistant", "Match receipts to trips and flag missing documents.") },
            { "playbook:pb-reconcile", new BuiltInCopy("财务对账专员", "财务对账专员", "Reconciliation", "Reconciliation specialist", "Match transactions to payments and spot missing orders or fee differences.") },
            { "playbook:pb-radar", new BuiltInCopy("同城选题雷达", "爆款选题手", "Local trends", "Topic scout", "Explore popular local topics and draft a three-second opening hook.") },
            { "playbook:pb-docstudio", new BuiltInCopy("公文台账精排", "公文精排师", "Document layout", "Document editor", "Format announcements, minutes, proposals and registers consistently.") },
            { "engine-squad-publisher#0", new BuiltInCopy("发布专员", "发布项目专员（向小蜜交回执）", "Publishing lead", "Coordinates publishing and reports back.") },
            { "engine-squad-publisher#1", new BuiltInCopy("获客稿手", "内容搭档", "Copywriter", "Content assistant") },
            { "engine-squad-publisher#2", new BuiltInCopy("填表官", "发布填表专员", "Post setup", "Prepares publishing forms.") },
            { "engine-squad-reconcile#0", new BuiltInCopy("对账专员", "对账项目专员（向小蜜交回执）", "Finance lead", "Coordinates reconciliation and reports back.") },
            { "engine-squad-reconcile#1", new BuiltInCopy("核销官", "核销专员", "Payment matching", "Matches incoming payments.") },
            { "engine-squad-reconcile#2", new BuiltInCopy("催办官", "催办专员", "Follow-up", "Tracks outstanding items.") },
            { "engine-squad-radar#0", new BuiltInCopy("雷达专员", "雷达项目专员（向小蜜交回执）", "Research lead", "Coordinates topic research and reports back.") },
            { "engine-squad-radar#1", new BuiltInCopy("选题官", "选题雷达专员", "Topic scout", "Finds emerging trends.") },
            { "engine-squad-radar#2", new BuiltInCopy("种草官", "种草写手", "Social writer", "Writes product posts.") },
            { "engine-squad-doc-studio#0", new BuiltInCopy("公文专员", "公文项目专员（向小蜜交回执）", "Editorial lead", "Coordinates office documents and reports back.") },
            { "engine-squad-doc-studio#1", new BuiltInCopy("台账官", "数据台账专员", "Records", "Organizes registers and data.") },
            { "engine-squad-doc-studio#2", new BuiltInCopy("精排官", "公文精排专员", "Layout", "Formats office documents.") }
        };

        internal static BuiltInCopy For(string id)
        {
            BuiltInCopy copy;
            return !string.IsNullOrEmpty(id) && items.TryGetValue(id, out copy) ? copy : null;
        }
    }

    internal sealed partial class HiveEngineHost
    {
        readonly Dictionary<string, BuiltInCopy> marketDefaults = new Dictionary<string, BuiltInCopy>(StringComparer.Ordinal);

        internal void RestoreMarketNames(Dictionary<string, string> saved)
        {
            lock (stateLock)
            {
                foreach (var entry in saved)
                {
                    if (!entry.Key.StartsWith("official:", StringComparison.Ordinal) || string.IsNullOrEmpty(entry.Value)) continue;
                    BuiltInCopy copy = BuiltInCopy.For(entry.Key.Substring("official:".Length));
                    if (copy != null) marketDefaults[entry.Value] = copy;
                }
            }
        }

        void MatchDefaultLocked(LeaderBotView bot)
        {
            if (bot == null || string.IsNullOrEmpty(bot.Id)) return;
            BuiltInCopy copy;
            bot.Defaults = bot.Id == secretaryBotId ? BuiltInCopy.For("secretary") :
                marketDefaults.TryGetValue(bot.Id, out copy) ? copy : BuiltInCopy.For(bot.SquadSeat);
        }

        void SetSecretaryLocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            string previous = secretaryBotId;
            secretaryBotId = id;
            LeaderBotView bot;
            if (previous != id && allBots.TryGetValue(previous, out bot)) MatchDefaultLocked(bot);
            if (allBots.TryGetValue(id, out bot)) MatchDefaultLocked(bot);
        }

        // 演示脚本有明确的来源标记。外部模型即使返回完全相同的话，也应保留原文。
        static string DemoLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text == "在。" || text == "在") return "Hi! How can I help?";
            const string intro = "我是 HiveNex 里的同事";
            if (text.StartsWith(intro, StringComparison.Ordinal) || intro.StartsWith(text, StringComparison.Ordinal))
                return "I’m your desktop assistant. Try “Remind me in 15 minutes to take a break” or select some text and press Alt+W.";
            const string question = "你问的是：「";
            if (question.StartsWith(text, StringComparison.Ordinal)) return "You asked…";
            if (text.StartsWith(question, StringComparison.Ordinal))
            {
                int end = text.IndexOf("」\n", question.Length, StringComparison.Ordinal);
                if (end < 0) end = text.EndsWith("」", StringComparison.Ordinal) ? text.Length - 1 : text.Length;
                return "You asked “" + text.Substring(question.Length, end - question.Length) + "”";
            }
            return text;
        }
    }
}
