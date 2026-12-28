using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        internal static unsafe void FollowSurfaceBounds()
        {
            foreach (int size in new[] { 212, 354, 531 })
            using (LayeredDibSurface dib = new LayeredDibSurface())
            using (CapyRenderer renderer = new CapyRenderer(size))
            {
                if (!dib.EnsureSize(size, size)) throw new Exception("无法创建跟随画布");
                Rectangle full = new Rectangle(0, 0, size, size);
                int reduced = 0;
                foreach (PetSpec pet in PetSpec.BuiltIn)
                foreach (CapyPose pose in new[] { CapyMoves.Idle(0.2), CapyMoves.Locomotion(0.7, 2, 6),
                    CapyMoves.Sit(1.1, false), CapyMoves.Pounce(0.6), CapyMoves.Dance(0.4),
                    CapyMoves.Sleep(0.8, 0.2), CapyMoves.HugMelon(1.5), CapyMoves.Nuzzle(0.4, 3, 0, 1) })
                {
                    renderer.RenderDirect(dib.Bits, dib.Graphics, pose, pet);
                    Rectangle area = dib.FollowRegion(renderer.PaintedBounds(pose));
                    if (!full.Contains(area) || (size < 300 && area != full)) throw new Exception("提交区域越界");
                    if (area == full) continue;
                    reduced++;
                    int* pixels = (int*)dib.Bits;
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        if (pixels[y * size + x] != 0 && !area.Contains(x, y))
                            throw new Exception("跟随时丢失了像素 " + pet.Id + " " + x + "," + y);
                }
                if (size >= 300 && reduced < PetSpec.BuiltIn.Length)
                    throw new Exception("普通跟随帧仍在提交整张画布");
            }
        }

        // 边缘多个助手共用绘制器。每个槽位的位图可以保留，上一只的像素和气泡不能保留。
        static unsafe void CheckSharedRenderer()
        {
            const int size = 173;
            const PixelFormat format = PixelFormat.Format32bppPArgb;
            using (var reference = new CapyRenderer(size))
            using (var shared = new CapyRenderer(size))
            using (var direct = new LayeredDibSurface())
            using (var a = new Bitmap(size, size, format))
            using (var b = new Bitmap(size, size, format))
            {
                direct.EnsureSize(size, size);
                var bounds = new Rectangle(0, 0, size, size);
                var sprite = PetSpec.FromSpriteImage("测试", "", "", "");
                int i = 0;
                foreach (var pet in PetSpec.BuiltIn)
                foreach (var pose in new[] { CapyMoves.Dance(.3), CapyMoves.Nuzzle(.5, 1, 0, 2),
                    CapyMoves.HugMelon(1), CapyMoves.Sleep(.3, 0), CapyMoves.Idle(.2) })
                {
                    if (i % 7 == 0) shared.Render(pose, sprite);
                    if (i % 11 == 0) shared.RenderDirect(direct.Bits, direct.Graphics, pose, pet);
                    Bitmap slot = i++ % 4 < 2 ? a : b;
                    shared.RenderInto(slot, pose, pet);
                    reference.InvalidateFullSurface();
                    reference.RenderDirect(direct.Bits, direct.Graphics, pose, pet);
                    BitmapData data = slot.LockBits(bounds, ImageLockMode.ReadOnly, format);
                    try
                    {
                        int* actual = (int*)data.Scan0;
                        int* expected = (int*)direct.Bits;
                        for (int j = 0; j < size * size; j++)
                            if (actual[j] != expected[j]) throw new Exception("切换造型或位图后出现残影 " + pet.Id);
                    }
                    finally { slot.UnlockBits(data); }
                }
            }
        }

        internal static void PreferenceClip()
        {
            // 模拟滚动一段后只更新中间一块。长页面的图形坐标要保持不变，周围不得擦黑。
            Type type = typeof(StudioWindow).GetField("prefsCanvas", Hidden).FieldType;
            using (Panel page = (Panel)Activator.CreateInstance(type, true))
            using (Bitmap result = new Bitmap(160, 900))
            using (Graphics g = Graphics.FromImage(result))
            {
                page.Size = result.Size;
                Rectangle area = new Rectangle(25, 651, 74, 90);
                // 模拟刚画过更宽的弹窗。全局复用的缓冲区可能比本次的更新区域大。
                using (BufferedGraphics previous = BufferedGraphicsManager.Current.Allocate(g, new Rectangle(0, 0, 270, 100)))
                    previous.Graphics.Clear(Color.Silver);
                RectangleF painted = RectangleF.Empty;
                page.Paint += delegate(object sender, PaintEventArgs e)
                {
                    painted = e.Graphics.VisibleClipBounds;
                    e.Graphics.FillRectangle(Brushes.White, page.ClientRectangle);
                    e.Graphics.FillRectangle(Brushes.Sienna, area.Left + 5, area.Top + 4, 6, 6);
                };
                g.Clear(Color.AliceBlue);
                using (PaintEventArgs args = new PaintEventArgs(g, area)) Call(page, "OnPaint", args);
                if (Rectangle.Round(painted) != area ||
                    result.GetPixel(area.Left + 6, area.Top + 6).ToArgb() != Color.Sienna.ToArgb() ||
                    result.GetPixel(area.Right - 1, area.Bottom - 1).ToArgb() != Color.White.ToArgb() ||
                    result.GetPixel(area.Right, area.Bottom).ToArgb() != Color.AliceBlue.ToArgb())
                    throw new Exception("偏好页缓冲越界或滚动坐标错位 " + painted);
            }
        }

        // 收起的窗口应保持静默，重开时第一帧就要使用最新的隐身状态。
        static void CheckCaptureVisibility(FramedToolWindow window)
        {
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(-24000, -24000);
            window.TopMost = false;
            bool requested = true, applied = false, wrongOnShow = false;
            int writes = 0, shows = 0;
            window.CaptureProtectionRequested += delegate(Form target)
            {
                if (target != window || !target.IsHandleCreated) throw new Exception("隐身设置缺少有效窗口");
                applied = requested;
                writes++;
            };
            window.VisibleChanged += delegate
            {
                if (!window.Visible) return;
                shows++;
                if (applied != requested) wrongOnShow = true;
            };

            window.RefreshCaptureProtection();
            if (writes != 0) throw new Exception("未打开的窗口不应写入隐身状态");
            window.Show();
            foreach (bool next in new[] { false, true })
            {
                int before = writes;
                window.Hide();
                requested = next;
                window.RefreshCaptureProtection();
                if (window.Visible || writes != before) throw new Exception("收起后仍在更新窗口的截图保护");
                window.Show();
                if (applied != requested) throw new Exception("重开窗口时未同步隐身开关");
            }
            if (shows != 3 || wrongOnShow) throw new Exception("窗口显示时仍沿用旧的隐身设置");
            requested = false;
            window.RefreshCaptureProtection();
            if (applied) throw new Exception("可见窗口未及时关闭截图保护");
            window.Hide();
        }

        static void CheckCaptureToggle()
        {
            var settings = new UserSettings { ThemeMode = 2, StealthCapture = true };
            var history = new ClipboardManager();
            using (var reminders = new ReminderEngine())
            using (var audio = new AudioEngine(true))
            using (var icon = DesktopPet.CreateCapybaraIcon())
            using (var studio = new StudioWindow(settings, new PetLibrary(), audio, reminders, icon))
            using (var quick = new AiPopupWindow(settings, reminders, history, icon))
            using (var clips = new ClipboardWindow(history, icon))
            {
                CheckCaptureVisibility(studio);
                CheckCaptureVisibility(quick);
                CheckCaptureVisibility(clips);

                studio.Show();
                studio.SelectTab(3);
                studio.SetPrefsAdvancedExpanded(true);
                int toggles = 0, fullRefreshes = 0;
                studio.StealthCaptureChanged += delegate { toggles++; };
                studio.SettingsChanged += delegate { fullRefreshes++; };
                Rectangle row = Field<Rectangle>(studio, "rStealthChk");
                Control page = Field<Control>(studio, "prefsCanvas");
                foreach (bool expected in new[] { false, true })
                {
                    Call(studio, "OnPrefsCanvasMouseDown", page, new MouseEventArgs(MouseButtons.Left,
                        1, row.Right - 14, row.Top + row.Height / 2, 0));
                    if (settings.StealthCapture != expected) throw new Exception("偏好页隐身开关与设置不一致");
                }
                if (toggles != 2 || fullRefreshes != 0) throw new Exception("切换截图隐身不应重新应用整套配置");
            }
        }

        static void CheckAnimatedSurfaces()
        {
            CheckCaptureToggle();
            FollowSurfaceBounds();
            CheckSharedRenderer();
            PreferenceClip();
            using (var reminders = new ReminderEngine())
            using (var audio = new AudioEngine(true))
            using (var icon = DesktopPet.CreateCapybaraIcon())
            using (var form = new StudioWindow(new UserSettings { ThemeMode = 2 }, new PetLibrary(), audio, reminders, icon))
            {
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
                using (var page = new Bitmap((int)(1050 * scale), (int)(680 * scale)))
                {
                    form.RenderSnapshotToBitmap(page, false, scale, 1);
                    Rectangle card = Field<Rectangle>(form, "rMarketOfficialCard");
                    Rectangle list = Field<Rectangle>(form, "rMarketOfficialViewport");
                    int row = Field<int>(form, "officialRowHeight");
                    if (row <= 0 || list.Height % row != 0 || !card.Contains(list))
                        throw new Exception("市场列表未按完整行排布");

                    // 局部刷新前缓冲区是黑色。比较四周实际像素，整页快照会漏掉黑框。
                    using (var part = new Bitmap(card.Width, card.Height))
                    {
                        using (var g = Graphics.FromImage(part))
                        {
                            g.Clear(Color.Black);
                            g.TranslateTransform(-card.X, -card.Y);
                            g.SetClip(card);
                            Call(form, "PaintWindow", g, new Rectangle(Point.Empty, page.Size), card, false);
                        }
                        for (int x = 0; x < part.Width; x += 7)
                        {
                            CheckEdgePixel(page, part, card, x, 0);
                            CheckEdgePixel(page, part, card, x, part.Height - 1);
                        }
                        for (int y = 0; y < part.Height; y += 7)
                        {
                            CheckEdgePixel(page, part, card, 0, y);
                            CheckEdgePixel(page, part, card, part.Width - 1, y);
                        }
                    }
                    form.RenderSnapshotToBitmap(page, false, scale, 2);
                    form.SelectDressSubView(1);
                    CheckActionHitAfterScroll(form);
                    for (int filter = 0; filter < 3; filter++)
                    {
                        typeof(StudioWindow).GetField("actionFilter", Hidden).SetValue(form, filter);
                        var filtered = PetActionCatalog.Filter(filter);
                        if (!filtered.IsReadOnly || !object.ReferenceEquals(filtered, PetActionCatalog.Filter(filter)))
                            throw new Exception("动作列表未复用只读的筛选结果");
                        var actions = new System.Collections.Generic.List<PetActionItem>(filtered);
                        string previous = "";
                        for (int i = 0; i < 16; i++)
                        {
                            Call(form, "TriggerRandomActionDemo");
                            string current = Field<string>(form, "activeActionKey");
                            int index = actions.FindIndex(delegate(PetActionItem item) { return item.Key == current; });
                            var scroll = Field<TactileScrollState>(form, "dressActionsScroll");
                            int pitch = scroll.ContentHeight / ((actions.Count + 1) / 2);
                            int top = index / 2 * pitch;
                            if (index < 0 || previous == current || Field<string>(form, "queuedDemo") != current ||
                                pitch < 1 || top < scroll.TargetOffset || top + pitch > scroll.TargetOffset + scroll.ViewportHeight)
                                throw new Exception("随机动作、预览、高亮或当前筛选不一致");
                            previous = current;
                        }
                    }
                }
            }
            var rows = new TactileScrollState();
            rows.SetRowMetrics(321, 1712, new Rectangle(8, 0, 12, 321), 107);
            for (int i = 0; i < 4; i++) rows.OnWheel(-30);
            for (int i = 0; i < 35; i++) rows.StepSmooth(0.016);
            if (rows.OffsetPx != 107 || !rows.IsRowAligned) throw new Exception("高精度滚轮一格应停在下一行");
            rows.OnWheel(-6000);
            for (int i = 0; i < 50; i++) rows.StepSmooth(0.016);
            if (rows.OffsetPx != 1391 || !rows.IsRowAligned) throw new Exception("末行应完整显示");
            rows.SetRowMetrics(300, 1600, new Rectangle(8, 0, 12, 300), 100);
            if (rows.OffsetPx != 1300) throw new Exception("缩放时应保留当前行");
            Console.WriteLine("[PASS] 四种缩放下的局部重绘、滚轮停靠与动作预览同步");
        }

        static void CheckActionHitAfterScroll(StudioWindow form)
        {
            typeof(StudioWindow).GetField("actionFilter", Hidden).SetValue(form, 0);
            var scroll = Field<TactileScrollState>(form, "dressActionsScroll");
            var viewport = Field<Rectangle>(form, "rActionGridViewport");
            var actions = PetActionCatalog.Filter(0);
            Call(form, "RevealAction", actions[0].Key);
            int pitch = scroll.ContentHeight / ((actions.Count + 1) / 2);
            int y = viewport.Top + pitch / 2;
            Point left = new Point(viewport.Left + viewport.Width / 4, y);
            Point gap = new Point(viewport.Left + viewport.Width / 2, y);
            Point right = new Point(viewport.Right - viewport.Width / 4, y);
            scroll.SetOffsetImmediate(0);
            if ((int)Call(form, "HitTestHover", left) != 3500 ||
                (int)Call(form, "HitTestHover", right) != 3501 ||
                (int)Call(form, "HitTestHover", gap) != -1)
                throw new Exception("动作列表卡片或间隙的点击区域偏移");
            if (scroll.MaxOffset < pitch) throw new Exception("测试窗口应可以滚动一整行");
            Call(form, "UpdateStudioHover", left, false, false);
            scroll.SetOffsetImmediate(pitch);
            Call(form, "UpdateStudioHover", left, false, true);
            if (Field<int>(form, "hoveredId") != 3502 || (int)Call(form, "HitTestHover", right) != 3503)
                throw new Exception("滚动后动作列表的高亮或点击目标停在原来一行");
            scroll.SetOffsetImmediate(0);
            Call(form, "UpdateStudioHover", gap, false, true);
        }

        static void CheckEdgePixel(Bitmap page, Bitmap part, Rectangle r, int x, int y)
        {
            Color a = page.GetPixel(r.X + x, r.Y + y), b = part.GetPixel(x, y);
            // 不同的 GDI+ 光栅化原点允许少量舍入误差。
            if (a.R - b.R > 18 || a.G - b.G > 18 || a.B - b.B > 18)
                throw new Exception("滚动后出现黑色直角边线 " + x + ", " + y);
        }

        // 同一条路程调整桌宠大小后不应更快，长帧只能补一小段路。
        static void CheckDockPace()
        {
            foreach (int length in new[] { 140, 768, 1536 })
            {
                double previous = 0;
                foreach (float scale in new[] { 1f, 1.5f, 2.5f })
                foreach (int adjust in new[] { -50, 0, 50 })
                {
                    var runner = new CapyBrain();
                    runner.Reset(50, 275, 0);
                    BrainInput trip = new BrainInput { UnitPixels = EdgeDockWindow.PetDrawSize(scale, float.MaxValue, adjust) / CapyRenderer.CanvasWidthUnits,
                        ScreenScale = scale, BoundsWidth = 1920 * scale, BoundsHeight = 1080, MouseX = 50, MouseY = 275, Dt = 1.0 / 60,
                        FollowMode = PetFollowMode.FollowMouse, ScurryToEdge = true, EdgeTargetX = 50 + length * scale, EdgeTargetY = 275 };
                    double priorX = 50, maxStep = 0;
                    bool finished = false;
                    for (int frame = 1; frame <= 285; frame++)
                    {
                        trip.Time = frame * trip.Dt;
                        BrainOutput state = runner.Step(trip);
                        if (state.PosX < priorX || state.PosX > trip.EdgeTargetX + 0.01 || state.RecommendedFps < 55)
                            throw new Exception("回边缘时方向或帧率异常");
                        maxStep = Math.Max(maxStep, state.PosX - priorX);
                        priorX = state.PosX;
                        if (state.ArrivedAtEdge) { finished = true; break; }
                    }
                    double low = length == 140 ? 0.8 : length == 768 ? 1.5 : 2.2;
                    double high = length == 140 ? 1.25 : length == 768 ? 2.1 : 3.1;
                    if (!finished || Math.Abs(priorX - trip.EdgeTargetX) > .01 || trip.Time < low || trip.Time > high || maxStep > 17 * scale)
                        throw new Exception("桌宠回边缘步速或落点异常 " + length + " px / " + trip.Time + " s");
                    if (previous > 0 && Math.Abs(previous - trip.Time) > 0.02)
                        throw new Exception("桌宠大小不应改变跑回边缘所用的时间");
                    previous = trip.Time;
                }
            }
        }

        static void CheckCursorRecall()
        {
            // 从同一位置对照原有跟随。起步、转弯和长距离速度都应逐帧相同。
            foreach (float scale in new[] { 1f, 1.5f, 2.5f })
            {
                var follow = new CapyBrain();
                var called = new CapyBrain();
                follow.Reset(360, 540, 0);
                called.BeginRecall(360, 540, 0, CapyMoves.EdgePeek(0, PetWorkState.None, 0, 0, 0, true));
                BrainInput route = new BrainInput { UnitPixels = scale, ScreenScale = scale,
                    BoundsWidth = 3840, BoundsHeight = 2160, MouseX = 2600, MouseY = 540,
                    FollowMode = PetFollowMode.FollowMouse, Dt = 1.0 / 60 };
                for (int frame = 1; frame <= 180; frame++)
                {
                    route.Time = route.Dt * frame;
                    if (frame == 80) route.MouseY = 1160;
                    BrainOutput usual = follow.Step(route);
                    route.ReminderText = frame == 1 ? "继续跟着你啦!" : null;
                    BrainOutput actual = called.Step(route);
                    route.ReminderText = null;
                    if (Math.Abs(actual.PosX - usual.PosX) > 0.01 || Math.Abs(actual.PosY - usual.PosY) > 0.01)
                        throw new Exception("召唤改变了原有跟随速度，帧 " + frame + " / " + actual.PosX + " / " + usual.PosX);
                }
            }

            foreach (bool left in new[] { false, true })
            foreach (float scale in new[] { 1f, 1.5f, 2.5f })
            foreach (int adjust in new[] { -50, 0, 50 })
            foreach (int path in new[] { 0, 1, 2, 3 })
            {
                double unit = Math.Max(0.6, EdgeDockWindow.PetDrawSize(scale, float.MaxValue, adjust) / CapyRenderer.CanvasWidthUnits);
                double x = left ? -1920 * scale - 27 * unit : 27 * unit;
                double y = 340 * scale;
                var runner = new CapyBrain();
                var peek = CapyMoves.EdgePeek(0, PetWorkState.None, 0, 0, 0.7, left);
                runner.BeginRecall(x, y, 0, peek);
                var input = new BrainInput
                {
                    UnitPixels = unit, ScreenScale = scale, BoundsLeft = -1920 * scale,
                    BoundsWidth = 1920 * scale, BoundsHeight = 1080 * scale,
                    MouseX = path == 0 || path == 3 ? -960 * scale : (left ? -1918 : -2) * scale,
                    MouseY = path == 2 ? 2 * scale : y, FollowMode = PetFollowMode.FollowMouse,
                    ReminderText = "继续跟着你啦!"
                };
                BrainOutput frame = new BrainOutput();
                double oldX = x, oldY = y;
                for (int i = 0; i < 960; i++)
                {
                    if (path == 3 && i < 35)
                    {
                        input.MouseX += (left ? -6 : 6) * scale;
                        input.MouseY += 10 * scale;
                    }
                    input.Dt = path == 3 && i == 11 ? 0.32 : 1.0 / 60;
                    input.Time += input.Dt;
                    frame = runner.Step(input);
                    input.ReminderText = null;
                    double dx = frame.PosX - oldX, dy = frame.PosY - oldY;
                    double step = Math.Sqrt(dx * dx + dy * dy);
                    if (i == 0 && (dx * (left ? 1 : -1) <= 0 || !frame.Pose.EdgePeekMode || Math.Abs(frame.Pose.Roll - peek.Roll) > 0.10))
                        throw new Exception("召唤首帧没有沿用边缘姿势，或没有向内迈步");
                    if (double.IsNaN(step) || step > 250.0 * Math.Min(input.Dt, 0.08) + 0.01 ||
                        frame.ArrivedAtEdge || frame.StateName == "juggle" || frame.RecommendedFps < 55)
                        throw new Exception("召唤出现跳帧、原地表演或错误停靠");
                    oldX = frame.PosX; oldY = frame.PosY;
                    if (!runner.Recalling) break;
                }
                double gapX = frame.PosX - input.MouseX, gapY = frame.PosY - input.MouseY;
                double distance = Math.Sqrt(gapX * gapX + gapY * gapY);
                if (runner.Recalling || distance < 41 * unit || distance > 73 * unit ||
                    frame.PosX <= input.BoundsLeft || frame.PosX >= 0 || frame.PosY < 0)
                    throw new Exception("召唤未停到鼠标旁 " + path + " / " + distance + " / " + unit);
                if (path == 0 && (input.Time < 3.2 * scale || input.Time > 6.5 * scale))
                    throw new Exception("召唤用时与原有跟随速度不符 " + input.Time);
                input.MouseX = -900 * scale;
                input.MouseY = 900 * scale;
                for (int j = 0; j < 10; j++) { input.Time += input.Dt; frame = runner.Step(input); }
                if (Math.Abs(frame.PosY - oldY) < 1 && Math.Abs(frame.PosX - oldX) < 1)
                    throw new Exception("召唤后没有恢复跟随");
            }
        }

        static void CheckPetInteractions()
        {
            CheckDockPace();
            CheckCursorRecall();
            Rectangle screen = new Rectangle(-1920, 0, 1920, 1080);
            if (!DesktopPet.CoversMonitor(screen, screen, 0x80000000) ||
                DesktopPet.CoversMonitor(new Rectangle(-1920, 0, 1920, 1040), screen, 0) ||
                DesktopPet.CoversMonitor(Rectangle.Inflate(screen, 8, 8), screen, 0x00c00000))
                throw new Exception("全屏判定误伤普通最大化窗口或未识别副屏");

            PetGrip grip = new PetGrip();
            for (int i = 0; i < 14; i++) grip.Step(1.0 / 60, true, false, 0);
            if (grip.Ready < 0.99 || grip.Lift != 0) throw new Exception("只按 Alt 不应提起宠物");
            for (int i = 0; i < 18; i++) grip.Step(1.0 / 60, true, true, 5);
            CapyPose mid = CapyMoves.Idle(1);
            grip.Apply(ref mid, 1);
            if (mid.CarryLevel < 0.99 || mid.Offset.Y < 8 || Math.Abs(mid.FootFL.Y - mid.FootFR.Y) < 1)
                throw new Exception("抓起时应交替蹬腿");
            for (int i = 0; i < 30; i++) grip.Step(1.0 / 60, false, false, 0);
            if (grip.Active || grip.Moving) throw new Exception("松开后仍在播放抓取动画");

            var brain = new CapyBrain();
            brain.Reset(200, 180, 0);
            BrainInput input = new BrainInput { UnitPixels = 1, BoundsWidth = 5760, BoundsHeight = 1080,
                MouseX = 260, MouseY = 175, FollowMode = PetFollowMode.StayPut, Dt = 1.0 / 60, DemoAction = "walk" };
            for (int i = 1; i <= 185; i++)
            {
                input.Time += input.Dt;
                BrainOutput frame = brain.Step(input);
                input.DemoAction = null;
                if (i <= 90 && frame.StateName != "walk") throw new Exception("散步预览过早停止");
                if (i == 185 && frame.StateName == "walk") throw new Exception("散步预览未停止");
            }
            input.ScurryToEdge = true;
            input.EdgeTargetX = 5700;
            input.EdgeTargetY = 650;
            double oldX = 200;
            bool arrived = false;
            for (int i = 0; i < 320; i++)
            {
                input.Dt = i == 75 ? 0.32 : 1.0 / 60;
                input.Time += input.Dt;
                BrainOutput frame = brain.Step(input);
                if (frame.PosX < oldX - 1 || frame.PosX - oldX > 100)
                    throw new Exception("跨屏跑动出现倒退或跳帧");
                oldX = frame.PosX;
                if (frame.ArrivedAtEdge) { arrived = true; break; }
            }
            if (!arrived || Math.Abs(oldX - input.EdgeTargetX) > 1)
                throw new Exception("未连续跑到边缘");
            Console.WriteLine("[PASS] 全屏、提起、落地、召唤追踪、散步与跨屏运动");
        }
    }
}
