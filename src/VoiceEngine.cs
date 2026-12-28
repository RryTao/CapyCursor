using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CapyCursor
{
    internal enum VoiceCommandKind
    {
        None = 0,
        DockToEdge = 1,
        StayPut = 2,
        FollowMouse = 3,
        SwitchLeader = 4,
        StopWork = 5,
        OpenWorkbench = 6,
        SilenceVoice = 7
    }

    internal sealed class VoiceCommand
    {
        public VoiceCommandKind Kind;
        public string TargetName = "";
    }

    // Dual-Engine Voice System for CapyCursor + HiveNex Assistant:
    //  1. TTS (Speaking): Built-in Windows speech synthesis + optional OpenAI-compatible cloud /audio/speech.
    //  2. STT (Listening): Built-in Windows speech recognition (Chinese or English) + optional cloud /audio/transcriptions via pure winmm.dll 16kHz PCM recorder.
    internal sealed class VoiceEngine : IDisposable
    {
        sealed class SwitchRule
        {
            public readonly Regex Pattern;
            public readonly bool IsBareSwap;
            public SwitchRule(string regex, bool isBare) { Pattern = new Regex(regex, RegexOptions.Compiled); IsBareSwap = isBare; }
        }

        public event Action<bool> SpeakingChanged;
        public event Action<bool> ListeningChanged;
        public event Action<string> InterimHeard;
        public event Action<string> FinalHeard;
        public event Action<string> VoiceError;

        readonly object ttsLock = new object();
        readonly object mciLock = new object();
        readonly object sttLock = new object();
        readonly bool headlessMode;
        SpeechSynthesizer synth;
        SpeechRecognitionEngine offlineRec;
        WinMmWavRecorder wavRecorder;
        string recordingLanguage;

        sealed class MciPlayRequest
        {
            public string FilePath;
            public int Generation;
            public int Volume;
            public string FallbackText;
            public string FallbackVoice;
            public int FallbackRate;
        }

        Thread mciThread;
        AutoResetEvent mciSignal;
        MciPlayRequest pendingMci;
        bool mciStopRequested;
        bool mciShutdown;

        volatile bool speaking;
        volatile bool listening;
        int listeningGeneration;
        HttpWebRequest transcriptionRequest;
        public int ListeningGeneration { get { return Thread.VolatileRead(ref listeningGeneration); } }
        public bool Muted { get; set; }
        volatile bool disposed;
        int speakGeneration;

        string voiceName = "";
        int speechRate; // -3..+4
        int speechVolume = 85;
        string cloudTtsUrl = "";
        string cloudTtsKey = "";
        string cloudTtsModel = "FunAudioLLM/CosyVoice2-0.5B";
        string cloudTtsVoice = "FunAudioLLM/CosyVoice2-0.5B:anna";
        string cloudAsrUrl = "";
        string cloudAsrKey = "";
        string cloudAsrModel = "FunAudioLLM/SenseVoiceSmall";

        public bool IsSpeaking { get { return speaking; } }
        public bool IsListening { get { return listening; } }

        public VoiceEngine(bool headlessTestMode)
        {
            headlessMode = headlessTestMode;
        }

        public void Configure(
            string preferredVoice, int rate, int volume,
            string asrUrl, string asrKey, string asrModel,
            string ttsUrl, string ttsKey, string ttsModel, string ttsVoice)
        {
            voiceName = preferredVoice ?? "";
            speechRate = (int)MathUtil.Clamp(rate, -3, 4);
            speechVolume = (int)MathUtil.Clamp(volume, 0, 100);
            cloudAsrUrl = (asrUrl ?? "").Trim();
            cloudAsrKey = (asrKey ?? "").Trim();
            cloudAsrModel = string.IsNullOrWhiteSpace(asrModel) ? "FunAudioLLM/SenseVoiceSmall" : asrModel.Trim();
            cloudTtsUrl = (ttsUrl ?? "").Trim();
            cloudTtsKey = (ttsKey ?? "").Trim();
            cloudTtsModel = string.IsNullOrWhiteSpace(ttsModel) ? "FunAudioLLM/CosyVoice2-0.5B" : ttsModel.Trim();
            cloudTtsVoice = string.IsNullOrWhiteSpace(ttsVoice) ? "FunAudioLLM/CosyVoice2-0.5B:anna" : ttsVoice.Trim();

            lock (ttsLock)
            {
                if (synth != null) ApplySynthSettings(synth, voiceName, speechRate);
            }
        }

        static readonly string[,] KnownFriendlyVoices =
        {
            { "Huihui", "慧慧（中文女声）", "Huihui (Mandarin, F)" },
            { "Yaoyao", "瑶瑶（中文女声）", "Yaoyao (Mandarin, F)" },
            { "Kangkang", "康康（中文男声）", "Kangkang (Mandarin, M)" },
            { "Xiaoxiao", "晓晓（中文女声）", "Xiaoxiao (Mandarin, F)" },
            { "Yunxi", "云希（中文男声）", "Yunxi (Mandarin, M)" },
            { "Xiaoyi", "晓伊（中文女声）", "Xiaoyi (Mandarin, F)" },
            { "Yunjian", "云健（中文男声）", "Yunjian (Mandarin, M)" },
            { "Yunyang", "云扬（中文男声）", "Yunyang (Mandarin, M)" },
            { "Lili", "莉莉（中文女声）", "Lili (Mandarin, F)" },
            { "Hanhan", "涵涵（台湾女声）", "Hanhan (Taiwan, F)" },
            { "Yating", "雅婷（台湾女声）", "Yating (Taiwan, F)" },
            { "Zhiwei", "志伟（台湾男声）", "Zhiwei (Taiwan, M)" },
            { "Tracy", "Tracy（粤语女声）", "Tracy (Cantonese, F)" },
            { "Danny", "Danny（粤语男声）", "Danny (Cantonese, M)" },
            { "Zira", "Zira（英文女声）", "Zira (US, F)" },
            { "David", "David（英文男声）", "David (US, M)" },
            { "Mark", "Mark（英文男声）", "Mark (US, M)" },
            { "Hazel", "Hazel（英式女声）", "Hazel (UK, F)" },
            { "George", "George（英式男声）", "George (UK, M)" },
            { "Haruka", "Haruka（日文女声）", "Haruka (Japanese, F)" },
            { "Ayumi", "Ayumi（日文女声）", "Ayumi (Japanese, F)" },
            { "Ichiro", "Ichiro（日文男声）", "Ichiro (Japanese, M)" },
            { "Heami", "Heami（韩文女声）", "Heami (Korean, F)" }
        };

        public static string FriendlyVoiceName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName)) return I18n.T("系统默认音色", "System voice");
            string s = rawName.Trim();
            for (int i = 0; i < KnownFriendlyVoices.GetLength(0); i++)
            {
                if (ContainsAsciiWord(s, KnownFriendlyVoices[i, 0]))
                    return KnownFriendlyVoices[i, I18n.English ? 2 : 1];
            }

            if (s.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(10).Trim();
            s = StripInsensitiveToken(s, " Online (Natural)");
            s = StripInsensitiveToken(s, " Desktop");
            s = StripInsensitiveToken(s, " Mobile");
            s = s.Trim();
            return string.IsNullOrEmpty(s) ? rawName.Trim() : s;
        }

        static bool ContainsAsciiWord(string text, string word)
        {
            int pos = 0;
            while (pos < text.Length)
            {
                int idx = text.IndexOf(word, pos, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) return false;
                bool leftOk = (idx == 0) || !IsAsciiLetter(text[idx - 1]);
                int end = idx + word.Length;
                bool rightOk = (end >= text.Length) || !IsAsciiLetter(text[end]);
                if (leftOk && rightOk) return true;
                pos = idx + 1;
            }
            return false;
        }

        static bool IsAsciiLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        static string StripInsensitiveToken(string text, string token)
        {
            int idx = text.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            while (idx >= 0)
            {
                text = text.Remove(idx, token.Length);
                idx = text.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            }
            return text;
        }

        public static string[] ListInstalledVoices()
        {
            List<string> list = new List<string>();
            try
            {
                using (SpeechSynthesizer tmp = new SpeechSynthesizer())
                {
                    foreach (InstalledVoice iv in tmp.GetInstalledVoices())
                    {
                        if (iv != null && iv.Enabled && iv.VoiceInfo != null)
                            list.Add(iv.VoiceInfo.Name);
                    }
                }
            }
            catch { }
            return list.ToArray();
        }

        static RecognizerInfo FindRecognizer(string language)
        {
            try
            {
                foreach (RecognizerInfo ri in SpeechRecognitionEngine.InstalledRecognizers())
                {
                    if (ri.Culture != null && string.Equals(ri.Culture.TwoLetterISOLanguageName, language, StringComparison.OrdinalIgnoreCase))
                        return ri;
                }
            }
            catch { }
            return null;
        }

        public static bool HasOfflineChineseRecognizer() { return FindRecognizer("zh") != null; }
        internal static bool HasRecognizer(string language) { return FindRecognizer(language) != null; }

        static readonly string[] DockPhrases =
        {
            "别跟着我", "不要跟着我", "别跟着我跑", "不要跟着", "别跟着", "不用跟着", "别再跟着", "不要跟了", "别跟了",
            "去边上", "回边上", "回边缘", "去边缘", "回窝", "缩回去", "缩回边上", "缩回边缘"
        };

        static readonly string[] StayPutPhrases =
        {
            "原地待着", "原地趴着", "待在原地", "呆在原地", "趴在原地", "别乱跑", "停在原地", "原地别动"
        };

        static readonly string[] FollowPhrases =
        {
            "过来陪我", "跟着我", "出来陪我", "恢复跟随", "继续跟随", "继续跟着", "跟我走"
        };

        static readonly string[] StopWorkPhrases =
        {
            "停下", "停下来", "停一下", "别干了", "不要干了", "停止工作", "闭嘴", "静音",
            "别说了", "不要说了", "别说话", "别念了", "停止说话"
        };

        static readonly string[] OpenWorkbenchPhrases =
        {
            "打开高级后台", "展开高级后台", "打开后台", "展开工作台", "打开工作台", "展开后台", "进入后台", "进入工作台",
            "把工作台打开", "把后台打开"
        };

        static readonly string[] NonCommandPrefixes =
        {
            "帮我写", "请写", "帮我查", "帮我翻译", "帮我改", "帮我整理", "帮我总结", "帮我分析", "帮我生成", "帮我转",
            "翻译", "总结", "解释", "为什么", "为啥", "怎么", "如何", "什么是"
        };

        static readonly string[] QuestionOrTroubleshootTokens =
        {
            "怎么办", "怎么", "为什么", "为啥", "如何", "什么是", "是不是", "有没有", "能不能", "会不会", "报错", "失败", "卡死"
        };

        // Only explicit polite/vocative prefixes may precede an anchored command (never arbitrary nouns like "电脑"/"手机"/"微信").
        static readonly string[] CommandLeadPrefixes =
        {
            "卡皮巴拉", "麻烦你", "请你", "帮我", "麻烦", "给我", "快点", "赶紧", "赶快",
            "好了", "好啦", "行了", "算了", "你们", "桌宠", "小宠", "宠物", "助理", "助手", "小蜜", "豚豚",
            "请", "先", "快", "你", "喂", "嘿", "哎", "诶"
        };

        static readonly string[] CommandCommonSuffixes =
        {
            "一会儿", "一下", "一会", "吧", "呀", "啊", "哦", "啦", "嘛", "咯", "呗", "了", "哈", "呢", "下", "先"
        };

        static readonly string[] DockExtraSuffixes = { "待着", "呆着", "趴着", "歇着", "休息", "值班", "跑", "走", "去" };
        static readonly string[] StayPutExtraSuffixes = { "别动", "歇着", "休息", "待着", "呆着" };
        static readonly string[] FollowExtraSuffixes = { "玩", "聊聊", "聊天", "干活", "走" };

        static readonly string[] SwitchTrailingParticles =
        {
            "出来陪我", "过来陪我", "出来一下", "过来一下", "出来干活", "出来帮忙",
            "出来", "过来", "一下", "吧", "呀", "啊", "呢", "啦", "哦", "嘛", "咯", "呗", "了"
        };

        // Common Chinese measure words / classifiers: everyday "换件衣服", "换一杯茶", "换首歌", "换份方案" are NOT SwitchLeader!
        static readonly string[] BareSwapClassifiers =
        {
            "个", "种", "件", "套", "双", "条", "杯", "本", "张", "首",
            "份", "台", "家", "批", "把", "碗", "瓶", "块", "盒", "袋",
            "盘", "辆", "部", "篇", "段", "句", "支", "根", "道", "场",
            "趟", "页", "款", "颗", "粒", "幅", "帧", "顿", "遍", "番",
            "副", "串", "束", "堆", "壶", "罐", "桶", "箱", "卷", "册",
            "封", "滴", "片", "桌", "间", "座", "栋", "艘", "架", "枚",
            "顶", "盏", "次", "轮"
        };

        static readonly string[] BareSwapBlockPrefixes =
        {
            "一下", "一换", "别的", "别人", "其他", "其它", "另外",
            "算", "行", "言", "衣", "装", "鞋", "帽", "钱", "水", "气", "班", "乘", "手", "位",
            "歌曲", "密码", "账号", "方向", "角度", "方式", "方法", "话题", "说法", "风格",
            "背景", "颜色", "皮肤", "主题", "壁纸", "字体", "思路", "地方", "时间", "位置",
            "顺序", "姿势", "表情", "语气", "心情", "名字", "深色", "浅色", "暗色", "亮色", "夜间", "日间", "护眼"
        };

        // Non-leader nouns frequently paired with "换成..." / "切换到..." in ordinary chat prompts.
        static readonly string[] SwitchNonLeaderSuffixes =
        {
            "格式", "模式", "主题", "语言", "字体", "字号", "编码", "颜色", "配色", "风格", "语气", "口吻",
            "文件", "文档", "表格", "图片", "视频", "音频", "代码", "版本", "分支", "环境", "端口", "形式",
            "界面", "视图", "窗口", "页面", "标签", "屏幕", "桌面", "键盘", "输入法", "网络", "账号",
            "频道", "节点", "线路", "代理", "音色", "声音", "音量", "画质", "分辨率", "布局", "排版",
            "模板", "样式", "背景", "壁纸", "头像", "皮肤", "单位", "币种", "货币", "汇率", "标点",
            "英文", "英语", "中文", "汉语", "日语", "日文", "韩语", "韩文", "法语", "法文", "德语", "德文",
            "俄语", "俄文", "粤语", "繁体", "简体", "白话", "口语", "普通话", "文言文", "大白话",
            "写法", "方案", "思路", "内容", "数据", "接口", "模型", "渠道", "引擎", "密钥", "地址",
            "设置", "选项", "参数", "配置", "版"
        };

        static readonly HashSet<string> SwitchNonLeaderExact = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "pdf", "word", "doc", "docx", "excel", "xls", "xlsx", "ppt", "pptx", "csv", "json", "xml",
            "yaml", "yml", "html", "md", "markdown", "txt", "png", "jpg", "jpeg", "webp", "gif", "svg",
            "mp3", "mp4", "wav", "zip", "utf8", "utf-8", "gbk", "base64", "ascii",
            "横屏", "竖屏", "横版", "竖版", "全屏", "高清", "标清", "无痕", "飞行", "自动", "手动", "默认",
            "静音", "省电", "性能", "简洁", "详细", "专业", "正式", "幽默", "温柔", "可爱", "纯文本",
            "列表", "大纲", "脑图", "思维导图", "人民币", "美元", "欧元", "日元", "摄氏度", "华氏度",
            "大写", "小写", "全角", "半角", "西班牙语", "意大利语", "葡萄牙语", "阿拉伯语", "书面语"
        };

        static readonly HashSet<string> SwitchStopTargets = new HashSet<string>(StringComparer.Ordinal)
        {
            "你", "我", "它", "他", "她", "自己", "大家", "一下", "一个", "个", "成", "回", "到", "出来", "过来"
        };

        static readonly SwitchRule[] SwitchRules =
        {
            new SwitchRule("^(?:(?:请|请你|帮我|麻烦|麻烦你|给我|先|快|赶紧|好了|好啦)[，,\\s]*)?把\\s*([^把叫让换，,。！？!?]+?)\\s*(?:叫出来|换出来|请出来|叫过来|换过来)", false),
            new SwitchRule("^(?:(?:请|请你|帮我|麻烦|麻烦你|给我|先|快|赶紧|好了|好啦)[，,\\s]*)?(?:叫|让|换)\\s*([^叫让换，,。！？!?]+?)\\s*(?:出来|过来)", false),
            new SwitchRule("^(?:(?:帮我|麻烦|麻烦你|给我|先|快|赶紧|好了|好啦)[，,\\s]*)?请\\s*([^请帮叫让换把，,。！？!?]+?)\\s*(?:出来|过来)", false),
            new SwitchRule("^(?:(?:请|请你|帮我|麻烦|麻烦你|给我|先|快|赶紧|好了|好啦)[，,\\s]*)?(?:切换到|切换成|切换为|切到|切换)\\s*(.+)$", true),
            new SwitchRule("^(?:(?:请|请你|帮我|麻烦|麻烦你|给我|先|快|赶紧|好了|好啦)[，,\\s]*)?(?:换成|换回|换为|换)\\s*(.+)$", true)
        };

        static readonly char[] VoiceTrimChars =
        {
            ' ', '\t', '\r', '\n',
            '，', '。', '！', '？', '、', '；', '：', '…', '～', '~',
            ',', '.', '!', '?', ';', ':', '"', '\'', '“', '”', '‘', '’',
            '「', '」', '『', '』', '（', '）', '(', ')'
        };

        static readonly char[] BareSwapPunctChars = { '，', '。', '！', '？', '；', ',', '.', '!', '?', ';' };

        static readonly Regex RxCodeFence = new Regex("```[\\s\\S]*?```", RegexOptions.Compiled);
        static readonly Regex RxUrl = new Regex("https?://\\S+", RegexOptions.Compiled);
        static readonly Regex RxMdTokens = new Regex("[`*_#>~\\[\\]]+", RegexOptions.Compiled);
        static readonly Regex RxSpaces = new Regex("\\s+", RegexOptions.Compiled);

        // 英文也只接受完整、直接的指令，避免截取普通问句中的关键词。
        static bool TryEnglishVoiceCommand(string input, VoiceCommand cmd)
        {
            if (input.Length > 80 || input.Length < 4 || !IsAsciiLetter(input[0])) return false;
            string utterance = Regex.Replace(input.TrimEnd('.', '!', '。', '！'), @"\s+", " ").Trim();
            if (utterance.StartsWith("please ", StringComparison.OrdinalIgnoreCase)) utterance = utterance.Substring(7);
            switch (utterance.ToLowerInvariant())
            {
                case "go to the edge": case "back to the edge": case "dock": case "stop following me":
                    cmd.Kind = VoiceCommandKind.DockToEdge; break;
                case "stay here": case "stay put":
                    cmd.Kind = VoiceCommandKind.StayPut; break;
                case "come back": case "follow me": case "follow the mouse": case "follow my cursor":
                    cmd.Kind = VoiceCommandKind.FollowMouse; break;
                case "open studio": case "open the studio": case "open workbench": case "open the workbench":
                    cmd.Kind = VoiceCommandKind.OpenWorkbench; break;
                case "stop working":
                    cmd.Kind = VoiceCommandKind.StopWork; break;
                case "stop speaking": case "stop reading":
                    cmd.Kind = VoiceCommandKind.SilenceVoice; break;
                default:
                    const string prefix = "switch to assistant ";
                    if (!utterance.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
                    string name = utterance.Substring(prefix.Length).Trim();
                    if (name.Length == 0 || name.Length > 30 || name.IndexOfAny(new[] { '?', '!', ',', '.', '？', '！', '，' }) >= 0) return false;
                    cmd.Kind = VoiceCommandKind.SwitchLeader;
                    cmd.TargetName = name;
                    break;
            }
            return true;
        }

        public static bool TryParseVoiceCommand(string heard, out VoiceCommand cmd)
        {
            cmd = new VoiceCommand { Kind = VoiceCommandKind.None, TargetName = "" };
            if (string.IsNullOrWhiteSpace(heard)) return false;

            string rawTrim = heard.Trim();
            if (rawTrim.EndsWith("?", StringComparison.Ordinal) || rawTrim.EndsWith("？", StringComparison.Ordinal))
                return false;

            if (TryEnglishVoiceCommand(rawTrim, cmd)) return true;
            string trimmed = TrimVoicePunctuation(rawTrim);
            if (string.IsNullOrEmpty(trimmed)) return false;

            string compact = StripAllPunctuationAndSpaces(trimmed);
            if (compact.Length == 0 || compact.Length > 26) return false;

            for (int i = 0; i < NonCommandPrefixes.Length; i++)
                if (compact.StartsWith(NonCommandPrefixes[i], StringComparison.Ordinal)) return false;

            if (ContainsAny(compact, QuestionOrTroubleshootTokens)) return false;

            // Negative / docking phrases MUST be checked before FollowMouse ("别跟着我" contains "跟着我"!)
            if (MatchesAnchoredCommand(compact, DockPhrases, DockExtraSuffixes)) { cmd.Kind = VoiceCommandKind.DockToEdge; return true; }
            if (MatchesAnchoredCommand(compact, StayPutPhrases, StayPutExtraSuffixes)) { cmd.Kind = VoiceCommandKind.StayPut; return true; }
            if (MatchesAnchoredCommand(compact, OpenWorkbenchPhrases, null)) { cmd.Kind = VoiceCommandKind.OpenWorkbench; return true; }
            if (MatchesAnchoredCommand(compact, StopWorkPhrases, null)) { cmd.Kind = VoiceCommandKind.StopWork; return true; }

            // Check SwitchLeader before FollowMouse so "叫小蜜出来陪我" switches to 小蜜 rather than FollowMouse!
            string target;
            if (TryExtractSwitchTarget(trimmed, out target))
            {
                cmd.Kind = VoiceCommandKind.SwitchLeader;
                cmd.TargetName = target;
                return true;
            }

            if (MatchesAnchoredCommand(compact, FollowPhrases, FollowExtraSuffixes)) { cmd.Kind = VoiceCommandKind.FollowMouse; return true; }
            return false;
        }

        static bool ContainsAny(string text, string[] phrases)
        {
            for (int i = 0; i < phrases.Length; i++)
                if (text.IndexOf(phrases[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        static bool EqualsAny(string text, string[] phrases)
        {
            for (int i = 0; i < phrases.Length; i++)
                if (string.Equals(text, phrases[i], StringComparison.Ordinal)) return true;
            return false;
        }

        static bool MatchesAnchoredCommand(string compact, string[] phrases, string[] extraSuffixes)
        {
            if (string.IsNullOrEmpty(compact)) return false;
            string cur = compact;
            for (int pStep = 0; pStep <= 2; pStep++)
            {
                if (MatchesWithOptionalSuffixes(cur, phrases, extraSuffixes)) return true;

                bool strippedPrefix = false;
                for (int i = 0; i < CommandLeadPrefixes.Length; i++)
                {
                    string pre = CommandLeadPrefixes[i];
                    if (cur.Length > pre.Length && cur.StartsWith(pre, StringComparison.Ordinal))
                    {
                        cur = cur.Substring(pre.Length);
                        strippedPrefix = true;
                        break;
                    }
                }
                if (!strippedPrefix) break;
            }
            return false;
        }

        static bool MatchesWithOptionalSuffixes(string text, string[] phrases, string[] extraSuffixes)
        {
            string cur = text;
            for (int sStep = 0; sStep <= 3; sStep++)
            {
                if (EqualsAny(cur, phrases)) return true;

                bool stripped = false;
                for (int i = 0; i < CommandCommonSuffixes.Length; i++)
                {
                    string suf = CommandCommonSuffixes[i];
                    if (cur.Length > suf.Length && cur.EndsWith(suf, StringComparison.Ordinal))
                    {
                        cur = cur.Substring(0, cur.Length - suf.Length);
                        stripped = true;
                        break;
                    }
                }
                if (!stripped && extraSuffixes != null)
                {
                    for (int i = 0; i < extraSuffixes.Length; i++)
                    {
                        string suf = extraSuffixes[i];
                        if (cur.Length > suf.Length && cur.EndsWith(suf, StringComparison.Ordinal))
                        {
                            cur = cur.Substring(0, cur.Length - suf.Length);
                            stripped = true;
                            break;
                        }
                    }
                }
                if (!stripped) break;
            }
            return false;
        }

        static bool TryExtractSwitchTarget(string trimmed, out string target)
        {
            target = "";
            for (int i = 0; i < SwitchRules.Length; i++)
            {
                Match m = SwitchRules[i].Pattern.Match(trimmed);
                if (!m.Success) continue;
                string t = CleanSwitchTarget(m.Groups[1].Value);
                if (IsValidSwitchTarget(t, SwitchRules[i].IsBareSwap))
                {
                    target = t;
                    return true;
                }
            }
            return false;
        }

        static string CleanSwitchTarget(string raw)
        {
            string s = TrimVoicePunctuation(raw);
            if (string.IsNullOrEmpty(s)) return "";

            if (s.Length > 2 && (s.StartsWith("一下", StringComparison.Ordinal) ||
                s.StartsWith("那个", StringComparison.Ordinal) || s.StartsWith("这位", StringComparison.Ordinal)))
                s = TrimVoicePunctuation(s.Substring(2));

            bool changed = true;
            while (changed && s.Length > 0)
            {
                changed = false;
                for (int i = 0; i < SwitchTrailingParticles.Length; i++)
                {
                    string suf = SwitchTrailingParticles[i];
                    if (s.Length > suf.Length && s.EndsWith(suf, StringComparison.Ordinal))
                    {
                        s = TrimVoicePunctuation(s.Substring(0, s.Length - suf.Length));
                        changed = true;
                        break;
                    }
                }
            }
            return s;
        }

        static bool IsValidSwitchTarget(string target, bool isBareSwap)
        {
            if (string.IsNullOrWhiteSpace(target) || target.Length > 14 || SwitchStopTargets.Contains(target))
                return false;

            if (SwitchNonLeaderExact.Contains(target)) return false;
            for (int i = 0; i < SwitchNonLeaderSuffixes.Length; i++)
            {
                if (target.EndsWith(SwitchNonLeaderSuffixes[i], StringComparison.Ordinal))
                    return false;
            }

            if (isBareSwap)
            {
                if (target.IndexOfAny(BareSwapPunctChars) >= 0) return false;
                string afterNum = (target.Length > 1 && (target[0] == '一' || target[0] == '两' || target[0] == '几'))
                    ? target.Substring(1) : null;
                for (int i = 0; i < BareSwapClassifiers.Length; i++)
                {
                    string cls = BareSwapClassifiers[i];
                    if (target.StartsWith(cls, StringComparison.Ordinal) ||
                        (afterNum != null && afterNum.StartsWith(cls, StringComparison.Ordinal)))
                        return false;
                }
                for (int i = 0; i < BareSwapBlockPrefixes.Length; i++)
                    if (target.StartsWith(BareSwapBlockPrefixes[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        static string TrimVoicePunctuation(string s)
        {
            return string.IsNullOrEmpty(s) ? "" : s.Trim(VoiceTrimChars);
        }

        static string StripAllPunctuationAndSpaces(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsWhiteSpace(c) || char.IsPunctuation(c) || c == '～' || c == '~') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        public static string CleanTextForSpeech(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = RxCodeFence.Replace(raw, I18n.T(" 代码已写在框里了。", " The code is in the chat. "));
            s = RxUrl.Replace(s, I18n.T(" 网址 ", " link "));
            s = RxMdTokens.Replace(s, " ");
            s = RxSpaces.Replace(s, " ").Trim();
            return s.Length > 360 ? (s.Substring(0, 360) + I18n.T("，后面的内容你可以直接看文字框。", ". Read the rest in the chat.")) : s;
        }

        void EnsureSynth()
        {
            lock (ttsLock)
            {
                if (synth != null || disposed || headlessMode) return;
                try
                {
                    synth = new SpeechSynthesizer();
                    synth.SetOutputToDefaultAudioDevice();
                    synth.SpeakStarted += delegate { SetSpeaking(true); };
                    synth.SpeakCompleted += delegate { SetSpeaking(false); };
                    ApplySynthSettings(synth, voiceName, speechRate);
                }
                catch { synth = null; }
            }
        }

        void ApplySynthSettings(SpeechSynthesizer s, string targetVoice, int targetRate)
        {
            if (s == null) return;
            try
            {
                s.Rate = (int)MathUtil.Clamp(targetRate, -10, 10);
                s.Volume = speechVolume;
                string v = (targetVoice ?? "").Trim();
                if (!string.IsNullOrEmpty(v))
                {
                    try { s.SelectVoice(v); return; } catch { }
                }
                string defV = (voiceName ?? "").Trim();
                if (!string.IsNullOrEmpty(defV) && !string.Equals(defV, v, StringComparison.OrdinalIgnoreCase))
                {
                    try { s.SelectVoice(defV); return; } catch { }
                }
                foreach (InstalledVoice iv in s.GetInstalledVoices())
                {
                    if (iv.Enabled && iv.VoiceInfo != null && iv.VoiceInfo.Culture != null &&
                        string.Equals(iv.VoiceInfo.Culture.TwoLetterISOLanguageName, I18n.T("zh", "en"), StringComparison.OrdinalIgnoreCase))
                    {
                        s.SelectVoice(iv.VoiceInfo.Name);
                        return;
                    }
                }
            }
            catch { }
        }

        public void Speak(string text) { SpeakWithVoice(text, null, int.MinValue); }

        public void SpeakWithVoice(string text, string overrideVoiceName, int overrideRate)
        {
            if (disposed || Muted || speechVolume <= 0) return;
            string clean = CleanTextForSpeech(text);
            if (string.IsNullOrWhiteSpace(clean)) return;

            string effVoice = string.IsNullOrWhiteSpace(overrideVoiceName) ? voiceName : overrideVoiceName.Trim();
            int effRate = overrideRate < -10 ? speechRate : (int)MathUtil.Clamp(overrideRate, -10, 10);

            StopSpeaking();
            int gen = Interlocked.Increment(ref speakGeneration);

            if (!string.IsNullOrWhiteSpace(cloudTtsUrl) && !string.IsNullOrWhiteSpace(cloudTtsKey))
            {
                ThreadPool.QueueUserWorkItem(delegate { SpeakCloudOrFallback(clean, gen, effVoice, effRate); });
                return;
            }
            SpeakOffline(clean, gen, effVoice, effRate);
        }

        void SpeakOffline(string cleanText, int gen, string targetVoice, int targetRate)
        {
            if (disposed || gen != Thread.VolatileRead(ref speakGeneration)) return;
            EnsureSynth();
            lock (ttsLock)
            {
                if (synth == null || gen != Thread.VolatileRead(ref speakGeneration)) return;
                try
                {
                    ApplySynthSettings(synth, targetVoice, targetRate);
                    synth.SpeakAsyncCancelAll();
                    synth.SpeakAsync(cleanText);
                }
                catch { SetSpeaking(false); }
            }
        }

        void SpeakCloudOrFallback(string cleanText, int gen, string targetVoice, int targetRate)
        {
            try
            {
                string effCloudVoice = cloudTtsVoice;
                if (!string.IsNullOrWhiteSpace(targetVoice) &&
                    !string.Equals(targetVoice, voiceName, StringComparison.OrdinalIgnoreCase) &&
                    !targetVoice.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase))
                    effCloudVoice = targetVoice;

                byte[] body = Encoding.UTF8.GetBytes(JsonValue.Object()
                    .Set("model", cloudTtsModel)
                    .Set("input", cleanText)
                    .Set("voice", effCloudVoice)
                    .Set("response_format", "mp3")
                    .Set("speed", MathUtil.Clamp(1.0 + targetRate * 0.1, 0.5, 2.0))
                    .ToJson());

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(NormalizeAudioUrl(cloudTtsUrl, "/audio/speech"));
                req.Method = "POST";
                req.KeepAlive = true;
                req.ContentType = "application/json; charset=utf-8";
                req.Headers["Authorization"] = "Bearer " + cloudTtsKey;
                req.Timeout = 20000;
                req.ReadWriteTimeout = 20000;
                req.ContentLength = body.Length;
                using (Stream s = req.GetRequestStream()) s.Write(body, 0, body.Length);

                byte[] audioBytes;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    if (rs != null) rs.CopyTo(ms);
                    audioBytes = ms.ToArray();
                }

                if (disposed || gen != Thread.VolatileRead(ref speakGeneration) || audioBytes.Length < 128)
                {
                    if (!disposed && gen == Thread.VolatileRead(ref speakGeneration)) SpeakOffline(cleanText, gen, targetVoice, targetRate);
                    return;
                }

                string tempFile = Path.Combine(Path.GetTempPath(), "capy_tts_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".mp3");
                File.WriteAllBytes(tempFile, audioBytes);
                if (disposed || gen != Thread.VolatileRead(ref speakGeneration))
                {
                    TryDeleteFile(tempFile);
                    return;
                }
                EnqueueMciPlayback(new MciPlayRequest
                {
                    FilePath = tempFile,
                    Generation = gen,
                    Volume = (int)MathUtil.Clamp(speechVolume * 10, 0, 1000),
                    FallbackText = cleanText,
                    FallbackVoice = targetVoice,
                    FallbackRate = targetRate
                });
            }
            catch
            {
                if (!disposed && gen == Thread.VolatileRead(ref speakGeneration)) SpeakOffline(cleanText, gen, targetVoice, targetRate);
            }
        }

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string command, StringBuilder buffer, int bufferSize, IntPtr hwndCallback);

        // Dedicated single-thread MCI player: all open/setaudio/play/status/stop/close commands run on ONE thread,
        // eliminating cross-thread MCIERR_INVALID_DEVICE_NAME failures and overlapping Cloud TTS voices on barge-in.
        void EnqueueMciPlayback(MciPlayRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.FilePath)) return;
            string staleFile = null;
            bool rejected = false;
            lock (mciLock)
            {
                if (mciShutdown || disposed)
                {
                    rejected = true;
                }
                else
                {
                    if (pendingMci != null) staleFile = pendingMci.FilePath;
                    pendingMci = req;
                    mciStopRequested = true; // Interrupt any currently playing clip on the MCI thread immediately
                    if (mciSignal == null) mciSignal = new AutoResetEvent(false);
                    if (mciThread == null)
                    {
                        mciThread = new Thread(MciPlaybackThreadLoop);
                        mciThread.IsBackground = true;
                        mciThread.Name = "CapyVoiceMciPlayer";
                        mciThread.Start();
                    }
                    mciSignal.Set();
                }
            }
            if (rejected) TryDeleteFile(req.FilePath);
            if (!string.IsNullOrEmpty(staleFile)) TryDeleteFile(staleFile);
        }

        void StopMciPlayback()
        {
            string staleFile = null;
            lock (mciLock)
            {
                if (pendingMci != null) { staleFile = pendingMci.FilePath; pendingMci = null; }
                mciStopRequested = true;
                if (mciSignal != null) mciSignal.Set();
            }
            if (!string.IsNullOrEmpty(staleFile)) TryDeleteFile(staleFile);
        }

        void ShutdownMciPlayer()
        {
            string staleFile = null;
            Thread threadToJoin = null;
            lock (mciLock)
            {
                if (pendingMci != null) { staleFile = pendingMci.FilePath; pendingMci = null; }
                mciStopRequested = true;
                mciShutdown = true;
                threadToJoin = mciThread;
                if (mciSignal != null) mciSignal.Set();
            }
            if (!string.IsNullOrEmpty(staleFile)) TryDeleteFile(staleFile);

            bool exited = true;
            if (threadToJoin != null && Thread.CurrentThread != threadToJoin)
            {
                try { exited = threadToJoin.Join(1200); } catch { exited = false; }
            }
            if (exited)
            {
                lock (mciLock)
                {
                    mciThread = null;
                    if (mciSignal != null) { try { mciSignal.Close(); } catch { } mciSignal = null; }
                }
            }
        }

        bool IsMciStopPending(int gen)
        {
            if (disposed || gen != Thread.VolatileRead(ref speakGeneration)) return true;
            lock (mciLock)
            {
                return mciStopRequested || mciShutdown || pendingMci != null;
            }
        }

        void MciPlaybackThreadLoop()
        {
            StringBuilder statusBuf = new StringBuilder(64);
            while (true)
            {
                MciPlayRequest req = null;
                bool shouldExit = false;
                AutoResetEvent sig = null;

                lock (mciLock)
                {
                    sig = mciSignal;
                    if (mciShutdown)
                    {
                        shouldExit = true;
                    }
                    else if (pendingMci != null)
                    {
                        req = pendingMci;
                        pendingMci = null;
                        mciStopRequested = false;
                        if (sig != null) sig.Reset();
                    }
                    else
                    {
                        mciStopRequested = false;
                    }
                }

                if (shouldExit) break;
                if (req == null)
                {
                    if (sig != null) sig.WaitOne();
                    else break;
                    continue;
                }

                if (disposed || req.Generation != Thread.VolatileRead(ref speakGeneration))
                {
                    TryDeleteFile(req.FilePath);
                    continue;
                }

                bool playedOk = PlayAudioFileOnMciThread(req, statusBuf, sig);
                if (!playedOk && !IsMciStopPending(req.Generation) && !string.IsNullOrEmpty(req.FallbackText))
                    SpeakOffline(req.FallbackText, req.Generation, req.FallbackVoice, req.FallbackRate);
            }
        }

        bool PlayAudioFileOnMciThread(MciPlayRequest req, StringBuilder statusBuf, AutoResetEvent sig)
        {
            string alias = "capytts_" + req.Generation;
            bool opened = false;
            bool started = false;
            try
            {
                if (IsMciStopPending(req.Generation)) return true;

                int openErr = mciSendString("open \"" + req.FilePath + "\" type mpegvideo alias " + alias, null, 0, IntPtr.Zero);
                if (openErr != 0)
                    openErr = mciSendString("open \"" + req.FilePath + "\" alias " + alias, null, 0, IntPtr.Zero);
                if (openErr != 0) return false;
                opened = true;

                mciSendString("setaudio " + alias + " volume to " + req.Volume, null, 0, IntPtr.Zero);
                if (IsMciStopPending(req.Generation)) return true;

                int playErr = mciSendString("play " + alias, null, 0, IntPtr.Zero);
                if (playErr != 0) return false;

                started = true;
                SetSpeaking(true);

                while (true)
                {
                    if (IsMciStopPending(req.Generation))
                    {
                        mciSendString("stop " + alias, null, 0, IntPtr.Zero);
                        break;
                    }

                    if (sig != null) sig.WaitOne(40);
                    else Thread.Sleep(40);

                    if (IsMciStopPending(req.Generation))
                    {
                        mciSendString("stop " + alias, null, 0, IntPtr.Zero);
                        break;
                    }

                    statusBuf.Length = 0;
                    int stErr = mciSendString("status " + alias + " mode", statusBuf, statusBuf.Capacity, IntPtr.Zero);
                    if (stErr != 0) break;
                    string modeStr = statusBuf.ToString().Trim();
                    if (!string.Equals(modeStr, "playing", StringComparison.OrdinalIgnoreCase))
                        break;
                }
                return true;
            }
            finally
            {
                if (opened)
                {
                    try { mciSendString("stop " + alias, null, 0, IntPtr.Zero); } catch { }
                    try { mciSendString("close " + alias, null, 0, IntPtr.Zero); } catch { }
                }
                TryDeleteFile(req.FilePath);
                if (started && req.Generation == Thread.VolatileRead(ref speakGeneration))
                    SetSpeaking(false);
            }
        }

        static void TryDeleteFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        public void StopSpeaking()
        {
            Interlocked.Increment(ref speakGeneration);
            lock (ttsLock)
            {
                if (synth != null) { try { synth.SpeakAsyncCancelAll(); } catch { } }
            }
            StopMciPlayback();
            SetSpeaking(false);
        }

        // ── Speech-to-Text (STT) ─────────────────────────────────────────────

        public bool ToggleListening()
        {
            if (listening) { StopListening(); return false; }
            return StartListening();
        }

        public bool StartListening()
        {
            if (disposed || listening || Muted) return false;
            CancelListening();
            StopSpeaking(); // Barge-in
            return (!string.IsNullOrWhiteSpace(cloudAsrUrl) && !string.IsNullOrWhiteSpace(cloudAsrKey))
                ? StartCloudWavListening()
                : StartOfflineListening();
        }

        // “听完”可以提交录音。“取消”、隐藏和退出必须丢弃这一次的声音及迟到的识别结果。
        public void CancelListening()
        {
            Interlocked.Increment(ref listeningGeneration);
            HttpWebRequest pending;
            lock (sttLock) { pending = transcriptionRequest; transcriptionRequest = null; }
            if (pending != null) { try { pending.Abort(); } catch { } }
            FinishListening(false);
        }

        public void StopListening() { FinishListening(true); }

        // 结束外部听写时让系统交付最后一句。取消、隐身和退出仍用 CancelListening 丢弃录音。
        internal void FinishDictation()
        {
            SpeechRecognitionEngine rec = offlineRec;
            if (rec == null) { StopListening(); return; }
            try { rec.RecognizeAsyncStop(); }
            catch (InvalidOperationException) { if (offlineRec == rec) CancelListening(); }
        }

        void FinishListening(bool submit)
        {
            int generation = ListeningGeneration;
            string recordedLanguage;
            WinMmWavRecorder recToStop = null;
            SpeechRecognitionEngine offlineToStop = null;

            lock (sttLock)
            {
                if (!listening) return;
                listening = false;
                recordedLanguage = recordingLanguage;
                recToStop = wavRecorder;
                wavRecorder = null;
                offlineToStop = offlineRec;
                offlineRec = null;
            }

            byte[] capturedWav = null;
            bool wasCloud = (recToStop != null);
            if (recToStop != null)
            {
                try { capturedWav = recToStop.StopAndGetWav(); } catch { }
                try { recToStop.Dispose(); } catch { }
            }
            if (offlineToStop != null)
            {
                try { offlineToStop.RecognizeAsyncCancel(); } catch { }
                try { offlineToStop.Dispose(); } catch { }
            }

            if (ListeningChanged != null) ListeningChanged(false);

            if (submit && !disposed && wasCloud && generation == ListeningGeneration)
            {
                if (capturedWav != null && capturedWav.Length > 1600)
                {
                    if (InterimHeard != null) InterimHeard(I18n.T("正在转成文字...", "Transcribing…"));
                    ThreadPool.QueueUserWorkItem(delegate { TranscribeCloudWav(capturedWav, generation, recordedLanguage); });
                }
                else
                {
                    EmitVoiceError(I18n.T("说话时间太短，请多说半秒再试试。", "That was too short. Speak a little longer."));
                }
            }
        }

        bool StartCloudWavListening()
        {
            lock (sttLock)
            {
                try
                {
                    WinMmWavRecorder rec = new WinMmWavRecorder();
                    rec.MaxDurationReached += delegate
                    {
                        bool shouldAutoStop;
                        lock (sttLock) { shouldAutoStop = !disposed && listening && wavRecorder == rec; }
                        if (shouldAutoStop) StopListening();
                    };
                    if (!rec.Start())
                    {
                        rec.Dispose();
                        EmitVoiceError(I18n.T("没有找到可用的麦克风，请检查电脑录音设备。", "No microphone found. Check your recording devices."));
                        return false;
                    }
                    recordingLanguage = I18n.T("zh", "en");
                    wavRecorder = rec;
                    listening = true;
                }
                catch (Exception ex)
                {
                    if (wavRecorder != null) { wavRecorder.Dispose(); wavRecorder = null; }
                    EmitVoiceError(I18n.T("打开麦克风失败：", "Couldn’t open the microphone. ") + ex.Message);
                    return false;
                }
            }
            if (ListeningChanged != null) ListeningChanged(true);
            if (InterimHeard != null) InterimHeard(I18n.T("正在听你说，说完再点一次语音按钮...", "Listening… Click Voice again when you’re done."));
            return true;
        }

        void TranscribeCloudWav(byte[] wavBytes, int generation, string language)
        {
            if (disposed || generation != ListeningGeneration) return;
            HttpWebRequest req = null;
            try
            {
                string endpoint = NormalizeAudioUrl(cloudAsrUrl, "/audio/transcriptions");
                string boundary = "----CapyVoice" + Guid.NewGuid().ToString("N");

                using (MemoryStream body = new MemoryStream(wavBytes.Length + 512))
                {
                    WriteFormField(body, boundary, "model", cloudAsrModel);
                    WriteFormField(body, boundary, "language", language);
                    WriteFormFile(body, boundary, "file", "voice.wav", "audio/wav", wavBytes);
                    byte[] endBytes = Encoding.ASCII.GetBytes("--" + boundary + "--\r\n");
                    body.Write(endBytes, 0, endBytes.Length);

                    byte[] payload = body.ToArray();
                    req = (HttpWebRequest)WebRequest.Create(endpoint);
                    lock (sttLock)
                    {
                        if (disposed || generation != ListeningGeneration) return;
                        transcriptionRequest = req;
                    }
                    req.Method = "POST";
                    req.KeepAlive = true;
                    req.ContentType = "multipart/form-data; boundary=" + boundary;
                    req.Headers["Authorization"] = "Bearer " + cloudAsrKey;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    req.ContentLength = payload.Length;
                    using (Stream rs = req.GetRequestStream()) rs.Write(payload, 0, payload.Length);

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream respStream = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(respStream, Encoding.UTF8))
                    {
                        JsonValue parsed = JsonValue.Parse(sr.ReadToEnd());
                        string text = (parsed != null ? parsed.GetString("text") : "").Trim();
                        if (disposed || generation != ListeningGeneration) return;
                        if (string.IsNullOrEmpty(text))
                            EmitVoiceError(I18n.T("刚才没有听清说话内容，请靠近麦克风再试一次。", "I couldn’t hear that. Move closer and try again."));
                        else if (FinalHeard != null)
                            FinalHeard(text);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!disposed && generation == ListeningGeneration) EmitVoiceError(I18n.T("语音转文字失败 · ", "Transcription failed · ") + ex.Message);
            }
            finally
            {
                lock (sttLock) { if (transcriptionRequest == req) transcriptionRequest = null; }
            }
        }

        bool StartOfflineListening()
        {
            lock (sttLock)
            {
                try
                {
                    RecognizerInfo chosen = FindRecognizer(I18n.T("zh", "en"));
                    if (chosen == null)
                    {
                        EmitVoiceError(I18n.T("当前电脑未装系统中文语音识别，可在设置 → 语音系统里填写云端语音接口。", "Install English speech recognition in Windows or configure cloud speech in Settings."));
                        return false;
                    }

                    SpeechRecognitionEngine rec = new SpeechRecognitionEngine(chosen);
                    rec.LoadGrammar(new DictationGrammar());
                    rec.SetInputToDefaultAudioDevice();
                    rec.InitialSilenceTimeout = TimeSpan.FromSeconds(7);
                    rec.EndSilenceTimeout = TimeSpan.FromSeconds(1.2);
                    rec.BabbleTimeout = TimeSpan.FromSeconds(18);

                    int generation = ListeningGeneration;
                    rec.SpeechHypothesized += delegate(object s, SpeechHypothesizedEventArgs e)
                    {
                        if (generation == ListeningGeneration && offlineRec == rec && e.Result != null &&
                            !string.IsNullOrWhiteSpace(e.Result.Text) && InterimHeard != null)
                            InterimHeard(e.Result.Text);
                    };
                    rec.SpeechRecognized += delegate(object s, SpeechRecognizedEventArgs e)
                    {
                        if (generation != ListeningGeneration || offlineRec != rec) return;
                        string heard = (e.Result != null ? e.Result.Text : "").Trim();
                        CleanupOfflineRecognizer(rec);
                        if (generation == ListeningGeneration && !disposed && !string.IsNullOrEmpty(heard) && FinalHeard != null)
                            FinalHeard(heard);
                    };
                    rec.RecognizeCompleted += delegate(object s, RecognizeCompletedEventArgs e)
                    {
                        if (generation != ListeningGeneration || offlineRec != rec) return;
                        bool wasStillListening = listening;
                        CleanupOfflineRecognizer(rec);
                        if (wasStillListening && !e.Cancelled && e.Error == null && e.Result != null &&
                            !string.IsNullOrWhiteSpace(e.Result.Text) && generation == ListeningGeneration)
                        {
                            if (FinalHeard != null) FinalHeard(e.Result.Text.Trim());
                        }
                        else if (wasStillListening && !e.Cancelled && e.Error == null)
                            EmitVoiceError(I18n.T("刚才没有听到清晰说话，再试一次吧。", "I couldn’t hear that clearly. Please try again."));
                        else if (e.Error != null && !e.Cancelled)
                            EmitVoiceError(I18n.T("语音听写遇到问题：", "Dictation error — ") + e.Error.Message);
                    };

                    offlineRec = rec;
                    listening = true;
                    rec.RecognizeAsync(RecognizeMode.Single);
                }
                catch (InvalidOperationException)
                {
                    CleanupOfflineRecognizer();
                    EmitVoiceError(I18n.T("没有检测到可用的麦克风设备，请插好麦克风或在系统设置里允许录音。", "Check your microphone and Windows microphone permissions."));
                    return false;
                }
                catch (Exception ex)
                {
                    CleanupOfflineRecognizer();
                    EmitVoiceError(I18n.T("启动语音听写失败：", "Couldn’t start dictation. ") + ex.Message);
                    return false;
                }
            }

            if (ListeningChanged != null) ListeningChanged(true);
            if (InterimHeard != null) InterimHeard(I18n.T("正在听你说（系统离线中文识别）...", "Listening… (offline English)"));
            return true;
        }

        void CleanupOfflineRecognizer(SpeechRecognitionEngine expected = null)
        {
            bool changed = false;
            SpeechRecognitionEngine old;
            lock (sttLock)
            {
                if (expected != null && offlineRec != expected) return;
                if (listening) { listening = false; changed = true; }
                old = offlineRec;
                offlineRec = null;
            }
            if (old != null) { try { old.Dispose(); } catch { } }
            if (changed && ListeningChanged != null) ListeningChanged(false);
        }

        void SetSpeaking(bool val)
        {
            if (speaking == val) return;
            speaking = val;
            if (SpeakingChanged != null) SpeakingChanged(val);
        }

        void EmitVoiceError(string msg)
        {
            if (VoiceError != null) VoiceError(msg);
        }

        public static string NormalizeAudioUrl(string baseUrl, string suffix)
        {
            string u = (baseUrl ?? "").Trim().TrimEnd('/');
            if (string.IsNullOrEmpty(u)) u = "https://api.siliconflow.cn/v1";
            return u.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? u : (u + suffix);
        }

        static void WriteFormField(Stream s, string boundary, string name, string value)
        {
            byte[] b = Encoding.UTF8.GetBytes("--" + boundary + "\r\nContent-Disposition: form-data; name=\"" + name + "\"\r\n\r\n" + value + "\r\n");
            s.Write(b, 0, b.Length);
        }

        static void WriteFormFile(Stream s, string boundary, string fieldName, string fileName, string contentType, byte[] data)
        {
            byte[] hb = Encoding.UTF8.GetBytes("--" + boundary + "\r\nContent-Disposition: form-data; name=\"" + fieldName + "\"; filename=\"" + fileName + "\"\r\nContent-Type: " + contentType + "\r\n\r\n");
            s.Write(hb, 0, hb.Length);
            s.Write(data, 0, data.Length);
            s.Write(CrLfBytes, 0, CrLfBytes.Length);
        }

        static readonly byte[] CrLfBytes = { (byte)'\r', (byte)'\n' };

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CancelListening();
            StopSpeaking();
            ShutdownMciPlayer();
            lock (ttsLock)
            {
                if (synth != null) { try { synth.Dispose(); } catch { } synth = null; }
            }
        }
    }

    // Pure winmm.dll 16kHz 16-bit mono WAV microphone recorder (zero dependencies!)
    // Uses CALLBACK_EVENT + dedicated background reader thread so waveInAddBuffer NEVER runs inside WinMM's callback lock.
    internal sealed class WinMmWavRecorder : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX
        {
            public ushort wFormatTag, nChannels;
            public uint nSamplesPerSec, nAvgBytesPerSec;
            public ushort nBlockAlign, wBitsPerSample, cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR
        {
            public IntPtr lpData;
            public uint dwBufferLength, dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags, dwLoops;
            public IntPtr lpNext, reserved;
        }

        [DllImport("winmm.dll")] static extern uint waveInOpen(out IntPtr hwi, uint deviceId, ref WAVEFORMATEX fmt, IntPtr callbackEventHandle, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] static extern uint waveInPrepareHeader(IntPtr hwi, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveInUnprepareHeader(IntPtr hwi, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveInAddBuffer(IntPtr hwi, IntPtr hdr, uint size);
        [DllImport("winmm.dll")] static extern uint waveInStart(IntPtr hwi);
        [DllImport("winmm.dll")] static extern uint waveInStop(IntPtr hwi);
        [DllImport("winmm.dll")] static extern uint waveInReset(IntPtr hwi);
        [DllImport("winmm.dll")] static extern uint waveInClose(IntPtr hwi);

        const uint CALLBACK_EVENT = 0x00050000;
        const uint WHDR_DONE = 0x00000001;
        const int SampleRate = 16000;
        const int BufferBytes = 3200; // 100 ms chunks
        const int BufferCount = 4;
        const int MaxPcmBytes = SampleRate * 2 * 45; // 45s safety cap
        static readonly uint WaveHdrSize = (uint)Marshal.SizeOf(typeof(WAVEHDR));

        public event Action MaxDurationReached;

        readonly object hwLock = new object();
        readonly object pcmLock = new object();
        readonly MemoryStream pcm = new MemoryStream();
        readonly byte[] copyBuf = new byte[BufferBytes];
        readonly IntPtr[] hdrPtrs = new IntPtr[BufferCount];
        readonly IntPtr[] dataPtrs = new IntPtr[BufferCount];
        readonly bool[] bufQueued = new bool[BufferCount];
        readonly int maxPcmBytes;

        AutoResetEvent waveEvent;
        Thread readerThread;
        IntPtr hWaveIn = IntPtr.Zero;
        volatile bool recording;
        volatile bool stopSignal;
        volatile bool capNotified;
        bool hwStopped;
        bool disposed;

        public WinMmWavRecorder() : this(MaxPcmBytes) { }

        internal WinMmWavRecorder(int customMaxPcmBytes)
        {
            maxPcmBytes = customMaxPcmBytes > 0 ? customMaxPcmBytes : MaxPcmBytes;
        }

        public bool Start()
        {
            if (disposed) return false;

            WAVEFORMATEX fmt = new WAVEFORMATEX
            {
                wFormatTag = 1,
                nChannels = 1,
                nSamplesPerSec = SampleRate,
                wBitsPerSample = 16,
                nBlockAlign = 2,
                nAvgBytesPerSec = SampleRate * 2,
                cbSize = 0
            };

            waveEvent = new AutoResetEvent(false);
            IntPtr hEvt = waveEvent.SafeWaitHandle.DangerousGetHandle();
            if (waveInOpen(out hWaveIn, 0xFFFFFFFFu, ref fmt, hEvt, IntPtr.Zero, CALLBACK_EVENT) != 0)
            {
                hWaveIn = IntPtr.Zero;
                waveEvent.Close();
                waveEvent = null;
                return false;
            }

            recording = true;
            stopSignal = false;
            capNotified = false;
            hwStopped = false;

            for (int i = 0; i < BufferCount; i++)
            {
                dataPtrs[i] = Marshal.AllocHGlobal(BufferBytes);
                WAVEHDR hdr = new WAVEHDR { lpData = dataPtrs[i], dwBufferLength = BufferBytes };
                hdrPtrs[i] = Marshal.AllocHGlobal((int)WaveHdrSize);
                Marshal.StructureToPtr(hdr, hdrPtrs[i], false);
                if (waveInPrepareHeader(hWaveIn, hdrPtrs[i], WaveHdrSize) != 0 ||
                    waveInAddBuffer(hWaveIn, hdrPtrs[i], WaveHdrSize) != 0)
                {
                    Dispose();
                    return false;
                }
                bufQueued[i] = true;
            }

            readerThread = new Thread(ReaderLoop);
            readerThread.IsBackground = true;
            readerThread.Name = "CapyWavRecorder";
            readerThread.Start();

            if (waveInStart(hWaveIn) != 0)
            {
                Dispose();
                return false;
            }
            return true;
        }

        void ReaderLoop()
        {
            AutoResetEvent evt = waveEvent;
            int nextIdx = 0;
            while (true)
            {
                bool stoppingNow = stopSignal;
                bool drainedAny = DrainCompletedBuffers(ref nextIdx);

                if (stoppingNow)
                {
                    while (DrainCompletedBuffers(ref nextIdx)) { }
                    break;
                }

                if (capNotified)
                {
                    try { if (evt != null) evt.WaitOne(50); else Thread.Sleep(50); }
                    catch (ObjectDisposedException) { break; }
                    continue;
                }

                if (!drainedAny)
                {
                    try { if (evt != null) evt.WaitOne(100); else break; }
                    catch (ObjectDisposedException) { break; }
                }
            }
        }

        bool DrainCompletedBuffers(ref int nextIdx)
        {
            bool drainedAny = false;
            for (int n = 0; n < BufferCount; n++)
            {
                int idx = nextIdx;
                if (!bufQueued[idx]) break;
                IntPtr hdrPtr = hdrPtrs[idx];
                if (hdrPtr == IntPtr.Zero) break;

                WAVEHDR hdr = (WAVEHDR)Marshal.PtrToStructure(hdrPtr, typeof(WAVEHDR));
                if ((hdr.dwFlags & WHDR_DONE) == 0) break;

                bufQueued[idx] = false;
                drainedAny = true;
                nextIdx = (idx + 1) % BufferCount;

                int len = (int)hdr.dwBytesRecorded;
                bool hitCapNow = false;
                if (len > 0 && hdr.lpData != IntPtr.Zero)
                {
                    lock (pcmLock)
                    {
                        if (!disposed)
                        {
                            long remaining = maxPcmBytes - pcm.Length;
                            if (remaining > 0)
                            {
                                int copyLen = (int)Math.Min(Math.Min(len, copyBuf.Length), remaining);
                                if (copyLen > 0)
                                {
                                    Marshal.Copy(hdr.lpData, copyBuf, 0, copyLen);
                                    pcm.Write(copyBuf, 0, copyLen);
                                }
                            }
                            if (pcm.Length >= maxPcmBytes && !capNotified)
                            {
                                capNotified = true;
                                hitCapNow = true;
                            }
                        }
                    }
                }

                if (hitCapNow)
                {
                    recording = false;
                    Action cb = MaxDurationReached;
                    if (cb != null)
                        ThreadPool.QueueUserWorkItem(delegate { try { cb(); } catch { } });
                }

                bool requeued = false;
                lock (hwLock)
                {
                    if (recording && !stopSignal && !capNotified && hWaveIn != IntPtr.Zero)
                    {
                        hdr.dwBytesRecorded = 0;
                        hdr.dwFlags &= ~WHDR_DONE;
                        Marshal.StructureToPtr(hdr, hdrPtr, false);
                        if (waveInAddBuffer(hWaveIn, hdrPtr, WaveHdrSize) == 0)
                            requeued = true;
                    }
                }
                if (requeued) bufQueued[idx] = true;
            }
            return drainedAny;
        }

        void StopHardwareAndJoinReader()
        {
            Thread toJoin;
            lock (hwLock)
            {
                recording = false;
                stopSignal = true;
                if (!hwStopped && hWaveIn != IntPtr.Zero)
                {
                    hwStopped = true;
                    try { waveInStop(hWaveIn); } catch { }
                    try { waveInReset(hWaveIn); } catch { }
                }
                toJoin = readerThread;
                if (waveEvent != null) { try { waveEvent.Set(); } catch { } }
            }

            if (toJoin != null && Thread.CurrentThread != toJoin)
            {
                try { toJoin.Join(1500); } catch { }
                lock (hwLock) { if (readerThread == toJoin) readerThread = null; }
            }
        }

        public byte[] StopAndGetWav()
        {
            StopHardwareAndJoinReader();
            byte[] rawPcm;
            lock (pcmLock) { rawPcm = disposed ? null : pcm.ToArray(); }
            return BuildWavBytes(rawPcm, SampleRate, 1, 16);
        }

        public static byte[] BuildWavBytes(byte[] pcmData, int sampleRate, short channels, short bitsPerSample)
        {
            int dataLen = pcmData != null ? pcmData.Length : 0;
            short blockAlign = (short)(channels * (bitsPerSample / 8));
            using (MemoryStream ms = new MemoryStream(44 + dataLen))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((byte)'R'); bw.Write((byte)'I'); bw.Write((byte)'F'); bw.Write((byte)'F');
                bw.Write(36 + dataLen);
                bw.Write((byte)'W'); bw.Write((byte)'A'); bw.Write((byte)'V'); bw.Write((byte)'E');
                bw.Write((byte)'f'); bw.Write((byte)'m'); bw.Write((byte)'t'); bw.Write((byte)' ');
                bw.Write(16);
                bw.Write((short)1);
                bw.Write(channels);
                bw.Write(sampleRate);
                bw.Write(sampleRate * blockAlign);
                bw.Write(blockAlign);
                bw.Write(bitsPerSample);
                bw.Write((byte)'d'); bw.Write((byte)'a'); bw.Write((byte)'t'); bw.Write((byte)'a');
                bw.Write(dataLen);
                if (dataLen > 0) bw.Write(pcmData);
                return ms.ToArray();
            }
        }

        public void Dispose()
        {
            StopHardwareAndJoinReader();

            lock (hwLock)
            {
                if (hWaveIn != IntPtr.Zero)
                {
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (hdrPtrs[i] != IntPtr.Zero)
                        {
                            try { waveInUnprepareHeader(hWaveIn, hdrPtrs[i], WaveHdrSize); } catch { }
                            Marshal.FreeHGlobal(hdrPtrs[i]);
                            hdrPtrs[i] = IntPtr.Zero;
                        }
                        if (dataPtrs[i] != IntPtr.Zero)
                        {
                            Marshal.FreeHGlobal(dataPtrs[i]);
                            dataPtrs[i] = IntPtr.Zero;
                        }
                        bufQueued[i] = false;
                    }
                    try { waveInClose(hWaveIn); } catch { }
                    hWaveIn = IntPtr.Zero;
                }
                else
                {
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (hdrPtrs[i] != IntPtr.Zero) { Marshal.FreeHGlobal(hdrPtrs[i]); hdrPtrs[i] = IntPtr.Zero; }
                        if (dataPtrs[i] != IntPtr.Zero) { Marshal.FreeHGlobal(dataPtrs[i]); dataPtrs[i] = IntPtr.Zero; }
                        bufQueued[i] = false;
                    }
                }

                // Close event handle strictly AFTER waveInClose so WinMM never signals a closed handle.
                if (waveEvent != null) { try { waveEvent.Close(); } catch { } waveEvent = null; }
            }

            lock (pcmLock)
            {
                if (!disposed)
                {
                    disposed = true;
                    pcm.Dispose();
                }
            }
        }
    }
}
