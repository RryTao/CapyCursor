using System;
using System.Windows.Forms;

namespace CapyCursor
{
    // 全局组合键和窗口内操作分别处理，不让窗口里的数字键影响其他软件。
    internal struct HotkeyBinding
    {
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;

        public uint Modifiers;
        public Keys Key;

        public HotkeyBinding(uint mod, Keys key)
        {
            Modifiers = mod;
            Key = key;
        }

        public bool IsValid { get { return Key != Keys.None; } }

        public bool Matches(HotkeyBinding other)
        {
            return Key == other.Key && Modifiers == other.Modifiers;
        }

        internal bool MatchesMessage(IntPtr data)
        {
            long bits = data.ToInt64();
            return IsValid && (bits & 15) == Modifiers && ((bits >> 16) & 65535) == (int)Key;
        }

        public string ToDisplayString()
        {
            if (Key == Keys.None) return I18n.T("未设置", "Off");
            string s = "";
            if ((Modifiers & 8) != 0) s += "Win + ";
            if ((Modifiers & MOD_CONTROL) != 0) s += "Ctrl + ";
            if ((Modifiers & MOD_ALT) != 0) s += "Alt + ";
            if ((Modifiers & MOD_SHIFT) != 0) s += "Shift + ";
            return s + FormatKeyName(Key);
        }

        public string Serialize()
        {
            return ((int)Modifiers) + "," + ((int)Key);
        }

        public static HotkeyBinding Parse(string raw, HotkeyBinding fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            string[] parts = raw.Split(',');
            int m, k;
            if (parts.Length == 2 && int.TryParse(parts[0], out m) && int.TryParse(parts[1], out k))
            {
                if (k >= 0 && k <= 255 && m >= 0 && m <= 15)
                    return new HotkeyBinding((uint)m, (Keys)k);
            }
            return fallback;
        }

        public static bool TryFromKeyEvent(KeyEventArgs e, out HotkeyBinding binding)
        {
            binding = new HotkeyBinding(0, Keys.None);
            Keys k = e.KeyCode;
            // Ignore bare modifier keys while user is holding them down
            if (k == Keys.None || k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu ||
                k == Keys.LControlKey || k == Keys.RControlKey || k == Keys.LMenu || k == Keys.RMenu ||
                k == Keys.LShiftKey || k == Keys.RShiftKey ||
                k == Keys.LWin || k == Keys.RWin || k == Keys.Escape)
                return false;

            uint mod = 0;
            if (e.Control) mod |= MOD_CONTROL;
            if (e.Alt) mod |= MOD_ALT;
            if (e.Shift) mod |= MOD_SHIFT;

            // 单独的字母和 Shift 加字母都不能用作全局快捷键。
            bool isFuncKey = (k >= Keys.F1 && k <= Keys.F12);
            if ((mod == 0 || mod == MOD_SHIFT) && !isFuncKey) return false;
            // 不让全局按键截走日常编辑、输入和系统切换。
            if (mod == MOD_CONTROL && (k == Keys.C || k == Keys.V || k == Keys.X || k == Keys.A ||
                k == Keys.Z || k == Keys.Y || k == Keys.Insert || k == Keys.Back || k == Keys.Delete)) return false;
            if (mod == MOD_ALT && (k == Keys.Space || k == Keys.F4 || k == Keys.Tab)) return false;
            if (k == Keys.F12 || (e.Control && e.Alt && k == Keys.Delete)) return false;

            binding = new HotkeyBinding(mod, k);
            return true;
        }

