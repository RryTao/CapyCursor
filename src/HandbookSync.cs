using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CapyCursor
{
    internal sealed partial class HiveEngineHost
    {
        // 文件监视、打开守则与更新资料可能同时触发。只串行处理守则，不占用界面状态锁。
        readonly object handbookSyncLock = new object();

        static string Fingerprint(string value)
        {
            return ComputeSha256Hex(Encoding.UTF8.GetBytes((value ?? "").Replace("\r\n", "\n").Trim()));
        }

        string SnapshotPath(string path)
        {
            return Path.Combine(DataDir, "handbook-sync", Fingerprint(Path.GetFullPath(path).ToUpperInvariant()) + ".json");
        }

        JsonValue ReadHandbookSnapshot(string path)
        {
            string snapshot = SnapshotPath(path);
            if (!File.Exists(snapshot)) return JsonValue.Object();
            try
            {
                JsonValue result = JsonValue.Parse(File.ReadAllText(snapshot, Encoding.UTF8));
                if (result != null && result.Kind == JsonKind.Object) return result;
            }
            catch (FormatException) { }
            throw new IOException(I18n.T("守则同步记录损坏，已保留本地文件和现有记忆。", "The handbook sync record is damaged. Your local file and existing memory are safe."));
        }

        static string SkillFingerprint(List<ParsedHandbookSkill> skills)
        {
            JsonValue rows = JsonValue.Array();
            foreach (ParsedHandbookSkill s in skills)
                rows.Add(JsonValue.Object().Set("name", s.Name).Set("when", s.When)
                    .Set("steps", string.Join("\n", s.Steps.ToArray())));
            return Fingerprint(rows.ToJson());
        }

        // 只存每段的指纹，不再保存一份记忆正文。指纹代表上次文件内容，不能用当前引擎值代替。
        void RememberHandbook(string path, byte[] bytes, string hash)
        {
            string name, role, persona;
            bool hasSkills, hasMemory;
            List<ParsedHandbookSkill> skills;
            List<string> pref, context, fact;
            string raw = DecodeTextBytesAuto(bytes);
            ParseHandbookForSync(raw, "", "", "", out name, out role, out persona,
                out hasSkills, out skills, out hasMemory, out pref, out context, out fact);
            JsonValue snapshot = JsonValue.Object().Set("file", hash)
                .Set("name", Fingerprint(name)).Set("role", Fingerprint(role)).Set("persona", Fingerprint(persona))
                .Set("skills", SkillFingerprint(skills));
            if (hasMemory)
                snapshot.Set("preference", LinesFingerprint(pref)).Set("context", LinesFingerprint(context))
                    .Set("fact", LinesFingerprint(fact));
            AtomicFile.WriteAllTextAtomic(SnapshotPath(path), snapshot.ToJson(), false);
        }

        static string LinesFingerprint(List<string> lines)
        {
            return Fingerprint(string.Join("\n", lines.ToArray()));
        }

        static List<string> ReadMemoryLines(JsonValue memory, string key)
        {
            if (memory == null || memory.Get("segments") == null)
                throw new IOException(I18n.T("未能读取当前记忆，已保留原文件。", "Couldn’t read memory. The original file is safe."));
            foreach (JsonValue seg in memory.GetArray("segments"))
                if (seg != null && seg.GetString("key") == key) return seg.GetStringList("lines");
            return new List<string>();
        }

        static void CollectMemoryEdit(JsonValue snapshot, JsonValue live, JsonValue edits,
            string key, string title, List<string> lines, int limit)
        {
            string before = snapshot.GetString(key);
            string next = LinesFingerprint(lines);
            if (before == next) return;
            List<string> current = ReadMemoryLines(live, key);
            string now = LinesFingerprint(current);
            if (now == next) return;
            if (before.Length == 0)
            {
                // 旧版守则没有同步记录，只允许补充，不能用旧文件删掉已有的记忆。
                int count = current.Count;
                foreach (string line in lines) if (!current.Contains(line)) current.Add(line);
                if (count == current.Count) return;
                lines = current;
            }
            else if (now != before)
                throw new IOException(I18n.T("「", "“") + title + I18n.T("」在守则和助理中都已修改。两份内容已保留，请先备份本地修改，再合并这一段。", "” changed in both places. Both copies are safe. Back up your edits, then merge this section."));
            if (lines.Count > limit || lines.Exists(delegate(string line) { return line.Length > 200; }))
                throw new IOException(I18n.T("「", "“") + title + I18n.T("」最多 ", "” allows up to ") + limit + I18n.T(" 条，每条不超过 200 字。已保留原文件，请精简后再保存。", " entries of 200 characters each. Shorten the section and save again. The original is safe."));
            edits.Set(key, ToJsonStringArray(lines, limit, 200));
        }

        JsonValue PrepareMemoryEdit(string botId, JsonValue snapshot, List<string> pref, List<string> context, List<string> fact)
        {
            if (snapshot.GetString("preference") == LinesFingerprint(pref) &&
                snapshot.GetString("context") == LinesFingerprint(context) &&
                snapshot.GetString("fact") == LinesFingerprint(fact)) return null;
            JsonValue current = InvokeSync("memory.get", JsonValue.Object().Set("botId", botId), 10000);
            JsonValue edits = JsonValue.Object();
            CollectMemoryEdit(snapshot, current, edits, "preference", I18n.T("稳定偏好", "Preferences"), pref, 16);
            CollectMemoryEdit(snapshot, current, edits, "context", I18n.T("项目背景", "Project context"), context, 16);
            CollectMemoryEdit(snapshot, current, edits, "fact", I18n.T("近期事实", "Recent facts"), fact, 24);
            if (edits.ObjVal.Count == 0) return null;
            string hash = current.GetString("contentHash");
            if (hash.Length == 0) throw new IOException(I18n.T("未能核对当前记忆版本，已取消写入。", "Couldn’t verify the latest memory. Nothing was written."));
            return JsonValue.Object().Set("botId", botId).Set("expectedHash", hash).Set("segments", edits);
        }
    }
}
