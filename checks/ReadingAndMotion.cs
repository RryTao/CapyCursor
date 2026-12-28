using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        // 鼠标已经停住，桌宠进入近距离跟随。检查能否平稳收步，随后仍能立刻回到追随状态。
        static void CheckPointerStop()
        {
            foreach (int size in new[] { 71, 118, 212, 319, 637 })
            foreach (int hz in new[] { 30, 60, 120 })
            {
                double unit = Math.Max(0.6, size / CapyRenderer.CanvasWidthUnits);
                double gap = 54 * unit + Math.Min(60 * unit, 120);
                var brain = new CapyBrain();
                brain.Reset(1100 - gap, 600, 0);
                var input = new BrainInput {
                    MouseX = 1100, MouseY = 600, Dt = 1.0 / hz,
                    BoundsWidth = 2200, BoundsHeight = 1200, UnitPixels = unit,
                    FollowMode = PetFollowMode.FollowMouse
                };
                double x = 1100 - gap, stoppedAt = 0;
                bool walked = false;
                for (int i = 0; i < hz * 3; i++)
                {
                    input.Time += input.Dt;
                    BrainOutput output = brain.Step(input);
                    if (output.StateName == "walk" || output.StateName == "charge")
                    {
                        walked = true;
                        if (output.RecommendedFps < 60) throw new Exception("收步时提前降低了动画帧率");
                    }
                    double step = output.PosX - x;
                    if (step < -0.0001 || step > 155 * input.Dt || output.PosX > 1100 - 43 * unit)
                        throw new Exception("收步后退、跳变或越过指针旁的停止范围");
                    if (stoppedAt > 0 && Math.Abs(step) > 0.0001) throw new Exception("停稳后仍在漂移");
                    x = output.PosX;
                    if (stoppedAt == 0 && walked && output.StateName == "idle" && output.RecommendedFps <= 20)
                        stoppedAt = input.Time;
                }
                if (stoppedAt <= 0 || stoppedAt > 2 || 1100 - x > 55 * unit)
                    throw new Exception("指针停住后仍长时间小步追逐或提前停住，尺寸 " + size + "，每秒 " + hz + " 帧");
                input.MouseX += 400;
                input.Time += input.Dt;
                BrainOutput restart = brain.Step(input);
                if (restart.PosX <= x || restart.RecommendedFps < 60)
                    throw new Exception("收步后未在下一次更新恢复跟随");
            }
            // 一段常见的追随，原先约第 8 秒开始第一个小动作。收步变快后仍留出这段安静时间。
            CapyBrain idle = new CapyBrain();
            idle.Reset(640, 480, 0);
            var rest = new BrainInput {
                MouseX = 804, MouseY = 480, UnitPixels = 212 / CapyRenderer.CanvasWidthUnits,
                BoundsWidth = 1600, BoundsHeight = 960, Dt = 1.0 / 60, FollowMode = PetFollowMode.FollowMouse
            };
            bool seated = false;
            double actionAt = 0;
            for (int frame = 0; frame < 600; frame++)
            {
                rest.Time += rest.Dt;
                string state = idle.Step(rest).StateName;
                if (state == "sit") seated = true;
                else if (seated) { actionAt = rest.Time; break; }
            }
            if (actionAt < 7.5 || actionAt > 9.5)
                throw new Exception("收步后随机动作过早出现或未按时出现，秒数 " + actionAt.ToString("0.00"));
            string quirk = idle.CurrentState;
            rest.MouseX += 2;
            double origin = 0;
            for (int frame = 0; frame < 24; frame++)
            {
                rest.Time += rest.Dt;
                BrainOutput pause = idle.Step(rest);
                if (pause.StateName != quirk) throw new Exception("指针微动打断了随机小动作");
                origin = pause.PosX;
            }
            rest.MouseX += 440;
            rest.Time += rest.Dt;
            BrainOutput resume = idle.Step(rest);
            if (resume.PosX <= origin || resume.PosX - origin > 2.0 || resume.RecommendedFps < 60)
                throw new Exception("指针移远后未从随机小动作平滑恢复跟随");

            rest.DemoAction = "dance";
            rest.Time += rest.Dt;
            BrainOutput preview = idle.Step(rest);
            rest.DemoAction = null;
            rest.MouseX -= 640;
            for (int frame = 0; frame < 30; frame++)
            {
                rest.Time += rest.Dt;
                BrainOutput dancing = idle.Step(rest);
                if (dancing.StateName != "dance" || Math.Abs(dancing.PosX - preview.PosX) > 0.0001)
                    throw new Exception("手动预览被鼠标移动打断");
            }
            CheckRubAndRest();
            Console.WriteLine("[PASS] 近距离收步、静止无漂移和恢复跟随，含五档大小和三种更新频率");
        }

        // 在身上划过半程再微动，计时归零后不应继续识别上一次手势或请求高帧率。
        static void CheckRubAndRest()
        {
            foreach (bool jitter in new[] { false, true })
            {
                CapyBrain brain = new CapyBrain();
                brain.Reset(780, 640, 0);
                var input = new BrainInput {
                    MouseY = 640, UnitPixels = 212 / CapyRenderer.CanvasWidthUnits, Dt = 1.0 / 60,
                    BoundsWidth = 1600, BoundsHeight = 960, FollowMode = PetFollowMode.FollowMouse
                };
                Func<int, BrainOutput> move = delegate(int offset) {
                    input.MouseX = 780 + offset;
                    input.Time += input.Dt;
                    return brain.Step(input);
                };
                move(10);
                move(20);
                move(18);
                if (jitter)
                    for (int i = 0; i < 72; i++) move(19 - i % 2);
                for (int i = 0; i < 30; i++) move(18);
                BrainOutput still = move(18);
                if (still.RecommendedFps > 20 || still.StateName == "pet")
                    throw new Exception("未完成的抚摸让静止宠物持续高频重绘");
                for (int i = 0; i < 30; i++) move(18);
                move(8);
                move(-2);
                if (move(8).StateName == "pet")
                    throw new Exception("过期的抚摸手势被计入下一次互动");
                move(18);
                BrainOutput pet = move(8);
                if (pet.StateName != "pet" || pet.RecommendedFps < 60)
                    throw new Exception("正常来回抚摸未触发或互动被降帧");
            }
            Console.WriteLine("[PASS] 短促折返和微动后正常待机，来回抚摸仍保持完整帧率");
        }

        static void CheckDragWatch()
        {
            var gesture = new PointerDrag();
            Point from = new Point(-550, 80);
            gesture.Begin(from);
            if (gesture.Update(true, new Point(-548, 81), 1.5) ||
                !gesture.Update(true, new Point(-490, 81), 1.5) ||
                !gesture.Update(true, from, 1.5) || gesture.Update(false, from, 1.5) || gesture.Down)
                throw new Exception("拖动需过滤手抖，折返保持，松手解除");

            foreach (int size in new[] { 106, 212, 478 })
            foreach (int hz in new[] { 30, 60, 120 })
            foreach (bool follow in new[] { true, false })
            foreach (bool melon in new[] { true, false })
            {
                var brain = new CapyBrain();
                brain.Reset(400, 500, 0);
                var input = new BrainInput {
                    Dt = 1.0 / hz, BoundsLeft = -1600, BoundsTop = -1000, BoundsWidth = 4500, BoundsHeight = 2600,
                    ScreenScale = 1.5, UnitPixels = size / CapyRenderer.CanvasWidthUnits,
                    FollowMode = follow ? PetFollowMode.FollowMouse : PetFollowMode.StayPut,
                    MouseX = 1550, MouseY = 250, AllowMelon = melon, AllowWheelRoll = true
                };
                BrainOutput start = new BrainOutput();
                for (int i = 0; i < hz / 4; i++) { input.Time += input.Dt; start = brain.Step(input); }
                if (start.Pose.Eager != 0) throw new Exception("普通移动不应触发期待表情");

                input.WatchingDrag = true;
                BrainOutput held = new BrainOutput();
                for (int i = 0; i < hz * 2.25; i++)
                {
                    bool right = i < hz * 0.7 || i >= hz * 1.4;
                    input.MouseX = right ? 1700 : -800;
                    input.MouseY = right ? -300 : 1200;
                    input.Time += input.Dt;
                    input.WheelDelta = i == 5 ? 120 : 0;
                    input.ReminderText = i == hz ? "测试提醒" : null;
                    held = brain.Step(input);
                    if (held.PosX != start.PosX || held.PosY != start.PosY)
                        throw new Exception("拖动期间仍在追赶或滑动");
                    if (i == hz / 2 || i == hz + hz / 4)
                    {
                        double sign = right ? 1 : -1;
                        if (held.Pose.GazeX * sign < 0.45 || held.Pose.GazeY * sign < 0.2 ||
                            held.Pose.LookYaw * sign < 0.08 || held.Pose.Eager < 0.8 || held.Pose.Happy > 0.4 ||
                            held.Pose.FootFL.Y < 10 || held.Pose.FootFR.Y < 10 || held.Pose.MelonHold > 0)
                            throw new Exception("注视方向、抬爪或表情错误");
                    }
                }
                if (held.Pose.BubbleText != "测试提醒" || held.Pose.MelonHold != 0 ||
                    held.Pose.Eager < .8 || held.RecommendedFps > 20)
                    throw new Exception("远处拖动误抱瓜或丢失提醒、表情、停稳降频");
                input.WatchingDrag = false;
                for (int i = 0; i < hz / 3; i++) { input.Time += input.Dt; held = brain.Step(input); }
                if (held.Pose.Eager != 0 || held.Pose.MelonHold != 0 ||
                    (follow ? held.PosX <= start.PosX : held.PosX != start.PosX || held.PosY != start.PosY))
                    throw new Exception("松开后未恢复此前的跟随方式");

                input.WatchingDrag = true;
                input.ScurryToEdge = true; input.EdgeTargetX = 2220; input.EdgeTargetY = 500;
                input.Time += input.Dt;
                if (brain.Step(input).StateName != "charge") throw new Exception("拖动表情打断回边缘");
            }

            using (var renderer = new CapyRenderer(212))
            {
                CapyPose eager = CapyMoves.WatchDrag(0.38, 0.5, 0.72, 0);
                CapyPose plain = eager;
                plain.Eager = 0;
                foreach (PetSpec pet in PetSpec.BuiltIn)
                using (var before = (Bitmap)renderer.Render(plain, pet).Clone())
                {
                    Bitmap after = renderer.Render(eager, pet);
                    int changed = 0;
                    for (int y = 60; y < 140; y++)
                        for (int x = 65; x < 147; x++)
                            if (before.GetPixel(x, y) != after.GetPixel(x, y)) changed++;
                    if (changed < 40) throw new Exception("期待表情在常用尺寸下未画出 " + pet.Id);
                }
            }
            foreach (int size in new[] { 106, 212, 478 })
                foreach (int hz in new[] { 16, 30, 60, 120 }) CheckMelonDwell(size, hz);
            Console.WriteLine("[PASS] 拖动注视、原地抬爪、停在身旁抱瓜、投喂优先、松手和各款造型的眼神");
        }

        static void CheckMelonDwell(int size, int hz)
        {
            double unit = size / CapyRenderer.CanvasWidthUnits;
            var brain = new CapyBrain();
            brain.Reset(-420, 400, 0);
            var input = new BrainInput {
                Dt = 1.0 / hz, BoundsLeft = -1600, BoundsTop = -900, BoundsWidth = 3200, BoundsHeight = 2000,
                ScreenScale = 1.5, UnitPixels = unit, FollowMode = PetFollowMode.StayPut, WatchingDrag = true,
                MouseY = 400 - 32 * unit, AllowMelon = true
            };
            BrainOutput frame = new BrainOutput();
            // 先在远处停住，再在身旁连续来回拖，两个阶段的时间都不能算作停留。
            for (int i = 0; i < hz * 4; i++)
            {
                input.Time += input.Dt;
                input.MouseX = -420 + unit * (i < hz * 2 ? 90 : 38 * Math.Sin(input.Time * 5));
                frame = brain.Step(input);
                if (frame.Pose.MelonHold != 0) throw new Exception("远处或移动中的指针不应触发抱瓜");
            }

            for (int pass = 0; pass < 4; pass++)
            {
                input.AllowMelon = pass != 1;
                input.FeedLevel = pass == 2 ? 1 : 0;
                bool expect = pass == 0 || pass == 3;
                bool blended = false;
                for (int i = 0; i < hz * 1.45; i++)
                {
                    input.MouseX = -420 + (pass % 2 == 0 ? -41 : 41) * unit + (i & 1);
                    input.Time += input.Dt;
                    frame = brain.Step(input);
                    if ((!expect || i < hz * .72) && frame.Pose.MelonHold != 0)
                        throw new Exception("短暂停留、关闭开关或投喂时误触发抱瓜");
                    if (frame.Pose.MelonHold > .02 && frame.Pose.MelonHold < .81) blended = true;
                }
                if (expect && (!blended || frame.Pose.MelonHold < .8))
                    throw new Exception("拖到身旁停稳后未平滑抱瓜");
                input.MouseX += 14 * unit;
                input.Time += input.Dt;
                frame = brain.Step(input);
                if (expect && (frame.Pose.MelonHold <= 0 || frame.Pose.MelonHold >= .84))
                    throw new Exception("重新拖动时应平滑收起西瓜");
                for (int i = 0; i < hz * .32; i++) { input.Time += input.Dt; frame = brain.Step(input); }
                if (frame.Pose.MelonHold != 0 || frame.Pose.Eager < .8 || frame.PosX != -420 || frame.PosY != 400)
                    throw new Exception("移开后应留在原地恢复抬爪注视");
            }
        }

        static void CheckSteadyHover()
        {
            // 只在隐藏窗口中绘制。保持同一时间点，逐像素对比探头局部更新和整窗更新。
            using (var dock = new EdgeDockWindow())
            {
                dock.SetBossHidden(true);
                IntPtr handle = dock.Handle;
                var surface = Field<LayeredDibSurface>(dock, "surface");
                foreach (bool left in new[] { false, true })
                {
                    dock.SetDockSide(left);
                    var pets = new List<EdgeDockSlot>();
                    for (int i = 0; i < 3; ++i)
                        pets.Add(new EdgeDockSlot { BotId = "hover" + i, Name = "伙伴 " + i, Spec = PetSpec.BuiltIn[i] });
                    dock.SetSlots(pets);
                    Type t = typeof(EdgeDockWindow);
                    t.GetField("currentDpi", Hidden).SetValue(dock, 1.5f);
                    t.GetField("surfaceW", Hidden).SetValue(dock, 456);
                    t.GetField("surfaceH", Hidden).SetValue(dock, 814);
                    t.GetField("hoveredSlotIndex", Hidden).SetValue(dock, 1);
                    for (int i = 0; i < 80; i++) Call(dock, "StepAnimations", 1.0 / 60);
                    double at = left ? 121.0 : 103.0;
                    Call(dock, "RenderAndPresent", at);
                    var layout = EdgeDockWindow.ComputeScaledLayout(456, 814, 1.5f, 3, false, dock.ShowRecallButton, left, 0);
                    var slots = Field<List<EdgeDockSlot>>(dock, "slots");
                    RectangleF card = slots[1].LastHoverCardRect;
                    if (card.IsEmpty || (int)Call(dock, "SteadyHoverIndex") != 1) throw new Exception("未进入单只探头状态");
                    int[] frame = new int[surface.Width * surface.Height];
                    if (frame.Length == 0) throw new Exception("探头画布为空");
                    System.Runtime.InteropServices.Marshal.Copy(surface.Bits, frame, 0, frame.Length);
                    at += 0.37;
                    if (!(bool)Call(dock, "PaintHoverOnly", layout, 1, at))
                        throw new Exception("独立的探头区域仍需整窗重画");
                    int[] update = new int[frame.Length];
                    System.Runtime.InteropServices.Marshal.Copy(surface.Bits, update, 0, update.Length);
                    t.GetField("forceDirty", Hidden).SetValue(dock, true);
                    Call(dock, "RenderAndPresent", at);
                    int[] full = new int[frame.Length];
                    System.Runtime.InteropServices.Marshal.Copy(surface.Bits, full, 0, full.Length);
                    int changes = 0;
                    for (int i = 0; i < full.Length; ++i)
                    {
                        if (frame[i] != update[i]) changes++;
                        if (update[i] != full[i]) throw new Exception("局部更新出现残影或误改相邻伙伴");
                    }
                    if (changes == 0 || slots[1].LastHoverCardRect != card) throw new Exception("探头动画或悬浮卡片位置异常");
                    slots[0].WorkState = PetWorkState.Waiting;
                    if ((int)Call(dock, "SteadyHoverIndex") >= 0) throw new Exception("未恢复其他伙伴的等待动画");
                }
            }
            Console.WriteLine("[PASS] 边缘探头左右两侧逐像素一致，悬浮卡片稳定，其他伙伴工作时恢复完整绘制");
        }

        static void CheckScreenCorners()
        {
            foreach (int size in new[] { 64, 118, 177, 472 })
            foreach (int x in new[] { -1600, -1 })
            {
                double unit = size / CapyRenderer.CanvasWidthUnits;
                double gap = 72 * Math.Max(0.6, unit);
                CapyBrain brain = new CapyBrain();
                brain.Reset(x + (x == -1 ? -gap : gap), -100 + gap, 0);
                BrainInput input = new BrainInput
                {
                    MouseX = x, MouseY = -100, BoundsLeft = -1600, BoundsTop = -100,
                    BoundsWidth = 1600, BoundsHeight = 960, UnitPixels = unit,
                    FollowMode = PetFollowMode.FollowMouse, Dt = 1.0 / 60
                };
                BrainOutput last = new BrainOutput();
                for (int i = 0; i < 600; i++)
                {
                    input.Time += input.Dt;
                    last = brain.Step(input);
                }
                if (last.StateName == "walk" || last.StateName == "charge" || Field<double>(brain, "stillSeconds") < 0.4)
                    throw new Exception("指针停在屏幕上角后，桌宠仍在原地追逐");
                double start = last.PosX;
                input.MouseX = -800;
                input.MouseY = 600;
                for (int i = 0; i < 240; i++) { input.Time += input.Dt; last = brain.Step(input); }
                if (Math.Abs(start - last.PosX) < 40) throw new Exception("离开屏幕上角后未恢复跟随");
            }

            using (EdgeDockWindow dock = new EdgeDockWindow())
            {
                dock.SetBossHidden(true);
                List<EdgeDockSlot> entries = new List<EdgeDockSlot> { new EdgeDockSlot { BotId = "a", Name = "测试" } };
                dock.SetSlots(entries);
                List<EdgeDockSlot> slots = Field<List<EdgeDockSlot>>(dock, "slots");
                EdgeDockSlot original = slots[0];
                dock.SetSlots(entries);
                if (slots[0] != original) throw new Exception("相同的贴边信息不应重建画面");
                entries[0].WorkState = PetWorkState.Waiting;
                entries[0].Role = "测试变更";
                dock.SetSlots(entries);
                if (slots[0].WorkState != PetWorkState.Waiting || slots[0].Role != "测试变更")
                    throw new Exception("贴边助手的最新状态未生效");
            }
            Console.WriteLine("[PASS] 屏幕上角停止和重新跟随、贴边重复刷新与状态变化");
        }

        static void CheckDirectReply()
        {
            const string partial = "data: {\"choices\":[{\"delta\":{\"content\":\"先核对\"}}]}\n\n";
            const string stop = "data: {\"choices\":[{\"delta\":{\"content\":\"正文\"},\"finish_reason\":\"stop\"}]}\n\n";
            string text = "";
            string reply = AiClient.ReadChatReply(new StringReader(partial + stop + "data: [DONE]\n"), true,
                new AiClient.RequestHandle(), delegate(string piece) { text += piece; });
            if (reply != "先核对正文" || text != reply) throw new Exception("直连模型分段正文不完整");
            foreach (string invalid in new[] { partial, partial + "data: {\"error\":{\"message\":\"error\"}}\n",
                partial + stop.Replace("stop", "length"), "data: [DONE]\n", "{\"error\":{\"message\":\"error\"}}",
                "{\"choices\":[{\"message\":{\"content\":\"\"}}]}" })
            {
                try { AiClient.ReadChatReply(new StringReader(invalid), invalid.StartsWith("data:"), new AiClient.RequestHandle(), null); }
                catch (InvalidDataException) { continue; }
                throw new Exception("无效或中断的直连回复被当作成功");
            }
            AiClient.RequestHandle cancelled = new AiClient.RequestHandle();
            cancelled.Cancel();
            if (AiClient.ReadChatReply(new StringReader(partial + stop), true, cancelled, null).Length != 0)
                throw new Exception("已取消的请求仍在写入回复");
            Console.WriteLine("[PASS] 直连模型连续输出、空回复、异常、中断、上限与取消");
        }

        static T LayoutField<T>(object item, string name)
        {
            return (T)item.GetType().GetField(name).GetValue(item);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        static extern IntPtr ScrollReply(IntPtr hwnd, int message, IntPtr horizontal, IntPtr vertical);

        static void CheckChatDates(StudioWindow sw, List<AssistantMessageView> messages)
        {
            int language = I18n.English ? 1 : 0;
            try
            {
                messages.Clear();
                I18n.Use(0);
                DateTime start = new DateTime(2014, 4, 8, 23, 59, 0, DateTimeKind.Local);
                for (int i = 0; i < 3; i++)
                {
                    messages.Add(new AssistantMessageView
                    {
                        Id = "date-" + i, Role = "assistant", Text = "正文",
                        CreatedAt = start.AddMinutes(i).ToUniversalTime().ToString("o")
                    });
                }
                Call(sw, "RebuildChatLayouts");
                IList layouts = Field<IList>(sw, "chatLayouts");
                messages[2].Text += "更新";
                Call(sw, "RebuildChatLayouts");
                if (sw.LastChatLayoutReusedCount != 2 ||
                    LayoutField<string>(layouts[0], "DateDividerText") != "04月08日" ||
                    LayoutField<string>(layouts[1], "DateDividerText") != "04月09日" ||
                    LayoutField<string>(layouts[2], "DateDividerText") != "" ||
                    LayoutField<string>(layouts[2], "ShortTime") != start.AddMinutes(2).ToString("HH:mm"))
                    throw new Exception("连续回复跨过本地午夜后，日期、时间或复用范围不正确");

                messages.RemoveAt(1);
                messages.Insert(1, new AssistantMessageView { Id = "clock", CreatedAt = "09:30", Text = "插入" });
                Call(sw, "RebuildChatLayouts");
                if (LayoutField<string>(layouts[1], "ShortTime") != "09:30" ||
                    LayoutField<string>(layouts[1], "DateDividerText") != "" ||
                    LayoutField<string>(layouts[2], "DateDividerText") != "04月09日")
                    throw new Exception("替换跨日首条消息后没有正确移动日期分隔线");

                I18n.Use(1);
                Call(sw, "RebuildChatLayouts");
                if (LayoutField<string>(layouts[2], "DateDividerText") != "Apr 9")
                    throw new Exception("切换语言后仍沿用旧语言的日期");
            }
            finally
            {
                I18n.Use(language);
                messages.Clear();
                Call(sw, "RebuildChatLayouts");
            }
        }

        static void CheckReplyWindows()
        {
            using (ReminderEngine reminders = new ReminderEngine())
            using (AudioEngine audio = new AudioEngine(true))
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (StudioWindow sw = new StudioWindow(new UserSettings(), new PetLibrary(), audio, reminders, icon))
            using (AiPopupWindow quick = new AiPopupWindow(new UserSettings(), reminders, new ClipboardManager(), icon))
            {
                sw.ShowAndFocus();
                Application.DoEvents();
                string cid = Field<string>(sw, "selectedConvId");
                var msgs = (List<AssistantMessageView>)Call(sw, "GetCurrentChatMessages");
                CheckChatDates(sw, msgs);
                var m = new AssistantMessageView { Id = "sample", ConversationId = cid, Text = new string('字', 38400) };
                msgs.Add(m);
                Call(sw, "RebuildChatLayouts");
                IList layouts = Field<IList>(sw, "chatLayouts");
                object firstBlock = LayoutField<IList>(layouts[0], "MdBlocks")[0];
                object firstRow = LayoutField<IList>(firstBlock, "Runs")[0];
                m.Text += "末尾";
                Call(sw, "RebuildChatLayouts");
                object block = LayoutField<IList>(layouts[0], "MdBlocks")[0];
                IList rows = LayoutField<IList>(block, "Runs");
                StringBuilder display = new StringBuilder();
                foreach (object row in rows) display.Append(LayoutField<string>(row, "Text"));
                if (rows[0] != firstRow || display.ToString() != m.Text)
                    throw new Exception("追加长文本后没有复用已有行或显示的内容不完整");

                string path = new string('A', 380) + ".txt";
                m.Text = "请核对 `" + path + "`";
                Call(sw, "RebuildChatLayouts");
                block = LayoutField<IList>(layouts[0], "MdBlocks")[0];
                Rectangle area = LayoutField<Rectangle>(layouts[0], "TextRect");
                display.Length = 0;
                foreach (object run in LayoutField<IList>(block, "Runs"))
                {
                    if (LayoutField<object>(run, "Kind").ToString() != "InlineCode") continue;
                    if (LayoutField<float>(run, "X") + LayoutField<float>(run, "W") > area.Width + 1)
                        throw new Exception("行内文件名越过了对话框");
                    display.Append(LayoutField<string>(run, "Text"));
                }
                if (display.ToString() != path) throw new Exception("行内文件名在换行时丢字");
                m.HasWarning = true;
                Call(sw, "RebuildChatLayouts");
                if (LayoutField<Rectangle>(layouts[0], "StatusRect").IsEmpty)
                    throw new Exception("文本未变时没有显示新增的核对提示");
                sw.Hide();
                typeof(StudioWindow).GetField("chatLoading", Hidden).SetValue(sw, true);
                var latest = new AssistantMessageView { Id = "sample", ConversationId = cid, Text = "最新回复" };
                Call(sw, "OnHiveMessageUpdated", latest);
                Call(sw, "OnHiveMessageUpdated", new AssistantMessageView { Id = "extra", ConversationId = cid, Text = "第二段" });
                var snapshot = new List<AssistantMessageView> { m };
                Call(sw, "MergeLiveHistory", cid, snapshot);
                if (snapshot.Count != 2 || snapshot[0] != latest || snapshot[1].Text != "第二段" ||
                    !Field<bool>(sw, "chatStreamDirty") || Field<System.Windows.Forms.Timer>(sw, "animTimer").Enabled)
                    throw new Exception("延迟到达的历史记录覆盖新回复，或后台仍持续刷新");

                quick.OpenFresh();
                Call(quick, "AppendTranscript", "助手", new string('字', 2900));
                TextBox box = Field<TextBox>(quick, "outputBox");
                box.Select(box.TextLength, 0);
                box.ScrollToCaret();
                ScrollReply(box.Handle, 0x00B6, IntPtr.Zero, new IntPtr(-1));
                int scrolled = (int)Call(quick, "FirstReplyLine");
                Call(quick, "SetOutputText", box.Text + "\r\n下一行", true);
                if (scrolled <= 0 || scrolled != (int)Call(quick, "FirstReplyLine"))
                    throw new Exception("只向上滚动一行时被新回复拉回底部");
                box.Select(0, 2);
                box.ScrollToCaret();
                int first = (int)Call(quick, "FirstReplyLine");
                Call(quick, "SetOutputText", box.Text + "继续输出", true);
                if (box.SelectedText != "助手" || (int)Call(quick, "FirstReplyLine") != first ||
                    !box.Text.EndsWith("继续输出") || box.ScrollBars != ScrollBars.Vertical)
                    throw new Exception("连续回复时阅读位置、选择或末尾内容异常");
                var entries = new List<TactileMenuItem> { TactileMenuItem.Action("切换助手", delegate { }) };
                TactilePopupMenu menu = TactilePopupMenu.ShowAt(quick, quick.Location, entries, WarmPalette.Default);
                try
                {
                    sw.ReleaseCachedResources();
                    if (menu == null || menu.IsDisposed || !menu.Visible)
                        throw new Exception("收起工作台后的资源清理关闭了另一个窗口的菜单");
                }
                finally { TactilePopupMenu.CloseActive(); }
                quick.Hide();
            }
            Console.WriteLine("[PASS] 超长对话、文件名换行、核对提示、历史更新、收起、阅读位置与菜单");
        }
    }
}
