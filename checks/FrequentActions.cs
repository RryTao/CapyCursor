using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static void AssertClock(string message, DateTime now, int days, int hour, int minute, string body)
        {
            DateTime due;
            string label, error;
            if (!ReminderEngine.TryParseClockReminder(message, now, out due, out label, out error) ||
                due != now.Date.AddDays(days).AddHours(hour).AddMinutes(minute) || label != body || error != "")
                throw new Exception("本机提醒时刻或内容不正确 " + message);
        }

        static void CheckFollowSize()
        {
            UserSettings prefs = new UserSettings();
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f, 2.5f, 4f })
            {
                int expected = CapyRenderer.ClampPixelSize((int)Math.Round(118 * 1.2 * scale));
                for (int i = 0; i < UserSettings.BaseSizes.Length; i++)
                {
                    prefs.SizeIndex = i;
                    prefs.FollowMode = (int)PetFollowMode.FollowMouse;
                    if (DesktopPet.ResolveMainPetSize(prefs, scale, null, null) != expected)
                        throw new Exception("跟随时受原地趴窝的大小设置影响");
                    prefs.FollowMode = (int)PetFollowMode.StayPut;
                    int rest = (int)Math.Round(1.2 * MathUtil.Clamp(Math.Round(UserSettings.BaseSizes[i] * scale), 112, 300));
                    if (DesktopPet.ResolveMainPetSize(prefs, scale, null, null) != rest || prefs.SizeIndex != i)
                        throw new Exception("原地趴窝的大小设置发生改变");
                    prefs.PlacedSize100 = PetSizing.PlacedSizeFor(expected, scale, prefs.PetSizeAdjust);
                    if (DesktopPet.ResolveMainPetSize(prefs, scale, null, null) != expected ||
                        Math.Abs(DesktopPet.ResolveMainPetSize(prefs, scale * .5f, null, null) -
                        CapyRenderer.ClampPixelSize((int)Math.Round(expected * .5))) > 1)
                        throw new Exception("放下后的尺寸或跨屏缩放异常");
                    prefs.PlacedSize100 = 0;
                }
            }

            using (EdgeDockWindow dock = new EdgeDockWindow())
            using (CapyRenderer renderer = new CapyRenderer(118))
            {
                dock.SetBossHidden(true);
                prefs.FollowMode = (int)PetFollowMode.FollowMouse;
                List<EdgeDockSlot> entries = new List<EdgeDockSlot>();
                for (int i = 0; i < EdgeDockWindow.MaxSlots; i++)
                {
                    string id = "follow_test_" + i;
                    int before = DesktopPet.ResolveMainPetSize(prefs, 1f, dock, id);
                    entries.Add(new EdgeDockSlot { BotId = id, Spec = PetSpec.BuiltIn[0] });
                    dock.SetSlots(entries);
                    if (before != dock.GetFollowSize(id, 1f))
                        throw new Exception("同一助手从边缘拖出后体型发生变化");
                    prefs.FollowMode = (int)PetFollowMode.StayPut;
                    prefs.PlacedSize100 = PetSizing.PlacedSizeFor(before, 1f, prefs.PetSizeAdjust);
                    if (DesktopPet.ResolveMainPetSize(prefs, 1f, dock, id) != before)
                        throw new Exception("拥挤时放下后恢复了错误的尺寸");
                    prefs.FollowMode = (int)PetFollowMode.FollowMouse;
                    prefs.PlacedSize100 = 0;
                }
                foreach (var desktop in new[] { new Size(1366, 728), new Size(1920, 1032), new Size(3840, 2050) })
                foreach (float dpi in new[] { 1.25f, 1.5f, 2f, 3f })
                {
                    Rectangle work = new Rectangle(new Point(-desktop.Width, -50), desktop);
                    int top, height;
                    EdgeDockWindow.ComputeSafeBand(work, dpi, entries.Count, out top, out height);
                    foreach (int adjust in new[] { -50, 0, 50 })
                    {
                        var band = EdgeDockWindow.ComputeScaledLayout((int)(304 * dpi), height, dpi,
                            entries.Count, false, true, false, adjust);
                        if (top < work.Top || top + height > work.Bottom || band.SlotPitch < 1 ||
                            band.StackStartY + entries.Count * band.SlotPitch > height)
                            throw new Exception("边缘空间不足时，最后一位助手超出可用范围");
                    }
                }
                foreach (int size in new[] { 118, 64, 67, 95, 118, 177, 472, 637, 636, 640, 212, 214, 211 })
                {
                    renderer.Resize(size);
                    if (renderer.PixelWidth != size || renderer.PixelHeight != size)
                        throw new Exception("跟随时绘图尺寸和窗口不一致");
                    CapyPose pose = CapyMoves.Sit(1.25, false);
                    pose.BubbleText = "继续跟着你啦!";
                    Bitmap frame = renderer.Render(pose, PetSpec.BuiltIn[0]);
                    if (frame.Width != size || frame.Height != size || frame.GetPixel(size / 2, size / 2).A == 0)
                        throw new Exception("切换跟随尺寸后画面异常");
                }
            }
            foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 3f })
            {
                int previous = 0;
                for (int adjust = -50; adjust <= 50; adjust++)
                {
                    prefs.PetSizeAdjust = adjust;
                    prefs.FollowMode = (int)PetFollowMode.FollowMouse;
                    int expected = (int)Math.Round(118 * scale * 1.2 * (100 + adjust) / 100);
                    int px = DesktopPet.ResolveMainPetSize(prefs, scale, null, null);
                    if (px <= previous || Math.Abs(px - expected) > 1)
                        throw new Exception("桌宠大小刻度重复或与期望比例不一致");
                    previous = px;
                    prefs.PlacedSize100 = PetSizing.PlacedSizeFor(px, scale, adjust);
                    prefs.FollowMode = (int)PetFollowMode.StayPut;
                    if (DesktopPet.ResolveMainPetSize(prefs, scale, null, null) != px)
                        throw new Exception("百分比调节后拖放再次缩放");
                }
            }
            if (PetSizing.Adjust(118, -50) != 71 || PetSizing.Adjust(118, 0) != 142 ||
                PetSizing.Adjust(118, 50) != 212 || PetSizing.Adjust(118, 200) != 212)
                throw new Exception("桌宠大小的中点或上下限错误");
            CheckPetSpeech();
            Console.WriteLine("[PASS] 跟随、拖放与边缘尺寸一致，原地趴窝保留三档，头顶气泡独立显示并按时收起");
        }

        static void CheckPetSizeSlider(Form frame)
        {
            using (var slider = new PetSizeSlider())
            {
                frame.Controls.Add(slider);
                slider.BringToFront();
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.25f, 2.5f, 3f })
                {
                    slider.Size = new Size((int)(478 * scale), (int)(146 * scale));
                    slider.Configure(0, PetSpec.BuiltIn[0], scale, WarmPalette.Default);
                    Rectangle bar = Field<Rectangle>(slider, "track");
                    for (int percent = -50; percent <= 50; percent++)
                    {
                        int x = bar.Left + (int)Math.Round(bar.Width * (percent + 50) / 100.0);
                        if ((int)Call(slider, "At", x) != percent)
                            throw new Exception("桌宠大小滑杆有无法选中的刻度");
                    }
                }
                slider.Size = new Size(478, 146);
                slider.Configure(0, PetSpec.BuiltIn[0], 1, WarmPalette.Default);
                int writes = 0, saved = 0;
                slider.Committed += delegate(int value) { writes++; saved = value; };
                Rectangle r = Field<Rectangle>(slider, "track");
                var low = new MouseEventArgs(MouseButtons.Left, 1, r.Left, r.Top + 8, 0);
                var high = new MouseEventArgs(MouseButtons.Left, 1, r.Right, r.Top + 8, 0);
                Call(slider, "OnMouseDown", low);
                Call(slider, "OnMouseMove", high);
                if (writes != 0 || slider.Value != 50) throw new Exception("微调桌宠大小时预览或保存时机有误");
                Call(slider, "OnMouseUp", high);
                if (writes != 1 || saved != 50) throw new Exception("松手后桌宠比例没有恰好保存一次");
                Call(slider, "OnMouseDown", low);
                slider.Capture = false;
                if (writes != 1 || slider.Value != 50) throw new Exception("取消调节后未恢复到已保存的大小");
                Call(slider, "ProcessCmdKey", new Message(), Keys.Left);
                if (writes != 2 || saved != 49) throw new Exception("桌宠大小未按 1% 微调");
                Call(slider, "ProcessCmdKey", new Message(), Keys.D0);
                if (writes != 3 || saved != 0) throw new Exception("桌宠大小无法恢复默认");
            }
            using (var slider = new PetSizeSlider(true))
            {
                frame.Controls.Add(slider);
                slider.Size = new Size(478, 142);
                slider.Configure(-7, null, 1f, WarmPalette.Default);
                int commits = 0, last = 0;
                slider.Committed += delegate(int x) { commits++; last = x; };
                Rectangle r = Field<Rectangle>(slider, "track");
                var low = new MouseEventArgs(MouseButtons.Left, 1, r.Left, r.Top + 8, 0);
                var high = new MouseEventArgs(MouseButtons.Left, 1, r.Right, r.Top + 8, 0);
                Call(slider, "OnMouseDown", low);
                Call(slider, "OnMouseMove", high);
                if (commits != 0 || slider.Value != 50) throw new Exception("气泡拖动预览有误");
                Call(slider, "OnMouseUp", high);
                if (commits != 1 || last != 50) throw new Exception("气泡拖动应在松手后保存一次");
                Call(slider, "OnMouseDown", low);
                slider.Capture = false;
                if (slider.Value != 50 || commits != 1) throw new Exception("取消拖动没有恢复气泡大小");
                Call(slider, "ProcessCmdKey", new Message(), Keys.Left);
                if (last != 49) throw new Exception("气泡未按 1% 调整");
                Call(slider, "ProcessCmdKey", new Message(), Keys.D0);
                if (last != 0 || commits != 3) throw new Exception("气泡大小未独立重置");
            }
            Console.WriteLine("[PASS] 桌宠和气泡 101 档可达，分别预览、保存、取消、微调和恢复默认");
        }

        static void CheckPetSpeech()
        {
            foreach (float dpi in new[] { 1f, 1.5f, 2f, 2.5f, 3f })
            {
                float normal = PetSpeechWindow.TextPixels(dpi);
                for (int n = -50; n <= 50; n++)
                    if (Math.Abs(PetSpeechWindow.TextPixels(dpi, n) - normal * (100 + n) / 100f) > .01f)
                        throw new Exception("气泡调节比例与原始字号不一致");
            }
            if (PetSpeechWindow.TextPixels(1f, -120) != 13 || PetSpeechWindow.TextPixels(1f, 140) != 39)
                throw new Exception("气泡大小超出范围");
            using (var notice = new VoiceBubbleWindow())
            {
                foreach (int n in new[] { -50, 0, 50, 0 })
                {
                    notice.SetSizeAdjustment(n);
                    notice.RebuildLayout(2.5f);
                    if (Math.Abs(notice.CurrentSubtitleFontPx - 37.5f * (100 + n) / 100f) > .01f)
                        throw new Exception("语音与轻提醒气泡未同步或重复缩放");
                }
            }
            if (PetSpeechWindow.TextPixels(1.5f) != 33 || PetSpeechWindow.TextPixels(1f) < 24)
                throw new Exception("桌宠气泡字号过小");

            foreach (Rectangle area in new[] { new Rectangle(-1920, -120, 1920, 1040), new Rectangle(0, 0, 800, 550) })
            foreach (int x in new[] { area.Left - 25, area.Left + 300, area.Right - 12 })
            foreach (bool onTop in new[] { false, true })
            {
                Rectangle pet = new Rectangle(x, onTop ? area.Top + 4 : area.Bottom - 98, 118, 86);
                Size size = new Size(545, 132);
                bool below;
                Rectangle bubble = new Rectangle(PetSpeechWindow.Place(area, pet, size, out below), size);
                if (below != onTop || !area.Contains(bubble) || bubble.IntersectsWith(pet))
                    throw new Exception("多屏边缘的气泡被裁切或遮住宠物");
            }

            // 慢帧只应限制单次位移，等待时长仍按真实时间累加。
            CapyBrain slow = new CapyBrain();
            BrainInput slowTick = new BrainInput { UnitPixels = 1, MouseX = 500, MouseY = 380, BoundsWidth = 1200,
                BoundsHeight = 800, FollowMode = PetFollowMode.StayPut, Dt = 0.16 };
            for (int i = 1; i <= 22; i++) { slowTick.Time = i * slowTick.Dt; slow.Step(slowTick); }
            if (slow.CurrentState != "sit") throw new Exception("刷新变慢导致趴窝时间被拉长");

            const string line = "三点开会，记得带上本周的记录和更新后的图片。";
            CapyBrain brain = new CapyBrain();
            BrainInput input = new BrainInput { UnitPixels = 1, MouseX = 500, MouseY = 380, BoundsWidth = 1200,
                BoundsHeight = 800, FollowMode = PetFollowMode.StayPut, Dt = 0.04, ReminderText = line };
            BrainOutput output = brain.Step(input);
            if (output.Pose.BubbleText != line || output.RecommendedFps != 60)
                throw new Exception("提醒文字丢失或开场动作被降速");
            input.ReminderText = null;
            bool quiet = false;
            for (int i = 1; i <= 115; i++)
            {
                input.Time = i * input.Dt;
                output = brain.Step(input);
                if (output.Pose.BubbleText != line) throw new Exception("提醒过早消失");
                if (i > 60 && output.RecommendedFps <= 20) quiet = true;
            }
            if (!quiet) throw new Exception("静止文字让动画持续全速刷新");
            input.Time = 4.8;
            input.AiThinking = true;
            if (!brain.Step(input).Pose.BubbleText.StartsWith("思考中"))
                throw new Exception("思考状态未显示");
            input.Time = 7.9;
            input.AiThinking = false;
            if (brain.Step(input).Pose.BubbleText != line) throw new Exception("提醒没有恢复");
            input.Time = 8.1;
            if (!string.IsNullOrEmpty(brain.Step(input).Pose.BubbleText))
                throw new Exception("气泡没有按实际经过的时间收起");

            using (LayeredDibSurface surface = new LayeredDibSurface())
            {
                if (!surface.EnsureSize(456, 648)) throw new Exception("无法创建边缘画布");
                surface.Release();
                if (surface.IsReady || surface.Bitmap != null || !surface.EnsureSize(200, 300))
                    throw new Exception("边缘隐藏后画布释放或重新创建失败");
            }
        }

        static void CheckPasteAndSelection()
        {
            // 所有图像、文件、剪贴板均来自自检环境，不读实际桌面。
            try
            {
                using (Bitmap test = new Bitmap(1920, 384))
                using (MemoryStream buffer = new MemoryStream())
                {
                    test.Save(buffer, System.Drawing.Imaging.ImageFormat.Png);
                    DataObject mixed = new DataObject(DataFormats.UnicodeText, "文本优先");
                    mixed.SetData(DataFormats.Bitmap, test);
                    Clipboard.SetDataObject(mixed, true);
                    KeyEventArgs paste = new KeyEventArgs(Keys.Control | Keys.V);
                    if (ClipboardManager.ReadAttachment(paste) != null || paste.Handled)
                        throw new Exception("带图片格式的普通文字粘贴被拦截");
                    Clipboard.SetDataObject(new DataObject("PNG", buffer), true);
                    ClipboardManager.PastedAttachment photo = ClipboardManager.ReadAttachment(paste);
                    if (!paste.Handled || photo == null || photo.Error != null || photo.ImageSize != new Size(1600, 320))
                        throw new Exception("PNG 粘贴未等比例处理");
                    using (MemoryStream png = new MemoryStream(photo.ImagePng))
                    using (Image saved = Image.FromStream(png))
                        if (saved.Size != photo.ImageSize) throw new Exception("图片标签与实际尺寸不符");
                    Clipboard.SetDataObject(new DataObject("PNG", new byte[] { 1, 2 }), true);
                    if (ClipboardManager.ReadAttachment(new KeyEventArgs(Keys.Shift | Keys.Insert)).Error == null)
                        throw new Exception("损坏的 PNG 没有报告粘贴失败");
                }
            }
            finally { Clipboard.Clear(); }
            Rectangle bounds = new Rectangle(-300, -100, 300, 200);
            using (SnipOverlay overlay = new SnipOverlay(0, bounds, new Bitmap(300, 200)))
            {
                Call(overlay, "OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 260, 170, 0));
                Call(overlay, "OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, -25, 30, 0));
                if (overlay.CapturedSize != new Size(260, 140) || overlay.CapturedPng == null)
                    throw new Exception("反向快速框选没有用松手位置或没有限制在屏内");
            }
            using (SnipOverlay overlay = new SnipOverlay(0, bounds, new Bitmap(300, 200)))
            {
                Call(overlay, "OnKeyDown", new KeyEventArgs(Keys.Escape));
                if (overlay.CapturedPng != null) throw new Exception("取消框选仍然保留了截图");
            }
            Console.WriteLine("[PASS] 文字与图片粘贴、损坏的 PNG、模拟负坐标副屏与快速反向框选");
        }

        static void CheckAttachmentList()
        {
            string folder = Path.Combine(VerificationSession.Root, "本机清单");
            Directory.CreateDirectory(folder);
            string nested = Directory.CreateDirectory(Path.Combine(folder, "子目录")).FullName;
            File.WriteAllText(Path.Combine(nested, "不应展开.txt"), "不能读取");
            for (int i = 45; i > 0; i--) File.WriteAllText(Path.Combine(folder, i.ToString("00") + ".md"), "正文不应外泄");
            string[] paths = { folder, Path.Combine(folder, "45.md"), Path.Combine(folder, "失效.txt") };
            string list = AttachmentInfo.LocalList(paths, new Size(600, 400));
            if (!list.Contains("600 × 400") || !list.Contains("已失效") || !list.Contains("45.md") ||
                !list.Contains("子目录") || !list.Contains("39.md") || list.Contains("40.md") || !list.Contains("还有 6 项") ||
                list.Contains("不应展开") || list.Contains("正文不应外泄") || list.Contains(VerificationSession.Root))
                throw new Exception("本机清单没有正确列出分类、截断目录或隐藏完整路径和正文");
            Console.WriteLine("[PASS] 附件按类别预览，文件夹仅列顶层前 40 项");
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr h, int message, IntPtr argument, string text);

        static void CheckLongEdit(TextBox box)
        {
            const int ReplaceSelection = 0x00C2;
            box.Text = "前文";
            box.Select(2, 0);
            string large = new string('字', 1600) + "\r\n标记末行";
            IntPtr handle = box.Handle;
            SendMessage(handle, ReplaceSelection, new IntPtr(1), large);
            if (handle != box.Handle || !box.CanUndo || box.ClientSize.Width >= box.Width || !box.Text.EndsWith("标记末行"))
                throw new Exception("长文插入后未启用滚动条或已丢失撤销记录");
            box.Undo();
            if (box.Text != "前文" || box.SelectionStart != 2) throw new Exception("长文插入后无法撤销到原文");
            box.Text = "";
        }

        static void CheckFrequentComposer(StudioWindow sw, AiPopupWindow quick, string first, string second, string path, string other)
        {
            RoundInputBox input = Field<RoundInputBox>(quick, "inputBox");
            TextBox studio = Field<TextBox>(sw, "chatInput");
            List<string> files = Field<List<string>>(sw, "pendingAttachments");
            bool called = false;
            quick.RequestScreenSnipWithPrompt = delegate { called = true; };
            Call(quick, "TriggerStarter", 1);
            if (!called || !quick.Visible || input.RealText != "新草稿")
                throw new Exception("框选取消后未回到原草稿");
            try
            {
                using (Bitmap pic = new Bitmap(120, 90))
                {
                    Clipboard.SetDataObject(new DataObject(DataFormats.Bitmap, pic), true);
                    KeyEventArgs key = new KeyEventArgs(Keys.Control | Keys.V);
                    Call(quick, "OnInputKeyDown", input.Inner, key);
                    byte[] png = Field<byte[]>(quick, "attachedPng");
                    if (!key.Handled || png == null || input.RealText != "新草稿" || !Field<bool>(quick, "showAttachCard"))
                        throw new Exception("快捷窗口未保留草稿或没有预览粘贴图片");
                    quick.Hide();
                    quick.OpenFresh();
                    if (quick.TargetBotId != second || Field<byte[]>(quick, "attachedPng") != png)
                        throw new Exception("重开快捷窗口后图片不在原助手的草稿中");
                    quick.OpenWithDroppedFiles(second, new[] { path });
                    if (Field<byte[]>(quick, "attachedPng") != png || Field<string[]>(quick, "attachedFiles") != null)
                        throw new Exception("冲突的附件覆盖了原图");
                    if (!PictureInspector.Open(quick, input.Inner, png, WarmPalette.Default, 1f))
                        throw new Exception("预览无法打开粘贴图片");
                    KeyEventArgs back = new KeyEventArgs(Keys.Escape);
                    Call(quick, "OnKeyDown", back);
                    if (!back.Handled || !quick.Visible || quick.Controls["PictureInspector"] != null ||
                        Field<byte[]>(quick, "attachedPng") != png) throw new Exception("关闭大图误收起窗口或丢失图片");

                    Call(sw, "OnChatInputKeyDown", studio, new KeyEventArgs(Keys.Shift | Keys.Insert));
                    object original = Field<object>(sw, "pendingPicture");
                    if (original == null || files.Count != 1 || files[0] != path) throw new Exception("工作台未保留图文附件组合");
                    Call(sw, "SelectLeaderById", second);
                    if (Field<object>(sw, "pendingPicture") != null) throw new Exception("切换助手串入了其他图片");
                    Call(sw, "SelectLeaderById", first);
                    if (Field<object>(sw, "pendingPicture") != original || files.Count != 1)
                        throw new Exception("切回助手丢失了图文附件");
                    Call(sw, "ClearPendingAttachments");
                }
                Call(quick, "ClearAttachment");
                Clipboard.SetDataObject(new DataObject(DataFormats.FileDrop, new[] { path, other, path }), true);
                Call(quick, "OnInputKeyDown", input.Inner, new KeyEventArgs(Keys.Control | Keys.V));
                string[] captured = Field<string[]>(quick, "attachedFiles");
                if (captured == null || captured.Length != 2) throw new Exception("粘贴的文件未去重");
                FileListPreview.Open(quick, input.Inner, WarmPalette.Default, 1f, captured, Size.Empty);
                Control pane = quick.Controls["FileListPreview"];
                for (int i = 0; i < 5; i++)
                {
                    Call(pane, "ProcessDialogKey", Keys.Tab);
                    if (!pane.ContainsFocus) throw new Exception("Tab 键焦点离开附件清单");
                }
                Call(quick, "OnKeyDown", new KeyEventArgs(Keys.Escape));
                if (!pane.IsDisposed || !quick.Visible) throw new Exception("退出清单时关闭了主窗口");
                Call(quick, "ClearAttachment");
            }
            finally { Clipboard.Clear(); }
            quick.OpenWithText(new string('长', 1750) + "原文末尾", "选中的文字");
            TextBox edit = Field<TextBox>(quick, "excerptEditor");
            if (!edit.Text.EndsWith("原文末尾")) throw new Exception("预览丢失了长文结尾");
            edit.Text = "仅发送这一段";
            string prompt = (string)Call(quick, "ResolveAttachedPrompt", "提炼");
            if (!prompt.Contains(edit.Text) || prompt.Contains("原文末尾")) throw new Exception("提交的摘录和预览不同");
            Call(quick, "RunQuickChip", 0);
            Call(quick, "RunQuickChip", 2);
            if (!input.RealText.EndsWith("新草稿") || input.RealText.Contains("概括") || !input.RealText.Contains("翻译"))
                throw new Exception("切换指令时重复叠加或丢失用户输入");
            CheckLongEdit(edit);
            input.RealText = "待办：空摘录不应添加";
            Call(quick, "OnInputKeyDown", input.Inner, new KeyEventArgs(Keys.Enter));
            if (input.RealText == "" || !Field<bool>(quick, "showAttachCard")) throw new Exception("空摘录误执行了本机指令");
            Call(quick, "ClearAttachment");
            CheckLongEdit(studio);
            Console.WriteLine("[PASS] 跨助手图片草稿、清单键盘焦点、长摘录编辑、滚动与撤销、框选取消与快捷指令切换");
        }

        static void CheckLockedBatch(HiveEngineHost host, string bot, string lockedPath)
        {
            string test = Path.Combine(VerificationSession.Root, "附件准备检查.txt");
            File.WriteAllText(test, "前一项");
            string query = "drop-*-附件准备检查.txt";
            using (File.Open(lockedPath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                bool blocked = false;
                try { Call(host, "PrepareFilesForMessageSync", bot, "", new[] { test, lockedPath }, null); }
                catch (System.Reflection.TargetInvocationException ex)
                {
                    // 只去掉反射调用的包装，按 QueueReady 回传给窗口的那层提示检查。
                    if (!(ex.InnerException is IOException)) throw;
                    string error = ex.InnerException.Message;
                    if (error.Contains(Path.GetDirectoryName(lockedPath))) throw new Exception("文件占用提示暴露了完整路径");
                    blocked = error.Contains(Path.GetFileName(lockedPath));
                }
                if (!blocked) throw new Exception("文件被占用时没有指出哪一项需要处理");
                if (Directory.GetFiles(host.DataDir, query, SearchOption.AllDirectories).Length != 0)
                    throw new Exception("有文件被占用时仍处理了前面的附件");
            }
            Call(host, "PrepareFilesForMessageSync", bot, "", new[] { test }, null);
            string[] saved = Directory.GetFiles(host.DataDir, query, SearchOption.AllDirectories);
            if (saved.Length != 1 || File.ReadAllText(test) != File.ReadAllText(saved[0]))
                throw new Exception("可读附件的工作区副本与原文件不一致");
            Console.WriteLine("[PASS] 整批打开检查，文件占用时没有预先写入其它附件");
        }

        static void CheckDailyRequests()
        {
            HotkeyBinding key = new HotkeyBinding(HotkeyBinding.MOD_CONTROL | HotkeyBinding.MOD_ALT | HotkeyBinding.MOD_SHIFT, Keys.PageDown);
            if (key.ToDisplayString() != "Ctrl + Alt + Shift + PgDn" ||
                HotkeyBinding.Parse(key.Serialize(), new HotkeyBinding()).Key != Keys.PageDown)
                throw new Exception("快捷键标签或保存读取不一致");
            DateTime now = new DateTime(2028, 12, 31, 23, 50, 0, DateTimeKind.Local);
            AssertClock("明天上午九点零五分提醒我核对", now, 1, 9, 5, "核对");
            AssertClock("提醒我明天九点三十交稿", now, 1, 9, 30, "交稿");
            AssertClock("明天零点一刻提醒我备份", now, 1, 0, 15, "备份");
            AssertClock("明晚八点三刻提醒我回复", now, 1, 20, 45, "回复");
            AssertClock("后天下午３：２０提醒我开会", now, 2, 15, 20, "开会");
            AssertClock("  请帮我 在   明天  上午  8 点 5 分  提醒我 喝水  ", now, 1, 8, 5, "喝水");
            if (ReminderEngine.SubmitLabel("待办怎么用") != "查看" ||
                ReminderEngine.SubmitLabel("提醒列表") != "查看" || ReminderEngine.SubmitLabel("待办：") != "核对" ||
                ReminderEngine.SubmitLabel("今天00:00提醒我交稿") != "核对")
                throw new Exception("提交按钮没有显示即将执行的本机操作");
            using (ReminderEngine local = new ReminderEngine())
            {
                string reply;
                bool ok;
                int before = local.Todos.Count;
                if (!local.TryHandleLocalMessage("提醒我明天上午九点半开会", null, out reply, out ok) || !ok ||
                    local.ActiveReminders.Count != 1 || local.ActiveReminders[0].FireAt != DateTime.Today.AddDays(1).AddMinutes(570) ||
                    local.ActiveReminders[0].Label != "开会" || !reply.Contains("09:30"))
                    throw new Exception("指定日期和时刻未在本机正确设置");
                foreach (string request in new[] { "今天00:00提醒我交稿", "今晚25:30提醒我开会", "提醒我明天九点七十分吃饭", "提醒我明天9:00:30交稿", "提醒我明天9点99交稿", "提醒我明天9:1出门" })
                    if (!local.TryHandleLocalMessage(request, null, out reply, out ok) || ok ||
                        string.IsNullOrWhiteSpace(reply) || local.ActiveReminders.Count != 1)
                        throw new Exception("无效或过期时刻应保留原文并在本机提示");
                if (!local.TryHandleLocalMessage("我有哪些提醒？", null, out reply, out ok) || !ok ||
                    !reply.Contains("开会") || local.ActiveReminders.Count != 1)
                    throw new Exception("提醒查询没有列出下次提醒");
                if (!local.TryHandleLocalMessage("我的待办", null, out reply, out ok) || !ok || !reply.Contains("待办") ||
                    local.Todos.Count != before || ReminderEngine.TryParseOfflineTodo("待办怎么用", out reply))
                    throw new Exception("待办查询或用法被当成添加任务");
                if (local.TryHandleLocalMessage("帮我写一篇明早八点提醒我起床的故事", null, out reply, out ok) ||
                    local.TryHandleLocalMessage("明天九点开会的英文怎么说", null, out reply, out ok) ||
                    local.TryHandleLocalMessage("明天八点提醒卡片的样式", null, out reply, out ok))
                    throw new Exception("与时间有关的聊天被误识别");
            }
            CheckPasteAndSelection();
            CheckAttachmentList();
            Console.WriteLine("[PASS] 明确时刻、跨年、本机查询、过期及无效时间不误设");
        }
    }
}
