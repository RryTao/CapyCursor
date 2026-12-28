using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("CapyCursor")]
[assembly: System.Reflection.AssemblyDescription("CapyCursor · Windows Lightweight AI Desktop Companion (Apache-2.0)")]
[assembly: System.Reflection.AssemblyCompany("Rry")]
[assembly: System.Reflection.AssemblyProduct("CapyCursor · 豚豚轻量 AI 助手")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (C) 2026 Rry — Licensed under Apache-2.0")]
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("4.0.0.0")]

namespace CapyCursor
{
    internal sealed class UserSettings
    {
        public string ActivePetId = "bee_hivenex";
        public string ActiveLeaderId = "";
        public readonly Dictionary<string, string> MarketLeaders = new Dictionary<string, string>(StringComparer.Ordinal);
        public int SizeIndex = 1;           // 0=Mini, 1=Standard, 2=Chonky
        public int VolumeIndex = 2;         // {0, 15, 35, 65, 100} -> 35% default
        public int CursorToy = 0;
        public string CustomCursorPath = "";
        public bool AllowMelon = true;
        public bool AllowWheelRoll = false;
        public bool AltMiddle = true;
        public bool HideFullscreen = true;
        public bool AllowTurboClick = true;
        public bool AutoStart = false;
        public bool StealthCapture = true;
        public bool LaserTrail = true;
        public bool ToyReaction = true;
        public bool ClearClipOnExit = false;
        public bool RecordClipboard = true;
        public int Language = 0;            // 0=ZH, 1=EN
        public int ThemeMode = 0;           // 0=晨光奶白, 1=暖茶米纸, 2=青瓷素纸 (all daylight!)
        public bool Paused = false;
        public bool IsFirstLaunch = false;

        // Universal AI Assistant settings (Default #0 = DeepSeek)
        public int AiProviderIndex = 0;
        public string AiBaseUrl = "https://api.deepseek.com/v1";
        public string AiModel = "deepseek-chat";
        public string AiApiKey = "";        // Stored encrypted via Windows DPAPI
        public int AiPersona = 0;           // 0=Warm, 1=Concise

        public string AiVisionUrl = "";
        public string AiVisionModel = "";
        public string AiVisionKey = "";
        public string AiImgUrl = "";
        public string AiImgModel = "Kwai-Kolors/Kolors";
        public string AiImgKey = "";

        // Dual-Engine Voice System settings (Offline Windows zh-CN + optional cloud ASR/TTS)
        public bool VoiceAutoSpeak = true;
        public bool VoiceAutoSend = false;
        public string VoiceName = "";
        public int VoiceRateIndex = 1;      // 0=Slow(-2), 1=Normal(0), 2=Fast(+2)
        public string VoiceCloudUrl = "";
        public string VoiceCloudAsrModel = "FunAudioLLM/SenseVoiceSmall";
        public string VoiceCloudTtsModel = "";
        public string VoiceCloudTtsVoice = "FunAudioLLM/CosyVoice2-0.5B:anna";
        public string VoiceCloudKey = "";   // Stored encrypted via Windows DPAPI

        // Companion follow modes & edge-peeking dock
        public int QuickAskWidth, QuickAskHeight;  // 快捷提问的独立宽高，逻辑像素。
        public int BubbleSizeAdjust;       // 头顶文字和桌面提醒，不改变桌宠尺寸。
        public int PetSizeAdjust;          // 相对于默认大小微调，-50 到 +50。
        public int PlacedSize100;          // 拖放前的逻辑大小 × 100。0 使用原地趴窝档位。

        public int FollowMode = 0;          // 0=FollowMouse, 1=StayPut, 2=EdgeOnly
        public bool DockOnLeft = false;     // false=Right edge, true=Left edge
        public bool EdgeDockOnPrimary = false; // false=Outermost screen edge, true=Primary screen edge
        public readonly List<string> EdgeDockedLeaders = new List<string>();

        public readonly Dictionary<string, string> LeaderPetMap = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, string> LeaderVoiceMap = new Dictionary<string, string>(StringComparer.Ordinal);
        public readonly Dictionary<string, int> LeaderRateMap = new Dictionary<string, int>(StringComparer.Ordinal);
        public readonly HotkeySet Hotkeys = new HotkeySet();

        public static readonly int[] VolumeLevels = { 0, 15, 35, 65, 100 };
        public static readonly int[] BaseSizes = { 132, 168, 212 };
        public static readonly int[] VoiceRateValues = { -2, 0, 2 };

        public int GetVoiceRate()
        {
            return VoiceRateValues[(int)MathUtil.Clamp(VoiceRateIndex, 0, VoiceRateValues.Length - 1)];
        }

        public string GetVoiceForLeader(string botId)
        {
            string mapped;
            if (!string.IsNullOrEmpty(botId) && LeaderVoiceMap.TryGetValue(botId, out mapped) && !string.IsNullOrEmpty(mapped))
                return mapped;
            return VoiceName ?? "";
        }

        public int GetVoiceRateForLeader(string botId)
        {
            int idx;
            if (!string.IsNullOrEmpty(botId) && LeaderRateMap.TryGetValue(botId, out idx))
                return VoiceRateValues[(int)MathUtil.Clamp(idx, 0, VoiceRateValues.Length - 1)];
            return GetVoiceRate();
        }

        public int GetVoiceRateIndexForLeader(string botId)
        {
            int idx;
            if (!string.IsNullOrEmpty(botId) && LeaderRateMap.TryGetValue(botId, out idx))
                return (int)MathUtil.Clamp(idx, 0, VoiceRateValues.Length - 1);
            return (int)MathUtil.Clamp(VoiceRateIndex, 0, VoiceRateValues.Length - 1);
        }

        public void BindVoiceToLeader(string botId, string voiceName, int rateIndex)
        {
            if (string.IsNullOrEmpty(botId)) return;
            if (string.IsNullOrWhiteSpace(voiceName)) LeaderVoiceMap.Remove(botId);
            else LeaderVoiceMap[botId] = voiceName.Trim();
            LeaderRateMap[botId] = (int)MathUtil.Clamp(rateIndex, 0, VoiceRateValues.Length - 1);
        }

        public string GetPetForLeader(string botId, int fallbackIndex)
        {
            string mapped;
            if (!string.IsNullOrEmpty(botId) && LeaderPetMap.TryGetValue(botId, out mapped) && !string.IsNullOrEmpty(mapped))
                return mapped;
            if (fallbackIndex == 0) return string.IsNullOrEmpty(ActivePetId) ? "bee_hivenex" : ActivePetId;
            return PetSpec.BuiltIn[fallbackIndex % PetSpec.BuiltIn.Length].Id;
        }

        public void BindPetToLeader(string botId, string petId)
        {
            if (!string.IsNullOrEmpty(botId) && !string.IsNullOrEmpty(petId))
                LeaderPetMap[botId] = petId;
        }

        public int GetVolumePercent() { return VolumeLevels[(int)MathUtil.Clamp(VolumeIndex, 0, VolumeLevels.Length - 1)]; }
        public int GetBasePixelSize() { return BaseSizes[(int)MathUtil.Clamp(SizeIndex, 0, BaseSizes.Length - 1)]; }

