using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CapyCursor
{
    // 按需加载系统文字识别组件。未安装语言时留在本机，不把图片自动转给模型。
    internal static class LocalOcr
    {
        static Type Runtime(string name)
        {
            return Type.GetType("Windows." + name + ", Windows.Foundation, ContentType=WindowsRuntime", true);
        }

        static object AwaitResult(object operation)
        {
            Assembly bridge = Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            foreach (MethodInfo m in bridge.GetType("System.WindowsRuntimeSystemExtensions", true).GetMethods())
            {
                if (m.Name != "AsTask" || m.GetGenericArguments().Length != 1 || m.GetParameters().Length != 1 ||
                    !m.GetParameters()[0].ParameterType.Name.StartsWith("IAsyncOperation" + (char)96)) continue;
                MethodInfo method = m.MakeGenericMethod(Runtime("Media.Ocr.OcrResult"));
                Task task = (Task)method.Invoke(null, new object[] { operation });
                task.Wait();
                return method.ReturnType.GetProperty("Result").GetValue(task, null);
            }
            throw new NotSupportedException();
        }

        internal static string Read(byte[] png)
        {
            if (png == null || png.Length < 12) return "";
            using (MemoryStream input = new MemoryStream(png, false))
            using (Image original = Image.FromStream(input))
            {
                int w = original.Width, h = original.Height;
                if (w < 1 || h < 1 || (long)w * h > 16000000) throw new ArgumentException(I18n.T("图片尺寸超出范围", "Image dimensions out of range"));
                Type ocr = Runtime("Media.Ocr.OcrEngine");
                object engine = ocr.GetMethod("TryCreateFromUserProfileLanguages").Invoke(null, null);
                if (engine == null)
                {
                    foreach (object lang in (System.Collections.IEnumerable)ocr.GetProperty("AvailableRecognizerLanguages").GetValue(null, null))
                    {
                        engine = ocr.GetMethod("TryCreateFromLanguage").Invoke(null, new object[] { lang });
                        if (engine != null) break;
                    }
                }
                if (engine == null) throw new NotSupportedException();
                byte[] pixels = new byte[checked(w * h * 4)];
                using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.DrawImage(original, new Rectangle(0, 0, w, h));
                    }
                    BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, bmp.PixelFormat);
                    try { Marshal.Copy(data.Scan0, pixels, 0, pixels.Length); }
                    finally { bmp.UnlockBits(data); }
                }
                object buffer = Runtime("Security.Cryptography.CryptographicBuffer").GetMethod("CreateFromByteArray")
                    .Invoke(null, new object[] { pixels });
                Type type = Runtime("Graphics.Imaging.SoftwareBitmap");
                MethodInfo create = Array.Find(type.GetMethods(), delegate(MethodInfo m) {
                    return m.Name == "CreateCopyFromBuffer" && m.GetParameters().Length == 4;
                });
                object format = Enum.Parse(Runtime("Graphics.Imaging.BitmapPixelFormat"), "Bgra8");
                using (IDisposable bitmap = (IDisposable)create.Invoke(null, new object[] { buffer, format, w, h }))
                {
                    object result = AwaitResult(ocr.GetMethod("RecognizeAsync").Invoke(engine, new object[] { bitmap }));
                    StringBuilder text = new StringBuilder();
                    foreach (object line in (System.Collections.IEnumerable)Runtime("Media.Ocr.OcrResult").GetProperty("Lines").GetValue(result, null))
                    {
                        string words = (string)Runtime("Media.Ocr.OcrLine").GetProperty("Text").GetValue(line, null);
                        if (text.Length > 0) text.AppendLine();
                        text.Append(Regex.Replace(words, @"(?<=[\u3400-\u9fff，。！？]) +(?=[\u3400-\u9fff，。！？])", ""));
                    }
                    return text.ToString().Trim();
                }
            }
        }
    }
}
