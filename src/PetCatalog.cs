using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CapyCursor
{
    internal enum PetSpecies
    {
        Capybara = 0,
        Cat = 1,
        Bunny = 2,
        Panda = 3,
        RedPanda = 4,
        Corgi = 5,
        Shiba = 6,
        Penguin = 7,
        Fox = 8,
        Bear = 9,
        Bee = 10
    }

    internal enum PatternKind
    {
        Solid = 0,
        PuddingCap = 1,
        Panda = 2,
        Tabby = 3,
        Calico = 4,
        ShibaMask = 5,
        BeeStripe = 6
    }

    internal enum TopperKind
    {
        None = 0,
        Tangerine = 1,
        OnsenTowel = 2,
        RubberDuck = 3,
        Strawberry = 4,
        MatchaDango = 5,
        PuddingCherry = 6,
        GoldTangerine = 7,
        SakuraFlower = 8,
        Crown = 9,
        Halo = 10,
        Bow = 11,
        LeafSprout = 12,
        Star = 13,
        BeeAntenna = 14
    }

    // Unified blueprint for built-in 10-species presets, AI-generated 3D pets, AND AI-painted 2.5D sprite pets!
    internal sealed class PetSpec
    {
        public string Id;
        public bool IsBuiltIn;
        public bool IsSpritePet;
        public string SpritePath;          // Local PNG path when IsSpritePet == true
        public string CustomPersonaPrompt; // Optional AI-generated personality prompt

        public string NameZh;
        public string NameEn;
        public string SubtitleZh;
        public string SubtitleEn;

        public PetSpecies Species;
        public PatternKind Pattern;
        public TopperKind Topper;

        public int BodyBase;
        public int BodyBelly;
        public int BodyHighlight;
        public int BodyShadow;
        public int SnoutPad;
        public int EarInner;
        public int PawColor;
        public int PadColor;
        public int Outline;
        public int EyeColor;
        public int CheekBlush;
        public int AccentColor;

        public const int MaxNameLength = 40;
        public const int MaxSubtitleLength = 64;

        public string GetName(int lang) { return lang == 1 && !string.IsNullOrEmpty(NameEn) ? NameEn : NameZh; }
        public string GetSubtitle(int lang) { return lang == 1 && !string.IsNullOrEmpty(SubtitleEn) ? SubtitleEn : SubtitleZh; }

        public static string SanitizeSingleLine(string raw, int maxLen, string fallback)
        {
            if (string.IsNullOrEmpty(raw)) return fallback ?? "";
            StringBuilder sb = new StringBuilder(maxLen > 0 ? Math.Min(raw.Length, maxLen) : raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '\r' || c == '\n' || c == '\u2028' || c == '\u2029' || char.IsControl(c))
                    continue;
                sb.Append(c);
            }
            string clean = sb.ToString().Trim();
            if (clean.Length == 0) return fallback ?? "";
            if (maxLen > 0 && clean.Length > maxLen)
            {
                int cut = maxLen;
                if (cut > 0 && char.IsHighSurrogate(clean[cut - 1])) cut--;
                clean = clean.Substring(0, cut).TrimEnd();
            }
            return clean.Length == 0 ? (fallback ?? "") : clean;
        }

        public static PetSpec MakeBuiltIn(
            string id, string nameZh, string nameEn, string subZh, string subEn,
            PetSpecies species, PatternKind pattern, TopperKind topper,
            int bodyBase, int bodyBelly, int bodyHi, int bodyLo, int snoutPad, int earInner,
            int pawColor, int padColor, int outline, int eyeColor, int cheekBlush, int accentColor)
        {
            PetSpec s = new PetSpec();
            s.Id = id;
            s.IsBuiltIn = true;
            s.NameZh = nameZh;
            s.NameEn = nameEn;
            s.SubtitleZh = subZh;
            s.SubtitleEn = subEn;
            s.Species = species;
            s.Pattern = pattern;
            s.Topper = topper;
            s.BodyBase = bodyBase;
            s.BodyBelly = bodyBelly;
            s.BodyHighlight = bodyHi;
            s.BodyShadow = bodyLo;
            s.SnoutPad = snoutPad;
            s.EarInner = earInner;
            s.PawColor = pawColor;
            s.PadColor = padColor;
            s.Outline = outline;
            s.EyeColor = eyeColor;
            s.CheekBlush = cheekBlush;
            s.AccentColor = accentColor;
            return s;
        }

        // Derive highlight/shadow/outline gracefully from a compact AI-generated hex palette!
        public static PetSpec FromAiRecipe(
            string name, string subtitle, string speciesStr, string patternStr, string topperStr,
            int bodyHex, int bellyHex, int accentHex, int blushHex, string persona)
        {
            PetSpec s = new PetSpec();
            s.Id = "ai3d_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            s.IsBuiltIn = false;
            s.IsSpritePet = false;
            s.NameZh = SanitizeSingleLine(name, MaxNameLength, I18n.T("AI 定制萌宠", "Custom AI pet"));
            s.NameEn = s.NameZh;
            s.SubtitleZh = SanitizeSingleLine(subtitle, MaxSubtitleLength, I18n.T("AI 对话捏造 · 3D 活体", "Custom 3D companion"));
            s.SubtitleEn = s.SubtitleZh;
            s.CustomPersonaPrompt = persona ?? "";
            s.Species = ParseSpecies(speciesStr);
            s.Pattern = ParsePattern(patternStr);
            s.Topper = ParseTopper(topperStr);

            s.BodyBase = bodyHex & 0xFFFFFF;
            s.BodyBelly = bellyHex & 0xFFFFFF;
            s.AccentColor = accentHex & 0xFFFFFF;
            s.CheekBlush = blushHex & 0xFFFFFF;

            s.BodyHighlight = BlendHex(s.BodyBase, 0xFFFFFF, 0.28);
            s.BodyShadow = BlendHex(s.BodyBase, 0x3A2418, 0.20);
            s.SnoutPad = BlendHex(s.BodyBase, s.BodyBelly, 0.45);
            s.EarInner = BlendHex(s.CheekBlush, 0xFFFFFF, 0.28);
            s.PawColor = BlendHex(s.BodyBase, s.AccentColor, 0.48);
            s.PadColor = 0xFFA6B2;
            s.Outline = BlendHex(s.BodyBase, 0x241612, 0.68);
            s.EyeColor = 0x331E16;
            return s;
        }

        public static PetSpec FromSpriteImage(string name, string subtitle, string pngFilePath, string persona)
        {
            PetSpec s = new PetSpec();
            s.Id = "aisp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            s.IsBuiltIn = false;
            s.IsSpritePet = true;
            s.SpritePath = pngFilePath;
            s.NameZh = SanitizeSingleLine(name, MaxNameLength, I18n.T("AI 画图萌宠", "Illustrated pet"));
            s.NameEn = s.NameZh;
            s.SubtitleZh = SanitizeSingleLine(subtitle, MaxSubtitleLength, I18n.T("AI 生成画风 · 自动抠图", "Generated illustration"));
            s.SubtitleEn = s.SubtitleZh;
            s.CustomPersonaPrompt = persona ?? "";
            s.BodyBase = 0xEAB884;
            s.BodyBelly = 0xFFF3DC;
            s.Outline = 0x5A3927;
            s.AccentColor = 0xFA8B28;
            return s;
        }

        static int BlendHex(int c0, int c1, double t)
        {
            int r0 = (c0 >> 16) & 255, g0 = (c0 >> 8) & 255, b0 = c0 & 255;
            int r1 = (c1 >> 16) & 255, g1 = (c1 >> 8) & 255, b1 = c1 & 255;
            int r = (int)(r0 + (r1 - r0) * t);
            int g = (int)(g0 + (g1 - g0) * t);
            int b = (int)(b0 + (b1 - b0) * t);
            return (r << 16) | (g << 8) | b;
        }

        public static PetSpecies ParseSpecies(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            if (s.Contains("cat") || s.Contains("猫") && !s.Contains("熊")) return PetSpecies.Cat;
            if (s.Contains("bunny") || s.Contains("rabbit") || s.Contains("兔")) return PetSpecies.Bunny;
            if (s.Contains("redpanda") || s.Contains("red_panda") || s.Contains("小熊猫") || s.Contains("红熊猫")) return PetSpecies.RedPanda;
            if (s.Contains("panda") || s.Contains("熊猫")) return PetSpecies.Panda;
            if (s.Contains("corgi") || s.Contains("柯基")) return PetSpecies.Corgi;
            if (s.Contains("shiba") || s.Contains("dog") || s.Contains("柴") || s.Contains("狗")) return PetSpecies.Shiba;
            if (s.Contains("penguin") || s.Contains("chick") || s.Contains("企鹅") || s.Contains("鸡") || s.Contains("鸭")) return PetSpecies.Penguin;
            if (s.Contains("fox") || s.Contains("狐")) return PetSpecies.Fox;
            if (s.Contains("bear") || s.Contains("熊")) return PetSpecies.Bear;
            if (s.Contains("bee") || s.Contains("蜜蜂") || s.Contains("小蜜") || s.Contains("蜂")) return PetSpecies.Bee;
            return PetSpecies.Capybara;
        }

        public static PatternKind ParsePattern(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            if (s.Contains("bee") || s.Contains("蜜蜂")) return PatternKind.BeeStripe;
            if (s.Contains("pudding") || s.Contains("cap") || s.Contains("布丁")) return PatternKind.PuddingCap;
            if (s.Contains("panda") || s.Contains("熊猫")) return PatternKind.Panda;
            if (s.Contains("tabby") || s.Contains("stripe") || s.Contains("虎斑") || s.Contains("条纹")) return PatternKind.Tabby;
            if (s.Contains("calico") || s.Contains("spot") || s.Contains("三花") || s.Contains("斑") || s.Contains("奶牛")) return PatternKind.Calico;
            if (s.Contains("shiba") || s.Contains("mask") || s.Contains("柴") || s.Contains("白脸")) return PatternKind.ShibaMask;
            return PatternKind.Solid;
        }

        public static TopperKind ParseTopper(string raw)
        {
            string s = (raw ?? "").Trim().ToLowerInvariant();
            if (s.Contains("none") || s == "无") return TopperKind.None;
            if (s.Contains("antenna") || s.Contains("bee") || s.Contains("触角") || s.Contains("小蜜")) return TopperKind.BeeAntenna;
            if (s.Contains("towel") || s.Contains("onsen") || s.Contains("毛巾") || s.Contains("温泉")) return TopperKind.OnsenTowel;
            if (s.Contains("duck") || s.Contains("鸭")) return TopperKind.RubberDuck;
            if (s.Contains("straw") || s.Contains("berry") || s.Contains("草莓")) return TopperKind.Strawberry;
            if (s.Contains("dango") || s.Contains("团子") || s.Contains("抹茶")) return TopperKind.MatchaDango;
            if (s.Contains("cherry") || s.Contains("樱桃")) return TopperKind.PuddingCherry;
            if (s.Contains("gold") || s.Contains("金")) return TopperKind.GoldTangerine;
            if (s.Contains("sakura") || s.Contains("flower") || s.Contains("樱花") || s.Contains("花")) return TopperKind.SakuraFlower;
            if (s.Contains("crown") || s.Contains("皇冠") || s.Contains("王冠")) return TopperKind.Crown;
            if (s.Contains("halo") || s.Contains("光环") || s.Contains("天使")) return TopperKind.Halo;
            if (s.Contains("bow") || s.Contains("蝴蝶结")) return TopperKind.Bow;
            if (s.Contains("leaf") || s.Contains("sprout") || s.Contains("发芽") || s.Contains("嫩芽") || s.Contains("竹")) return TopperKind.LeafSprout;
            if (s.Contains("star") || s.Contains("星")) return TopperKind.Star;
            return TopperKind.Tangerine;
        }

        public static int ParseHexColor(string raw, int fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string s = raw.Trim().TrimStart('#');
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            int val;
            if (s.Length == 6 && int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out val))
                return val & 0xFFFFFF;
            return fallback;
        }

        // 12 Adorable Hand-Drawn Chibi Built-In Presets covering ALL 10 Animal Species!
        public static readonly PetSpec[] BuiltIn = new PetSpec[]
        {
            MakeBuiltIn("capy_classic", "经典橘子豚", "Classic Capy", "暖茶大橘子", "Tangerine",
                PetSpecies.Capybara, PatternKind.Solid, TopperKind.Tangerine,
                0xEAB884, 0xFFF3DC, 0xF7D2A6, 0xD29863, 0xD8A26D, 0xC4825A,
                0x9E6743, 0xFFA6AC, 0x5A3927, 0x3A2318, 0xFF8C86, 0xFA8B28),

            MakeBuiltIn("capy_onsen", "温泉泡汤豚", "Onsen Capy", "毛巾小柚子", "Towel & Yuzu",
                PetSpecies.Capybara, PatternKind.Solid, TopperKind.OnsenTowel,
                0xF0C28B, 0xFFF6E2, 0xFBD9AF, 0xD8A26B, 0xDFAC75, 0xCE8D63,
                0xA6704B, 0xFFAAB0, 0x5D3D2A, 0x3A2418, 0xFF8886, 0xFBD148),

            MakeBuiltIn("capy_pudding", "焦糖布丁豚", "Flan Capy", "焦糖小樱桃", "Caramel Flan",
                PetSpecies.Capybara, PatternKind.PuddingCap, TopperKind.PuddingCherry,
                0xFCE38D, 0xFFF7D1, 0xFFF0B4, 0xE2BF64, 0xEECD74, 0xCA8650,
                0x9A5E32, 0xFFA4A2, 0x5E381E, 0x3D2212, 0xFF9284, 0xEA3B4E),

            MakeBuiltIn("cat_orange", "团子大橘猫", "Chubby Cat", "虎斑蝴蝶结", "Tabby & Bow",
                PetSpecies.Cat, PatternKind.Tabby, TopperKind.Bow,
                0xF9B668, 0xFFF7E8, 0xFFD299, 0xDF9142, 0xFFF5E6, 0xFFB8C0,
                0xFFF5E6, 0xFF9EAC, 0x6A3D22, 0x3A2215, 0xFF9298, 0xDF7A32),

            MakeBuiltIn("bunny_sakura", "草莓垂耳兔", "Lop Bunny", "摇耳小樱花", "Floppy Ears",
                PetSpecies.Bunny, PatternKind.Solid, TopperKind.SakuraFlower,
                0xFFF6F2, 0xFFFFFF, 0xFFFFFF, 0xEED9D6, 0xFFFBF9, 0xFFB8C6,
                0xF5E2DE, 0xFFA8BC, 0x7A5458, 0x3D232A, 0xFF96AE, 0xF7799B),

            MakeBuiltIn("panda_zen", "国宝小胖达", "Zen Panda", "黑眼圈嫩芽", "Bamboo Sprout",
                PetSpecies.Panda, PatternKind.Panda, TopperKind.LeafSprout,
                0xFFFDF9, 0xFFFFFF, 0xFFFFFF, 0xE3E1DC, 0xFFFFFF, 0x45454E,
                0x36363F, 0xFFA8B4, 0x2C2C34, 0x1E1E24, 0xFF98A6, 0x36363F),

            MakeBuiltIn("redpanda_fluff", "栗子小熊猫", "Red Panda", "蓬松环纹尾", "Ringed Tail",
                PetSpecies.RedPanda, PatternKind.ShibaMask, TopperKind.Strawberry,
                0xDE7442, 0xFFF4E4, 0xF59668, 0xB55028, 0xFFF6EA, 0xFFF4E4,
                0x4A3129, 0xFFA6B0, 0x4D271B, 0x2B1610, 0xFF8C86, 0xB84A24),

            MakeBuiltIn("corgi_peach", "蜜桃小柯基", "Peach Corgi", "大尖耳皇冠", "Big Ears",
                PetSpecies.Corgi, PatternKind.ShibaMask, TopperKind.Crown,
                0xF2B164, 0xFFFDF8, 0xFFD094, 0xD38B40, 0xFFFDF8, 0xFFBFBA,
                0xFFFDF8, 0xFFA6B0, 0x643B20, 0x382014, 0xFF948E, 0xDF8E3C),

            MakeBuiltIn("shiba_lucky", "招财小豆柴", "Lucky Shiba", "白眉卷卷尾", "Curly Tail",
                PetSpecies.Shiba, PatternKind.ShibaMask, TopperKind.GoldTangerine,
                0xEFA962, 0xFFF9EE, 0xFFC78A, 0xCE843E, 0xFFF9EE, 0xF5B5A8,
                0xFFF8EC, 0xFFA4AC, 0x5E381E, 0x362014, 0xFF908A, 0xD6883B),

            MakeBuiltIn("penguin_puff", "圆团小企鹅", "Baby Penguin", "肉翅小星星", "Star & Flippers",
                PetSpecies.Penguin, PatternKind.Panda, TopperKind.Star,
                0x6D829E, 0xFFFDF9, 0x8FA4C0, 0x50637D, 0xFFFDF9, 0x50637D,
                0xF8A638, 0xFFBE58, 0x35445A, 0x1E2634, 0xFF96A4, 0xF8A638),

            MakeBuiltIn("fox_cream", "奶油小雪狐", "Cream Fox", "大白尾光环", "Fluffy Tail",
                PetSpecies.Fox, PatternKind.ShibaMask, TopperKind.Halo,
                0xF9D3A2, 0xFFFFFF, 0xFFE9C8, 0xDBA972, 0xFFFFFF, 0xFFB8C2,
                0xB2754E, 0xFFA6B2, 0x68422C, 0x382218, 0xFF929C, 0xE28E4C),

            MakeBuiltIn("bear_honey", "蜂蜜小胖熊", "Honey Bear", "圆耳小黄鸭", "Rubber Duck",
                PetSpecies.Bear, PatternKind.Solid, TopperKind.RubberDuck,
                0xC99364, 0xF8E4C8, 0xE2B284, 0xA67045, 0xFBF0DC, 0xE5B28C,
                0x8D5A36, 0xFFA8B0, 0x52321E, 0x321D12, 0xFF908A, 0xA86E42),

            MakeBuiltIn("bee_hivenex", "蜂巢小蜜", "HiveNex Bee", "软胶触角小蜜蜂", "Honey Bee",
                PetSpecies.Bee, PatternKind.BeeStripe, TopperKind.BeeAntenna,
                0xF6C244, 0xFFF5D2, 0xFFE388, 0xD6941E, 0xFFE8A4, 0xFFFDF5,
                0x523522, 0xFFA6AC, 0x4A2E1A, 0x2B1A10, 0xFF8B84, 0xE99D28)
        };
    }

    // Manages all built-in + custom AI-generated 3D & 2.5D pets in %LOCALAPPDATA%\CapyCursor\pets\
    internal sealed class PetLibrary
    {
        readonly List<PetSpec> all = new List<PetSpec>();

        public IList<PetSpec> All { get { return all; } }
        public event Action Changed;

        public static string CustomDir
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "pets");
            }
        }

        public PetLibrary()
        {
            Reload();
        }

        public void Reload()
        {
            all.Clear();
            all.AddRange(PetSpec.BuiltIn);
            try
            {
                if (!Directory.Exists(CustomDir)) return;
                string[] files = Directory.GetFiles(CustomDir, "*.pet");
                Array.Sort(files);
                foreach (string f in files)
                {
                    PetSpec loaded = ReadPetFile(f);
                    if (loaded != null) all.Add(loaded);
                }
            }
            catch { }
        }

        public PetSpec FindById(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                foreach (PetSpec p in all)
                    if (p.Id == id) return p;
            }
            return all[0];
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < all.Count; i++)
                if (all[i].Id == id) return i;
            return 0;
        }

        public bool AddAndSave(PetSpec spec)
        {
            if (spec == null || !IsSafePetId(spec.Id)) return false;
            spec.IsBuiltIn = false;
            if (!SavePetFile(spec)) return false;
            all.Add(spec);
            if (Changed != null) Changed();
            return true;
        }

        public static bool IsSafePetId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > 64) return false;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                          (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) return false;
            }
            return true;
        }

        public static bool IsPathInsideCustomDir(string candidatePath)
        {
            if (string.IsNullOrWhiteSpace(candidatePath)) return false;
            try
            {
                for (int i = 0; i < candidatePath.Length; i++)
                    if (char.IsControl(candidatePath[i])) return false;

                if (!Path.IsPathRooted(candidatePath)) return false;

                string baseFull = Path.GetFullPath(CustomDir);
                if (!baseFull.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal) &&
                    !baseFull.EndsWith(Path.AltDirectorySeparatorChar.ToString(), StringComparison.Ordinal))
                    baseFull += Path.DirectorySeparatorChar;

                string targetFull = Path.GetFullPath(candidatePath);
                if (targetFull.Length <= baseFull.Length) return false;
                return targetFull.StartsWith(baseFull, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public bool RemoveCustom(string id)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id && !all[i].IsBuiltIn)
                {
                    PetSpec target = all[i];
                    if (!IsSafePetId(target.Id)) return false;
                    string config = Path.Combine(CustomDir, target.Id + ".pet");
                    if (!IsPathInsideCustomDir(config)) return false;
                    // 先移走配置，若图片正被占用则还原配置。共用图片只在最后一个造型删除时清理。
                    string staged = config + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    bool moved = false;
                    try
                    {
                        if (File.Exists(config)) { File.Move(config, staged); moved = true; }
                        if (target.IsSpritePet && IsPathInsideCustomDir(target.SpritePath) &&
                            string.Equals(Path.GetExtension(target.SpritePath), ".png", StringComparison.OrdinalIgnoreCase) &&
                            !all.Exists(delegate(PetSpec other) {
                                return other != target && other.IsSpritePet &&
                                    string.Equals(other.SpritePath, target.SpritePath, StringComparison.OrdinalIgnoreCase);
                            })) File.Delete(target.SpritePath);
                    }
                    catch
                    {
                        if (moved) try { File.Move(staged, config); } catch { }
                        return false;
                    }
                    if (moved) try { File.Delete(staged); } catch { }
                    all.RemoveAt(i);
                    if (Changed != null) Changed();
                    return true;
                }
            }
            return false;
        }

        public string SaveSpritePng(string petId, byte[] pngBytes)
        {
            if (!IsSafePetId(petId))
                throw new ArgumentException(I18n.T("无效的萌宠编号。", "Invalid pet ID."), "petId");
            Directory.CreateDirectory(CustomDir);
            string path = Path.Combine(CustomDir, petId + ".png");
            if (!IsPathInsideCustomDir(path))
                throw new UnauthorizedAccessException(I18n.T("贴图路径超出定制萌宠目录。", "Choose an image inside the custom pets folder."));
            AtomicFile.WriteAllBytesAtomic(path, pngBytes, false);
            return path;
        }

        static bool SavePetFile(PetSpec s)
        {
            try
            {
                if (s == null || !IsSafePetId(s.Id)) return false;
                Directory.CreateDirectory(CustomDir);
                string path = Path.Combine(CustomDir, s.Id + ".pet");
                if (!IsPathInsideCustomDir(path)) return false;

                string safeName = PetSpec.SanitizeSingleLine(s.NameZh, PetSpec.MaxNameLength, I18n.T("定制萌宠", "Custom pet"));
                string safeSub = PetSpec.SanitizeSingleLine(s.SubtitleZh, PetSpec.MaxSubtitleLength, "");
                string safeSpritePath = (s.IsSpritePet && IsPathInsideCustomDir(s.SpritePath))
                    ? Path.GetFullPath(s.SpritePath)
                    : "";
                bool isSprite = s.IsSpritePet && !string.IsNullOrEmpty(safeSpritePath);

                s.NameZh = safeName;
                if (string.IsNullOrWhiteSpace(s.NameEn)) s.NameEn = safeName;
                s.SubtitleZh = safeSub;
                if (string.IsNullOrWhiteSpace(s.SubtitleEn)) s.SubtitleEn = safeSub;
                s.SpritePath = isSprite ? safeSpritePath : null;
                s.IsSpritePet = isSprite;

                StringBuilder sb = new StringBuilder(512);
                sb.AppendLine("id=" + s.Id);
                sb.AppendLine("sprite=" + (isSprite ? "1" : "0"));
                sb.AppendLine("spritePath=" + safeSpritePath);
                sb.AppendLine("name=" + safeName);
                sb.AppendLine("sub=" + safeSub);
                sb.AppendLine("persona=" + Convert.ToBase64String(Encoding.UTF8.GetBytes(s.CustomPersonaPrompt ?? "")));
                sb.AppendLine("species=" + (int)s.Species);
                sb.AppendLine("pattern=" + (int)s.Pattern);
                sb.AppendLine("topper=" + (int)s.Topper);
                sb.AppendLine("body=" + s.BodyBase.ToString("X6"));
                sb.AppendLine("belly=" + s.BodyBelly.ToString("X6"));
                sb.AppendLine("hi=" + s.BodyHighlight.ToString("X6"));
                sb.AppendLine("lo=" + s.BodyShadow.ToString("X6"));
                sb.AppendLine("snout=" + s.SnoutPad.ToString("X6"));
                sb.AppendLine("ear=" + s.EarInner.ToString("X6"));
                sb.AppendLine("paw=" + s.PawColor.ToString("X6"));
                sb.AppendLine("pad=" + s.PadColor.ToString("X6"));
                sb.AppendLine("outline=" + s.Outline.ToString("X6"));
                sb.AppendLine("eye=" + s.EyeColor.ToString("X6"));
                sb.AppendLine("blush=" + s.CheekBlush.ToString("X6"));
                sb.AppendLine("accent=" + s.AccentColor.ToString("X6"));

                AtomicFile.WriteAllTextAtomic(path, sb.ToString(), false);
                return true;
            }
            catch { return false; }
        }

        static PetSpec ReadPetFile(string path)
        {
            try
            {
                if (!IsPathInsideCustomDir(path)) return null;
                PetSpec s = new PetSpec();
                s.IsBuiltIn = false;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int iv;
                    switch (k)
                    {
                        case "id": s.Id = PetSpec.SanitizeSingleLine(v, 64, ""); break;
                        case "sprite": s.IsSpritePet = v == "1"; break;
                        case "spritePath": s.SpritePath = v; break;
                        case "name": s.NameZh = s.NameEn = PetSpec.SanitizeSingleLine(v, PetSpec.MaxNameLength, I18n.T("定制萌宠", "Custom pet")); break;
                        case "sub": s.SubtitleZh = s.SubtitleEn = PetSpec.SanitizeSingleLine(v, PetSpec.MaxSubtitleLength, ""); break;
                        case "persona":
                            try { s.CustomPersonaPrompt = Encoding.UTF8.GetString(Convert.FromBase64String(v)); } catch { }
                            break;
                        case "species": if (int.TryParse(v, out iv)) s.Species = (PetSpecies)MathUtil.Clamp(iv, 0, 10); break;
                        case "pattern": if (int.TryParse(v, out iv)) s.Pattern = (PatternKind)MathUtil.Clamp(iv, 0, 6); break;
                        case "topper": if (int.TryParse(v, out iv)) s.Topper = (TopperKind)MathUtil.Clamp(iv, 0, 14); break;
                        case "body": s.BodyBase = PetSpec.ParseHexColor(v, 0xEAB884); break;
                        case "belly": s.BodyBelly = PetSpec.ParseHexColor(v, 0xFFF3DC); break;
                        case "hi": s.BodyHighlight = PetSpec.ParseHexColor(v, 0xF7D2A6); break;
                        case "lo": s.BodyShadow = PetSpec.ParseHexColor(v, 0xD29863); break;
                        case "snout": s.SnoutPad = PetSpec.ParseHexColor(v, 0xD8A26D); break;
                        case "ear": s.EarInner = PetSpec.ParseHexColor(v, 0xC4825A); break;
                        case "paw": s.PawColor = PetSpec.ParseHexColor(v, 0x9E6743); break;
                        case "pad": s.PadColor = PetSpec.ParseHexColor(v, 0xFFA6AC); break;
                        case "outline": s.Outline = PetSpec.ParseHexColor(v, 0x5A3927); break;
                        case "eye": s.EyeColor = PetSpec.ParseHexColor(v, 0x3A2318); break;
                        case "blush": s.CheekBlush = PetSpec.ParseHexColor(v, 0xFF8C86); break;
                        case "accent": s.AccentColor = PetSpec.ParseHexColor(v, 0xFA8B28); break;
                    }
                }
                if (!IsSafePetId(s.Id)) return null;
                s.NameZh = s.NameEn = PetSpec.SanitizeSingleLine(s.NameZh, PetSpec.MaxNameLength, I18n.T("定制萌宠", "Custom pet"));
                s.SubtitleZh = s.SubtitleEn = PetSpec.SanitizeSingleLine(s.SubtitleZh, PetSpec.MaxSubtitleLength, "");
                if (s.IsSpritePet)
                {
                    if (!IsPathInsideCustomDir(s.SpritePath) || !File.Exists(s.SpritePath)) return null;
                    s.SpritePath = Path.GetFullPath(s.SpritePath);
                }
                else
                {
                    s.SpritePath = null;
                }
                return s;
            }
            catch { return null; }
        }
    }

    internal static class Strings
    {
        public static string AppTitle(int lang) { return lang == 1 ? "CapyCursor" : "豚豚 · 轻量 AI 助手"; }
        public static string StudioTitle(int lang) { return lang == 1 ? "CapyCursor Studio" : "豚豚桌宠 · 对话工作台"; }
        public static string StudioHint(int lang) { return lang == 1 ? "Click, pet, drag or scroll right here to test" : "在左侧直接点按、摸头、拖动或滚轮即可实时互动"; }

        public static string TabSkins(int lang) { return lang == 1 ? "Pets & Team" : "萌宠与班子"; }
        public static string TabActions(int lang) { return lang == 1 ? "Actions" : "动作表演"; }
        public static string TabToys(int lang) { return lang == 1 ? "Cursor" : "逗宠指针"; }
        public static string TabAi(int lang) { return lang == 1 ? "Assistant & Voice" : "助理与语音"; }
        public static string TabKeys(int lang) { return lang == 1 ? "Hotkeys" : "快捷键"; }
        public static string TabPrefs(int lang) { return lang == 1 ? "Settings" : "偏好设置"; }

        public static string RandomSkin(int lang) { return lang == 1 ? "Random look" : "随机换一只"; }
        public static string Pause(int lang) { return lang == 1 ? "Pause pet" : "暂停桌宠"; }
        public static string Resume(int lang) { return lang == 1 ? "Resume pet" : "继续陪伴"; }
        public static string Quit(int lang) { return lang == 1 ? "Quit" : "退出桌宠"; }

        public static string SizeLabel(int lang) { return lang == 1 ? "Pet Size" : "桌宠体型"; }
        public static string[] SizeNames(int lang)
        {
            return lang == 1
                ? new[] { "Mini", "Standard", "Chonky" }
                : new[] { "小巧", "标准", "大团子" };
        }

        public static string VolumeLabel(int lang) { return lang == 1 ? "Sound Volume" : "音效音量"; }
        public static string MelonToggle(int lang) { return lang == 1 ? "Melon hug when you drag close and pause" : "拖到桌宠身旁停住时抱西瓜"; }
        public static string WheelToggle(int lang) { return lang == 1 ? "Mouse wheel triggers somersault" : "滚轮触发前滚翻"; }
        public static string TurboToggle(int lang) { return lang == 1 ? "Rapid clicking boosts running speed" : "快速连点加速奔跑"; }
        public static string AutoStartToggle(int lang) { return lang == 1 ? "Launch automatically when Windows starts" : "开机自动启动"; }
        public static string StealthToggle(int lang) { return lang == 1 ? "Auto-hide in screenshots & sharing" : "尝试在截图和录屏中隐藏助手"; }
        public static string StealthOk(int lang) { return lang == 1 ? "Protected" : "已保护"; }
        public static string StealthOff(int lang) { return lang == 1 ? "Off" : "已关闭"; }
        public static string LaserTrailToggle(int lang) { return lang == 1 ? "Glowing red trail for Laser pointer" : "激光红点显示红光拖尾"; }
        public static string ToyReactionToggle(int lang) { return lang == 1 ? "Extra happy eyes when chasing food toys" : "追逐零食指针时更兴奋"; }
        public static string PaperMoodLabel(int lang) { return lang == 1 ? "Paper Mood" : "纸感色调"; }
        public static string LanguageLabel(int lang) { return lang == 1 ? "Language" : "界面语言"; }
        public static string SoundTestBtn(int lang) { return lang == 1 ? "Sound" : "听声音"; }
        public static string ChooseCustomCursor(int lang) { return lang == 1 ? "Import Image" : "导入图片"; }
        public static string CustomCursorDialog(int lang) { return lang == 1 ? "Choose Custom Pointer (.cur / .ico / .png)" : "选择自定义逗宠指针图片 (.cur / .ico / .png)"; }
        public static string CustomCursorHint(int lang) { return lang == 1 ? "Temporary in memory only — auto-restores on exit." : "仅临时替换鼠标外观，暂停或退出时自动还原系统箭头。"; }

        public static string TrayOpen(int lang) { return lang == 1 ? "Open Studio" : "打开对话工作台"; }
        public static string TrayVisibility(int lang, bool hidden)
        {
            if (hidden) return lang == 1 ? "Show assistant" : "显示助手";
            return lang == 1 ? "Hide all windows" : "隐藏所有窗口";
        }
        public static string TrayPause(int lang, bool paused) { return paused ? Resume(lang) : Pause(lang); }
        public static string TrayQuit(int lang) { return Quit(lang); }

        public static readonly string[] ActionKeys =
        {
            "walk", "pounce", "swats3", "melon",
            "roll", "pet", "juggle", "startle",
            "spin", "dizzy", "squeak", "sleep"
        };

        public static string ActionLabel(int lang, string key)
        {
            if (lang == 1)
            {
                switch (key)
                {
                    case "walk": return "Waddle";
                    case "pounce": return "Hop";
                    case "swats3": return "Triple pat";
                    case "melon": return "Melon hug";
                    case "roll": return "Roll";
                    case "pet": return "Head pat";
                    case "juggle": return "Hat toss";
                    case "startle": return "Startle";
                    case "spin": return "Spin";
                    case "dizzy": return "Dizzy";
                    case "squeak": return "Squeak";
                    case "sleep": return "Nap & wake";
                    default: return key;
                }
            }
            switch (key)
            {
                case "walk": return "摇摆散步";
                case "pounce": return "助跑小跳";
                case "swats3": return "短爪三连拍";
                case "melon": return "抱西瓜啃";
                case "roll": return "团子前滚翻";
                case "pet": return "摸头冒热气";
                case "juggle": return "头饰抛接";
                case "startle": return "受惊弹头饰";
                case "spin": return "转圈飘爱心";
                case "dizzy": return "转晕露肉垫";
                case "squeak": return "仰头咕噜叫";
                case "sleep": return "团子打盹";
                default: return key;
            }
        }

        public static string ToyLabel(int lang, int toyId)
        {
            if (lang == 1)
            {
                switch (toyId)
                {
                    case 0: return "Default";
                    case 1: return "Orange";
                    case 2: return "Melon";
                    case 3: return "Laser";
                    case 4: return "Grass";
                    case 5: return "Duck";
                    case 6: return "Custom Image";
                    default: return "Default";
                }
            }
            switch (toyId)
            {
                case 0: return "系统默认箭头";
                case 1: return "小橘子";
                case 2: return "冰西瓜片";
                case 3: return "激光红点";
                case 4: return "新鲜嫩草";
                case 5: return "小黄鸭";
                case 6: return "自定义图片";
                default: return "系统默认";
            }
        }
    }
}
