using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class StudioWindow
    {
        static readonly int[] HotkeyOrder = {
            HotkeySet.IdAskAi, HotkeySet.IdSelectHelper, HotkeySet.IdStudio, HotkeySet.IdSnipScreen,
            HotkeySet.IdVoice, HotkeySet.IdClipboard, HotkeySet.IdTranslate, HotkeySet.IdBossHide
        };

        internal Func<HotkeyBinding[], int, string> ApplyHotkeys;
        HotkeyBinding[] previousHotkeys;
        int previousHotkeyId = -1;
        Rectangle rHotkeyUndoBtn, rAltMiddle, rHideFullscreen;
        internal Action MouseOptionsChanged;
        string hotkeyNotice = "";
        bool hotkeyError;

        void EndRecording(string notice = "", bool error = false)
        {
            recordingHotkey = -1;
            hotkeyNotice = notice;
            hotkeyError = error;
            prefsCanvas.Invalidate(rPrefsCardHotkeys);
        }

        void SaveHotkeys(HotkeyBinding[] next, int changed, bool undo)
        {
            HotkeyBinding[] before = (HotkeyBinding[])settings.Hotkeys.Bindings.Clone();
            string error = HotkeySet.Conflict(next, changed);
            if (error.Length == 0)
            {
                if (ApplyHotkeys != null) error = ApplyHotkeys(next, changed);
                else
                {
                    next.CopyTo(settings.Hotkeys.Bindings, 0);
                    NotifyChanged();
                }
            }
            if (!string.IsNullOrEmpty(error)) { EndRecording(error, true); return; }
            bool different = false;
            for (int i = 0; i < before.Length; i++) different |= !before[i].Matches(next[i]);
            if (different)
            {
                previousHotkeys = undo ? null : before;
                previousHotkeyId = changed;
            }
            EndRecording(undo ? I18n.T("已撤销上次改动", "Last change undone.") : changed < 0 ? I18n.T("已恢复默认快捷键", "Default shortcuts restored.") :
                HotkeySet.ActionName(changed, 0) + (next[changed].IsValid ? I18n.T(" 已设为 ", " set to ") + next[changed].ToDisplayString() : I18n.T(" 的快捷键已停用", " shortcut disabled")));
        }

        bool HandleHotkeyClick(Point pt)
        {
            bool middle = rAltMiddle.Contains(pt);
            if (middle || rHideFullscreen.Contains(pt))
            {
                bool prevMiddle = settings.AltMiddle, prevHide = settings.HideFullscreen;
                if (middle) settings.AltMiddle = !prevMiddle;
                else settings.HideFullscreen = !prevHide;
                settings.Save();
                if (settings.LastSaveFailed)
                {
                    settings.AltMiddle = prevMiddle;
                    settings.HideFullscreen = prevHide;
                    EndRecording(I18n.T("未能保存，已保留原设置", "Could not save. Previous settings kept."), true);
                }
                else
                {
                    if (MouseOptionsChanged != null) MouseOptionsChanged();
                    EndRecording();
                }
                return true;
            }
            for (int i = 0; i < HotkeySet.Count; i++)
            {
                if (!rHotkeyRows[i].Contains(pt)) continue;
                bool cancel = recordingHotkey == i;
                EndRecording();
                if (!cancel)
                {
                    Focus();
                    recordingHotkey = i;
                    prefsCanvas.Invalidate(rHotkeyRows[i]);
                }
                return true;
            }
            if (recordingHotkey >= 0) EndRecording();
            if (rHotkeyResetBtn.Contains(pt))
            {
                SaveHotkeys(new HotkeySet().Bindings, -1, false);
                return true;
            }
            if (previousHotkeys != null && rHotkeyUndoBtn.Contains(pt))
            {
                SaveHotkeys(previousHotkeys, previousHotkeyId, true);
                return true;
            }
            return false;
        }

        // 已登记的按键由主窗口收到，不会经过普通的输入框按键事件。
        internal bool CaptureRegisteredHotkey(int id)
        {
            if (recordingHotkey < 0 || activeTab != 3 || !Visible) return false;
            RecordBinding(settings.Hotkeys.Bindings[id]);
            return true;
        }

        void RecordBinding(HotkeyBinding value)
        {
            if (recordingHotkey < 0) return;
            HotkeyBinding[] next = (HotkeyBinding[])settings.Hotkeys.Bindings.Clone();
            next[recordingHotkey] = value;
            SaveHotkeys(next, recordingHotkey, false);
        }

        void RecordKey(Keys data)
        {
            Keys key = data & Keys.KeyCode;
            if (key == Keys.Escape) { EndRecording(); return; }
            if (data == Keys.Back || data == Keys.Delete) { RecordBinding(new HotkeyBinding()); return; }
            if (key == Keys.Menu || key == Keys.ControlKey || key == Keys.ShiftKey ||
                key == Keys.LWin || key == Keys.RWin) return;
            if (WindowKeys.IsLocal(data))
            {
                EndRecording(I18n.T("这组按键用于窗口内操作，原快捷键已保留", "This shortcut is used in the app. Previous shortcut kept."), true);
                return;
            }
            HotkeyBinding value;
            if (!HotkeyBinding.TryFromKeyEvent(new KeyEventArgs(data), out value))
            {
                hotkeyError = true;
                hotkeyNotice = I18n.T("请按 Alt 或 Ctrl 加字母，避开编辑和系统按键。Esc 取消", "Use Alt or Ctrl + a letter. Avoid editing or system keys. Esc cancels.");
                prefsCanvas.Invalidate(rPrefsCardHotkeys);
                return;
            }
            RecordBinding(value);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            if (recordingHotkey >= 0) EndRecording();
            base.OnDeactivate(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (recordingHotkey >= 0)
            {
                if (!WindowKeys.Repeat(msg)) RecordKey(keyData);
                return true;
            }
            if ((keyData & Keys.Modifiers) == Keys.Alt && WindowKeys.IsLocal(keyData))
            {
                if (WindowKeys.Repeat(msg) || WindowKeys.PreviewActive(this)) return true;
                if (HandleStudioShortcut(keyData)) return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        bool HandleStudioShortcut(Keys data)
        {
            if (chatInput.Composing) return false;
            int slot = WindowKeys.Number(data, NavVisualOrder.Length);
            if (slot >= 0)
            {
                ChooseBookmark(slot);
                if (activeTab == 0) chatInput.Focus();
                if (activeTab == 1) tbMarketSearch.FocusEnd();
                return true;
            }
            if (activeTab != 0) return false;
            if (data == (Keys.Control | Keys.N)) StartNewConversationForSelectedLeader();
            else if (data == (Keys.Control | Keys.H)) ShowChatHistory();
            else if (data == (Keys.Alt | Keys.O)) PickAttachmentsDialog();
            else return false;
            return true;
        }
    }
}