        public static string FilePath
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "settings.txt");
            }
        }

        static readonly object SaveFileLock = new object();

        // 在不同 Windows 帐户下无法解密时，普通偏好保存仍保留原密文。
        readonly Dictionary<string, string> lockedKeys = new Dictionary<string, string>();
        public bool LastSaveFailed { get; private set; }
        public bool ModelKeyLocked { get { return lockedKeys.ContainsKey("aiKey"); } }

        string ReadSecret(string field, string stored)
        {
            string value = AiClient.UnprotectKey(stored);
            if (stored.StartsWith("DPAPI:", StringComparison.Ordinal) && value.Length == 0)
                lockedKeys[field] = stored;
            else lockedKeys.Remove(field);
            return value;
        }

        internal void ReplaceLockedKey(string field) { lockedKeys.Remove(field); }

        string StoreSecret(string field, string value)
        {
            string preserved;
            if (string.IsNullOrEmpty(value)) return lockedKeys.TryGetValue(field, out preserved) ? preserved : "";
            string encrypted = AiClient.ProtectKey(value);
            if (string.IsNullOrEmpty(encrypted)) throw new InvalidOperationException(I18n.T("无法保护密钥，原配置未修改", "Could not protect the key. Previous settings kept."));
            return encrypted;
        }

        static bool TryParseSettingsFile(string filePath, UserSettings s)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return false;
            try
            {
                FileInfo fi = new FileInfo(filePath);
                if (fi.Length <= 0) return false;
                bool hasExplicitPet = false;
                int recognizedKeys = 0;
                foreach (string line in File.ReadAllLines(filePath, Encoding.UTF8))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int iv;
                    switch (k)
                    {
                        case "activeLeader": recognizedKeys++; s.ActiveLeaderId = v; break;
                        case "activePet": recognizedKeys++; if (!string.IsNullOrEmpty(v)) { s.ActivePetId = v; hasExplicitPet = true; } break;
                        case "theme": recognizedKeys++; if (!hasExplicitPet && int.TryParse(v, out iv) && iv >= 0 && iv < PetSpec.BuiltIn.Length) s.ActivePetId = PetSpec.BuiltIn[iv].Id; break;
                        case "size": recognizedKeys++; if (int.TryParse(v, out iv)) s.SizeIndex = (int)MathUtil.Clamp(iv, 0, 2); break;
                        case "volume": recognizedKeys++; if (int.TryParse(v, out iv)) s.VolumeIndex = (int)MathUtil.Clamp(iv, 0, VolumeLevels.Length - 1); break;
                        case "toy": recognizedKeys++; if (int.TryParse(v, out iv)) s.CursorToy = (int)MathUtil.Clamp(iv, 0, CursorToys.Count - 1); break;
                        case "customCursor": recognizedKeys++; s.CustomCursorPath = v; break;
                        case "melon": recognizedKeys++; s.AllowMelon = v != "0"; break;
                        case "altMiddle": recognizedKeys++; s.AltMiddle = v == "1"; break;
                        case "hideFullscreen": recognizedKeys++; s.HideFullscreen = v == "1"; break;
                        case "wheelRoll": recognizedKeys++; s.AllowWheelRoll = v == "1"; break;
                        case "turboClick": recognizedKeys++; s.AllowTurboClick = v != "0"; break;
                        case "autoStart": recognizedKeys++; s.AutoStart = v == "1"; break;
                        case "stealth": recognizedKeys++; s.StealthCapture = v != "0"; break;
                        case "laserTrail": recognizedKeys++; s.LaserTrail = v != "0"; break;
                        case "toyReaction": recognizedKeys++; s.ToyReaction = v != "0"; break;
                        case "recordClipboard": recognizedKeys++; s.RecordClipboard = v != "0"; break;
                        case "clearClipExit": recognizedKeys++; s.ClearClipOnExit = v == "1"; break;
                        case "lang": recognizedKeys++; if (int.TryParse(v, out iv)) s.Language = iv == 1 ? 1 : 0; break;
                        case "themeMode": recognizedKeys++; if (int.TryParse(v, out iv)) s.ThemeMode = WarmPalette.NormalizeMode(iv); break;
                        case "aiProvider": recognizedKeys++; if (int.TryParse(v, out iv)) s.AiProviderIndex = (int)MathUtil.Clamp(iv, 0, AiProviderPreset.All.Length - 1); break;
                        case "aiUrl": recognizedKeys++; if (!string.IsNullOrEmpty(v)) s.AiBaseUrl = v; break;
                        case "aiModel": recognizedKeys++; if (!string.IsNullOrEmpty(v)) s.AiModel = v; break;
                        case "aiKey": recognizedKeys++; s.AiApiKey = s.ReadSecret("aiKey", v); break;
                        case "aiPersona": recognizedKeys++; if (int.TryParse(v, out iv)) s.AiPersona = iv == 1 ? 1 : 0; break;
                        case "aiVisUrl": recognizedKeys++; s.AiVisionUrl = v; break;
                        case "aiVisModel": recognizedKeys++; s.AiVisionModel = v; break;
                        case "aiVisKey": recognizedKeys++; s.AiVisionKey = s.ReadSecret("aiVisKey", v); break;
                        case "aiImgUrl": recognizedKeys++; s.AiImgUrl = v; break;
                        case "aiImgModel": recognizedKeys++; if (!string.IsNullOrEmpty(v)) s.AiImgModel = v; break;
                        case "aiImgKey": recognizedKeys++; s.AiImgKey = s.ReadSecret("aiImgKey", v); break;
                        case "voiceAutoSpeak": recognizedKeys++; s.VoiceAutoSpeak = v != "0"; break;
                        case "voiceAutoSend": recognizedKeys++; s.VoiceAutoSend = v == "1"; break;
                        case "voiceName": recognizedKeys++; s.VoiceName = v; break;
                        case "voiceRate": recognizedKeys++; if (int.TryParse(v, out iv)) s.VoiceRateIndex = (int)MathUtil.Clamp(iv, 0, 2); break;
                        case "voiceCloudUrl": recognizedKeys++; s.VoiceCloudUrl = v; break;
                        case "voiceCloudAsr": recognizedKeys++; if (!string.IsNullOrEmpty(v)) s.VoiceCloudAsrModel = v; break;
                        case "voiceCloudTts": recognizedKeys++; s.VoiceCloudTtsModel = v; break;
                        case "voiceCloudVoice": recognizedKeys++; if (!string.IsNullOrEmpty(v)) s.VoiceCloudTtsVoice = v; break;
                        case "voiceCloudKey": recognizedKeys++; s.VoiceCloudKey = s.ReadSecret("voiceCloudKey", v); break;
                        case "quickAskWidth": recognizedKeys++; s.QuickAskWidth = PopupSizing.Read(v, PopupSizing.MinWidth); break;
                        case "quickAskHeight": recognizedKeys++; s.QuickAskHeight = PopupSizing.Read(v, PopupSizing.MinHeight); break;
                        case "bubbleSizeAdjust": recognizedKeys++; if (int.TryParse(v, out iv)) s.BubbleSizeAdjust = PetSizing.Clamp(iv); break;
                        case "petSizeAdjust": recognizedKeys++; if (int.TryParse(v, out iv)) s.PetSizeAdjust = PetSizing.Clamp(iv); break;
                        case "placedSize100": recognizedKeys++; if (int.TryParse(v, out iv) && iv >= 1000 && iv <= 48000) s.PlacedSize100 = iv; break;
                        case "followMode": recognizedKeys++; if (int.TryParse(v, out iv)) s.FollowMode = (int)MathUtil.Clamp(iv, 0, 2); break;
                        case "dockOnLeft": recognizedKeys++; s.DockOnLeft = v == "1"; break;
                        case "dockOnPrimary": recognizedKeys++; s.EdgeDockOnPrimary = v == "1"; break;
                        case "edgeLeaders":
                            recognizedKeys++;
                            s.EdgeDockedLeaders.Clear();
                            if (!string.IsNullOrEmpty(v))
                            {
                                string[] parts = v.Split(',');
                                for (int pi = 0; pi < parts.Length && s.EdgeDockedLeaders.Count < EdgeDockWindow.MaxSlots; pi++)
                                {
                                    string id = parts[pi].Trim();
                                    if (!string.IsNullOrEmpty(id) && !s.EdgeDockedLeaders.Contains(id))
                                        s.EdgeDockedLeaders.Add(id);
                                }
                            }
                            break;
                        default:
                            if (k.StartsWith("hk") && int.TryParse(k.Substring(2), out iv) && iv >= 0 && iv < HotkeySet.Count)
                            {
                                recognizedKeys++;
                                s.Hotkeys.Bindings[iv] = HotkeyBinding.Parse(v, s.Hotkeys.Bindings[iv]);
                            }
                            else if (k.StartsWith("marketBot_") && k.Length > 10 && !string.IsNullOrEmpty(v))
                            {
                                recognizedKeys++;
                                s.MarketLeaders[k.Substring(10)] = v;
                            }
                            else if (k.StartsWith("leaderPet_") && k.Length > 10 && !string.IsNullOrEmpty(v))
                            {
                                recognizedKeys++;
                                s.LeaderPetMap[k.Substring(10)] = v;
                            }
                            else if (k.StartsWith("leaderVoice_") && k.Length > 12 && !string.IsNullOrEmpty(v))
                            {
                                recognizedKeys++;
                                s.LeaderVoiceMap[k.Substring(12)] = v;
                            }
                            else if (k.StartsWith("leaderRate_") && k.Length > 11 && int.TryParse(v, out iv))
                            {
                                recognizedKeys++;
                                s.LeaderRateMap[k.Substring(11)] = (int)MathUtil.Clamp(iv, 0, VoiceRateValues.Length - 1);
                            }
                            break;
                    }
                }
                return recognizedKeys > 0;
            }
            catch
            {
                return false;
            }
        }

        public static UserSettings Load()
        {
            int defaultLang = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? 0 : 1;
            string primary = FilePath;
            string backup = primary + ".bak";
            bool primaryExists = File.Exists(primary);
            bool backupExists = File.Exists(backup);

            if (!primaryExists && !backupExists)
            {
                UserSettings fresh = new UserSettings();
                fresh.Language = defaultLang;
                fresh.IsFirstLaunch = true;
                return fresh;
            }

            if (primaryExists)
            {
                UserSettings candidate = new UserSettings();
                candidate.Language = defaultLang;
                if (TryParseSettingsFile(primary, candidate))
                    return candidate;
            }

            if (backupExists)
            {
                UserSettings recovered = new UserSettings();
                recovered.Language = defaultLang;
                if (TryParseSettingsFile(backup, recovered))
                {
                    try { File.Copy(backup, primary, true); } catch { }
                    return recovered;
                }
            }

            UserSettings fallback = new UserSettings();
            fallback.Language = defaultLang;
            return fallback;
        }

        public void Save()
        {
            lock (SaveFileLock)
            {
                try
                {
                    string path = FilePath;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    List<string> lines = new List<string>
                    {
                        "activePet=" + (ActivePetId ?? "bee_hivenex"),
                        "activeLeader=" + (ActiveLeaderId ?? ""),
                        "size=" + SizeIndex,
                        "volume=" + VolumeIndex,
                        "toy=" + CursorToy,
                        "customCursor=" + (CustomCursorPath ?? ""),
                        "melon=" + (AllowMelon ? "1" : "0"),
                        "altMiddle=" + (AltMiddle ? "1" : "0"),
                        "hideFullscreen=" + (HideFullscreen ? "1" : "0"),
                        "wheelRoll=" + (AllowWheelRoll ? "1" : "0"),
                        "turboClick=" + (AllowTurboClick ? "1" : "0"),
                        "autoStart=" + (AutoStart ? "1" : "0"),
                        "stealth=" + (StealthCapture ? "1" : "0"),
                        "laserTrail=" + (LaserTrail ? "1" : "0"),
                        "toyReaction=" + (ToyReaction ? "1" : "0"),
                        "recordClipboard=" + (RecordClipboard ? "1" : "0"),
                        "clearClipExit=" + (ClearClipOnExit ? "1" : "0"),
                        "lang=" + Language,
                        "themeMode=" + WarmPalette.NormalizeMode(ThemeMode),
                        "aiProvider=" + AiProviderIndex,
                        "aiUrl=" + (AiBaseUrl ?? ""),
                        "aiModel=" + (AiModel ?? ""),
                        "aiKey=" + StoreSecret("aiKey", AiApiKey),
                        "aiPersona=" + AiPersona,
                        "aiVisUrl=" + (AiVisionUrl ?? ""),
                        "aiVisModel=" + (AiVisionModel ?? ""),
                        "aiVisKey=" + StoreSecret("aiVisKey", AiVisionKey),
                        "aiImgUrl=" + (AiImgUrl ?? ""),
                        "aiImgModel=" + (AiImgModel ?? ""),
                        "aiImgKey=" + StoreSecret("aiImgKey", AiImgKey),
                        "voiceAutoSpeak=" + (VoiceAutoSpeak ? "1" : "0"),
                        "voiceAutoSend=" + (VoiceAutoSend ? "1" : "0"),
                        "voiceName=" + (VoiceName ?? ""),
                        "voiceRate=" + VoiceRateIndex,
                        "voiceCloudUrl=" + (VoiceCloudUrl ?? ""),
                        "voiceCloudAsr=" + (VoiceCloudAsrModel ?? ""),
                        "voiceCloudTts=" + (VoiceCloudTtsModel ?? ""),
                        "voiceCloudVoice=" + (VoiceCloudTtsVoice ?? ""),
                        "voiceCloudKey=" + StoreSecret("voiceCloudKey", VoiceCloudKey),
                        "followMode=" + FollowMode,
                        "petSizeAdjust=" + PetSizeAdjust,
                    "bubbleSizeAdjust=" + BubbleSizeAdjust,
                    "quickAskWidth=" + QuickAskWidth,
                    "quickAskHeight=" + QuickAskHeight,
                        "placedSize100=" + PlacedSize100,
                        "dockOnLeft=" + (DockOnLeft ? "1" : "0"),
                        "dockOnPrimary=" + (EdgeDockOnPrimary ? "1" : "0"),
                        "edgeLeaders=" + string.Join(",", EdgeDockedLeaders.ToArray())
                    };
                    for (int i = 0; i < HotkeySet.Count; i++) lines.Add("hk" + i + "=" + Hotkeys.Bindings[i].Serialize());
                    foreach (KeyValuePair<string, string> kv in MarketLeaders) lines.Add("marketBot_" + kv.Key + "=" + kv.Value);
                    foreach (KeyValuePair<string, string> kv in LeaderPetMap) lines.Add("leaderPet_" + kv.Key + "=" + kv.Value);
                    foreach (KeyValuePair<string, string> kv in LeaderVoiceMap) lines.Add("leaderVoice_" + kv.Key + "=" + kv.Value);
                    foreach (KeyValuePair<string, int> kv in LeaderRateMap) lines.Add("leaderRate_" + kv.Key + "=" + kv.Value);

                    string tmpPath = path + ".tmp";
                    string bakPath = path + ".bak";
                    UTF8Encoding utf8NoBom = new UTF8Encoding(false);
                    string content = string.Join(Environment.NewLine, lines.ToArray()) + Environment.NewLine;
                    using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] bytes = utf8NoBom.GetBytes(content);
                        fs.Write(bytes, 0, bytes.Length);
                        fs.Flush(true);
                    }

                    if (File.Exists(path))
                    {
                        try
                        {
                            File.Replace(tmpPath, path, bakPath, true);
                        }
                        catch
                        {
                            try { File.Copy(path, bakPath, true); } catch { }
                            File.Copy(tmpPath, path, true);
                            try { File.Delete(tmpPath); } catch { }
                        }
                    }
                    else
                    {
                        File.Move(tmpPath, path);
                    }
                    LastSaveFailed = false;
                }
                catch { LastSaveFailed = true; }
            }
        }
    }

    internal sealed partial class DesktopPet : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        struct RAWINPUTDEVICE { public ushort usUsagePage, usUsage; public uint dwFlags; public IntPtr hwndTarget; }

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt, uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr hmon, int dpiType, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mod, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);
        [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, byte[] data, ref uint size, uint headerSize);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr hIcon);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] static extern int GetWindowLong32(IntPtr hwnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")] static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLong")] static extern int SetWindowLong32(IntPtr hwnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")] static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int nIndex, IntPtr dwNewLong);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr minSize, IntPtr maxSize);
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint esFlags);

        const uint ES_CONTINUOUS = 0x80000000u;
        const uint ES_SYSTEM_REQUIRED = 0x00000001u;

        const int GWL_EXSTYLE = -20;
        const int WM_INPUT = 0x00FF;
        const int WM_HOTKEY = 0x0312;
        const int WM_NCHITTEST = 0x0084;
        const int HK_BASE = 2000;
        const uint MOD_NOREPEAT = 0x4000;
        HotkeyRegistration registeredKeys;
        const string SingleInstanceMutexName = "Local\\CapyCursor_SingleInstance_v1";
        const string SingleInstanceWakeEventName = "Local\\CapyCursor_WakeUp_Event_v1";

        static IntPtr GetWindowLongPtrSafe(IntPtr hwnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, nIndex) : new IntPtr(GetWindowLong32(hwnd, nIndex));
        }

        static IntPtr SetWindowLongPtrSafe(IntPtr hwnd, int nIndex, IntPtr newLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hwnd, nIndex, newLong) : new IntPtr(SetWindowLong32(hwnd, nIndex, newLong.ToInt32()));
        }

        enum ScurryKind { None = 0, MainPetToEdge = 1, DeployLeaderToEdge = 2 }

        readonly UserSettings settings;
        readonly PetLibrary petLibrary = new PetLibrary();
        readonly CapyBrain brain = new CapyBrain();
        readonly CapyRenderer renderer;
        readonly AudioEngine audio;
        readonly ClipboardManager clipboard = new ClipboardManager();
        readonly ReminderEngine reminders = new ReminderEngine();
        readonly LaserTrailOverlay laserTrail = new LaserTrailOverlay();
        readonly HiveEngineHost hiveEngine = new HiveEngineHost();
        readonly VoiceEngine voiceEngine;
        readonly LayeredDibSurface surface = new LayeredDibSurface();

        // Strictly lazy-created secondary windows (instant cold startup & tiny idle RAM!)
        StudioWindow studio;
        ClipboardWindow clipWindow;
        AiPopupWindow aiWindow;
        ApprovalPopupWindow approvalWindow;
        EdgeDockWindow edgeDock;
        CollaborationCardWindow collabWindow;
        AcceptanceCardWindow acceptanceWindow;
        PetEggAdoptWindow eggAdoptWindow;
        VoiceBubbleWindow voiceBubble;
        PetSpeechWindow petSpeech;
        PetSizePopup petSizePopup;
        PeerContactCardWindow peerContactCard;
        DelegationTracePopupWindow delegationTraceCard;
        BrowserGateCardWindow browserGateCard;

        readonly Queue<AcceptanceCardView> pendingAcceptances = new Queue<AcceptanceCardView>();
        readonly Dictionary<string, PeerContactAlertDto> activePeerAlerts = new Dictionary<string, PeerContactAlertDto>(StringComparer.Ordinal);
        readonly Dictionary<string, string> botLatestPeerAlertId = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly HashSet<string> knownTodoIds = new HashSet<string>(StringComparer.Ordinal);
        readonly List<TodoItem> pendingTodoSyncs = new List<TodoItem>();
        readonly Queue<string> dueReminders = new Queue<string>();
        readonly System.Windows.Forms.Timer alertTimer = new System.Windows.Forms.Timer { Interval = 4700 };
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Icon appIcon;
        readonly Random demoRng = new Random();
        readonly Dictionary<string, Bitmap> menuPetThumbs = new Dictionary<string, Bitmap>(StringComparer.Ordinal);
        string lastRandomDemoKey = "";
        readonly System.Windows.Forms.Timer tickTimer = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer trimTimer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly byte[] rawBuf = new byte[64];
        readonly bool[] hotkeyOk = new bool[HotkeySet.Count];
        readonly List<string> lastFailedHotkeyLabels = new List<string>();
        readonly EventWaitHandle singleInstanceWakeEvent;
        readonly ManualResetEvent wakeStopEvent = new ManualResetEvent(false);

        System.Windows.Forms.Timer firstRunOpenTimer;
        System.Windows.Forms.Timer startupHotkeyNoticeTimer;
        System.Windows.Forms.Timer resumeRoutineTimer;
        System.Windows.Forms.Timer statusToastTimer;

        int surfaceSize;
        float currentDpi = 1.0f;
        double lastFrameTime, lastRaiseTime;
        Point lastFrameCursor;
        double lastCursorMotion, lastDpiCheck = -1;
        Rectangle dpiScreen, virtualBounds;
        int pendingClickMask, pendingWheelDelta;
        string pendingWelcomeDemo, pendingReminderText;
        string lastTraceBotId = "";
        int aiSyncSeq, statusToastSeq;
        bool pendingAiSync, firstLaunchStudioScheduled, startupHotkeyNoticeShown;
        bool wakeThreadStarted, powerEventHooked, teardownDone, keepAwakeActive;
        bool aiThinking, bossHidden, edgeDockTrayHidden, checkedMissedRoutines;
        int lastAppliedFollowMode;
        bool priorVolKey, clipHooked, stealthActive, shuttingDown, startupTrimDone;

        PointerDrag pointerDrag;
        double lastPetWorldX, lastPetWorldY;

        // Idle dirty-frame skip state
        bool hasLastRender;
        CapyPose lastRenderedPose;
        string lastRenderedPetId;
        int lastRenderedDstX, lastRenderedDstY, lastRenderedSize;

        // Scurry-to-edge animation state
        bool scurryActive, hasPreScurryPos, summonedOverStudio;
        ScurryKind scurryKind;
        string scurryTargetBotId;
        PetSpec scurryOverridePetSpec;
        Point scurryTargetPt;
        double preScurryWorldX, preScurryWorldY;
        readonly Queue<string> waitingForDock = new Queue<string>();

        // Double-click scurry shortcut tracking
        double lastLeftDownTime = -10.0;
        Point lastLeftDownScreen = Point.Empty;
        bool lastLeftDownAlt;

        // Direct floating voice-bubble reply tracking
        bool voiceDirectActive;
        string voiceDirectConvId = "", voiceDirectBotId = "";
        readonly List<AssistantMessageView> voiceReplyParts = new List<AssistantMessageView>();

        // StayPut ("原地趴窝") direct desktop file-feeding & smooth resting-spot drag state
        bool feedDragActive;
        double currentFeedLevel;
        bool stayPutMouseDown, stayPutDraggingPet;
        Point stayPutDownScreen;
        double stayPutStartWorldX, stayPutStartWorldY, stayPutDragX, stayPutDragY;

        public DesktopPet() : this(null) { }

        public DesktopPet(EventWaitHandle wakeEvent)
        {
            singleInstanceWakeEvent = wakeEvent;
            settings = UserSettings.Load();
            I18n.Use(settings.Language);
            hiveEngine.RestoreMarketNames(settings.MarketLeaders);
            hiveEngine.StartupLeaderId = settings.ActiveLeaderId;
            lastAppliedFollowMode = settings.FollowMode;
            audio = new AudioEngine(false);
            audio.SetVolume(settings.GetVolumePercent());
            voiceEngine = new VoiceEngine(false);
            ApplyVoiceConfig();
            clipboard.Load();
            clipboard.Recording = settings.RecordClipboard;
            clipboard.ClearOnExit = settings.ClearClipOnExit;
            clipboard.IsSuspended = delegate { return bossHidden || shuttingDown; };
            clipboard.Notice += delegate(string text) { ShowFloatingStatus(text, 3600); };
            clipboard.PreferencesChanged += delegate
            {
                settings.RecordClipboard = clipboard.Recording;
                settings.ClearClipOnExit = clipboard.ClearOnExit;
                settings.Save();
            };

            for (int i = 0; i < reminders.Todos.Count; i++)
                knownTodoIds.Add(reminders.Todos[i].Id);

            SetupHiveEngineEvents();
            SetupVoiceEvents();
            SetupReminderEvents();
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            powerEventHooked = true;

            currentDpi = DetectDpi(Cursor.Position);
            int initSize = ComputeWindowSize();
            renderer = new CapyRenderer(initSize) { SeparateSpeech = true };

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(initSize, initSize);
            try { AllowDrop = true; } catch { }

            appIcon = CreateCapybaraIcon();
            Icon = appIcon;
            SetupTray();

            Point p = Cursor.Position;
            brain.Reset(p.X, p.Y, 0);
            lastPetWorldX = p.X;
            lastPetWorldY = p.Y;
            lastFrameTime = clock.Elapsed.TotalSeconds;

            if (settings.IsFirstLaunch)
            {
                pendingWelcomeDemo = "juggle";
                settings.Save();
            }

            tickTimer.Interval = 16;
            tickTimer.Tick += OnFrameTick;


            trimTimer.Interval = 2200;
            trimTimer.Tick += OnMemoryTrimTick;
            trimTimer.Start();
        }

        PetSpec GetActivePet() { return petLibrary.FindById(settings.ActivePetId); }
        bool IsStudioVisible { get { return studio != null && !studio.IsDisposed && studio.Visible; } }
        bool IsStudioChatOpen { get { return studio != null && !studio.IsDisposed && studio.Visible && studio.IsChatTabActive; } }
        bool IsStayPutInteractive
        {
            get
            {
                return !shuttingDown && !bossHidden && !settings.Paused && !mainCovered && !scurryActive &&
                       !IsStudioVisible && settings.FollowMode == (int)PetFollowMode.StayPut;
            }
        }
        void WakeMainLoop() { hasLastRender = false; if (tickTimer.Enabled && tickTimer.Interval > 18) tickTimer.Interval = 16; }

        void SyncMainPetHitTestMode()
        {
            if (!IsHandleCreated || IsDisposed) return;
            bool interactive = MainInteractive;
            try
            {
                long ex = GetWindowLongPtrSafe(Handle, GWL_EXSTYLE).ToInt64();
                long desired = interactive
                    ? (ex & ~(long)Win32Ui.WS_EX_TRANSPARENT)
                    : (ex | (long)Win32Ui.WS_EX_TRANSPARENT);
                if (desired != ex)
                    SetWindowLongPtrSafe(Handle, GWL_EXSTYLE, new IntPtr(desired));
            }
            catch { }

            if (!interactive && (feedDragActive || stayPutMouseDown || stayPutDraggingPet))
            {
                feedDragActive = false;
                grabbingWithAlt = false;
                stayPutMouseDown = false;
                stayPutDraggingPet = false;
                if (Capture) Capture = false;
                Cursor = Cursors.Default;
            }
        }

        void OpenStudioForLeader(string botId)
        {
            if (shuttingDown) return;
            if (bossHidden) bossHidden = false;
            trimTimer.Stop();
            string targetId = (string.IsNullOrEmpty(botId) || botId == "__local_main__") ? hiveEngine.ActiveBotId : botId;
            StudioWindow sw = EnsureStudio();
            sw.SyncFromSettings();
            sw.OpenForLeader(targetId);
        }

        void OpenStudioToA2ATab(string sectionHint)
        {
            if (shuttingDown) return;
            if (bossHidden) ToggleBossHide();
            trimTimer.Stop();
            StudioWindow sw = EnsureStudio();
            if (sw.WindowState == FormWindowState.Minimized) sw.WindowState = FormWindowState.Normal;
            sw.SyncFromSettings();
            sw.OpenA2ATab(sectionHint);
        }

        void OpenLeaderHandbook(string botId)
        {
            if (shuttingDown) return;
            if (!hiveEngine.IsReady)
            {
                ShowFloatingStatus(I18n.T("后台助理正在唤醒中，稍候即可打开工作守则", "Starting up. Instructions will be available shortly."));
                return;
            }
            string targetId = (string.IsNullOrEmpty(botId) || botId == "__local_main__") ? hiveEngine.ActiveBotId : botId;
            hiveEngine.OpenOrExportLeaderHandbookAsync(targetId, true, delegate(string mdPath, string err)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (!string.IsNullOrEmpty(err))
                        ShowFloatingStatus(I18n.T("打开工作守则没成功：", "Could not open instructions · ") + err);
                    else
                        ShowFloatingStatus(I18n.T("已打开工作守则，保存即生效", "Instructions opened. Save to apply changes."));
                });
            });
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TRANSPARENT | Win32Ui.WS_EX_TOOLWINDOW | Win32Ui.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        void ShowNextReminder()
        {
            alertTimer.Stop();
            if (bossHidden || shuttingDown || dueReminders.Count == 0) return;
            string message = dueReminders.Dequeue();
            // 有主宠时直接使用头顶气泡。不能显示或正在思考时保留独立提示，避免两层文字重叠。
            if (Visible && ShouldShowMainPet() && !scurryActive && !aiThinking &&
                (voiceBubble == null || !voiceBubble.Visible))
            {
                pendingReminderText = message;
                WakeMainLoop();
            }
            else
            {
                ShowFloatingStatus(message);
                audio.Play("squeak");
            }
            alertTimer.Start();
        }

        void SetupReminderEvents()
        {
            reminders.ResolveOwnerBotId = delegate {
                return string.IsNullOrEmpty(hiveEngine.ActiveBotId) ? settings.ActiveLeaderId : hiveEngine.ActiveBotId;
            };
            alertTimer.Tick += delegate { ShowNextReminder(); };
            reminders.SnoozeFired += OnSnoozeFired;
            reminders.ReminderFired += delegate(string text)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    dueReminders.Enqueue(text);
                    if (!alertTimer.Enabled) ShowNextReminder();
                });
            };
            reminders.TodoSaveFailed += delegate(string message) { if (!shuttingDown && !bossHidden) ShowFloatingStatus(message, 4000); };
            reminders.TodosChanged += delegate { if (!IsDisposed && !shuttingDown) SyncNewLocalTodosToLeader(); };
            reminders.TodoCompleted += delegate(TodoItem task)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    pendingWelcomeDemo = "spin";
                    pendingReminderText = I18n.T("完成待办啦!", "Done!");
                    WakeMainLoop();
                    if (hiveEngine.IsReady && !string.IsNullOrEmpty(task.OwnerBotId))
                        hiveEngine.SaveToLeaderKnowledgeAsync(task.OwnerBotId, I18n.T("已完成待办", "To-do completed"), I18n.T("老板已完成待办：", "You completed a to-do · ") + task.Text, null);
                    else if (!pendingTodoSyncs.Contains(task)) pendingTodoSyncs.Add(task);
                });
            };
        }

        // ==================== LAZY WINDOW FACTORIES ====================

        StudioWindow EnsureStudio()
        {
            if (studio == null || studio.IsDisposed)
            {
                studio = new StudioWindow(settings, petLibrary, audio, reminders, hiveEngine, voiceEngine, appIcon);
                studio.CaptureProtectionRequested += ApplyFormStealth;
                studio.SettingsChanged += OnStudioSettingsChanged;
                studio.StealthCaptureChanged += SaveCapturePreference;
                studio.LanguageRequested += ChangeLanguage;
                studio.PetSizeChanged += ApplyPetSize;
            studio.BubbleSizeChanged += ApplyBubbleSize;
                studio.Activated += delegate { studioLastActive = true; };
                studio.RequestCustomCursor += OnRequestCustomCursor;
                studio.RequestTogglePause += TogglePause;
                studio.RequestExit += ExitApplication;
                studio.RequestQuickChat += delegate(string botId)
                {
                    if (shuttingDown || bossHidden) return;
                    EnsureAiWindow().OpenForLeader(botId);
                };
                studio.RequestClipboard += delegate { if (!bossHidden) ToggleClipboardPopup(); };
                studio.RequestOpenPetChat += delegate(string target) { studio.Hide(); EnsureAiWindow().OpenForPetDesign(target); };
                studio.RequestCreateLeader += delegate { PromptCreateNewLeader(); };
                studio.RequestOpenWorkbench += delegate { hiveEngine.OpenFullWorkbench(); };
                studio.RequestTaskApproval += OpenTaskApproval;
                studio.RequestPlayDemoAction += OnStudioRequestPlayDemoAction;
                studio.RequestDeployLeaderToEdge += delegate(string botId, Point from) { DeployLeaderToEdge(botId, true, from); };
                studio.RequestDockMainPet += StartScurryMainPetToEdge;
                studio.RequestHideLeaderFromEdge += delegate(string botId) { HideLeaderFromEdge(botId); };
                studio.RequestPromoteLeaderToMain += delegate(string botId) { PromoteLeaderFromStudio(botId); };
                studio.RequestExportPetEgg += delegate(string botId) { ExportLeaderToPetEggDialog(botId); };
                studio.RequestAdoptPetEggFile += delegate(string eggPath)
                {
                    if (string.IsNullOrWhiteSpace(eggPath)) PromptImportPetEggDialog();
                    else StartInspectAndAdoptEgg(eggPath);
                };
                studio.RequestLaunchExpertPack += delegate(string packId) { LaunchExpertPack(packId); };
                studio.RequestHireOfficial += delegate(string officialId, string customName) { HireOfficialLeader(officialId, customName); };
                studio.LeaderTeamImported += delegate(string leadBotId, string leadName, int count) { OnMarkdownLeaderTeamImported(leadBotId, leadName, count); };
                studio.RequestOpenWorkTrace += delegate(string botId) { if (!shuttingDown) OpenDelegationTraceForBot(botId); };
                studio.RequestClearPeerAlert += delegate(string alertIdOrBotId) { if (!shuttingDown) HandleClearPeerAlertFromStudio(alertIdOrBotId); };
                studio.ApplyHotkeys = ApplyHotkeys;
                studio.MouseOptionsChanged = UpdateMouseBinding;
                studio.VisibleChanged += OnStudioVisibilityChanged;
                studio.UpdateStealthStatus(stealthActive);
                studio.UpdateHotkeyStatus(hotkeyOk);
            }
            return studio;
        }

        EdgeDockWindow EnsureEdgeDock()
        {
            if (edgeDock == null || edgeDock.IsDisposed)
            {
                edgeDock = new EdgeDockWindow();
                edgeDock.RequestSizePicker += ShowPetSizeFor;
                edgeDock.SetPetSizeAdjust(settings.PetSizeAdjust);
                edgeDock.SetDockSide(settings.DockOnLeft);
                edgeDock.DockOnPrimaryScreen = settings.EdgeDockOnPrimary;
                edgeDock.ApplyPaletteForMode(settings.ThemeMode);
                edgeDock.SetStealth(settings.StealthCapture);

                edgeDock.LeaderClicked += delegate(string botId)
                {
                    if (shuttingDown) return;
                    if (settings.FollowMode == (int)PetFollowMode.EdgeOnly)
                    {
                        PromoteLeaderToMainPet(botId, false, Point.Empty);
                        return;
                    }
                    if (string.IsNullOrEmpty(botId) || botId == "__local_main__") EnsureAiWindow().OpenFresh();
                    else EnsureAiWindow().OpenForLeader(botId);
                };
                edgeDock.LeaderDraggedOut += delegate(string botId, Point dropPt, bool place) { if (!shuttingDown) PromoteFromEdge(botId, true, dropPt, place); };
                edgeDock.LeaderPromoteToMain += delegate(string botId) { if (!shuttingDown) PromoteLeaderToMainPet(botId, false, Point.Empty); };
                edgeDock.LeaderRequestOpenChat += delegate(string botId) { if (!shuttingDown) OpenStudioForLeader(botId); };
                edgeDock.LeaderRequestOpenHandbook += delegate(string botId) { if (!shuttingDown) OpenLeaderHandbook(botId); };
                edgeDock.RequestRecallMainPet += delegate { if (!shuttingDown) StartScurryMainPetToEdge(); };
                edgeDock.DroppedOnLeader += ReceivePetDrop;
                edgeDock.LeaderRequestFeedDialog += delegate(string botId)
                {
                    if (shuttingDown) return;
                    string targetBot = (string.IsNullOrEmpty(botId) || botId == "__local_main__") ? hiveEngine.ActiveBotId : botId;
                    string name = string.IsNullOrEmpty(targetBot) ? GetActivePet().GetName(settings.Language) : hiveEngine.GetBotName(targetBot);
                    using (OpenFileDialog dlg = new OpenFileDialog { Title = I18n.T("选择要投喂给「", "Choose files for “") + name + I18n.T("」的文件", "”"), Filter = I18n.T("所有文件 (*.*)|*.*|萌宠蛋 (*.petegg.json)|*.petegg.json", "All files (*.*)|*.*|Pet eggs (*.petegg.json)|*.petegg.json"), Multiselect = true, CheckFileExists = true })
                    {
                        if (dlg.ShowDialog() == DialogResult.OK && dlg.FileNames != null && dlg.FileNames.Length > 0)
                        {
                            string eggPath = FindFirstPetEggPath(dlg.FileNames);
                            if (!string.IsNullOrEmpty(eggPath)) { StartInspectAndAdoptEgg(eggPath); return; }
                            EnsureAiWindow().OpenWithDroppedFiles(targetBot, dlg.FileNames);
                        }
                    }
                };
                edgeDock.LeaderRequestExportEgg += delegate(string botId) { if (!shuttingDown) ExportLeaderToPetEggDialog(botId); };
                edgeDock.LeaderRequestHideToBack += delegate(string botId) { if (!shuttingDown) HideLeaderFromEdge(botId); };
                edgeDock.SlotPeerAlertClicked += delegate(string botId)
                {
                    if (shuttingDown) return;
                    PeerContactAlertDto activeAlert = FindActivePeerAlertForBot(botId);
                    if (activeAlert != null && !bossHidden)
                        EnsurePeerContactCard().ShowCard(BuildPeerContactCardPayload(activeAlert));
                    else
                        OpenStudioToA2ATab("team");
                };
                edgeDock.SlotTraceClicked += delegate(string botId) { if (!shuttingDown) OpenDelegationTraceForBot(botId); };
            }
            return edgeDock;
        }

        PeerContactCardWindow EnsurePeerContactCard()
        {
            if (peerContactCard == null || peerContactCard.IsDisposed)
            {
                peerContactCard = new PeerContactCardWindow(delegate { return settings.ThemeMode; }, appIcon);
                peerContactCard.DecisionSelected += OnPeerContactDecisionSelected;
                peerContactCard.CaptureProtectionRequested += ApplyFormStealth;
            }
            return peerContactCard;
        }

        DelegationTracePopupWindow EnsureDelegationTraceCard()
        {
            if (delegationTraceCard == null || delegationTraceCard.IsDisposed)
            {
                delegationTraceCard = new DelegationTracePopupWindow(delegate { return settings.ThemeMode; }, appIcon);
                delegationTraceCard.RequestToggleBotPause += OnTraceToggleBotPause;
                delegationTraceCard.RequestOpenBotChat += delegate(string botId) { if (!shuttingDown) OpenStudioForLeader(botId); };
                delegationTraceCard.CaptureProtectionRequested += ApplyFormStealth;
            }
            return delegationTraceCard;
        }

        BrowserGateCardWindow EnsureBrowserGateCard()
        {
            if (browserGateCard == null || browserGateCard.IsDisposed)
            {
                browserGateCard = new BrowserGateCardWindow(delegate { return settings.ThemeMode; }, appIcon);
                browserGateCard.SiteDecisionSelected += OnBrowserSiteDecisionSelected;
                browserGateCard.TakeoverDecisionSelected += OnBrowserTakeoverDecisionSelected;
                browserGateCard.CaptureProtectionRequested += ApplyFormStealth;
            }
            return browserGateCard;
        }

        CollaborationCardWindow EnsureCollabWindow()
        {
            if (collabWindow == null || collabWindow.IsDisposed)
            {
                collabWindow = new CollaborationCardWindow(delegate { return settings.ThemeMode; }, appIcon);
                collabWindow.DecisionSubmitted += delegate(string intentId, string decision)
                {
                    hiveEngine.DecideCollaborationAsync(intentId, decision, delegate(bool ok, string msg)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            RefreshTrayMenu(); RefreshEdgeDock(null);
                            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                            if (!ok) ShowFloatingStatus(I18n.T("协作决定未提交，", "Team decision not sent. ") + msg, 4000);
                            List<CollaborationCardView> rem = hiveEngine.GetPendingCollaborations();
                            if (rem.Count > 0 && !bossHidden) EnsureCollabWindow().ShowCard(rem[0]);
                        });
                    });
                };
                collabWindow.RequestOpenWorkbench += delegate { OpenStudioForLeader(hiveEngine.ActiveBotId); };
                collabWindow.CaptureProtectionRequested += ApplyFormStealth;
            }
            return collabWindow;
        }

        AcceptanceCardWindow EnsureAcceptanceWindow()
        {
            if (acceptanceWindow == null || acceptanceWindow.IsDisposed)
            {
                acceptanceWindow = new AcceptanceCardWindow(delegate { return settings.ThemeMode; }, appIcon);
                acceptanceWindow.DecisionSubmitted += OnAcceptanceDecision;
                acceptanceWindow.RequestOpenArtifact += delegate(string botId, string artifactPath) { hiveEngine.OpenWorkspaceArtifact(botId, artifactPath); };
                acceptanceWindow.CaptureProtectionRequested += ApplyFormStealth;
            }
            return acceptanceWindow;
        }

        PetEggAdoptWindow EnsureEggAdoptWindow()
        {
            if (eggAdoptWindow == null || eggAdoptWindow.IsDisposed)
            {
                eggAdoptWindow = new PetEggAdoptWindow(delegate { return settings.ThemeMode; }, appIcon);
                eggAdoptWindow.AdoptConfirmed += delegate(string confirmedPath) { AdoptPetEggAsync(confirmedPath); };
                eggAdoptWindow.CaptureProtectionRequested += ApplyFormStealth;
            }
            return eggAdoptWindow;
        }

        VoiceBubbleWindow EnsureVoiceBubble()
        {
            if (voiceBubble == null || voiceBubble.IsDisposed)
            {
                voiceBubble = new VoiceBubbleWindow();
                voiceBubble.SetSizeAdjustment(settings.BubbleSizeAdjust);
                voiceBubble.ApplyPaletteForMode(settings.ThemeMode);
                voiceBubble.SetStealth(settings.StealthCapture);
                voiceBubble.RequestExpandChat += delegate
                {
                    if (shuttingDown) return;
                    if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) EnsureAiWindow().OpenForLeader(hiveEngine.ActiveBotId);
                    else EnsureAiWindow().OpenFresh();
                };
                voiceBubble.RequestStopVoice += delegate
                {
                    voiceDirectActive = false;
                    voiceEngine.CancelListening();
                    voiceEngine.StopSpeaking();
                    if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.HideQuietly();
                };
            }
            return voiceBubble;
        }

        ApprovalPopupWindow EnsureApprovalWindow()
        {
            if (approvalWindow == null || approvalWindow.IsDisposed)
            {
                approvalWindow = new ApprovalPopupWindow(delegate { return settings.ThemeMode; }, appIcon);
                approvalWindow.DecisionSubmitted += delegate(string approvalId, string decision)
                {
                    hiveEngine.DecideApprovalAsync(approvalId, decision, delegate(bool ok, string msg)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            RefreshTrayMenu();
                            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                            if (!ok) ShowFloatingStatus(I18n.T("操作决定未提交，", "Decision not sent. ") + msg, 4000);
                            List<AssistantApprovalView> rem = hiveEngine.GetPendingApprovals();
                            rem.RemoveAll(delegate(AssistantApprovalView a) { return a.Automatic; });
                            if (rem.Count > 0 && !bossHidden) EnsureApprovalWindow().ShowApproval(rem[0]);
                        });
                    });
                };
                approvalWindow.RequestOpenWorkbench += delegate { OpenStudioForLeader(hiveEngine.ActiveBotId); };
                approvalWindow.CaptureProtectionRequested += ApplyFormStealth;
            }
            return approvalWindow;
        }

        ClipboardWindow EnsureClipWindow()
        {
            if (clipWindow == null || clipWindow.IsDisposed)
            {
                clipWindow = new ClipboardWindow(clipboard, appIcon);
                clipWindow.ProtectStrip = ApplyFormStealth;
                clipWindow.NoteMenu = delegate(ClipItem item)
                {
                    string bot = string.IsNullOrEmpty(hiveEngine.ActiveBotId) ? settings.ActiveLeaderId : hiveEngine.ActiveBotId;
                    return CaptureActions.Menu(bot, item.Text, item.ImagePngBytes, reminders,
                        delegate(string feedback) { ShowFloatingStatus(feedback); },
                        delegate { InboxWindow.Open(clipWindow, WarmPalette.CreateForMode(settings.ThemeMode),
                            DetectDpi(clipWindow.Location), bot, reminders, hiveEngine, settings.StealthCapture); });
                };
                clipWindow.CaptureProtectionRequested += ApplyFormStealth;
                clipWindow.ThemeModeFunc = delegate { return settings.ThemeMode; };
                clipWindow.ApplyPaletteForMode(settings.ThemeMode);
                clipWindow.SendItemToAi += OnSendClipItemToAi;
                clipWindow.TranslateItem += OnTranslateClipItem;
                clipWindow.VisibleChanged += OnHelperWindowVisibilityChanged;
            }
            return clipWindow;
        }

        AiPopupWindow EnsureAiWindow()
        {
            if (aiWindow == null || aiWindow.IsDisposed)
            {
                aiWindow = new AiPopupWindow(settings, reminders, clipboard, hiveEngine, voiceEngine, appIcon);
                aiWindow.CaptureProtectionRequested += ApplyFormStealth;
                aiWindow.Activated += delegate { studioLastActive = false; };
                aiWindow.ApplyPaletteForMode(settings.ThemeMode);
                aiWindow.GetActivePetFunc = GetActivePet;
                aiWindow.CanPresent = delegate { return !shuttingDown && !bossHidden; };
                aiWindow.CaptureWindowFunc = CaptureForegroundWindowPng;
                aiWindow.RequestScreenSnipWithPrompt = delegate(string autoPrompt) { SnipForLeader(aiWindow.TargetBotId, autoPrompt); };
                aiWindow.RequestCreateLeader += delegate { PromptCreateNewLeader(); };
                aiWindow.RequestOpenApproval += delegate
                {
                    List<AssistantApprovalView> rem = hiveEngine.GetPendingApprovals();
                    if (rem.Count > 0) EnsureApprovalWindow().ShowApproval(rem[0]);
                };
                aiWindow.RequestOpenWorkbench += delegate { aiWindow.Hide(); OpenStudioForLeader(aiWindow.TargetBotId); };
                aiWindow.RequestTaskResult += delegate(RoutineItemDto t)
                {
                    if (t.PendingApprovalId.Length > 0) { OpenTaskApproval(t.PendingApprovalId); return; }
                    aiWindow.Hide();
                    OpenStudioForLeader(t.BotId);
                    if (studio != null) studio.LocateReport(t.ConversationId, "", t.Prompt, t.Running ? "" : t.LastRunAt);
                };
                aiWindow.RequestOpenAgenda += delegate
                {
                    if (shuttingDown || bossHidden) return;
                    aiWindow.Hide();
                    StudioWindow sw = EnsureStudio();
                    sw.SelectTab(6);
                    sw.ShowAndFocus();
                };
                aiWindow.ThinkingChanged += delegate(bool thinking) { aiThinking = thinking; if (thinking) WakeMainLoop(); };
                aiWindow.SaveCreatedPet = delegate(PetSpec created, string target)
                {
                    if (created == null || !petLibrary.AddAndSave(created))
                        return I18n.T("造型未保存，请检查磁盘空间或文件权限", "Look not saved. Check storage and permissions.");
                    if (!string.IsNullOrEmpty(target))
                    {
                        if (!hiveEngine.GetLeaders().Exists(delegate(LeaderBotView item) { return item.Id == target; }))
                            return I18n.T("造型已保存，原助手已不在列表中", "Look saved. Original assistant no longer available.");
                        settings.BindPetToLeader(target, created.Id);
                    }
                    if (target == hiveEngine.ActiveBotId || string.IsNullOrEmpty(hiveEngine.ActiveBotId))
                    {
                        settings.ActivePetId = created.Id;
                        pendingWelcomeDemo = "juggle";
                    }
                    settings.Save();
                    WakeMainLoop();
                    RefreshTrayMenu();
                    RefreshEdgeDock(null);
                    if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                    return settings.LastSaveFailed ? I18n.T("造型已保存，换装偏好未保存", "Look saved. Could not save your preference.") : I18n.T("已换上新造型「", "Wearing “") + created.GetName(settings.Language) + I18n.T("」", "”");
                };
                aiWindow.RequestOpenAiSettings += delegate { StudioWindow sw = EnsureStudio(); sw.SyncFromSettings(); sw.OpenAiTab(); };
                aiWindow.VisibleChanged += OnHelperWindowVisibilityChanged;
            }
            return aiWindow;
        }

        // ==================== VOICE & HIVE EVENTS ====================

        void ApplyVoiceConfig()
        {
            if (voiceEngine == null) return;
            string effectiveKey = AiClient.ServiceKey(settings.VoiceCloudUrl, settings.VoiceCloudKey, settings);
            int sfxVol = settings.GetVolumePercent();
            // Decouple TTS speaking volume from pet SFX mute so muting pet squeaks (sfxVol == 0)
            // never silently mutes explicit TTS "朗读" / "试听".
            int ttsVol = sfxVol <= 0 ? 78 : Math.Max(55, sfxVol);
            voiceEngine.Configure(settings.VoiceName, settings.GetVoiceRate(), ttsVol,
                settings.VoiceCloudUrl, effectiveKey, settings.VoiceCloudAsrModel,
                string.IsNullOrWhiteSpace(settings.VoiceCloudTtsModel) ? "" : settings.VoiceCloudUrl,
                effectiveKey, settings.VoiceCloudTtsModel, settings.VoiceCloudTtsVoice);
        }

        string voiceOrigin = "";
        volatile bool studioLastActive;

        // 两个输入窗口都可见时，按最近激活的对话选择听写目标。
        bool VoiceUsesQuickWindow
        {
            get { return aiWindow != null && !aiWindow.IsDisposed && aiWindow.Visible &&
                (!IsStudioChatOpen || !studioLastActive || studio.WindowState == FormWindowState.Minimized); }
        }

        string VoiceDestination()
        {
            if (VoiceUsesQuickWindow) return "popup/" + aiWindow.VoiceDestination;
            if (IsStudioChatOpen) return "studio/" + studio.VoiceDestination;
            return "desktop/" + hiveEngine.ActiveBotId + "/" + hiveEngine.ActiveConversationId;
        }

        void SetupVoiceEvents()
        {
            voiceEngine.ListeningChanged += delegate(bool listening)
            {
                if (IsDisposed || shuttingDown) return;
                if (listening) voiceOrigin = VoiceDestination();
                int generation = voiceEngine.ListeningGeneration;
                BeginInvoke((Action)delegate
                {
                    if (bossHidden && listening || generation != voiceEngine.ListeningGeneration) return;
                    if (Dictating(generation)) return;
                    if (listening && dictation != null) CloseDictation();
                    bool aiOpen = VoiceUsesQuickWindow;
                    bool studioChat = !aiOpen && IsStudioChatOpen;
                    if (studioChat || (!listening && studio != null && !studio.IsDisposed))
                        studio.OnVoiceListeningChangedFromHost(listening);
                    if (listening)
                    {
                        pendingReminderText = I18n.T("正在听你说...", "Listening…");
                        WakeMainLoop();
                        if (!aiOpen && !studioChat && !bossHidden)
                            EnsureVoiceBubble().ShowListening(GetVoiceBubbleAnchor(), GetActiveLeaderDisplayName(), I18n.T("正在听你说，可说口令或直接吩咐...", "Listening for a command or question…"));
                    }
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.SetVoiceListeningUi(listening && aiOpen);
                });
            };
            voiceEngine.SpeakingChanged += delegate(bool speaking)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.SetVoiceSpeakingUi(speaking);
                    if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.SetSpeakingActive(speaking);
                });
            };
            voiceEngine.InterimHeard += delegate(string text)
            {
                if (IsDisposed || shuttingDown) return;
                int generation = voiceEngine.ListeningGeneration;
                BeginInvoke((Action)delegate
                {
                    if (bossHidden || generation != voiceEngine.ListeningGeneration) return;
                    if (Dictating(generation)) { dictation.Heard(text, false); return; }
                    if (voiceOrigin.Length > 0 && voiceOrigin != VoiceDestination()) return;
                    if (VoiceUsesQuickWindow) aiWindow.OnVoiceInterim(text);
                    else if (IsStudioChatOpen) studio.OnVoiceInterimFromHost(text);
                    else if (!bossHidden) EnsureVoiceBubble().ShowListening(GetVoiceBubbleAnchor(), GetActiveLeaderDisplayName(), text);
                });
            };
            voiceEngine.FinalHeard += delegate(string text)
            {
                if (IsDisposed || shuttingDown || bossHidden) return;
                int generation = voiceEngine.ListeningGeneration;
                BeginInvoke((Action)delegate
                {
                    if (bossHidden || generation != voiceEngine.ListeningGeneration) return;
                    if (Dictating(generation)) { dictation.Heard(text, true); return; }
                    if (voiceOrigin.Length > 0 && voiceOrigin != VoiceDestination())
                    {
                        ShowFloatingStatus(I18n.T("对话已切换，这次听写没有发送", "Chat changed. Dictation was not sent."));
                        return;
                    }
                    HandleVoiceFinalHeard(text);
                });
            };
            voiceEngine.VoiceError += delegate(string err)
            {
                if (IsDisposed || shuttingDown) return;
                int generation = voiceEngine.ListeningGeneration;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown || bossHidden) return;
                    string cleanErr = string.IsNullOrWhiteSpace(err) ? I18n.T("刚才没听清楚，请再试一次", "I didn't catch that. Please try again.") : err.Trim();
                    if (generation != voiceEngine.ListeningGeneration) return;
                    if (Dictating(generation))
                    {
                        CloseDictation();
                        ShowFloatingStatus(cleanErr);
                        return;
                    }
                    // Always dismiss any stuck Listening bubble first so its animation stops cleanly.
                    if (voiceBubble != null && !voiceBubble.IsDisposed && voiceBubble.Visible)
                        voiceBubble.HideQuietly();

                    if (VoiceUsesQuickWindow)
                    {
                        aiWindow.SetVoiceListeningUi(false);
                        aiWindow.OnVoiceError(cleanErr);
                    }
                    else if (IsStudioChatOpen)
                    {
                        studio.OnVoiceListeningChangedFromHost(false);
                        studio.OnVoiceErrorFromHost(cleanErr);
                    }
                    else if (!bossHidden)
                    {
                        EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), cleanErr);
                    }
                    else
                    {
                        pendingReminderText = TruncateOneLine(cleanErr, 18);
                    }
                });
            };
        }

        string GetActiveLeaderDisplayName()
        {
            LeaderBotView lb = hiveEngine.GetActiveLeader();
            return (lb != null && !string.IsNullOrWhiteSpace(lb.Name)) ? lb.Name : GetActivePet().GetName(settings.Language);
        }

        Point GetVoiceBubbleAnchor()
        {
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly || !Visible)
                return EnsureEdgeDock().GetSlotEntryPoint(hiveEngine.ActiveBotId);
            return new Point((int)Math.Round(lastPetWorldX), (int)Math.Round(lastPetWorldY));
        }

        void SpeakForLeader(string botId, string text)
        {
            if (!shuttingDown && !string.IsNullOrWhiteSpace(text))
                voiceEngine.SpeakWithVoice(text, settings.GetVoiceForLeader(botId), settings.GetVoiceRateForLeader(botId));
        }

        void ShowFloatingStatus(string text)
        {
            if (!shuttingDown && !bossHidden && !string.IsNullOrWhiteSpace(text))
            {
                statusToastSeq++;
                if (statusToastTimer != null) statusToastTimer.Stop();
                EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), text);
            }
        }

        void ShowFloatingStatus(string text, int durationMs)
        {
            if (shuttingDown || bossHidden || string.IsNullOrWhiteSpace(text)) return;
            if (durationMs <= 0 || durationMs >= 4500) { ShowFloatingStatus(text); return; }

            int seq = ++statusToastSeq;
            EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), text);
            if (statusToastTimer == null)
            {
                statusToastTimer = new System.Windows.Forms.Timer();
                statusToastTimer.Tick += delegate
                {
                    if (statusToastTimer != null) statusToastTimer.Stop();
                    if (IsDisposed || shuttingDown || voiceEngine.IsListening || voiceEngine.IsSpeaking) return;
                    if (voiceBubble != null && !voiceBubble.IsDisposed && voiceBubble.Visible &&
                        !voiceBubble.Bounds.Contains(Cursor.Position))
                        voiceBubble.HideQuietly();
                };
            }
            statusToastTimer.Stop();
            statusToastTimer.Interval = Math.Max(600, durationMs);
            if (seq == statusToastSeq) statusToastTimer.Start();
        }

        // ==================== LIVING-PET A2A, TRACE, BROWSER GATE & KEEP-AWAKE ====================

        void UpdateKeepAwake(bool busy)
        {
            if (busy && shuttingDown) busy = false;
            if (busy == keepAwakeActive) return;
            keepAwakeActive = busy;
            try
            {
                SetThreadExecutionState(busy ? (ES_CONTINUOUS | ES_SYSTEM_REQUIRED) : ES_CONTINUOUS);
            }
            catch { }
        }

        void ClearKeepAwakeUnconditionally()
        {
            keepAwakeActive = false;
            try { SetThreadExecutionState(ES_CONTINUOUS); } catch { }
        }

        static string ResolveA2ASectionHint(string kind)
        {
            switch ((kind ?? "").Trim().ToLowerInvariant())
            {
                case "board_wake": return "board";
                case "delegation_in": return "delegation";
                case "team_handoff":
                case "team_admit":
                case "team_message":
                default: return "team";
            }
        }

        static string FormatFriendlyPeerRisk(string rawRisk)
        {
            string r = (rawRisk ?? "").Trim();
            if (r.Length == 0) return "";
            string low = r.ToLowerInvariant();
            if (low == "high" || low == "delete" || low == "danger")
                return I18n.T("高提醒：该操作可能改动文件或外发内容，请确认可信后再接单", "May change files or send content externally. Check the request before accepting.");
            if (low == "medium" || low == "change" || low == "write")
                return I18n.T("提示：执行过程中可能会写入本地工作区文件，仍需你把关", "May write files to your local workspace. Review the changes.");
            if (low == "low" || low == "read")
                return I18n.T("低风险：仅读取整理公开或指定内容，随时可取消", "Reads and organizes public or specified content. Cancel at any time.");
            return r;
        }

        static string FormatFriendlyPeerMeta(PeerContactAlertDto dto)
        {
            if (dto == null) return "";
            switch ((dto.Kind ?? "").Trim().ToLowerInvariant())
            {
                case "team_handoff": return I18n.T("局域网好友团队 · 跨机活体递活", "Local team · Shared task");
                case "team_admit": return I18n.T("局域网好友团队 · 新伙伴入队申请", "Local team · Join request");
                case "team_message": return I18n.T("局域网好友团队 · 好友桌宠捎话", "Local team · Message");
                case "board_wake": return I18n.T("多人跨账号协作板 · 有人 @ 你的桌宠", "Shared board · Mention");
                case "delegation_in": return I18n.T("跨公网防伪加密委托 · 随时可 5 秒撤回", "Encrypted request · Recall within 5 seconds");
                case "local_handoff": return I18n.T("本机多只桌宠 · 接力分工协同", "Local team · Shared work");
                default: return I18n.T("好友桌宠协作通知", "Team notification");
            }
        }

        static string FormatFriendlyTraceStatus(string rawStatus, string statusText, bool isPaused)
        {
            if (isPaused) return I18n.T("已暂停", "Paused");
            if (!I18n.English && !string.IsNullOrWhiteSpace(statusText)) return statusText.Trim();
            switch ((rawStatus ?? "").Trim().ToLowerInvariant())
            {
                case "running": return I18n.T("执行中", "Running");
                case "queued": return I18n.T("排队待命", "Queued");
                case "waiting_approval": return I18n.T("待你确认", "Review");
                case "awaiting_acceptance":
                case "waiting_owner": return I18n.T("待你验收", "Review result");
                case "completed":
                case "done": return I18n.T("已完成", "Done");
                case "failed":
                case "error": return I18n.T("遇到小问题", "Problem");
                case "cancelled":
                case "stopped": return I18n.T("已停下", "Stopped");
                case "paused": return I18n.T("已暂停", "Paused");
                default: return I18n.T("接力推进中", "In progress");
            }
        }

        PeerContactCardPayload BuildPeerContactCardPayload(PeerContactAlertDto dto)
        {
            if (dto == null) return null;
            string targetBot = !string.IsNullOrEmpty(dto.BotId) ? dto.BotId : hiveEngine.ActiveBotId;
            string targetName = !string.IsNullOrEmpty(targetBot) ? hiveEngine.GetBotName(targetBot) : GetActiveLeaderDisplayName();
            return new PeerContactCardPayload
            {
                AlertId = dto.AlertId ?? "",
                Kind = string.IsNullOrEmpty(dto.Kind) ? "team_handoff" : dto.Kind,
                PeerName = dto.PeerName ?? "",
                TargetPetName = targetName ?? "",
                Title = dto.Title ?? "",
                Summary = dto.Summary ?? "",
                RiskText = FormatFriendlyPeerRisk(dto.Risk),
                MetaText = FormatFriendlyPeerMeta(dto)
            };
        }

        PeerContactAlertDto FindActivePeerAlertForBot(string botId)
        {
            string bid = (botId ?? "").Trim();
            string mappedId;
            PeerContactAlertDto found;
            if (!string.IsNullOrEmpty(bid) && botLatestPeerAlertId.TryGetValue(bid, out mappedId) &&
                !string.IsNullOrEmpty(mappedId) && activePeerAlerts.TryGetValue(mappedId, out found) && found != null)
                return found;

            if (!string.IsNullOrEmpty(bid) && bid != "__local_main__")
            {
                foreach (PeerContactAlertDto a in activePeerAlerts.Values)
                    if (a != null && string.Equals(a.BotId, bid, StringComparison.Ordinal)) return a;
            }

            foreach (PeerContactAlertDto a in activePeerAlerts.Values)
                if (a != null) return a;
            return null;
        }

        void StoreActivePeerAlert(PeerContactAlertDto alert)
        {
            if (alert == null || string.IsNullOrEmpty(alert.AlertId)) return;
            activePeerAlerts[alert.AlertId] = alert;
            string bid = !string.IsNullOrEmpty(alert.BotId) ? alert.BotId : hiveEngine.ActiveBotId;
            if (!string.IsNullOrEmpty(bid)) botLatestPeerAlertId[bid] = alert.AlertId;
        }

        void RemoveActivePeerAlert(string alertId)
        {
            if (string.IsNullOrEmpty(alertId)) return;
            PeerContactAlertDto removed;
            if (!activePeerAlerts.TryGetValue(alertId, out removed)) return;
            activePeerAlerts.Remove(alertId);

            string bid = (removed != null && !string.IsNullOrEmpty(removed.BotId)) ? removed.BotId : null;
            if (!string.IsNullOrEmpty(bid))
            {
                string latest;
                if (botLatestPeerAlertId.TryGetValue(bid, out latest) && string.Equals(latest, alertId, StringComparison.Ordinal))
                {
                    botLatestPeerAlertId.Remove(bid);
                    foreach (PeerContactAlertDto rem in activePeerAlerts.Values)
                    {
                        if (rem != null && string.Equals(rem.BotId, bid, StringComparison.Ordinal))
                        {
                            botLatestPeerAlertId[bid] = rem.AlertId;
                            break;
                        }
                    }
                }
            }
        }

        string ResolvePeerPingLabelForSlot(string botId)
        {
            if (string.IsNullOrEmpty(botId) || botId == "__local_main__")
            {
                PeerContactAlertDto anyAlert = FindActivePeerAlertForBot(hiveEngine.ActiveBotId);
                return anyAlert != null ? DefaultPeerPingBadgeForKind(anyAlert.Kind, anyAlert.Title) : "";
            }
            string fromEngine = hiveEngine.GetBotPeerPingLabel(botId);
            if (!string.IsNullOrWhiteSpace(fromEngine)) return fromEngine.Trim();
            PeerContactAlertDto dto = FindActivePeerAlertForBot(botId);
            return dto != null ? DefaultPeerPingBadgeForKind(dto.Kind, dto.Title) : "";
        }

        static string DefaultPeerPingBadgeForKind(string kind, string fallbackTitle)
        {
            switch ((kind ?? "").Trim().ToLowerInvariant())
            {
                case "team_handoff": return I18n.T("好友宠递来一单", "New task");
                case "team_admit": return I18n.T("好友申请入队", "Join request");
                case "team_message": return I18n.T("好友宠来捎话", "Message");
                case "board_wake": return I18n.T("协作板叫你", "Board mention");
                case "delegation_in": return I18n.T("收到加密委托", "New request");
                case "local_handoff": return I18n.T("伙伴派来分工", "Task assigned");
                default: return !string.IsNullOrWhiteSpace(fallbackTitle) ? TruncateOneLine(fallbackTitle, 10) : I18n.T("好友宠来找你", "Pet update");
            }
        }

        void ClearPeerPingForBotAndRefresh(string botId)
        {
            if (!string.IsNullOrEmpty(botId)) hiveEngine.ClearBotPeerPing(botId);
            else
            {
                if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) hiveEngine.ClearBotPeerPing(hiveEngine.ActiveBotId);
                if (!string.IsNullOrEmpty(hiveEngine.SecretaryBotId)) hiveEngine.ClearBotPeerPing(hiveEngine.SecretaryBotId);
            }
            WakeMainLoop();
            RefreshEdgeDock(null);
            RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
        }

        void DismissPeerContactCardIfStale()
        {
            if (peerContactCard == null || peerContactCard.IsDisposed || !peerContactCard.Visible) return;
            string curId = peerContactCard.CurrentAlertId;
            if (string.IsNullOrEmpty(curId)) return;

            PeerContactAlertDto dto;
            if (!activePeerAlerts.TryGetValue(curId, out dto) || dto == null)
            {
                peerContactCard.DismissIfAlert(curId);
                return;
            }
            string bid = !string.IsNullOrEmpty(dto.BotId) ? dto.BotId : hiveEngine.ActiveBotId;
            if (!string.IsNullOrEmpty(bid) && string.IsNullOrEmpty(hiveEngine.GetBotPeerPingLabel(bid)))
            {
                RemoveActivePeerAlert(curId);
                peerContactCard.DismissIfAlert(curId);
            }
        }

        void PruneResolvedTeamAlerts(TeamStateDto team)
        {
            if (team == null || activePeerAlerts.Count == 0) return;
            HashSet<string> pendingHandoffs = new HashSet<string>(StringComparer.Ordinal);
            if (team.Handoffs != null)
            {
                for (int i = 0; i < team.Handoffs.Count; i++)
                {
                    TeamHandoffItemDto h = team.Handoffs[i];
                    if (h != null && h.Dir == "in" && h.Status == "waiting" && !string.IsNullOrEmpty(h.Id))
                        pendingHandoffs.Add(h.Id);
                }
            }
            HashSet<string> pendingJoins = new HashSet<string>(StringComparer.Ordinal);
            if (team.JoinRequests != null)
            {
                for (int i = 0; i < team.JoinRequests.Count; i++)
                {
                    TeamJoinReqDto jr = team.JoinRequests[i];
                    if (jr != null && !string.IsNullOrEmpty(jr.Id))
                        pendingJoins.Add(jr.Id);
                }
            }

            List<string> staleIds = null;
            foreach (PeerContactAlertDto a in activePeerAlerts.Values)
            {
                if (a == null) continue;
                bool resolved = false;
                if (a.Kind == "team_handoff" && !string.IsNullOrEmpty(a.HandoffId) && !pendingHandoffs.Contains(a.HandoffId))
                    resolved = true;
                else if (a.Kind == "team_admit" && !string.IsNullOrEmpty(a.MemberId) && !pendingJoins.Contains(a.MemberId))
                    resolved = true;
                if (resolved)
                {
                    if (staleIds == null) staleIds = new List<string>();
                    staleIds.Add(a.AlertId);
                }
            }
            if (staleIds != null)
            {
                for (int i = 0; i < staleIds.Count; i++)
                {
                    RemoveActivePeerAlert(staleIds[i]);
                    if (peerContactCard != null && !peerContactCard.IsDisposed)
                        peerContactCard.DismissIfAlert(staleIds[i]);
                }
            }
        }

        void OnPeerContactDecisionSelected(PeerContactCardPayload payload, string action)
        {
            if (shuttingDown || payload == null) return;
            PeerContactAlertDto dto = null;
            if (!string.IsNullOrEmpty(payload.AlertId))
                activePeerAlerts.TryGetValue(payload.AlertId, out dto);

            string kind = (dto != null && !string.IsNullOrEmpty(dto.Kind)) ? dto.Kind : (payload.Kind ?? "");
            string targetBotId = (dto != null && !string.IsNullOrEmpty(dto.BotId)) ? dto.BotId : hiveEngine.ActiveBotId;
            RemoveActivePeerAlert(payload.AlertId);

            if (action == "accept")
            {
                if (kind == "team_handoff" && dto != null && !string.IsNullOrEmpty(dto.HandoffId))
                {
                    hiveEngine.DecideTeamHandoffAsync(dto.HandoffId, true, "", delegate(bool ok, string msg, TeamStateDto st)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            if (!ok && !string.IsNullOrWhiteSpace(msg)) ShowFloatingStatus(I18n.T("接单没成功：", "Could not accept · ") + msg, 3600);
                            else if (ok) ShowFloatingStatus(I18n.T("已接下好友宠递来的活！", "Task accepted!"), 3200);
                            RefreshEdgeDock(null); RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                        });
                    });
                }
                else if (kind == "team_admit" && dto != null && !string.IsNullOrEmpty(dto.MemberId))
                {
                    hiveEngine.AdmitTeamMemberAsync(dto.MemberId, true, delegate(bool ok, string msg, TeamStateDto st)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            if (!ok && !string.IsNullOrWhiteSpace(msg)) ShowFloatingStatus(I18n.T("同意入队没成功：", "Could not approve · ") + msg, 3600);
                            else if (ok) ShowFloatingStatus(I18n.T("已同意好友宠加入团队！", "Member added!"), 3200);
                            RefreshEdgeDock(null); RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                        });
                    });
                }
                else if (kind == "delegation_in")
                {
                    OpenStudioToA2ATab("delegation");
                }
                else if (kind == "local_handoff")
                {
                    ShowFloatingStatus(I18n.T("已确认本机多宠接力分工", "Local team assignment confirmed."), 3200);
                }

                ClearPeerPingForBotAndRefresh(targetBotId);
                if (!bossHidden && !settings.Paused) audio.PlayPeerSend();
            }
            else if (action == "decline")
            {
                if (kind == "team_handoff" && dto != null && !string.IsNullOrEmpty(dto.HandoffId))
                {
                    hiveEngine.DecideTeamHandoffAsync(dto.HandoffId, false, I18n.T("暂不接单", "Not available"), delegate(bool ok, string msg, TeamStateDto st)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            ShowFloatingStatus(ok ? I18n.T("已婉拒这单协作", "Request declined.") : (I18n.T("婉拒没成功：", "Could not decline · ") + msg), 3200);
                            RefreshEdgeDock(null); RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                        });
                    });
                }
                else if (kind == "team_admit" && dto != null && !string.IsNullOrEmpty(dto.MemberId))
                {
                    hiveEngine.AdmitTeamMemberAsync(dto.MemberId, false, delegate(bool ok, string msg, TeamStateDto st)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            ShowFloatingStatus(ok ? I18n.T("已婉拒该入队申请", "Join request declined.") : (I18n.T("处理没成功：", "Action failed · ") + msg), 3200);
                            RefreshEdgeDock(null); RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                        });
                    });
                }
                else if (kind == "delegation_in" && dto != null && !string.IsNullOrEmpty(dto.LeaseId))
                {
                    hiveEngine.RevokeDelegationLeaseAsync(dto.LeaseId, delegate(bool ok, string msg)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            ShowFloatingStatus(ok ? I18n.T("已撤回该加密委托", "Request recalled.") : (I18n.T("撤回没成功：", "Could not recall · ") + msg), 3200);
                            RefreshEdgeDock(null); RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                        });
                    });
                }

                ClearPeerPingForBotAndRefresh(targetBotId);
            }
            else if (action == "open")
            {
                ClearPeerPingForBotAndRefresh(targetBotId);
                OpenStudioToA2ATab(ResolveA2ASectionHint(kind));
            }
            else
            {
                ClearPeerPingForBotAndRefresh(targetBotId);
            }
        }

        void HandleClearPeerAlertFromStudio(string alertIdOrBotId)
        {
            if (shuttingDown) return;
            string key = (alertIdOrBotId ?? "").Trim();

            if (string.IsNullOrEmpty(key))
            {
                List<string> botIds = new List<string>(botLatestPeerAlertId.Keys);
                activePeerAlerts.Clear();
                botLatestPeerAlertId.Clear();
                if (peerContactCard != null && !peerContactCard.IsDisposed) peerContactCard.DismissIfAlert(null);
                for (int i = 0; i < botIds.Count; i++) hiveEngine.ClearBotPeerPing(botIds[i]);
                if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) hiveEngine.ClearBotPeerPing(hiveEngine.ActiveBotId);
                if (!string.IsNullOrEmpty(hiveEngine.SecretaryBotId)) hiveEngine.ClearBotPeerPing(hiveEngine.SecretaryBotId);
            }
            else
            {
                string resolvedBotId = null;
                string matchedAlertId = null;
                PeerContactAlertDto found;
                if (activePeerAlerts.TryGetValue(key, out found) && found != null)
                {
                    matchedAlertId = found.AlertId;
                    resolvedBotId = found.BotId;
                }
                else
                {
                    foreach (PeerContactAlertDto a in activePeerAlerts.Values)
                    {
                        if (a == null) continue;
                        if (string.Equals(a.HandoffId, key, StringComparison.Ordinal) ||
                            string.Equals(a.MemberId, key, StringComparison.Ordinal) ||
                            string.Equals(a.LeaseId, key, StringComparison.Ordinal) ||
                            string.Equals(a.BoardId, key, StringComparison.Ordinal) ||
                            string.Equals(a.BotId, key, StringComparison.Ordinal))
                        {
                            matchedAlertId = a.AlertId;
                            resolvedBotId = a.BotId;
                            break;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(matchedAlertId))
                {
                    RemoveActivePeerAlert(matchedAlertId);
                    if (peerContactCard != null && !peerContactCard.IsDisposed)
                        peerContactCard.DismissIfAlert(matchedAlertId);
                }
                else if (peerContactCard != null && !peerContactCard.IsDisposed)
                {
                    peerContactCard.DismissIfAlert(key);
                }

                if (!string.IsNullOrEmpty(resolvedBotId)) hiveEngine.ClearBotPeerPing(resolvedBotId);
                hiveEngine.ClearBotPeerPing(key);
                if (string.IsNullOrEmpty(resolvedBotId))
                {
                    if (!string.IsNullOrEmpty(hiveEngine.SecretaryBotId) && FindActivePeerAlertForBot(hiveEngine.SecretaryBotId) == null)
                        hiveEngine.ClearBotPeerPing(hiveEngine.SecretaryBotId);
                    if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId) && FindActivePeerAlertForBot(hiveEngine.ActiveBotId) == null)
                        hiveEngine.ClearBotPeerPing(hiveEngine.ActiveBotId);
                }
            }

            WakeMainLoop();
            RefreshEdgeDock(null);
            RefreshTrayMenu();
        }

        DelegationTraceCardPayload MapWorkTraceToCardPayload(WorkTraceDto trace, string fallbackBotId)
        {
            string fallbackName = !string.IsNullOrEmpty(fallbackBotId) ? hiveEngine.GetBotName(fallbackBotId) : GetActiveLeaderDisplayName();
            if (trace == null)
            {
                return new DelegationTraceCardPayload
                {
                    WorkRootId = "",
                    Objective = I18n.T("当前没有正在进行的多宠接力分工", "No local collaboration in progress."),
                    OwnerName = fallbackName,
                    StatusText = I18n.T("空闲待命", "Ready"),
                    SpendText = "",
                    Nodes = new List<DelegationTraceNodeItem>()
                };
            }

            Dictionary<string, bool> pausedByBot = new Dictionary<string, bool>(StringComparer.Ordinal);
            List<LeaderBotView> leaders = hiveEngine.GetLeaders();
            for (int i = 0; i < leaders.Count; i++)
                if (leaders[i] != null && !string.IsNullOrEmpty(leaders[i].Id))
                    pausedByBot[leaders[i].Id] = leaders[i].IsPaused;

            DelegationTraceCardPayload payload = new DelegationTraceCardPayload
            {
                WorkRootId = trace.WorkRootId ?? "",
                Objective = !string.IsNullOrWhiteSpace(trace.Objective) ? trace.Objective.Trim() : I18n.T("本机多只桌宠正在接力协作", "Your pets are working together."),
                OwnerName = !string.IsNullOrWhiteSpace(trace.OwnerName) ? trace.OwnerName.Trim() : fallbackName,
                StatusText = FormatFriendlyTraceStatus(trace.Status, trace.StatusText, false),
                SpendText = trace.SpendText ?? "",
                Nodes = new List<DelegationTraceNodeItem>()
            };

            if (trace.Nodes != null)
            {
                for (int i = 0; i < trace.Nodes.Count; i++)
                {
                    WorkTraceNodeDto n = trace.Nodes[i];
                    if (n == null) continue;
                    bool paused = false;
                    if (!string.IsNullOrEmpty(n.BotId)) pausedByBot.TryGetValue(n.BotId, out paused);
                    if (!paused && (string.Equals(n.Status, "paused", StringComparison.OrdinalIgnoreCase) ||
                                    I18n.IsPaused(n.StatusText)))
                        paused = true;

                    payload.Nodes.Add(new DelegationTraceNodeItem
                    {
                        BotId = n.BotId ?? "",
                        BotName = !string.IsNullOrWhiteSpace(n.BotName)
                            ? n.BotName.Trim()
                            : (!string.IsNullOrEmpty(n.BotId) ? hiveEngine.GetBotName(n.BotId) : I18n.T("帮手桌宠", "Helper")),
                        Objective = !string.IsNullOrWhiteSpace(n.Objective)
                            ? n.Objective.Trim()
                            : (!string.IsNullOrWhiteSpace(n.Note) ? n.Note.Trim() : I18n.T("正在跟进当前分工", "Following up")),
                        StatusText = FormatFriendlyTraceStatus(n.Status, n.StatusText, paused),
                        Depth = n.Depth,
                        IsPaused = paused
                    });
                }
            }
            return payload;
        }

        void OpenDelegationTraceForBot(string botId)
        {
            if (shuttingDown) return;
            string targetBot = (string.IsNullOrEmpty(botId) || botId == "__local_main__") ? hiveEngine.ActiveBotId : botId;
            if (!hiveEngine.IsReady)
            {
                ShowFloatingStatus(I18n.T("后台助理正在唤醒中，稍候即可查看多宠接力进展", "Starting up. Check team progress shortly."), 3200);
                return;
            }
            lastTraceBotId = targetBot ?? "";
            hiveEngine.GetWorkTraceAsync(targetBot, delegate(WorkTraceDto trace)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown || bossHidden) return;
                    EnsureDelegationTraceCard().ShowCard(MapWorkTraceToCardPayload(trace, targetBot));
                });
            });
        }

        void OnTraceToggleBotPause(string botId, bool wantPaused)
        {
            if (shuttingDown || string.IsNullOrEmpty(botId)) return;
            hiveEngine.PauseOrResumeBotAsync(botId, wantPaused, delegate(bool ok, string msg)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (!string.IsNullOrWhiteSpace(msg)) ShowFloatingStatus(msg, 2800);
                    RefreshEdgeDock(null);
                    if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
                    if (delegationTraceCard != null && !delegationTraceCard.IsDisposed && delegationTraceCard.Visible)
                    {
                        string refreshBot = !string.IsNullOrEmpty(lastTraceBotId) ? lastTraceBotId : botId;
                        hiveEngine.GetWorkTraceAsync(refreshBot, delegate(WorkTraceDto updated)
                        {
                            if (IsDisposed || shuttingDown) return;
                            BeginInvoke((Action)delegate
                            {
                                if (delegationTraceCard != null && !delegationTraceCard.IsDisposed && delegationTraceCard.Visible && updated != null)
                                    delegationTraceCard.UpdateTrace(MapWorkTraceToCardPayload(updated, refreshBot));
                            });
                        });
                    }
                });
            });
        }

        void OnBrowserSiteDecisionSelected(string botId, string host, bool allow)
        {
            if (shuttingDown || decidingBrowser) return;
            hiveEngine.DecideBrowserSiteAsync(botId, host, allow, BrowserDecisionCallback());
        }

        void OnBrowserTakeoverDecisionSelected(string botId, string action)
        {
            if (shuttingDown || decidingBrowser) return;
            if (pendingBrowser.Count == 0 || !pendingBrowser[0].NeedsTakeover || pendingBrowser[0].BotId != botId) return;
            hiveEngine.ToggleBrowserTakeoverAsync(botId, action, pendingBrowser[0].SessionId, BrowserDecisionCallback());
        }

        void ConfirmVoiceCommand(string message, bool speakAloud)
        {
            if (shuttingDown) return;
            string botId = hiveEngine.ActiveBotId;
            if (!bossHidden) EnsureVoiceBubble().ShowSpeaking(GetVoiceBubbleAnchor(), GetActiveLeaderDisplayName(), message);
            pendingReminderText = TruncateOneLine(message, 16);
            WakeMainLoop();
            if (speakAloud && settings.VoiceAutoSpeak) SpeakForLeader(botId, message);
        }

        void HandleVoiceFinalHeard(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;

            if (shuttingDown || bossHidden) return;

            if (VoiceUsesQuickWindow)
            { aiWindow.OnVoiceFinal(text, settings.VoiceAutoSend); return; }

            if (IsStudioChatOpen)
            { studio.OnVoiceFinalFromHost(text); return; }

            VoiceCommand cmd;
            if (VoiceEngine.TryParseVoiceCommand(text, out cmd) && cmd != null && cmd.Kind != VoiceCommandKind.None && TryExecuteVoiceCommand(cmd))
                return;
            RoutineItemDto routine;
            if (!settings.VoiceAutoSend || ReminderEngine.TryRoutineRequest(text, out routine))
            {
                if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.HideQuietly();
                AiPopupWindow review = EnsureAiWindow();
                review.OpenForLeader(hiveEngine.ActiveBotId);
                review.OnVoiceFinal(text, settings.VoiceAutoSend);
                return;
            }
            string reply;
            bool applied;
            if (reminders.TryHandleLocalMessage(text, hiveEngine.ActiveBotId, out reply, out applied))
            {
                if (!applied)
                {
                    AiPopupWindow retry = EnsureAiWindow();
                    retry.OpenForLeader(hiveEngine.ActiveBotId);
                    retry.OnVoiceFinal(text, false);
                }
                ConfirmVoiceCommand(reply, true);
                return;
            }

            if (hiveEngine.IsReady)
            {
                string leaderId = hiveEngine.ActiveBotId, leaderName = GetActiveLeaderDisplayName();
                if (voiceDirectActive || hiveEngine.IsConversationBusy(leaderId, hiveEngine.ActiveConversationId))
                {
                    AiPopupWindow pending = EnsureAiWindow();
                    pending.OpenForLeader(leaderId);
                    pending.OnVoiceFinal(text, false);
                    return;
                }
                voiceDirectActive = true; voiceDirectBotId = leaderId;
                voiceDirectConvId = hiveEngine.ActiveConversationId; voiceReplyParts.Clear();
                if (!bossHidden) EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), I18n.T("收到「", "Received “") + TruncateOneLine(text, 20) + I18n.T("」，", "”. ") + leaderName + I18n.T(" 正在处理...", " is working…"));
                hiveEngine.SendToConversationAsync(leaderId, voiceDirectConvId, text, null, null,
                    delegate(string cid, string notice) { if (!IsDisposed && !shuttingDown) BeginInvoke((Action)delegate { if (voiceDirectActive && leaderId == voiceDirectBotId) voiceDirectConvId = cid; }); },
                    delegate(string err) { if (!IsDisposed && !shuttingDown) BeginInvoke((Action)delegate { voiceDirectActive = false; if (!bossHidden) EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), I18n.T("没发送成功：", "Could not send · ") + err); }); });
                return;
            }

            AiPopupWindow aw = EnsureAiWindow();
            if (!aw.Visible) aw.OpenFresh();
            aw.OnVoiceFinal(text, settings.VoiceAutoSend);
        }

        bool TryExecuteVoiceCommand(VoiceCommand cmd)
        {
            switch (cmd.Kind)
            {
                case VoiceCommandKind.DockToEdge:
                    StartScurryMainPetToEdge();
                    ConfirmVoiceCommand(settings.DockOnLeft ? I18n.T("好嘞，我先缩回左边缘待命，叫我随时出来！", "I'll wait on the left edge. Call me anytime!") : I18n.T("好嘞，我先缩回右边缘待命，叫我随时出来！", "I'll wait on the right edge. Call me anytime!"), true);
                    return true;
                case VoiceCommandKind.StayPut:
                    SetFollowMode(PetFollowMode.StayPut, false);
                    ConfirmVoiceCommand(I18n.T("明白，我就在原地乖乖趴着，不乱跑啦！", "I'll stay right here!"), true);
                    return true;
                case VoiceCommandKind.FollowMouse:
                    SetFollowMode(PetFollowMode.FollowMouse, false);
                    ConfirmVoiceCommand(I18n.T("来啦！我继续跟着鼠标陪你干活！", "Here I am! Following your cursor again."), true);
                    return true;
                case VoiceCommandKind.SwitchLeader:
                    LeaderBotView matched = FindLeaderByVoiceName(cmd.TargetName);
                    if (matched == null)
                        return false; // No matching leader (e.g. "换成英文") -> treat phrase as normal chat input!
                    PromoteLeaderToMainPet(matched.Id, false, Point.Empty);
                    string reply = I18n.T("你好呀，", "Hi, ") + matched.Name + I18n.T(" 上场陪你啦！", " is here!");
                    if (!bossHidden) EnsureVoiceBubble().ShowSpeaking(GetVoiceBubbleAnchor(), matched.Name, reply);
                    if (settings.VoiceAutoSpeak) SpeakForLeader(matched.Id, reply);
                    return true;
                case VoiceCommandKind.SilenceVoice:
                    voiceEngine.StopSpeaking();
                    return true;
                case VoiceCommandKind.StopWork:
                    voiceDirectActive = false; voiceEngine.StopSpeaking(); voiceEngine.CancelListening();
                    hiveEngine.StopGenerationAsync();
                    if (scurryActive) CancelScurry();
                    if (!bossHidden) EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), I18n.T("好，已停下并安静待命", "Stopped. I'll wait quietly."));
                    return true;
                case VoiceCommandKind.OpenWorkbench:
                    OpenStudioForLeader(hiveEngine.ActiveBotId);
                    ConfirmVoiceCommand(I18n.T("好嘞，已为你打开对话工作台！", "Studio is open!"), true);
                    return true;
                default:
                    return false;
            }
        }

        LeaderBotView FindLeaderByVoiceName(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName)) return null;
            string q = targetName.Trim();
            List<LeaderBotView> leaders = hiveEngine.GetLeaders();
            if (leaders == null || leaders.Count == 0) return null;

            for (int i = 0; i < leaders.Count; i++)
                if (string.Equals(leaders[i].Name, q, StringComparison.OrdinalIgnoreCase)) return leaders[i];
            for (int i = 0; i < leaders.Count; i++)
            {
                string n = leaders[i].Name ?? "";
                if (n.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 || (n.Length >= 2 && q.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0))
                    return leaders[i];
            }
            for (int i = 0; i < leaders.Count; i++)
            {
                PetSpec spec = petLibrary.FindById(settings.GetPetForLeader(leaders[i].Id, i));
                string pn = spec != null ? (spec.GetName(settings.Language) ?? "") : "";
                if (!string.IsNullOrEmpty(pn) && pn.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return leaders[i];
            }
            return null;
        }

        static string TruncateOneLine(string raw, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length <= maxLen ? s : (s.Substring(0, maxLen) + "…");
        }

        void SetupHiveEngineEvents()
        {
            hiveEngine.TaskNotice += OnTaskNotice;
            hiveEngine.ReadyChanged += delegate(bool ok, string msg)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (ok)
                    {
                        EnsureLeaderPetBindings();
                        if (settings.FollowMode == (int)PetFollowMode.EdgeOnly && settings.EdgeDockedLeaders.Count == 0 && !string.IsNullOrEmpty(hiveEngine.ActiveBotId))
                        { settings.EdgeDockedLeaders.Add(hiveEngine.ActiveBotId); settings.Save(); }
                        if (pendingAiSync || !string.IsNullOrWhiteSpace(settings.AiApiKey) ||
                            HiveEngineHost.IsLocalModel(settings.AiProviderIndex, settings.AiBaseUrl))
                            SyncAiSettingsToHiveNow(true);
                        FlushPendingTodoSyncs();
                        ShowPendingDecisions();
                        UpdateKeepAwake(hiveEngine.IsAnyWorkActive);
                        CheckMissedRoutinesOnce();
                    }
                    else
                    {
                        // 进程重启后网页会话已失效，仍待处理的验收由引擎按任务号恢复。
                        pendingBrowser.Clear();
                        pendingAcceptances.Clear();
                        if (browserGateCard != null && !browserGateCard.IsDisposed) browserGateCard.DismissIfMatches("", "");
                        if (acceptanceWindow != null && !acceptanceWindow.IsDisposed) acceptanceWindow.Hide();
                    }
                    RefreshEdgeDock(null); RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) { studio.RefreshLeadersUi(); studio.RefreshA2AState(); }
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                });
            };

            hiveEngine.SwarmStatusChanged += delegate(SwarmStatusSnapshot snap)
            {
                if (IsDisposed || shuttingDown || snap == null) return;
                BeginInvoke((Action)delegate
                {
                    aiThinking = (snap.Emotion == "thinking" || snap.Emotion == "searching" || snap.Emotion == "working" || snap.Emotion == "writing");
                    if (!string.IsNullOrEmpty(snap.BubbleText)) { pendingReminderText = snap.BubbleText; WakeMainLoop(); }
                    if (!snap.Quiet && snap.Emotion == "done") { pendingWelcomeDemo = "spin"; WakeMainLoop(); }
                    else if (!snap.Quiet && snap.Emotion == "waiting") audio.Play("squeak");
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.OnSwarmStatusChanged(snap);
                    RefreshEdgeDock(null); RefreshTrayMenu();
                });
            };

            hiveEngine.BotStatesChanged += delegate
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    RefreshEdgeDock(null);
                    if (hiveEngine.GetBotWorkState(hiveEngine.ActiveBotId) != PetWorkState.None) WakeMainLoop();
                    if (collabWindow != null && !collabWindow.IsDisposed && collabWindow.Visible && !string.IsNullOrEmpty(collabWindow.CurrentIntentId))
                    {
                        bool stillPending = false;
                        foreach (CollaborationCardView c in hiveEngine.GetPendingCollaborations())
                            if (c.Id == collabWindow.CurrentIntentId) { stillPending = true; break; }
                        if (!stillPending) collabWindow.DismissIfMatches(collabWindow.CurrentIntentId);
                    }
                    DismissPeerContactCardIfStale();
                });
            };

            hiveEngine.MessageUpdated += delegate(AssistantMessageView mv)
            {
                if (IsDisposed || shuttingDown || mv == null || mv.Role != "assistant") return;
                BeginInvoke((Action)delegate
                {
                    if (!voiceDirectActive) return;
                    bool matches = !string.IsNullOrEmpty(voiceDirectConvId) ? mv.ConversationId == voiceDirectConvId :
                        !string.IsNullOrEmpty(voiceDirectBotId) && mv.BotId == voiceDirectBotId;
                    if (!matches) return;
                    if (string.IsNullOrEmpty(voiceDirectConvId)) voiceDirectConvId = mv.ConversationId;
                    int existing = voiceReplyParts.FindIndex(delegate(AssistantMessageView item) { return item.Id == mv.Id; });
                    if (existing < 0) voiceReplyParts.Add(mv); else voiceReplyParts[existing] = mv;
                    bool aiOpen = (aiWindow != null && !aiWindow.IsDisposed && aiWindow.Visible);
                    if (!string.IsNullOrWhiteSpace(mv.Text))
                    {
                        if (!aiOpen && !bossHidden)
                            EnsureVoiceBubble().ShowSpeaking(GetVoiceBubbleAnchor(), hiveEngine.GetBotName(voiceDirectBotId), TruncateOneLine(mv.Text, 90));
                    }
                    else if (!string.IsNullOrWhiteSpace(mv.ActiveToolTitle) && !aiOpen && !bossHidden)
                        EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), hiveEngine.GetBotName(voiceDirectBotId) + I18n.T(" 正在", " is ") + mv.ActiveToolTitle + "...");
                });
            };

            hiveEngine.TurnFinished += delegate(string cid, string mid, string status)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (!voiceDirectActive) return;
                    if (string.IsNullOrEmpty(voiceDirectConvId) || cid != voiceDirectConvId) return;
                    string targetBot = voiceDirectBotId, replyText = ConversationAnswer.ReadTurn(voiceReplyParts, mid);
                    voiceReplyParts.Clear();
                    voiceDirectActive = false;
                    if ((aiWindow != null && !aiWindow.IsDisposed && aiWindow.Visible) || bossHidden) return;
                    if (status == "done" && !string.IsNullOrWhiteSpace(replyText))
                    {
                        EnsureVoiceBubble().ShowSpeaking(GetVoiceBubbleAnchor(), hiveEngine.GetBotName(targetBot), TruncateOneLine(replyText, 100));
                        if (settings.VoiceAutoSpeak) SpeakForLeader(targetBot, replyText);
                    }
                    else if (status == "error")
                        EnsureVoiceBubble().ShowStatus(GetVoiceBubbleAnchor(), I18n.T("刚才处理遇到点小问题，点「展开」查看详情", "Something went wrong. Open the chat for details."));
                });
            };

            hiveEngine.ApprovalRequested += delegate(AssistantApprovalView ap)
            {
                if (IsDisposed || shuttingDown || ap == null) return;
                BeginInvoke((Action)delegate
                {
                    if (ap.Automatic)
                    {
                        AlertTaskApproval(ap);
                        RefreshEdgeDock(null); RefreshTrayMenu();
                        if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                        return;
                    }
                    pendingReminderText = I18n.T("等你点一下确认!", "Your call!");
                    audio.Play("squeak"); WakeMainLoop();
                    RefreshEdgeDock(null); RefreshTrayMenu();
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                    if (!bossHidden && (approvalWindow == null || approvalWindow.IsDisposed || !approvalWindow.Visible))
                        EnsureApprovalWindow().ShowApproval(ap);
                });
            };

            hiveEngine.ApprovalResolved += delegate(string approvalId, string status)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    ForgetTaskToast("approval/" + approvalId);
                    if (approvalWindow != null && !approvalWindow.IsDisposed) approvalWindow.DismissIfMatches(approvalId);
                    RefreshEdgeDock(null); RefreshTrayMenu();
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                });
            };

            hiveEngine.CollaborationRequested += delegate(CollaborationCardView card)
            {
                if (IsDisposed || shuttingDown || card == null) return;
                BeginInvoke((Action)delegate
                {
                    pendingReminderText = card.FromBotName + I18n.T(" 想请你点个头", " needs approval");
                    audio.Play("squeak"); WakeMainLoop();
                    RefreshEdgeDock(null); RefreshTrayMenu();
                    if (!bossHidden && (collabWindow == null || collabWindow.IsDisposed || !collabWindow.Visible))
                        EnsureCollabWindow().ShowCard(card);
                });
            };

            hiveEngine.AcceptanceRequested += delegate(AcceptanceCardView card)
            {
                if (IsDisposed || shuttingDown || card == null || string.IsNullOrEmpty(card.TaskId)) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    foreach (AcceptanceCardView waiting in pendingAcceptances)
                        if (waiting.TaskId == card.TaskId) return;
                    pendingAcceptances.Enqueue(card);
                    if (!bossHidden)
                    {
                        pendingReminderText = card.BotName + I18n.T(" 有成果等你验收", " has a result for you");
                        audio.Play("squeak");
                        WakeMainLoop();
                    }
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    ShowPendingAcceptance();
                });
            };
            hiveEngine.AcceptanceClosed += delegate(string taskId)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate { if (!shuttingDown) CloseAcceptance(taskId); });
            };

            hiveEngine.LeadersChanged += delegate
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    EnsureLeaderPetBindings();
                    RefreshEdgeDock(null); RefreshTrayMenu();
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                    if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
                });
            };

            hiveEngine.HandbookSyncError += delegate(string err)
            {
                if (IsDisposed || shuttingDown || string.IsNullOrWhiteSpace(err)) return;
                BeginInvoke((Action)delegate
                {
                    string clean = TruncateOneLine(err, 68);
                    ShowFloatingStatus(clean.IndexOf(I18n.T("守则", "Instructions"), StringComparison.Ordinal) >= 0 ? clean : (I18n.T("工作守则自动同步遇到问题：", "Could not sync instructions · ") + clean));
                });
            };

            hiveEngine.PeerContactAlert += delegate(PeerContactAlertDto alert)
            {
                if (IsDisposed || shuttingDown || alert == null) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    StoreActivePeerAlert(alert);
                    string effectiveBotId = !string.IsNullOrEmpty(alert.BotId) ? alert.BotId : hiveEngine.ActiveBotId;
                    WakeMainLoop();
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();

                    if (!bossHidden && !settings.Paused)
                    {
                        audio.PlayPeerPing();
                        if (settings.VoiceAutoSpeak && !voiceEngine.IsListening)
                        {
                            string peer = (alert.PeerName ?? "").Trim();
                            string title = (alert.Title ?? "").Trim();
                            string spoken;
                            if (!string.IsNullOrEmpty(peer) && !string.IsNullOrEmpty(title) && title.IndexOf(peer, StringComparison.Ordinal) < 0)
                                spoken = peer + I18n.T("的桌宠来找你啦，", "'s pet says ") + title;
                            else if (!string.IsNullOrEmpty(title))
                                spoken = I18n.T("好友桌宠来找你啦，", "A pet says ") + title;
                            else if (!string.IsNullOrEmpty(peer))
                                spoken = peer + I18n.T("的桌宠来找你啦", "'s pet is here");
                            else
                                spoken = I18n.T("有好友桌宠发来新的协作消息", "New team message");
                            SpeakForLeader(effectiveBotId, spoken);
                        }
                    }

                    if (!bossHidden)
                        EnsurePeerContactCard().ShowCard(BuildPeerContactCardPayload(alert));
                });
            };

            hiveEngine.PeerOutgoingPulse += delegate(string botId, string summary)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    if (!bossHidden && !settings.Paused) audio.PlayPeerSend();
                    WakeMainLoop();
                    RefreshEdgeDock(null);
                    bool studioFocused = (studio != null && !studio.IsDisposed && studio.Visible && (studio.ContainsFocus || Form.ActiveForm == studio));
                    if (!studioFocused && !string.IsNullOrWhiteSpace(summary))
                        ShowFloatingStatus(summary, 3200);
                });
            };

            hiveEngine.TeamStateUpdated += delegate(TeamStateDto team)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    PruneResolvedTeamAlerts(team);
                    DismissPeerContactCardIfStale();
                    WakeMainLoop();
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                });
            };

            hiveEngine.BoardUpdated += delegate(string boardId)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    DismissPeerContactCardIfStale();
                    RefreshEdgeDock(null);
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                });
            };

            hiveEngine.DelegationUpdated += delegate(string reason)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    DismissPeerContactCardIfStale();
                    RefreshEdgeDock(null);
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                });
            };

            hiveEngine.GoalUpdated += delegate(GoalItemDto goal)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    RefreshEdgeDock(null);
                    if (studio != null && !studio.IsDisposed) studio.RefreshA2AState();
                });
            };

            hiveEngine.BrowserGateRequested += delegate(BrowserStatusDto dto)
            {
                if (IsDisposed || shuttingDown || dto == null) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    if (!dto.NeedsTakeover && string.IsNullOrWhiteSpace(dto.PendingSiteHost)) return;

                    string botId = !string.IsNullOrEmpty(dto.BotId) ? dto.BotId : hiveEngine.ActiveBotId;
                    string botName = !string.IsNullOrEmpty(botId) ? hiveEngine.GetBotName(botId) : GetActiveLeaderDisplayName();
                    string host = (dto.PendingSiteHost ?? "").Trim();
                    if (host.Length == 0 && !string.IsNullOrWhiteSpace(dto.ActiveUrl))
                    {
                        Uri u;
                        if (Uri.TryCreate(dto.ActiveUrl.Trim(), UriKind.Absolute, out u) && u != null && !string.IsNullOrEmpty(u.Host))
                            host = u.Host;
                    }
                    if (host.Length == 0) host = !string.IsNullOrWhiteSpace(dto.ActiveTitle) ? dto.ActiveTitle.Trim() : I18n.T("目标网站", "Website");

                    if (!settings.Paused) audio.Play("squeak");
                    WakeMainLoop();
                    RefreshEdgeDock(null);
                    QueueBrowserCard(new BrowserGateCardPayload
                    {
                        BotId = botId ?? "",
                        BotName = botName ?? I18n.T("小蜜", "Honey"),
                        Host = host,
                        NeedsTakeover = dto.NeedsTakeover && string.IsNullOrWhiteSpace(dto.PendingSiteHost),
                        ManualTakeover = dto.ManualTakeover,
                        SessionId = dto.SessionId,
                        Url = dto.ActiveUrl ?? "",
                        ReasonText = (dto.PausedReason ?? "").Trim()
                    });
                });
            };

            hiveEngine.BusyRunStateChanged += delegate(bool busy)
            {
                if (IsDisposed || shuttingDown) return;
                try
                {
                    if (IsHandleCreated) BeginInvoke((Action)delegate { UpdateKeepAwake(busy); });
                }
                catch { }
            };
        }

        void SyncAiSettingsToHiveNow(bool notifyOnFailure)
        {
            if (IsDisposed || shuttingDown) return;
            if (!hiveEngine.IsReady)
            {
                pendingAiSync = true;
                return;
            }
            pendingAiSync = false;
            int seq = ++aiSyncSeq;
            hiveEngine.SyncSettingsFromPetAsync(settings, delegate(bool ok, string msg)
            {
                if (IsDisposed || shuttingDown) return;
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (IsDisposed || shuttingDown || seq != aiSyncSeq) return;
                        if (studio != null && !studio.IsDisposed)
                        {
                            studio.RefreshAssistantStatus();
                            studio.Invalidate();
                        }
                        if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                        RefreshTrayMenu();
                        if (!ok && notifyOnFailure)
                        {
                            string detail = string.IsNullOrWhiteSpace(msg) ? I18n.T("请检查接口地址、模型名称或密钥", "Check the endpoint, model name or API key.") : TruncateOneLine(msg, 58);
                            ShowFloatingStatus(I18n.T("模型未同步 · ", "Model not synced · ") + detail);
                        }
                    });
                }
                catch { }
            }, true);
        }

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e == null || e.Mode != PowerModes.Resume || shuttingDown || IsDisposed) return;
            try
            {
                if (IsHandleCreated)
                    BeginInvoke((Action)HandleSystemResume);
            }
            catch { }
        }

        void HandleSystemResume()
        {
            if (IsDisposed || shuttingDown) return;
            hiveEngine.EnsureAliveAsync();

            if (resumeRoutineTimer != null)
            {
                resumeRoutineTimer.Stop();
                resumeRoutineTimer.Dispose();
                resumeRoutineTimer = null;
            }
            resumeRoutineTimer = new System.Windows.Forms.Timer { Interval = 2500 };
            resumeRoutineTimer.Tick += delegate
            {
                if (resumeRoutineTimer != null)
                {
                    resumeRoutineTimer.Stop();
                    resumeRoutineTimer.Dispose();
                    resumeRoutineTimer = null;
                }
                if (IsDisposed || shuttingDown) return;
                if (hiveEngine.IsReady) CheckMissedRoutinesOnce();
            };
            resumeRoutineTimer.Start();
        }

        void StartSingleInstanceWakeListener()
        {
            if (singleInstanceWakeEvent == null || wakeThreadStarted || shuttingDown) return;
            wakeThreadStarted = true;
            Thread t = new Thread(SingleInstanceWakeLoop);
            t.IsBackground = true;
            t.Name = "CapyCursor.WakeListener";
            t.Start();
        }

        void StopSingleInstanceWakeListener()
        {
            try { wakeStopEvent.Set(); } catch { }
        }

        void SingleInstanceWakeLoop()
        {
            WaitHandle[] handles = new WaitHandle[] { wakeStopEvent, singleInstanceWakeEvent };
            while (!shuttingDown)
            {
                int idx;
                try { idx = WaitHandle.WaitAny(handles); }
                catch { break; }
                if (idx == 0 || shuttingDown) break;
                if (idx == 1)
                {
                    try
                    {
                        if (!IsDisposed && IsHandleCreated && !shuttingDown)
                            BeginInvoke((Action)ActivateFromSecondLaunch);
                    }
                    catch { }
                }
            }
        }

        void ActivateFromSecondLaunch()
        {
            if (IsDisposed || shuttingDown) return;
            if (bossHidden) ToggleBossHide();
            if (settings.Paused)
            {
                settings.Paused = false;
                SyncEdgeDockVisibility();
                RefreshTrayMenu();
            }
            trimTimer.Stop();
            StudioWindow sw = EnsureStudio();
            if (sw.WindowState == FormWindowState.Minimized) sw.WindowState = FormWindowState.Normal;
            sw.SyncFromSettings();
            sw.ShowAndFocus();
        }

        void SyncNewLocalTodosToLeader()
        {
            for (int i = 0; i < reminders.Todos.Count; i++)
            {
                TodoItem t = reminders.Todos[i];
                if (t == null || string.IsNullOrEmpty(t.Id) || !knownTodoIds.Add(t.Id)) continue;
                if (t.Done || string.IsNullOrWhiteSpace(t.Text)) continue;
                if (hiveEngine.IsReady && !string.IsNullOrEmpty(t.OwnerBotId))
                    hiveEngine.SaveToLeaderKnowledgeAsync(t.OwnerBotId, I18n.T("桌面待办", "Desktop to-do"), I18n.T("老板新增待办：", "You added a to-do · ") + t.Text, null);
                else pendingTodoSyncs.Add(t);
            }
        }

        void FlushPendingTodoSyncs()
        {
            if (pendingTodoSyncs.Count == 0 || !hiveEngine.IsReady || string.IsNullOrEmpty(hiveEngine.ActiveBotId)) return;
            foreach (TodoItem item in pendingTodoSyncs)
            {
                if (!reminders.Todos.Contains(item)) continue;
                if (string.IsNullOrEmpty(item.OwnerBotId))
                {
                    if (item.Done) continue;
                    item.OwnerBotId = hiveEngine.ActiveBotId;
                }
                hiveEngine.SaveToLeaderKnowledgeAsync(item.OwnerBotId, item.Done ? I18n.T("已完成待办", "To-do completed") : I18n.T("桌面待办", "Desktop to-do"),
                    (item.Done ? I18n.T("老板已完成待办：", "You completed a to-do · ") : I18n.T("老板新增待办：", "You added a to-do · ")) + item.Text, null);
            }
            reminders.SaveTodos();
            pendingTodoSyncs.Clear();
        }

        void CheckMissedRoutinesOnce()
        {
            if (checkedMissedRoutines || !hiveEngine.IsReady) return;
            checkedMissedRoutines = true;
            hiveEngine.CheckMissedRoutinesAsync(delegate(List<MissedRoutineView> missed)
            {
                if (IsDisposed || shuttingDown || missed == null || missed.Count == 0) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown) return;
                    QueueTaskToast("missed", "", I18n.T("自动任务", "Scheduled tasks"), I18n.T("有 ", "") + missed.Count + I18n.T(" 项计划错过了时间", missed.Count == 1 ? " missed task" : " missed tasks"), ReviewMissedTasks);
                });
            });
        }

        void ReviewMissedTasks()
        {
            hiveEngine.CheckMissedRoutinesAsync(delegate(List<MissedRoutineView> missed)
            {
                if (IsDisposed || shuttingDown || missed == null) return;
                BeginInvoke((Action)delegate
                {
                    if (IsDisposed || shuttingDown || bossHidden) return;
                    if (missed.Count == 0) { ShowFloatingStatus(I18n.T("没有待补跑的任务", "No missed tasks.")); return; }
                    if (!coveringBounds.IsEmpty) { QueueTaskToast("missed", "", I18n.T("自动任务", "Scheduled tasks"), I18n.T("有计划错过了时间", "You missed a task"), ReviewMissedTasks); return; }
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine(I18n.T("电脑或豚豚关闭期间，错过了 ", "While CapyCursor was offline, ") + missed.Count + I18n.T(" 项自动任务", missed.Count == 1 ? " task was missed." : " tasks were missed.")).AppendLine();
                    for (int i = 0; i < Math.Min(missed.Count, 6); i++)
                        sb.AppendLine("• [" + missed[i].BotName + "] " + missed[i].Title + I18n.T("（漏跑 ", " (missed ") + Math.Max(1, missed[i].MissedCount) + I18n.T(" 次）", missed[i].MissedCount <= 1 ? " time)" : " times)"));
                    int shown = Math.Min(missed.Count, 6);
                    if (missed.Count > shown) sb.AppendLine(I18n.T("还有 ", "Remaining · ") + (missed.Count - shown) + I18n.T(" 件未列出，不会自动执行。", " more will not run."));
                    sb.AppendLine().Append(I18n.T("只补跑上面列出的 ", "Run only the ") + shown + I18n.T(" 件，每件执行一次。可能使用模型额度。", shown == 1 ? " task shown above once. This may use model credits." : " tasks shown above, once each. This may use model credits."));
                    WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
                    float dpi = DetectDpi(Cursor.Position);
                    if (TactileDialog.ShowConfirm(
                        GetDialogOwner(), pal, dpi,
                        I18n.T("是否补做错过的任务？", "Catch up on missed tasks?"),
                        sb.ToString(),
                        I18n.T("立刻补跑", "Run now"), I18n.T("先不用", "Skip"), false))
                    {
                        int remaining = shown, accepted = 0;
                        for (int i = 0; i < shown; i++)
                        {
                            hiveEngine.RunMissedTaskAsync(missed[i], delegate(bool ok, string note)
                            {
                                if (ok) Interlocked.Increment(ref accepted);
                                if (Interlocked.Decrement(ref remaining) != 0 || IsDisposed || shuttingDown) return;
                                BeginInvoke((Action)delegate {
                                    ShowFloatingStatus(I18n.T("已安排补跑 ", "Submitted · ") + accepted + I18n.T(" 件", accepted == 1 ? " task" : " tasks") +
                                        (accepted < shown ? I18n.T("，另有 ", ", ") + (shown - accepted) + I18n.T(" 件未成功", " failed") : ""));
                                });
                            });
                        }
                    }
                });
            });
        }

        void EnsureLeaderPetBindings()
        {
            List<LeaderBotView> leaders = hiveEngine.GetLeaders();
            bool changed = false;
            for (int i = 0; i < leaders.Count; i++)
            {
                if (!settings.LeaderPetMap.ContainsKey(leaders[i].Id))
                {
                    settings.BindPetToLeader(leaders[i].Id, settings.GetPetForLeader(leaders[i].Id, i));
                    changed = true;
                }
            }
            string main = hiveEngine.ActiveBotId;
            if (!string.IsNullOrEmpty(main) && settings.LeaderPetMap.ContainsKey(main))
            {
                string pet = settings.GetPetForLeader(main, 0);
                if (settings.ActiveLeaderId != main || settings.ActivePetId != pet)
                {
                    settings.ActiveLeaderId = main;
                    settings.ActivePetId = pet;
                    changed = true;
                }
            }
            if (changed) settings.Save();
        }

        void SwitchToLeader(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return;
            string prevBotId = hiveEngine.ActiveBotId;
            hiveEngine.SwitchActiveLeaderAsync(botId, delegate(bool ok, string name)
            {
                if (!ok || IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (settings.FollowMode != (int)PetFollowMode.EdgeOnly && !string.IsNullOrEmpty(prevBotId) && prevBotId != botId)
                    {
                        int oldIdx = settings.EdgeDockedLeaders.IndexOf(botId);
                        if (oldIdx >= 0)
                        {
                            settings.EdgeDockedLeaders.RemoveAt(oldIdx);
                            if (!settings.EdgeDockedLeaders.Contains(prevBotId)) settings.EdgeDockedLeaders.Insert(oldIdx, prevBotId);
                        }
                    }
                    if (hiveEngine.ActiveBotId != botId) return;
                    settings.ActiveLeaderId = botId;
                    settings.ActivePetId = settings.GetPetForLeader(botId, 0);
                    settings.Save();
                    pendingWelcomeDemo = "juggle";
                    pendingReminderText = name + I18n.T(" 来报到啦!", " is here!");
                    WakeMainLoop();
                    RefreshEdgeDock(prevBotId); RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.OnLeaderSwitched(name);
                });
            });
        }

        // ==================== 3 FOLLOW MODES, SCURRY & EDGE DOCK ====================

        bool ShouldShowMainPet()
        {
            if (shuttingDown || bossHidden || settings.Paused || mainCovered) return false;
            if (scurryActive) return true;
            if (IsStudioVisible && !summonedOverStudio) return false;
            return settings.FollowMode != (int)PetFollowMode.EdgeOnly;
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            if (!Visible)
            {
                if (petSpeech != null && !petSpeech.IsDisposed) petSpeech.Dismiss();
                if (presenceTimer.Enabled && presenceTimer.Interval > ScreenPollInterval)
                    presenceTimer.Interval = ScreenPollInterval;
            }
            base.OnVisibleChanged(e);
        }

        void SyncMainPetVisibility()
        {
            if (IsDisposed || shuttingDown) return;
            SyncPetInput();
            SyncMainPetHitTestMode();
            if (ShouldShowMainPet())
            {
                EnsureSurfaceSize(ComputeWindowSize());
                if ((scurryActive && !Visible) || (!scurryActive && brain.Recalling && !hasLastRender)) PaintTakeoff();
                if (!Visible) Show();
                SyncMainPetHitTestMode();
                hasLastRender = false;
                ApplyStealthAffinity();
                if (!IsStudioVisible) ApplyCursorToy();
                lastFrameTime = clock.Elapsed.TotalSeconds;
                tickTimer.Interval = 16;
                if (!tickTimer.Enabled) tickTimer.Start();
            }
            else
            {
                tickTimer.Stop();
                if (Visible) Hide();
                SyncMainPetHitTestMode();
                hasLastRender = false;
                if (IsStudioVisible || settings.Paused || bossHidden || mainCovered)
                { CursorToys.Restore(); laserTrail.HideTrail(); }
            }
        }

        void SyncEdgeDockVisibility()
        {
            if (edgeDock != null && !edgeDock.IsDisposed)
                edgeDock.SetBossHidden(shuttingDown || bossHidden || settings.Paused || edgeDockTrayHidden || dockCovered);
        }

        void RefreshEdgeDock(string bounceBotId)
        {
            if (IsDisposed || shuttingDown) return;
            EdgeDockWindow dock = EnsureEdgeDock();
            dock.SetDockSide(settings.DockOnLeft);
            dock.DockOnPrimaryScreen = settings.EdgeDockOnPrimary;
            dock.ApplyPaletteForMode(settings.ThemeMode);
            dock.SetStealth(settings.StealthCapture);

            bool edgeOnly = (settings.FollowMode == (int)PetFollowMode.EdgeOnly);
            int maxCount = EdgeDockWindow.MaxSlots;
            string activeId = hiveEngine.ActiveBotId ?? "";

            List<LeaderBotView> allLeaders = hiveEngine.GetLeaders();
            Dictionary<string, LeaderBotView> byId = new Dictionary<string, LeaderBotView>(StringComparer.Ordinal);
            Dictionary<string, int> idxMap = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < allLeaders.Count; i++) { byId[allLeaders[i].Id] = allLeaders[i]; idxMap[allLeaders[i].Id] = i; }

            // When tucked into the edge (EdgeOnly), guarantee the active main leader is ALWAYS docked so it peeks sideways!
            if (edgeOnly && !string.IsNullOrEmpty(activeId) && byId.ContainsKey(activeId) && !settings.EdgeDockedLeaders.Contains(activeId))
            {
                settings.EdgeDockedLeaders.Insert(0, activeId);
                while (settings.EdgeDockedLeaders.Count > EdgeDockWindow.MaxSlots)
                    settings.EdgeDockedLeaders.RemoveAt(settings.EdgeDockedLeaders.Count - 1);
                settings.Save();
            }

            List<EdgeDockSlot> slotList = new List<EdgeDockSlot>();
            HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < settings.EdgeDockedLeaders.Count && slotList.Count < maxCount; i++)
            {
                string id = settings.EdgeDockedLeaders[i];
                LeaderBotView lb;
                if (string.IsNullOrEmpty(id) || !added.Add(id)) continue;
                if (!edgeOnly && !string.IsNullOrEmpty(activeId) && id == activeId) continue;
                if (!byId.TryGetValue(id, out lb)) continue;
                slotList.Add(new EdgeDockSlot
                {
                    BotId = lb.Id, Name = lb.Name, Role = lb.Role,
                    Spec = petLibrary.FindById(settings.GetPetForLeader(lb.Id, idxMap[id])),
                    WorkState = hiveEngine.GetBotWorkState(lb.Id),
                    SwarmHelperCount = hiveEngine.GetBotHelperCount(lb.Id),
                    StatusLine = hiveEngine.GetBotStatusText(lb.Id),
                    PeerPingLabel = ResolvePeerPingLabelForSlot(lb.Id),
                    IntroBounce = (id == bounceBotId || (edgeOnly && id == activeId && bounceBotId == "__local_main__")) ? 1.0 : 0.0
                });
            }

            // Bulletproof solo-pet / pre-boot guarantee: in EdgeOnly mode, ALWAYS show the pet peeking sideways!
            if (edgeOnly && slotList.Count == 0)
            {
                if (allLeaders.Count > 0)
                {
                    LeaderBotView first = (!string.IsNullOrEmpty(activeId) && byId.ContainsKey(activeId)) ? byId[activeId] : allLeaders[0];
                    slotList.Add(new EdgeDockSlot
                    {
                        BotId = first.Id, Name = first.Name, Role = first.Role,
                        Spec = petLibrary.FindById(settings.GetPetForLeader(first.Id, idxMap[first.Id])),
                        WorkState = hiveEngine.GetBotWorkState(first.Id),
                        SwarmHelperCount = hiveEngine.GetBotHelperCount(first.Id),
                        StatusLine = hiveEngine.GetBotStatusText(first.Id),
                        PeerPingLabel = ResolvePeerPingLabelForSlot(first.Id),
                        IntroBounce = (bounceBotId == first.Id || bounceBotId == "__local_main__") ? 1.0 : 0.0
                    });
                }
                else
                {
                    PetSpec localSpec = GetActivePet();
                    slotList.Add(new EdgeDockSlot
                    {
                        BotId = "__local_main__", Name = localSpec.GetName(settings.Language),
                        Role = I18n.T("轻点说话 · 来回蹭它可撒娇", "Click to chat or rub to pet."), Spec = localSpec,
                        WorkState = aiThinking ? PetWorkState.Typing : PetWorkState.None,
                        StatusLine = aiThinking ? I18n.T("正在思考中...", "Thinking…") : I18n.T("轻点说话 · 来回蹭它可撒娇", "Click to chat or rub to pet."),
                        PeerPingLabel = ResolvePeerPingLabelForSlot("__local_main__"),
                        IntroBounce = (bounceBotId == "__local_main__") ? 1.0 : 0.0
                    });
                }
            }

            dock.SetShowRecallButton(!edgeOnly && !scurryActive);
            dock.SetSlots(slotList);
            if (settings.FollowMode == (int)PetFollowMode.FollowMouse && ShouldShowMainPet())
                EnsureSurfaceSize(ComputeWindowSize());
            SyncEdgeDockVisibility();
            if (!string.IsNullOrEmpty(bounceBotId) && !bossHidden && !settings.Paused && !edgeDockTrayHidden && dock.IsHandleCreated && dock.Visible)
                Win32Ui.RaiseTopMostNoActivate(dock.Handle);
        }

        // 用边缘最后一帧交接给主窗口。没有停靠槽时从桌宠当前的位置出发。
        void BeginCursorRun(string botId, bool fromEdge, Point? dropPoint)
        {
            double now = clock.Elapsed.TotalSeconds;
            CapyPose pose = hasLastRender ? lastRenderedPose : CapyMoves.Idle(now);
            Point start;
            CapyPose peek;
            float dpi;
            if (dropPoint.HasValue)
            {
                lastPetWorldX = dropPoint.Value.X; lastPetWorldY = dropPoint.Value.Y;
                currentDpi = DetectDpi(dropPoint.Value);
                pose = CapyMoves.Idle(now);
            }
            else if (fromEdge && EnsureEdgeDock().TryGetRecallStart(botId, out start, out peek, out dpi))
            {
                lastPetWorldX = start.X; lastPetWorldY = start.Y;
                currentDpi = dpi;
                pose = peek;
            }
            brain.BeginRecall(lastPetWorldX, lastPetWorldY, now, pose);
            pendingWelcomeDemo = null;
            summonedOverStudio = IsStudioVisible;
            lastDpiCheck = -1;
            hasLastRender = false;
        }

        void SetFollowMode(PetFollowMode mode, bool announce)
        {
            if (shuttingDown) return;
            if (mode == PetFollowMode.EdgeOnly)
            {
                if (settings.FollowMode != (int)PetFollowMode.EdgeOnly && !bossHidden && !settings.Paused)
                { StartScurryMainPetToEdge(); return; }
                settings.PlacedSize100 = 0;
                settings.FollowMode = (int)PetFollowMode.EdgeOnly;
                lastAppliedFollowMode = settings.FollowMode;
                edgeDockTrayHidden = false;
                if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) AddLeaderToEdgeList(hiveEngine.ActiveBotId, true);
                else settings.Save();
                SyncMainPetVisibility();
                EnsureEdgeDock().SetCollapsed(false);
                RefreshEdgeDock(string.IsNullOrEmpty(hiveEngine.ActiveBotId) ? "__local_main__" : hiveEngine.ActiveBotId);
                RefreshTrayMenu();
                if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                if (announce) ShowFloatingStatus(settings.DockOnLeft ? I18n.T("已缩回左边缘探头待命", "Waiting on the left") : I18n.T("已缩回右边缘探头待命", "Waiting on the right"));
                return;
            }

            bool wasEdgeOnly = (settings.FollowMode == (int)PetFollowMode.EdgeOnly);
            if (scurryActive) CancelScurry();
            if (mode != PetFollowMode.StayPut || settings.FollowMode != (int)mode)
                settings.PlacedSize100 = 0;
            settings.FollowMode = (int)mode;
            lastAppliedFollowMode = settings.FollowMode;
            if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) settings.EdgeDockedLeaders.Remove(hiveEngine.ActiveBotId);
            settings.Save();

            if (mode == PetFollowMode.FollowMouse)
                BeginCursorRun(hiveEngine.ActiveBotId, wasEdgeOnly, null);
            else if (wasEdgeOnly)
            {
                Point entry = EnsureEdgeDock().GetSlotEntryPoint(hiveEngine.ActiveBotId);
                int popX = entry.X + (settings.DockOnLeft ? 58 : -58);
                brain.Reset(popX, entry.Y, clock.Elapsed.TotalSeconds);
                lastPetWorldX = popX; lastPetWorldY = entry.Y;
                pendingWelcomeDemo = "juggle";
            }

            pendingReminderText = (mode == PetFollowMode.StayPut) ? I18n.T("原地乖乖趴着~", "Staying here!") : I18n.T("继续跟着你啦!", "Following you!");
            SyncMainPetVisibility(); RefreshEdgeDock(null); RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
            if (announce) ShowFloatingStatus(mode == PetFollowMode.StayPut ? I18n.T("已切换为「原地趴窝」模式，双击桌宠可缩回边缘", "Staying here. Double-click your pet to dock.") : I18n.T("已恢复「跟着鼠标跑」陪伴模式", "Following your cursor."));
        }

        void StartScurryMainPetToEdge()
        {
            if (shuttingDown) return;
            if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId) && settings.FollowMode != (int)PetFollowMode.EdgeOnly)
            {
                DeployLeaderToEdge(hiveEngine.ActiveBotId, true);
                return;
            }
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly || bossHidden || settings.Paused)
            {
                SetFollowMode(PetFollowMode.EdgeOnly, false);
                return;
            }
            if (!scurryActive) BeginDockRun(null, true, null);
        }

        void BeginDockRun(string id, bool main, Point? from)
        {
            EdgeDockWindow dock = EnsureEdgeDock();
            edgeDockTrayHidden = false;
            dock.SetCollapsed(false);
            scurryTargetPt = dock.GetLandingPoint(id, main);
            if (!from.HasValue && IsStudioVisible && !summonedOverStudio && studio.WindowState != FormWindowState.Minimized)
                from = studio.DispatchOrigin();
            hasPreScurryPos = !main;
            if (!main)
            {
                preScurryWorldX = lastPetWorldX;
                preScurryWorldY = lastPetWorldY;
                if (!from.HasValue) from = Cursor.Position;
            }
            scurryKind = main ? ScurryKind.MainPetToEdge : ScurryKind.DeployLeaderToEdge;
            scurryTargetBotId = id;
            scurryOverridePetSpec = main ? null : petLibrary.FindById(settings.GetPetForLeader(id, 0));
            scurryActive = true;
            pendingWelcomeDemo = null;
            if (from.HasValue)
            {
                // 从头像或松手的位置出发。绘制坐标以脚底为准。
                currentDpi = DetectDpi(from.Value);
                int startSize = ComputeWindowSize();
                lastPetWorldX = from.Value.X;
                lastPetWorldY = from.Value.Y + Math.Round(startSize * CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits)
                    - PetSizing.IdleCenterY(startSize, scurryOverridePetSpec ?? GetActivePet());
                brain.Reset(lastPetWorldX, lastPetWorldY, clock.Elapsed.TotalSeconds);
            }
            dock.SetShowRecallButton(false);
            audio.Play("squeak");
            SyncMainPetVisibility();
            if (IsHandleCreated) Win32Ui.RaiseTopMostNoActivate(Handle);
        }

        void PaintTakeoff()
        {
            if (!surface.IsReady || !IsHandleCreated) return;
            int x = (int)Math.Round(lastPetWorldX) - (int)Math.Round(surfaceSize * CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits);
            int y = (int)Math.Round(lastPetWorldY) - (int)Math.Round(surfaceSize * CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits);
            CapyPose pose = !scurryActive && brain.Recalling ? brain.CurrentPose : CapyMoves.Idle(clock.Elapsed.TotalSeconds);
            renderer.RenderDirect(surface.Bits, surface.Graphics, pose, scurryOverridePetSpec ?? GetActivePet());
            surface.Present(Handle, x, y, 255);
        }

        void CancelScurry()
        {
            waitingForDock.Clear();
            bool wasDeploy = (scurryKind == ScurryKind.DeployLeaderToEdge);
            scurryActive = false; scurryKind = ScurryKind.None; scurryTargetBotId = null; scurryOverridePetSpec = null;
            if (wasDeploy && hasPreScurryPos)
            {
                brain.Reset(preScurryWorldX, preScurryWorldY, clock.Elapsed.TotalSeconds);
                lastPetWorldX = preScurryWorldX; lastPetWorldY = preScurryWorldY; hasPreScurryPos = false;
            }
            SyncMainPetVisibility(); RefreshEdgeDock(null);
        }

        void CompleteScurryArrival()
        {
            ScurryKind kind = scurryKind; string targetId = scurryTargetBotId;
            scurryActive = false; scurryKind = ScurryKind.None; scurryTargetBotId = null; scurryOverridePetSpec = null;

            // 跑动期间切换了主助手，仍让原先被派出的那只到达，避免把新主助手一起收走。
            if (kind == ScurryKind.MainPetToEdge && !string.IsNullOrEmpty(targetId) && targetId != hiveEngine.ActiveBotId)
                kind = ScurryKind.DeployLeaderToEdge;
            if (kind == ScurryKind.MainPetToEdge)
            {
                settings.PlacedSize100 = 0;
                settings.FollowMode = (int)PetFollowMode.EdgeOnly;
                lastAppliedFollowMode = settings.FollowMode;
                edgeDockTrayHidden = false;
                string effectiveId = !string.IsNullOrEmpty(targetId) ? targetId : hiveEngine.ActiveBotId;
                if (!string.IsNullOrEmpty(effectiveId)) AddLeaderToEdgeList(effectiveId, true); else settings.Save();
                SyncMainPetVisibility();
                EnsureEdgeDock().SetCollapsed(false);
                RefreshEdgeDock(string.IsNullOrEmpty(effectiveId) ? "__local_main__" : effectiveId);
                RefreshTrayMenu();
                if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
            }
            else if (kind == ScurryKind.DeployLeaderToEdge)
            {
                if (!string.IsNullOrEmpty(targetId)) AddLeaderToEdgeList(targetId, false);
                if (hasPreScurryPos)
                { brain.Reset(preScurryWorldX, preScurryWorldY, clock.Elapsed.TotalSeconds); lastPetWorldX = preScurryWorldX; lastPetWorldY = preScurryWorldY; hasPreScurryPos = false; }
                SyncMainPetVisibility(); RefreshEdgeDock(targetId); RefreshTrayMenu();
                if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
            }
            while (waitingForDock.Count > 0 && !scurryActive)
            {
                string next = waitingForDock.Dequeue();
                if (hiveEngine.GetLeaders().Exists(b => b.Id == next)) DeployLeaderToEdge(next, true);
            }
        }

        void AddLeaderToEdgeList(string botId, bool insertAtTop)
        {
            if (string.IsNullOrEmpty(botId)) return;
            if (!settings.EdgeDockedLeaders.Contains(botId))
            {
                if (insertAtTop) settings.EdgeDockedLeaders.Insert(0, botId);
                else settings.EdgeDockedLeaders.Add(botId);
            }
            while (settings.EdgeDockedLeaders.Count > EdgeDockWindow.MaxSlots)
                settings.EdgeDockedLeaders.RemoveAt(settings.EdgeDockedLeaders.Count - 1);
            settings.Save();
        }

        void PromoteLeaderToMainPet(string botId, bool hasDropPt, Point dropPt)
        {
            PromoteFromEdge(botId, hasDropPt, dropPt, false);
        }

        void PromoteFromEdge(string botId, bool hasDropPt, Point dropPt, bool place)
        {
            if (shuttingDown || string.IsNullOrEmpty(botId)) return;
            if (hasDropPt && IsStudioVisible) studio.Hide();
            if (scurryActive) CancelScurry();

            // 换主助手是异步操作，先记录提起时的大小，避免槽位增减改变结果。
            int placedSize = place ? EnsureEdgeDock().GetPlacedSize100(botId) : 0;
            Point? spawnPt = hasDropPt ? (Point?)dropPt : null;

            if (botId == "__local_main__")
            {
                settings.PlacedSize100 = placedSize;
                settings.FollowMode = (int)(place ? PetFollowMode.StayPut : PetFollowMode.FollowMouse);
                lastAppliedFollowMode = settings.FollowMode;
                settings.Save();
                PositionPromotedPet(botId, spawnPt, place);
                pendingReminderText = place ? null : GetActivePet().GetName(settings.Language) + I18n.T(" 出来陪你啦!", " is here!");
                audio.Play("squeak");
                SyncMainPetVisibility(); RefreshEdgeDock(null); RefreshTrayMenu();
                if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                return;
            }

            string prevBotId = hiveEngine.ActiveBotId;
            if (prevBotId == botId) { FinishPromotingLeader(botId, prevBotId, spawnPt, placedSize); return; }
            hiveEngine.SwitchActiveLeaderAsync(botId, delegate(bool ok, string message)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (!ok) { ShowFloatingStatus(I18n.T("未能切换主桌宠 · ", "Could not switch pets · ") + message); return; }
                    if (hiveEngine.ActiveBotId == botId) FinishPromotingLeader(botId, prevBotId, spawnPt, placedSize);
                });
            });
        }

        void PositionPromotedPet(string botId, Point? dropPoint, bool place)
        {
            if (!place)
            {
                BeginCursorRun(botId, true, dropPoint);
                return;
            }
            // Alt 拖放仍然留在用户放下的位置。
            Point at = dropPoint ?? EnsureEdgeDock().GetSlotEntryPoint(botId);
            brain.Reset(at.X, at.Y, clock.Elapsed.TotalSeconds);
            lastPetWorldX = at.X; lastPetWorldY = at.Y;
            pendingWelcomeDemo = null;
            mainGrip.Land();
        }

        void FinishPromotingLeader(string botId, string prevBotId, Point? spawnPt, int placedSize)
        {
            bool place = placedSize > 0;
            settings.PlacedSize100 = placedSize;
            int oldSlotIdx = settings.EdgeDockedLeaders.IndexOf(botId);
            if (oldSlotIdx >= 0) settings.EdgeDockedLeaders.RemoveAt(oldSlotIdx);

            string swappedToEdgeId = null;
            if (!string.IsNullOrEmpty(prevBotId) && prevBotId != botId && !settings.EdgeDockedLeaders.Contains(prevBotId))
            {
                int insertIdx = (oldSlotIdx >= 0 && oldSlotIdx <= settings.EdgeDockedLeaders.Count) ? oldSlotIdx : 0;
                settings.EdgeDockedLeaders.Insert(insertIdx, prevBotId);
                while (settings.EdgeDockedLeaders.Count > EdgeDockWindow.MaxSlots)
                    settings.EdgeDockedLeaders.RemoveAt(settings.EdgeDockedLeaders.Count - 1);
                swappedToEdgeId = prevBotId;
            }

            settings.FollowMode = (int)(place ? PetFollowMode.StayPut : PetFollowMode.FollowMouse);
            lastAppliedFollowMode = settings.FollowMode;
            settings.ActiveLeaderId = botId;
            settings.ActivePetId = settings.GetPetForLeader(botId, 0);
            settings.Save();

            PositionPromotedPet(botId, spawnPt, place);
            string targetName = hiveEngine.GetBotName(botId);
            pendingReminderText = place ? null : targetName + I18n.T(" 上场陪你啦!", " is here!");
            audio.Play("squeak");

            SyncMainPetVisibility(); RefreshEdgeDock(swappedToEdgeId); RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.OnLeaderSwitched(targetName);

        }

        void DeployLeaderToEdge(string botId, bool animateScurry, Point? from = null)
        {
            if (shuttingDown || string.IsNullOrEmpty(botId)) return;
            if (scurryActive)
            {
                if (scurryTargetBotId != botId && !waitingForDock.Contains(botId) && waitingForDock.Count < EdgeDockWindow.MaxSlots)
                    waitingForDock.Enqueue(botId);
                return;
            }
            EnsureLeaderPetBindings();
            if (!settings.EdgeDockedLeaders.Contains(botId) && settings.EdgeDockedLeaders.Count >= EdgeDockWindow.MaxSlots)
            {
                ShowFloatingStatus(I18n.T("边缘已满 10 位，请先收回一位助手", "Edge full. Recall one of the ten pets first."));
                return;
            }
            edgeDockTrayHidden = false;
            EdgeDockWindow dock = EnsureEdgeDock();
            dock.SetCollapsed(false);

            bool main = botId == hiveEngine.ActiveBotId && settings.FollowMode != (int)PetFollowMode.EdgeOnly;
            if (!main && settings.EdgeDockedLeaders.Contains(botId))
            {
                RefreshEdgeDock(botId);
                if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
                return;
            }
            if (animateScurry && !bossHidden && !settings.Paused)
            {
                BeginDockRun(botId, main, from);
                return;
            }
            if (main)
            {
                settings.PlacedSize100 = 0;
                settings.FollowMode = (int)PetFollowMode.EdgeOnly;
                lastAppliedFollowMode = settings.FollowMode;
            }
            AddLeaderToEdgeList(botId, main);
            SyncMainPetVisibility();
            RefreshEdgeDock(botId);
            RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
        }

        void HideLeaderFromEdge(string botId)
        {
            if (shuttingDown || string.IsNullOrEmpty(botId)) return;
            if (botId == "__local_main__") { edgeDockTrayHidden = true; SyncEdgeDockVisibility(); RefreshTrayMenu(); return; }
            string name = hiveEngine.GetBotName(botId);
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly && botId == hiveEngine.ActiveBotId)
            {
                List<LeaderBotView> visible = hiveEngine.GetLeaders();
                LeaderBotView next = visible.Find(delegate(LeaderBotView b) {
                    return b.Id != botId && settings.EdgeDockedLeaders.Contains(b.Id);
                });
                if (next != null)
                {
                    hiveEngine.SwitchActiveLeaderAsync(next.Id, delegate(bool ok, string msg)
                    {
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            if (!ok || hiveEngine.ActiveBotId != next.Id)
                            { ShowFloatingStatus(I18n.T("切换未完成，已保留原位置", "Position kept. Could not switch.")); return; }
                            settings.EdgeDockedLeaders.Remove(botId);
                            EnsureLeaderPetBindings();
                            settings.Save();
                            RefreshEdgeDock(next.Id);
                            RefreshTrayMenu();
                            if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                            ShowFloatingStatus(I18n.T("已收起「", "Hid “") + name + I18n.T("」，现在由「", "”. “") + next.Name + I18n.T("」值班", "” is on duty."));
                        });
                    });
                    return;
                }
                edgeDockTrayHidden = true;
                SyncEdgeDockVisibility();
                RefreshTrayMenu();
                ShowFloatingStatus(I18n.T("「", "“") + name + I18n.T("」已暂时收起（右键托盘可随时展开）", "” is hidden. Right-click the tray icon to restore it."));
                return;
            }
            if (settings.EdgeDockedLeaders.Remove(botId)) settings.Save();
            RefreshEdgeDock(null); RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
            ShowFloatingStatus(I18n.T("「", "“") + name + I18n.T("」已回后台歇着（资料与记忆完整保留）", "” is resting. Notes and memory are safe."));
        }

        // ==================== PET EGG, EXPERT PACKS & MARKET ====================

        static string FindFirstPetEggPath(string[] paths)
        {
            if (paths == null) return null;
            for (int i = 0; i < paths.Length; i++)
                if (!string.IsNullOrWhiteSpace(paths[i]) && paths[i].Trim().EndsWith(".petegg.json", StringComparison.OrdinalIgnoreCase))
                    return paths[i].Trim();
            return null;
        }

        static string SanitizeEggFileName(string raw)
        {
            string s = string.IsNullOrWhiteSpace(raw) ? "my-pet" : raw.Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Length > 40 ? s.Substring(0, 40) : s;
        }

        void ExportLeaderToPetEggDialog(string botId)
        {
            if (shuttingDown) return;
            string targetBot = (string.IsNullOrEmpty(botId) || botId == "__local_main__") ? hiveEngine.ActiveBotId : botId;
            string name = string.IsNullOrEmpty(targetBot) ? GetActivePet().GetName(settings.Language) : hiveEngine.GetBotName(targetBot);
            PetSpec spec = string.IsNullOrEmpty(targetBot) ? GetActivePet() : petLibrary.FindById(settings.GetPetForLeader(targetBot, 0));
            string voiceName = settings.GetVoiceForLeader(targetBot);
            int rateIdx = settings.GetVoiceRateIndexForLeader(targetBot);

            using (SaveFileDialog dlg = new SaveFileDialog { Title = I18n.T("把「", "Export “") + name + I18n.T("」打包成可分享的萌宠蛋", "” as a pet egg"), Filter = I18n.T("萌宠蛋文件 (*.petegg.json)|*.petegg.json", "Pet eggs (*.petegg.json)|*.petegg.json"), DefaultExt = "petegg.json", FileName = SanitizeEggFileName(name) + ".petegg.json" })
            {
                if (dlg.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.FileName)) return;
                string outPath = dlg.FileName;
                ShowFloatingStatus(I18n.T("正在为「", "Packing “") + name + I18n.T("」打包萌宠蛋...", "” into a pet egg…"));
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try
                    {
                        PetEggCodec.ExportEgg(hiveEngine, targetBot, spec, voiceName, rateIdx, outPath);
                        if (IsDisposed || shuttingDown) return;
                        BeginInvoke((Action)delegate
                        {
                            audio.Play("squeak");
                            pendingReminderText = I18n.T("萌宠蛋已打包好!", "Pet egg ready!");
                            ShowFloatingStatus(I18n.T("已导出萌宠蛋「", "Exported “") + Path.GetFileName(outPath) + I18n.T("」，发给朋友拖进桌宠即可领养！", "”. Drop the file onto a pet to adopt it."));
                        });
                    }
                    catch (Exception ex)
                    {
                        if (!IsDisposed && !shuttingDown)
                            BeginInvoke((Action)delegate { ShowTactileInfo(I18n.T("导出失败", "Export failed"), I18n.T("导出萌宠蛋没成功：", "Could not export pet egg · ") + ex.Message); });
                    }
                });
            }
        }

        void PromptImportPetEggDialog()
        {
            if (shuttingDown) return;
            using (OpenFileDialog dlg = new OpenFileDialog { Title = I18n.T("选择要领养的萌宠蛋文件", "Choose a pet egg"), Filter = I18n.T("萌宠蛋文件 (*.petegg.json)|*.petegg.json|所有文件 (*.*)|*.*", "Pet eggs (*.petegg.json)|*.petegg.json|All files (*.*)|*.*"), CheckFileExists = true })
                if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.FileName))
                    StartInspectAndAdoptEgg(dlg.FileName);
        }

        void StartInspectAndAdoptEgg(string eggPath)
        {
            if (shuttingDown || string.IsNullOrWhiteSpace(eggPath)) return;
            ShowFloatingStatus(I18n.T("正在给萌宠蛋做安全体检...", "Checking pet egg…"));
            ThreadPool.QueueUserWorkItem(delegate
            {
                PetEggInspection ins = PetEggCodec.InspectEgg(hiveEngine, eggPath);
                if (!IsDisposed && !shuttingDown)
                    BeginInvoke((Action)delegate { if (!bossHidden) EnsureEggAdoptWindow().ShowInspection(ins, eggPath); });
            });
        }

        void AdoptPetEggAsync(string eggPath)
        {
            if (shuttingDown || string.IsNullOrWhiteSpace(eggPath)) return;
            ShowFloatingStatus(I18n.T("正在领养萌宠蛋并布置独立工位...", "Setting up a workspace for your new pet…"));
            ThreadPool.QueueUserWorkItem(delegate
            {
                PetEggAdoptResult res = PetEggCodec.AdoptEgg(hiveEngine, petLibrary, eggPath);
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (res == null || !res.Ok)
                    { ShowTactileInfo(I18n.T("提示", "Note"), I18n.T("领养萌宠蛋没成功：", "Could not adopt pet egg · ") + (res != null ? res.Error : I18n.T("未知错误", "Unknown error"))); return; }
                    if (!string.IsNullOrEmpty(res.BotId))
                    {
                        if (res.PetSpec != null) settings.BindPetToLeader(res.BotId, res.PetSpec.Id);
                        settings.BindVoiceToLeader(res.BotId, res.VoiceName, res.VoiceRateIndex);
                        settings.Save();
                        DeployLeaderToEdge(res.BotId, true);
                        audio.Play("squeak");
                        ShowFloatingStatus(I18n.T("新伙伴「", "New pet “") + res.BotName + I18n.T("」已领养并一路小跑入驻边缘！", "” has joined the dock!"));
                    }
                    else if (res.PetSpec != null)
                    {
                        settings.ActivePetId = res.PetSpec.Id;
                        if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) settings.BindPetToLeader(hiveEngine.ActiveBotId, res.PetSpec.Id);
                        settings.Save();
                        pendingWelcomeDemo = "juggle"; WakeMainLoop();
                        ShowFloatingStatus(I18n.T("已换上萌宠蛋造型「", "New look · “") + res.PetSpec.GetName(settings.Language) + I18n.T("」!", "”!"));
                    }
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed) { studio.SyncFromSettings(); studio.RefreshLeadersUi(); }
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                });
            });
        }

        static string GetExpertPackPetId(string packId)
        {
            switch ((packId ?? "").Trim().ToLowerInvariant())
            {
                case "publisher": return "cat_orange";
                case "reconcile": return "corgi_peach";
                case "radar": return "fox_cream";
                case "doc_studio": return "panda_zen";
                default: return "bee_hivenex";
            }
        }

        string PickCuteUnusedPetId()
        {
            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrEmpty(settings.ActivePetId)) used.Add(settings.ActivePetId);
            foreach (string v in settings.LeaderPetMap.Values) if (!string.IsNullOrEmpty(v)) used.Add(v);
            string[] preferred = { "bunny_sakura", "shiba_lucky", "redpanda_fluff", "penguin_puff", "bear_honey", "capy_classic", "capy_onsen", "capy_pudding", "cat_orange", "corgi_peach", "fox_cream", "panda_zen", "bee_hivenex" };
            for (int i = 0; i < preferred.Length; i++) if (!used.Contains(preferred[i])) return preferred[i];
            return PetSpec.BuiltIn[hiveEngine.GetLeaders().Count % PetSpec.BuiltIn.Length].Id;
        }

        void PromoteLeaderFromStudio(string botId)
        {
            if (shuttingDown || string.IsNullOrEmpty(botId)) return;
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly || settings.EdgeDockedLeaders.Contains(botId))
                PromoteLeaderToMainPet(botId, false, Point.Empty);
            else SwitchToLeader(botId);
        }

        void OnMarkdownLeaderTeamImported(string leadBotId, string leadName, int specialistCount)
        {
            if (shuttingDown || string.IsNullOrEmpty(leadBotId)) return;
            EnsureLeaderPetBindings();
            if (!settings.LeaderPetMap.ContainsKey(leadBotId))
                settings.BindPetToLeader(leadBotId, PickCuteUnusedPetId());
            settings.Save();

            DeployLeaderToEdge(leadBotId, true);
            audio.Play("squeak");
            string msg = specialistCount > 0
                ? string.Format(I18n.T("专家班子（由「{0}」带领 {1} 位幕后专家）已入驻！", "Added {0} and {1} specialists."), leadName, specialistCount)
                : string.Format(I18n.T("新总管「{0}」已按工作守则入驻！", "Added {0} with the imported instructions."), leadName);
            if (!IsStudioVisible) ShowFloatingStatus(msg);
            RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) { studio.SyncFromSettings(); studio.RefreshLeadersUi(); }
            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
        }

        void ImportMarkdownRoleOrTeamFromDesktop(string fileOrFolderPath)
        {
            if (shuttingDown || string.IsNullOrWhiteSpace(fileOrFolderPath)) return;
            if (!hiveEngine.IsReady)
            {
                ShowFloatingStatus(I18n.T("后台助理正在唤醒中，稍候再试哦", "Starting up. Try again shortly."));
                return;
            }
            ShowFloatingStatus(I18n.T("正在按角色守则组建新桌宠班子...", "Creating a team from the instructions…"));
            hiveEngine.ImportMarkdownRoleOrTeamAsync(fileOrFolderPath.Trim(), delegate(string leadBotId, string leadName, int count, string err)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(leadBotId))
                    {
                        ShowTactileInfo(I18n.T("提示", "Note"), I18n.T("导入角色守则或专家团没成功：", "Could not import instructions or team · ") + (string.IsNullOrEmpty(err) ? I18n.T("未找到有效的角色说明", "No valid role instructions found.") : err));
                        return;
                    }
                    string displayName = string.IsNullOrWhiteSpace(leadName) ? I18n.T("新总管", "New assistant") : leadName;
                    OnMarkdownLeaderTeamImported(leadBotId, displayName, Math.Max(0, count));
                    OpenStudioForLeader(leadBotId);
                });
            });
        }

        void ReceivePetDrop(string bot, ClipboardManager.PastedAttachment item)
        {
            if (shuttingDown || bossHidden || IsDisposed || item == null) return;
            string target = string.IsNullOrEmpty(bot) || bot == "__local_main__" ? hiveEngine.ActiveBotId : bot;
            if (!string.IsNullOrEmpty(item.Error)) ShowFloatingStatus(item.Error);
            else if (item.ImagePng != null) EnsureAiWindow().OpenImageFor(target, item.ImagePng, item.ImageSize, I18n.T("拖入的图片", "Dropped image"), null);
            else RouteDroppedItemsFromPet(target, item.Files, item.Text);
        }

        void RouteDroppedItemsFromPet(string targetBotId, string[] paths, string droppedText)
        {
            if (shuttingDown) return;
            string effectiveBot = string.IsNullOrEmpty(targetBotId) ? hiveEngine.ActiveBotId : targetBotId;

            if (paths != null && paths.Length > 0)
            {
                string eggPath = FindFirstPetEggPath(paths);
                if (!string.IsNullOrEmpty(eggPath))
                {
                    StartInspectAndAdoptEgg(eggPath);
                    return;
                }

                if (paths.Length == 1)
                {
                    string single = (paths[0] ?? "").Trim();
                    if (File.Exists(single) && StudioWindow.IsMarkdownRoleExtension(single) && hiveEngine.IsReady)
                    {
                        string syncErr;
                        if (hiveEngine.SyncLeaderHandbookFromFile(single, out syncErr))
                        {
                            audio.Play("squeak");
                            ShowFloatingStatus(I18n.T("已同步更新工作守则（", "Updated instructions (") + Path.GetFileName(single) + I18n.T("）！", ")"));
                            if (studio != null && !studio.IsDisposed) studio.RefreshLeadersUi();
                            return;
                        }
                    }

                    if (StudioWindow.IsMarkdownRoleExtension(single) || StudioWindow.IsAgentTeamFolder(single))
                    {
                        PromptFeedOrImportMarkdownChoice(single, effectiveBot, paths);
                        return;
                    }
                }

                EnsureAiWindow().OpenWithDroppedFiles(effectiveBot, paths);
                return;
            }

            if (!string.IsNullOrWhiteSpace(droppedText))
                EnsureAiWindow().OpenWithDroppedText(effectiveBot, droppedText);
        }

        IWin32Window GetDialogOwner()
        {
            if (studio != null && !studio.IsDisposed && studio.Visible && studio.WindowState != FormWindowState.Minimized)
                return studio;
            if (aiWindow != null && !aiWindow.IsDisposed && aiWindow.Visible && aiWindow.WindowState != FormWindowState.Minimized)
                return aiWindow;
            return null;
        }

        void ShowTactileInfo(string title, string message)
        {
            WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
            float dpi = DetectDpi(Cursor.Position);
            IWin32Window owner = GetDialogOwner();
            Form ownerForm = owner as Form;
            bool wasTop = (ownerForm != null && !ownerForm.IsDisposed && ownerForm.TopMost);
            try
            {
                if (wasTop) ownerForm.TopMost = false;
                TactileDialog.ShowInfo(owner, pal, dpi, title, message);
            }
            finally
            {
                if (wasTop && ownerForm != null && !ownerForm.IsDisposed) ownerForm.TopMost = true;
            }
        }

        void PromptFeedOrImportMarkdownChoice(string mdOrFolderPath, string targetBotId, string[] allPaths)
        {
            WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
            float dpi = DetectDpi(Cursor.Position);
            string leaderName = string.IsNullOrEmpty(targetBotId) ? GetActiveLeaderDisplayName() : hiveEngine.GetBotName(targetBotId);
            bool isFolder = Directory.Exists(mdOrFolderPath);
            string itemName = Path.GetFileName(mdOrFolderPath.TrimEnd('\\', '/'));

            string title = isFolder ? I18n.T("发现含工作守则的文件夹", "Team folder detected") : I18n.T("发现角色守则文档", "Instructions found");
            string msg = I18n.T("你要把「", "How should I use “") + TruncateOneLine(itemName, 20) + I18n.T("」怎么处理？\n\n既可以直接投喂给当前桌宠阅读处理，也可以按里面的角色说明招入新的领导或专家团。", "”?\n\nAttach it to the current chat or use its instructions to add a new assistant or team.");
            string primaryLbl = I18n.T("投喂给「", "Attach for “") + TruncateOneLine(leaderName, I18n.English ? 15 : 6) + I18n.T("」", "”");
            string secondaryLbl = isFolder ? I18n.T("招入专家班子", "Add team") : I18n.T("招入为新领导", "Add assistant");

            IWin32Window owner = GetDialogOwner();
            Form ownerForm = owner as Form;
            bool wasTop = (ownerForm != null && !ownerForm.IsDisposed && ownerForm.TopMost);
            int choice;
            try
            {
                if (wasTop) ownerForm.TopMost = false;
                choice = TactileDialog.ShowChoice(owner, pal, dpi, title, msg, primaryLbl, secondaryLbl, I18n.T("取消", "Cancel"));
            }
            finally
            {
                if (wasTop && ownerForm != null && !ownerForm.IsDisposed) ownerForm.TopMost = true;
            }

            if (choice == 0) EnsureAiWindow().OpenWithDroppedFiles(targetBotId, allPaths);
            else if (choice == 1) ImportMarkdownRoleOrTeamFromDesktop(mdOrFolderPath);
        }

        readonly HashSet<string> marketRequests = new HashSet<string>(StringComparer.Ordinal);

        void LaunchExpertPack(string packId)
        {
            if (shuttingDown || string.IsNullOrWhiteSpace(packId)) return;
            string key = "pack:" + packId;
            if (!marketRequests.Add(key)) return;
            ShowFloatingStatus(I18n.T("正在加入专家团队…", "Adding specialists…"));
            hiveEngine.LaunchExpertPackAsync(packId, delegate(string leadBotId, string name, string err)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    marketRequests.Remove(key);
                    if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(leadBotId))
                    { ShowTactileInfo(I18n.T("提示", "Note"), I18n.T("启动专家团队没成功：", "Could not start team · ") + (string.IsNullOrEmpty(err) ? I18n.T("请稍后再试", "Try again later.") : err)); return; }
                    settings.MarketLeaders[key] = leadBotId;
                    if (!settings.LeaderPetMap.ContainsKey(leadBotId) || !settings.EdgeDockedLeaders.Contains(leadBotId))
                        settings.BindPetToLeader(leadBotId, GetExpertPackPetId(packId));
                    settings.Save();
                    DeployLeaderToEdge(leadBotId, true);
                    audio.Play("squeak");
                    ShowFloatingStatus(I18n.T("已加入「", "Added “") + name + I18n.T("」，可直接对话", "”. Ready to chat."));
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed)
                    {
                        if (studio.CanOpenMarketResult) studio.OpenForLeader(leadBotId);
                        else studio.RefreshLeadersUi();
                    }
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                });
            });
        }

        void HireOfficialLeader(string officialId, string customName)
        {
            if (shuttingDown || string.IsNullOrWhiteSpace(officialId)) return;
            string key = "official:" + officialId;
            if (!marketRequests.Add(key)) return;
            ShowFloatingStatus(I18n.T("正在加入官方助理…", "Adding featured assistant…"));
            hiveEngine.HireOfficialAsync(officialId, customName, delegate(LeaderBotView bot, string err)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    marketRequests.Remove(key);
                    if (bot == null || !string.IsNullOrEmpty(err))
                    { ShowTactileInfo(I18n.T("提示", "Note"), I18n.T("招入官方助手没成功：", "Could not add this assistant · ") + (string.IsNullOrEmpty(err) ? I18n.T("请稍后再试", "Try again later.") : err)); return; }
                    settings.MarketLeaders[key] = bot.Id;
                    settings.BindPetToLeader(bot.Id, PickCuteUnusedPetId());
                    settings.Save();
                    DeployLeaderToEdge(bot.Id, true);
                    audio.Play("squeak");
                    ShowFloatingStatus(I18n.T("已加入「", "Added “") + bot.Name + I18n.T("」，可直接对话", "”. Ready to chat."));
                    RefreshTrayMenu();
                    if (studio != null && !studio.IsDisposed)
                    {
                        if (studio.CanOpenMarketResult) studio.OpenForLeader(bot.Id);
                        else studio.RefreshLeadersUi();
                    }
                    if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
                });
            });
        }

        void PromptCreateNewLeader()
        {
            WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
            float dpi = DetectDpi(Cursor.Position);
            int defaultIdx = petLibrary.All.Count > 0
                ? Math.Min(petLibrary.All.Count - 1, Math.Max(0, hiveEngine.GetLeaders().Count))
                : 0;

            string newName, newRole, pickedPetId;
            IWin32Window owner = GetDialogOwner();
            Form ownerForm = owner as Form;
            bool wasTop = (ownerForm != null && !ownerForm.IsDisposed && ownerForm.TopMost);
            bool confirmed;
            try
            {
                if (wasTop) ownerForm.TopMost = false;
                confirmed = TactileDialog.ShowCreateLeader(
                    owner, pal, dpi, new List<PetSpec>(petLibrary.All),
                    delegate(PetSpec spec) { return GetMenuPetThumb(spec); },
                    defaultIdx, out newName, out newRole, out pickedPetId);
            }
            finally
            {
                if (wasTop && ownerForm != null && !ownerForm.IsDisposed) ownerForm.TopMost = true;
            }

            if (!confirmed) return;
            if (string.IsNullOrEmpty(pickedPetId)) pickedPetId = "capy_classic";
            string prevActiveId = hiveEngine.ActiveBotId;
            hiveEngine.CreateLeaderAsync(newName, newRole, delegate(LeaderBotView bot, string err)
            {
                if (IsDisposed || shuttingDown) return;
                BeginInvoke((Action)delegate
                {
                    if (bot != null)
                    {
                        settings.BindPetToLeader(bot.Id, pickedPetId);
                        if (!string.IsNullOrEmpty(prevActiveId) && prevActiveId != bot.Id && !settings.EdgeDockedLeaders.Contains(prevActiveId))
                            settings.EdgeDockedLeaders.Insert(0, prevActiveId);
                        settings.ActiveLeaderId = bot.Id;
                        settings.ActivePetId = pickedPetId;
                        settings.Save();
                        pendingWelcomeDemo = "juggle"; pendingReminderText = I18n.T("新领导 ", "New assistant ") + bot.Name + I18n.T(" 上岗啦!", " is ready!");
                        WakeMainLoop();
                        RefreshEdgeDock(prevActiveId); RefreshTrayMenu();
                        if (studio != null && !studio.IsDisposed) { studio.SyncFromSettings(); studio.RefreshLeadersUi(); }
                        if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.OnLeaderSwitched(bot.Name);
                    }
                    else if (!string.IsNullOrEmpty(err))
                        ShowTactileInfo(I18n.T("提示", "Note"), I18n.T("招新领导没成功：", "Could not add assistant · ") + err);
                });
            });
        }

        void TriggerVoiceHotkey(bool external = false)
        {
            if (shuttingDown) return;
            if (dictation != null && !dictation.IsDisposed)
            {
                if (dictation.Ready) dictation.InsertFromKey();
                else if (voiceEngine.IsListening) voiceEngine.FinishDictation();
                return;
            }
            if (external && !voiceEngine.IsListening && TryDictate()) return;
            if (VoiceUsesQuickWindow) { voiceEngine.ToggleListening(); return; }
            if (IsStudioChatOpen) { studio.ToggleComposerVoiceDictation(); return; }
            if (voiceEngine.IsListening)
            {
                bool isCloudAsr = !string.IsNullOrWhiteSpace(settings.VoiceCloudUrl) && !string.IsNullOrWhiteSpace(AiClient.ServiceKey(settings.VoiceCloudUrl, settings.VoiceCloudKey, settings));
                voiceEngine.StopListening();
                if (!isCloudAsr && voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.HideQuietly();
                return;
            }
            if (voiceEngine.StartListening() && !bossHidden)
                EnsureVoiceBubble().ShowListening(GetVoiceBubbleAnchor(), GetActiveLeaderDisplayName(), I18n.T("正在听你说，可说「回边上」「原地趴着」「叫XX出来」或直接吩咐...", "Listening. Try “Dock”, “Stay here” or “Follow me”."));
        }

        void OnHelperWindowVisibilityChanged(object sender, EventArgs e)
        {
            if (shuttingDown) return;
            ScheduleIdleTrim(12000);
        }

        bool HasOpenWorkspace
        {
            get
            {
                return IsStudioVisible || (clipWindow != null && !clipWindow.IsDisposed && clipWindow.Visible)
                    || (aiWindow != null && !aiWindow.IsDisposed && aiWindow.Visible);
            }
        }

        // 在不同窗口之间切换时撤销上一次隐藏留下的清理任务。
        void ScheduleIdleTrim(int delay)
        {
            trimTimer.Stop();
            if (HasOpenWorkspace) return;
            trimTimer.Interval = delay;
            trimTimer.Start();
        }

        // ==================== HANDLE, HOTKEYS, BOSS KEY & TOOLS ====================

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            EnsureSurfaceSize(ComputeWindowSize());
            clipHooked = ClipboardManager.AddClipboardFormatListener(Handle);
            ReRegisterHotkeys();
            ApplyStealthAffinity();
            ApplyCursorToy();
            SyncMainPetHitTestMode();
            EnsureEdgeDock();
            RefreshEdgeDock(null);
            if (ShouldShowMainPet()) tickTimer.Start();
            StartPresence();
            StartSingleInstanceWakeListener();
            hiveEngine.StartAsync();

            if (settings.IsFirstLaunch)
            {
                try
                {
                    string askKey = settings.Hotkeys.Hint(HotkeySet.IdAskAi);
                    string studioKey = settings.Hotkeys.Hint(HotkeySet.IdStudio);
                    string welcomeTip = settings.Language == 1
                        ? askKey + " opens Quick Ask. " + studioKey + " opens Studio. Connect a model in Preferences."
                        : askKey + I18n.T(" 快捷提问，", " to ask, ") + studioKey + I18n.T(" 打开工作台。提醒和待办可直接用，AI 对话请先在偏好设置中连接模型。", " for Studio. Reminders and to-dos work offline. Connect a model for AI chat.");
                    if (hotkeyOk[HotkeySet.IdAskAi] && hotkeyOk[HotkeySet.IdStudio])
                        tray.ShowBalloonTip(5500, Strings.AppTitle(settings.Language), welcomeTip, ToolTipIcon.None);
                }
                catch { }
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SyncMainPetVisibility();

            if (settings.IsFirstLaunch && !firstLaunchStudioScheduled && !shuttingDown)
            {
                firstLaunchStudioScheduled = true;
                firstRunOpenTimer = new System.Windows.Forms.Timer { Interval = 350 };
                firstRunOpenTimer.Tick += delegate
                {
                    if (firstRunOpenTimer != null)
                    {
                        firstRunOpenTimer.Stop();
                        firstRunOpenTimer.Dispose();
                        firstRunOpenTimer = null;
                    }
                    if (IsDisposed || shuttingDown || bossHidden) return;
                    if (!IsStudioVisible)
                    {
                        trimTimer.Stop();
                        StudioWindow sw = EnsureStudio();
                        sw.SelectTab(0);
                        sw.SyncFromSettings();
                        sw.ShowAndFocus();
                    }
                };
                firstRunOpenTimer.Start();
            }

            if (!startupHotkeyNoticeShown && lastFailedHotkeyLabels.Count > 0 && !shuttingDown)
            {
                startupHotkeyNoticeShown = true;
                startupHotkeyNoticeTimer = new System.Windows.Forms.Timer { Interval = 1800 };
                startupHotkeyNoticeTimer.Tick += delegate
                {
                    if (startupHotkeyNoticeTimer != null)
                    {
                        startupHotkeyNoticeTimer.Stop();
                        startupHotkeyNoticeTimer.Dispose();
                        startupHotkeyNoticeTimer = null;
                    }
                    List<string> failedCopy = lastFailedHotkeyLabels;
                    if (IsDisposed || shuttingDown || bossHidden || failedCopy.Count == 0) return;
                    string summary;
                    if (failedCopy.Count == 1)
                        summary = I18n.T("快捷键", "Shortcuts") + failedCopy[0] + I18n.T("已被其他软件占用，可在偏好设置里换个按键", " is in use. Change it in Settings.");
                    else if (failedCopy.Count == 2)
                        summary = I18n.T("快捷键", "Shortcuts") + failedCopy[0] + "、" + failedCopy[1] + I18n.T("已被占用，可在偏好设置里换键", " is in use. Change it in Settings.");
                    else
                        summary = I18n.T("快捷键", "Shortcuts") + failedCopy[0] + I18n.T("等 ", " and others · ") + failedCopy.Count + I18n.T(" 项已被占用，可在偏好设置里换键", " shortcuts in use. Change them in Settings.");
                    ShowFloatingStatus(summary);
                };
                startupHotkeyNoticeTimer.Start();
            }
        }

        void ReRegisterHotkeys()
        {
            registeredKeys = new HotkeyRegistration(
                (id, key) => RegisterHotKey(Handle, HK_BASE + id, key.Modifiers | MOD_NOREPEAT, (uint)key.Key),
                id => UnregisterHotKey(Handle, HK_BASE + id));
            registeredKeys.Start(settings.Hotkeys);
            RefreshHotkeyStatus();
        }

        string ApplyHotkeys(HotkeyBinding[] next, int changed)
        {
            if (!IsHandleCreated || registeredKeys == null || shuttingDown) return I18n.T("窗口暂不可用，原快捷键已保留", "Window unavailable. Previous shortcut kept.");
            string error = registeredKeys.Apply(settings.Hotkeys, next, changed, delegate
            {
                settings.Save();
                return !settings.LastSaveFailed;
            });
            if (error.Length == 0)
            {
                RefreshHotkeyStatus();
                RefreshTrayMenu();
                if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.Invalidate(true);
            }
            return error;
        }

        void RefreshHotkeyStatus()
        {
            lastFailedHotkeyLabels.Clear();
            for (int i = 0; i < HotkeySet.Count; i++)
            {
                HotkeyBinding key = settings.Hotkeys.Bindings[i];
                hotkeyOk[i] = registeredKeys.Active(i);
                if (key.IsValid && !hotkeyOk[i])
                    lastFailedHotkeyLabels.Add(HotkeySet.ActionName(i, settings.Language) + I18n.T("（", " (") + key.ToDisplayString() + I18n.T("）", ")"));
            }
            if (studio != null && !studio.IsDisposed) studio.UpdateHotkeyStatus(hotkeyOk);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == EdgeMouseShortcut.DragMessage)
            {
                if (CanWatchDockDrag) edgeDock.BeginPointerDrag(hiveEngine.ActiveBotId, new Point(m.WParam.ToInt32(), m.LParam.ToInt32()));
                return;
            }
            if (m.Msg == EdgeMouseShortcut.AltMessage) { ReceiveAlt(m.WParam != IntPtr.Zero); return; }
            if (m.Msg == EdgeMouseShortcut.ToggleMessage) { ToggleEdgeFromMouse(); return; }
            if (m.Msg == WM_INPUT) ProcessRawInput(m.LParam);
            else if (m.Msg == ClipboardManager.WM_CLIPBOARDUPDATE) { clipboard.OnClipboardUpdated(); return; }
            else if (m.Msg == WM_HOTKEY)
            {
                if (shuttingDown || registeredKeys == null) return;
                int slot = registeredKeys.FindAction(m.WParam.ToInt32() - HK_BASE, m.LParam, settings.Hotkeys);
                if (slot < 0) return;
                waitAltUp = EdgeMouseShortcut.AltOnly();
                UpdateAltResponse(clock.Elapsed.TotalSeconds, waitAltUp);
                if (IsStudioVisible && studio.CaptureRegisteredHotkey(slot)) return;
                if (slot == HotkeySet.IdBossHide) { ToggleBossHide(); return; }
                if (activeSnip != null) return;
                if (bossHidden) ToggleBossHide();
                if (slot == HotkeySet.IdStudio) { if (!RecallWindow(studio)) ToggleStudio(); return; }
                if (slot == HotkeySet.IdClipboard) { if (!RecallWindow(clipWindow)) ToggleClipboardPopup(); return; }
                if (slot == HotkeySet.IdAskAi) { if (!RecallWindow(aiWindow)) ToggleAiPopup(); return; }
                if (slot == HotkeySet.IdSelectHelper) { TriggerSelectionHelper(false); return; }
                if (slot == HotkeySet.IdTranslate) { TriggerSelectionHelper(true); return; }
                if (slot == HotkeySet.IdSnipScreen) { TriggerScreenSnipToAi(null); return; }
                if (slot == HotkeySet.IdVoice) { TriggerVoiceHotkey(true); return; }
            }
            else if (m.Msg == Win32Ui.WM_MOUSEACTIVATE) { m.Result = new IntPtr(Win32Ui.MA_NOACTIVATE); return; }
            else if (m.Msg == WM_NCHITTEST)
            {
                long pos = m.LParam.ToInt64();
                if (!MainInteractive || (!IsStayPutInteractive && !stayPutMouseDown &&
                    !OnPaintedPet(new Point(unchecked((short)pos), unchecked((short)(pos >> 16))))))
                { m.Result = new IntPtr(-1); return; }
            }
            base.WndProc(ref m);
        }

        // ==================== STAYPUT DIRECT MOUSE DRAG, RIGHT-CLICK & FILE-DROP FEEDING ====================

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !MainInteractive) return;
            Point pt = PointToScreen(e.Location);
            if (!OnPaintedPet(pt)) return;
            bool alt = prepareGrab || EdgeMouseShortcut.AltOnly();
            if (!alt && !IsStayPutInteractive) return;
            double now = clock.Elapsed.TotalSeconds;
            Size range = SystemInformation.DoubleClickSize;
            // 只有宠物窗口本身收到的两次按下才算双击。拖动后会取消本次计时。
            bool canDock = IsStayPutInteractive ? !alt : alt;
            if (canDock && alt == lastLeftDownAlt &&
                now - lastLeftDownTime <= SystemInformation.DoubleClickTime / 1000.0 &&
                Math.Abs(pt.X - lastLeftDownScreen.X) <= Math.Max(2, range.Width / 2) &&
                Math.Abs(pt.Y - lastLeftDownScreen.Y) <= Math.Max(2, range.Height / 2))
            {
                lastLeftDownTime = -10;
                pendingClickMask &= ~1;
                StartScurryMainPetToEdge();
                return;
            }
            BeginPetGrab(pt, alt);
            lastLeftDownTime = now;
            lastLeftDownScreen = pt;
            lastLeftDownAlt = alt;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (stayPutMouseDown) MovePetGrab(Cursor.Position);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && stayPutMouseDown) EndPetGrab(Cursor.Position, false);
            else if (e.Button == MouseButtons.Right && IsStayPutInteractive && !prepareGrab)
                ShowMainPetContextMenu(Cursor.Position);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && stayPutMouseDown) EndPetGrab(Point.Empty, true);
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (!CanReceiveDrop || !ClipboardManager.AcceptsDrop(drgevent))
            {
                drgevent.Effect = DragDropEffects.None;
                if (feedDragActive) { feedDragActive = false; WakeMainLoop(); }
                return;
            }
            drgevent.Effect = DragDropEffects.Copy;
            if (!feedDragActive)
            {
                feedDragActive = true;
                audio.Play("pop");
                WakeMainLoop();
            }
        }

        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            if (!CanReceiveDrop || !ClipboardManager.AcceptsDrop(drgevent))
            {
                drgevent.Effect = DragDropEffects.None;
                if (feedDragActive) { feedDragActive = false; WakeMainLoop(); }
                return;
            }
            drgevent.Effect = DragDropEffects.Copy;
            if (!feedDragActive)
            {
                feedDragActive = true;
                WakeMainLoop();
            }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            if (feedDragActive)
            {
                feedDragActive = false;
                WakeMainLoop();
            }
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            bool accept = CanReceiveDrop;
            feedDragActive = false;
            SetDropTarget(false);
            WakeMainLoop();
            if (!accept) return;
            ClipboardManager.PastedAttachment item = ClipboardManager.ReadDrop(drgevent);
            if (item == null) return;
            audio.Play("munch");
            pendingWelcomeDemo = "snack";
            string activeBot = hiveEngine.ActiveBotId;
            BeginInvoke((Action)delegate { ReceivePetDrop(activeBot, item); });
        }

        void ToggleBossHide()
        {
            if (shuttingDown) return;
            bossHidden = !bossHidden;
            PicturePin.Cover(bossHidden, coveringBounds);
            if (bossHidden && clipWindow != null) clipWindow.CloseStrip();
            if (bossHidden && petSizePopup != null && !petSizePopup.IsDisposed) petSizePopup.Close();
            audio.Muted = bossHidden;
            voiceEngine.Muted = bossHidden;
            if (bossHidden)
            {
                DeferTaskToast();
                TactilePopupMenu.CloseActive();
                RoundDropdown.CloseActive();
                TactileModalForm.CoverDialogs(true);
                if (activeSnip != null && !activeSnip.IsDisposed) activeSnip.DialogResult = DialogResult.Cancel;
                if (scurryActive) CancelScurry();
                voiceDirectActive = false;
                SyncPetInput();
                tickTimer.Stop(); Hide();
                if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.SetBossHidden(true);
                if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.HideQuietly();
                foreach (Form f in new Form[] { studio, clipWindow, aiWindow, approvalWindow, collabWindow, acceptanceWindow, eggAdoptWindow, peerContactCard, delegationTraceCard, browserGateCard })
                    if (f != null && !f.IsDisposed && f.Visible) f.Hide();
                voiceOrigin = "";
                CloseDictation();
                alertTimer.Stop();
                audio.Stop(); voiceEngine.StopSpeaking(); voiceEngine.CancelListening();
                CursorToys.Restore(); laserTrail.HideTrail();
                TrimWorkingSetQuietly();
            }
            else
            {
                SyncEdgeDockVisibility(); SyncMainPetVisibility();
                TactileModalForm.CoverDialogs(false);
                ShowPendingDecisions();
                ShowNextReminder();
                CheckMissedRoutinesOnce();
                if (!settings.Paused && !IsStudioVisible) ApplyCursorToy();
            }
        }

        static Tuple<byte[], Size> CaptureForegroundWindowPng(IntPtr hwnd)
        {
            try
            {
                RECT rc;
                if (hwnd == IntPtr.Zero || hwnd != Win32Ui.GetForegroundWindowHandle() || !GetWindowRect(hwnd, out rc)) return null;
                Rectangle r = Rectangle.Intersect(SystemInformation.VirtualScreen, Rectangle.FromLTRB(rc.Left, rc.Top, rc.Right, rc.Bottom));
                if (r.Width < 40 || r.Height < 40) return null;
                using (Bitmap raw = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics g = Graphics.FromImage(raw))
                        g.CopyFromScreen(r.Location, Point.Empty, r.Size, CopyPixelOperation.SourceCopy);
                    if (hwnd != Win32Ui.GetForegroundWindowHandle()) return null;
                    byte[] png = ClipboardManager.CompressImageToPng(raw, ClipboardManager.ScreenshotLimit);
                    return Tuple.Create(png, ClipboardManager.FitImageSize(raw.Size, ClipboardManager.ScreenshotLimit));
                }
            }
            catch { return null; }
        }

        // 已在前台时同一按键收起。位于其他窗口后面时直接切回，保留草稿、搜索和当前页面。
        bool RecallWindow(Form window)
        {
            if (window == null || window.IsDisposed || !window.Visible) return false;
            if (!window.Enabled) return true;
            if (window.WindowState != FormWindowState.Minimized && (window.ContainsFocus || ActiveForm == window))
                return false;
            if (window == clipWindow) clipWindow.RememberPasteTarget();
            if (window == aiWindow) aiWindow.RememberForegroundWindow();
            if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
            window.BringToFront();
            window.Activate();
            Win32Ui.TrySetForegroundWindow(window.Handle);
            return true;
        }

        void ToggleClipboardPopup() { if (shuttingDown) return; ClipboardWindow cw = EnsureClipWindow(); if (cw.Visible) cw.Hide(); else cw.ShowAtCursor(); }
        void ToggleAiPopup() { if (shuttingDown) return; AiPopupWindow aw = EnsureAiWindow(); if (aw.Visible) aw.Hide(); else aw.OpenFresh(); }

        void OnSendClipItemToAi(ClipItem item)
        {
            if (item == null || shuttingDown) return;
            AiPopupWindow aw = EnsureAiWindow();
            if (item.IsImage && item.ImagePngBytes != null) aw.OpenWithImage(item.ImagePngBytes, new Size(item.ImageWidth, item.ImageHeight), I18n.T("来自剪贴板截图", "Clipboard image"), null);
            else if (!string.IsNullOrEmpty(item.Text)) aw.OpenWithText(item.Text, I18n.T("来自剪贴板", "Clipboard"));
        }

        void OnTranslateClipItem(ClipItem item)
        {
            if (item == null || shuttingDown) return;
            AiPopupWindow aw = EnsureAiWindow();
            if (item.IsImage && item.ImagePngBytes != null) aw.OpenWithImage(item.ImagePngBytes, new Size(item.ImageWidth, item.ImageHeight), I18n.T("来自剪贴板截图", "Clipboard image"), I18n.T("请识别并翻译这张图里的文字内容，直接输出清晰译文：", "Read this image and translate the text into English. Return only the translation."));
            else if (!string.IsNullOrEmpty(item.Text)) aw.OpenAndAutoTranslate(item.Text, I18n.T("秒译剪贴板内容", "Translate clipboard"));
        }

        void TriggerSelectionHelper(bool autoTranslate)
        {
            if (shuttingDown) return;
            clipboard.ReadSelection(delegate(string grabbed)
            {
                if (shuttingDown || bossHidden) return;
                AiPopupWindow aw = EnsureAiWindow();
                if (autoTranslate) aw.OpenAndAutoTranslate(grabbed, I18n.T("划词翻译", "Translate selection"));
                else aw.OpenWithText(grabbed, I18n.T("选中的文字", "Selected text"));
            });
        }

        SnipOverlay activeSnip;
        void TriggerScreenSnipToAi(string autoPrompt)
        {
            if (activeSnip != null) return;
            string target = hiveEngine.ActiveBotId;
            if (aiWindow != null && !aiWindow.IsDisposed)
            {
                if (aiWindow.Visible) { aiWindow.RequestRegion(autoPrompt); return; }
                if (!aiWindow.CanStartDirectSnip(target)) return;
            }
            SnipForLeader(target, autoPrompt, true);
        }

        void SnipForLeader(string target, string autoPrompt, bool directSnip = false)
        {
            if (shuttingDown || bossHidden || activeSnip != null) return;
            try
            {
                byte[] png;
                Size size;
                using (SnipOverlay snip = new SnipOverlay(settings.ThemeMode))
                {
                    activeSnip = snip;
                    SyncPetInput();
                    if (snip.ShowDialog() != DialogResult.OK || shuttingDown || bossHidden) return;
                    png = snip.CapturedPng;
                    size = snip.CapturedSize;
                }
                if (png != null) EnsureAiWindow().OpenImageFor(target, png, size, I18n.T("框选截图", "Screenshot"), autoPrompt, directSnip);
                else ShowFloatingStatus(I18n.T("截图未完成，请缩小选区再试", "Snip canceled. Try a smaller area."), 3500);
            }
            catch (Exception)
            {
                if (!shuttingDown && !bossHidden) ShowFloatingStatus(I18n.T("无法截取当前屏幕，可复制图片后粘贴", "Cannot capture this screen. Copy and paste an image instead."), 3500);
            }
            finally
            {
                activeSnip = null;
                SyncPetInput();
                TrimWorkingSetQuietly();
            }
        }

        void OnMemoryTrimTick(object sender, EventArgs e)
        {
            trimTimer.Stop();
            if (shuttingDown || HasOpenWorkspace) return;
            if (studio != null && !studio.IsDisposed) studio.ReleaseCachedResources();
            if (clipWindow != null && !clipWindow.IsDisposed) clipWindow.ReleaseThumbCache();
            // 工作台和弹窗都收起后，归还 WinForms 保留的整窗绘图缓冲。
            BufferedGraphicsManager.Current.Invalidate();
            TrimWorkingSetQuietly();
            startupTrimDone = true;
        }

        static void TrimWorkingSetQuietly()
        {
            try { GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false); SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1)); }
            catch { }
        }

        // ==================== RAW INPUT & FRAME LOOP (WITH IDLE DIRTY-FRAME SKIP) ====================

        bool rawMouseActive;

        void SetRawMouseInput(bool active)
        {
            if (rawMouseActive == active) return;
            const uint InputSink = 0x100, Remove = 0x01;
            RAWINPUTDEVICE[] dev = { new RAWINPUTDEVICE {
                usUsagePage = 0x01, usUsage = 0x02, dwFlags = active ? InputSink : Remove,
                hwndTarget = active ? Handle : IntPtr.Zero
            } };
            if (RegisterRawInputDevices(dev, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))))
                rawMouseActive = active;
        }

        void ProcessRawInput(IntPtr lParam)
        {
            if (shuttingDown || bossHidden || mainCovered || settings.Paused || IsStudioVisible ||
                scurryActive || settings.FollowMode == (int)PetFollowMode.EdgeOnly) return;
            uint hdrSize = (uint)(8 + 2 * IntPtr.Size), len = (uint)rawBuf.Length;
            uint got = GetRawInputData(lParam, 0x10000003u, rawBuf, ref len, hdrSize);
            if (got == uint.MaxValue || got < hdrSize + 8 || rawBuf[0] != 0) return;

            int pos = (int)hdrSize + 4;
            int btnFlags = BitConverter.ToUInt16(rawBuf, pos);
            int pressed = ((btnFlags & 0x0001) != 0 ? 1 : 0) | ((btnFlags & 0x0004) != 0 ? 2 : 0) | ((btnFlags & 0x0010) != 0 ? 4 : 0);

            if ((pressed & 4) != 0 && EdgeMouseShortcut.AltOnly()) return;
            if ((pressed & 2) != 0 && EdgeMouseShortcut.AltOnly())
            {
                Point menuPt = Cursor.Position;
                BeginInvoke((Action)delegate { ShowMainPetContextMenu(menuPt); });
                return;
            }

            if ((pressed & 1) != 0 && EdgeMouseShortcut.AltOnly()) pressed &= ~1;
            // 在按下的消息里记起点，避免快速拖动在两帧之间越过触发距离。
            if ((pressed & 1) != 0) pointerDrag.Begin(Cursor.Position);
            if (pressed != 0) pendingClickMask |= pressed;
            if (settings.AllowWheelRoll && (btnFlags & 0x0400) != 0) pendingWheelDelta += BitConverter.ToInt16(rawBuf, pos + 2);
            if (pressed != 0 || (pointerDrag.Dragging && (btnFlags & 0x0002) != 0) ||
                (settings.AllowWheelRoll && (btnFlags & 0x0400) != 0))
            {
                WakeMainLoop();
            }
            else if (tickTimer.Enabled && tickTimer.Interval > 18 && !scurryActive)
            {
                Point hoverPt = Cursor.Position;
                double unitPx = surfaceSize / CapyRenderer.CanvasWidthUnits;
                double nuzzleRad = 72.0 * unitPx;
                double dx = hoverPt.X - lastPetWorldX;
                double dy = hoverPt.Y - lastPetWorldY;
                // 即使在打盹，移动鼠标也应立即跟随。趴窝模式只响应靠近或激光轨迹。
                if (hoverPt != lastFrameCursor && (pointerDrag.Down || settings.FollowMode == (int)PetFollowMode.FollowMouse ||
                    (settings.CursorToy == CursorToys.Laser && settings.LaserTrail) || dx * dx + dy * dy < nuzzleRad * nuzzleRad))
                    WakeMainLoop();
            }
        }

        static bool VecNear(Vec3 a, Vec3 b, double eps)
        {
            return Math.Abs(a.X - b.X) <= eps && Math.Abs(a.Y - b.Y) <= eps && Math.Abs(a.Z - b.Z) <= eps;
        }

        internal static bool IsPoseVisuallySame(CapyPose a, CapyPose b)
        {
            const double angEps = 0.008;
            const double posEps = 0.05;
            return Math.Abs(a.Yaw - b.Yaw) <= angEps &&
                   Math.Abs(a.Pitch - b.Pitch) <= angEps &&
                   Math.Abs(a.Roll - b.Roll) <= angEps &&
                   Math.Abs(a.Squash - b.Squash) <= angEps &&
                   Math.Abs(a.LookYaw - b.LookYaw) <= angEps &&
                   Math.Abs(a.LookPitch - b.LookPitch) <= angEps &&
                   Math.Abs(a.LookRoll - b.LookRoll) <= angEps &&
                   Math.Abs(a.GazeX - b.GazeX) <= angEps &&
                   Math.Abs(a.GazeY - b.GazeY) <= angEps &&
                   Math.Abs(a.EyeOpen - b.EyeOpen) <= angEps &&
                   Math.Abs(a.Eager - b.Eager) <= angEps && a.StrideFrame == b.StrideFrame &&
                   Math.Abs(a.Happy - b.Happy) <= angEps &&
                   Math.Abs(a.Blush - b.Blush) <= angEps &&
                   Math.Abs(a.MouthOpen - b.MouthOpen) <= angEps &&
                   Math.Abs(a.Breath - b.Breath) <= 0.015 &&
                   Math.Abs(a.EarPerk - b.EarPerk) <= angEps &&
                   Math.Abs(a.EarWiggleL - b.EarWiggleL) <= angEps &&
                   Math.Abs(a.EarWiggleR - b.EarWiggleR) <= angEps &&
                   Math.Abs(a.PawLiftL - b.PawLiftL) <= angEps &&
                   Math.Abs(a.PawLiftR - b.PawLiftR) <= angEps &&
                   Math.Abs(a.Tuck - b.Tuck) <= angEps &&
                   Math.Abs(a.SleepLevel - b.SleepLevel) <= angEps &&
                   VecNear(a.Offset, b.Offset, posEps) &&
                   VecNear(a.TopperOffset, b.TopperOffset, posEps) &&
                   VecNear(a.FootFL, b.FootFL, posEps) &&
                   VecNear(a.FootFR, b.FootFR, posEps) &&
                   VecNear(a.FootBL, b.FootBL, posEps) &&
                   VecNear(a.FootBR, b.FootBR, posEps);
        }

        bool CanSkipIdleFrame(BrainOutput bo, PetSpec spec, int dstX, int dstY, bool mouseNearPet)
        {
            if (mouseNearPet || !hasLastRender || scurryActive || mainGrip.Moving || bo.RecommendedFps > 10 || aiThinking || pointerDrag.Down ||
                feedDragActive || currentFeedLevel > 0.005 || stayPutDraggingPet) return false;
            if (dstX != lastRenderedDstX || dstY != lastRenderedDstY || surfaceSize != lastRenderedSize) return false;
            if (!string.Equals(spec.Id, lastRenderedPetId, StringComparison.Ordinal)) return false;

            CapyPose p = bo.Pose;
            if (p.WorkState != PetWorkState.None || p.SwarmHelperCount > 0 ||
                p.FeedLevel > 0.01 || p.MelonHold > 0.01 || p.ImpactAlpha > 0.01 || p.TurboLevel > 0.01 ||
                p.SteamLevel > 0.01 || p.HeartLevel > 0.01 || p.DizzyLevel > 0.01 || p.SqueakLevel > 0.01 || p.ThinkLevel > 0.01 ||
                p.MusicLevel > 0.01 || p.SnackLevel > 0.01 || p.NodJoltLevel > 0.01 || p.SparkleLevel > 0.01)
                return false;

            if (p.SleepLevel > 0.02 && Math.Abs(p.FxTime - lastRenderedPose.FxTime) >= 0.22) return false;
            return IsPoseVisuallySame(p, lastRenderedPose);
        }

        void UpdatePetSpeech(ref CapyPose pose, int x, int y, bool refresh)
        {
            bool custom = !string.IsNullOrEmpty(pose.BubbleText);
            if (scurryActive || brain.Recalling || !Visible || (voiceBubble != null && voiceBubble.Visible) ||
                (!custom && pose.SqueakLevel <= 0.08))
            {
                if (petSpeech != null && petSpeech.Visible) petSpeech.Dismiss();
                return;
            }
            if (petSpeech == null || petSpeech.IsDisposed)
            {
                petSpeech = new PetSpeechWindow();
                petSpeech.HandleCreated += delegate { ApplyFormStealth(petSpeech); };
            }
            byte alpha = custom ? (byte)255 : (byte)(255 * MathUtil.Clamp01(pose.SqueakLevel * 1.4));
            petSpeech.Present(surface.Graphics, custom ? pose.BubbleText : I18n.T("咕噜！", "Purr!"), currentDpi,
                renderer.SpeechBounds(new Point(x, y)), alpha, refresh, settings.BubbleSizeAdjust);
        }

        void OnFrameTick(object sender, EventArgs e)
        {
            if (!ShouldShowMainPet()) { tickTimer.Stop(); if (Visible) Hide(); return; }

            double now = clock.Elapsed.TotalSeconds;
            if (now >= nextScreenCheck && presenceTimer.Enabled && presenceTimer.Interval > ScreenPollInterval)
            {
                PollPresence(null, EventArgs.Empty);
                if (!ShouldShowMainPet()) return;
            }
            double dt = now - lastFrameTime;
            if (dt < 0.004) return;
            lastFrameTime = now;

            Point cursor = Cursor.Position;
            bool moved = cursor != lastFrameCursor;
            if (moved) { lastFrameCursor = cursor; lastCursorMotion = now; }
            bool leftDown = (GetAsyncKeyState(0x01) & 0x8000) != 0;
            bool canWatch = !stayPutMouseDown && !stayPutDraggingPet && !prepareGrab && !grabbingWithAlt &&
                !scurryActive && !brain.Recalling && !IsStudioVisible && CanUsePetGestures &&
                (edgeDock == null || !edgeDock.IsPulling);
            bool watching = pointerDrag.Update(leftDown && canWatch, cursor, currentDpi);
            bool checkLayout = now - lastDpiCheck >= 1.0;
            // 在同一屏移动时复用缩放值，换屏立即更新，原地模式不跟着指针换屏。
            bool fixedPosition = !stayPutDraggingPet &&
                (watching || scurryActive || brain.Recalling || prepareGrab || offerDrop || settings.FollowMode == (int)PetFollowMode.StayPut);
            Point layoutAt = fixedPosition
                ? new Point((int)Math.Round(lastPetWorldX), (int)Math.Round(lastPetWorldY))
                : cursor;
            if (checkLayout || !dpiScreen.Contains(layoutAt))
            {
                dpiScreen = Screen.FromPoint(layoutAt).Bounds;
                virtualBounds = SystemInformation.VirtualScreen;
                currentDpi = DetectDpi(layoutAt);
                lastDpiCheck = now;
                EnsureSurfaceSize(ComputeWindowSize());
            }

            // 停步注视不改变鼠标穿透范围，只有靠近宠物才开放投喂。
            if (watching || offerDrop) UpdateDropTarget(watching, cursor, now);

            double targetFeed = (feedDragActive && CanReceiveDrop) ? 1.0 : 0.0;
            if (Math.Abs(currentFeedLevel - targetFeed) > 0.005)
                currentFeedLevel = MathUtil.Lerp(currentFeedLevel, targetFeed, MathUtil.DampFactor(14.0, dt));
            else
                currentFeedLevel = targetFeed;

            bool volNow = (((ushort)GetAsyncKeyState(0xAD) | (ushort)GetAsyncKeyState(0xAE) | (ushort)GetAsyncKeyState(0xAF)) & 0x8000) != 0;
            bool volEdge = volNow && !priorVolKey;
            priorVolKey = volNow;

            Rectangle vBounds = virtualBounds;
            string curBotId = hiveEngine.ActiveBotId;
            BrainInput bi = new BrainInput
            {
                Time = now, Dt = dt, MouseX = cursor.X, MouseY = cursor.Y,
                BoundsLeft = vBounds.Left, BoundsTop = vBounds.Top, BoundsWidth = vBounds.Width, BoundsHeight = vBounds.Height,
                UnitPixels = surfaceSize / CapyRenderer.CanvasWidthUnits, ScreenScale = currentDpi,
                ClickMask = pendingClickMask, WheelDelta = pendingWheelDelta, WatchingDrag = watching, VolumePressed = volEdge,
                AllowMelon = settings.AllowMelon, AllowWheelRoll = settings.AllowWheelRoll, AllowTurboClick = settings.AllowTurboClick,
                ActiveToy = settings.CursorToy, ToyReaction = settings.ToyReaction, AiThinking = aiThinking,
                ReminderText = pendingReminderText, DemoAction = pendingWelcomeDemo, FastIdle = false,
                FollowMode = (prepareGrab || grabbingWithAlt || offerDrop) ? PetFollowMode.StayPut : (PetFollowMode)MathUtil.Clamp(settings.FollowMode, 0, 2),
                WorkState = scurryActive ? PetWorkState.None : hiveEngine.GetBotWorkState(curBotId),
                SwarmHelperCount = scurryActive ? 0 : hiveEngine.GetBotHelperCount(curBotId),
                FeedLevel = currentFeedLevel, ScurryToEdge = scurryActive, EdgeTargetX = scurryTargetPt.X, EdgeTargetY = scurryTargetPt.Y
            };
            pendingClickMask = 0; pendingWheelDelta = 0; pendingWelcomeDemo = null; pendingReminderText = null;

            BrainOutput bo = brain.Step(bi);
            bool ready = !scurryActive && (prepareGrab || grabbingWithAlt);
            double worldX = stayPutDraggingPet ? stayPutDragX : (ready && hasLastRender ? lastPetWorldX : bo.PosX);
            double worldY = stayPutDraggingPet ? stayPutDragY : (ready && hasLastRender ? lastPetWorldY : bo.PosY);
            bool held = stayPutMouseDown && (stayPutDraggingPet || now - grabAt > 0.095);
            bool gripMoving = mainGrip.Step(dt, ready, held, worldX - previousGripX);
            previousGripX = worldX;
            mainGrip.Apply(ref bo.Pose, now);
            lastPetWorldX = worldX;
            lastPetWorldY = worldY;
            if (bo.SoundCue != null) audio.Play(bo.SoundCue);
            if (scurryActive)
            {
                double settle = MathUtil.SmoothStep(0.82, 1.0, bo.RunProgress);
                if (settle > 0)
                {
                    CapyPose peek = CapyMoves.EdgePeek(now, PetWorkState.None, 0, 0, 0, settings.DockOnLeft);
                    bo.Pose = CapyPose.Lerp(bo.Pose, peek, settle);
                }
            }

            double hoverDx = cursor.X - worldX;
            double hoverDy = cursor.Y - worldY;
            double hoverRad = 72.0 * bi.UnitPixels;
            // 主宠通常停在指针旁。仅在指针刚移动时提高帧率，静止后按实际动作降频。
            bool recentMotion = now - lastCursorMotion < 0.4;
            bool mouseNearPet = recentMotion && (hoverDx * hoverDx + hoverDy * hoverDy) < (hoverRad * hoverRad);

            if (surface.IsReady)
            {
                PetSpec renderSpec = (scurryActive && scurryOverridePetSpec != null) ? scurryOverridePetSpec : GetActivePet();
                int originX = (int)Math.Round(surfaceSize * (CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits));
                int originY = (int)Math.Round(surfaceSize * (CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits));
                int dstX = (int)Math.Round(worldX) - originX;
                int dstY = (int)Math.Round(worldY) - originY;

                if (!CanSkipIdleFrame(bo, renderSpec, dstX, dstY, mouseNearPet))
                {
                    renderer.RenderDirect(surface.Bits, surface.Graphics, bo.Pose, renderSpec);
                    bool follow = surfaceSize >= 300 && bi.FollowMode == PetFollowMode.FollowMouse && !scurryActive && !ready;
                    bool presented = follow ? surface.PresentFollow(Handle, dstX, dstY, renderer.PaintedBounds(bo.Pose))
                        : surface.Present(Handle, dstX, dstY);
                    lastRenderedPose = bo.Pose;
                    lastRenderedPetId = renderSpec.Id;
                    lastRenderedDstX = dstX;
                    lastRenderedDstY = dstY;
                    lastRenderedSize = surfaceSize;
                    hasLastRender = presented;
                }
                UpdatePetSpeech(ref bo.Pose, dstX, dstY, checkLayout);
            }

            if (scurryActive && bo.ArrivedAtEdge) { CompleteScurryArrival(); return; }
            if (now - lastRaiseTime > 1.4) { lastRaiseTime = now; Win32Ui.RaiseTopMostNoActivate(Handle); }

            if (settings.CursorToy == CursorToys.Laser && settings.LaserTrail && !IsStudioVisible) laserTrail.UpdateTrail(cursor, dt);
            else laserTrail.HideTrail();

            bool feedingOrDragging = feedDragActive || currentFeedLevel > 0.005 || stayPutDraggingPet;
            int targetInterval = (scurryActive || mouseNearPet || feedingOrDragging) ? 16 : (bo.RecommendedFps <= 6 ? 160 : (bo.RecommendedFps <= 10 ? 100 : (bo.RecommendedFps <= 20 ? 60 : 16)));
            if (recentMotion && settings.CursorToy == CursorToys.Laser && settings.LaserTrail && targetInterval > 16) targetInterval = 16;
            // 常见的 Windows 时钟步长约为 15.6 毫秒。仅追踪指针时避免跨过两个时钟周期。
            if (gripMoving || stayPutMouseDown || scurryActive || (watching && targetInterval == 16) || (targetInterval == 16 && bi.FollowMode == PetFollowMode.FollowMouse &&
                (recentMotion || bo.StateName == "walk" || bo.StateName == "charge"))) targetInterval = 15;
            if (tickTimer.Interval != targetInterval) tickTimer.Interval = targetInterval;
        }

        int ComputeWindowSize()
        {
            if (scurryActive && edgeDock != null)
                return CapyRenderer.ClampPixelSize(edgeDock.GetFollowSize(scurryTargetBotId, currentDpi));
            return ResolveMainPetSize(settings, currentDpi, edgeDock, hiveEngine.ActiveBotId);
        }

        internal static int ResolveMainPetSize(UserSettings prefs, float dpi, EdgeDockWindow dock, string botId)
        {
            if (prefs.FollowMode == (int)PetFollowMode.StayPut)
            {
                if (prefs.PlacedSize100 > 0)
                    return PetSizing.Adjust(prefs.PlacedSize100 * (double)dpi / 100, prefs.PetSizeAdjust);
                return PetSizing.Adjust(MathUtil.Clamp(Math.Round(prefs.GetBasePixelSize() * dpi), 112, 300), prefs.PetSizeAdjust);
            }

            int size = dock == null || dock.IsDisposed
                ? EdgeDockWindow.PetDrawSize(dpi, float.MaxValue, prefs.PetSizeAdjust)
                : dock.GetFollowSize(string.IsNullOrEmpty(botId) ? "__local_main__" : botId, dpi);
            return CapyRenderer.ClampPixelSize(size);
        }

        void EnsureSurfaceSize(int size)
        {
            if (surfaceSize == size && surface.IsReady) return;
            if (surface.EnsureSize(size, size))
            {
                renderer.Resize(size);
                surfaceSize = size;
                hasLastRender = false;
                renderer.InvalidateFullSurface();
            }
        }

        void ApplyFormStealth(Form f)
        {
            if (f != null && !f.IsDisposed && f.IsHandleCreated &&
                !Win32Ui.ApplyStealthAffinity(f.Handle, settings.StealthCapture) && settings.StealthCapture)
            {
                stealthActive = false;
                if (studio != null && !studio.IsDisposed) studio.UpdateStealthStatus(false);
            }
        }

        void SaveCapturePreference()
        {
            settings.Save();
            ApplyStealthAffinity();
            RefreshTrayMenu();
        }

        void ApplyStealthAffinity()
        {
            if (!IsHandleCreated) return;
            TactileModalForm.ProtectCaptures = settings.StealthCapture;
            PicturePin.Protect(settings.StealthCapture);
            if (clipWindow != null) ApplyFormStealth(clipWindow.Strip);
            ApplyFormStealth(dictation);
            bool ok = Win32Ui.ApplyStealthAffinity(Handle, settings.StealthCapture);
            stealthActive = !settings.StealthCapture || ok;
            laserTrail.SetStealth(settings.StealthCapture);
            if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.SetStealth(settings.StealthCapture);
            if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.SetStealth(settings.StealthCapture);
            ApplyFormStealth(petSizePopup);
            ApplyFormStealth(petSpeech);
            foreach (FramedToolWindow f in new FramedToolWindow[] { studio, aiWindow, clipWindow, approvalWindow,
                collabWindow, acceptanceWindow, eggAdoptWindow, peerContactCard, delegationTraceCard, browserGateCard })
                if (f != null) f.RefreshCaptureProtection();
            if (studio != null && !studio.IsDisposed) studio.UpdateStealthStatus(stealthActive);
        }

        void ApplyAutoStart()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (settings.AutoStart) key.SetValue("CapyCursor", "\"" + Application.ExecutablePath + "\"");
                    else if (key.GetValue("CapyCursor") != null) key.DeleteValue("CapyCursor", false);
                }
            }
            catch { }
        }

        void ApplyCursorToy()
        {
            if (settings.Paused || bossHidden || mainCovered || IsStudioVisible || settings.CursorToy == CursorToys.Default)
            { CursorToys.Restore(); laserTrail.HideTrail(); return; }
            if (!CursorToys.Apply(settings.CursorToy, settings.CustomCursorPath, false))
            { settings.CursorToy = CursorToys.Default; CursorToys.Restore(); laserTrail.HideTrail(); }
        }

        void OnStudioRequestPlayDemoAction(string actionKey)
        {
            if (shuttingDown || string.IsNullOrEmpty(actionKey)) return;
            pendingWelcomeDemo = actionKey;
            if (!IsStudioVisible && ShouldShowMainPet()) WakeMainLoop();
        }

        void TriggerDemoActionOnDesktopPet(string actionKey)
        {
            if (shuttingDown || string.IsNullOrEmpty(actionKey)) return;
            if (bossHidden) ToggleBossHide();
            if (settings.Paused) TogglePause();
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly)
                SetFollowMode(PetFollowMode.FollowMouse, false);
            pendingWelcomeDemo = actionKey;
            WakeMainLoop();
        }

        void PruneDeletedMenuPetThumbs()
        {
            if (menuPetThumbs.Count == 0) return;
            HashSet<string> validIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < petLibrary.All.Count; i++)
            {
                PetSpec spec = petLibrary.All[i];
                if (spec != null && !string.IsNullOrEmpty(spec.Id)) validIds.Add(spec.Id);
            }
            List<string> stale = null;
            foreach (string id in menuPetThumbs.Keys)
            {
                if (!validIds.Contains(id))
                {
                    if (stale == null) stale = new List<string>();
                    stale.Add(id);
                }
            }
            if (stale != null)
            {
                for (int i = 0; i < stale.Count; i++)
                {
                    Bitmap bmp;
                    if (menuPetThumbs.TryGetValue(stale[i], out bmp))
                    {
                        menuPetThumbs.Remove(stale[i]);
                        if (bmp != null) bmp.Dispose();
                    }
                }
            }
        }

        void EnsureMenuPetThumbs()
        {
            PruneDeletedMenuPetThumbs();
            List<PetSpec> missing = null;
            for (int i = 0; i < petLibrary.All.Count; i++)
            {
                PetSpec spec = petLibrary.All[i];
                if (spec != null && !menuPetThumbs.ContainsKey(spec.Id))
                {
                    if (missing == null) missing = new List<PetSpec>();
                    missing.Add(spec);
                }
            }
            if (missing == null || missing.Count == 0) return;

            using (CapyRenderer mini = new CapyRenderer(128))
            {
                CapyPose pose = CapyMoves.Idle(0.2);
                pose.Yaw = 0.44;
                pose.LookYaw = -0.16;
                pose.EyeOpen = 0.92;
                pose.Blush = 0.85;
                for (int i = 0; i < missing.Count; i++)
                {
                    PetSpec spec = missing[i];
                    Bitmap rendered = mini.Render(pose, spec);
                    Bitmap cropped = new Bitmap(64, 64, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(cropped))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(rendered, new Rectangle(0, 0, 64, 64), new Rectangle(16, 20, 96, 96), GraphicsUnit.Pixel);
                    }
                    menuPetThumbs[spec.Id] = cropped;
                }
            }
        }

        Bitmap GetMenuPetThumb(PetSpec spec)
        {
            if (spec == null) spec = PetSpec.BuiltIn[0];
            Bitmap cached;
            if (menuPetThumbs.TryGetValue(spec.Id, out cached)) return cached;
            EnsureMenuPetThumbs();
            return menuPetThumbs.TryGetValue(spec.Id, out cached) ? cached : null;
        }

        List<TactileMenuItem> BuildActionsSubmenuItems(int lang)
        {
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Random action" : "随机卖萌",
                delegate
                {
                    PetActionItem picked = PetActionCatalog.PickRandom(demoRng, lastRandomDemoKey);
                    if (picked != null)
                    {
                        lastRandomDemoKey = picked.Key;
                        TriggerDemoActionOnDesktopPet(picked.Key);
                    }
                },
                rightHint: lang == 1 ? "Rub to nuzzle" : "来回蹭它可撒娇",
                bold: true));

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Header(lang == 1 ? "New actions" : "全新动作"));
            for (int i = 0; i < PetActionCatalog.All.Length; i++)
            {
                PetActionItem act = PetActionCatalog.All[i];
                if (!act.IsNew) continue;
                string capturedKey = act.Key;
                items.Add(TactileMenuItem.Action(
                    act.GetName(lang),
                    delegate { TriggerDemoActionOnDesktopPet(capturedKey); }));
            }

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Header(lang == 1 ? "Classic actions" : "经典动作"));
            for (int i = 0; i < PetActionCatalog.All.Length; i++)
            {
                PetActionItem act = PetActionCatalog.All[i];
                if (act.IsNew) continue;
                string capturedKey = act.Key;
                items.Add(TactileMenuItem.Action(
                    act.GetName(lang),
                    delegate { TriggerDemoActionOnDesktopPet(capturedKey); }));
            }
            return items;
        }

        void ApplyPetSize(int adjust)
        {
            adjust = PetSizing.Clamp(adjust);
            if (shuttingDown || settings.PetSizeAdjust == adjust) return;
            settings.PetSizeAdjust = adjust;
            settings.Save();
            if (settings.LastSaveFailed) ShowFloatingStatus(I18n.T("大小已调整，但未能保存。重启后可能恢复原设置。", "Size changed for this session. Could not save."));
            if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.SetPetSizeAdjust(adjust);
            if (ShouldShowMainPet())
            {
                EnsureSurfaceSize(ComputeWindowSize());
                WakeMainLoop();
            }
            if (studio != null && !studio.IsDisposed) studio.SyncPetSize();
        }

        void ApplyBubbleSize(int adjust)
        {
            adjust = PetSizing.Clamp(adjust);
            if (shuttingDown || settings.BubbleSizeAdjust == adjust) return;
            settings.BubbleSizeAdjust = adjust;
            settings.Save();
            if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.SetSizeAdjustment(adjust);
            if (petSpeech != null && petSpeech.Visible) WakeMainLoop();
            if (studio != null && !studio.IsDisposed) studio.SyncPetSize();
            if (settings.LastSaveFailed) ShowFloatingStatus(I18n.T("气泡大小已调整，但未能保存。重启后可能恢复原设置。", "Bubble size changed for this session. Could not save."));
        }

        void ShowPetSizePicker() { ShowPetSizeFor(null); }

        void ShowPetSizeFor(PetSpec selected)
        {
            if (shuttingDown || bossHidden) return;
            if (petSizePopup != null && !petSizePopup.IsDisposed) { petSizePopup.Activate(); return; }
            PetSizePopup popup = new PetSizePopup(Cursor.Position, settings, selected ?? GetActivePet(), ApplyPetSize, ApplyBubbleSize);
            petSizePopup = popup;
            popup.HandleCreated += delegate { ApplyFormStealth(popup); };
            popup.FormClosed += delegate { if (petSizePopup == popup) petSizePopup = null; };
            popup.Show();
        }

        List<TactileMenuItem> BuildPoseSubmenuItems(int lang)
        {
            string edgeSideZh = settings.DockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Follow mouse" : "跟着鼠标",
                delegate { SetFollowMode(PetFollowMode.FollowMouse, true); },
                isChecked: settings.FollowMode == (int)PetFollowMode.FollowMouse));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Stay put" : "原地趴窝",
                delegate { SetFollowMode(PetFollowMode.StayPut, true); },
                isChecked: settings.FollowMode == (int)PetFollowMode.StayPut));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Dock at edge" : ("缩回" + edgeSideZh),
                delegate { SetFollowMode(PetFollowMode.EdgeOnly, true); },
                isChecked: settings.FollowMode == (int)PetFollowMode.EdgeOnly));
            return items;
        }

        void ClosePetContextMenuIfOpen()
        {
            TactilePopupMenu.CloseActive();
        }

        void ShowMainPetContextMenu(Point screenPt)
        {
            if (shuttingDown || bossHidden || settings.Paused) return;
            ClosePetContextMenuIfOpen();

            int lang = settings.Language;
            WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
            float dpi = DetectDpi(screenPt);

            string hkStudio = settings.Hotkeys.Hint(HotkeySet.IdStudio);
            string hkAi = settings.Hotkeys.Hint(HotkeySet.IdAskAi);
            string hkVoice = settings.Hotkeys.Hint(HotkeySet.IdVoice);

            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Action(
                Strings.TrayOpen(lang),
                delegate { OpenStudioForLeader(hiveEngine.ActiveBotId); },
                rightHint: hkStudio,
                bold: true));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Open Team" : "好友互联",
                delegate { OpenStudioToA2ATab(null); }));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Quick Ask" : "快捷提问",
                delegate { ToggleAiPopup(); },
                rightHint: hkAi));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Dictate" : "语音输入",
                delegate { TriggerVoiceHotkey(); },
                rightHint: hkVoice));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Open instructions" : "打开工作守则",
                delegate { OpenLeaderHandbook(hiveEngine.ActiveBotId); }));

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Pet actions" : "动作表演", BuildActionsSubmenuItems(lang)));
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Pet position" : "陪伴姿势", BuildPoseSubmenuItems(lang)));
            items.Add(TactileMenuItem.Action(PetSizing.MenuTitle, ShowPetSizePicker, isEnabled: !bossHidden));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Run to the edge" : "回边缘探头 (回窝)",
                delegate { StartScurryMainPetToEdge(); }));

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(
                Strings.Pause(lang),
                delegate { TogglePause(); }));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Quit" : "退出",
                delegate { ExitApplication(); },
                isDanger: true));

            TactilePopupMenu.ShowAt(this, screenPt, items, pal, dpi, (int)Math.Round(218f * dpi));
        }

        // ==================== TRAY & SETTINGS PROPAGATION ====================

        void SetupTray()
        {
            tray.Icon = appIcon;
            tray.Visible = true;
            tray.MouseClick += delegate(object s, MouseEventArgs me) { if (me.Button == MouseButtons.Left) ToggleStudio(); };
            tray.MouseUp += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Right)
                    ShowTrayContextMenu(Cursor.Position);
            };
            tray.DoubleClick += delegate { ExitApplication(); };
            RefreshTrayMenu();
        }

        void RefreshTrayMenu()
        {
            int lang = settings.Language;
            PetSpec active = GetActivePet();
            LeaderBotView activeLeader = hiveEngine.GetActiveLeader();
            List<AssistantApprovalView> pendingApps = hiveEngine.GetPendingApprovals();
            List<CollaborationCardView> pendingCollabs = hiveEngine.GetPendingCollaborations();
            string leaderName = activeLeader != null ? activeLeader.Name : active.GetName(lang);
            int totalWaits = pendingApps.Count + pendingCollabs.Count + activePeerAlerts.Count + pendingAcceptances.Count + pendingBrowser.Count;
            string tip = Strings.AppTitle(lang) + " · " + leaderName + (totalWaits > 0 ? (I18n.T("（", " (") + totalWaits + I18n.T("件待确认）", " pending)")) : "");
            tray.Text = tip.Length > 62 ? tip.Substring(0, 62) : tip;
        }

        void ShowTrayContextMenu(Point screenPt)
        {
            if (shuttingDown) return;

            int lang = settings.Language;
            WarmPalette pal = WarmPalette.CreateForMode(settings.ThemeMode);
            float dpi = DetectDpi(screenPt);

            string hkStudio = settings.Hotkeys.Hint(HotkeySet.IdStudio);
            string hkClip = settings.Hotkeys.Hint(HotkeySet.IdClipboard);
            string hkTrans = settings.Hotkeys.Hint(HotkeySet.IdTranslate);
            string hkAsk = settings.Hotkeys.Hint(HotkeySet.IdAskAi);
            string hkSnip = settings.Hotkeys.Hint(HotkeySet.IdSnipScreen);
            string hkBoss = settings.Hotkeys.Hint(HotkeySet.IdBossHide);
            string hkVoice = settings.Hotkeys.Hint(HotkeySet.IdVoice);

            List<AssistantApprovalView> pendingApps = hiveEngine.GetPendingApprovals();
            List<CollaborationCardView> pendingCollabs = hiveEngine.GetPendingCollaborations();
            int totalWaits = pendingApps.Count + pendingCollabs.Count + activePeerAlerts.Count + pendingAcceptances.Count + pendingBrowser.Count;

            List<TactileMenuItem> items = new List<TactileMenuItem>();
            if (activePeerAlerts.Count > 0)
            {
                items.Add(TactileMenuItem.Action(
                    I18n.T("好友宠协作提醒（", "Team alerts (") + activePeerAlerts.Count + I18n.T(" 条）", ")"),
                    delegate
                    {
                        PeerContactAlertDto al = FindActivePeerAlertForBot(hiveEngine.ActiveBotId);
                        if (al != null && !bossHidden) EnsurePeerContactCard().ShowCard(BuildPeerContactCardPayload(al));
                        else OpenStudioToA2ATab("team");
                    },
                    bold: true));
            }
            if (pendingApps.Count > 0)
            {
                items.Add(TactileMenuItem.Action(
                    I18n.T("待你确认操作（", "Approvals (") + pendingApps.Count + I18n.T(" 件）", ")"),
                    delegate
                    {
                        List<AssistantApprovalView> p = hiveEngine.GetPendingApprovals();
                        if (p.Count > 0) EnsureApprovalWindow().ShowApproval(p[0]);
                    },
                    bold: true));
            }
            if (pendingCollabs.Count > 0)
            {
                items.Add(TactileMenuItem.Action(
                    I18n.T("待你点头协作（", "Team requests (") + pendingCollabs.Count + I18n.T(" 件）", ")"),
                    delegate
                    {
                        List<CollaborationCardView> c = hiveEngine.GetPendingCollaborations();
                        if (c.Count > 0) EnsureCollabWindow().ShowCard(c[0]);
                    },
                    bold: true));
            }
            if (pendingAcceptances.Count > 0)
                items.Add(TactileMenuItem.Action(I18n.T("待验收的任务（", "Results to review (") + pendingAcceptances.Count + I18n.T(" 件）", ")"), delegate
                {
                    if (bossHidden) ToggleBossHide();
                    ShowPendingAcceptance();
                }, bold: true));
            if (pendingBrowser.Count > 0)
                items.Add(TactileMenuItem.Action(I18n.T("网站与登录确认（", "Web access (") + pendingBrowser.Count + I18n.T(" 件）", ")"), delegate
                {
                    if (bossHidden) ToggleBossHide();
                    ShowPendingBrowser();
                }, bold: true));
            if (totalWaits > 0) items.Add(TactileMenuItem.Separator());

            items.Add(TactileMenuItem.Action(
                Strings.TrayOpen(lang),
                delegate { OpenStudioForLeader(hiveEngine.ActiveBotId); },
                rightHint: hkStudio,
                bold: true));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Open Team" : "好友互联",
                delegate { OpenStudioToA2ATab(null); }));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Quick Ask" : "快捷提问",
                delegate { ToggleAiPopup(); },
                rightHint: hkAsk));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Open instructions" : "打开工作守则",
                delegate { OpenLeaderHandbook(hiveEngine.ActiveBotId); }));

            items.Add(TactileMenuItem.Separator());

            // Cascading 换萌宠 submenu with crisp circular 3D pet portraits
            EnsureMenuPetThumbs();
            List<TactileMenuItem> petSubItems = new List<TactileMenuItem>();
            petSubItems.Add(TactileMenuItem.Header(lang == 1 ? "Choose a look" : "切换萌宠外形"));
            for (int i = 0; i < petLibrary.All.Count; i++)
            {
                PetSpec pet = petLibrary.All[i];
                string capturedPetId = pet.Id;
                petSubItems.Add(TactileMenuItem.Action(
                    pet.GetName(lang),
                    delegate
                    {
                        settings.ActivePetId = capturedPetId;
                        if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId)) settings.BindPetToLeader(hiveEngine.ActiveBotId, capturedPetId);
                        settings.Save();
                        WakeMainLoop();
                        RefreshTrayMenu();
                        if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
                    },
                    isChecked: string.Equals(settings.ActivePetId, pet.Id, StringComparison.Ordinal),
                    icon: GetMenuPetThumb(pet),
                    rightHint: pet.IsBuiltIn ? null : (lang == 1 ? "Custom" : "自制")));
            }
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Change look" : "换萌宠", petSubItems));
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Pet actions" : "动作表演", BuildActionsSubmenuItems(lang)));
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Pet position" : "陪伴姿势", BuildPoseSubmenuItems(lang)));
            items.Add(TactileMenuItem.Action(PetSizing.MenuTitle, ShowPetSizePicker, isEnabled: !bossHidden));
            items.Add(TactileMenuItem.Action(
                lang == 1 ? "Clipboard history" : "剪贴板历史",
                delegate { ToggleClipboardPopup(); },
                rightHint: hkClip));

            // Compact cascading 更多工具 submenu preserving every power-user tray shortcut
            List<TactileMenuItem> moreTools = new List<TactileMenuItem>();
            moreTools.Add(TactileMenuItem.Header(lang == 1 ? "Quick tools" : "快捷工具"));
            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Dictate" : "语音输入", delegate { TriggerVoiceHotkey(); }, rightHint: hkVoice));
            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Take a screenshot" : "框选截屏问助手", delegate { TriggerScreenSnipToAi(null); }, rightHint: hkSnip));
            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Ask about selection" : "划词问助手", delegate { TriggerSelectionHelper(false); }, rightHint: settings.Hotkeys.Hint(HotkeySet.IdSelectHelper)));
            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Translate selection" : "划词秒翻译", delegate { TriggerSelectionHelper(true); }, rightHint: hkTrans));
            moreTools.Add(TactileMenuItem.Action(Strings.TrayVisibility(lang, bossHidden), delegate { ToggleBossHide(); }, rightHint: hkBoss));
            moreTools.Add(TactileMenuItem.Separator());

            string edgeSideZh = settings.DockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");
            if (settings.FollowMode != (int)PetFollowMode.EdgeOnly)
                moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Run to the edge" : "回边缘探头 (回窝)", delegate { StartScurryMainPetToEdge(); }));
            else
                moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Call pet back" : "叫回桌面陪伴", delegate { SetFollowMode(PetFollowMode.FollowMouse, true); }));

            moreTools.Add(TactileMenuItem.Action(
                edgeDockTrayHidden
                    ? (lang == 1 ? "Show pets at edge" : ("展开" + edgeSideZh + "探头窝"))
                    : (lang == 1 ? "Hide pets at edge" : ("收起" + edgeSideZh + "探头窝")),
                delegate
                {
                    edgeDockTrayHidden = !edgeDockTrayHidden;
                    SyncEdgeDockVisibility();
                    if (!edgeDockTrayHidden) { EnsureEdgeDock().SetCollapsed(false); RefreshEdgeDock(null); }
                    RefreshTrayMenu();
                }));

            List<LeaderBotView> leaders = hiveEngine.GetLeaders();
            if (leaders.Count > 0)
            {
                List<TactileMenuItem> leaderSub = new List<TactileMenuItem>();
                for (int i = 0; i < leaders.Count; i++)
                {
                    LeaderBotView lb = leaders[i];
                    PetSpec boundPet = petLibrary.FindById(settings.GetPetForLeader(lb.Id, i));
                    string capturedId = lb.Id;
                    leaderSub.Add(TactileMenuItem.Action(
                        lb.Name,
                        delegate { SwitchToLeader(capturedId); },
                        isChecked: (lb.Id == hiveEngine.ActiveBotId),
                        icon: GetMenuPetThumb(boundPet),
                        rightHint: boundPet.GetName(lang)));
                }
                leaderSub.Add(TactileMenuItem.Separator());
                leaderSub.Add(TactileMenuItem.Action(I18n.T("+ 添加助手…", "+ Add assistant…"), delegate { PromptCreateNewLeader(); }));
                moreTools.Add(TactileMenuItem.Submenu(lang == 1 ? "Switch assistant" : "切换助手", leaderSub));
            }
            else
            {
                moreTools.Add(TactileMenuItem.Action(I18n.T("+ 添加助手…", "+ Add assistant…"), delegate { PromptCreateNewLeader(); }));
            }

            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Pack as Pet Egg..." : "打包成萌宠蛋...", delegate { ExportLeaderToPetEggDialog(hiveEngine.ActiveBotId); }));
            moreTools.Add(TactileMenuItem.Action(lang == 1 ? "Adopt Pet Egg..." : "领养萌宠蛋...", delegate { PromptImportPetEggDialog(); }));
            moreTools.Add(TactileMenuItem.Separator());
            moreTools.Add(TactileMenuItem.Action(
                lang == 1 ? "Hide from screen capture" : "截图 / 录屏自动隐身",
                delegate
                {
                    settings.StealthCapture = !settings.StealthCapture;
                    SaveCapturePreference();
                },
                // 这是开关状态。矮屏打开时仍应从顶部的常用工具开始。
                isChecked: settings.StealthCapture, revealChecked: false));

            items.Add(TactileMenuItem.Submenu(lang == 1 ? "More tools" : "更多工具", moreTools));
            items.Add(TactileMenuItem.Submenu(lang == 1 ? "Language" : "语言 / Language", I18n.Languages(lang, ChangeLanguage)));

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(
                Strings.TrayPause(lang, settings.Paused),
                delegate { TogglePause(); }));
            items.Add(TactileMenuItem.Action(
                Strings.TrayQuit(lang),
                delegate { ExitApplication(); },
                isDanger: true));

            TactilePopupMenu.ShowAt(this, screenPt, items, pal, dpi, (int)Math.Round(226f * dpi));
        }

        void ToggleStudio()
        {
            if (shuttingDown) return;
            if (bossHidden) bossHidden = false;
            if (IsStudioVisible) studio.Hide();
            else
            {
                trimTimer.Stop();
                StudioWindow sw = EnsureStudio();
                sw.SelectTab(0);
                sw.SyncFromSettings();
                sw.ShowNearCursor();
            }
        }

        void OnStudioVisibilityChanged(object sender, EventArgs e)
        {
            if (shuttingDown) return;
            ScheduleIdleTrim(15000);
            summonedOverStudio = false;
            if (IsStudioVisible)
            {
                SyncPetInput();
                if (!scurryActive) { tickTimer.Stop(); Hide(); }
                CursorToys.Restore(); laserTrail.HideTrail();
            }
            else
            {
                SyncMainPetVisibility();
                if (!settings.Paused && !bossHidden) ApplyCursorToy();
            }
        }

        void ApplyPaletteToOpenWindows()
        {
            int mode = WarmPalette.NormalizeMode(settings.ThemeMode);
            if (studio != null && !studio.IsDisposed) studio.ApplyPaletteForMode(mode);
            if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.ApplyPaletteForMode(mode);
            if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.ApplyPaletteForMode(mode);
            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.ApplyPaletteForMode(mode);
            if (clipWindow != null && !clipWindow.IsDisposed) clipWindow.ApplyPaletteForMode(mode);
            if (approvalWindow != null && !approvalWindow.IsDisposed) approvalWindow.ApplyPaletteForMode(mode);
            if (collabWindow != null && !collabWindow.IsDisposed) collabWindow.ApplyPaletteForMode(mode);
            if (acceptanceWindow != null && !acceptanceWindow.IsDisposed) acceptanceWindow.ApplyPaletteForMode(mode);
            if (eggAdoptWindow != null && !eggAdoptWindow.IsDisposed) eggAdoptWindow.ApplyPaletteForMode(mode);
            if (peerContactCard != null && !peerContactCard.IsDisposed) peerContactCard.ApplyPaletteForMode(mode);
            if (delegationTraceCard != null && !delegationTraceCard.IsDisposed) delegationTraceCard.ApplyPaletteForMode(mode);
            if (browserGateCard != null && !browserGateCard.IsDisposed) browserGateCard.ApplyPaletteForMode(mode);
        }

        void OnStudioSettingsChanged()
        {
            int modeNow = (int)MathUtil.Clamp(settings.FollowMode, 0, 2);
            string edgeBounceId = null;
            if (modeNow != lastAppliedFollowMode)
            {
                if (scurryActive) CancelScurry();
                settings.PlacedSize100 = 0;
                if (modeNow == (int)PetFollowMode.FollowMouse)
                    BeginCursorRun(hiveEngine.ActiveBotId, lastAppliedFollowMode == (int)PetFollowMode.EdgeOnly, null);
                lastAppliedFollowMode = modeNow;
                if (modeNow == (int)PetFollowMode.EdgeOnly)
                {
                    edgeDockTrayHidden = false;
                    if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId) && !settings.EdgeDockedLeaders.Contains(hiveEngine.ActiveBotId))
                        settings.EdgeDockedLeaders.Insert(0, hiveEngine.ActiveBotId);
                    edgeBounceId = string.IsNullOrEmpty(hiveEngine.ActiveBotId) ? "__local_main__" : hiveEngine.ActiveBotId;
                    EnsureEdgeDock().SetCollapsed(false);
                }
                else if (!string.IsNullOrEmpty(hiveEngine.ActiveBotId))
                    settings.EdgeDockedLeaders.Remove(hiveEngine.ActiveBotId);
            }

            settings.ThemeMode = WarmPalette.NormalizeMode(settings.ThemeMode);
            settings.Save();
            PruneDeletedMenuPetThumbs();

            audio.SetVolume(settings.GetVolumePercent());
            ApplyVoiceConfig();
            hasLastRender = false;

            if (edgeDock != null && !edgeDock.IsDisposed)
            {
                edgeDock.SetPetSizeAdjust(settings.PetSizeAdjust);
                edgeDock.SetDockSide(settings.DockOnLeft);
                edgeDock.DockOnPrimaryScreen = settings.EdgeDockOnPrimary;
            }
            ApplyPaletteToOpenWindows();
            ApplyStealthAffinity();
            ApplyAutoStart();
            ApplyCursorToy();
            SyncMainPetVisibility();
            RefreshEdgeDock(edgeBounceId);
            RefreshTrayMenu();
            if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.RefreshSwarmHeader();
        }

        void OnRequestCustomCursor()
        {
            StudioWindow sw = EnsureStudio();
            bool wasTop = sw.TopMost;
            try
            {
                sw.TopMost = false;
                using (OpenFileDialog dlg = new OpenFileDialog { Title = Strings.CustomCursorDialog(settings.Language), Filter = "Cursor / Image (*.cur;*.ico;*.png)|*.cur;*.ico;*.png|All Files (*.*)|*.*", CheckFileExists = true })
                {
                    if (dlg.ShowDialog(sw) == DialogResult.OK)
                    {
                        settings.CustomCursorPath = dlg.FileName;
                        settings.CursorToy = CursorToys.Custom;
                        OnStudioSettingsChanged();
                        sw.SyncFromSettings();
                    }
                }
            }
            finally { if (!sw.IsDisposed) sw.TopMost = wasTop; }
        }

        void TogglePause()
        {
            settings.Paused = !settings.Paused;
            if (settings.Paused)
            {
                TactilePopupMenu.CloseActive();
                if (scurryActive) CancelScurry();
                SyncPetInput();
                tickTimer.Stop(); Hide();
                if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.HideQuietly();
                SyncEdgeDockVisibility(); audio.Stop(); CursorToys.Restore(); laserTrail.HideTrail();
                if (startupTrimDone) TrimWorkingSetQuietly();
            }
            else
            {
                SyncEdgeDockVisibility(); SyncMainPetVisibility();
                if (!IsStudioVisible && !bossHidden) ApplyCursorToy();
            }
            RefreshTrayMenu();
            if (studio != null && !studio.IsDisposed) studio.SyncFromSettings();
        }

        void PerformFullShutdownTeardown(bool closeSecondaryWindows)
        {
            shuttingDown = true;
            if (!teardownDone)
            {
                teardownDone = true;
                StopPresence(); presenceTimer.Dispose();
                ClosePetContextMenuIfOpen();
                StopSingleInstanceWakeListener();
                if (powerEventHooked)
                {
                    try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
                    powerEventHooked = false;
                }
                tickTimer.Stop(); trimTimer.Stop();
                if (firstRunOpenTimer != null) { firstRunOpenTimer.Stop(); firstRunOpenTimer.Dispose(); firstRunOpenTimer = null; }
                if (startupHotkeyNoticeTimer != null) { startupHotkeyNoticeTimer.Stop(); startupHotkeyNoticeTimer.Dispose(); startupHotkeyNoticeTimer = null; }
                if (resumeRoutineTimer != null) { resumeRoutineTimer.Stop(); resumeRoutineTimer.Dispose(); resumeRoutineTimer = null; }
                if (statusToastTimer != null) { statusToastTimer.Stop(); statusToastTimer.Dispose(); statusToastTimer = null; }
                ClearKeepAwakeUnconditionally();
                try { settings.Save(); } catch { }
                try { clipboard.Save(settings.ClearClipOnExit); } catch { }
                CursorToys.Restore(); laserTrail.HideTrail();
                audio.Stop();
                CloseDictation();
            try { voiceEngine.Dispose(); } catch { }
                try { hiveEngine.Dispose(); } catch { }
                try { PetEggCodec.CleanupTempPreviewDir(); } catch { }
                tray.Visible = false;
            }
            if (closeSecondaryWindows)
            {
                PicturePin.CloseAll();
                if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.CloseForQuit();
                if (voiceBubble != null && !voiceBubble.IsDisposed) voiceBubble.CloseForQuit();
                if (collabWindow != null && !collabWindow.IsDisposed) collabWindow.CloseForQuit();
                if (acceptanceWindow != null && !acceptanceWindow.IsDisposed) acceptanceWindow.CloseForQuit();
                if (eggAdoptWindow != null && !eggAdoptWindow.IsDisposed) eggAdoptWindow.CloseForQuit();
                if (peerContactCard != null && !peerContactCard.IsDisposed) peerContactCard.CloseForQuit();
                if (delegationTraceCard != null && !delegationTraceCard.IsDisposed) delegationTraceCard.CloseForQuit();
                if (browserGateCard != null && !browserGateCard.IsDisposed) browserGateCard.CloseForQuit();
                if (studio != null && !studio.IsDisposed) studio.CloseForQuit();
                if (clipWindow != null && !clipWindow.IsDisposed) clipWindow.CloseForQuit();
                if (aiWindow != null && !aiWindow.IsDisposed) aiWindow.CloseForQuit();
                if (approvalWindow != null && !approvalWindow.IsDisposed) approvalWindow.CloseForQuit();
            }
        }

        void ExitApplication()
        {
            if (shuttingDown) return;
            PerformFullShutdownTeardown(true);
            Close();
            Application.Exit();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.ApplicationExitCall)
            {
                e.Cancel = false;
                PerformFullShutdownTeardown(false);
            }
            if (IsHandleCreated)
            {
                if (registeredKeys != null) registeredKeys.Stop();
                if (clipHooked) { ClipboardManager.RemoveClipboardFormatListener(Handle); clipHooked = false; }
            }
            CursorToys.Restore();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                StopSingleInstanceWakeListener();
                if (powerEventHooked)
                {
                    try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
                    powerEventHooked = false;
                }
                ClosePetContextMenuIfOpen();
                foreach (Bitmap b in menuPetThumbs.Values) b.Dispose();
                menuPetThumbs.Clear();
                if (firstRunOpenTimer != null) { firstRunOpenTimer.Dispose(); firstRunOpenTimer = null; }
                if (startupHotkeyNoticeTimer != null) { startupHotkeyNoticeTimer.Dispose(); startupHotkeyNoticeTimer = null; }
                if (resumeRoutineTimer != null) { resumeRoutineTimer.Dispose(); resumeRoutineTimer = null; }
                if (statusToastTimer != null) { statusToastTimer.Dispose(); statusToastTimer = null; }
                ClearKeepAwakeUnconditionally();
                alertTimer.Dispose();
                tickTimer.Dispose(); trimTimer.Dispose(); reminders.Dispose(); tray.Dispose();
                foreach (Form f in new Form[] { edgeDock, voiceBubble, petSpeech, petSizePopup, collabWindow, acceptanceWindow, eggAdoptWindow, peerContactCard, delegationTraceCard, browserGateCard, studio, clipWindow, aiWindow, approvalWindow })
                    if (f != null) f.Dispose();
                laserTrail.Dispose(); renderer.Dispose(); audio.Dispose(); voiceEngine.Dispose(); hiveEngine.Dispose(); appIcon.Dispose();
                surface.Dispose();
                wakeStopEvent.Dispose();
            }
            base.Dispose(disposing);
        }

        // ==================== STATIC UTILITIES & ENTRY POINT ====================

        public static float DetectDpi(Point pt)
        {
            try
            {
                IntPtr mon = MonitorFromPoint(pt, 2);
                uint dx, dy;
                if (mon != IntPtr.Zero && GetDpiForMonitor(mon, 0, out dx, out dy) == 0 && dx >= 72)
                    return dx / 96.0f;
            }
            catch { }
            return 1.0f;
        }

        public static Icon CreateCapybaraIcon()
        {
            // 1. Prefer the crisp multi-res Win32 HD squircle icon embedded in the executable (assets\capy.ico)
            try
            {
                string exePath = Application.ExecutablePath;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    Icon extracted = Icon.ExtractAssociatedIcon(exePath);
                    if (extracted != null && extracted.Width > 0 && extracted.Height > 0)
                        return extracted;
                    if (extracted != null) extracted.Dispose();
                }
            }
            catch { }

            // 2. Fallback: synthesize crisp 64x64 Icon from embedded HD squircle PNG resource
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("CapyCursor.app_icon.png"))
                {
                    if (st != null)
                    {
                        using (Image src = Image.FromStream(st))
                        using (Bitmap bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.Clear(Color.Transparent);
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                                g.DrawImage(src, 0, 0, 64, 64);
                            }
                            IntPtr hIcon = bmp.GetHicon();
                            try { return (Icon)Icon.FromHandle(hIcon).Clone(); }
                            finally { DestroyIcon(hIcon); }
                        }
                    }
                }
            }
            catch { }

            // 3. Final safety fallback: legacy 32x32 vector capybara
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(234, 184, 132)))
                    { g.FillEllipse(br, 2, 9, 28, 21); g.FillEllipse(br, 4, 7, 7, 7); g.FillEllipse(br, 21, 7, 7, 7); }
                    using (SolidBrush sn = new SolidBrush(Color.FromArgb(248, 224, 192))) g.FillEllipse(sn, 10, 18, 12, 9);
                    using (SolidBrush blush = new SolidBrush(Color.FromArgb(255, 146, 142))) { g.FillEllipse(blush, 4, 19, 6, 4); g.FillEllipse(blush, 22, 19, 6, 4); }
                    using (SolidBrush eye = new SolidBrush(Color.FromArgb(58, 35, 24))) { g.FillEllipse(eye, 7, 15, 4, 4.5f); g.FillEllipse(eye, 21, 15, 4, 4.5f); }
                    using (SolidBrush sp = new SolidBrush(Color.White)) { g.FillEllipse(sp, 8, 15.5f, 1.6f, 1.6f); g.FillEllipse(sp, 22, 15.5f, 1.6f, 1.6f); }
                    using (SolidBrush nose = new SolidBrush(Color.FromArgb(90, 57, 39))) g.FillEllipse(nose, 14, 19, 4, 2.5f);
                    using (SolidBrush org = new SolidBrush(Color.FromArgb(250, 141, 40))) g.FillEllipse(org, 10, 1, 12, 9);
                    using (SolidBrush leaf = new SolidBrush(Color.FromArgb(84, 179, 76))) g.FillEllipse(leaf, 18, 0, 7, 4.5f);
                    using (Pen outline = new Pen(Color.FromArgb(90, 57, 39), 1.6f)) { g.DrawEllipse(outline, 2, 9, 28, 21); g.DrawEllipse(outline, 10, 1, 12, 9); }
                }
                IntPtr hIcon = bmp.GetHicon();
                try { return (Icon)Icon.FromHandle(hIcon).Clone(); }
                finally { DestroyIcon(hIcon); }
            }
        }

        static void EnablePerMonitorDpi()
        {
            try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
            catch { try { SetProcessDPIAware(); } catch { } }
        }

        [STAThread]
        static int Main(string[] args)
        {
            EnablePerMonitorDpi();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

#if INCLUDE_VERIFY
            if (args != null && args.Length > 0)
            {
                using (VerificationSession verify = new VerificationSession())
                {
                    if (args[0] == "--test") return SelfVerify.RunAutomatedTests();
                    if (args[0] == "--render-preview") return SelfVerify.RenderPreviewSheets(args.Length > 1 ? args[1] : "preview");
                }
            }
#endif

            bool createdNew;
            using (Mutex single = new Mutex(true, SingleInstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle existingWake = EventWaitHandle.OpenExisting(SingleInstanceWakeEventName))
                        {
                            existingWake.Set();
                        }
                    }
                    catch { }
                    return 0;
                }

                bool wakeCreated;
                using (EventWaitHandle wakeEvt = new EventWaitHandle(false, EventResetMode.AutoReset, SingleInstanceWakeEventName, out wakeCreated))
                {
                    Application.Run(new DesktopPet(wakeEvt));
                }
            }
            return 0;
        }
    }
}
