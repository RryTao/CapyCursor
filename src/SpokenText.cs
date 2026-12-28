using System;
using System.Text.RegularExpressions;

namespace CapyCursor
{
    internal static class SpokenText
    {
        // 只在听写时创建规则。保留专有名词、数字、链接和否定句，三种模式都从原始识别结果开始。
        static readonly Regex filler = new Regex(@"(^|[，。！？,\n])\s*(?:(?:嗯+|呃+|额+|啊这个|那个|就是说|怎么说呢)[，,、]\s*)+");
        static readonly Regex repeated = new Regex(@"(^|[，。！？,\n])\s*(请问|麻烦你|我想说|我的意思是|我觉得|就是说|然后|请帮我)(?:[，, ]*\2)+");
        static readonly Regex ask = new Regex(@"(吗|呢|么|可不可以|能不能|好不好|对不对|行不行)$");
        static readonly Regex chinese = new Regex(@"[\u3400-\u9fff]");
        static readonly Regex polite = new Regex(@"(^|[，。！？,\n])(?:请问|麻烦|请)?你(能否|可以|能|帮我|方便|好|看一下|确认一下)");
        static string FormatEnglish(string text, int mode)
        {
            // 原话模式保留大小写。链接、文件路径和账号不能被追加句号。
            if (mode == 0 || text.Length == 0 || !I18n.English ||
                text.IndexOfAny(new[] { '@', '/', '\\', '\n' }) >= 0 ||
                Regex.IsMatch(text, @"\b[a-z0-9_-]+\.[a-zA-Z]{2,}\b", RegexOptions.IgnoreCase) ||
                !Regex.IsMatch(text, @"[A-Za-z]\s+[A-Za-z]")) return text;
            const RegexOptions opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
            string clean = Regex.Replace(text, @"^(?:(?:um+|uh+|erm+)[, ]+\s*)+", "", opt);
            if (clean.Length == 0) return text;
            if (mode == 2)
                clean = Regex.Replace(clean, @"^(?:can|could|would) you (?:please )?(?!(?:not|never|just|only|still|ever|also)\b)", "Could you please ", opt);
            if (clean.Length > 1 && char.IsLower(clean[0]) && char.IsLower(clean[1]))
                clean = char.ToUpperInvariant(clean[0]) + clean.Substring(1);
            if (!char.IsLetterOrDigit(clean[clean.Length - 1])) return clean;
            bool question = Regex.IsMatch(clean, @"^(?:(?:can|could|would|will|do|did|are|have) you|(?:when|where|how|what|why) (?:do|does|are|can|is|did|would|will))\b", opt);
            return clean + (question ? "?" : ".");
        }

        internal static string Format(string value, int mode)
        {
            string text = (value ?? "").Trim();
            if (text.Length == 0 || !chinese.IsMatch(text)) return FormatEnglish(text, mode);
            if (mode > 0)
            {
                string cleaned = repeated.Replace(filler.Replace(text, "$1"), "$1$2").Trim();
                if (cleaned.Length > 0) text = cleaned;
            }
            if (mode == 2)
            {
                text = Regex.Replace(text, @"(请问|麻烦)你(?!们)", "$1您");
                text = polite.Replace(text, m => m.Value.Replace("你", "您"));
                text = Regex.Replace(text, @"(^|[。！？\n])帮我(看一下|确认|核对|发一下|查一下)", "$1请帮我$2");
                text = text.Replace("麻烦您帮我看一下", "烦请您查看").Replace("有空的话请", "方便时请");
            }
            if ("。！？!?….,，、：:；;~～】）)”’\"'".IndexOf(text[text.Length - 1]) >= 0 ||
                text.IndexOf("://", StringComparison.Ordinal) >= 0 || text.IndexOf('@') >= 0) return text;
            return text + (ask.IsMatch(text) ? "？" : "。");
        }
    }
}
