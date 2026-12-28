using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static void CheckHotkeyChanges()
        {
            HotkeySet keys = new HotkeySet();
            string letters = "EVQWTSHR";
            for (int i = 0; i < HotkeySet.Count; i++)
                if (keys.Bindings[i].Modifiers != HotkeyBinding.MOD_ALT || (int)keys.Bindings[i].Key != letters[i])
                    throw new Exception("默认快捷键和功能编号不一致");
            HotkeyBinding test;
            foreach (Keys bad in new[] { Keys.M, Keys.Shift | Keys.A, Keys.Control | Keys.C,
                Keys.Control | Keys.V, Keys.Alt | Keys.Tab, Keys.Alt | Keys.F4 })
                if (HotkeyBinding.TryFromKeyEvent(new KeyEventArgs(bad), out test))
                    throw new Exception("不能把输入或编辑按键绑定为全局快捷键");
            if (HotkeyBinding.Parse("1,80", keys.Bindings[0]).Key != Keys.P ||
                HotkeyBinding.Parse("0,0", keys.Bindings[0]).IsValid ||
                WindowKeys.Number(Keys.Control | Keys.Alt | Keys.D3, 4) >= 0)
                throw new Exception("原有组合、停用或混合修饰键判断错误");

            // 使用内存中的登记表，不占用用户电脑上的键位。
            Dictionary<int, Keys> inUse = new Dictionary<int, Keys>();
            Keys blocked = Keys.D;
            HotkeyRegistration active = new HotkeyRegistration(delegate(int id, HotkeyBinding combo)
            {
                if (blocked == combo.Key || inUse.ContainsValue(combo.Key)) return false;
                inUse.Add(id, combo.Key);
                return true;
            }, id => inUse.Remove(id));
            active.Start(keys);
            int voice = HotkeySet.IdVoice, ask = HotkeySet.IdAskAi;
            int writes = 0;
            Func<bool> save = delegate { writes++; return true; };
            HotkeyBinding[] next = (HotkeyBinding[])keys.Bindings.Clone();
            next[voice] = next[ask];
            if (active.Apply(keys, next, voice, save).Length == 0 || writes != 0)
                throw new Exception("重复快捷键不应保存");
            next[voice] = new HotkeyBinding(HotkeyBinding.MOD_ALT, Keys.D);
            if (active.Apply(keys, next, voice, save).Length == 0 || writes != 0 || !inUse.ContainsValue(Keys.R))
                throw new Exception("新组合被占用时应保留旧键");
            blocked = Keys.None;
            if (active.Apply(keys, next, voice, () => false).Length == 0 || keys.Bindings[voice].Key != Keys.R ||
                inUse.ContainsValue(Keys.D) || !inUse.ContainsValue(Keys.R))
                throw new Exception("写入失败后没有还原快捷键");
            if (active.Apply(keys, next, voice, save).Length != 0 || writes != 1 || inUse.Count != HotkeySet.Count ||
                inUse.ContainsValue(Keys.R) || !inUse.ContainsValue(Keys.D))
                throw new Exception("改键后注册表和配置不一致");
            int route = -1;
            foreach (KeyValuePair<int, Keys> item in inUse) if (item.Value == Keys.D) route = item.Key;
            if (active.FindAction(route, new IntPtr(((int)Keys.D << 16) | 1), keys) != voice ||
                active.FindAction(route, new IntPtr(((int)Keys.R << 16) | 1), keys) != -1)
                throw new Exception("旧消息触发了改键后的操作");
            next[voice] = new HotkeyBinding();
            if (active.Apply(keys, next, voice, save).Length != 0 || active.Active(voice) || keys.Hint(voice) != "")
                throw new Exception("停用快捷键后仍被提示或触发");
            if (active.Apply(keys, new HotkeySet().Bindings, -1, save).Length != 0 || !inUse.ContainsValue(Keys.R))
                throw new Exception("恢复默认快捷键失败");
            active.Stop();
            if (inUse.Count != 0) throw new Exception("退出后仍有快捷键未释放");
            Console.WriteLine("[PASS] 默认键位、冲突保护、保存失败回退、单项停用与旧按键消息");
        }

        static void CheckSingleShortcut()
        {
            using (SnipOverlay area = new SnipOverlay(0, new Rectangle(0, 0, 240, 180), new Bitmap(240, 180)))
            {
                Call(area, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 3, 7, 0));
                Call(area, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 5, 10, 0));
                if (area.IsDisposed || area.DialogResult != DialogResult.None || area.CapturedPng != null)
                    throw new Exception("误点时应保留框选状态");
                Call(area, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 16, 12, 0));
                Call(area, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 216, 132, 0));
                if (area.CapturedPng == null || area.CapturedSize != new Size(200, 120))
                    throw new Exception("重新拖动后没有得到正确选区");
                CheckShortcutWindows(area.CapturedPng, area.CapturedSize);
            }
            Console.WriteLine("[PASS] 一次框选、重截取消、图片复制和保存、保留问题、窗口按键与普通数字输入");
        }

        static void CheckShortcutWindows(byte[] image, Size size)
        {
            try
            {
                UserSettings settings = new UserSettings();
                using (var reminders = new ReminderEngine())
                using (var icon = DesktopPet.CreateCapybaraIcon())
                using (var sound = new AudioEngine(true))
                using (var quick = new AiPopupWindow(settings, reminders, new ClipboardManager(), icon))
                using (var studio = new StudioWindow(settings, new PetLibrary(), sound, reminders, icon))
                {
                    quick.OpenFresh();
                    RoundInputBox prompt = Field<RoundInputBox>(quick, "inputBox");
                    foreach (Keys mod in new[] { Keys.Alt, Keys.Control })
                    {
                        prompt.RealText = "";
                        Call(quick, "OnKeyDown", new KeyEventArgs(mod | Keys.D3));
                        if (!prompt.RealText.Contains("翻译")) throw new Exception("未触发翻译模板");
                    }
                    prompt.RealText = "";
                    Call(quick, "OnKeyDown", new KeyEventArgs(Keys.D3));
                    if (prompt.RealText != "") throw new Exception("普通数字不能触发模板");
                    int called = 0;
                    quick.RequestScreenSnipWithPrompt = delegate { called++; };
                    quick.OpenWithImage(image, size, "测试截图", null);
                    prompt.RealText = "草稿问题";
                    prompt.Inner.Select(2, 0);
                    quick.RequestRegion(null);
                    if (prompt.Inner.SelectionStart != 2 || prompt.Inner.SelectionLength != 0)
                        throw new Exception("重截取消后应恢复原来的输入位置");
                    if (called != 1 || !quick.Visible || Field<byte[]>(quick, "attachedPng") != image || prompt.RealText != "草稿问题")
                        throw new Exception("取消重截后原图或问题丢失");
                    Call(quick, "CopyPicture");
                    if (!quick.Visible || !Clipboard.ContainsImage() || Field<byte[]>(quick, "attachedPng") != image)
                        throw new Exception("带有草稿时复制图片不应关掉窗口或移除图片");
                    string path = Path.Combine(VerificationSession.Root, "预览图片.png");
                    Call(quick, "SavePictureTo", path);
                    if (!System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), image))
                        throw new Exception("保存的图片与预览不一致");
                    Call(quick, "OnKeyDown", new KeyEventArgs(Keys.Alt | Keys.D1));
                    if (!prompt.RealText.Contains("提取") || !prompt.RealText.EndsWith("草稿问题"))
                        throw new Exception("图片操作覆盖已有问题");
                    prompt.RealText = "";
                    // 鼠标按下时焦点会先转到按钮，输入框内仅剩占位提示。
                    PillButton copy = Field<PillButton>(quick, "copyPictureBtn");
                    if (!copy.Focus() || copy.Text != "复制并收起" || prompt.RealText.Length != 0)
                        throw new Exception("点击复制时把占位提示误判成草稿");
                    Call(copy, "OnClick", new MouseEventArgs(MouseButtons.Left, 1, 8, 8, 0));
                    if (quick.Visible || Field<byte[]>(quick, "attachedPng") != null || !Clipboard.ContainsImage())
                        throw new Exception("单独复制截图后没有结束当前操作");
                    quick.OpenWithImage(image, size, "原图", null);
                    prompt.RealText = "原问题";
                    quick.Hide();
                    byte[] another = (byte[])image.Clone();
                    quick.OpenImageFor("", another, size, "框选截图", null, true);
                    if (!quick.Visible || Field<byte[]>(quick, "attachedPng") != another ||
                        prompt.RealText.Length != 0 || !Field<PillButton>(quick, "savedDraftBtn").Visible)
                        throw new Exception("收起后再次框选应单独预览新图");
                    Call(quick, "SwapFailedPopupDraft");
                    if (prompt.RealText != "原问题" || Field<byte[]>(quick, "attachedPng") != image)
                        throw new Exception("收起后再次框选应能找回原图和问题");
                    quick.Hide();
                    studio.ShowAndFocus();
                    int[] order = { 0, 4, 1, 2, 3 };
                    foreach (Keys mod in new[] { Keys.Alt, Keys.Control })
                        for (int i = 0; i < order.Length; i++)
                        {
                            Call(studio, "OnKeyDown", new KeyEventArgs(mod | (Keys.D1 + i)));
                            if (Field<int>(studio, "activeTab") != order[i])
                                throw new Exception("工作台快捷键与页面顺序不一致");
                        }
                    studio.Hide();
                }
            }
            finally { Clipboard.Clear(); }
        }
    }
}
