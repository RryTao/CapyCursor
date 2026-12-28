using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class ClipboardManager
    {
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        static uint SequenceNumber
        {
            get
            {
#if INCLUDE_VERIFY
                return Clipboard.Sequence;
#else
                return GetClipboardSequenceNumber();
#endif
            }
        }

        // 只在输入框收到用户的粘贴操作时取附件。带有文本的网页、表格仍使用系统的文本粘贴。
        internal sealed class PastedAttachment
        {
            internal string[] Files;
            internal string Text;
            internal byte[] ImagePng;
            internal Size ImageSize;
            internal string Error;
        }

        internal static PastedAttachment ReadAttachment(KeyEventArgs key)
        {
            if (key.KeyData != (Keys.Control | Keys.V) && key.KeyData != (Keys.Shift | Keys.Insert)) return null;
            PastedAttachment result = new PastedAttachment();
            try
            {
                uint start = SequenceNumber;
                IDataObject data = Clipboard.GetDataObject();
                if (data == null) return null;
                if (data.GetDataPresent(DataFormats.FileDrop, false))
                {
                    result.Files = data.GetData(DataFormats.FileDrop, false) as string[];
                    if (result.Files == null || result.Files.Length == 0) result.Error = I18n.T("未读到文件，请拖入文件或按 Ctrl+O 选择", "Drop files or press Ctrl+O to select them.");
                }
                else
                {
                    if (data.GetDataPresent(DataFormats.UnicodeText) || data.GetDataPresent(DataFormats.Text)) return null;
                    if (data.GetDataPresent(DataFormats.Bitmap))
                    {
                        using (Image image = Clipboard.GetImage()) PreparePicture(result, image);
                    }
                    else if (data.GetDataPresent("PNG", false))
                    {
                        PreparePng(result, data);
                    }
                    else return null;
                }
                if (start != SequenceNumber) result.Error = I18n.T("剪贴板内容已变化，请重新粘贴", "Clipboard changed. Paste again.");
            }
            catch { result.Error = I18n.T("暂时无法读取剪贴板，请重试或拖入文件", "Cannot read the clipboard. Retry or drop a file."); }
            key.Handled = key.SuppressKeyPress = true;
            return result;
        }

        static void PreparePng(PastedAttachment result, IDataObject data)
        {
            object payload = data.GetData("PNG", false);
            MemoryStream stream = payload as MemoryStream;
            byte[] bytes = stream == null ? payload as byte[] : stream.Length > 20 * 1024 * 1024 ? null : stream.ToArray();
            if (bytes == null || bytes.Length > 20 * 1024 * 1024 || bytes.Length < 24 ||
                bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71)
                result.Error = I18n.T("图片过大或格式不正确，试试框选截图", "Image too large or invalid. Try a snip.");
            else
            {
                using (MemoryStream input = new MemoryStream(bytes, false))
                using (Image image = Image.FromStream(input, false, false)) PreparePicture(result, image);
            }
        }

        // 拖动中只询问格式。松手后才读取一次内容，不碰系统剪贴板。
        internal static bool AcceptsDrop(DragEventArgs e)
        {
            if (e == null || e.Data == null || (e.AllowedEffect & DragDropEffects.Copy) == 0) return false;
            IDataObject data = e.Data;
            try
            {
                return data.GetDataPresent(DataFormats.FileDrop) || data.GetDataPresent(DataFormats.UnicodeText)
                    || data.GetDataPresent(DataFormats.Text) || data.GetDataPresent(DataFormats.Bitmap)
                    || data.GetDataPresent("PNG", false);
            }
            catch { return false; }
        }

        internal static PastedAttachment ReadDrop(DragEventArgs e)
        {
            if (!AcceptsDrop(e)) return null;
            PastedAttachment item = new PastedAttachment();
            IDataObject data = e.Data;
            try
            {
                if (data.GetDataPresent(DataFormats.FileDrop))
                    item.Files = data.GetData(DataFormats.FileDrop) as string[];
                if (item.Files != null && item.Files.Length > 0) return item;
                item.Files = null;
                if (data.GetDataPresent(DataFormats.UnicodeText)) item.Text = data.GetData(DataFormats.UnicodeText) as string;
                if (string.IsNullOrWhiteSpace(item.Text) && data.GetDataPresent(DataFormats.Text))
                    item.Text = data.GetData(DataFormats.Text) as string;
                if (!string.IsNullOrWhiteSpace(item.Text)) return item;
                if (data.GetDataPresent(DataFormats.Bitmap))
                    PreparePicture(item, data.GetData(DataFormats.Bitmap) as Image);
                else if (data.GetDataPresent("PNG", false)) PreparePng(item, data);
                else return null;
            }
            catch { item.Error = I18n.T("暂时无法读取拖入内容，请重试或框选截图", "Could not read that item. Retry or take a snip."); }
            return item;
        }

        static void PreparePicture(PastedAttachment result, Image image)
        {
            if (image == null || (long)image.Width * image.Height > 16000000L)
            { result.Error = I18n.T("无法读取图片或尺寸过大，试试框选截图", "Cannot read this image. Try a smaller snip."); return; }
            result.ImagePng = CompressImageToPng(image, ScreenshotLimit);
            result.ImageSize = FitImageSize(image.Size, ScreenshotLimit);
            if (result.ImagePng == null) result.Error = I18n.T("图片转换失败，试试框选截图", "Could not convert this image. Try a snip.");
        }

        static bool ExcludedFromHistory(IDataObject data)
        {
            if (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", false)) return true;
            if (!data.GetDataPresent("CanIncludeInClipboardHistory", false)) return false;
            object flag = data.GetData("CanIncludeInClipboardHistory", false);
            MemoryStream stream = flag as MemoryStream;
            byte[] bytes = stream == null ? flag as byte[] : stream.ToArray();
            return bytes == null || bytes.Length < 4 || BitConverter.ToInt32(bytes, 0) == 0;
        }

        // 复制前读取原有数据，避免在 Ctrl+C 覆盖后再从旧的延迟渲染对象读取。
        internal sealed class SelectionSnapshot : IDisposable
        {
            readonly uint before = SequenceNumber;
            readonly DataObject saved = new DataObject();
            readonly List<IDisposable> resources = new List<IDisposable>();
            bool empty;
            public bool HasChanged { get { return before != SequenceNumber; } }

            public bool Capture()
            {
                try
                {
                    IDataObject prior = Clipboard.GetDataObject();
                    string[] formats = prior == null ? new string[0] : prior.GetFormats(false);
                    empty = formats.Length == 0;
                    foreach (string name in formats)
                    {
                        // 不读取或反序列化其他应用的私有格式，无法完整保存时直接跳过划词。
                        if (name != DataFormats.Text && name != DataFormats.UnicodeText &&
                            name != DataFormats.OemText && name != DataFormats.Locale &&
                            name != DataFormats.Rtf && name != DataFormats.Html &&
                            name != DataFormats.CommaSeparatedValue && name != DataFormats.FileDrop &&
                            name != DataFormats.Bitmap && name != DataFormats.Dib &&
                            name != "PNG" && name != "Preferred DropEffect" &&
                            name != "FileName" && name != "FileNameW") return false;
                        object item = prior.GetData(name, false);
                        if (item is Image) item = ((Image)item).Clone();
                        else if (item is MemoryStream) item = new MemoryStream(((MemoryStream)item).ToArray());
                        else if (item is byte[]) item = ((byte[])item).Clone();
                        else if (item is string[]) item = ((string[])item).Clone();
                        else if (!(item is string) && !(item is int)) return false;
                        if (item is IDisposable) resources.Add((IDisposable)item);
                        saved.SetData(name, false, item);
                    }
                    return !HasChanged;
                }
                catch { return false; }
            }

            public void Restore()
            {
                if (empty) Clipboard.Clear();
                else Clipboard.SetDataObject(saved, true);
            }

            public void Dispose()
            {
                foreach (IDisposable item in resources) item.Dispose();
                resources.Clear();
            }
        }

        bool copying;
        public void ReadSelection(Action<string> onSelected)
        {
            if (copying || (IsSuspended != null && IsSuspended())) return;
            IntPtr target = Win32Ui.GetForegroundWindowHandle();
            SelectionSnapshot prior = new SelectionSnapshot();
            if (target == IntPtr.Zero || !prior.Capture() || target != Win32Ui.GetForegroundWindowHandle())
            {
                prior.Dispose();
                Notify(I18n.T("无法安全保留当前剪贴板，请手动复制选中文字再粘贴", "Cannot restore this clipboard format. Copy and paste manually."));
                return;
            }
            copying = true;
            SuppressCapture(true);
            Timer wait = new Timer { Interval = 150 };
            int attempts = 0;
            wait.Tick += delegate
            {
                bool sameTarget = target == Win32Ui.GetForegroundWindowHandle();
                bool suspended = IsSuspended != null && IsSuspended();
                if (!prior.HasChanged && !suspended && sameTarget && ++attempts < 3) return;
                wait.Stop();
                wait.Dispose();
                string text = "";
                try
                {
                    if (!sameTarget || !prior.HasChanged) { Notify(I18n.T("未取得选中文字，请重新选择后再试", "Could not read the text. Select it again.")); return; }
                    uint sourceProcess, ownerProcess;
                    GetWindowThreadProcessId(target, out sourceProcess);
                    GetWindowThreadProcessId(GetClipboardOwner(), out ownerProcess);
                    if (sourceProcess == 0 || sourceProcess != ownerProcess)
                    { Notify(I18n.T("剪贴板来源已变，已取消划词", "Clipboard source changed. Selection canceled.")); return; }
                    uint copied = SequenceNumber;
                    if (!suspended && Clipboard.ContainsText()) text = Clipboard.GetText();
                    if (copied != SequenceNumber || target != Win32Ui.GetForegroundWindowHandle()) return;
                    prior.Restore();
                    ownWrite = SequenceNumber;
                }
                catch { Notify(I18n.T("读取或恢复剪贴板失败，请检查复制内容", "Check your clipboard. It could not be read or restored.")); return; }
                finally
                {
                    prior.Dispose();
                    SuppressCapture(false);
                    copying = false;
                }
                if (suspended) return;
                if (string.IsNullOrWhiteSpace(text)) Notify(I18n.T("请先选中需要处理的文字", "Select text first."));
                else onSelected(text);
            };
            SendCtrlKey((byte)Keys.C);
            wait.Start();
        }

        public void PasteTo(IntPtr target, Form popup)
        {
            uint written = SequenceNumber;
            if (target == IntPtr.Zero || target == popup.Handle)
            { Notify(I18n.T("已复制，请切换到目标窗口后按 Ctrl+V", "Copied. Press Ctrl+V in the destination window.")); return; }
            popup.Hide();
            Win32Ui.TrySetForegroundWindow(target);
            Timer timer = new Timer { Interval = 100 };
            timer.Tick += delegate
            {
                timer.Stop();
                timer.Dispose();
                if (popup.IsDisposed || popup.Visible || (IsSuspended != null && IsSuspended())) return;
                if (written == 0 || written != SequenceNumber) { Notify(I18n.T("复制内容已变化，已取消自动粘贴", "Clipboard changed. Auto-paste canceled.")); return; }
                if (Win32Ui.GetForegroundWindowHandle() != target)
                { Notify(I18n.T("已复制，原窗口未激活，请手动粘贴", "Copied. Return to the original window to paste.")); return; }
                SendCtrlKey((byte)Keys.V);
            };
            timer.Start();
        }
    }
}