        static string FormatKeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k == Keys.Oemtilde) return "`";
            if (k == Keys.Space) return "Space";
            // 同一个按键可有多个系统名称，界面统一用键帽上常见的写法。
            if (k == Keys.PageUp) return "PgUp";
            if (k == Keys.PageDown) return "PgDn";
            if (k == Keys.Enter) return "Enter";
            if (k == Keys.Back) return "Backspace";
            if (k == Keys.PrintScreen) return "PrtSc";
            if (k == Keys.CapsLock) return "Caps Lock";
            if (k == Keys.Scroll) return "Scroll Lock";
            return k.ToString();
        }
    }

    internal static class WindowKeys
    {
        // 数字只在助手窗口工作，旧的 Ctrl 组合继续可用。排除 AltGr 和多重修饰键。
        internal static int Number(Keys data, int limit)
        {
            Keys mods = data & Keys.Modifiers;
            int slot = (int)(data & Keys.KeyCode) - (int)Keys.D1;
            return (mods == Keys.Alt || mods == Keys.Control) && slot >= 0 && slot < limit ? slot : -1;
        }

        internal static bool IsLocal(Keys data)
        {
            return Number(data, 5) >= 0 || data == (Keys.Control | Keys.H) ||
                data == (Keys.Control | Keys.P) || data == (Keys.Control | Keys.N) ||
                data == (Keys.Control | Keys.O) || data == (Keys.Alt | Keys.O);
        }

        internal static bool PreviewActive(Control window)
        {
            return window.Controls["PictureInspector"] != null || window.Controls["FileListPreview"] != null;
        }

        internal static bool Repeat(Message message)
        {
            return (message.LParam.ToInt64() & 0x40000000) != 0;
        }
    }

    internal sealed class HotkeySet
    {
        public const int Count = 8;

        public const int IdStudio = 0;
        public const int IdClipboard = 1;
        public const int IdAskAi = 2;
        public const int IdSelectHelper = 3;
        public const int IdTranslate = 4;
        public const int IdSnipScreen = 5;
        public const int IdBossHide = 6;
        public const int IdVoice = 7;

        public readonly HotkeyBinding[] Bindings = new HotkeyBinding[Count];

        readonly bool[] unavailable = new bool[Count];

        public string Hint(int id)
        {
            return !Bindings[id].IsValid ? "" : unavailable[id] ? I18n.T("被占用", "In use") : Bindings[id].ToDisplayString();
        }

        internal string AvailableHint(int id)
        {
            return unavailable[id] ? "" : Hint(id);
        }

        internal void MarkRegistered(int id, bool registered)
        {
            unavailable[id] = Bindings[id].IsValid && !registered;
        }

        public HotkeySet()
        {
            ResetDefaults();
        }

        public void ResetDefaults()
        {
            Bindings[IdStudio] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.E);
            Bindings[IdClipboard] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.V);
            Bindings[IdAskAi] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.Q);
            Bindings[IdSelectHelper] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.W);
            Bindings[IdTranslate] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.T);
            Bindings[IdSnipScreen] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.S);
            Bindings[IdBossHide] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.H);
            Bindings[IdVoice] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.R);
        }

        internal static string Conflict(HotkeyBinding[] bindings, int changed)
        {
            for (int i = 0; i < Count; i++)
            {
                if (!bindings[i].IsValid || (changed >= 0 && changed != i)) continue;
                for (int j = 0; j < Count; j++)
                    if (j != i && bindings[i].Matches(bindings[j]))
                        return bindings[i].ToDisplayString() + I18n.T(" 已用于「", " already opens “") + ActionName(j, I18n.English ? 1 : 0) + I18n.T("」，请换一组", "”. Choose another shortcut.");
            }
            return "";
        }

        public static string ActionName(int idx, int lang)
        {
            switch (idx)
            {
                case IdStudio: return lang == 1 ? "Show or hide Studio" : "打开或收起工作台";
                case IdClipboard: return lang == 1 ? "Clipboard history" : "剪贴板历史";
                case IdAskAi: return lang == 1 ? "Quick ask" : "快捷提问";
                case IdSelectHelper: return lang == 1 ? "Ask about selected text" : "划词问助手";
                case IdTranslate: return lang == 1 ? "Translate selection" : "翻译选中文字";
                case IdSnipScreen: return lang == 1 ? "Take a screenshot" : "框选截图并预览";
                case IdBossHide: return lang == 1 ? "Hide or restore all windows" : "隐藏或恢复所有窗口";
                case IdVoice: return lang == 1 ? "Dictate" : "语音输入";
                default: return "";
            }
        }
    }
}
