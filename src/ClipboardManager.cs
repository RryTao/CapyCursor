using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed class ClipItem
    {
        public string Id;
        public bool IsImage;
        public string Text;
        public byte[] ImagePngBytes; // Compact scaled PNG (< ~70 KB each, max 5 kept in RAM)
        public int ImageWidth;
        public int ImageHeight;
        public bool Pinned;
        public DateTime Time;

        public string PreviewTitle()
        {
            if (IsImage)
                return string.Format(I18n.T("[图片 {0}x{1}]", "[Image {0}x{1}]"), ImageWidth, ImageHeight);
            if (string.IsNullOrEmpty(Text)) return "";

            // Single-pass bounded scan: never copies/allocates full 20 KB clipboard strings just for a 68-char preview.
            StringBuilder sb = new StringBuilder(70);
            bool prevSpace = true;
            int len = Text.Length;
            for (int i = 0; i < len; i++)
            {
                char c = Text[i];
                bool isWs = c == '\r' || c == '\n' || c == '\t' || c == ' ';
                if (isWs)
                {
                    if (!prevSpace) { sb.Append(' '); prevSpace = true; }
                    continue;
                }
                if (sb.Length >= 68) { sb.Length = 67; sb.Append('…'); return sb.ToString(); }
                sb.Append(c);
                prevSpace = false;
            }
            while (sb.Length > 0 && sb[sb.Length - 1] == ' ') sb.Length--;
            return sb.ToString();
        }
    }

    // Event-driven zero-CPU Windows Clipboard History manager (WM_CLIPBOARDUPDATE).
    // Keeps latest 40 text entries + up to 5 compressed images, supports pin, search, instant paste, and AI handoff.
    internal sealed partial class ClipboardManager
    {
        public const int MaxTextItems = 40;
        public const int MaxImageItems = 5;
        const string StoreFileHeader = "# capy-clipboard-v1";

        [DllImport("user32.dll", SetLastError = true)] public static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public const int WM_CLIPBOARDUPDATE = 0x031D;

        readonly List<ClipItem> items = new List<ClipItem>();
        uint ownWrite;
        public bool Recording = true;
        public bool ClearOnExit;
        public Func<bool> IsSuspended;
        public event Action<string> Notice;
        public event Action PreferencesChanged;

        public void ChangeRecording(bool enabled, bool clearOnExit)
        {
            Recording = enabled;
            ClearOnExit = clearOnExit;
            if (PreferencesChanged != null) PreferencesChanged();
        }

        internal void Notify(string text)
        {
            if (Notice != null) Notice(text);
        }

        int suppressDepth;

        public event Action Changed;
        public IList<ClipItem> Items { get { return items; } }

        static string StorePath
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "clipboard.dat");
            }
        }

        public void Load()
        {
            items.Clear();
            List<ClipItem> loaded = new List<ClipItem>();
            if (!TryLoadFromFile(StorePath, loaded))
            {
                loaded.Clear();
                TryLoadFromFile(AtomicFile.BackupPath(StorePath), loaded);
            }
            items.AddRange(loaded);
            SortItems();
        }

        static bool TryLoadFromFile(string filePath, List<ClipItem> target)
        {
            string[] lines;
            if (!AtomicFile.TryReadNonEmptyLines(filePath, out lines)) return false;

            bool sawHeader = false;
            int nonEmptyLines = 0;
            int validItems = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                nonEmptyLines++;
                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    if (string.Equals(line.Trim(), StoreFileHeader, StringComparison.Ordinal))
                        sawHeader = true;
                    continue;
                }
                string[] parts = line.Split('\t');
                if (parts.Length < 4) continue;
                try
                {
                    string txt = Encoding.UTF8.GetString(Convert.FromBase64String(parts[3]));
                    if (string.IsNullOrEmpty(txt)) continue;
                    long ticks;
                    target.Add(new ClipItem
                    {
                        Id = parts[0],
                        Pinned = parts[1] == "1",
                        Time = long.TryParse(parts[2], out ticks) ? new DateTime(ticks) : DateTime.Now,
                        Text = txt,
                        IsImage = false
                    });
                    validItems++;
                }
                catch { }
            }
            if (nonEmptyLines == 0) return false;
            return sawHeader || validItems > 0;
        }

        public void Save(bool clearUnpinned)
        {
            SaveHistory(clearUnpinned, clearUnpinned);
        }

        void SaveHistory(bool clearUnpinned, bool removeFromBackup)
        {
            try
            {
                StringBuilder sb = new StringBuilder(512);
                sb.AppendLine(StoreFileHeader);
                for (int i = 0; i < items.Count; i++)
                {
                    ClipItem it = items[i];
                    if (it.IsImage || (clearUnpinned && !it.Pinned)) continue;
                    sb.Append(it.Id);
                    sb.Append(it.Pinned ? "\t1\t" : "\t0\t");
                    sb.Append(it.Time.Ticks);
                    sb.Append('\t');
                    sb.AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(it.Text ?? "")));
                }
                string content = sb.ToString();
                // 用户明确删除时，恢复副本中也不能留有被删除的项。
                if (removeFromBackup) AtomicFile.WriteAllTextAtomic(AtomicFile.BackupPath(StorePath), content, false);
                AtomicFile.WriteAllTextAtomic(StorePath, content, !removeFromBackup);
            }
            catch { Notify(I18n.T("剪贴板历史未能完整保存，请检查本地文件权限和磁盘空间", "Could not save clipboard history. Check file access and storage.")); }
        }

        public void SuppressCapture(bool on)
        {
            if (on) suppressDepth++;
            else if (suppressDepth > 0) suppressDepth--;
        }

        public void OnClipboardUpdated()
        {
            if (!Recording || suppressDepth > 0 || (IsSuspended != null && IsSuspended())) return;
            if (ownWrite != 0 && ownWrite == SequenceNumber) return;

            try
            {
                IDataObject data = Clipboard.GetDataObject();
                if (data == null || ExcludedFromHistory(data)) return;
                if (Clipboard.ContainsText())
                {
                    string txt = Clipboard.GetText();
                    if (txt.Length > 200000) { Notify(I18n.T("这段文字超过 20 万字，未加入历史，仍可直接粘贴", "Over 200,000 characters. Skipped history. You can still paste.")); return; }
                    if (!string.IsNullOrWhiteSpace(txt)) AddTextItem(txt);
                }
                else if (Clipboard.ContainsImage())
                {
                    using (Image img = Clipboard.GetImage())
                    {
                        if (img != null && img.Width > 4 && img.Height > 4)
                            AddImageItem(img);
                    }
                }
            }
            catch { }
        }

        public void AddTextItem(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            bool wasPinned = false;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (!items[i].IsImage && string.Equals(items[i].Text, text, StringComparison.Ordinal))
                {
                    wasPinned = items[i].Pinned;
                    items.RemoveAt(i);
                    break;
                }
            }

            items.Insert(0, new ClipItem
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                IsImage = false,
                Text = text,
                Pinned = wasPinned,
                Time = DateTime.Now
            });

            EnforceLimits();
            SortItems();
            Save(false);
            if (Changed != null) Changed();
        }

        public void AddImageItem(Image source)
        {
            if (source == null) return;
            byte[] png = null;
            if ((long)source.Width * source.Height <= 16000000L)
            {
                try
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        source.Save(ms, ImageFormat.Png);
                        if (ms.Length <= 20 * 1024 * 1024) png = ms.ToArray();
                    }
                }
                catch { }
            }
            if (png == null || png.Length == 0) { Notify(I18n.T("未能保留完整图片，已跳过历史记录，仍可直接粘贴", "Image skipped in history. You can still paste.")); return; }

            items.Insert(0, new ClipItem
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                IsImage = true,
                ImagePngBytes = png,
                ImageWidth = source.Width,
                ImageHeight = source.Height,
                Pinned = false,
                Time = DateTime.Now
            });

            EnforceLimits();
            SortItems();
            if (Changed != null) Changed();
        }

        internal const int ScreenshotLimit = 1600;

        internal static Size FitImageSize(Size source, int maxSide)
        {
            double ratio = Math.Min(1.0, maxSide / (double)Math.Max(source.Width, source.Height));
            return new Size(Math.Max(1, (int)Math.Round(source.Width * ratio)), Math.Max(1, (int)Math.Round(source.Height * ratio)));
        }

        public static byte[] CompressImageToPng(Image img, int maxSide)
        {
            try
            {
                Size size = FitImageSize(img.Size, maxSide);
                int w = size.Width, h = size.Height;
                using (Bitmap scaled = new Bitmap(w, h, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(scaled))
                    {
                        g.Clear(Color.White);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, new Rectangle(0, 0, w, h), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel);
                    }
                    using (MemoryStream ms = new MemoryStream())
                    {
                        scaled.Save(ms, ImageFormat.Png);
                        return ms.ToArray();
                    }
                }
            }
            catch { return null; }
        }

        void EnforceLimits()
        {
            int textCount = 0;
            int imgCount = 0;
            for (int i = 0; i < items.Count; )
            {
                ClipItem it = items[i];
                if (it.Pinned) { i++; continue; }
                if (it.IsImage)
                {
                    if (++imgCount > MaxImageItems) { items.RemoveAt(i); continue; }
                }
                else
                {
                    if (++textCount > MaxTextItems) { items.RemoveAt(i); continue; }
                }
                i++;
            }
        }

        void SortItems()
        {
            items.Sort(delegate(ClipItem a, ClipItem b)
            {
                if (a.Pinned != b.Pinned) return a.Pinned ? -1 : 1;
                return b.Time.CompareTo(a.Time);
            });
        }

        public void TogglePin(string id)
        {
            bool found = false;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id != id) continue;
                if (!items[i].Pinned && items[i].IsImage &&
                    items.FindAll(delegate(ClipItem t) { return t.IsImage && t.Pinned; }).Count >= MaxImageItems)
                { Notify(I18n.T("最多临时置顶 5 张图，请先取消一张", "Unpin one image first. Up to five images can be pinned.")); return; }
                items[i].Pinned = !items[i].Pinned;
                if (!items[i].Pinned) items[i].Time = DateTime.Now;
                found = true;
                break;
            }
            if (!found) return;
            SortItems();
            EnforceLimits();
            Save(false);
            if (Changed != null) Changed();
        }

        public void Remove(string id)
        {
            bool removed = false;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id == id) { items.RemoveAt(i); removed = true; break; }
            }
            if (!removed) return;
            SaveHistory(false, true);
            if (Changed != null) Changed();
        }

        public void ClearUnpinned()
        {
            bool removed = false;
            for (int i = items.Count - 1; i >= 0; i--)
                if (!items[i].Pinned) { items.RemoveAt(i); removed = true; }
            // 老版本的恢复文件可能仍有已清空的记录，显式清理时一并更新。
            SaveHistory(false, true);
            if (removed && Changed != null) Changed();
        }

        public void ClearAll()
        {
            items.Clear();
            SaveHistory(false, true);
            if (Changed != null) Changed();
        }

        public List<ClipItem> Search(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return new List<ClipItem>(items);
            string kw = keyword.Trim();
            bool matchImage = "图片".IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                              "image".IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0;
            List<ClipItem> res = new List<ClipItem>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                ClipItem it = items[i];
                if (!it.IsImage && it.Text != null && it.Text.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    res.Add(it);
                else if (it.IsImage && matchImage)
                    res.Add(it);
            }
            return res;
        }

        public bool PutOnSystemClipboard(ClipItem item)
        {
            if (item == null) return false;
            try
            {
                if (item.IsImage && item.ImagePngBytes != null)
                {
                    using (MemoryStream ms = new MemoryStream(item.ImagePngBytes))
                    using (Image img = Image.FromStream(ms))
                        Clipboard.SetImage(img);
                }
                else if (!string.IsNullOrEmpty(item.Text))
                {
                    Clipboard.SetText(item.Text);
                }
                else return false;
                ownWrite = SequenceNumber;
                return true;
            }
            catch
            {
                Notify(I18n.T("剪贴板正忙，未粘贴，请稍后重试", "Clipboard busy. Try pasting again."));
                return false;
            }
        }

        public static void SendCtrlKey(byte vk)
        {
            keybd_event(0x12, 0, 0x0002, UIntPtr.Zero); // Alt up
            keybd_event(0x11, 0, 0, UIntPtr.Zero);      // Ctrl down
            keybd_event(vk, 0, 0, UIntPtr.Zero);        // Key down
            keybd_event(vk, 0, 0x0002, UIntPtr.Zero);   // Key up
            keybd_event(0x11, 0, 0x0002, UIntPtr.Zero); // Ctrl up
        }
    }
}
