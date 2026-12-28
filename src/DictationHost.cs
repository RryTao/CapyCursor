using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class DesktopPet
    {
        [StructLayout(LayoutKind.Sequential)]
        struct FocusInfo
        {
            internal int Size, Flags;
            internal IntPtr Active, Focus, Capture, Menu, Move, Caret;
            internal RECT CaretBox;
        }
        [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref FocusInfo info);

        DictationStrip dictation;
        int dictationSession = -1;
        int spokenMode;
        bool? fillPreference;
        static string WindowClass(IntPtr hwnd)
        {
            StringBuilder name = new StringBuilder(160);
            GetClassName(hwnd, name, name.Capacity);
            return name.ToString();
        }
        static bool DesktopOrConsole(string name)
        {
            return name == "WorkerW" || name == "Progman" || name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd" ||
                name == "ConsoleWindowClass" || name == "CASCADIA_HOSTING_WINDOW_CLASS" || name == "PseudoConsoleWindow";
        }
        static bool NativeEditor(string name)
        {
            return name.Equals("Edit", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("WindowsForms10.EDIT.", StringComparison.OrdinalIgnoreCase);
        }
        static bool ProtectedEditor(IntPtr hwnd, string name)
        {
            // ES_PASSWORD、ES_READONLY。无需读取原应用的文本或剪贴板。
            return NativeEditor(name) && (GetWindowLongPtrSafe(hwnd, -16).ToInt64() & 0x820) != 0;
        }
        static bool CaptureFocus(IntPtr window, uint thread, out FocusInfo info)
        {
            info = new FocusInfo { Size = Marshal.SizeOf(typeof(FocusInfo)) };
            return thread != 0 && GetGUIThreadInfo(thread, ref info) && info.Active == window &&
                info.Focus != IntPtr.Zero && info.Menu == IntPtr.Zero && info.Move == IntPtr.Zero;
        }

        bool TryDictate()
        {
            if (bossHidden || shuttingDown) return false;
            IntPtr window = clipboard.PasteTarget();
            if (window == IntPtr.Zero || window == GetDesktopWindow() || window == GetShellWindow()) return false;
            uint pid;
            uint thread = GetWindowThreadProcessId(window, out pid);
            if (pid == GetCurrentProcessId() || pid == 0) return false;
            string app = WindowClass(window);
            FocusInfo origin;
            if (DesktopOrConsole(app) || !CaptureFocus(window, thread, out origin)) return false;
            string cls = WindowClass(origin.Focus);
            if (ProtectedEditor(origin.Focus, cls))
            {
                ShowFloatingStatus(I18n.T("当前是密码或只读输入框，未启动听写", "Dictation is off in password and read-only fields."));
                return true;
            }
            bool native = NativeEditor(cls);
            if (!native && (app == "CabinetWClass" || app == "ExploreWClass" || cls == "SysListView32")) return false;
            if (!ForegroundCoverage().IsEmpty) return true;
            Func<bool> same = delegate
            {
                FocusInfo latest;
                uint current;
                return !bossHidden && !shuttingDown && GetWindowThreadProcessId(window, out current) == thread && current == pid &&
                    CaptureFocus(window, thread, out latest) && latest.Focus == origin.Focus && WindowClass(latest.Focus) == cls &&
                    !ProtectedEditor(latest.Focus, cls) && ForegroundCoverage().IsEmpty &&
                    (dictation == null || !dictation.Direct || origin.Caret == IntPtr.Zero ||
                        (origin.Caret == latest.Caret && latest.CaretBox.Left == origin.CaretBox.Left && latest.CaretBox.Top == origin.CaretBox.Top));
            };
            StartDictation(window, native && origin.Caret == origin.Focus, same);
            return true;
        }

        void StartDictation(IntPtr window, bool direct, Func<bool> same)
        {
            DictationStrip strip = new DictationStrip(clipboard, window, WarmPalette.CreateForMode(settings.ThemeMode),
                DetectDpi(Cursor.Position), same);
            dictation = strip;
            strip.Mode = spokenMode;
            strip.Direct = direct && (fillPreference ?? true);
            bool initial = strip.Direct;
            strip.HandleCreated += delegate { ApplyFormStealth(strip); };
            strip.StopInput = delegate { if (voiceEngine.IsListening) voiceEngine.FinishDictation(); };
            strip.ToAssistant = delegate(string text)
            {
                if (bossHidden || shuttingDown) return;
                AiPopupWindow f = EnsureAiWindow();
                f.OpenForLeader(hiveEngine.ActiveBotId);
                f.OnVoiceFinal(text, false);
            };
            strip.FormClosed += delegate
            {
                if (dictation != strip) return;
                dictation = null;
                spokenMode = strip.Mode;
                if (direct && initial != strip.Direct) fillPreference = strip.Direct;
                if (!strip.Ready && !shuttingDown && dictationSession == voiceEngine.ListeningGeneration)
                    voiceEngine.CancelListening();
                dictationSession = -1;
            };
            if (!voiceEngine.StartListening())
            {
                dictation = null;
                strip.Dispose();
                return;
            }
            dictationSession = voiceEngine.ListeningGeneration;
            strip.Show();
        }

        bool Dictating(int generation)
        {
            return dictation != null && !dictation.IsDisposed && dictationSession == generation;
        }
        void CloseDictation()
        {
            if (dictation != null && !dictation.IsDisposed) dictation.Close();
        }
    }
}
