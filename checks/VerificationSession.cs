using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed class VerificationSession : IDisposable
    {
        public static readonly string Root = Path.Combine(Path.GetTempPath(), "CapyVerify-" + Guid.NewGuid().ToString("N"));

        public VerificationSession() { Directory.CreateDirectory(Root); }

        public void Dispose()
        {
            Clipboard.Clear();
            try { Directory.Delete(Root, true); }
            catch (Exception ex) { Console.WriteLine("[WARN] 未能清理自检临时文件 " + ex.Message); }
        }
    }

    // 仅自检程序编译此类。所有剪贴板交互都在进程内完成，不覆盖用户刚复制的内容。
    internal static class Clipboard
    {
        public static uint Sequence { get; private set; }
        static IDataObject valueData = new DataObject();
        static IDataObject data
        {
            get { return valueData; }
            set { valueData = value; Sequence++; }
        }
        public static IDataObject GetDataObject() { return data; }
        public static void SetDataObject(object value, bool copy)
        {
            if (value is string) SetText((string)value);
            else data = (IDataObject)value;
        }
        public static bool ContainsText() { return data.GetDataPresent(DataFormats.UnicodeText); }
        public static string GetText() { return data.GetData(DataFormats.UnicodeText) as string ?? ""; }
        public static void SetText(string text, TextDataFormat format = TextDataFormat.UnicodeText)
        { data = new DataObject(DataFormats.UnicodeText, text); }
        public static bool ContainsImage() { return data.GetDataPresent(DataFormats.Bitmap); }
        public static Image GetImage()
        {
            Image image = data.GetData(DataFormats.Bitmap) as Image;
            return image == null ? null : (Image)image.Clone();
        }
        public static void SetImage(Image image) { data = new DataObject(DataFormats.Bitmap, image.Clone()); }
        public static void Clear() { data = new DataObject(); }
    }
}
