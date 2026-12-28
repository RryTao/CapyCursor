using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CapyCursor
{
    internal sealed class PetEggInspection
    {
        public bool Ok;
        public string Error = "";
        public string PetName = "";
        public string Role = "";
        public PetSpec LookSpec;
        public string VoiceName = "";
        public int VoiceRateIndex;
        public string PublisherName = "";
        public string Fingerprint = "";
        public bool Verified;
        public string Summary = "";
        public List<string> PermissionLines = new List<string>();
    }

    internal sealed class PetEggAdoptResult
    {
        public bool Ok;
        public string Error = "";
        public string BotId = "";
        public string BotName = "";
        public PetSpec PetSpec;
        public string VoiceName = "";
        public int VoiceRateIndex;
    }

    // Unified ".petegg.json" codec: packs a desktop pet's full visual look (3D recipe or embedded 2.5D PNG),
    // voice profile, and signed HiveNex colleague brain bundle into ONE single shareable file!
    internal static class PetEggCodec
    {
        public const string EggKind = "capycursor.petegg";
        public const int EggVersion = 1;
        const int MaxEggFileBytes = 10 * 1024 * 1024;
        const int MaxSpritePngBytes = 4 * 1024 * 1024;
        const int MaxPersonaLength = 2000;

        static string TempPreviewDir
        {
            get { return Path.Combine(Path.GetTempPath(), "CapyCursor_EggPreview"); }
        }

        public static void ExportEgg(
            HiveEngineHost engine, string botId, PetSpec spec,
            string voiceName, int voiceRateIdx, string outFilePath)
        {
            if (string.IsNullOrWhiteSpace(outFilePath))
                throw new ArgumentException(I18n.T("请先指定要保存的萌宠蛋文件路径。", "Choose where to save the pet egg."));

            string colleaguePayload = "";
            if (engine != null && !string.IsNullOrWhiteSpace(botId))
            {
                if (!engine.IsReady)
                    throw new Exception(I18n.T("后台私人助理引擎还在启动，暂时无法导出萌宠蛋。", "Wait for the assistant engine before exporting."));
                colleaguePayload = engine.ExportBotBundleSync(botId);
            }

            JsonValue root = JsonValue.Object()
                .Set("kind", EggKind)
                .Set("version", EggVersion)
                .Set("createdAt", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"))
                .Set("look", SerializeLook(spec ?? PetSpec.BuiltIn[0]))
                .Set("voice", JsonValue.Object()
                    .Set("voiceName", voiceName ?? "")
                    .Set("rateIndex", voiceRateIdx))
                .Set("colleaguePayload", colleaguePayload);

            string dir = Path.GetDirectoryName(outFilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(outFilePath, root.ToJson(), new UTF8Encoding(false));
        }

        public static PetEggInspection InspectEgg(HiveEngineHost engine, string filePath)
        {
            try
            {
                JsonValue root;
                string err;
                if (!TryReadEggJson(filePath, out root, out err))
                    return new PetEggInspection { Ok = false, Error = err };
                string unusedB64;
                return InspectEggRoot(engine, root, true, out unusedB64);
            }
            catch (Exception ex)
            {
                return new PetEggInspection { Ok = false, Error = I18n.T("读取萌宠蛋出错：", "Couldn’t read the pet egg. ") + ex.Message };
            }
        }

        public static PetEggAdoptResult AdoptEgg(HiveEngineHost engine, PetLibrary library, string filePath)
        {
            PetEggAdoptResult res = new PetEggAdoptResult();
            try
            {
                JsonValue root;
                string err;
                if (!TryReadEggJson(filePath, out root, out err))
                {
                    res.Error = err;
                    return res;
                }

                string spriteBase64;
                PetEggInspection ins = InspectEggRoot(engine, root, false, out spriteBase64);
                if (!ins.Ok)
                {
                    res.Error = string.IsNullOrEmpty(ins.Error) ? I18n.T("这个萌宠蛋未通过安检，无法领养。", "This pet egg failed its safety check. Adoption is blocked.") : ins.Error;
                    return res;
                }

                string colleaguePayload = root.GetString("colleaguePayload", "");
                string importedBotId = "";
                string importedName = ins.PetName;

                if (!string.IsNullOrWhiteSpace(colleaguePayload))
                {
                    if (engine == null || !engine.IsReady)
                    {
                        res.Error = I18n.T("后台私人助理引擎尚未就绪，暂时无法领养带大脑的萌宠蛋。", "Wait for the assistant engine before adopting this pet.");
                        return res;
                    }
                    JsonValue imp = engine.ImportBundleSync(colleaguePayload, true);
                    if (imp == null)
                    {
                        res.Error = I18n.T("导入萌宠大脑失败，未返回结果。", "Couldn’t import assistant settings.");
                        return res;
                    }
                    importedBotId = imp.GetString("botId", "");
                    string impName = imp.GetString("name", "");
                    if (!string.IsNullOrEmpty(impName)) importedName = impName;
                }

                res.BotId = importedBotId;
                res.BotName = importedName;
                res.PetSpec = MaterializePetSpec(library, ins.LookSpec, spriteBase64, importedName);
                res.VoiceName = ins.VoiceName;
                res.VoiceRateIndex = ins.VoiceRateIndex;
                res.Ok = true;
                return res;
            }
            catch (Exception ex)
            {
                res.Error = string.IsNullOrEmpty(res.BotId) ? I18n.T("领养萌宠蛋失败：", "Couldn’t adopt this pet. ") + ex.Message :
                    I18n.T("助手已加入，造型未能保存。请在装扮页另选造型，无需重复导入。", "The assistant was added. Choose a look in Pets without importing again.");
                return res;
            }
        }

        static PetEggInspection InspectEggRoot(HiveEngineHost engine, JsonValue root, bool createPreviewFile, out string spriteBase64)
        {
            PetEggInspection ins = new PetEggInspection();
            PetSpec look = DeserializeLook(root.Get("look"), out spriteBase64) ?? PetSpec.BuiltIn[0];
            if (createPreviewFile && look.IsSpritePet && !string.IsNullOrEmpty(spriteBase64))
            {
                string previewPath = WriteTempPreviewPng(spriteBase64);
                if (!string.IsNullOrEmpty(previewPath)) look.SpritePath = previewPath;
            }
            ins.LookSpec = look;
            ins.PetName = !string.IsNullOrWhiteSpace(look.NameZh) ? look.NameZh : I18n.T("新萌宠", "New pet");
            ins.Role = !string.IsNullOrWhiteSpace(look.SubtitleZh) ? look.SubtitleZh : I18n.T("桌面萌宠总管", "Desktop assistant");

            JsonValue voiceObj = root.GetObject("voice");
            if (voiceObj != null)
            {
                ins.VoiceName = voiceObj.GetString("voiceName", "");
                ins.VoiceRateIndex = voiceObj.GetInt("rateIndex", 0);
            }

            string colleaguePayload = root.GetString("colleaguePayload", "");
            if (string.IsNullOrWhiteSpace(colleaguePayload))
            {
                ins.Ok = true;
                ins.PublisherName = I18n.T("本机分享", "Shared locally");
                ins.Summary = I18n.T("这是一个纯外观与语音设定蛋，不含后台助理配置。", "Contains only appearance and voice settings.");
                ins.PermissionLines.Add(I18n.T("✅ 仅包含萌宠造型与音色，不含任何工具、联网或文件权限", "✓ No tools, network or file permissions included"));
                return ins;
            }

            if (engine != null && engine.IsReady)
            {
                JsonValue inspectView;
                try { inspectView = engine.InspectBundleSync(colleaguePayload); }
                catch (Exception ex)
                {
                    ins.Ok = false;
                    ins.Error = I18n.T("安检失败：", "Safety check failed. ") + ex.Message;
                    return ins;
                }
                if (inspectView != null)
                {
                    PopulateFromEngineInspection(ins, inspectView);
                    return ins;
                }
            }

            PopulateOfflineFallbackInspection(ins, colleaguePayload);
            return ins;
        }

        static bool TryReadEggJson(string filePath, out JsonValue root, out string error)
        {
            root = null;
            error = "";
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) { error = I18n.T("找不到指定的萌宠蛋文件。", "Pet egg file not found."); return false; }
            long len = new FileInfo(filePath).Length;
            if (len <= 0) { error = I18n.T("萌宠蛋文件是空的。", "The pet egg is empty."); return false; }
            if (len > MaxEggFileBytes) { error = I18n.T("萌宠蛋文件超过 10 MB 上限，已拒绝读取。", "Pet eggs must be 10 MB or smaller."); return false; }

            JsonValue parsed = JsonValue.Parse(File.ReadAllText(filePath, Encoding.UTF8));
            if (parsed == null || parsed.Kind != JsonKind.Object) { error = I18n.T("文件格式损坏，不是有效的萌宠蛋。", "Invalid or damaged pet egg."); return false; }
            if (!string.Equals(parsed.GetString("kind"), EggKind, StringComparison.Ordinal)) { error = I18n.T("这不是一个标准的萌宠蛋文件（缺少 capycursor.petegg 标识）。", "Missing the capycursor.petegg identifier."); return false; }
            int ver = parsed.GetInt("version", 0);
            if (ver != EggVersion) { error = I18n.T("不支持的萌宠蛋版本（v", "Unsupported pet egg (v") + ver + I18n.T("），请升级软件后再试。", "). Update CapyCursor and try again."); return false; }
            root = parsed;
            return true;
        }

        static string Hex6(int rgb) { return (rgb & 0xFFFFFF).ToString("X6"); }

        static JsonValue SerializeLook(PetSpec s)
        {
            string spriteB64 = "";
            if (s.IsSpritePet && !string.IsNullOrEmpty(s.SpritePath) && File.Exists(s.SpritePath))
            {
                long len = new FileInfo(s.SpritePath).Length;
                if (len > 0 && len <= MaxSpritePngBytes)
                    spriteB64 = Convert.ToBase64String(File.ReadAllBytes(s.SpritePath));
            }

            return JsonValue.Object()
                .Set("id", s.Id ?? "")
                .Set("isSpritePet", s.IsSpritePet)
                .Set("spritePngBase64", spriteB64)
                .Set("nameZh", s.NameZh ?? "")
                .Set("nameEn", s.NameEn ?? "")
                .Set("subtitleZh", s.SubtitleZh ?? "")
                .Set("subtitleEn", s.SubtitleEn ?? "")
                .Set("customPersonaPrompt", s.CustomPersonaPrompt ?? "")
                .Set("species", (int)s.Species)
                .Set("pattern", (int)s.Pattern)
                .Set("topper", (int)s.Topper)
                .Set("bodyBase", Hex6(s.BodyBase))
                .Set("bodyBelly", Hex6(s.BodyBelly))
                .Set("bodyHighlight", Hex6(s.BodyHighlight))
                .Set("bodyShadow", Hex6(s.BodyShadow))
                .Set("snoutPad", Hex6(s.SnoutPad))
                .Set("earInner", Hex6(s.EarInner))
                .Set("pawColor", Hex6(s.PawColor))
                .Set("padColor", Hex6(s.PadColor))
                .Set("outline", Hex6(s.Outline))
                .Set("eyeColor", Hex6(s.EyeColor))
                .Set("cheekBlush", Hex6(s.CheekBlush))
                .Set("accentColor", Hex6(s.AccentColor));
        }

        static PetSpec DeserializeLook(JsonValue v, out string spriteBase64)
        {
            spriteBase64 = "";
            if (v == null || v.Kind != JsonKind.Object) return null;

            PetSpec s = new PetSpec();
            s.Id = PetSpec.SanitizeSingleLine(v.GetString("id", ""), 64, "");
            s.IsBuiltIn = false;
            s.IsSpritePet = v.GetBool("isSpritePet", false);
            spriteBase64 = v.GetString("spritePngBase64", "");
            s.NameZh = PetSpec.SanitizeSingleLine(v.GetString("nameZh", I18n.T("新萌宠", "New pet")), PetSpec.MaxNameLength, I18n.T("新萌宠", "New pet"));
            s.NameEn = PetSpec.SanitizeSingleLine(v.GetString("nameEn", s.NameZh), PetSpec.MaxNameLength, s.NameZh);
            s.SubtitleZh = PetSpec.SanitizeSingleLine(v.GetString("subtitleZh", I18n.T("萌宠蛋领养", "Adopt a pet egg")), PetSpec.MaxSubtitleLength, I18n.T("萌宠蛋领养", "Adopt a pet egg"));
            s.SubtitleEn = PetSpec.SanitizeSingleLine(v.GetString("subtitleEn", s.SubtitleZh), PetSpec.MaxSubtitleLength, s.SubtitleZh);
            string persona = v.GetString("customPersonaPrompt", "") ?? "";
            if (persona.Length > MaxPersonaLength)
            {
                int cut = MaxPersonaLength;
                if (cut > 0 && char.IsHighSurrogate(persona[cut - 1])) cut--;
                persona = persona.Substring(0, cut);
            }
            s.CustomPersonaPrompt = persona;
            s.Species = (PetSpecies)MathUtil.Clamp(v.GetInt("species", 0), 0, 10);
            s.Pattern = (PatternKind)MathUtil.Clamp(v.GetInt("pattern", 0), 0, 6);
            s.Topper = (TopperKind)MathUtil.Clamp(v.GetInt("topper", 1), 0, 14);

            s.BodyBase = PetSpec.ParseHexColor(v.GetString("bodyBase"), 0xEAB884);
            s.BodyBelly = PetSpec.ParseHexColor(v.GetString("bodyBelly"), 0xFFF3DC);
            s.BodyHighlight = PetSpec.ParseHexColor(v.GetString("bodyHighlight"), 0xF7D2A6);
            s.BodyShadow = PetSpec.ParseHexColor(v.GetString("bodyShadow"), 0xD29863);
            s.SnoutPad = PetSpec.ParseHexColor(v.GetString("snoutPad"), 0xD8A26D);
            s.EarInner = PetSpec.ParseHexColor(v.GetString("earInner"), 0xC4825A);
            s.PawColor = PetSpec.ParseHexColor(v.GetString("pawColor"), 0x9E6743);
            s.PadColor = PetSpec.ParseHexColor(v.GetString("padColor"), 0xFFA6AC);
            s.Outline = PetSpec.ParseHexColor(v.GetString("outline"), 0x5A3927);
            s.EyeColor = PetSpec.ParseHexColor(v.GetString("eyeColor"), 0x3A2318);
            s.CheekBlush = PetSpec.ParseHexColor(v.GetString("cheekBlush"), 0xFF8C86);
            s.AccentColor = PetSpec.ParseHexColor(v.GetString("accentColor"), 0xFA8B28);
            return s;
        }

        static PetSpec MaterializePetSpec(PetLibrary library, PetSpec look, string spriteBase64, string fallbackName)
        {
            if (look == null) return PetSpec.BuiltIn[0];

            // Reuse unmodified built-in 3D preset without duplicating custom files.
            if (!look.IsSpritePet && !string.IsNullOrEmpty(look.Id))
            {
                for (int i = 0; i < PetSpec.BuiltIn.Length; i++)
                {
                    PetSpec bi = PetSpec.BuiltIn[i];
                    if (bi.Id == look.Id && bi.Species == look.Species && bi.Pattern == look.Pattern &&
                        bi.Topper == look.Topper && bi.BodyBase == look.BodyBase && bi.AccentColor == look.AccentColor)
                        return bi;
                }
            }

            string safeFallback = PetSpec.SanitizeSingleLine(fallbackName, PetSpec.MaxNameLength, I18n.T("领养萌宠", "Adopt"));
            look.NameZh = PetSpec.SanitizeSingleLine(look.NameZh, PetSpec.MaxNameLength, safeFallback);
            look.NameEn = PetSpec.SanitizeSingleLine(look.NameEn, PetSpec.MaxNameLength, look.NameZh);
            look.SubtitleZh = PetSpec.SanitizeSingleLine(look.SubtitleZh, PetSpec.MaxSubtitleLength, I18n.T("萌宠蛋领养", "Adopt a pet egg"));
            look.SubtitleEn = PetSpec.SanitizeSingleLine(look.SubtitleEn, PetSpec.MaxSubtitleLength, look.SubtitleZh);

            string newId = (look.IsSpritePet ? "eggsp_" : "egg3d_") + Guid.NewGuid().ToString("N").Substring(0, 8);
            look.Id = newId;
            look.IsBuiltIn = false;

            if (look.IsSpritePet)
            {
                byte[] pngBytes;
                if (library != null && TryDecodeSpritePng(spriteBase64, out pngBytes))
                    look.SpritePath = library.SaveSpritePng(newId, pngBytes);
                if (string.IsNullOrEmpty(look.SpritePath) || !File.Exists(look.SpritePath))
                    look.IsSpritePet = false;
            }

            if (library != null && !library.AddAndSave(look))
                throw new IOException(I18n.T("造型未保存，请检查文件占用或磁盘空间", "Couldn’t save the look. Check disk space and file access."));
            return look;
        }

        static bool TryDecodeSpritePng(string spriteBase64, out byte[] bytes)
        {
            bytes = null;
            if (string.IsNullOrEmpty(spriteBase64)) return false;
            try
            {
                byte[] raw = Convert.FromBase64String(spriteBase64);
                if (raw == null || raw.Length == 0 || raw.Length > MaxSpritePngBytes) return false;
                bytes = raw;
                return true;
            }
            catch { return false; }
        }

        public static void CleanupTempPreviewDir()
        {
            PruneTempPreviewDir(TimeSpan.Zero, true);
        }

        static void PruneTempPreviewDir(TimeSpan maxAge, bool removeEmptyDir)
        {
            try
            {
                string dir = TempPreviewDir;
                if (!Directory.Exists(dir)) return;
                DateTime cutoffUtc = DateTime.UtcNow - maxAge;
                string[] files = Directory.GetFiles(dir);
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        if (maxAge <= TimeSpan.Zero || File.GetLastWriteTimeUtc(files[i]) < cutoffUtc)
                            File.Delete(files[i]);
                    }
                    catch { }
                }
                if (removeEmptyDir)
                {
                    try
                    {
                        if (Directory.GetFileSystemEntries(dir).Length == 0)
                            Directory.Delete(dir, false);
                    }
                    catch { }
                }
            }
            catch { }
        }

        static string WriteTempPreviewPng(string spriteBase64)
        {
            try
            {
                byte[] bytes;
                if (!TryDecodeSpritePng(spriteBase64, out bytes)) return "";
                PruneTempPreviewDir(TimeSpan.FromDays(1), false);
                string dir = TempPreviewDir;
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, ShortSha256(bytes) + ".png");
                if (!File.Exists(path))
                    File.WriteAllBytes(path, bytes);
                else
                    try { File.SetLastWriteTimeUtc(path, DateTime.UtcNow); } catch { }
                return path;
            }
            catch { return ""; }
        }

        static string ShortSha256(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(16);
                for (int i = 0; i < 8 && i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        static void ApplyPublisher(PetEggInspection ins, JsonValue pub, string fallbackWhenMissing, string fallbackWhenUnnamed)
        {
            if (pub != null)
            {
                string ownerId = pub.GetString("ownerId", "");
                string fp = pub.GetString("fingerprint", "");
                ins.Fingerprint = fp;
                if (!string.IsNullOrEmpty(ownerId)) ins.PublisherName = ownerId;
                else if (!string.IsNullOrEmpty(fp)) ins.PublisherName = I18n.T("创作者 ", "Creator ") + (fp.Length <= 12 ? fp : (fp.Substring(0, 12) + "…"));
                else ins.PublisherName = fallbackWhenUnnamed;
            }
            else
            {
                ins.PublisherName = fallbackWhenMissing;
                ins.Fingerprint = "";
            }
        }

        static void ApplyNameRole(PetEggInspection ins, JsonValue obj)
        {
            if (obj == null) return;
            string n = PetSpec.SanitizeSingleLine(obj.GetString("name", ""), PetSpec.MaxNameLength, "");
            string r = PetSpec.SanitizeSingleLine(obj.GetString("role", ""), PetSpec.MaxSubtitleLength, "");
            if (!string.IsNullOrEmpty(n)) ins.PetName = n;
            if (!string.IsNullOrEmpty(r)) ins.Role = r;
        }

        static void PopulateFromEngineInspection(PetEggInspection ins, JsonValue view)
        {
            string format = view.GetString("format", "legacy");
            bool verified = view.GetBool("verified", false);
            ins.Verified = verified;
            ApplyPublisher(ins, view.GetObject("publisher"), I18n.T("未署名来源", "Unknown source"), I18n.T("匿名创作者", "Anonymous creator"));

            if (format == "colleague" && !verified)
            {
                string reason = view.GetString("reason", "");
                ins.Ok = false;
                ins.Error = string.IsNullOrEmpty(reason) ? I18n.T("数字签名校验未通过：这份萌宠蛋可能被修改过，不能领养。", "Signature invalid. This pet egg may have been modified. You can’t adopt it.") : reason;
                ins.PermissionLines.Add("❌ " + ins.Error);
            }
            else
            {
                ins.Ok = true;
            }

            JsonValue manifest = view.GetObject("manifest");
            if (manifest != null)
            {
                ApplyNameRole(ins, manifest);
                BuildPlainPermissionChecklist(ins, manifest, view.GetObject("diff"));
            }
            else
            {
                ins.Summary = verified ? I18n.T("已通过签名核验的萌宠助手。", "Signature verified.") : I18n.T("旧版未签名格式，请确认来源可信后再领养。", "Unsigned legacy file. Verify its source before adopting.");
                ins.PermissionLines.Add(I18n.T("✅ 不会自动执行危险操作，也不含任何外部密钥", "✓ No external keys or automatic high-risk actions"));
            }
        }

        static void PopulateOfflineFallbackInspection(PetEggInspection ins, string colleaguePayload)
        {
            JsonValue raw = JsonValue.Parse(colleaguePayload);
            if (raw == null || raw.Kind != JsonKind.Object)
            {
                ins.Ok = false;
                ins.Error = I18n.T("萌宠蛋内的助理配置格式损坏，无法解析。", "The assistant settings are damaged.");
                return;
            }

            ins.Ok = true;
            ins.Verified = false;
            ApplyPublisher(ins, raw.GetObject("publisher"), I18n.T("离线预览（待引擎验签）", "Offline preview · signature pending"), I18n.T("签名发布者", "Publisher"));

            JsonValue manifest = raw.GetObject("manifest");
            if (manifest != null)
            {
                ApplyNameRole(ins, manifest);
                BuildPlainPermissionChecklist(ins, manifest, null);
                ins.PermissionLines.Insert(0, I18n.T("ℹ️ 后台引擎尚未连接，领养时会自动完成最终签名核验", "ⓘ The engine will verify the signature when you adopt."));
                return;
            }

            ApplyNameRole(ins, raw.GetObject("bot"));
            ins.Summary = I18n.T("包含完整萌宠形象与助理配置（待引擎验签）。", "Look and assistant settings included. Verification pending.");
            ins.PermissionLines.Add(I18n.T("🔒 领养后会放入独立隔离工位，不会改动你电脑上的原有文件", "🔒 The pet gets its own workspace. Your existing files stay in place."));
            ins.PermissionLines.Add(I18n.T("✅ 不含发件人的个人密钥，也不会自动放行外网或外发动作", "✓ No sender keys or automatic network or messaging permissions"));
        }

        static void BuildPlainPermissionChecklist(PetEggInspection ins, JsonValue manifest, JsonValue diff)
        {
            string approvalMode = manifest.GetString("approvalMode", "ask");
            if (approvalMode == "readonly")
                ins.PermissionLines.Add(I18n.T("🔒 只看资料不动手：默认处于只读安全模式，不会改文件", "🔒 Read-only by default. The pet can’t change files."));
            else if (approvalMode == "auto")
                ins.PermissionLines.Add(I18n.T("⚠️ 自动执行模式：动手前不会逐次询问，领养后可在后台改成先问你", "⚠ Automatic mode skips individual approvals. You can switch to Ask first after adopting."));
            else
                ins.PermissionLines.Add(I18n.T("🔒 先问再做：改文件、发消息前都会先弹卡片等你点头", "🔒 Asks before changing files or sending messages."));

            List<string> skills = manifest.GetStringList("skills");
            int memChars = manifest.GetInt("memoryChars", 0);
            JsonValue filesObj = manifest.GetObject("files");
            int fileCount = filesObj != null ? filesObj.GetInt("count", 0) : 0;
            int routines = manifest.GetInt("routines", 0);
            List<string> packs = manifest.GetStringList("enginePacks");
            List<string> netHosts = manifest.GetStringList("networkHosts");
            List<string> browserHosts = manifest.GetStringList("browserHosts");
            List<string> ext = manifest.GetStringList("mcpServers");
            ext.AddRange(manifest.GetStringList("plugins"));

            List<string> summaryBits = new List<string>();
            if (skills.Count > 0) { ins.PermissionLines.Add(I18n.T("📚 自带 ", "📚 Skills · ") + skills.Count + I18n.T(" 项拿手做法：", " — ") + JoinPreview(skills, 3)); summaryBits.Add(skills.Count + I18n.T(" 项做法", skills.Count == 1 ? " skill" : " skills")); }
            if (memChars > 0) { ins.PermissionLines.Add(I18n.T("🧠 附带约 ", "🧠 About ") + memChars + I18n.T(" 字工作经验笔记，领养后可随时查看修改", memChars == 1 ? " character of editable notes" : " characters of editable notes")); summaryBits.Add(I18n.T("含经验笔记", "Notes included")); }
            if (fileCount > 0) { ins.PermissionLines.Add(I18n.T("📁 附带 ", "📁 Reference files · ") + fileCount + I18n.T(" 份参考资料（仅放进它自己的隔离工位，不碰你的桌面）", " in this pet’s workspace only")); summaryBits.Add(fileCount + I18n.T(" 份参考文件", fileCount == 1 ? " reference file" : " reference files")); }
            if (routines > 0) { ins.PermissionLines.Add(I18n.T("⏰ 包含 ", "⏰ Scheduled tasks · ") + routines + I18n.T(" 条定时例行活（可在后台随时暂停或删掉）", ". Pause or remove them in Studio.")); summaryBits.Add(routines + I18n.T(" 条定时活", routines == 1 ? " scheduled task" : " scheduled tasks")); }
            if (packs.Count > 0) ins.PermissionLines.Add(I18n.T("⚡ 使用专业团队引擎：", "⚡ Team engine — ") + TranslateEnginePacks(packs));
            if (netHosts.Count > 0) ins.PermissionLines.Add(I18n.T("🌐 建议联网地址（默认拦截，需你手动放行）：", "🌐 Network access needs approval — ") + JoinPreview(netHosts, 3));
            if (browserHosts.Count > 0) ins.PermissionLines.Add(I18n.T("🧭 建议访问网站（默认拦截，需你手动放行）：", "🧭 Sites that need approval — ") + JoinPreview(browserHosts, 3));
            if (ext.Count > 0) ins.PermissionLines.Add(I18n.T("🔌 需本机额外配好外部连接：", "🔌 Local connections required — ") + JoinPreview(ext, 3));

            if (diff != null)
            {
                List<string> expanded = diff.GetStringList("expanded");
                if (expanded.Count > 0)
                    ins.PermissionLines.Add(I18n.T("⚠️ 比你本机旧版多要了权限：", "⚠ New permissions since your last version — ") + JoinPreview(expanded, 3));
            }

            ins.PermissionLines.Add(I18n.T("✅ 不含他人密钥，不会偷看你电脑上的私人目录", "✓ No sender keys or access to your private folders"));
            ins.Summary = summaryBits.Count > 0
                ? ((ins.Verified ? I18n.T("已验签 · ", "Verified · ") : I18n.T("未签名 · ", "Unsigned · ")) + string.Join(" · ", summaryBits.ToArray()))
                : (ins.Verified ? I18n.T("已验签 · 纯净标准萌宠助手", "Verified · Standard assistant") : I18n.T("未签名 · 请确认来自信任的好友", "Unsigned · Check the source first"));
        }

        static string JoinPreview(List<string> items, int maxShow)
        {
            if (items == null || items.Count == 0) return "";
            int n = Math.Min(items.Count, maxShow);
            string[] slice = new string[n];
            for (int i = 0; i < n; i++) slice[i] = items[i];
            string joined = string.Join("、", slice);
            return items.Count > n ? (joined + I18n.T(" 等 ", " · total ") + items.Count + I18n.T(" 项", " items")) : joined;
        }

        static string TranslateEnginePacks(List<string> packs)
        {
            string[] names = new string[packs.Count];
            for (int i = 0; i < packs.Count; i++)
            {
                switch (packs[i])
                {
                    case "publisher": names[i] = I18n.T("多平台发布", "Cross-platform publishing"); break;
                    case "reconcile": names[i] = I18n.T("财务对账", "Reconciliation"); break;
                    case "radar": names[i] = I18n.T("爆款选题雷达", "Trend finder"); break;
                    case "doc_studio": names[i] = I18n.T("台账公文精排", "Document layout"); break;
                    default: names[i] = packs[i]; break;
                }
            }
            return string.Join("、", names);
        }
    }
}
