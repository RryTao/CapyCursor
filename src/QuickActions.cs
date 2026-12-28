using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CapyCursor
{
    // 只保存四个划词位置的定义，不写入用户选中的原文。
    internal sealed class QuickActions
    {
        readonly string[] names = new string[4], prompts = new string[4];
        readonly string path = Path.Combine(AppStorage.LocalRoot, "CapyCursor", "quick-actions.dat");
        internal QuickActions()
        {
            if (!File.Exists(path)) return;
            try
            {
                foreach (string row in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string[] parts = row.Split('\t');
                    int i;
                    if (parts.Length != 3 || !int.TryParse(parts[0], out i) || i < 0 || i >= 4) continue;
                    try
                    {
                        string name = Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
                        string prompt = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
                        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(prompt))
                        { names[i] = name; prompts[i] = prompt; }
                    }
                    catch (FormatException) { }
                }
            }
            catch (IOException) { readFailed = true; }
            catch (UnauthorizedAccessException) { readFailed = true; }
        }
        readonly bool readFailed;
        internal string Caption(int i, string standard) { return names[i] ?? standard; }
        internal string Instruction(int i) { return prompts[i]; }
        static bool FitsCaption(string value)
        {
            int width = 0;
            foreach (char c in value) width += c <= 127 ? 1 : 2;
            return width <= 12;
        }
        internal void Save(int i, string caption, string body)
        {
            if (readFailed) throw new IOException(I18n.T("暂时读不到原设置", "Could not read previous settings."));
            if (i < 0 || i > 3) throw new ArgumentOutOfRangeException("i");
            if (caption != null && (string.IsNullOrWhiteSpace(body) || string.IsNullOrWhiteSpace(caption) ||
                !FitsCaption(caption.Trim()) || body.Length > 2000)) throw new ArgumentException(I18n.T("请核对动作名称和指令", "Check the action name and prompt."));
            string title = caption == null ? null : caption.Trim();
            string prompt = caption == null ? null : body.Trim();
            StringBuilder content = new StringBuilder();
            for (int k = 0; k < 4; k++)
            {
                string name = k == i ? title : names[k], text = k == i ? prompt : prompts[k];
                if (string.IsNullOrEmpty(name)) continue;
                content.Append(k).Append('\t').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(name)))
                    .Append('\t').AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(text)));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AtomicFile.WriteAllTextAtomic(path, content.ToString(), false);
            names[i] = title; prompts[i] = prompt;
        }
    }

    internal sealed class ClipBatch
    {
        readonly List<ClipItem> selected = new List<ClipItem>();
        internal int Count { get { return selected.Count; } }
        internal void Clear() { selected.Clear(); }
        internal int Position(string id) { return selected.FindIndex(delegate(ClipItem i) { return i.Id == id; }) + 1; }
        internal void Toggle(ClipItem value)
        {
            if (value == null || value.IsImage || string.IsNullOrEmpty(value.Text)) return;
            int pos = Position(value.Id);
            if (pos > 0) selected.RemoveAt(pos - 1);
            else selected.Add(value);
        }
        internal void Prune(IList<ClipItem> items)
        {
            selected.RemoveAll(delegate(ClipItem item) { return !items.Contains(item); });
        }
        internal string[] Texts
        {
            get { return selected.ConvertAll(delegate(ClipItem item) { return item.Text; }).ToArray(); }
        }
        internal string Combined { get { return string.Join("\r\n", Texts); } }
        internal static string TrimGaps(string text)
        {
            string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            return string.Join("\r\n", Array.FindAll(lines, delegate(string line) { return !string.IsNullOrWhiteSpace(line); }));
        }
    }
}
