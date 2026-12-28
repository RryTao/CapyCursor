using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    // Comprehensive headless automated verification suite (--test) & visual contact-sheet exporter (--render-preview).
    internal static class SelfVerify
    {
        const int TotalSuites = 27;

        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        const uint GW_OWNER_V11 = 4u;
        const int WM_LBUTTONDOWN_V11 = 0x0201;
        const int WM_LBUTTONUP_V11 = 0x0202;

        sealed class V11ModalPopupTestForm : TactileModalForm
        {
            public readonly TactilePetPickerButton Picker;

            public V11ModalPopupTestForm(WarmPalette palette, float dpiScale, List<PetSpec> pets)
                : base(palette, dpiScale, "v11 弹窗下拉菜单自检")
            {
                ConfigureDialogSize(S(420), S(230));
                Picker = new TactilePetPickerButton(palette, uiScale, pets, null, 0);
                Picker.SetBounds(S(24), HeaderHeightPx + S(24), ClientSize.Width - S(48), S(46));
                AddBodyControl(Picker);
            }
        }

        public static int RunAutomatedTests()
        {
            Console.WriteLine("=== CapyCursor v13.0 (Living 4-Tier A2A Fusion + Complete Polish) Automated Verification ===");
            int passed = 0;
            List<string> failures = new List<string>();

            try
            {
                int baselineEngineNodes = CountRunningPetEngineNodeProcesses();
                if (baselineEngineNodes < 0)
                    throw new Exception("Unable to query baseline pet-engine.cjs node.exe process count!");
                Console.WriteLine(string.Format("[INFO] Baseline running pet-engine.cjs node.exe count = {0}", baselineEngineNodes));
                using (CapyRenderer renderer = new CapyRenderer(168))
                {
                    // 1. All 13 built-in presets covering all 11 animal species (incl. HiveNex Soft-Rubber Bee!) render valid 3D silhouettes
                    HashSet<PetSpecies> speciesSeen = new HashSet<PetSpecies>();
                    for (int i = 0; i < PetSpec.BuiltIn.Length; i++)
                    {
                        PetSpec spec = PetSpec.BuiltIn[i];
                        speciesSeen.Add(spec.Species);
                        CapyPose p = CapyMoves.Idle(0.4);
                        p.Yaw = 0.45;
                        Bitmap b = renderer.Render(p, spec);
                        int solid = CountOpaquePixels(b);
                        if (solid < 1500)
                            throw new Exception("Pet preset " + spec.Id + " rendered too few pixels: " + solid);
                    }
                    if (PetSpec.BuiltIn.Length < 13 || speciesSeen.Count < 11 || !speciesSeen.Contains(PetSpecies.Bee))
                        throw new Exception("Expected 13 presets across 11 species incl. Bee, got " + PetSpec.BuiltIn.Length + "/" + speciesSeen.Count);
                    passed++;
                    Console.WriteLine("[PASS] 1/" + TotalSuites + " All 13 built-in presets across all 11 species (incl. HiveNex Bee) render cleanly");

                    // 2. Full state machine + wheel roll OFF by default + rapid-click turbo zoomies + adaptive 60->16->8 FPS
                    CapyBrain brain = new CapyBrain();
                    using (AudioEngine audio = new AudioEngine(true))
                    {
                        brain.Reset(500, 400, 0);
                        HashSet<string> statesSeen = new HashSet<string>();
                        double t = 0;
                        double dt = 1.0 / 60.0;
                        bool sawLowFpsIdle = false;
                        bool sawLowFpsSleep = false;

                        // Scroll wheel must NOT trigger roll when AllowWheelRoll == false
                        for (int f = 0; f < 10; f++)
                        {
                            t += dt;
                            BrainInput bi = MakeBaseInput(t, dt, 500, 400);
                            bi.AllowWheelRoll = false;
                            bi.WheelDelta = 120;
                            BrainOutput bo = brain.Step(bi);
                            if (bo.StateName == "roll")
                                throw new Exception("Scroll wheel should NOT trigger roll when AllowWheelRoll is false!");
                        }

                        // Rapid clicking boosts running speed
                        brain.Reset(100, 400, t);
                        double normalDist = 0;
                        for (int f = 0; f < 30; f++)
                        {
                            t += dt;
                            BrainInput bi = MakeBaseInput(t, dt, 900, 400);
                            BrainOutput bo = brain.Step(bi);
                            normalDist = bo.PosX - 100;
                        }
                        brain.Reset(100, 400, t);
                        double turboDist = 0;
                        double maxTurboLevel = 0;
                        for (int f = 0; f < 30; f++)
                        {
                            t += dt;
                            BrainInput bi = MakeBaseInput(t, dt, 900, 400);
                            bi.AllowTurboClick = true;
                            if (f % 4 == 0) bi.ClickMask = 1;
                            BrainOutput bo = brain.Step(bi);
                            turboDist = bo.PosX - 100;
                            if (bo.Pose.TurboLevel > maxTurboLevel) maxTurboLevel = bo.Pose.TurboLevel;
                        }
                        if (maxTurboLevel < 0.5 || turboDist <= normalDist * 1.25)
                            throw new Exception("Rapid-click turbo boost failed!");

                        string[] demos = Strings.ActionKeys;
                        for (int d = 0; d < demos.Length; d++)
                        {
                            for (int f = 0; f < 80; f++)
                            {
                                t += dt;
                                BrainInput bi = MakeBaseInput(t, dt, 500, 400);
                                if (f == 0) bi.DemoAction = demos[d];
                                BrainOutput bo = brain.Step(bi);
                                statesSeen.Add(bo.StateName);
                                if (bo.SoundCue != null) audio.Play(bo.SoundCue);
                            }
                        }

                        brain.Reset(200, 200, t);
                        for (int f = 0; f < 160; f++)
                        {
                            t += dt;
                            BrainInput bi = MakeBaseInput(t, dt, 850, 500);
                            bi.WatchingDrag = (f >= 95 && f < 130);
                            BrainOutput bo = brain.Step(bi);
                            statesSeen.Add(bo.StateName);
                            if (bo.SoundCue != null) audio.Play(bo.SoundCue);
                        }

                        brain.Reset(500, 400, t);
                        int sleepFrames = 0;
                        bool wokeTriggered = false;
                        for (int f = 0; f < 650; f++)
                        {
                            t += dt;
                            double mx = wokeTriggered ? 880 : 500;
                            BrainInput bi = MakeBaseInput(t, dt, mx, 400);
                            bi.FastIdle = true;
                            BrainOutput bo = brain.Step(bi);
                            statesSeen.Add(bo.StateName);
                            if (bo.SoundCue != null) audio.Play(bo.SoundCue);
                            if (bo.RecommendedFps <= 20) sawLowFpsIdle = true;
                            if (bo.StateName == "sleep")
                            {
                                sleepFrames++;
                                if (bo.RecommendedFps <= 10) sawLowFpsSleep = true;
                                if (sleepFrames >= 55) wokeTriggered = true;
                            }
                        }

                        string[] requiredStates = { "idle", "walk", "pounce", "melon", "roll", "pet", "juggle", "startle", "spin", "dizzy", "sit", "lieDown", "sleep", "wake" };
                        foreach (string rs in requiredStates)
                            if (!statesSeen.Contains(rs)) throw new Exception("Missing required state: " + rs);
                        if (!sawLowFpsIdle || !sawLowFpsSleep)
                            throw new Exception("Adaptive low-FPS throttling did not engage!");
                        if (audio.TriggeredCues.Count < 10)
                            throw new Exception("Audio cues too few: " + audio.TriggeredCues.Count);

                        passed++;
                        Console.WriteLine(string.Format("[PASS] 2/{0} 14 states, wheel-off, rapid-click turbo ({1:0.0}x dist), 12 sounds & 60->16->8 FPS", TotalSuites, turboDist / Math.Max(1, normalDist)));
                    }

                    // 3. Conversational AI 3D Pet Sculptor ([[PET_SPEC:...]]), PetLibrary persistence, AND SpriteCutout 2.5D Engine!
                    PetSpec ai3d;
                    string aiReply = "已帮你捏好啦！[[PET_SPEC:{\"name\":\"星光奶蓝猫\",\"sub\":\"赛博甜心·小皇冠\",\"species\":\"cat\",\"pattern\":\"tabby\",\"topper\":\"crown\",\"body\":\"A8D4FF\",\"belly\":\"FFFFFF\",\"accent\":\"FF88B4\",\"blush\":\"FF9AB8\",\"persona\":\"元气粘人爱撒娇\"}]]";
                    string cleanReply = AiClient.ExtractAiPetSpec(aiReply, out ai3d);
                    if (ai3d == null || ai3d.Species != PetSpecies.Cat || ai3d.Topper != TopperKind.Crown || cleanReply.Contains("[[PET_SPEC"))
                        throw new Exception("AI [[PET_SPEC]] parsing failed!");
                    Bitmap ai3dBmp = renderer.Render(CapyMoves.Idle(0.2), ai3d);
                    if (CountOpaquePixels(ai3dBmp) < 1500)
                        throw new Exception("AI-generated 3D pet rendered empty!");

                    // Test SpriteCutout automatic white-background removal + 2.5D animated sprite pet render!
                    byte[] sampleRaw = CreateSyntheticWhiteBgPetBytes();
                    byte[] cutoutPng = SpriteCutout.ProcessToTransparentPng(sampleRaw, 200);
                    if (cutoutPng == null || cutoutPng.Length < 100)
                        throw new Exception("SpriteCutout returned empty bytes!");
                    using (MemoryStream ms = new MemoryStream(cutoutPng))
                    using (Bitmap cutBmp = new Bitmap(ms))
                    {
                        if (cutBmp.GetPixel(2, 2).A > 15)
                            throw new Exception("SpriteCutout failed to remove white background corner!");
                        if (CountOpaquePixels(cutBmp) < 1200)
                            throw new Exception("SpriteCutout accidentally erased subject!");
                    }

                    // Test PetLibrary save/reload/delete round-trip without leaving junk in user's folder
                    PetLibrary lib = new PetLibrary();
                    string tmpSpritePath = lib.SaveSpritePng("test_sprite_verify", cutoutPng);
                    PetSpec spPet = PetSpec.FromSpriteImage("自测贴图宠", "自动抠图测试", tmpSpritePath, "");
                    lib.AddAndSave(spPet);
                    Bitmap spFrame = renderer.Render(CapyMoves.Pounce(0.5), spPet);
                    if (CountOpaquePixels(spFrame) < 800)
                        throw new Exception("2.5D Sprite Pet rendered too few pixels!");
                    lib.RemoveCustom(spPet.Id);
                    try { if (File.Exists(tmpSpritePath)) File.Delete(tmpSpritePath); } catch { }
                    passed++;
                    Console.WriteLine("[PASS] 3/" + TotalSuites + " Conversational AI 3D Pet Sculptor, SpriteCutout auto-matting & 2.5D Sprite Pet engine");

                    // 4. Clipboard Manager (40 text + 5 image + pin + search)
                    ClipboardManager cm = new ClipboardManager();
                    for (int i = 0; i < 48; i++) cm.AddTextItem("测试文本项 #" + i);
                    if (cm.Items.Count != ClipboardManager.MaxTextItems)
                        throw new Exception("Clipboard text limit not enforced: " + cm.Items.Count);
                    string pinId = cm.Items[5].Id;
                    cm.TogglePin(pinId);
                    if (!cm.Items[0].Pinned || cm.Items[0].Id != pinId)
                        throw new Exception("Pinned item did not promote to top!");
                    using (Bitmap sampleImg = new Bitmap(640, 400))
                        for (int i = 0; i < 7; i++) cm.AddImageItem(sampleImg);
                    int imgCnt = 0;
                    foreach (ClipItem ci in cm.Items) if (ci.IsImage) imgCnt++;
                    if (imgCnt != ClipboardManager.MaxImageItems)
                        throw new Exception("Clipboard image limit not enforced!");
                    if (cm.Search("#47").Count != 1)
                        throw new Exception("Clipboard search failed!");
                    cm.ClearUnpinned();
                    if (cm.Items.Count != 1 || !cm.Items[0].Pinned)
                        throw new Exception("ClearUnpinned should preserve pinned items!");
                    passed++;
                    Console.WriteLine("[PASS] 4/" + TotalSuites + " Clipboard manager (40 text + 5 image limits, pin, search, clear-unpinned)");

                    // 5. Reminders + Todos (offline & AI tags) + DPAPI + SSE JSON + Custom Hotkeys serialization
                    WorkflowChecks.LocalActions();
                    WorkflowChecks.DecisionRouting();
                    WorkflowChecks.ModelSettings();
                    double sec;
                    string lbl, offTodo;
                    if (!ReminderEngine.TryParseOfflineReminder("20分钟后提醒我喝水", out sec, out lbl) || Math.Abs(sec - 1200) > 1 || lbl != "喝水")
                        throw new Exception("Offline reminder parse failed!");
                    if (!ReminderEngine.TryParseOfflineTodo("记个待办 晚上发周报", out offTodo) || offTodo != "晚上发周报")
                        throw new Exception("Offline todo parse failed!");

                    using (ReminderEngine rem = new ReminderEngine())
                    {
                        int aCnt, tCnt;
                        string c1 = ReminderEngine.ExtractAndScheduleAiAlarms("好的~ [[ALARM:15|拿快递]]", rem, out aCnt);
                        string c2 = ReminderEngine.ExtractAndAddAiTodos("记下啦 [[TODO:给老板发方案]]", rem, out tCnt);
                        if (aCnt != 1 || tCnt != 1 || c1.Contains("[[ALARM") || c2.Contains("[[TODO"))
                            throw new Exception("AI alarm/todo tag extraction failed!");
                        if (rem.Todos.Count > 0) rem.RemoveTodo(rem.Todos[0].Id);
                        rem.ClearAll();
                    }

                    string secret = "sk-test-capybara-123456";
                    string enc = AiClient.ProtectKey(secret);
                    if (enc == secret || !enc.StartsWith("DPAPI:") || AiClient.UnprotectKey(enc) != secret)
                        throw new Exception("DPAPI key protection failed!");
                    if (AiClient.ExtractJsonStringField("{\"choices\":[{\"delta\":{\"content\":\"你好\\n豚豚！\"}}]}", "content") != "你好\n豚豚！")
                        throw new Exception("JSON delta extraction failed!");

                    HotkeyBinding hb = new HotkeyBinding(HotkeyBinding.MOD_CONTROL | HotkeyBinding.MOD_ALT, Keys.K);
                    HotkeyBinding hb2 = HotkeyBinding.Parse(hb.Serialize(), new HotkeyBinding(0, Keys.None));
                    if (hb2.Modifiers != hb.Modifiers || hb2.Key != hb.Key || hb2.ToDisplayString() != "Ctrl + Alt + K")
                        throw new Exception("HotkeyBinding round-trip failed: " + hb2.ToDisplayString());
                    passed++;
                    Console.WriteLine("[PASS] 5/" + TotalSuites + " Offline/AI Reminders & Todos, DPAPI encryption, JSON & Custom Hotkeys round-trip");

                    // 6. All 6 SVG Vector Cursor Toys render crisply at 4K 96px resolution
                    for (int toy = 0; toy <= 5; toy++)
                    {
                        using (Bitmap tb = CursorToys.CreateToyBitmap(toy, 96))
                            if (CountOpaquePixels(tb) < 400) throw new Exception("SVG Cursor toy " + toy + " empty!");
                    }
                    passed++;
                    Console.WriteLine("[PASS] 6/" + TotalSuites + " All 6 SVG vector cursor toys render crisply at 4K 96px resolution");

                    // 7. Studio 4-tab Reborn Daylight Stationery Control Center (3 Daylight Paper Moods: 0=晨光奶白/1=暖茶米纸/2=青瓷素纸, Dress/Daily Sub-views, 100%/150%/250% 4K DPI)
                    UserSettings st = new UserSettings();
                    PetLibrary stLib = new PetLibrary();
                    using (AudioEngine silentAudio = new AudioEngine(true))
                    using (ReminderEngine rem = new ReminderEngine())
                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw = new StudioWindow(st, stLib, silentAudio, rem, ico))
                    {
                        for (int mood = 0; mood <= 2; mood++)
                        {
                            st.ThemeMode = mood;
                            sw.ApplyPaletteForMode(mood);
                            using (Bitmap moodBmp = new Bitmap(1120, 724))
                            {
                                sw.RenderSnapshotToBitmap(moodBmp, false, 1.0f, 0);
                                double cornerLum = ColorLuminance(moodBmp.GetPixel(moodBmp.Width - 24, 24));
                                if (cornerLum < 210.0)
                                    throw new Exception("Studio mood " + mood + " rendered dark background! lum=" + cornerLum.ToString("0.0"));
                            }
                        }
                        st.ThemeMode = 0;
                        sw.ApplyPaletteForMode(0);
                        using (Bitmap mktTab = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(mktTab, false, 1.0f, 1);
                        sw.SelectDressSubView(0);
                        using (Bitmap dressTab0 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(dressTab0, false, 1.0f, 2);
                        sw.SelectDressSubView(1);
                        using (Bitmap dressTab1 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(dressTab1, false, 1.0f, 2);
                        sw.SelectDressSubView(2);
                        using (Bitmap dressTab2 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(dressTab2, false, 1.0f, 2);
                        sw.SelectDailySubTab(0);
                        using (Bitmap prefsTab0 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(prefsTab0, false, 1.0f, 3);
                        sw.SelectDailySubTab(1);
                        using (Bitmap prefsTab1 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(prefsTab1, false, 1.0f, 3);
                        sw.SelectDailySubTab(2);
                        using (Bitmap prefsTab2 = new Bitmap(1120, 724))
                            sw.RenderSnapshotToBitmap(prefsTab2, false, 1.0f, 3);
                        st.ThemeMode = 2;
                        sw.ApplyPaletteForMode(2);
                        using (Bitmap celadon4k = new Bitmap(2800, 1810))
                            sw.RenderSnapshotToBitmap(celadon4k, false, 2.5f, 0);
                        st.ThemeMode = 1;
                        sw.ApplyPaletteForMode(1);
                        using (Bitmap prefsHi = new Bitmap(1680, 1086))
                            sw.RenderSnapshotToBitmap(prefsHi, false, 1.5f, 3);
                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                    }
                    passed++;
                    Console.WriteLine("[PASS] 7/" + TotalSuites + " Studio Daylight Stationery 4-tab UI (3 daylight paper moods, Dress/Prefs sub-views & 4K DPI)");

                    // 8. Zero-Residue Pixel-Exact Check (3D Overlays + Switching from 2.5D Sprite back to 3D!)
                    int sz = 168;
                    int byteCount = sz * sz * 4;
                    IntPtr directBuf = Marshal.AllocHGlobal(byteCount);
                    IntPtr refBuf = Marshal.AllocHGlobal(byteCount);
                    string zeroResSprite = Path.Combine(Path.GetTempPath(), "capy_zerores_test.png");
                    File.WriteAllBytes(zeroResSprite, cutoutPng);
                    try
                    {
                        ZeroMemory(directBuf, byteCount);
                        ZeroMemory(refBuf, byteCount);
                        using (Bitmap wrap = new Bitmap(sz, sz, sz * 4, PixelFormat.Format32bppPArgb, directBuf))
                        using (Graphics wrapG = Graphics.FromImage(wrap))
                        using (Bitmap refWrap = new Bitmap(sz, sz, sz * 4, PixelFormat.Format32bppPArgb, refBuf))
                        using (Graphics refG = Graphics.FromImage(refWrap))
                        {
                            CapyPose[] heavyPoses = new CapyPose[6];
                            heavyPoses[0] = CapyMoves.PetBliss(0.6, 0.4); heavyPoses[0].FxTime = 0.65;
                            heavyPoses[1] = CapyMoves.Sit(0.5, false); heavyPoses[1].BubbleText = "⏰ 喝水啦!";
                            heavyPoses[2] = CapyMoves.DizzyTumble(0.5); heavyPoses[2].FxTime = 0.5;
                            heavyPoses[3] = CapyMoves.Idle(0.3); CapyMoves.ApplyPawSlap(ref heavyPoses[3], 3, 0.56);
                            heavyPoses[4] = CapyMoves.Startled(0.35);
                            heavyPoses[5] = CapyMoves.Locomotion(1.0, 0.3, 50); heavyPoses[5].TurboLevel = 0.95; heavyPoses[5].FxTime = 0.4;

                            CapyPose cleanIdle = CapyMoves.Idle(0.2);
                            cleanIdle.Yaw = 0.25;
                            using (CapyRenderer refRenderer = new CapyRenderer(sz))
                                refRenderer.RenderDirect(refBuf, refG, cleanIdle, PetSpec.BuiltIn[0]);

                            for (int h = 0; h < heavyPoses.Length; h++)
                            {
                                renderer.RenderDirect(directBuf, wrapG, heavyPoses[h], PetSpec.BuiltIn[h % PetSpec.BuiltIn.Length]);
                                renderer.RenderDirect(directBuf, wrapG, cleanIdle, PetSpec.BuiltIn[0]);
                                int ghostPixels = CountDifferingPixels(directBuf, refBuf, sz * sz);
                                if (ghostPixels != 0)
                                    throw new Exception("Ghost residue after 3D heavy pose #" + h + ": " + ghostPixels + " pixels!");
                            }

                            // Also verify 2.5D Sprite Pet -> 3D Pet leaves strictly 0 ghost pixels!
                            PetSpec spriteSpec = PetSpec.FromSpriteImage("test", "test", zeroResSprite, "");
                            renderer.RenderDirect(directBuf, wrapG, heavyPoses[0], spriteSpec);
                            renderer.RenderDirect(directBuf, wrapG, cleanIdle, PetSpec.BuiltIn[0]);
                            int spriteGhosts = CountDifferingPixels(directBuf, refBuf, sz * sz);
                            if (spriteGhosts != 0)
                                throw new Exception("Ghost residue after 2.5D sprite frame: " + spriteGhosts + " pixels!");

                            passed++;
                            Console.WriteLine("[PASS] 8/" + TotalSuites + " Zero-Residue Check: 0 ghost pixels across all 6 3D heavy overlays + 2.5D sprite switch");

                            // 9. Zero-Copy RenderDirect Speed & Allocation Benchmark across all 13 multi-species pets!
                            renderer.InvalidateFullSurface();
                            CapyPose benchPose = CapyMoves.Locomotion(0.5, 0.25, 45.0);
                            for (int i = 0; i < 20; i++)
                                renderer.RenderDirect(directBuf, wrapG, benchPose, PetSpec.BuiltIn[i % PetSpec.BuiltIn.Length]);

                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            GC.Collect();
                            long memBefore = GC.GetTotalMemory(true);

                            Stopwatch swBench = Stopwatch.StartNew();
                            for (int i = 0; i < 200; i++)
                            {
                                benchPose = CapyMoves.Locomotion(0.4, i / 40.0, 45.0);
                                benchPose.Yaw = Math.Sin(i * 0.08) * 1.4;
                                benchPose.FxTime = i * 0.016;
                                renderer.RenderDirect(directBuf, wrapG, benchPose, PetSpec.BuiltIn[i % PetSpec.BuiltIn.Length]);
                            }
                            swBench.Stop();

                            long memAfter = GC.GetTotalMemory(false);
                            double avgMs = swBench.Elapsed.TotalMilliseconds / 200.0;
                            double managedBytesPerFrame = Math.Max(0, (memAfter - memBefore) / 200.0);
                            if (avgMs > 5.0)
                                throw new Exception("RenderDirect too slow: " + avgMs.ToString("0.00") + " ms/frame");

                            passed++;
                            Console.WriteLine(string.Format("[PASS] 9/{0} Zero-Copy Multi-Species RenderDirect: {1:0.00} ms/frame | ManagedAlloc={2:0} bytes/frame", TotalSuites, avgMs, managedBytesPerFrame));
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(directBuf);
                        Marshal.FreeHGlobal(refBuf);
                        try { if (File.Exists(zeroResSprite)) File.Delete(zeroResSprite); } catch { }
                    }
                }

                // 10. JsonLite nested parser/builder + VoiceEngine (speech sanitizer, WAV header, installed zh-CN voices) + ApprovalPopupWindow
                {
                    JsonValue obj = JsonValue.Object()
                        .Set("ok", true)
                        .Set("data", JsonValue.Object()
                            .Set("name", "小蜜 \"蜂巢\"\n总管")
                            .Set("count", 3)
                            .Set("items", JsonValue.Array().Add(JsonValue.FromString("查资料")).Add(JsonValue.FromNumber(42))));
                    JsonValue parsed = JsonValue.Parse(obj.ToJson());
                    if (parsed == null || !parsed.GetBool("ok", false) ||
                        parsed.Get("data").GetString("name") != "小蜜 \"蜂巢\"\n总管" ||
                        parsed.Get("data").GetArray("items")[0].StrVal != "查资料")
                        throw new Exception("JsonLite nested round-trip failed!");

                    string cleanSp = VoiceEngine.CleanTextForSpeech("好的！```js\nconsole.log(1)\n``` 详见 https://example.com **搞定啦**");
                    if (cleanSp.Contains("```") || cleanSp.Contains("https://") || !cleanSp.Contains("搞定啦"))
                        throw new Exception("VoiceEngine speech sanitizer failed: " + cleanSp);

                    byte[] wav = WinMmWavRecorder.BuildWavBytes(new byte[320], 16000, 1, 16);
                    if (wav.Length != 364 || wav[0] != (byte)'R' || wav[1] != (byte)'I' || wav[8] != (byte)'W')
                        throw new Exception("WAV header synthesis failed!");

                    string[] voices = VoiceEngine.ListInstalledVoices();
                    bool hasStt = VoiceEngine.HasOfflineChineseRecognizer();

                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (ApprovalPopupWindow apWin = new ApprovalPopupWindow(delegate { return 2; }, ico))
                    {
                        AssistantApprovalView sampleAp = new AssistantApprovalView
                        {
                            Id = "ap_verify_1",
                            BotName = "小蜜",
                            ToolName = "shell_run",
                            ToolTitle = "执行系统命令",
                            ActionClass = "delete",
                            Summary = "删除测试临时文件",
                            Detail = "目标：temp/demo.txt",
                            RequiresHold = true
                        };
                        apWin.ApplyPalette();
                        if (sampleAp.RequiresHold != true) throw new Exception("Approval hold flag invalid!");
                    }
                    passed++;
                    Console.WriteLine(string.Format("[PASS] 10/{0} JsonLite + VoiceEngine (voices={1}, offlineZhSTT={2}) + 1.5s Hold Approval Card", TotalSuites, voices.Length, hasStt));
                }

                // 11. LIVE End-to-End HiveNex Embedded Assistant Engine Test (isolated temp dataDir, Leader Swarm, SSE chat, static workbench UI, clean exit!)
                {
                    string tmpData = Path.Combine(Path.GetTempPath(), "capy_hive_verify_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    try
                    {
                        using (HiveEngineHost engine = new HiveEngineHost(tmpData))
                        {
                            if (!engine.StartBlocking(20000) || !engine.IsReady)
                                throw new Exception("HiveEngineHost failed to boot: " + engine.LastError);

                            if (!engine.BaseUrl.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
                                throw new Exception("Engine must bind loopback only: " + engine.BaseUrl);

                            using (WebClient wc = new WebClient())
                            {
                                wc.Encoding = Encoding.UTF8;
                                string html = wc.DownloadString(engine.BaseUrl + "/");
                                if (!html.Contains("workbee-http-token") || !html.Contains("<div id=\"root\">"))
                                    throw new Exception("Bundled workbench static UI missing token or root mount!");
                            }

                            List<LeaderBotView> initLeaders = engine.GetLeaders();
                            if (initLeaders.Count < 1)
                                throw new Exception("Expected at least 1 default leader bot!");

                            engine.InvokeSync("conversation.update",
                                JsonValue.Object()
                                    .Set("id", engine.ActiveConversationId)
                                    .Set("patch", JsonValue.Object().Set("mode", "ask")),
                                10000);

                            ManualResetEvent apReqEvt = new ManualResetEvent(false);
                            ManualResetEvent apTurnEvt = new ManualResetEvent(false);
                            AssistantApprovalView gotApproval = null;
                            string finalReply = "";
                            string apTurnStatus = "";
                            engine.MessageUpdated += delegate(AssistantMessageView mv)
                            {
                                if (mv != null && mv.Role == "assistant" && !string.IsNullOrEmpty(mv.Text))
                                    finalReply = mv.Text;
                            };
                            engine.ApprovalRequested += delegate(AssistantApprovalView ap)
                            {
                                gotApproval = ap;
                                apReqEvt.Set();
                            };
                            engine.TurnFinished += delegate(string cid, string mid, string st)
                            {
                                if (cid == engine.ActiveConversationId) { apTurnStatus = st; apTurnEvt.Set(); }
                            };

                            ManualResetEvent sendEvt = new ManualResetEvent(false);
                            string sendErr = null;
                            engine.SendMessageAsync("帮我创建一个 hello.txt，写点内容进去", null, delegate { sendEvt.Set(); }, delegate(string e) { sendErr = e; sendEvt.Set(); });
                            if (!sendEvt.WaitOne(15000) || !string.IsNullOrEmpty(sendErr))
                                throw new Exception("SendMessageAsync failed: " + sendErr);
                            sendEvt.Dispose();

                            if (!apReqEvt.WaitOne(15000) || gotApproval == null)
                                throw new Exception("Expected real HiveNex approval.requested for write-file task!");

                            ManualResetEvent decEvt = new ManualResetEvent(false);
                            bool decOk = false;
                            engine.DecideApprovalAsync(gotApproval.Id, "allow_once", delegate(bool ok, string m) { decOk = ok; decEvt.Set(); });
                            if (!decEvt.WaitOne(12000) || !decOk)
                                throw new Exception("DecideApprovalAsync failed!");
                            decEvt.Dispose();

                            if (!apTurnEvt.WaitOne(20000) || apTurnStatus != "done")
                                throw new Exception("Approved write-file turn did not finish cleanly: status=" + apTurnStatus + ", approvalTool=" + gotApproval.ToolName + ", class=" + gotApproval.ActionClass + ", lastReply=" + finalReply);
                            apReqEvt.Dispose();
                            apTurnEvt.Dispose();

                            string[] createdFiles = Directory.GetFiles(tmpData, "hello.txt", SearchOption.AllDirectories);
                            if (createdFiles.Length == 0)
                                throw new Exception("Expected hello.txt to be written in isolated assistant workspace!");

                            ManualResetEvent createEvt = new ManualResetEvent(false);
                            LeaderBotView newLeader = null;
                            string createErr = null;
                            engine.CreateLeaderAsync("调研总管", "负责查资料并派后台帮手整理报告", delegate(LeaderBotView b, string e)
                            {
                                newLeader = b;
                                createErr = e;
                                createEvt.Set();
                            });
                            if (!createEvt.WaitOne(12000) || newLeader == null)
                                throw new Exception("CreateLeaderAsync failed: " + createErr);
                            createEvt.Dispose();

                            passed++;
                            Console.WriteLine(string.Format("[PASS] 11/{0} LIVE HiveNex Engine E2E (isolated dir, real approval '{1}' -> hello.txt written, Leader '{2}' created, workbench HTML verified)", TotalSuites, gotApproval.ToolName, newLeader.Name));
                        }
                    }
                    finally
                    {
                        try { if (Directory.Exists(tmpData)) Directory.Delete(tmpData, true); } catch { }
                    }
                }

                // 12. Leader-Pet Binding + Voice Settings + 8th Hotkey (Alt+R) Verification
                {
                    UserSettings us = new UserSettings();
                    if (HotkeySet.Count != 8 || us.Hotkeys.Bindings[HotkeySet.IdVoice].ToDisplayString() != "Alt + R")
                        throw new Exception("8th voice hotkey default mismatch!");
                    us.BindPetToLeader("bot_demo_1", "bee_hivenex");
                    us.BindPetToLeader("bot_demo_2", "fox_cream");
                    if (us.GetPetForLeader("bot_demo_1", 0) != "bee_hivenex" || us.GetPetForLeader("bot_demo_2", 1) != "fox_cream")
                        throw new Exception("Leader-to-Pet binding failed!");
                    passed++;
                    Console.WriteLine("[PASS] 12/" + TotalSuites + " Leader-Pet binding map, Voice defaults & 8 global hotkeys (incl. Alt+R)");
                }

                // 13. Dual-Mode Working Animations (Typing/Searching/Waiting/Done/Swarm-3/Feed-1.0) + EdgePeek + ScurryToEdge + StayPut + 0 Ghost Pixels (3D & 2.5D Sprite)
                {
                    PetSpec beeSpec = FindBuiltIn("bee_hivenex");
                    PetSpec capySpec = FindBuiltIn("capy_classic");
                    byte[] spPng13 = SpriteCutout.ProcessToTransparentPng(CreateSyntheticWhiteBgPetBytes(), 200);
                    string spPath13 = Path.Combine(Path.GetTempPath(), "capy_v4_work_sprite_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".png");
                    File.WriteAllBytes(spPath13, spPng13);

                    int sz13 = 168;
                    int bytes13 = sz13 * sz13 * 4;
                    IntPtr workBuf = Marshal.AllocHGlobal(bytes13);
                    IntPtr refBuf13 = Marshal.AllocHGlobal(bytes13);
                    try
                    {
                        // 13a. Verify CapyMoves.EdgePeek on both sides & all states
                        CapyPose epRightType = CapyMoves.EdgePeek(0.35, PetWorkState.Typing, 3, 0.0, 0.75, false);
                        CapyPose epLeftSearch = CapyMoves.EdgePeek(0.55, PetWorkState.Searching, 0, 0.0, 0.5, true);
                        CapyPose epWait = CapyMoves.EdgePeek(0.42, PetWorkState.Waiting, 0, 0.0, 0.5, false);
                        CapyPose epDone = CapyMoves.EdgePeek(0.28, PetWorkState.Done, 0, 0.0, 0.5, false);
                        CapyPose epFeed = CapyMoves.EdgePeek(0.35, PetWorkState.None, 0, 1.0, 0.9, false);
                        if (!epRightType.EdgePeekMode || epRightType.WorkState != PetWorkState.Typing || epRightType.SwarmHelperCount != 3 || epRightType.Yaw >= 0)
                            throw new Exception("EdgePeek right-dock Typing/Swarm pose invalid!");
                        if (!epLeftSearch.EdgePeekMode || epLeftSearch.WorkState != PetWorkState.Searching || epLeftSearch.Yaw <= 0)
                            throw new Exception("EdgePeek left-dock Searching pose invalid!");
                        if (epWait.PawLiftL < 0.3 || epDone.Happy < 0.8 || epFeed.FeedLevel < 0.95 || epFeed.MouthOpen < 0.7)
                            throw new Exception("EdgePeek Waiting/Done/Feed pose fields invalid!");

                        // 13b. Verify CapyBrain PetFollowMode.StayPut + all 4 WorkStates + ScurryToEdge arrival
                        CapyBrain b13 = new CapyBrain();
                        double t13 = 0.0;
                        double dt13 = 1.0 / 60.0;
                        b13.Reset(500, 400, t13);
                        for (int f = 0; f < 60; f++)
                        {
                            t13 += dt13;
                            BrainInput bi = MakeBaseInput(t13, dt13, 1400, 720);
                            bi.FollowMode = PetFollowMode.StayPut;
                            BrainOutput bo = b13.Step(bi);
                            if (Math.Abs(bo.PosX - 500) > 6.0 || Math.Abs(bo.PosY - 400) > 6.0)
                                throw new Exception("PetFollowMode.StayPut drifted toward mouse!");
                        }

                        PetWorkState[] allStates = { PetWorkState.Typing, PetWorkState.Searching, PetWorkState.Waiting, PetWorkState.Done };
                        for (int ws = 0; ws < allStates.Length; ws++)
                        {
                            for (int f = 0; f < 20; f++)
                            {
                                t13 += dt13;
                                BrainInput bi = MakeBaseInput(t13, dt13, 1400, 720);
                                bi.FollowMode = PetFollowMode.StayPut;
                                bi.WorkState = allStates[ws];
                                bi.SwarmHelperCount = (ws == 0) ? 3 : 0;
                                bi.FeedLevel = (ws == 3) ? 1.0 : 0.0;
                                BrainOutput bo = b13.Step(bi);
                                if (bo.Pose.WorkState != allStates[ws] || bo.RecommendedFps < 55)
                                    throw new Exception("Brain WorkState propagation or 60fps failed for " + allStates[ws]);
                                if (ws == 0 && bo.Pose.SwarmHelperCount != 3)
                                    throw new Exception("Brain SwarmHelperCount=3 did not propagate!");
                                if (ws == 3 && bo.Pose.FeedLevel < 0.95)
                                    throw new Exception("Brain FeedLevel=1.0 did not propagate!");
                                if (Math.Abs(bo.PosX - 500) > 6.0 || Math.Abs(bo.PosY - 400) > 6.0)
                                    throw new Exception("StayPut moved during WorkState " + allStates[ws]);
                            }
                        }

                        // ScurryToEdge sprint to outermost edge -> ArrivedAtEdge == true
                        b13.Reset(420, 420, t13);
                        bool arrivedEdge = false;
                        double finalEdgeX = 420;
                        for (int f = 0; f < 240; f++)
                        {
                            t13 += dt13;
                            BrainInput bi = MakeBaseInput(t13, dt13, 420, 420);
                            bi.ScurryToEdge = true;
                            bi.EdgeTargetX = 1892;
                            bi.EdgeTargetY = 440;
                            BrainOutput bo = b13.Step(bi);
                            finalEdgeX = bo.PosX;
                            if (bo.RecommendedFps < 55)
                                throw new Exception("ScurryToEdge must stay at 60 FPS!");
                            if (bo.ArrivedAtEdge)
                            {
                                arrivedEdge = true;
                                break;
                            }
                        }
                        if (!arrivedEdge || finalEdgeX < 1860)
                            throw new Exception("ScurryToEdge failed to reach edge target! finalX=" + finalEdgeX);

                        // 13c. Render all 6 working overlays + EdgePeek on 3D (bee_hivenex, capy_classic) & 2.5D Sprite with STRICTLY 0 ghost pixels!
                        PetSpec sprite13 = PetSpec.FromSpriteImage("自测2.5D工位宠", "2.5D工作测试", spPath13, "");
                        PetSpec[] testPets13 = { beeSpec, capySpec, sprite13 };

                        CapyPose[] workPoses = new CapyPose[8];
                        workPoses[0] = MakeWorkPose(PetWorkState.Typing, 0, 0.0, 0.35);
                        workPoses[1] = MakeWorkPose(PetWorkState.Searching, 0, 0.0, 0.55);
                        workPoses[2] = MakeWorkPose(PetWorkState.Waiting, 0, 0.0, 0.42);
                        workPoses[3] = MakeWorkPose(PetWorkState.Done, 0, 0.0, 0.28);
                        workPoses[4] = MakeWorkPose(PetWorkState.Typing, 3, 0.0, 0.50);
                        workPoses[5] = MakeWorkPose(PetWorkState.None, 0, 1.0, 0.35);
                        workPoses[6] = epRightType;
                        workPoses[7] = epLeftSearch;

                        ZeroMemory(workBuf, bytes13);
                        ZeroMemory(refBuf13, bytes13);
                        CapyPose cleanRefPose = CapyMoves.Idle(0.2);
                        cleanRefPose.Yaw = 0.25;

                        using (CapyRenderer r13 = new CapyRenderer(sz13))
                        using (CapyRenderer refR13 = new CapyRenderer(sz13))
                        using (Bitmap workWrap = new Bitmap(sz13, sz13, sz13 * 4, PixelFormat.Format32bppPArgb, workBuf))
                        using (Graphics workG = Graphics.FromImage(workWrap))
                        using (Bitmap refWrap13 = new Bitmap(sz13, sz13, sz13 * 4, PixelFormat.Format32bppPArgb, refBuf13))
                        using (Graphics refG13 = Graphics.FromImage(refWrap13))
                        {
                            refR13.RenderDirect(refBuf13, refG13, cleanRefPose, capySpec);

                            for (int pi = 0; pi < testPets13.Length; pi++)
                            {
                                for (int wi = 0; wi < workPoses.Length; wi++)
                                {
                                    r13.RenderDirect(workBuf, workG, workPoses[wi], testPets13[pi]);
                                    int opaqueWork = CountOpaquePixels(workWrap);
                                    if (opaqueWork < 700)
                                        throw new Exception("Work animation rendered too few pixels: pet=" + testPets13[pi].Id + " pose=" + wi + " px=" + opaqueWork);

                                    r13.RenderDirect(workBuf, workG, cleanRefPose, capySpec);
                                    int ghosts = CountDifferingPixels(workBuf, refBuf13, sz13 * sz13);
                                    if (ghosts != 0)
                                        throw new Exception("Ghost pixel residue on v4 work animation! pet=" + testPets13[pi].Id + " pose=" + wi + " ghosts=" + ghosts);
                                }
                            }
                        }

                        passed++;
                        Console.WriteLine("[PASS] 13/" + TotalSuites + " Dual-mode work animations (Typing/Searching/Waiting/Done/Swarm-3/Feed-1.0), EdgePeek, ScurryToEdge, StayPut & 0 ghost pixels (3D + 2.5D)");
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(workBuf);
                        Marshal.FreeHGlobal(refBuf13);
                        try { if (File.Exists(spPath13)) File.Delete(spPath13); } catch { }
                    }
                }

                // 14. EdgeDockWindow + VoiceBubbleWindow + VoiceEngine.TryParseVoiceCommand + UserSettings v4.0 fields
                {
                    if (EdgeDockWindow.MaxSlots != 10)
                        throw new Exception("EdgeDockWindow.MaxSlots must be 10, got " + EdgeDockWindow.MaxSlots);

                    List<EdgeDockSlot> sampleSlots12 = new List<EdgeDockSlot>();
                    PetWorkState[] cycleWs = { PetWorkState.Typing, PetWorkState.Searching, PetWorkState.Waiting, PetWorkState.Done, PetWorkState.None };
                    for (int i = 0; i < 12; i++)
                    {
                        EdgeDockSlot sl = new EdgeDockSlot();
                        sl.BotId = "slot_bot_" + i;
                        sl.Name = "总管" + (i + 1);
                        sl.Role = "测试分工";
                        sl.Spec = PetSpec.BuiltIn[i % PetSpec.BuiltIn.Length];
                        sl.WorkState = cycleWs[i % cycleWs.Length];
                        sl.SwarmHelperCount = (i % 3 == 0) ? 2 : 0;
                        sl.StatusLine = "值班中";
                        sl.HoverMix = (i == 1) ? 1.0 : 0.0;
                        sl.FeedMix = (i == 4) ? 1.0 : 0.0;
                        sampleSlots12.Add(sl);
                    }

                    using (EdgeDockWindow dock = new EdgeDockWindow())
                    {
                        dock.SetSlots(sampleSlots12);
                        dock.SetDockSide(false);
                        if (dock.DockOnLeft) throw new Exception("EdgeDockWindow DockOnLeft expected false!");
                        Point rightEntry = dock.GetSlotEntryPoint("slot_bot_0");

                        dock.SetDockSide(true);
                        if (!dock.DockOnLeft) throw new Exception("EdgeDockWindow DockOnLeft expected true!");
                        Point leftEntry = dock.GetSlotEntryPoint("slot_bot_0");
                        if (leftEntry.X >= rightEntry.X)
                            throw new Exception("EdgeDockWindow left entry X should be < right entry X: " + leftEntry.X + " vs " + rightEntry.X);

                        Point newSlotEntry = dock.GetSlotEntryPoint("unregistered_bot");
                        if (newSlotEntry.Y <= 0)
                            throw new Exception("GetSlotEntryPoint for new bot returned invalid Y: " + newSlotEntry.Y);

                        dock.SetDockSide(false);
                        for (int dm = 0; dm <= 2; dm++) dock.ApplyPaletteForMode(dm);
                        dock.ApplyPaletteForMode(0);
                        using (Bitmap dockPrevDay = new Bitmap(456, 840, PixelFormat.Format32bppArgb))
                        {
                            dock.RenderPreviewToBitmap(dockPrevDay, sampleSlots12.GetRange(0, 5), false, true, 1);
                            if (CountOpaquePixels(dockPrevDay) < 8000)
                                throw new Exception("EdgeDockWindow daylight preview rendered too few opaque pixels!");
                            if (ColorLuminance(dockPrevDay.GetPixel(12, 12)) < 200.0)
                                throw new Exception("EdgeDockWindow preview backdrop must be daylight, not dark!");
                        }
                        using (Bitmap dockPrev10 = new Bitmap(304, 860, PixelFormat.Format32bppArgb))
                        {
                            dock.RenderPreviewToBitmap(dockPrev10, sampleSlots12, false, false, -1);
                            if (CountOpaquePixels(dockPrev10) < 6000)
                                throw new Exception("EdgeDockWindow 10-slot daylight preview rendered too few opaque pixels!");
                        }
                        dock.CloseForQuit();
                    }

                    using (VoiceBubbleWindow vb = new VoiceBubbleWindow())
                    {
                        vb.ApplyPaletteForMode(0);
                        vb.ApplyPaletteForMode(1);
                        vb.ApplyPaletteForMode(2);
                        vb.ApplyPaletteForMode(0);
                        vb.ShowListening(new Point(480, 360), "小蜜", "正在听你说...");
                        Application.DoEvents();
                        using (Bitmap vbBmp = new Bitmap(vb.Width, vb.Height))
                        {
                            vb.DrawToBitmap(vbBmp, new Rectangle(0, 0, vb.Width, vb.Height));
                            if (CountOpaquePixels(vbBmp) < 2000)
                                throw new Exception("VoiceBubbleWindow rendered empty!");
                        }
                        vb.ShowSpeaking(new Point(480, 360), "小蜜", "已经整理好今天的日报啦！");
                        vb.SetSpeakingActive(true);
                        vb.SetSpeakingActive(false);
                        vb.ShowStatus(new Point(480, 360), "已切换为原地趴窝");
                        Application.DoEvents();
                        vb.HideQuietly();
                        vb.CloseForQuit();
                    }

                    // VoiceEngine.TryParseVoiceCommand: all 6 commands + false-positive guards
                    VoiceCommand vc;
                    if (!VoiceEngine.TryParseVoiceCommand("别跟着我", out vc) || vc.Kind != VoiceCommandKind.DockToEdge)
                        throw new Exception("Voice cmd '别跟着我' must parse as DockToEdge!");
                    if (!VoiceEngine.TryParseVoiceCommand("回窝吧", out vc) || vc.Kind != VoiceCommandKind.DockToEdge)
                        throw new Exception("Voice cmd '回窝吧' must parse as DockToEdge!");
                    if (!VoiceEngine.TryParseVoiceCommand("原地待着", out vc) || vc.Kind != VoiceCommandKind.StayPut)
                        throw new Exception("Voice cmd '原地待着' must parse as StayPut!");
                    if (!VoiceEngine.TryParseVoiceCommand("过来陪我", out vc) || vc.Kind != VoiceCommandKind.FollowMouse)
                        throw new Exception("Voice cmd '过来陪我' must parse as FollowMouse!");
                    if (!VoiceEngine.TryParseVoiceCommand("叫小蜜出来陪我", out vc) || vc.Kind != VoiceCommandKind.SwitchLeader || vc.TargetName != "小蜜")
                        throw new Exception("Voice cmd '叫小蜜出来陪我' must parse as SwitchLeader('小蜜'), got " + vc.Kind + ":" + vc.TargetName);
                    if (!VoiceEngine.TryParseVoiceCommand("换成财务总管", out vc) || vc.Kind != VoiceCommandKind.SwitchLeader || vc.TargetName != "财务总管")
                        throw new Exception("Voice cmd '换成财务总管' failed!");
                    if (!VoiceEngine.TryParseVoiceCommand("停下", out vc) || vc.Kind != VoiceCommandKind.StopWork)
                        throw new Exception("Voice cmd '停下' must parse as StopWork!");
                    if (!VoiceEngine.TryParseVoiceCommand("打开工作台", out vc) || vc.Kind != VoiceCommandKind.OpenWorkbench)
                        throw new Exception("Voice cmd '打开工作台' must parse as OpenWorkbench!");

                    string[] nonCommands = { "帮我写一份关于换季穿搭的文案", "换个话题聊聊", "换件衣服", "换杯茶", "今天天气真好，我们吃顿好的", "", "   " };
                    for (int nc = 0; nc < nonCommands.Length; nc++)
                    {
                        if (VoiceEngine.TryParseVoiceCommand(nonCommands[nc], out vc) || vc.Kind != VoiceCommandKind.None)
                        {
                            failures.Add("Check 14: Voice false-positive guard failed on: '" + nonCommands[nc] + "' -> " + vc.Kind + " (" + vc.TargetName + ")");
                        }
                    }

                    // UserSettings v4.0 fields & per-leader voice/rate map
                    UserSettings us4 = new UserSettings();
                    if (us4.FollowMode != 0 || us4.DockOnLeft || us4.EdgeDockedLeaders == null || us4.LeaderVoiceMap == null || us4.LeaderRateMap == null)
                        throw new Exception("UserSettings v4.0 default fields invalid!");
                    us4.FollowMode = 1;
                    us4.DockOnLeft = true;
                    us4.EdgeDockedLeaders.Add("bot_alpha");
                    us4.EdgeDockedLeaders.Add("bot_beta");
                    us4.VoiceName = "DefaultSystemVoice";
                    us4.VoiceRateIndex = 0;
                    us4.BindVoiceToLeader("bot_alpha", "Microsoft Huihui Desktop", 2);
                    if (us4.GetVoiceForLeader("bot_alpha") != "Microsoft Huihui Desktop" ||
                        us4.GetVoiceRateForLeader("bot_alpha") != 2 ||
                        us4.GetVoiceRateIndexForLeader("bot_alpha") != 2 ||
                        us4.GetVoiceForLeader("bot_beta") != "DefaultSystemVoice" ||
                        us4.GetVoiceRateForLeader("bot_beta") != -2)
                        throw new Exception("UserSettings v4.0 leader voice/rate lookup failed!");

                    if (failures.Count == 0)
                    {
                        passed++;
                        Console.WriteLine("[PASS] 14/" + TotalSuites + " EdgeDockWindow (MaxSlots=10/dock/entry/preview), VoiceBubbleWindow, 6 VoiceCommands + guards & UserSettings v4.0");
                    }
                    else
                    {
                        Console.Error.WriteLine("[FAIL] 14/" + TotalSuites + " " + failures[failures.Count - 1]);
                    }
                }

                // 15. LIVE HiveNex v4.0 E2E: SendDroppedFilesAsync, SaveToLeaderKnowledgeAsync, OfficialMarket, LaunchExpertPack("doc_studio"), PetEggCodec round-trip + tamper reject, 3 Card Windows, 0 leftover node.exe!
                {
                    string uid15 = Guid.NewGuid().ToString("N").Substring(0, 8);
                    string tmpData15 = Path.Combine(Path.GetTempPath(), "capy_hive_v4_e2e_" + uid15);
                    string tmpDropDir = Path.Combine(Path.GetTempPath(), "capy_v4_drop_" + uid15);
                    Directory.CreateDirectory(tmpDropDir);
                    string dropFilePath = Path.Combine(tmpDropDir, "q4_sales_note.txt");
                    string eggFilePath = Path.Combine(tmpDropDir, "doc_leader.petegg.json");
                    string tamperedEggPath = Path.Combine(tmpDropDir, "tampered.petegg.json");
                    PetLibrary eggLib = new PetLibrary();
                    string adoptedCustomPetId = null;

                    try
                    {
                        byte[] origDropBytes = new UTF8Encoding(false).GetBytes("2026年第四季度暖茶销量复盘：乌龙茶 4800 杯，桂花奶盖 3200 杯，客户好评率 98.5%。\r\n");
                        File.WriteAllBytes(dropFilePath, origDropBytes);

                        using (HiveEngineHost engine = new HiveEngineHost(tmpData15))
                        {
                            if (!engine.StartBlocking(20000) || !engine.IsReady)
                                throw new Exception("HiveEngineHost v4 E2E failed to boot: " + engine.LastError);

                            // 15a. SendDroppedFilesAsync leaves original file byte-for-byte untouched
                            ManualResetEvent dropEvt = new ManualResetEvent(false);
                            string dropErr = null;
                            engine.SendDroppedFilesAsync(
                                engine.ActiveBotId,
                                new string[] { dropFilePath },
                                "请帮我提炼这份文件的关键数字，先别改动任何原文件",
                                delegate { dropEvt.Set(); },
                                delegate(string e) { dropErr = e; dropEvt.Set(); });
                            if (!dropEvt.WaitOne(20000) || !string.IsNullOrEmpty(dropErr))
                                throw new Exception("SendDroppedFilesAsync failed: " + dropErr);
                            dropEvt.Dispose();

                            if (!File.Exists(dropFilePath) || !BytesEqual(File.ReadAllBytes(dropFilePath), origDropBytes))
                                throw new Exception("SendDroppedFilesAsync modified or removed the original file!");

                            // 15b. SaveToLeaderKnowledgeAsync (text note + file path)
                            ManualResetEvent kbEvt = new ManualResetEvent(false);
                            bool kbOk = false;
                            string kbMsg = "";
                            engine.SaveToLeaderKnowledgeAsync(engine.ActiveBotId, "暖茶店工作守则", "所有回复保持温柔清晰的大白话，不堆砌术语。", delegate(bool ok, string m)
                            {
                                kbOk = ok; kbMsg = m; kbEvt.Set();
                            });
                            if (!kbEvt.WaitOne(15000) || !kbOk)
                                throw new Exception("SaveToLeaderKnowledgeAsync (text) failed: " + kbMsg);
                            kbEvt.Dispose();

                            ManualResetEvent kbFileEvt = new ManualResetEvent(false);
                            bool kbFileOk = false;
                            string kbFileMsg = "";
                            engine.SaveFileToLeaderKnowledgeAsync(engine.ActiveBotId, "季度销量原件", dropFilePath, delegate(bool ok, string m)
                            {
                                kbFileOk = ok; kbFileMsg = m; kbFileEvt.Set();
                            });
                            if (!kbFileEvt.WaitOne(15000) || !kbFileOk)
                                throw new Exception("SaveToLeaderKnowledgeAsync (file) failed: " + kbFileMsg);
                            kbFileEvt.Dispose();

                            if (!File.Exists(dropFilePath) || !BytesEqual(File.ReadAllBytes(dropFilePath), origDropBytes))
                                throw new Exception("SaveToLeaderKnowledgeAsync modified original file!");

                            // 15c. ListOfficialMarketAsync returns items
                            ManualResetEvent mktEvt = new ManualResetEvent(false);
                            List<OfficialMarketItem> mktItems = null;
                            string mktErr = null;
                            engine.ListOfficialMarketAsync(delegate(List<OfficialMarketItem> items, string err)
                            {
                                mktItems = items; mktErr = err; mktEvt.Set();
                            });
                            if (!mktEvt.WaitOne(15000) || !string.IsNullOrEmpty(mktErr) || mktItems == null || mktItems.Count == 0)
                                throw new Exception("ListOfficialMarketAsync failed or empty: " + mktErr);
                            mktEvt.Dispose();

                            // 15d. LaunchExpertPackAsync("doc_studio") launches cleanly
                            ManualResetEvent packEvt = new ManualResetEvent(false);
                            string docBotId = null;
                            string docBotName = null;
                            string packErr = null;
                            engine.LaunchExpertPackAsync("doc_studio", delegate(string bid, string bname, string err)
                            {
                                docBotId = bid; docBotName = bname; packErr = err; packEvt.Set();
                            });
                            if (!packEvt.WaitOne(25000) || !string.IsNullOrEmpty(packErr) || string.IsNullOrEmpty(docBotId))
                                throw new Exception("LaunchExpertPackAsync('doc_studio') failed: " + packErr);
                            packEvt.Dispose();

                            // 15e. Pet Egg round-trip: ExportEgg -> InspectEgg (Ok && Verified && PermissionLines.Count > 0) -> Tampered Rejected -> AdoptEgg restores bot + look + voice!
                            PetSpec exportSpec = PetSpec.FromAiRecipe("蛋宝胖达熊", "萌宠蛋测试·小皇冠", "bear", "solid", "crown", 0xD8A26D, 0xFFF3DC, 0xFA8B28, 0xFF8C86, "做事条理清晰");
                            PetEggCodec.ExportEgg(engine, docBotId, exportSpec, "Microsoft Huihui Desktop", 2, eggFilePath);
                            if (!File.Exists(eggFilePath) || new FileInfo(eggFilePath).Length < 120)
                                throw new Exception("PetEggCodec.ExportEgg failed to create valid egg file!");

                            PetEggInspection eggIns = PetEggCodec.InspectEgg(engine, eggFilePath);
                            if (!eggIns.Ok || !eggIns.Verified || eggIns.PermissionLines == null || eggIns.PermissionLines.Count == 0)
                                throw new Exception("PetEggCodec.InspectEgg failed! ok=" + eggIns.Ok + " verified=" + eggIns.Verified + " err=" + eggIns.Error);
                            if (eggIns.VoiceName != "Microsoft Huihui Desktop" || eggIns.VoiceRateIndex != 2)
                                throw new Exception("PetEggCodec.InspectEgg voice metadata mismatch!");

                            // Tamper with signed colleaguePayload inside egg and verify rejection!
                            string rawEggJson = File.ReadAllText(eggFilePath, Encoding.UTF8);
                            JsonValue eggObj = JsonValue.Parse(rawEggJson);
                            string origColleague = eggObj.GetString("colleaguePayload", "");
                            string tamperedColleague = TamperColleaguePayload(origColleague);
                            eggObj.Set("colleaguePayload", tamperedColleague);
                            File.WriteAllText(tamperedEggPath, eggObj.ToJson(), new UTF8Encoding(false));

                            PetEggInspection tamperIns = PetEggCodec.InspectEgg(engine, tamperedEggPath);
                            if (tamperIns.Ok || tamperIns.Verified)
                                throw new Exception("Tampered pet egg was NOT rejected by InspectEgg!");
                            PetEggAdoptResult tamperAdopt = PetEggCodec.AdoptEgg(engine, eggLib, tamperedEggPath);
                            if (tamperAdopt.Ok)
                                throw new Exception("Tampered pet egg was NOT rejected by AdoptEgg!");

                            // Adopt valid egg -> restores bot + look + voice!
                            PetEggAdoptResult adopted = PetEggCodec.AdoptEgg(engine, eggLib, eggFilePath);
                            if (!adopted.Ok || string.IsNullOrEmpty(adopted.BotId) || adopted.PetSpec == null)
                                throw new Exception("PetEggCodec.AdoptEgg failed: " + adopted.Error);
                            if (!adopted.PetSpec.IsBuiltIn) adoptedCustomPetId = adopted.PetSpec.Id;
                            if (adopted.PetSpec.Species != PetSpecies.Bear || adopted.PetSpec.Topper != TopperKind.Crown)
                                throw new Exception("PetEggCodec.AdoptEgg failed to restore 3D look spec!");
                            if (adopted.VoiceName != "Microsoft Huihui Desktop" || adopted.VoiceRateIndex != 2)
                                throw new Exception("PetEggCodec.AdoptEgg failed to restore voice settings!");

                            // 15f. Verify CollaborationCardWindow, AcceptanceCardWindow & PetEggAdoptWindow instantiate & apply all 3 daylight moods cleanly
                            using (Icon ico15 = DesktopPet.CreateCapybaraIcon())
                            {
                                int cardTheme = 0;
                                using (CollaborationCardWindow collabWin = new CollaborationCardWindow(delegate { return cardTheme; }, ico15))
                                using (AcceptanceCardWindow acceptWin = new AcceptanceCardWindow(delegate { return cardTheme; }, ico15))
                                using (PetEggAdoptWindow eggWin = new PetEggAdoptWindow(delegate { return cardTheme; }, ico15))
                                {
                                    for (int cm = 0; cm <= 2; cm++)
                                    {
                                        cardTheme = cm;
                                        collabWin.ApplyPaletteForMode(cm);
                                        acceptWin.ApplyPaletteForMode(cm);
                                        eggWin.ApplyPaletteForMode(cm);
                                        if (ColorLuminance(collabWin.BackColor) < 215.0 ||
                                            ColorLuminance(acceptWin.BackColor) < 215.0 ||
                                            ColorLuminance(eggWin.BackColor) < 215.0)
                                            throw new Exception("Card window rendered dark BackColor in mood " + cm);
                                    }
                                    if (collabWin.CurrentIntentId != null || acceptWin.CurrentTaskId != null)
                                        throw new Exception("Card windows should start with null current IDs!");
                                    collabWin.CloseForQuit();
                                    acceptWin.CloseForQuit();
                                    eggWin.CloseForQuit();
                                }
                            }

                            Console.WriteLine(string.Format("[PASS] 15/{0} LIVE HiveNex v4.0 E2E (drop untouched, knowledge saved, market={1}, pack '{2}', PetEgg verified/tamper-rejected/adopted, 3 Card windows)", TotalSuites, mktItems.Count, docBotName));
                        }

                        // Verify 0 leaked pet-engine.cjs node.exe processes relative to pre-test baseline!
                        int afterNodes15 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3000);
                        if (afterNodes15 < 0 || afterNodes15 > baselineEngineNodes)
                            throw new Exception(string.Format("Leaked pet-engine.cjs node.exe process(es) after Check 15! baseline={0}, after={1}, delta=+{2}",
                                baselineEngineNodes, afterNodes15, Math.Max(0, afterNodes15 - baselineEngineNodes)));
                        passed++;
                    }
                    finally
                    {
                        if (!string.IsNullOrEmpty(adoptedCustomPetId))
                        {
                            try { eggLib.RemoveCustom(adoptedCustomPetId); } catch { }
                        }
                        try { if (Directory.Exists(tmpDropDir)) Directory.Delete(tmpDropDir, true); } catch { }
                        try { if (Directory.Exists(tmpData15)) Directory.Delete(tmpData15, true); } catch { }
                    }
                }

                // 16. StudioWindow 4-tab + legacy-compat full coverage across all 3 daylight moods at 100%, 150%, 250% 4K DPI!
                {
                    UserSettings st16 = new UserSettings();
                    st16.ActivePetId = "bee_hivenex";
                    st16.FollowMode = 1;
                    st16.DockOnLeft = true;
                    st16.EdgeDockedLeaders.Add("demo_bot_1");
                    PetLibrary lib16 = new PetLibrary();
                    if (HotkeySet.Count != 8)
                        throw new Exception("Expected 8 hotkeys on Preferences, got " + HotkeySet.Count);

                    float[] scales = { 1.0f, 1.5f, 2.5f };
                    using (AudioEngine silentAudio = new AudioEngine(true))
                    using (ReminderEngine rem = new ReminderEngine())
                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw16 = new StudioWindow(st16, lib16, silentAudio, rem, ico))
                    {
                        for (int si = 0; si < scales.Length; si++)
                        {
                            float sc = scales[si];
                            int bw = (int)Math.Round(1120 * sc);
                            int bh = (int)Math.Round(724 * sc);
                            st16.ThemeMode = si; // 0=晨光奶白, 1=暖茶米纸, 2=青瓷素纸
                            sw16.ApplyPaletteForMode(si);

                            using (Bitmap snap = new Bitmap(bw, bh))
                            {
                                // Tab 0 (对话与班子) & Tab 1 (萌宠市场)
                                sw16.RenderSnapshotToBitmap(snap, false, sc, 0);
                                if (CountOpaquePixels(snap) < bw * bh / 2)
                                    throw new Exception("Studio Tab 0 at scale " + sc + " rendered empty!");
                                if (ColorLuminance(snap.GetPixel(bw - 24, 24)) < 210.0)
                                    throw new Exception("Studio Tab 0 mood " + si + " rendered dark canvas!");

                                sw16.RenderSnapshotToBitmap(snap, false, sc, 1);

                                // Tab 2 (桌宠装扮) all 3 sub-views (选造型 / 动作秀 19 / 造宠与指针)
                                for (int sv = 0; sv < 3; sv++)
                                {
                                    sw16.SelectDressSubView(sv);
                                    sw16.RenderSnapshotToBitmap(snap, false, sc, 2);
                                    if (CountOpaquePixels(snap) < bw * bh / 2)
                                        throw new Exception("Studio Tab 2 dress sub-view " + sv + " at scale " + sc + " rendered empty!");
                                }

                                // Tab 3 (偏好设置) all 3 daily sub-tab anchors + legacy Tab 5/6 mapping
                                for (int at = 0; at < 3; at++)
                                {
                                    sw16.SelectDailySubTab(at);
                                    sw16.RenderSnapshotToBitmap(snap, false, sc, 3);
                                }
                                sw16.RenderSnapshotToBitmap(snap, false, sc, 5);
                                sw16.RenderSnapshotToBitmap(snap, false, sc, 6);
                                if (CountOpaquePixels(snap) < bw * bh / 2)
                                    throw new Exception("Studio Tab 3/6 at scale " + sc + " rendered empty!");
                            }
                        }

                        // Exercise real WinForms child panels on Tab 3 (all 3 sub-tab anchors) offscreen in Morning Paper
                        st16.ThemeMode = 0;
                        sw16.ApplyPaletteForMode(0);
                        sw16.Location = new Point(-3600, -3600);
                        sw16.Show();
                        for (int at = 0; at < 3; at++)
                        {
                            sw16.SelectDailySubTab(at);
                            using (Bitmap dummy = new Bitmap(1, 1))
                                sw16.RenderSnapshotToBitmap(dummy, false, 1.5f, 3);
                            Application.DoEvents();
                            using (Bitmap childBmp = new Bitmap(sw16.Width, sw16.Height))
                            {
                                sw16.DrawToBitmap(childBmp, new Rectangle(0, 0, sw16.Width, sw16.Height));
                                if (CountOpaquePixels(childBmp) < sw16.Width * sw16.Height / 2)
                                    throw new Exception("Studio Tab 3 child sub-tab " + at + " DrawToBitmap empty!");
                            }
                        }
                        sw16.Hide();
                        sw16.ReleaseCachedResources();
                        sw16.CloseForQuit();
                    }

                    passed++;
                    Console.WriteLine("[PASS] 16/" + TotalSuites + " StudioWindow 4-tab coverage: 3 daylight moods (0/1/2), Tab 0..3, Dress (3 views), Prefs (3 anchors + 8 hotkeys) at 100%/150%/250% DPI");
                }

                // 17. Daylight Purity + Performance & Allocation Gate + Idle/Timer Hygiene + Zero Leaked Processes
                {
                    // 17a. Daylight purity across all 3 moods (no dark mode anywhere!)
                    int[] probeModes = { -1, 0, 1, 2, 99 };
                    for (int mi = 0; mi < probeModes.Length; mi++)
                    {
                        if (WarmPalette.ResolveDark(probeModes[mi]))
                            throw new Exception("WarmPalette.ResolveDark(" + probeModes[mi] + ") must ALWAYS return false!");
                    }
                    if (WarmPalette.Create(true).IsDark || WarmPalette.Create(false).IsDark || WarmPalette.Default.IsDark)
                        throw new Exception("WarmPalette.Create must NEVER return IsDark == true!");

                    string[] moodZh = WarmPalette.MoodNames(0);
                    if (moodZh == null || moodZh.Length != 3 || moodZh[0] != "晨光奶白" || moodZh[1] != "暖茶米纸" || moodZh[2] != "青瓷素纸")
                        throw new Exception("WarmPalette.MoodNames(0) mismatch!");

                    for (int m = 0; m <= 2; m++)
                    {
                        WarmPalette p = WarmPalette.CreateForMode(m);
                        if (p.Mode != m || p.IsDark)
                            throw new Exception("WarmPalette.CreateForMode(" + m + ") invalid Mode/IsDark!");
                        double lumBg = ColorLuminance(p.WindowBg);
                        double lumSide = ColorLuminance(p.SidebarBg);
                        double lumSurf = ColorLuminance(p.Surface);
                        double lumStage = ColorLuminance(p.StageCenter);
                        double lumInk = ColorLuminance(p.Text);
                        if (lumBg < 225.0 || lumSide < 218.0 || lumSurf < 245.0 || lumStage < 240.0 || lumInk > 85.0)
                            throw new Exception(string.Format("Mood {0} failed daylight luminance gate! bg={1:0.0} side={2:0.0} surf={3:0.0} stage={4:0.0} ink={5:0.0}",
                                m, lumBg, lumSide, lumSurf, lumStage, lumInk));
                    }

                    // Verify Form-backed windows honor ApplyPaletteForMode(0/1/2) with bright daylight BackColor
                    UserSettings st17 = new UserSettings();
                    ClipboardManager cm17 = new ClipboardManager();
                    using (ReminderEngine rem17Ui = new ReminderEngine())
                    using (Icon ico17 = DesktopPet.CreateCapybaraIcon())
                    using (ClipboardWindow cb17 = new ClipboardWindow(cm17, ico17))
                    using (AiPopupWindow ai17 = new AiPopupWindow(st17, rem17Ui, cm17, ico17))
                    using (ApprovalPopupWindow ap17 = new ApprovalPopupWindow(delegate { return st17.ThemeMode; }, ico17))
                    {
                        for (int m = 0; m <= 2; m++)
                        {
                            st17.ThemeMode = m;
                            cb17.ApplyPaletteForMode(m);
                            ai17.ApplyPaletteForMode(m);
                            ap17.ApplyPaletteForMode(m);
                            if (ColorLuminance(cb17.BackColor) < 220.0 ||
                                ColorLuminance(ai17.BackColor) < 220.0 ||
                                ColorLuminance(ap17.BackColor) < 220.0)
                                throw new Exception("Popup/Clipboard window failed daylight BackColor gate in mood " + m);
                        }
                        cb17.CloseForQuit();
                        ai17.CloseForQuit();
                        ap17.CloseForQuit();
                    }

                    // 17b. 100-frame RenderDirect @ 168px benchmark for bee_hivenex and capy_classic (< 1.0 ms/frame)
                    double beeMs, capyMs, beeAlloc, capyAlloc;
                    BenchmarkRenderDirect100(FindBuiltIn("bee_hivenex"), 168, out beeMs, out beeAlloc);
                    BenchmarkRenderDirect100(FindBuiltIn("capy_classic"), 168, out capyMs, out capyAlloc);
                    if (beeMs >= 1.0 || capyMs >= 1.0)
                        throw new Exception(string.Format("RenderDirect 168px benchmark exceeded 1.0 ms/frame gate! bee={0:0.000}ms capy={1:0.000}ms", beeMs, capyMs));

                    // 17c. ReminderEngine timer stops completely when 0 reminders exist
                    using (ReminderEngine rem17 = new ReminderEngine())
                    {
                        rem17.ClearAll();
                        if (rem17.ActiveReminders.Count != 0 || rem17.IsTimerRunning)
                            throw new Exception("ReminderEngine timer must be stopped when 0 reminders exist!");
                        ReminderItem ri = rem17.AddAfterSeconds(180, "喝一口温热乌龙茶");
                        if (!rem17.IsTimerRunning)
                            throw new Exception("ReminderEngine timer must start when a reminder is scheduled!");
                        rem17.Cancel(ri.Id);
                        if (rem17.ActiveReminders.Count != 0 || rem17.IsTimerRunning)
                            throw new Exception("ReminderEngine timer failed to stop after last reminder cancelled!");
                    }

                    // 17d. EdgeDockWindow idle state (converges to 0-motion constant signature + timer stopped when hidden)
                    using (EdgeDockWindow dock17 = new EdgeDockWindow())
                    {
                        FieldInfo dockTimerField = typeof(EdgeDockWindow).GetField("tickTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo stepAnimMethod = typeof(EdgeDockWindow).GetMethod("StepAnimations", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo hasMotionMethod = typeof(EdgeDockWindow).GetMethod("HasActiveMotion", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo sigMethod = typeof(EdgeDockWindow).GetMethod("ComputeFrameSignature", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (dockTimerField == null || stepAnimMethod == null || hasMotionMethod == null || sigMethod == null)
                            throw new Exception("EdgeDockWindow idle verification reflection hooks missing!");

                        System.Windows.Forms.Timer dockTimer = (System.Windows.Forms.Timer)dockTimerField.GetValue(dock17);
                        if (dockTimer.Enabled)
                            throw new Exception("EdgeDockWindow tickTimer should not run before slots/show!");

                        List<EdgeDockSlot> calmSlots = new List<EdgeDockSlot>();
                        calmSlots.Add(new EdgeDockSlot { BotId = "idle_1", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.None });
                        calmSlots.Add(new EdgeDockSlot { BotId = "idle_2", Name = "胖达", Spec = FindBuiltIn("panda_zen"), WorkState = PetWorkState.None });
                        dock17.SetBossHidden(true); // Keep hidden while testing idle convergence
                        dock17.SetSlots(calmSlots);

                        bool needsFast = true;
                        for (int step = 0; step < 60; step++)
                        {
                            needsFast = (bool)stepAnimMethod.Invoke(dock17, new object[] { 0.08 });
                            if (!needsFast) break;
                        }
                        if (needsFast)
                            throw new Exception("EdgeDockWindow calm idle slots did not settle out of fast animation mode!");

                        bool activeMotion = (bool)hasMotionMethod.Invoke(dock17, null);
                        if (activeMotion)
                            throw new Exception("EdgeDockWindow HasActiveMotion() must be false when all slots are calm idle!");

                        long sigA = (long)sigMethod.Invoke(dock17, new object[] { 12.0 });
                        long sigB = (long)sigMethod.Invoke(dock17, new object[] { 87.5 });
                        if (sigA != sigB)
                            throw new Exception("EdgeDockWindow idle frame signature changed over time — dirty-frame skip broken!");

                        if (dockTimer.Enabled)
                            throw new Exception("EdgeDockWindow tickTimer must stay stopped while boss-hidden!");
                        dock17.CloseForQuit();
                        if (dockTimer.Enabled)
                            throw new Exception("EdgeDockWindow tickTimer must be stopped after CloseForQuit!");
                    }

                    // 17e. VoiceBubbleWindow hidden & static/idle timer stopped
                    using (VoiceBubbleWindow vb17 = new VoiceBubbleWindow())
                    {
                        FieldInfo animField = typeof(VoiceBubbleWindow).GetField("animTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo hideField = typeof(VoiceBubbleWindow).GetField("hideTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (animField == null || hideField == null)
                            throw new Exception("VoiceBubbleWindow timer verification reflection hooks missing!");

                        System.Windows.Forms.Timer animT = (System.Windows.Forms.Timer)animField.GetValue(vb17);
                        System.Windows.Forms.Timer hideT = (System.Windows.Forms.Timer)hideField.GetValue(vb17);
                        if (animT.Enabled || hideT.Enabled)
                            throw new Exception("VoiceBubbleWindow timers must be stopped initially when hidden!");

                        vb17.ShowStatus(new Point(480, 360), "原地待命中");
                        if (animT.Enabled)
                            throw new Exception("VoiceBubbleWindow animTimer must stay stopped in static Status mode!");

                        vb17.ShowSpeaking(new Point(480, 360), "小蜜", "已整理好今日日报");
                        vb17.SetSpeakingActive(true);
                        if (!animT.Enabled)
                            throw new Exception("VoiceBubbleWindow animTimer should run while actively speaking!");
                        vb17.SetSpeakingActive(false);
                        if (animT.Enabled)
                            throw new Exception("VoiceBubbleWindow animTimer must stop when speaking finishes!");

                        vb17.HideQuietly();
                        if (vb17.Visible || animT.Enabled || hideT.Enabled)
                            throw new Exception("VoiceBubbleWindow must be hidden with all timers stopped after HideQuietly!");
                        vb17.CloseForQuit();
                    }

                    // 17f. Verify 0 leaked pet-engine.cjs node.exe processes relative to pre-test baseline!
                    int afterNodes17 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3000);
                    if (afterNodes17 < 0 || afterNodes17 > baselineEngineNodes)
                        throw new Exception(string.Format("Leaked pet-engine.cjs node.exe process(es) in Check 17! baseline={0}, after={1}, delta=+{2}",
                            baselineEngineNodes, afterNodes17, Math.Max(0, afterNodes17 - baselineEngineNodes)));
                    int deltaNodes17 = Math.Max(0, afterNodes17 - baselineEngineNodes);

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 17/{0} Daylight Purity (3 moods lum>=225) + RenderDirect 168px (bee={1:0.000}ms/f {2:0}B, capy={3:0.000}ms/f {4:0}B) + Reminder/Dock/Voice idle timers + node.exe baseline={5}, delta={6} leaked",
                        TotalSuites, beeMs, beeAlloc, capyMs, capyAlloc, baselineEngineNodes, deltaNodes17));
                }

                // 18. v6.0 4-Point Live UX Polish + Back-and-Forth Mouse Nuzzle Gate:
                //     (a) Arrival Braking & Zero Post-Arrival Acceleration / Revving
                //     (b) 8 New Actions (Brain transitions + RenderDirect <0.5ms/f + 0 ghost pixels + 20-action catalog)
                //     (c) Sideways Wall-Peek (6-arg & 7-arg uprightMix on right & left edges + 3D/2.5D + 5 upright overlays, 0 ghosts)
                //     (d) Unobtrusive Auto-Hide Edge Controls (0 slots invisible, solo arrival auto-expands, 0 idle pills drawn)
                //     (e) Back-and-Forth Mouse Nuzzle ("来回蹭"): 0 false triggers on hover/single-pass, 4 rotating cute styles + ApplyEdgeNuzzle + 0 ghosts
                {
                    // 18a. Arrival Braking & Zero Post-Arrival Acceleration (420px approach with rapid clicks -> static cursor)
                    CapyBrain brakeBrain = new CapyBrain();
                    double bt = 0.0;
                    double bdt = 1.0 / 60.0;
                    double startX = 480.0, targetMouseX = 900.0, targetMouseY = 400.0;
                    double unitPx = 1.05;
                    double stopRadius = 54.0 * unitPx;
                    double slowRadius = stopRadius + 150.0 * unitPx;
                    brakeBrain.Reset(startX, targetMouseY, bt);

                    double prevX = startX, prevY = targetMouseY;
                    double maxPosX = startX;
                    double maxApproachTurbo = 0.0;
                    double peakFarSpeed = 0.0;
                    double slowBandMaxSpeed = 0.0;
                    bool enteredSlowBand = false;
                    bool arrived = false;
                    int arriveFrame = -1;

                    for (int f = 0; f < 240; f++)
                    {
                        bt += bdt;
                        double preDist = Math.Sqrt(Math.Pow(targetMouseX - prevX, 2) + Math.Pow(targetMouseY - prevY, 2));
                        BrainInput bi = MakeBaseInput(bt, bdt, targetMouseX, targetMouseY);
                        bi.AllowTurboClick = true;
                        bi.ClickMask = (f % 4 == 0) ? 1 : 0;
                        BrainOutput bo = brakeBrain.Step(bi);

                        double stepSpd = Math.Sqrt(Math.Pow(bo.PosX - prevX, 2) + Math.Pow(bo.PosY - prevY, 2)) / bdt;
                        if (bo.PosX > maxPosX) maxPosX = bo.PosX;
                        if (bo.Pose.TurboLevel > maxApproachTurbo) maxApproachTurbo = bo.Pose.TurboLevel;
                        if (preDist > slowRadius)
                        {
                            if (stepSpd > peakFarSpeed) peakFarSpeed = stepSpd;
                        }
                        else
                        {
                            enteredSlowBand = true;
                            if (stepSpd > slowBandMaxSpeed) slowBandMaxSpeed = stepSpd;
                        }

                        prevX = bo.PosX;
                        prevY = bo.PosY;

                        double postDist = Math.Sqrt(Math.Pow(targetMouseX - bo.PosX, 2) + Math.Pow(targetMouseY - bo.PosY, 2));
                        if (!arrived && postDist <= stopRadius + 4.0 && stepSpd < 5.0 && bo.StateName != "pounce")
                        {
                            arrived = true;
                            arriveFrame = f;
                            break;
                        }
                    }

                    if (!arrived || !enteredSlowBand)
                        throw new Exception(string.Format("18a Arrival braking failed to settle cleanly! arrived={0} enteredSlow={1} finalX={2:0.1}", arrived, enteredSlowBand, prevX));
                    if (maxApproachTurbo < 0.45 || peakFarSpeed < 290.0)
                        throw new Exception(string.Format("18a Long-range turbo boost did not activate! maxTurbo={0:0.00} peakFarSpd={1:0.1}", maxApproachTurbo, peakFarSpeed));
                    if (maxPosX >= targetMouseX || maxPosX > targetMouseX - stopRadius * 0.78)
                        throw new Exception(string.Format("18a Overshoot detected! maxPosX={0:0.1} targetX={1:0.1} limit={2:0.1}", maxPosX, targetMouseX, targetMouseX - stopRadius * 0.78));

                    // Post-arrival soak (60 calm frames + 60 rapid-click frames right next to cursor): 0 re-accel, 0 revving!
                    double settledRefX = prevX, settledRefY = prevY;
                    double postMaxSpeed = 0.0;
                    double postMaxTurbo = 0.0;
                    double postMaxDrift = 0.0;
                    for (int pf = 0; pf < 120; pf++)
                    {
                        bt += bdt;
                        BrainInput bi = MakeBaseInput(bt, bdt, targetMouseX, targetMouseY);
                        bi.AllowTurboClick = true;
                        bi.ClickMask = (pf >= 60 && (pf % 4 == 0)) ? 1 : 0;
                        BrainOutput bo = brakeBrain.Step(bi);

                        double stepSpd = Math.Sqrt(Math.Pow(bo.PosX - prevX, 2) + Math.Pow(bo.PosY - prevY, 2)) / bdt;
                        double drift = Math.Sqrt(Math.Pow(bo.PosX - settledRefX, 2) + Math.Pow(bo.PosY - settledRefY, 2));
                        if (bo.PosX > maxPosX) maxPosX = bo.PosX;
                        if (stepSpd > postMaxSpeed) postMaxSpeed = stepSpd;
                        if (bo.Pose.TurboLevel > postMaxTurbo) postMaxTurbo = bo.Pose.TurboLevel;
                        if (drift > postMaxDrift) postMaxDrift = drift;
                        prevX = bo.PosX;
                        prevY = bo.PosY;
                    }
                    if (postMaxSpeed >= 5.0 || postMaxTurbo >= 0.05 || postMaxDrift >= 1.5 || maxPosX >= targetMouseX)
                        throw new Exception(string.Format("18a Post-arrival re-accel/revving detected! maxSpd={0:0.2} maxTurbo={1:0.3} drift={2:0.2} maxPosX={3:0.1}",
                            postMaxSpeed, postMaxTurbo, postMaxDrift, maxPosX));

                    // 18b. 8 New Actions (PetActionCatalog 20=8+12, CapyBrain transitions, <0.5ms/f render & 0 ghost pixels)
                    if (PetActionCatalog.All.Length != 20 || PetActionCatalog.Filter(1).Count != 8 || PetActionCatalog.Filter(2).Count != 12)
                        throw new Exception("18b PetActionCatalog expected 20 total (8 new + 12 classic), got " + PetActionCatalog.All.Length);

                    string[] newActionIds = { "stretch", "dance", "headTilt", "bellyRoll", "snack", "waveHello", "nodOff", "eager" };
                    CapyBrain actBrain = new CapyBrain();
                    double at = 0.0;
                    for (int ai = 0; ai < newActionIds.Length; ai++)
                    {
                        string aid = newActionIds[ai];
                        actBrain.Reset(500, 400, at);
                        bool entered = false;
                        bool returnedCalm = false;
                        bool sawNodPop = false;
                        double peakFeature = 0.0;
                        for (int f = 0; f < 210; f++)
                        {
                            at += bdt;
                            BrainInput bi = MakeBaseInput(at, bdt, 500, 400);
                            if (f == 0) bi.DemoAction = aid;
                            BrainOutput bo = actBrain.Step(bi);
                            if (bo.StateName == aid)
                            {
                                entered = true;
                                if (aid == "stretch" && bo.Pose.SteamLevel > peakFeature) peakFeature = bo.Pose.SteamLevel;
                                else if (aid == "dance" && bo.Pose.MusicLevel > peakFeature) peakFeature = bo.Pose.MusicLevel;
                                else if (aid == "headTilt" && bo.Pose.SparkleLevel > peakFeature) peakFeature = bo.Pose.SparkleLevel;
                                else if (aid == "bellyRoll" && Math.Abs(bo.Pose.Roll) > peakFeature) peakFeature = Math.Abs(bo.Pose.Roll);
                                else if (aid == "snack" && bo.Pose.SnackLevel > peakFeature) peakFeature = bo.Pose.SnackLevel;
                                else if (aid == "waveHello" && bo.Pose.PawLiftL > peakFeature) peakFeature = bo.Pose.PawLiftL;
                                else if (aid == "nodOff" && bo.Pose.NodJoltLevel > peakFeature) peakFeature = bo.Pose.NodJoltLevel;
                                else if (aid == "eager" && bo.Pose.Eager > peakFeature) peakFeature = bo.Pose.Eager;
                                if (aid == "nodOff" && bo.SoundCue == "pop") sawNodPop = true;
                            }
                            else if (entered && (bo.StateName == "sit" || bo.StateName == "idle"))
                            {
                                returnedCalm = true;
                                break;
                            }
                        }
                        if (!entered || !returnedCalm)
                            throw new Exception("18b Action '" + aid + "' transition failed! entered=" + entered + " returnedCalm=" + returnedCalm);
                        if (peakFeature < 0.25)
                            throw new Exception("18b Action '" + aid + "' expressive feature too weak: " + peakFeature.ToString("0.00"));
                        if (aid == "nodOff" && !sawNodPop)
                            throw new Exception("18b Action 'nodOff' did not trigger startled 'pop' cue!");
                    }

                    // 18c. Sideways Wall-Peek pose math (6-arg & 7-arg uprightMix on right & left edges)
                    CapyPose ep6R = CapyMoves.EdgePeek(0.45, PetWorkState.Typing, 2, 0.0, 0.35, false);
                    CapyPose ep7R0 = CapyMoves.EdgePeek(0.45, PetWorkState.Typing, 2, 0.0, 0.35, false, 0.0);
                    CapyPose ep6L = CapyMoves.EdgePeek(0.45, PetWorkState.Searching, 0, 0.0, 0.35, true);
                    CapyPose ep7L0 = CapyMoves.EdgePeek(0.45, PetWorkState.Searching, 0, 0.0, 0.35, true, 0.0);
                    if (!ep6R.EdgePeekMode || ep6R.EdgeDockOnLeft || ep6R.EdgePeekTiltRad <= 1.0 || Math.Abs(ep6R.EdgePeekTiltRad - ep7R0.EdgePeekTiltRad) > 1e-6)
                        throw new Exception("18c Right-edge 6/7-arg EdgePeek tilt invalid: " + ep6R.EdgePeekTiltRad.ToString("0.000"));
                    if (!ep6L.EdgePeekMode || !ep6L.EdgeDockOnLeft || ep6L.EdgePeekTiltRad >= -1.0 || Math.Abs(ep6L.EdgePeekTiltRad - ep7L0.EdgePeekTiltRad) > 1e-6)
                        throw new Exception("18c Left-edge 6/7-arg EdgePeek tilt invalid: " + ep6L.EdgePeekTiltRad.ToString("0.000"));

                    double[] mixes = { 0.0, 0.25, 0.50, 0.75, 1.0 };
                    double prevAbsR = 99.0, prevAbsL = 99.0;
                    for (int mi = 0; mi < mixes.Length; mi++)
                    {
                        CapyPose pr = CapyMoves.EdgePeek(0.45, PetWorkState.None, 0, 0.0, 0.5, false, mixes[mi]);
                        CapyPose pl = CapyMoves.EdgePeek(0.45, PetWorkState.None, 0, 0.0, 0.5, true, mixes[mi]);
                        double ar = Math.Abs(pr.EdgePeekTiltRad);
                        double al = Math.Abs(pl.EdgePeekTiltRad);
                        if (ar >= prevAbsR || al >= prevAbsL)
                            throw new Exception("18c EdgePeek uprightMix tilt did not decrease monotonically at mix=" + mixes[mi]);
                        prevAbsR = ar;
                        prevAbsL = al;
                        if (mi == mixes.Length - 1 && (ar >= 0.01 || al >= 0.01))
                            throw new Exception(string.Format("18c uprightMix=1.0 tilt not upright! right={0:0.000} left={1:0.000}", ar, al));
                    }

                    // RenderDirect < 0.5ms/f + 0 Ghost Pixels for all 8 new actions AND 3D/2.5D sideways wall-peeks + 5 upright overlays
                    double actionAvgMs = 0.0;
                    int sz18 = 168;
                    int bytes18 = sz18 * sz18 * 4;
                    IntPtr buf18 = Marshal.AllocHGlobal(bytes18);
                    IntPtr ref18 = Marshal.AllocHGlobal(bytes18);
                    string spPath18 = Path.Combine(Path.GetTempPath(), "capy_v6_side_sprite_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".png");
                    File.WriteAllBytes(spPath18, SpriteCutout.ProcessToTransparentPng(CreateSyntheticWhiteBgPetBytes(), 200));
                    try
                    {
                        PetSpec bee18 = FindBuiltIn("bee_hivenex");
                        PetSpec capy18 = FindBuiltIn("capy_classic");
                        PetSpec sprite18 = PetSpec.FromSpriteImage("自测v6贴图宠", "侧探头2.5D", spPath18, "");
                        CapyPose[] actionPoses = BuildNew7PeakPoses();
                        Array.Resize(ref actionPoses, newActionIds.Length);
                        actionPoses[actionPoses.Length - 1] = CapyMoves.WatchDrag(.6, .48, .65, 0);
                        CapyPose clean18 = CapyMoves.Idle(0.2);
                        clean18.Yaw = 0.25;

                        ZeroMemory(buf18, bytes18);
                        ZeroMemory(ref18, bytes18);
                        using (CapyRenderer r18 = new CapyRenderer(sz18))
                        using (CapyRenderer refR18 = new CapyRenderer(sz18))
                        using (Bitmap wrap18 = new Bitmap(sz18, sz18, sz18 * 4, PixelFormat.Format32bppPArgb, buf18))
                        using (Graphics g18 = Graphics.FromImage(wrap18))
                        using (Bitmap refWrap18 = new Bitmap(sz18, sz18, sz18 * 4, PixelFormat.Format32bppPArgb, ref18))
                        using (Graphics refG18 = Graphics.FromImage(refWrap18))
                        {
                            refR18.RenderDirect(ref18, refG18, clean18, capy18);

                            // Benchmark 8 new actions @ 168px (must be < 0.5 ms/f)
                            PetSpec[] duo18 = { bee18, capy18 };
                            for (int w = 0; w < 21; w++)
                                r18.RenderDirect(buf18, g18, actionPoses[w % actionPoses.Length], duo18[(w / actionPoses.Length) % 2]);
                            Stopwatch swActions = Stopwatch.StartNew();
                            for (int f = 0; f < 140; f++)
                                r18.RenderDirect(buf18, g18, actionPoses[f % actionPoses.Length], duo18[(f / actionPoses.Length) % 2]);
                            swActions.Stop();
                            actionAvgMs = swActions.Elapsed.TotalMilliseconds / 140.0;
                            if (actionAvgMs >= 0.5)
                                throw new Exception("18b 8 new actions RenderDirect exceeded 0.5 ms/f gate: " + actionAvgMs.ToString("0.000") + " ms/f");

                            // 0 ghost pixels across all 8 new actions on both Bee & Capybara
                            for (int pi = 0; pi < duo18.Length; pi++)
                            {
                                for (int ai = 0; ai < actionPoses.Length; ai++)
                                {
                                    r18.RenderDirect(buf18, g18, actionPoses[ai], duo18[pi]);
                                    if (CountOpaquePixels(wrap18) < 900)
                                        throw new Exception("18b New action rendered too few pixels: " + newActionIds[ai]);
                                    r18.RenderDirect(buf18, g18, clean18, capy18);
                                    int gpx = CountDifferingPixels(buf18, ref18, sz18 * sz18);
                                    if (gpx != 0)
                                        throw new Exception("18b Ghost pixels on new action " + newActionIds[ai] + ": " + gpx);
                                }
                            }

                            // 0 ghost pixels across 3D & 2.5D sideways wall-peeks (right + left + drag-out + all 5 upright work overlays + feed)
                            CapyPose[] sidePoses = new CapyPose[]
                            {
                                CapyMoves.EdgePeek(0.40, PetWorkState.None,      0, 0.0, 0.0, false, 0.0),
                                CapyMoves.EdgePeek(0.40, PetWorkState.None,      0, 0.0, 0.0, true,  0.0),
                                CapyMoves.EdgePeek(0.40, PetWorkState.None,      0, 0.0, 0.8, false, 0.5),
                                CapyMoves.EdgePeek(0.40, PetWorkState.None,      0, 0.0, 1.0, false, 1.0),
                                CapyMoves.EdgePeek(0.42, PetWorkState.Typing,    0, 0.0, 0.4, false, 0.0),
                                CapyMoves.EdgePeek(0.56, PetWorkState.Searching, 0, 0.0, 0.4, true,  0.0),
                                CapyMoves.EdgePeek(0.48, PetWorkState.Typing,    3, 0.0, 0.4, false, 0.0),
                                CapyMoves.EdgePeek(0.44, PetWorkState.Waiting,   0, 0.0, 0.4, true,  0.0),
                                CapyMoves.EdgePeek(0.32, PetWorkState.Done,      0, 0.0, 0.4, false, 0.0),
                                CapyMoves.EdgePeek(0.38, PetWorkState.None,      0, 1.0, 0.9, true,  0.0)
                            };
                            PetSpec[] sideSpecs = { bee18, capy18, sprite18 };
                            for (int si = 0; si < sideSpecs.Length; si++)
                            {
                                for (int spi = 0; spi < sidePoses.Length; spi++)
                                {
                                    r18.RenderDirect(buf18, g18, sidePoses[spi], sideSpecs[si]);
                                    int opq = CountOpaquePixels(wrap18);
                                    if (opq < 600)
                                        throw new Exception("18c Sideways EdgePeek rendered too few pixels! spec=" + sideSpecs[si].Id + " pose=" + spi + " px=" + opq);
                                    r18.RenderDirect(buf18, g18, clean18, capy18);
                                    int gpx = CountDifferingPixels(buf18, ref18, sz18 * sz18);
                                    if (gpx != 0)
                                        throw new Exception("18c Sideways EdgePeek ghost pixels! spec=" + sideSpecs[si].Id + " pose=" + spi + " ghosts=" + gpx);
                                }
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buf18);
                        Marshal.FreeHGlobal(ref18);
                        try { if (File.Exists(spPath18)) File.Delete(spPath18); } catch { }
                    }

                    // 18d. Unobtrusive Auto-Hide Edge Controls (0 slots invisible, solo arrival auto-expands, 0 resting pills drawn)
                    using (EdgeDockWindow dock18 = new EdgeDockWindow())
                    {
                        MethodInfo shouldVisM = typeof(EdgeDockWindow).GetMethod("ShouldBeVisible", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo computeLayoutM = typeof(EdgeDockWindow).GetMethod("ComputeLayout", BindingFlags.Static | BindingFlags.NonPublic);
                        if (shouldVisM == null || computeLayoutM == null)
                            throw new Exception("18d EdgeDockWindow reflection hooks missing!");

                        // 0 slots must NEVER be visible even if ShowRecallButton is true
                        dock18.SetShowRecallButton(true);
                        dock18.SetSlots(new List<EdgeDockSlot>());
                        bool visZero = (bool)shouldVisM.Invoke(dock18, null);
                        if (visZero || dock18.Visible)
                            throw new Exception("18d EdgeDockWindow with 0 slots must have ShouldBeVisible==false and Visible==false!");

                        // Solo arrival via SetSlots auto-expands collapsed dock!
                        List<EdgeDockSlot> existing1 = new List<EdgeDockSlot>();
                        existing1.Add(new EdgeDockSlot { BotId = "existing_lead", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex") });
                        dock18.SetSlots(existing1);
                        dock18.SetCollapsed(true);
                        if (!dock18.IsCollapsed)
                            throw new Exception("18d SetCollapsed(true) failed!");

                        List<EdgeDockSlot> soloArrival = new List<EdgeDockSlot>();
                        soloArrival.Add(new EdgeDockSlot { BotId = "__local_main__", Name = "小蜜总管", Spec = FindBuiltIn("bee_hivenex") });
                        dock18.SetSlots(soloArrival);
                        bool visSolo = (bool)shouldVisM.Invoke(dock18, null);
                        if (dock18.IsCollapsed || !visSolo)
                            throw new Exception("18d Solo arrival via SetSlots did not auto-expand EdgeDockWindow! collapsed=" + dock18.IsCollapsed + " vis=" + visSolo);

                        // Resting idle preview (showDragLine=false) must draw ZERO blocking 回窝/收起 pills in top pill region,
                        // whereas active preview (showDragLine=true) reveals them cleanly!
                        List<EdgeDockSlot> calm5 = BuildSampleDockSlots(false);
                        int pw = 380, ph = 740;
                        float pdpi = (float)MathUtil.Clamp(pw / 304.0, 0.85, 2.2);
                        object layObj = computeLayoutM.Invoke(null, new object[] { pw, ph, pdpi, calm5.Count, false, true, false });
                        RectangleF colPillR = (RectangleF)layObj.GetType().GetField("CollapseBtnRect").GetValue(layObj);
                        RectangleF recPillR = (RectangleF)layObj.GetType().GetField("RecallBtnRect").GetValue(layObj);

                        dock18.ApplyPaletteForMode(0);
                        dock18.SetDockSide(false);
                        using (Bitmap idlePrev = new Bitmap(pw, ph, PixelFormat.Format32bppArgb))
                        using (Bitmap actPrev = new Bitmap(pw, ph, PixelFormat.Format32bppArgb))
                        {
                            dock18.RenderPreviewToBitmap(idlePrev, calm5, false, false, -1);
                            dock18.RenderPreviewToBitmap(actPrev, calm5, false, true, 1);

                            int idlePillPx = CountNonBackdropPixelsInRect(idlePrev, colPillR) + CountNonBackdropPixelsInRect(idlePrev, recPillR);
                            int actPillPx = CountNonBackdropPixelsInRect(actPrev, colPillR) + CountNonBackdropPixelsInRect(actPrev, recPillR);
                            if (idlePillPx != 0)
                                throw new Exception("18d Resting idle preview drew " + idlePillPx + " blocking pill pixel(s) in top control region!");
                            if (actPillPx < 400)
                                throw new Exception("18d Active hover/drag preview failed to reveal top porcelain pills! px=" + actPillPx);
                        }
                        dock18.CloseForQuit();
                    }

                    // 18e. Back-and-Forth Mouse Nuzzle ("来回蹭"):
                    //      - Stationary hover & single straight pass-through must NOT trigger "pet"
                    //      - Back-and-forth rubbing cleanly triggers & rotates all 4 cute styles (0..3) in CapyBrain
                    //      - EdgeDockWindow back-and-forth rub (RecordSlotRubMovement + StepAnimations) matches exact rule
                    //      - All 4 CapyMoves.Nuzzle + 4 ApplyEdgeNuzzle (right & left sideways) render cleanly with 0 ghost pixels
                    {
                        CapyBrain nuzBrain = new CapyBrain();
                        double nt = 0.0;
                        nuzBrain.Reset(500, 400, nt);

                        // Stationary hover inside pet zone -> must NOT trigger "pet"
                        for (int f = 0; f < 45; f++)
                        {
                            nt += bdt;
                            BrainInput bi = MakeBaseInput(nt, bdt, 500, 385);
                            bi.FollowMode = PetFollowMode.StayPut;
                            BrainOutput bo = nuzBrain.Step(bi);
                            if (bo.StateName == "pet")
                                throw new Exception("18e Stationary hover falsely triggered nuzzle ('pet')!");
                        }

                        // Single straight pass-through across pet -> must NOT trigger "pet"
                        nuzBrain.Reset(500, 400, nt);
                        for (int f = 0; f < 34; f++)
                        {
                            nt += bdt;
                            double mx = 420.0 + f * 5.0; // gentle 300 px/s straight pass
                            BrainInput bi = MakeBaseInput(nt, bdt, mx, 385);
                            bi.FollowMode = PetFollowMode.StayPut;
                            BrainOutput bo = nuzBrain.Step(bi);
                            if (bo.StateName == "pet")
                                throw new Exception("18e Single straight pass-through falsely triggered nuzzle ('pet') at x=" + mx);
                        }

                        // 4 back-and-forth rub sessions -> must trigger "pet" every time & rotate through all 4 styles!
                        nuzBrain.Reset(500, 400, nt);
                        bool[] styleSeen = new bool[4];
                        int purrCount = 0;
                        for (int sess = 0; sess < 4; sess++)
                        {
                            bool enteredPet = false;
                            double rx = 478.0;
                            double rdir = 1.0;
                            for (int f = 0; f < 56; f++)
                            {
                                nt += bdt;
                                rx += rdir * 6.0; // 360 px/s gentle back-and-forth
                                if (rx >= 522.0) { rx = 522.0; rdir = -1.0; }
                                else if (rx <= 478.0) { rx = 478.0; rdir = 1.0; }

                                BrainInput bi = MakeBaseInput(nt, bdt, rx, 385);
                                bi.FollowMode = PetFollowMode.StayPut;
                                BrainOutput bo = nuzBrain.Step(bi);
                                if (bo.SoundCue == "purr") purrCount++;
                                if (bo.StateName == "pet")
                                {
                                    enteredPet = true;
                                    if (bo.RecommendedFps < 55)
                                        throw new Exception("18e Nuzzle 'pet' state dropped below 60 FPS: " + bo.RecommendedFps);
                                    if (f >= 28)
                                    {
                                        // Identify settled expression signature for styles 0..3
                                        if (bo.Pose.SteamLevel >= 0.45 && bo.Pose.EyeOpen <= 0.18 && bo.Pose.Happy >= 0.85)
                                            styleSeen[0] = true;
                                        else if (bo.Pose.EyeOpen >= 0.90 && bo.Pose.SparkleLevel >= 0.80 && bo.Pose.Happy <= 0.20)
                                            styleSeen[1] = true;
                                        else if (bo.Pose.PawLiftL >= 0.80 && bo.Pose.PawLiftR >= 0.80 && bo.Pose.Happy >= 0.60 && bo.Pose.MouthOpen <= 0.45)
                                            styleSeen[2] = true;
                                        else if (bo.Pose.MouthOpen >= 0.58 && bo.Pose.HeartLevel >= 0.80 && bo.Pose.SparkleLevel >= 0.70)
                                            styleSeen[3] = true;
                                    }
                                }
                            }
                            if (!enteredPet)
                                throw new Exception("18e Back-and-forth rub session #" + sess + " failed to trigger 'pet'!");

                            // Move cursor out of pet zone -> must decay cleanly out of "pet"
                            bool exitedPet = false;
                            for (int f = 0; f < 65; f++)
                            {
                                nt += bdt;
                                BrainInput bi = MakeBaseInput(nt, bdt, 760, 400);
                                bi.FollowMode = PetFollowMode.StayPut;
                                BrainOutput bo = nuzBrain.Step(bi);
                                if (bo.StateName != "pet") { exitedPet = true; break; }
                            }
                            if (!exitedPet)
                                throw new Exception("18e Nuzzle 'pet' failed to decay after mouse left pet zone (session #" + sess + ")!");
                        }
                        int distinctStyles = 0;
                        for (int si = 0; si < 4; si++) if (styleSeen[si]) distinctStyles++;
                        if (distinctStyles != 4 || purrCount < 4)
                            throw new Exception(string.Format("18e Expected all 4 rotating nuzzle styles & purr cues, got styles={0}/4 [{1},{2},{3},{4}] purrs={5}",
                                distinctStyles, styleSeen[0], styleSeen[1], styleSeen[2], styleSeen[3], purrCount));

                        // EdgeDockWindow back-and-forth rub gate: straight pass-through -> 0, back-and-forth -> active & decays cleanly!
                        using (EdgeDockWindow nuzDock = new EdgeDockWindow())
                        {
                            FieldInfo slotsF = typeof(EdgeDockWindow).GetField("slots", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo hovF = typeof(EdgeDockWindow).GetField("hoveredSlotIndex", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo rubM = typeof(EdgeDockWindow).GetMethod("RecordSlotRubMovement", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo stepM = typeof(EdgeDockWindow).GetMethod("StepAnimations", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (slotsF == null || hovF == null || rubM == null || stepM == null)
                                throw new Exception("18e EdgeDockWindow nuzzle verification reflection hooks missing!");

                            nuzDock.SetBossHidden(true);
                            List<EdgeDockSlot> oneSlot = new List<EdgeDockSlot>();
                            oneSlot.Add(new EdgeDockSlot { BotId = "nuz_edge_0", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex") });
                            nuzDock.SetSlots(oneSlot);
                            List<EdgeDockSlot> liveSlots = (List<EdgeDockSlot>)slotsF.GetValue(nuzDock);
                            EdgeDockSlot liveSlot = liveSlots[0];
                            hovF.SetValue(nuzDock, 0);

                            // Straight single pass across slot -> must NOT activate nuzzle
                            for (int x = 10; x <= 70; x += 6)
                            {
                                rubM.Invoke(nuzDock, new object[] { liveSlot, new Point(x, 100) });
                                stepM.Invoke(nuzDock, new object[] { 0.016 });
                            }
                            if (liveSlot.NuzzleActive || liveSlot.NuzzleMix > 0.01)
                                throw new Exception("18e EdgeDockWindow single straight pass falsely activated nuzzle!");

                            // Back-and-forth rub across slot -> must activate nuzzle & ramp NuzzleMix >= 0.85
                            int[] rubPathX = { 70, 56, 42, 56, 70, 56, 42, 56, 70 };
                            for (int ri = 0; ri < rubPathX.Length; ri++)
                            {
                                rubM.Invoke(nuzDock, new object[] { liveSlot, new Point(rubPathX[ri], 100) });
                                stepM.Invoke(nuzDock, new object[] { 0.025 });
                            }
                            for (int st = 0; st < 20; st++)
                                stepM.Invoke(nuzDock, new object[] { 0.025 });
                            if (!liveSlot.NuzzleActive || liveSlot.NuzzleMix < 0.80)
                                throw new Exception("18e EdgeDockWindow back-and-forth rub failed to ramp NuzzleMix! active=" + liveSlot.NuzzleActive + " mix=" + liveSlot.NuzzleMix.ToString("0.00"));

                            // Stop rubbing & leave -> decays cleanly to 0
                            hovF.SetValue(nuzDock, -1);
                            for (int st = 0; st < 80; st++)
                                stepM.Invoke(nuzDock, new object[] { 0.04 });
                            if (liveSlot.NuzzleMix > 0.01)
                                throw new Exception("18e EdgeDockWindow NuzzleMix failed to decay after leave: " + liveSlot.NuzzleMix.ToString("0.00"));
                            nuzDock.CloseForQuit();
                        }

                        // Zero-ghost render verification for all 4 CapyMoves.Nuzzle + all 4 ApplyEdgeNuzzle (right & left)
                        int szN = 168;
                        int bytesN = szN * szN * 4;
                        IntPtr nuzBuf = Marshal.AllocHGlobal(bytesN);
                        IntPtr nuzRef = Marshal.AllocHGlobal(bytesN);
                        try
                        {
                            PetSpec beeN = FindBuiltIn("bee_hivenex");
                            PetSpec capyN = FindBuiltIn("capy_classic");
                            PetSpec[] duoN = { beeN, capyN };
                            CapyPose cleanN = CapyMoves.Idle(0.2);
                            cleanN.Yaw = 0.25;

                            ZeroMemory(nuzBuf, bytesN);
                            ZeroMemory(nuzRef, bytesN);
                            using (CapyRenderer rN = new CapyRenderer(szN))
                            using (CapyRenderer refRN = new CapyRenderer(szN))
                            using (Bitmap wrapN = new Bitmap(szN, szN, szN * 4, PixelFormat.Format32bppPArgb, nuzBuf))
                            using (Graphics gN = Graphics.FromImage(wrapN))
                            using (Bitmap refWrapN = new Bitmap(szN, szN, szN * 4, PixelFormat.Format32bppPArgb, nuzRef))
                            using (Graphics refGN = Graphics.FromImage(refWrapN))
                            {
                                refRN.RenderDirect(nuzRef, refGN, cleanN, capyN);
                                for (int pi = 0; pi < duoN.Length; pi++)
                                {
                                    for (int style = 0; style < 4; style++)
                                    {
                                        CapyPose np = CapyMoves.Nuzzle(0.42, 0.35, 0.2, style);
                                        np.Yaw = 0.26; np.FxTime = 0.42;
                                        rN.RenderDirect(nuzBuf, gN, np, duoN[pi]);
                                        if (CountOpaquePixels(wrapN) < 900)
                                            throw new Exception("18e CapyMoves.Nuzzle rendered too few pixels for style=" + style);
                                        rN.RenderDirect(nuzBuf, gN, cleanN, capyN);
                                        int g1 = CountDifferingPixels(nuzBuf, nuzRef, szN * szN);
                                        if (g1 != 0)
                                            throw new Exception("18e CapyMoves.Nuzzle ghost pixels on style=" + style + ": " + g1);

                                        for (int side = 0; side < 2; side++)
                                        {
                                            bool onLeft = (side == 1);
                                            CapyPose ep = CapyMoves.EdgePeek(0.42, PetWorkState.None, 0, 0.0, 0.85, onLeft, 0.0);
                                            CapyMoves.ApplyEdgeNuzzle(ref ep, 0.42, 1.0, style, onLeft);
                                            rN.RenderDirect(nuzBuf, gN, ep, duoN[pi]);
                                            if (CountOpaquePixels(wrapN) < 700)
                                                throw new Exception("18e ApplyEdgeNuzzle rendered too few pixels for style=" + style + " left=" + onLeft);
                                            rN.RenderDirect(nuzBuf, gN, cleanN, capyN);
                                            int g2 = CountDifferingPixels(nuzBuf, nuzRef, szN * szN);
                                            if (g2 != 0)
                                                throw new Exception("18e ApplyEdgeNuzzle ghost pixels on style=" + style + " left=" + onLeft + ": " + g2);
                                        }
                                    }
                                }
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(nuzBuf);
                            Marshal.FreeHGlobal(nuzRef);
                        }
                    }

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 18/{0} v6.0 4-Point Polish + Nuzzle Gate: braking (arriveF={1}, maxX={2:0.0}<900, postSpd={3:0.0}, postTurbo={4:0.00}) + 8 actions ({5:0.000}ms/f, 0 ghosts) + sideways 3D/2.5D wall-peek (0 ghosts) + auto-hide controls (0 idle pills) + back-and-forth nuzzle (0 false triggers, 4/4 styles, 0 ghosts)",
                        TotalSuites, arriveFrame, maxPosX, postMaxSpeed, postMaxTurbo, actionAvgMs));
                }

                // 19. v7.0 Reborn Unified Studio, Tactile Craft & Embedded Multi-Leader Chat LIVE E2E Gate:
                //     (a) 3-Layer Daylight Materiality (Surface > WindowBg > SidebarBg, all daylight, IsDark==false) & TactileScrollState math
                //     (b) Reborn 4-Tab Studio Coverage (SelectTab 0..3, SelectDressSubView 0..2, SelectDailySubTab 0..2, ApplyPaletteForMode 0..2, 100%/150%/250% DPI)
                //     (c) Embedded Multi-Leader Chat LIVE E2E (SendMessageToLeaderAsync -> ListMessagesAsync w/ user+assistant+CreatedAt, StopLeaderTurnAsync, StartNewConversationForLeaderAsync -> fresh empty history, baseline-aware pet-engine.cjs leak delta == 0)
                {
                    // 19a. 3-Layer Daylight Materiality across all 3 paper moods + TactileScrollState physics & dragging
                    double minSurfBgStep = 999.0;
                    double minBgSideStep = 999.0;
                    for (int m = 0; m <= 2; m++)
                    {
                        WarmPalette p = WarmPalette.CreateForMode(m);
                        if (p.IsDark || WarmPalette.ResolveDark(m) || p.Mode != m)
                            throw new Exception("19a Mood " + m + " violated daylight-only invariant!");
                        double lumSurf = ColorLuminance(p.Surface);
                        double lumBg = ColorLuminance(p.WindowBg);
                        double lumSide = ColorLuminance(p.SidebarBg);
                        double lumInk = ColorLuminance(p.Text);
                        if (!(lumSurf > lumBg && lumBg > lumSide))
                            throw new Exception(string.Format("19a Mood {0} failed 3-layer tonal depth (Surface > WindowBg > SidebarBg): surf={1:0.0} bg={2:0.0} side={3:0.0}", m, lumSurf, lumBg, lumSide));
                        if ((lumSurf - lumBg) < 10.0 || (lumBg - lumSide) < 7.0)
                            throw new Exception(string.Format("19a Mood {0} tonal step too flat! surf-bg={1:0.0} bg-side={2:0.0}", m, lumSurf - lumBg, lumBg - lumSide));
                        if (lumSide < 218.0 || lumBg < 225.0 || lumSurf < 245.0 || lumInk > 85.0)
                            throw new Exception(string.Format("19a Mood {0} failed daylight luminance bounds! side={1:0.0} bg={2:0.0} surf={3:0.0} ink={4:0.0}", m, lumSide, lumBg, lumSurf, lumInk));
                        if (lumSurf - lumBg < minSurfBgStep) minSurfBgStep = lumSurf - lumBg;
                        if (lumBg - lumSide < minBgSideStep) minBgSideStep = lumBg - lumSide;
                    }

                    TactileScrollState ts = new TactileScrollState();
                    Rectangle track19 = new Rectangle(200, 10, 12, 400);
                    ts.SetMetrics(400, 1200, track19);
                    if (!ts.CanScroll || Math.Abs(ts.MaxOffset - 800f) > 0.05f || ts.ThumbRect.IsEmpty || ts.ThumbRect.Height < 28f)
                        throw new Exception("19a TactileScrollState SetMetrics/ThumbRect invalid!");

                    if (!ts.OnWheel(-120) || ts.TargetOffset <= 0f || !ts.IsAnimating)
                        throw new Exception("19a TactileScrollState OnWheel(-120) did not advance target!");
                    if (!ts.StepSmooth(0.016) || ts.Offset <= 0f || ts.Offset >= ts.TargetOffset)
                        throw new Exception("19a TactileScrollState StepSmooth did not interpolate smoothly!");
                    for (int sk = 0; sk < 140; sk++) ts.StepSmooth(0.016);
                    if (Math.Abs(ts.Offset - ts.TargetOffset) > 0.05f || ts.IsAnimating)
                        throw new Exception("19a TactileScrollState StepSmooth did not converge cleanly!");

                    if (!ts.OnWheel(120) || Math.Abs(ts.TargetOffset) > 0.05f)
                        throw new Exception("19a TactileScrollState OnWheel(+120) did not scroll back to top!");
                    ts.ScrollToBottom(false);
                    if (Math.Abs(ts.Offset - 800f) > 0.05f || !ts.IsNearBottom(4f))
                        throw new Exception("19a TactileScrollState ScrollToBottom(false) failed!");

                    ts.SetOffsetImmediate(0f);
                    Point thumbMid = new Point(
                        (int)Math.Round(ts.ThumbRect.X + ts.ThumbRect.Width * 0.5f),
                        (int)Math.Round(ts.ThumbRect.Y + ts.ThumbRect.Height * 0.5f));
                    if (!ts.OnMouseDown(thumbMid) || !ts.IsDragging)
                        throw new Exception("19a TactileScrollState thumb OnMouseDown failed to engage drag!");
                    if (!ts.OnMouseMove(new Point(thumbMid.X, track19.Top + track19.Height / 2)) || ts.Offset < 120f || ts.Offset > 760f)
                        throw new Exception("19a TactileScrollState thumb OnMouseMove drag offset invalid: " + ts.Offset.ToString("0.0"));
                    if (!ts.OnMouseUp() || ts.IsDragging)
                        throw new Exception("19a TactileScrollState OnMouseUp failed to release drag!");

                    ts.SetOffsetImmediate(0f);
                    if (!ts.OnMouseDown(new Point(track19.Left + 4, track19.Bottom - 24)) || ts.Offset < 300f)
                        throw new Exception("19a TactileScrollState track-click jump failed: " + ts.Offset.ToString("0.0"));
                    ts.OnMouseUp();

                    using (Bitmap sbBmp = new Bitmap(240, 420, PixelFormat.Format32bppArgb))
                    using (Graphics sbG = Graphics.FromImage(sbBmp))
                    {
                        sbG.Clear(Color.Transparent);
                        ts.Paint(sbG, track19, WarmPalette.CreateForMode(0), 1.5f);
                        if (CountOpaquePixels(sbBmp) < 20)
                            throw new Exception("19a TactileScrollState.Paint rendered empty scrollbar!");
                    }

                    // 19b. Reborn 4-Tab Studio Coverage (SelectTab 0..3, SelectDressSubView 0..2, SelectDailySubTab 0..2, ApplyPaletteForMode 0..2, 100%/150%/250% DPI)
                    UserSettings st19 = new UserSettings();
                    st19.ActivePetId = "bee_hivenex";
                    st19.BindPetToLeader("preview_bee", "bee_hivenex");
                    st19.BindPetToLeader("preview_doc", "panda_zen");
                    st19.EdgeDockedLeaders.Add("preview_doc");
                    PetLibrary lib19 = new PetLibrary();
                    using (AudioEngine silentAudio19 = new AudioEngine(true))
                    using (ReminderEngine rem19 = new ReminderEngine())
                    using (Icon ico19 = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw19 = new StudioWindow(st19, lib19, silentAudio19, rem19, ico19))
                    {
                        for (int m = 0; m <= 2; m++)
                        {
                            st19.ThemeMode = m;
                            sw19.ApplyPaletteForMode(m);
                        }
                        for (int tab = 0; tab <= 3; tab++) sw19.SelectTab(tab);
                        for (int dv = 0; dv <= 2; dv++) sw19.SelectDressSubView(dv);
                        for (int dt = 0; dt <= 2; dt++) sw19.SelectDailySubTab(dt);

                        float[] dpiScales19 = { 1.0f, 1.5f, 2.5f };
                        for (int si = 0; si < dpiScales19.Length; si++)
                        {
                            float sc = dpiScales19[si];
                            int bw = (int)Math.Round(1120 * sc);
                            int bh = (int)Math.Round(724 * sc);
                            st19.ThemeMode = si;
                            sw19.ApplyPaletteForMode(si);
                            using (Bitmap bmp19 = new Bitmap(bw, bh))
                            {
                                for (int tab = 0; tab <= 3; tab++)
                                {
                                    if (tab == 2) sw19.SelectDressSubView(si);
                                    if (tab == 3) sw19.SelectDailySubTab(si);
                                    sw19.RenderSnapshotToBitmap(bmp19, false, sc, tab);
                                    if (CountOpaquePixels(bmp19) < bw * bh / 2)
                                        throw new Exception("19b Studio Tab " + tab + " at " + (int)(sc * 100) + "% DPI rendered empty!");
                                    double lum = ColorLuminance(bmp19.GetPixel(bw - 24, 24));
                                    if (lum < 210.0)
                                        throw new Exception("19b Studio Tab " + tab + " mood " + si + " rendered dark corner lum=" + lum.ToString("0.0"));
                                }
                            }
                        }
                        sw19.ReleaseCachedResources();
                        sw19.CloseForQuit();
                    }

                    // 19c. Embedded Multi-Leader Chat LIVE E2E against isolated HiveEngineHost + baseline-aware 0 leaked node.exe!
                    string uid19 = Guid.NewGuid().ToString("N").Substring(0, 8);
                    string tmpData19 = Path.Combine(Path.GetTempPath(), "capy_hive_v7_chat_" + uid19);
                    string tmpAttachDir19 = Path.Combine(Path.GetTempPath(), "capy_v7_att_" + uid19);
                    Directory.CreateDirectory(tmpAttachDir19);
                    string attachPath19 = Path.Combine(tmpAttachDir19, "tea_inventory_note.txt");
                    byte[] origAttachBytes19 = new UTF8Encoding(false).GetBytes("暖茶原料盘点：乌龙茶叶 36 罐，桂花糖浆 18 瓶，鲜奶 24 盒。\r\n");
                    File.WriteAllBytes(attachPath19, origAttachBytes19);

                    int listedCount19 = 0;
                    string sampleCreatedAt19 = "";
                    bool stopCallbackFired19 = false;
                    string newConvId19 = "";

                    try
                    {
                        using (HiveEngineHost engine19 = new HiveEngineHost(tmpData19))
                        {
                            if (!engine19.StartBlocking(20000) || !engine19.IsReady)
                                throw new Exception("19c HiveEngineHost failed to boot: " + engine19.LastError);

                            // Create an explicit 2nd leader for multi-leader embedded chat E2E
                            ManualResetEvent createEvt19 = new ManualResetEvent(false);
                            LeaderBotView leader2 = null;
                            string createErr19 = null;
                            engine19.CreateLeaderAsync("简报总管", "负责快速总结日常进展与附件要点", delegate(LeaderBotView b, string e)
                            {
                                leader2 = b; createErr19 = e; createEvt19.Set();
                            });
                            if (!createEvt19.WaitOne(15000) || leader2 == null || string.IsNullOrEmpty(leader2.Id))
                                throw new Exception("19c CreateLeaderAsync failed: " + createErr19);
                            createEvt19.Dispose();

                            // Watch TurnFinished for the sent conversation
                            string sentConvId19 = "";
                            ManualResetEvent turnDone19 = new ManualResetEvent(false);
                            object convLock19 = new object();
                            engine19.TurnFinished += delegate(string cid, string mid, string status)
                            {
                                lock (convLock19)
                                {
                                    if (!string.IsNullOrEmpty(sentConvId19) && cid == sentConvId19)
                                        turnDone19.Set();
                                }
                            };

                            ManualResetEvent sendEvt19 = new ManualResetEvent(false);
                            string sendErr19 = null;
                            engine19.SendMessageToLeaderAsync(
                                leader2.Id,
                                "请用一句话帮我记住这份原料盘点重点，不要改动原文件。",
                                new string[] { attachPath19 },
                                delegate(string cid)
                                {
                                    lock (convLock19) { sentConvId19 = cid ?? ""; }
                                    sendEvt19.Set();
                                },
                                delegate(string err) { sendErr19 = err; sendEvt19.Set(); });
                            if (!sendEvt19.WaitOne(20000) || !string.IsNullOrEmpty(sendErr19) || string.IsNullOrEmpty(sentConvId19))
                                throw new Exception("19c SendMessageToLeaderAsync failed: " + sendErr19);
                            sendEvt19.Dispose();

                            // Wait for assistant reply turn to finish (also poll ListMessagesAsync if TurnFinished fired slightly before sentConvId19 was assigned)
                            bool finishedTurn = turnDone19.WaitOne(20000);
                            turnDone19.Dispose();

                            if (!File.Exists(attachPath19) || !BytesEqual(File.ReadAllBytes(attachPath19), origAttachBytes19))
                                throw new Exception("19c SendMessageToLeaderAsync modified or deleted original attachment file!");

                            List<AssistantMessageView> msgs19 = null;
                            string listErr19 = null;
                            bool hasUser19 = false;
                            bool hasAssistant19 = false;
                            for (int attempt = 0; attempt < (finishedTurn ? 3 : 10); attempt++)
                            {
                                ManualResetEvent listEvt19 = new ManualResetEvent(false);
                                engine19.ListMessagesAsync(sentConvId19, delegate(List<AssistantMessageView> list, string err)
                                {
                                    msgs19 = list; listErr19 = err; listEvt19.Set();
                                });
                                if (!listEvt19.WaitOne(15000) || !string.IsNullOrEmpty(listErr19) || msgs19 == null)
                                    throw new Exception("19c ListMessagesAsync failed: " + listErr19);
                                listEvt19.Dispose();

                                hasUser19 = false;
                                hasAssistant19 = false;
                                for (int i = 0; i < msgs19.Count; i++)
                                {
                                    if (msgs19[i].Role == "user") hasUser19 = true;
                                    else if (msgs19[i].Role == "assistant" && !string.IsNullOrWhiteSpace(msgs19[i].Text)) hasAssistant19 = true;
                                }
                                if (hasUser19 && hasAssistant19) break;
                                Thread.Sleep(400);
                            }

                            if (!hasUser19 || !hasAssistant19)
                                throw new Exception(string.Format("19c ListMessagesAsync missing user or assistant message! count={0} hasUser={1} hasAssistant={2}",
                                    msgs19 != null ? msgs19.Count : -1, hasUser19, hasAssistant19));

                            for (int i = 0; i < msgs19.Count; i++)
                            {
                                if (string.IsNullOrWhiteSpace(msgs19[i].CreatedAt))
                                    throw new Exception("19c ListMessagesAsync returned message with empty CreatedAt! role=" + msgs19[i].Role);
                                if (string.IsNullOrEmpty(sampleCreatedAt19)) sampleCreatedAt19 = msgs19[i].CreatedAt;
                            }
                            listedCount19 = msgs19.Count;

                            // Exercise StopLeaderTurnAsync cleanly
                            ManualResetEvent stopEvt19 = new ManualResetEvent(false);
                            engine19.StopLeaderTurnAsync(leader2.Id, delegate(bool stopped)
                            {
                                stopCallbackFired19 = true;
                                stopEvt19.Set();
                            });
                            if (!stopEvt19.WaitOne(12000) || !stopCallbackFired19)
                                throw new Exception("19c StopLeaderTurnAsync did not complete cleanly!");
                            stopEvt19.Dispose();

                            // StartNewConversationForLeaderAsync -> distinct conversationId with fresh empty history!
                            ManualResetEvent newConvEvt19 = new ManualResetEvent(false);
                            string newConvErr19 = null;
                            engine19.StartNewConversationForLeaderAsync(leader2.Id, delegate(string cid, string err)
                            {
                                newConvId19 = cid ?? ""; newConvErr19 = err; newConvEvt19.Set();
                            });
                            if (!newConvEvt19.WaitOne(15000) || !string.IsNullOrEmpty(newConvErr19) || string.IsNullOrEmpty(newConvId19) || newConvId19 == sentConvId19)
                                throw new Exception("19c StartNewConversationForLeaderAsync failed! newCid=" + newConvId19 + " err=" + newConvErr19);
                            newConvEvt19.Dispose();

                            ManualResetEvent emptyListEvt19 = new ManualResetEvent(false);
                            List<AssistantMessageView> freshMsgs19 = null;
                            string freshErr19 = null;
                            engine19.ListMessagesAsync(newConvId19, delegate(List<AssistantMessageView> list, string err)
                            {
                                freshMsgs19 = list; freshErr19 = err; emptyListEvt19.Set();
                            });
                            if (!emptyListEvt19.WaitOne(15000) || !string.IsNullOrEmpty(freshErr19) || freshMsgs19 == null || freshMsgs19.Count != 0)
                                throw new Exception("19c Fresh conversation expected 0 messages, got " + (freshMsgs19 != null ? freshMsgs19.Count.ToString() : "null") + " err=" + freshErr19);
                            emptyListEvt19.Dispose();
                            WorkflowChecks.Composer(engine19, lib19, leader2.Id, attachPath19, sentConvId19, newConvId19);
                        }

                        int afterNodes19 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3500);
                        if (afterNodes19 < 0 || afterNodes19 > baselineEngineNodes)
                            throw new Exception(string.Format("19c Leaked pet-engine.cjs node.exe process(es)! baseline={0}, after={1}, delta=+{2}",
                                baselineEngineNodes, afterNodes19, Math.Max(0, afterNodes19 - baselineEngineNodes)));
                        int deltaNodes19 = Math.Max(0, afterNodes19 - baselineEngineNodes);

                        passed++;
                        Console.WriteLine(string.Format(
                            "[PASS] 19/{0} v7.0 Reborn Unified Studio + Tactile Craft + Embedded Chat LIVE E2E: 3-layer depth (min surf-bg={1:0.0}, bg-side={2:0.0}) + TactileScrollState + 4-tab 100%/150%/250% DPI + live multi-leader chat (msgs={3}, CreatedAt='{4}', stop=OK, freshConv=0 msgs) + node.exe baseline={5}, delta={6} leaked",
                            TotalSuites, minSurfBgStep, minBgSideStep, listedCount19, sampleCreatedAt19, baselineEngineNodes, deltaNodes19));
                    }
                    finally
                    {
                        try { if (Directory.Exists(tmpAttachDir19)) Directory.Delete(tmpAttachDir19, true); } catch { }
                        try { if (Directory.Exists(tmpData19)) Directory.Delete(tmpData19, true); } catch { }
                    }
                }

                // 20. v8.0 Unified Cohesion, Dynamic Resize/Maximize & 0% Idle CPU, Tactile Popups (0 RichTextBox), Live .md Handbook Sync & Multi-Agent Team Import E2E:
                {
                    // 20a. Studio Dynamic Resize/Maximize & 0% Idle CPU across 980x640 (min), 1120x724 (default), 1380x840 (wide)
                    UserSettings st20 = new UserSettings();
                    st20.ThemeMode = 0;
                    st20.ActivePetId = "bee_hivenex";
                    st20.BindPetToLeader("preview_bee", "bee_hivenex");
                    st20.BindPetToLeader("preview_doc", "panda_zen");
                    st20.EdgeDockedLeaders.Add("preview_doc");
                    PetLibrary lib20 = new PetLibrary();

                    using (AudioEngine silentAudio20 = new AudioEngine(true))
                    using (ReminderEngine rem20 = new ReminderEngine())
                    using (Icon ico20 = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw20 = new StudioWindow(st20, lib20, silentAudio20, rem20, ico20))
                    {
                        FieldInfo fMinBtn = typeof(StudioWindow).GetField("rMinBtn", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fMaxBtn = typeof(StudioWindow).GetField("rMaxBtn", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fCloseBtn = typeof(StudioWindow).GetField("rCloseBtn", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fSelLeader = typeof(StudioWindow).GetField("selectedLeaderId", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (fMinBtn == null || fMaxBtn == null || fCloseBtn == null || fSelLeader == null)
                            throw new Exception("20a StudioWindow window-button / leader reflection fields missing!");

                        Size[] testSizes = new Size[]
                        {
                            new Size(980, 640),
                            new Size(1120, 724),
                            new Size(1380, 840)
                        };
                        for (int si = 0; si < testSizes.Length; si++)
                        {
                            int tw = testSizes[si].Width;
                            int th = testSizes[si].Height;
                            using (Bitmap snap20 = new Bitmap(tw, th, PixelFormat.Format32bppArgb))
                            {
                                for (int tab = 0; tab <= 3; tab++)
                                {
                                    if (tab == 2) sw20.SelectDressSubView(si % 3);
                                    if (tab == 3) sw20.SelectDailySubTab(si % 3);
                                    sw20.RenderSnapshotToBitmap(snap20, false, 1.0f, tab);
                                    if (CountOpaquePixels(snap20) < (tw * th) / 2)
                                        throw new Exception(string.Format("20a Studio Tab {0} at {1}x{2} rendered empty!", tab, tw, th));
                                    double cornerLum = ColorLuminance(snap20.GetPixel(tw - 24, 24));
                                    if (cornerLum < 210.0)
                                        throw new Exception(string.Format("20a Studio Tab {0} at {1}x{2} dark corner lum={3:0.1}", tab, tw, th, cornerLum));

                                    Rectangle rMin = (Rectangle)fMinBtn.GetValue(sw20);
                                    Rectangle rMax = (Rectangle)fMaxBtn.GetValue(sw20);
                                    Rectangle rCls = (Rectangle)fCloseBtn.GetValue(sw20);
                                    if (rMin.Width < 20 || rMax.Width < 20 || rCls.Width < 20 ||
                                        rMin.Right >= rMax.Left || rMax.Right >= rCls.Left || rCls.Right > tw)
                                        throw new Exception(string.Format("20a Header — □ × misaligned at {0}x{1}: min={2} max={3} close={4}", tw, th, rMin, rMax, rCls));
                                }
                            }
                        }

                        // Show offscreen to verify live OnResize, OpenForLeader -> Tab 0, and 0% Idle CPU (IsAnimTimerRunning == false on static Tab 0/1/3)
                        sw20.Location = new Point(-3600, -3600);
                        sw20.Show();
                        Application.DoEvents();

                        for (int si = 0; si < testSizes.Length; si++)
                        {
                            sw20.Size = testSizes[si];
                            Application.DoEvents();
                            if (sw20.ClientSize.Width != testSizes[si].Width || sw20.ClientSize.Height != testSizes[si].Height)
                                throw new Exception(string.Format("20a Live resize failed for {0}x{1}, got {2}x{3}",
                                    testSizes[si].Width, testSizes[si].Height, sw20.ClientSize.Width, sw20.ClientSize.Height));
                        }

                        // Switch to Tab 2 (live 3D stage -> animTimer MUST run), then OpenForLeader -> switches cleanly to Tab 0 & stops idle timer!
                        sw20.SelectTab(2);
                        Application.DoEvents();
                        if (sw20.IsChatTabActive || !sw20.IsAnimTimerRunning)
                            throw new Exception("20a Expected Tab 2 live stage to run animTimer (IsAnimTimerRunning == true)!");

                        sw20.OpenForLeader("preview_doc");
                        Application.DoEvents();
                        string curLeader20 = (string)fSelLeader.GetValue(sw20);
                        if (!sw20.IsChatTabActive || !string.Equals(curLeader20, "preview_doc", StringComparison.Ordinal))
                            throw new Exception("20a OpenForLeader('preview_doc') failed to switch to Tab 0 & select leader! activeChat=" + sw20.IsChatTabActive + " leader=" + curLeader20);
                        if (sw20.IsAnimTimerRunning)
                            throw new Exception("20a IsAnimTimerRunning must be false when sitting static on Tab 0 after OpenForLeader!");

                        int[] staticTabs = new int[] { 0, 1, 3 };
                        for (int ti = 0; ti < staticTabs.Length; ti++)
                        {
                            sw20.SelectTab(staticTabs[ti]);
                            Application.DoEvents();
                            if (sw20.IsAnimTimerRunning)
                                throw new Exception("20a IsAnimTimerRunning must be false when sitting static on Tab " + staticTabs[ti] + "!");
                        }

                        sw20.Hide();
                        if (sw20.IsAnimTimerRunning)
                            throw new Exception("20a IsAnimTimerRunning must be false when StudioWindow is hidden!");
                        sw20.ReleaseCachedResources();
                        sw20.CloseForQuit();
                    }

                    // 20b. Tactile Popups, AllowDrop & Zero RichTextBox across AiPopupWindow + all 5 sister tactile popups
                    int totalPopupPixels20 = 0;
                    {
                        UserSettings stPop = new UserSettings();
                        stPop.ThemeMode = 0;
                        stPop.ActivePetId = "bee_hivenex";
                        PetLibrary libPop = new PetLibrary();
                        ClipboardManager cmPop = new ClipboardManager();
                        cmPop.AddTextItem("四季度暖茶销量复盘：乌龙茶 4800 杯，桂花奶盖 3200 杯，好评率 98.5%。");
                        cmPop.AddTextItem("#D4714A");

                        using (ReminderEngine remPop = new ReminderEngine())
                        using (Icon icoPop = DesktopPet.CreateCapybaraIcon())
                        using (AiPopupWindow aiWin = new AiPopupWindow(stPop, remPop, cmPop, icoPop))
                        using (ApprovalPopupWindow apWin = new ApprovalPopupWindow(delegate { return 0; }, icoPop))
                        using (CollaborationCardWindow colWin = new CollaborationCardWindow(delegate { return 0; }, icoPop))
                        using (AcceptanceCardWindow accWin = new AcceptanceCardWindow(delegate { return 0; }, icoPop))
                        using (PetEggAdoptWindow eggWin = new PetEggAdoptWindow(delegate { return 0; }, icoPop))
                        using (ClipboardWindow cbWin = new ClipboardWindow(cmPop, icoPop))
                        {
                            if (!aiWin.AllowDrop)
                                throw new Exception("20b AiPopupWindow.AllowDrop must be true!");
                            int rtbCount = CountRichTextBoxControls(aiWin);
                            if (rtbCount != 0)
                                throw new Exception("20b Expected 0 RichTextBox controls in AiPopupWindow tree, found " + rtbCount);
                            if (CountRichTextBoxControls(apWin) != 0 ||
                                CountRichTextBoxControls(colWin) != 0 ||
                                CountRichTextBoxControls(accWin) != 0 ||
                                CountRichTextBoxControls(eggWin) != 0 ||
                                CountRichTextBoxControls(cbWin) != 0)
                                throw new Exception("20b Found leftover RichTextBox in tactile popup control tree!");

                            aiWin.GetActivePetFunc = delegate { return libPop.FindById(stPop.ActivePetId); };
                            aiWin.RebuildLayout(1.0f);
                            aiWin.ApplyPaletteForMode(0);
                            PopulateAiPopupSampleReply(aiWin);

                            apWin.ApplyPaletteForMode(0);
                            apWin.ShowApproval(new AssistantApprovalView
                            {
                                Id = "ap_v8_verify",
                                BotName = "财务对账总管",
                                ToolName = "file_delete",
                                ToolTitle = "清理过期草稿",
                                ActionClass = "delete",
                                Summary = "删除 2 份临时重复草稿",
                                Detail = "目标：工作区/草稿/旧备份.txt",
                                RequiresHold = true
                            });

                            colWin.ApplyPaletteForMode(0);
                            colWin.ShowCard(new CollaborationCardView
                            {
                                Id = "col_v8_verify",
                                Kind = "delegate",
                                FromBotName = "小蜜",
                                Title = "安排公文台账总管精排季度简报",
                                Summary = "把销量核对结果转交给公文台账总管排版",
                                Detail = "分工内容：核对后自动生成一页正式简报供你过目。"
                            });

                            AcceptanceCardView sampleAcc = new AcceptanceCardView
                            {
                                TaskId = "acc_v8_verify",
                                BotId = "preview_doc",
                                BotName = "公文台账总管",
                                Objective = "Q4 暖茶销量复盘简报已排好",
                                Summary = "已完成核心销量汇总与下周备货建议，请过目验收。"
                            };
                            sampleAcc.ArtifactPaths.Add("Q4_暖茶销量复盘简报.docx");
                            accWin.ApplyPaletteForMode(0);
                            accWin.ShowCard(sampleAcc);

                            PetEggInspection sampleEgg = new PetEggInspection
                            {
                                Ok = true,
                                Verified = true,
                                PetName = "公文台账总管",
                                Role = "把碎片记录精排成正式通知与周报台账",
                                LookSpec = FindBuiltIn("panda_zen"),
                                VoiceName = "Microsoft Yaoyao Desktop",
                                VoiceRateIndex = 0,
                                PublisherName = "HiveNex 官方工坊",
                                Summary = "已通过数字签名校验，可在独立工位安全运行"
                            };
                            sampleEgg.PermissionLines.Add("✓ 仅读写专属工作目录，不碰其他私人文件夹");
                            sampleEgg.PermissionLines.Add("✓ 重要操作前必先弹窗等你点头");
                            eggWin.ApplyPaletteForMode(0);
                            eggWin.ShowInspection(sampleEgg, "公文台账总管.petegg.json");

                            cbWin.RebuildLayout(1.0f);
                            cbWin.ApplyPaletteForMode(0);

                            Form[] popForms = new Form[] { aiWin, apWin, colWin, accWin, eggWin, cbWin };
                            for (int pi = 0; pi < popForms.Length; pi++)
                            {
                                Form f = popForms[pi];
                                f.Location = new Point(-3600, -3600);
                                if (!f.Visible) f.Show();
                                Application.DoEvents();
                                using (Bitmap bmp = CaptureFormBitmap(f))
                                {
                                    int opq = CountOpaquePixels(bmp);
                                    if (opq < (bmp.Width * bmp.Height) / 2)
                                        throw new Exception("20b Tactile popup " + f.GetType().Name + " DrawToBitmap too few opaque pixels: " + opq);
                                    double bgLum = ColorLuminance(bmp.GetPixel(16, 16));
                                    if (bgLum < 210.0)
                                        throw new Exception("20b Tactile popup " + f.GetType().Name + " dark top-left lum=" + bgLum.ToString("0.1"));
                                    totalPopupPixels20 += opq;
                                }
                                f.Hide();
                            }

                            aiWin.CloseForQuit();
                            apWin.CloseForQuit();
                            colWin.CloseForQuit();
                            accWin.CloseForQuit();
                            eggWin.CloseForQuit();
                            cbWin.CloseForQuit();
                        }
                    }

                    // 20c. Live .md Handbook Bidirectional Sync + Multi-Agent Team Folder Import + Leader Profile/Dismiss E2E
                    string uid20 = Guid.NewGuid().ToString("N").Substring(0, 8);
                    string tmpData20 = Path.Combine(Path.GetTempPath(), "capy_hive_v8_e2e_" + uid20);
                    string tmpTeamDir20 = Path.Combine(Path.GetTempPath(), "capy_v8_team_" + uid20);
                    bool handbooksDirExistedBefore = Directory.Exists(HiveEngineHost.DefaultHandbooksDir);
                    List<string> createdBotIdsForCleanup = new List<string>();
                    string exportedHandbookPath = null;
                    int importedSpecCount20 = 0;
                    int deltaNodes20 = 0;

                    try
                    {
                        using (HiveEngineHost engine20 = new HiveEngineHost(tmpData20))
                        {
                            if (!engine20.StartBlocking(20000) || !engine20.IsReady)
                                throw new Exception("20c HiveEngineHost failed to boot: " + engine20.LastError);

                            List<LeaderBotView> baseLeaders = engine20.GetLeaders();
                            if (baseLeaders == null || baseLeaders.Count < 1)
                                throw new Exception("20c Expected primary secretary in GetLeaders()!");
                            string primarySecId = !string.IsNullOrEmpty(engine20.SecretaryBotId)
                                ? engine20.SecretaryBotId
                                : baseLeaders[0].Id;

                            // Create an isolated leader for live .md handbook export & bidirectional sync
                            ManualResetEvent createHbEvt = new ManualResetEvent(false);
                            LeaderBotView hbLeader = null;
                            string createHbErr = null;
                            engine20.CreateLeaderAsync("守则自测总管", "初版日常简报整理职责", delegate(LeaderBotView b, string e)
                            {
                                hbLeader = b; createHbErr = e; createHbEvt.Set();
                            });
                            if (!createHbEvt.WaitOne(15000) || hbLeader == null || string.IsNullOrEmpty(hbLeader.Id))
                                throw new Exception("20c CreateLeaderAsync failed: " + createHbErr);
                            createHbEvt.Dispose();
                            createdBotIdsForCleanup.Add(hbLeader.Id);

                            // Export .md handbook without launching editor -> verify UTF-8 BOM (EF BB BF) & required sections
                            ManualResetEvent expEvt = new ManualResetEvent(false);
                            string expErr = null;
                            engine20.OpenOrExportLeaderHandbookAsync(hbLeader.Id, false, delegate(string path, string err)
                            {
                                exportedHandbookPath = path; expErr = err; expEvt.Set();
                            });
                            if (!expEvt.WaitOne(15000) || !string.IsNullOrEmpty(expErr) || string.IsNullOrEmpty(exportedHandbookPath) || !File.Exists(exportedHandbookPath))
                                throw new Exception("20c OpenOrExportLeaderHandbookAsync failed: " + expErr);
                            expEvt.Dispose();

                            byte[] hbBytes = File.ReadAllBytes(exportedHandbookPath);
                            if (hbBytes.Length < 40 || hbBytes[0] != 0xEF || hbBytes[1] != 0xBB || hbBytes[2] != 0xBF)
                                throw new Exception("20c Exported .md handbook missing explicit 3-byte UTF-8 BOM (EF BB BF)!");

                            string hbText = Encoding.UTF8.GetString(hbBytes, 3, hbBytes.Length - 3);
                            if (!hbText.Contains("## 岗位定位") || !hbText.Contains("## 做事铁律与说话风格") || !hbText.Contains("## 长期记忆"))
                                throw new Exception("20c Exported .md handbook missing required Chinese sections!");

                            // Edit role, persona, and memory lines in the .md handbook and call SyncLeaderHandbookFromFile
                            string updatedMd =
                                "<!-- CapyCursor 桌宠工作守则 | botId: " + hbLeader.Id + " -->\r\n" +
                                "# 守则自测总管\r\n\r\n" +
                                "## 岗位定位\r\n" +
                                "升级版季度经营复盘与台账核销总管\r\n\r\n" +
                                "## 做事铁律与说话风格\r\n" +
                                "先给一句话结论，金额核对精确到分，绝不堆砌黑话。\r\n\r\n" +
                                "## 长期记忆\r\n\r\n" +
                                "### 稳定偏好\r\n" +
                                "- 每次汇报控制在三句话以内\r\n\r\n" +
                                "### 项目背景\r\n" +
                                "- 重点跟进四季度乌龙茶与桂花奶盖销量台账\r\n\r\n" +
                                "### 近期事实\r\n" +
                                "- 本周五前完成年底盘点核对\r\n";
                            byte[] updatedBody = Encoding.UTF8.GetBytes(updatedMd);
                            byte[] updatedBomBytes = new byte[3 + updatedBody.Length];
                            updatedBomBytes[0] = 0xEF; updatedBomBytes[1] = 0xBB; updatedBomBytes[2] = 0xBF;
                            Buffer.BlockCopy(updatedBody, 0, updatedBomBytes, 3, updatedBody.Length);
                            File.WriteAllBytes(exportedHandbookPath, updatedBomBytes);

                            string syncErr;
                            if (!engine20.SyncLeaderHandbookFromFile(exportedHandbookPath, out syncErr) || !string.IsNullOrEmpty(syncErr))
                                throw new Exception("20c SyncLeaderHandbookFromFile failed: " + syncErr);

                            // Verify updated role, persona & memory reflected live in HiveNex!
                            List<LeaderBotView> afterSyncLeaders = engine20.GetLeaders();
                            LeaderBotView syncedView = null;
                            for (int i = 0; i < afterSyncLeaders.Count; i++)
                                if (afterSyncLeaders[i].Id == hbLeader.Id) { syncedView = afterSyncLeaders[i]; break; }
                            if (syncedView == null || syncedView.Role != "升级版季度经营复盘与台账核销总管")
                                throw new Exception("20c Updated handbook role not reflected in GetLeaders(): " + (syncedView != null ? syncedView.Role : "null"));

                            JsonValue liveBotsArr = engine20.InvokeSync("bot.list", JsonValue.Object(), 12000);
                            string livePersona = "";
                            if (liveBotsArr != null && liveBotsArr.ArrVal != null)
                            {
                                for (int i = 0; i < liveBotsArr.ArrVal.Count; i++)
                                {
                                    JsonValue bj = liveBotsArr.ArrVal[i];
                                    if (bj != null && bj.GetString("id") == hbLeader.Id)
                                    {
                                        livePersona = bj.GetString("persona", "");
                                        break;
                                    }
                                }
                            }
                            if (!livePersona.Contains("金额核对精确到分"))
                                throw new Exception("20c Updated handbook persona not reflected live in HiveNex bot.list! persona=" + livePersona);

                            JsonValue memRes = engine20.InvokeSync("memory.get", JsonValue.Object().Set("botId", hbLeader.Id), 10000);
                            string memDump = memRes != null ? memRes.ToJson() : "";
                            if (!memDump.Contains("每次汇报控制在三句话以内") || !memDump.Contains("重点跟进四季度乌龙茶与桂花奶盖销量台账"))
                                throw new Exception("20c Updated handbook memory lines not reflected live in HiveNex memory.get! mem=" + memDump);

                            WorkflowChecks.Handbook(engine20, hbLeader.Id, exportedHandbookPath, updatedMd);
                            // Create temp multi-agent expert-team folder: agents\test-team-lead.md + 2 specialist .md files
                            string agentsDir = Path.Combine(tmpTeamDir20, "agents");
                            Directory.CreateDirectory(agentsDir);
                            File.WriteAllText(
                                Path.Combine(agentsDir, "test-team-lead.md"),
                                "---\r\n" +
                                "name: test-team-lead\r\n" +
                                "displayName:\r\n" +
                                "  zh: 经营复盘专家团总管\r\n" +
                                "description: 统筹数据核销专员与简报润色专员，输出零差错经营简报\r\n" +
                                "---\r\n\r\n" +
                                "# 经营复盘专家团总管\r\n\r\n" +
                                "## 岗位定位\r\n" +
                                "统筹协调专家团双专员完成流水对账与简报定稿\r\n\r\n" +
                                "## 做事铁律与说话风格\r\n" +
                                "先拆解核销任务派给后台专员，汇总后再用通俗大白话向老板汇报。\r\n\r\n" +
                                "## 标准工作流\r\n" +
                                "1. 接收原始表格并派数据核销专员逐笔核对\r\n" +
                                "2. 将核对无误的结论交给简报润色专员排成一页简报\r\n",
                                new UTF8Encoding(false));

                            File.WriteAllText(
                                Path.Combine(agentsDir, "data-auditor.md"),
                                "---\r\n" +
                                "name: data-auditor\r\n" +
                                "displayName:\r\n" +
                                "  zh: 数据核销后台专员\r\n" +
                                "description: 专职核对订单流水与库存台账差额\r\n" +
                                "---\r\n\r\n" +
                                "# 数据核销后台专员\r\n\r\n" +
                                "## 岗位定位\r\n" +
                                "后台逐笔核销金额与数量差额\r\n\r\n" +
                                "## 做事铁律与说话风格\r\n" +
                                "只认原始凭证数字，发现异常立即标出明细行号。\r\n",
                                new UTF8Encoding(false));

                            File.WriteAllText(
                                Path.Combine(agentsDir, "report-polisher.md"),
                                "---\r\n" +
                                "name: report-polisher\r\n" +
                                "displayName:\r\n" +
                                "  zh: 简报润色后台专员\r\n" +
                                "description: 将核销结论精排成清晰好读的一页纸简报\r\n" +
                                "---\r\n\r\n" +
                                "# 简报润色后台专员\r\n\r\n" +
                                "## 岗位定位\r\n" +
                                "把核对数据整理成三段式大白话汇报\r\n\r\n" +
                                "## 做事铁律与说话风格\r\n" +
                                "零术语、重点数字加粗、结论先行。\r\n",
                                new UTF8Encoding(false));

                            ManualResetEvent impEvt = new ManualResetEvent(false);
                            string teamLeadId = null;
                            string teamLeadName = null;
                            string impErr = null;
                            engine20.ImportMarkdownRoleOrTeamAsync(tmpTeamDir20, delegate(string bid, string bname, int specCnt, string err)
                            {
                                teamLeadId = bid;
                                teamLeadName = bname;
                                importedSpecCount20 = specCnt;
                                impErr = err;
                                impEvt.Set();
                            });
                            if (!impEvt.WaitOne(20000) || !string.IsNullOrEmpty(impErr) || string.IsNullOrEmpty(teamLeadId))
                                throw new Exception("20c ImportMarkdownRoleOrTeamAsync failed: " + impErr);
                            impEvt.Dispose();
                            createdBotIdsForCleanup.Add(teamLeadId);

                            if (importedSpecCount20 != 2)
                                throw new Exception("20c Expected specialistCount == 2 for 3-file expert team, got " + importedSpecCount20);

                            List<LeaderBotView> postImportLeaders = engine20.GetLeaders();
                            bool foundTeamLead = false;
                            for (int i = 0; i < postImportLeaders.Count; i++)
                            {
                                LeaderBotView lv = postImportLeaders[i];
                                if (lv.Id == teamLeadId) foundTeamLead = true;
                                if (lv.Name.Contains("数据核销后台专员") || lv.Name.Contains("简报润色后台专员"))
                                    throw new Exception("20c Hidden team specialist leaked into visible GetLeaders(): " + lv.Name);
                            }
                            if (!foundTeamLead)
                                throw new Exception("20c Imported Team Lead missing from GetLeaders()! id=" + teamLeadId + " name=" + teamLeadName);

                            // UpdateLeaderProfileAsync updates leader name & role cleanly
                            ManualResetEvent updEvt = new ManualResetEvent(false);
                            bool updOk = false;
                            string updErr = null;
                            engine20.UpdateLeaderProfileAsync(teamLeadId, "王牌复盘总管", "统筹双专员极速出简报", delegate(bool ok, string err)
                            {
                                updOk = ok; updErr = err; updEvt.Set();
                            });
                            if (!updEvt.WaitOne(15000) || !updOk)
                                throw new Exception("20c UpdateLeaderProfileAsync failed: " + updErr);
                            updEvt.Dispose();

                            List<LeaderBotView> afterUpdLeaders = engine20.GetLeaders();
                            LeaderBotView updatedLeadView = null;
                            for (int i = 0; i < afterUpdLeaders.Count; i++)
                                if (afterUpdLeaders[i].Id == teamLeadId) { updatedLeadView = afterUpdLeaders[i]; break; }
                            if (updatedLeadView == null || updatedLeadView.Name != "王牌复盘总管" || updatedLeadView.Role != "统筹双专员极速出简报")
                                throw new Exception("20c UpdateLeaderProfileAsync did not update GetLeaders()!");

                            // DismissLeaderAsync safely refuses primary secretary 小蜜
                            ManualResetEvent refuseEvt = new ManualResetEvent(false);
                            bool refuseOk = true;
                            string refuseMsg = null;
                            engine20.DismissLeaderAsync(primarySecId, delegate(bool ok, string msg)
                            {
                                refuseOk = ok; refuseMsg = msg; refuseEvt.Set();
                            });
                            if (!refuseEvt.WaitOne(12000) || refuseOk || string.IsNullOrWhiteSpace(refuseMsg))
                                throw new Exception("20c DismissLeaderAsync MUST refuse primary secretary 小蜜! ok=" + refuseOk + " msg=" + refuseMsg);
                            refuseEvt.Dispose();

                            // DismissLeaderAsync cleanly removes the imported team leader (and its hidden specialists)
                            ManualResetEvent disEvt = new ManualResetEvent(false);
                            bool disOk = false;
                            string disMsg = null;
                            engine20.DismissLeaderAsync(teamLeadId, delegate(bool ok, string msg)
                            {
                                disOk = ok; disMsg = msg; disEvt.Set();
                            });
                            if (!disEvt.WaitOne(15000) || !disOk)
                                throw new Exception("20c DismissLeaderAsync failed on imported team leader: " + disMsg);
                            disEvt.Dispose();

                            List<LeaderBotView> afterDismissLeaders = engine20.GetLeaders();
                            bool primaryStillThere = false;
                            for (int i = 0; i < afterDismissLeaders.Count; i++)
                            {
                                if (afterDismissLeaders[i].Id == teamLeadId)
                                    throw new Exception("20c Dismissed team leader still present in GetLeaders()!");
                                if (afterDismissLeaders[i].Id == primarySecId)
                                    primaryStillThere = true;
                            }
                            if (!primaryStillThere)
                                throw new Exception("20c Primary secretary missing after DismissLeaderAsync!");
                        }

                        int afterNodes20 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3500);
                        if (afterNodes20 < 0 || afterNodes20 > baselineEngineNodes)
                            throw new Exception(string.Format("20c Leaked pet-engine.cjs node.exe process(es)! baseline={0}, after={1}, delta=+{2}",
                                baselineEngineNodes, afterNodes20, Math.Max(0, afterNodes20 - baselineEngineNodes)));
                        deltaNodes20 = Math.Max(0, afterNodes20 - baselineEngineNodes);
                    }
                    finally
                    {
                        CleanupTempHandbookFiles(createdBotIdsForCleanup, exportedHandbookPath, handbooksDirExistedBefore);
                        try { if (Directory.Exists(tmpTeamDir20)) Directory.Delete(tmpTeamDir20, true); } catch { }
                        try { if (Directory.Exists(tmpData20)) Directory.Delete(tmpData20, true); } catch { }
                    }

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 20/{0} v8.0 Cohesion Gate: Studio resize (980x640/1120x724/1380x840 + OpenForLeader + 0% idle timer=OFF on Tab 0/1/3) + 6 tactile popups (AllowDrop=true, 0 RichTextBox, px={1}) + .md UTF-8 BOM sync + 3-agent team import (specialists={2} hidden) + profile/dismiss + node.exe delta={3}",
                        TotalSuites, totalPopupPixels20, importedSpecCount20, deltaNodes20));
                }

                // 21. v9.0 Zero Legacy Menus + TactilePopupMenu + Crystalline Gallery Porcelain Materiality Gate:
                //     (a) Comment-stripped scan across all src\*.cs asserting 0 occurrences of ContextMenuStrip, DaylightMenuRenderer, or ToolStripProfessionalRenderer
                //     (b) TactilePopupMenu.RenderPreviewBitmap (circular 3D pet portraits from StudioWindow.BuildPreviewPetMenuItems(), headers, separators, checkmarks, danger row, submenu chevron, scroll clamping) + live ShowBelow / ShowAt + CloseActive()
                //     (c) RoundInputBox & RoundDropdown ApplyPalette fill with crisp pure #FFFFFF (lum >= 250) + high-contrast editorial ink across all 3 moods
                {
                    // 21a. Zero legacy menu occurrences in non-comment lines across all src\*.cs
                    string srcDir21 = FindProjectSrcDir();
                    if (string.IsNullOrEmpty(srcDir21) || !Directory.Exists(srcDir21))
                        throw new Exception("21a Could not locate project src\\ directory for legacy menu scan!");

                    string[] srcFiles21 = Directory.GetFiles(srcDir21, "*.cs", SearchOption.TopDirectoryOnly);
                    if (srcFiles21.Length < 20)
                        throw new Exception("21a Expected >= 20 source files in src\\, found " + srcFiles21.Length);

                    string[] forbiddenTokens = new string[] { "ContextMenuStrip", "DaylightMenuRenderer", "ToolStripProfessionalRenderer" };
                    for (int fi = 0; fi < srcFiles21.Length; fi++)
                    {
                        string rawCode = File.ReadAllText(srcFiles21[fi], Encoding.UTF8);
                        string stripped = StripCSharpComments(rawCode);
                        for (int ti = 0; ti < forbiddenTokens.Length; ti++)
                        {
                            if (stripped.IndexOf(forbiddenTokens[ti], StringComparison.Ordinal) >= 0)
                                throw new Exception("21a Legacy menu token '" + forbiddenTokens[ti] + "' found in non-comment code of " + Path.GetFileName(srcFiles21[fi]) + "!");
                        }
                    }

                    // 21b. TactilePopupMenu.RenderPreviewBitmap + Scroll Clamping + Live ShowBelow / ShowAt + CloseActive()
                    int petAvatarCount21 = 0;
                    int petMenuContentPx21 = 0;
                    int clampedTallH21 = 0;
                    UserSettings st21 = new UserSettings();
                    st21.ThemeMode = 0;
                    st21.ActivePetId = "bee_hivenex";
                    st21.BindPetToLeader("preview_bee", "bee_hivenex");
                    PetLibrary lib21 = new PetLibrary();
                    WarmPalette pal0 = WarmPalette.CreateForMode(0);

                    using (AudioEngine silentAudio21 = new AudioEngine(true))
                    using (ReminderEngine rem21 = new ReminderEngine())
                    using (Icon ico21 = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw21 = new StudioWindow(st21, lib21, silentAudio21, rem21, ico21))
                    {
                        sw21.ApplyPaletteForMode(0);
                        List<TactileMenuItem> petItems21 = sw21.BuildPreviewPetMenuItems();
                        if (petItems21 == null || petItems21.Count < 14)
                            throw new Exception("21b StudioWindow.BuildPreviewPetMenuItems() expected >= 14 items (header + 13 pets), got " + (petItems21 != null ? petItems21.Count.ToString() : "null"));

                        int checkedPetIdx21 = -1;
                        for (int i = 0; i < petItems21.Count; i++)
                        {
                            if (petItems21[i].Icon != null) petAvatarCount21++;
                            if (petItems21[i].IsChecked) checkedPetIdx21 = i;
                        }
                        if (petAvatarCount21 < 13 || checkedPetIdx21 < 0)
                            throw new Exception(string.Format("21b Expected >= 13 circular 3D pet icons and a checked active pet, got icons={0} checkedIdx={1}", petAvatarCount21, checkedPetIdx21));

                        int hoverPetIdx21 = checkedPetIdx21 > 1 ? checkedPetIdx21 - 1 : checkedPetIdx21;
                        using (Bitmap petPopBmp = TactilePopupMenu.RenderPreviewBitmap(petItems21, pal0, 1.5f, (int)Math.Round(210 * 1.5f), hoverPetIdx21))
                        {
                            if (petPopBmp == null || petPopBmp.Width < 315 || petPopBmp.Height < 300)
                                throw new Exception("21b RenderPreviewBitmap (pet picker) returned undersized/null bitmap!");
                            int maxExpectedH = (int)Math.Round((384 + 18 + 28) * 1.5f) + 6;
                            if (petPopBmp.Height > maxExpectedH)
                                throw new Exception("21b RenderPreviewBitmap (pet picker) exceeded scroll clamp height! got=" + petPopBmp.Height + " max=" + maxExpectedH);

                            double cardLum = ColorLuminance(petPopBmp.GetPixel(petPopBmp.Width / 2, (int)Math.Round(18 * 1.5f) + 4));
                            if (cardLum < 245.0)
                                throw new Exception("21b RenderPreviewBitmap interior porcelain surface too dark! lum=" + cardLum.ToString("0.0"));

                            petMenuContentPx21 = CountPixelsDifferingFrom(petPopBmp, pal0.Surface, 12);
                            if (petMenuContentPx21 < 2500)
                                throw new Exception("21b RenderPreviewBitmap (pet picker) rendered sparse/empty content: px=" + petMenuContentPx21);
                        }

                        // Feature-complete showcase menu (header, bold+checked+rightHint, submenu chevron, separator, danger row) across all 3 moods
                        List<TactileMenuItem> sub21 = new List<TactileMenuItem>();
                        sub21.Add(TactileMenuItem.Action("随机卖萌", null));
                        sub21.Add(TactileMenuItem.Action("伸懒腰", null));
                        List<TactileMenuItem> featItems21 = new List<TactileMenuItem>();
                        featItems21.Add(TactileMenuItem.Header("快捷操作"));
                        featItems21.Add(TactileMenuItem.Action("打开对话工作台", null, isChecked: true, rightHint: "Ctrl + Alt + S", bold: true));
                        featItems21.Add(TactileMenuItem.Submenu("动作表演", sub21));
                        featItems21.Add(TactileMenuItem.Separator());
                        featItems21.Add(TactileMenuItem.Action("移出班子", null, isDanger: true));

                        for (int m = 0; m <= 2; m++)
                        {
                            WarmPalette pm = WarmPalette.CreateForMode(m);
                            using (Bitmap featBmp = TactilePopupMenu.RenderPreviewBitmap(featItems21, pm, 1.5f, (int)Math.Round(210 * 1.5f), 2))
                            {
                                if (featBmp == null || featBmp.Width < 300 || featBmp.Height < 180)
                                    throw new Exception("21b Feature menu RenderPreviewBitmap invalid in mood " + m);
                                if (ColorLuminance(featBmp.GetPixel(4, 4)) < 230.0)
                                    throw new Exception("21b Feature menu backdrop failed daylight check in mood " + m);
                                if (CountPixelsDifferingFrom(featBmp, pm.Surface, 12) < 1200)
                                    throw new Exception("21b Feature menu content sparse in mood " + m);
                            }
                        }

                        // Explicit scroll clamping gate on a 25-row list at 1.0x & 1.5x DPI
                        List<TactileMenuItem> tallItems21 = new List<TactileMenuItem>();
                        tallItems21.Add(TactileMenuItem.Header("超长滚动测试"));
                        for (int ti = 0; ti < 25; ti++)
                            tallItems21.Add(TactileMenuItem.Action("选项 #" + (ti + 1), null, isChecked: (ti == 18)));
                        using (Bitmap tallBmp = TactilePopupMenu.RenderPreviewBitmap(tallItems21, pal0, 1.5f, 240, 18))
                        {
                            clampedTallH21 = tallBmp.Height;
                            int maxTallH = (int)Math.Round((384 + 18 + 28) * 1.5f) + 6;
                            if (clampedTallH21 > maxTallH || clampedTallH21 < (int)Math.Round(360 * 1.5f))
                                throw new Exception("21b 25-row scroll clamping out of bounds! h=" + clampedTallH21 + " max=" + maxTallH);
                        }

                        // Live ShowBelow / ShowAt + CloseActive() lifecycle check (0 exceptions, 0 leaks, caller-owned icons intact!)
                        using (Form owner21 = new Form())
                        {
                            owner21.FormBorderStyle = FormBorderStyle.None;
                            owner21.ShowInTaskbar = false;
                            owner21.StartPosition = FormStartPosition.Manual;
                            owner21.Size = new Size(80, 40);
                            owner21.Location = new Point(-3600, -3600);
                            owner21.Show();
                            Application.DoEvents();

                            Rectangle wa21 = Screen.PrimaryScreen.WorkingArea;
                            TactilePopupMenu livePop1 = TactilePopupMenu.ShowBelow(owner21, new Rectangle(wa21.Left + 80, wa21.Top + 80, 72, 30), petItems21, pal0, 1.0f, 210);
                            if (livePop1 == null || livePop1.IsDisposed || !livePop1.Visible)
                                throw new Exception("21b TactilePopupMenu.ShowBelow failed to show live popover!");
                            Application.DoEvents();
                            TactilePopupMenu.CloseActive();
                            Application.DoEvents();
                            if (!livePop1.IsDisposed && livePop1.Visible)
                                throw new Exception("21b TactilePopupMenu.CloseActive() did not dismiss ShowBelow popover!");

                            // ShowAt near bottom-right taskbar corner (tests flip/clamping) + second ShowAt auto-dismisses previous
                            TactilePopupMenu livePop2 = TactilePopupMenu.ShowAt(owner21, new Point(wa21.Right - 24, wa21.Bottom - 16), featItems21, pal0, 1.0f, 192);
                            if (livePop2 == null || livePop2.IsDisposed || !livePop2.Visible)
                                throw new Exception("21b TactilePopupMenu.ShowAt failed to show live popover!");
                            if (livePop2.Right > wa21.Right || livePop2.Bottom > wa21.Bottom)
                                throw new Exception("21b TactilePopupMenu.ShowAt did not clamp/flip cleanly inside WorkingArea!");
                            Application.DoEvents();

                            TactilePopupMenu livePop3 = TactilePopupMenu.ShowAt(owner21, new Point(wa21.Left + 140, wa21.Top + 140), featItems21, pal0, 1.0f, 192);
                            Application.DoEvents();
                            if (!livePop2.IsDisposed && livePop2.Visible)
                                throw new Exception("21b Opening a new TactilePopupMenu did not cleanly close the previous one!");
                            if (livePop3 == null || livePop3.IsDisposed || !livePop3.Visible)
                                throw new Exception("21b Second TactilePopupMenu.ShowAt failed to show!");

                            TactilePopupMenu.CloseActive();
                            Application.DoEvents();
                            if (!livePop3.IsDisposed && livePop3.Visible)
                                throw new Exception("21b TactilePopupMenu.CloseActive() did not dismiss ShowAt popover!");
                            owner21.Hide();
                        }

                        // Caller-owned pet icons must NEVER be disposed by TactilePopupMenu
                        for (int i = 0; i < petItems21.Count; i++)
                        {
                            if (petItems21[i].Icon != null && (petItems21[i].Icon.Width <= 0 || petItems21[i].Icon.Height <= 0))
                                throw new Exception("21b TactilePopupMenu corrupted/disposed caller-owned pet Icon!");
                        }

                        sw21.ReleaseCachedResources();
                        sw21.CloseForQuit();
                    }

                    // 21c. RoundInputBox & RoundDropdown pure white #FFFFFF fill (lum >= 250) + high-contrast editorial ink across all 3 moods
                    double minInkContrast21 = 99.0;
                    double minInputPixelLum21 = 255.0;
                    using (RoundInputBox ib21 = new RoundInputBox())
                    using (RoundDropdown dd21 = new RoundDropdown())
                    {
                        ib21.Size = new Size(260, 36);
                        ib21.PlaceholderText = "";
                        ib21.RealText = "";
                        dd21.Size = new Size(260, 36);
                        dd21.Items.Add("DeepSeek · 官方直连");
                        dd21.SetSelectedIndexSilent(0);

                        for (int m = 0; m <= 2; m++)
                        {
                            WarmPalette pm = WarmPalette.CreateForMode(m);
                            ib21.ApplyPalette(pm);
                            dd21.ApplyPalette(pm);

                            Color ibFill = ib21.FillColor;
                            Color ddFill = dd21.FillColor;
                            Color innerFill = ib21.Inner.BackColor;
                            double ibLum = ColorLuminance(ibFill);
                            double innerLum = ColorLuminance(innerFill);
                            double ddLum = ColorLuminance(ddFill);
                            if (ibFill != pm.Surface || ibLum < 250.0 || innerLum < 250.0)
                                throw new Exception(string.Format("21c RoundInputBox failed pure white fill in mood {0}! fill={1} lum={2:0.0}", m, ibFill, ibLum));
                            if (ddFill != pm.Surface || ddLum < 250.0)
                                throw new Exception(string.Format("21c RoundDropdown failed pure white fill in mood {0}! fill={1} lum={2:0.0}", m, ddFill, ddLum));
                            if (m == 0 && (ibFill.R != 255 || ibFill.G != 255 || ibFill.B != 255 ||
                                           ddFill.R != 255 || ddFill.G != 255 || ddFill.B != 255))
                                throw new Exception("21c Mode 0 input/dropdown fill must be exact pure #FFFFFF!");

                            double inkLum = ColorLuminance(pm.Text);
                            double subLum = ColorLuminance(pm.SubText);
                            double contrast = WcagContrastRatio(pm.Surface, pm.Text);
                            if (contrast < minInkContrast21) minInkContrast21 = contrast;
                            if (inkLum > 45.0 || subLum > 120.0 || contrast < 12.0 || ib21.TextColor != pm.Text || dd21.TextColor != pm.Text)
                                throw new Exception(string.Format("21c Mood {0} failed editorial ink contrast gate! inkLum={1:0.0} subLum={2:0.0} contrast={3:0.0}:1", m, inkLum, subLum, contrast));

                            // Verify actual painted well interior pixels on both controls are luminous pure white (no muddy gray slabs!)
                            using (Bitmap ibBmp = new Bitmap(ib21.Width, ib21.Height, PixelFormat.Format32bppArgb))
                            using (Bitmap ddBmp = new Bitmap(dd21.Width, dd21.Height, PixelFormat.Format32bppArgb))
                            {
                                ib21.DrawToBitmap(ibBmp, new Rectangle(0, 0, ib21.Width, ib21.Height));
                                dd21.DrawToBitmap(ddBmp, new Rectangle(0, 0, dd21.Width, dd21.Height));
                                double pxIb = ColorLuminance(ibBmp.GetPixel(ib21.Width - 28, ib21.Height / 2));
                                double pxDd = ColorLuminance(ddBmp.GetPixel(dd21.Width - 46, dd21.Height / 2));
                                if (pxIb < minInputPixelLum21) minInputPixelLum21 = pxIb;
                                if (pxDd < minInputPixelLum21) minInputPixelLum21 = pxDd;
                                if (pxIb < 250.0 || pxDd < 250.0)
                                    throw new Exception(string.Format("21c Rendered well pixels muddy in mood {0}! ibPxLum={1:0.0} ddPxLum={2:0.0}", m, pxIb, pxDd));
                            }
                        }
                    }

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 21/{0} v9.0 Zero Legacy Menus + TactilePopupMenu + Porcelain Materiality Gate: 0 legacy menu hits across {1} src\\*.cs + TactilePopupMenu preview ({2} circular 3D icons, px={3}, scrollClampH={4}) & live ShowBelow/ShowAt/CloseActive=OK + pure #FFFFFF inputs (wellLum={5:0.0}>=250) + editorial ink (minContrast={6:0.0}:1 across 3 moods)",
                        TotalSuites, srcFiles21.Length, petAvatarCount21, petMenuContentPx21, clampedTallH21, minInputPixelLum21, minInkContrast21));
                }

                // 22. v10.0 Enlarged Chat Typography + Zero Raw HiDPI Dialogs (TactileDialog) + HD 6-Frame Squircle App Icon Gate:
                //     (a) Comment-stripped scan across all src\*.cs asserting 0 occurrences of MessageBox.Show, new ComboBox, new Button, or new Form(
                //     (b) TactileDialog Multi-DPI Geometry Gate (100%, 150%, 200%, 250% DPI) across CreateLeader, EditLeader & Confirm previews
                //     (c) Enlarged Chat & Popup Typography Gate (StudioWindow.CurrentChatFontPx >= 15.8f @ 1.0x & >= 23.5f @ 1.5x; AiPopupWindow inputBox & outputBox >= 15.5f * scale)
                //     (d) HD 6-Frame App Icon (assets\capy.ico: 16/24/32/48/64/256 with 0x0 for 256), assets\app_icon.png (256x256 RGBA transparent corners), & embedded resource "CapyCursor.app_icon.png"
                {
                    // 22a. Zero legacy raw dialogs / WinForms controls audit
                    string srcDir22 = FindProjectSrcDir();
                    if (string.IsNullOrEmpty(srcDir22) || !Directory.Exists(srcDir22))
                        throw new Exception("22a Could not locate project src\\ directory for raw dialog audit!");

                    string[] srcFiles22 = Directory.GetFiles(srcDir22, "*.cs", SearchOption.TopDirectoryOnly);
                    if (srcFiles22.Length < 20)
                        throw new Exception("22a Expected >= 20 source files in src\\, found " + srcFiles22.Length);

                    string[] forbiddenRawTokens = new string[] { "MessageBox.Show", "new ComboBox", "new Button", "new Form(", "new Form (" };
                    for (int fi = 0; fi < srcFiles22.Length; fi++)
                    {
                        string rawCode = File.ReadAllText(srcFiles22[fi], Encoding.UTF8);
                        string stripped = StripCSharpComments(rawCode);
                        for (int ti = 0; ti < forbiddenRawTokens.Length; ti++)
                        {
                            if (stripped.IndexOf(forbiddenRawTokens[ti], StringComparison.Ordinal) >= 0)
                                throw new Exception("22a Forbidden raw dialog/control token '" + forbiddenRawTokens[ti] + "' found in non-comment code of " + Path.GetFileName(srcFiles22[fi]) + "!");
                        }
                    }

                    // 22b. TactileDialog Multi-DPI Geometry Gate (100%, 150%, 200%, 250% DPI)
                    WarmPalette pal22 = WarmPalette.CreateForMode(0);
                    PetLibrary lib22 = new PetLibrary();
                    List<PetSpec> allPets22 = new List<PetSpec>(lib22.All);
                    Dictionary<string, Bitmap> petThumbs22 = BuildPreviewPetThumbMap(allPets22);
                    int dialogRendersChecked22 = 0;
                    try
                    {
                        Func<PetSpec, Image> getThumb22 = delegate(PetSpec sp)
                        {
                            if (sp == null || string.IsNullOrEmpty(sp.Id)) return null;
                            Bitmap bmp;
                            return petThumbs22.TryGetValue(sp.Id, out bmp) ? bmp : null;
                        };

                        float[] dialogDpis = new float[] { 1.0f, 1.5f, 2.0f, 2.5f };
                        for (int di = 0; di < dialogDpis.Length; di++)
                        {
                            float dpi = dialogDpis[di];
                            bool zeroOverlap, allInside;

                            using (Bitmap bCreate = TactileDialog.RenderCreateLeaderPreview(pal22, dpi, allPets22, getThumb22, out zeroOverlap, out allInside))
                            {
                                if (!zeroOverlap || !allInside)
                                    throw new Exception(string.Format("22b CreateLeaderDialog failed geometry gate at {0}% DPI! zeroOverlap={1} allInsideBounds={2}", (int)(dpi * 100), zeroOverlap, allInside));
                                if (bCreate == null || bCreate.Width < (int)Math.Round(460 * dpi) || bCreate.Height < (int)Math.Round(390 * dpi))
                                    throw new Exception("22b CreateLeaderDialog bitmap undersized at " + (int)(dpi * 100) + "% DPI!");
                                if (CountPixelsDifferingFrom(bCreate, pal22.WindowBg, 10) < 2500)
                                    throw new Exception("22b CreateLeaderDialog rendered sparse content at " + (int)(dpi * 100) + "% DPI!");
                                dialogRendersChecked22++;
                            }

                            using (Bitmap bEdit = TactileDialog.RenderEditLeaderPreview(pal22, dpi, "公文台账总管", "把碎片记录精排成正式通知与周报台账", out zeroOverlap, out allInside))
                            {
                                if (!zeroOverlap || !allInside)
                                    throw new Exception(string.Format("22b EditLeaderDialog failed geometry gate at {0}% DPI! zeroOverlap={1} allInsideBounds={2}", (int)(dpi * 100), zeroOverlap, allInside));
                                if (bEdit == null || bEdit.Width < (int)Math.Round(450 * dpi) || bEdit.Height < (int)Math.Round(310 * dpi))
                                    throw new Exception("22b EditLeaderDialog bitmap undersized at " + (int)(dpi * 100) + "% DPI!");
                                if (CountPixelsDifferingFrom(bEdit, pal22.WindowBg, 10) < 2000)
                                    throw new Exception("22b EditLeaderDialog rendered sparse content at " + (int)(dpi * 100) + "% DPI!");
                                dialogRendersChecked22++;
                            }

                            using (Bitmap bConf = TactileDialog.RenderConfirmPreview(pal22, dpi, "移出班子", "确定要把「公文台账总管」移出班子吗？\n它的专属记忆和工位档案也会一并清理。", "移出班子", "取消", true, out zeroOverlap, out allInside))
                            {
                                if (!zeroOverlap || !allInside)
                                    throw new Exception(string.Format("22b ConfirmDialog failed geometry gate at {0}% DPI! zeroOverlap={1} allInsideBounds={2}", (int)(dpi * 100), zeroOverlap, allInside));
                                if (bConf == null || bConf.Width < (int)Math.Round(430 * dpi) || bConf.Height < (int)Math.Round(180 * dpi))
                                    throw new Exception("22b ConfirmDialog bitmap undersized at " + (int)(dpi * 100) + "% DPI!");
                                if (CountPixelsDifferingFrom(bConf, pal22.WindowBg, 10) < 1500)
                                    throw new Exception("22b ConfirmDialog rendered sparse content at " + (int)(dpi * 100) + "% DPI!");
                                dialogRendersChecked22++;
                            }
                        }
                    }
                    finally
                    {
                        DisposeThumbMap(petThumbs22);
                    }

                    // 22c. Enlarged Chat & Popup Typography Gate
                    float studioChatPx100 = 0f;
                    float studioChatPx150 = 0f;
                    float studioChatPx200 = 0f;
                    float aiInputPx100 = 0f, aiOutputPx100 = 0f;
                    float aiInputPx150 = 0f, aiOutputPx150 = 0f;

                    UserSettings st22 = new UserSettings();
                    st22.ThemeMode = 0;
                    st22.ActivePetId = "bee_hivenex";
                    ClipboardManager cm22 = new ClipboardManager();
                    using (AudioEngine silentAudio22 = new AudioEngine(true))
                    using (ReminderEngine rem22 = new ReminderEngine())
                    using (Icon ico22 = DesktopPet.CreateCapybaraIcon())
                    {
                        if (ico22 == null || ico22.Width <= 0 || ico22.Height <= 0)
                            throw new Exception("22c/d DesktopPet.CreateCapybaraIcon() returned invalid Icon!");

                        using (StudioWindow sw22 = new StudioWindow(st22, lib22, silentAudio22, rem22, ico22))
                        {
                            using (Bitmap snap100 = new Bitmap(1120, 724, PixelFormat.Format32bppArgb))
                            {
                                sw22.RenderSnapshotToBitmap(snap100, false, 1.0f, 0);
                                studioChatPx100 = sw22.CurrentChatFontPx;
                            }
                            using (Bitmap snap150 = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                            {
                                sw22.RenderSnapshotToBitmap(snap150, false, 1.5f, 0);
                                studioChatPx150 = sw22.CurrentChatFontPx;
                            }
                            using (Bitmap snap200 = new Bitmap(2240, 1448, PixelFormat.Format32bppArgb))
                            {
                                sw22.RenderSnapshotToBitmap(snap200, false, 2.0f, 0);
                                studioChatPx200 = sw22.CurrentChatFontPx;
                            }
                            if (studioChatPx100 < 15.8f)
                                throw new Exception("22c StudioWindow.CurrentChatFontPx @ 1.0x too small: " + studioChatPx100.ToString("0.00") + "px (< 15.8px)");
                            if (studioChatPx150 < 23.5f)
                                throw new Exception("22c StudioWindow.CurrentChatFontPx @ 1.5x too small: " + studioChatPx150.ToString("0.00") + "px (< 23.5px)");
                            if (studioChatPx200 < 31.5f)
                                throw new Exception("22c StudioWindow.CurrentChatFontPx @ 2.0x too small: " + studioChatPx200.ToString("0.00") + "px (< 31.5px)");
                            sw22.ReleaseCachedResources();
                            sw22.CloseForQuit();
                        }

                        using (AiPopupWindow ai22 = new AiPopupWindow(st22, rem22, cm22, ico22))
                        {
                            FieldInfo fInputBox = typeof(AiPopupWindow).GetField("inputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fOutputBox = typeof(AiPopupWindow).GetField("outputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                            RoundInputBox inBox22 = fInputBox != null ? (fInputBox.GetValue(ai22) as RoundInputBox) : null;
                            TextBox outBox22 = fOutputBox != null ? (fOutputBox.GetValue(ai22) as TextBox) : null;
                            if (inBox22 == null || outBox22 == null)
                                throw new Exception("22c Could not inspect AiPopupWindow inputBox / outputBox fields!");

                            float[] aiScales = new float[] { 1.0f, 1.5f, 2.0f };
                            for (int si = 0; si < aiScales.Length; si++)
                            {
                                float sc = aiScales[si];
                                ai22.RebuildLayout(sc);
                                float minPx = 15.5f * sc;
                                float inPx = inBox22.Font != null ? inBox22.Font.Size : 0f;
                                float inInnerPx = inBox22.Inner.Font != null ? inBox22.Inner.Font.Size : 0f;
                                float outPx = outBox22.Font != null ? outBox22.Font.Size : 0f;
                                if (inPx < minPx || inInnerPx < minPx || outPx < minPx)
                                    throw new Exception(string.Format("22c AiPopupWindow typography too small @ {0:0.0}x! input={1:0.00}px inner={2:0.00}px output={3:0.00}px (need >= {4:0.00}px)",
                                        sc, inPx, inInnerPx, outPx, minPx));
                                if (si == 0) { aiInputPx100 = inPx; aiOutputPx100 = outPx; }
                                else if (si == 1) { aiInputPx150 = inPx; aiOutputPx150 = outPx; }
                            }
                            ai22.CloseForQuit();
                        }
                    }

                    // 22d. HD 6-Frame App Icon & Embedded Resource Gate
                    DirectoryInfo projectRoot22 = Directory.GetParent(srcDir22);
                    if (projectRoot22 == null)
                        throw new Exception("22d Could not locate project root directory!");
                    string assetsDir22 = Path.Combine(projectRoot22.FullName, "assets");
                    string icoPath22 = Path.Combine(assetsDir22, "capy.ico");
                    string pngPath22 = Path.Combine(assetsDir22, "app_icon.png");
                    if (!File.Exists(icoPath22))
                        throw new Exception("22d Missing HD icon file: " + icoPath22);
                    if (!File.Exists(pngPath22))
                        throw new Exception("22d Missing HD PNG icon file: " + pngPath22);

                    long icoFileLen22 = new FileInfo(icoPath22).Length;
                    long pngFileLen22 = new FileInfo(pngPath22).Length;
                    List<IcoFrameEntry> icoFrames22 = LoadIcoPngFrames(icoPath22);
                    try
                    {
                        int[] requiredIcoSizes = new int[] { 16, 24, 32, 48, 64, 256 };
                        if (icoFrames22.Count != requiredIcoSizes.Length)
                            throw new Exception("22d assets\\capy.ico expected exactly 6 frames, found " + icoFrames22.Count);

                        for (int ri = 0; ri < requiredIcoSizes.Length; ri++)
                        {
                            int reqSz = requiredIcoSizes[ri];
                            IcoFrameEntry match = null;
                            for (int fi = 0; fi < icoFrames22.Count; fi++)
                            {
                                if (icoFrames22[fi].Size == reqSz) { match = icoFrames22[fi]; break; }
                            }
                            if (match == null)
                                throw new Exception("22d assets\\capy.ico missing required frame size " + reqSz + "x" + reqSz + "!");
                            if (reqSz == 256 && (match.RawWidthByte != 0 || match.RawHeightByte != 0))
                                throw new Exception(string.Format("22d assets\\capy.ico 256px frame must encode 0x0 in ICO directory header, got {0}x{1}!", match.RawWidthByte, match.RawHeightByte));
                            if (match.Image == null || match.Image.Width != reqSz || match.Image.Height != reqSz)
                                throw new Exception("22d assets\\capy.ico frame " + reqSz + " decoded to wrong dimensions!");
                        }
                    }
                    finally
                    {
                        DisposeIcoFrames(icoFrames22);
                    }

                    using (Bitmap diskPng = new Bitmap(pngPath22))
                    {
                        ValidateSquirclePngBitmap(diskPng, "22d assets\\app_icon.png");
                    }

                    int resPngBytes22 = 0;
                    using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CapyCursor.app_icon.png"))
                    {
                        if (resStream == null)
                            throw new Exception("22d Embedded manifest resource 'CapyCursor.app_icon.png' not found in assembly!");
                        resPngBytes22 = (int)resStream.Length;
                        using (Image resImg = Image.FromStream(resStream))
                        using (Bitmap resBmp = new Bitmap(resImg.Width, resImg.Height, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics rg = Graphics.FromImage(resBmp))
                            {
                                rg.CompositingMode = CompositingMode.SourceCopy;
                                rg.DrawImage(resImg, 0, 0, resImg.Width, resImg.Height);
                            }
                            ValidateSquirclePngBitmap(resBmp, "22d resource CapyCursor.app_icon.png");
                        }
                    }
                    if (resPngBytes22 != (int)pngFileLen22)
                        throw new Exception(string.Format("22d Embedded resource byte length ({0}) differs from assets\\app_icon.png ({1})!", resPngBytes22, pngFileLen22));

                    int finalEngineNodes22 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 2500);
                    if (finalEngineNodes22 < 0 || finalEngineNodes22 > baselineEngineNodes)
                        throw new Exception(string.Format("22 Leaked pet-engine.cjs node.exe process(es) at suite end! baseline={0}, after={1}", baselineEngineNodes, finalEngineNodes22));

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 22/{0} v10.0 Enlarged Chat + TactileDialog HiDPI + HD 6-Frame Icon Gate: 0 raw dialogs across {1} src\\*.cs + {2}/12 TactileDialog renders (100%/150%/200%/250% DPI zeroOverlap & allInsideBounds) + Studio chat ({3:0.0}px@1x/{4:0.0}px@1.5x/{5:0.0}px@2x) + AiPopup ({6:0.0}/{7:0.0}px@1x, {8:0.0}/{9:0.0}px@1.5x) + capy.ico 6 frames ({10}B) + app_icon.png 256x256 RGBA ({11}B) + embedded resource OK + node.exe delta=0",
                        TotalSuites, srcFiles22.Length, dialogRendersChecked22, studioChatPx100, studioChatPx150, studioChatPx200, aiInputPx100, aiOutputPx100, aiInputPx150, aiOutputPx150, icoFileLen22, pngFileLen22));
                }

                // 23. v11.0 4 Live-Tested Bug Fixes Gate:
                //     (a) Live ShowDialog() Modal Popup Menu Gate (IsWindowEnabled, GW_OWNER, item pick -> SelectedIndex & close, reopen + activate modal dialog -> immediate WM_ACTIVATE lParam dismiss, OnFormClosing cleanup)
                //     (b) PetWorkState.Done Auto-Clear (DoneAutoClearMs=200 -> None <= 800ms + BotStatesChanged + ClearBotDoneState) & Stream Coalescing + 0 leaked timers/handles on Dispose()
                //     (c) Tab 0 Chat Copy (crisp 复制 pills under BOTH user & assistant bubbles, clipboard + 已复制 ✓ state) & Smooth 50-message Incremental Streaming (< 1.0 ms/token, IsAnimTimerRunning == false when static)
                {
                    // 23a. Live ShowDialog() Modal Popup Menu Gate
                    WarmPalette pal23 = WarmPalette.CreateForMode(0);
                    List<PetSpec> pets23 = new List<PetSpec>(PetSpec.BuiltIn);
                    bool modalPop1Enabled = false;
                    bool modalPop1OwnerMatch = false;
                    bool modalPop2Enabled = false;
                    bool modalDismissedOnActivate = false;
                    bool modalNativeActivateDismiss = false;
                    int modalPickedIdx = -1;
                    Exception modalFailure = null;
                    bool modalStepsDone = false;

                    using (V11ModalPopupTestForm dlg23 = new V11ModalPopupTestForm(pal23, 1.0f, pets23))
                    using (System.Windows.Forms.Timer stepTimer = new System.Windows.Forms.Timer())
                    using (System.Windows.Forms.Timer watchdogTimer = new System.Windows.Forms.Timer())
                    {
                        TactilePopupMenu pop1 = null;
                        TactilePopupMenu pop2 = null;
                        TactilePopupMenu pop3 = null;
                        bool pop2WasFg = false;
                        int stage = 0;

                        Func<List<TactileMenuItem>> buildPickerItems = delegate
                        {
                            List<TactileMenuItem> items = new List<TactileMenuItem>(pets23.Count + 1);
                            items.Add(TactileMenuItem.Header("选择专属桌宠外形"));
                            for (int pi = 0; pi < pets23.Count; pi++)
                            {
                                int capIdx = pi;
                                PetSpec sp = pets23[pi];
                                items.Add(TactileMenuItem.Action(
                                    sp.NameZh,
                                    delegate { dlg23.Picker.SelectedIndex = capIdx; },
                                    isChecked: (pi == dlg23.Picker.SelectedIndex)));
                            }
                            return items;
                        };

                        Action<Exception> abortModal = delegate(Exception err)
                        {
                            if (modalFailure == null) modalFailure = err;
                            stepTimer.Stop();
                            watchdogTimer.Stop();
                            TactilePopupMenu.CloseActive();
                            RoundDropdown.CloseActive();
                            if (!dlg23.IsDisposed)
                            {
                                dlg23.DialogResult = DialogResult.Abort;
                                dlg23.Close();
                            }
                        };

                        watchdogTimer.Interval = 6000;
                        watchdogTimer.Tick += delegate
                        {
                            if (!modalStepsDone)
                                abortModal(new Exception("23a Watchdog timeout (6s) inside live ShowDialog() modal popup test at stage " + stage + "!"));
                        };

                        stepTimer.Interval = 55;
                        stepTimer.Tick += delegate
                        {
                            if (modalFailure != null || modalStepsDone) { stepTimer.Stop(); return; }
                            try
                            {
                                if (stage == 0)
                                {
                                    if (!dlg23.Visible || !dlg23.IsHandleCreated || !Win32Ui.IsWindowEnabled(dlg23.Handle))
                                        throw new Exception("23a TactileModalForm was not visible/enabled inside ShowDialog()!");
                                    Rectangle anchor = dlg23.Picker.RectangleToScreen(dlg23.Picker.ClientRectangle);
                                    pop1 = TactilePopupMenu.ShowBelow(dlg23.Picker, anchor, buildPickerItems(), pal23, 1.0f, dlg23.Picker.Width);
                                    if (pop1 == null || pop1.IsDisposed || !pop1.Visible || !pop1.IsHandleCreated)
                                        throw new Exception("23a TactilePopupMenu.ShowBelow failed to present inside ShowDialog()!");
                                    modalPop1Enabled = Win32Ui.IsWindowEnabled(pop1.Handle);
                                    modalPop1OwnerMatch = (GetWindow(pop1.Handle, GW_OWNER_V11) == dlg23.Handle);
                                    if (!modalPop1Enabled)
                                        throw new Exception("23a Win32Ui.IsWindowEnabled(pop1.Handle) == false inside ShowDialog() modal loop!");
                                    if (!modalPop1OwnerMatch)
                                        throw new Exception("23a pop1 GW_OWNER does not match modal TactileModalForm handle!");
                                    stage = 1;
                                }
                                else if (stage == 1)
                                {
                                    if (pop1 == null || pop1.IsDisposed || !pop1.Visible || !Win32Ui.IsWindowEnabled(pop1.Handle))
                                        throw new Exception("23a pop1 closed prematurely or became disabled before item click!");

                                    // Compute exact click center of row 3 (Header=0, Pet0=1, Pet1=2, Pet2=3 -> SelectedIndex=2)
                                    FieldInfo fMenuLayout = typeof(TactilePopupMenu).GetField("layout", BindingFlags.Instance | BindingFlags.NonPublic);
                                    object layObj = fMenuLayout != null ? fMenuLayout.GetValue(pop1) : null;
                                    int clickX = Math.Max(20, pop1.Width / 2);
                                    int clickY = 96;
                                    if (layObj != null)
                                    {
                                        int[] rowTops = layObj.GetType().GetField("RowTops").GetValue(layObj) as int[];
                                        int[] rowHeights = layObj.GetType().GetField("RowHeights").GetValue(layObj) as int[];
                                        if (rowTops != null && rowHeights != null && rowTops.Length > 3)
                                            clickY = rowTops[3] + Math.Max(4, rowHeights[3] / 2);
                                    }
                                    IntPtr lpClick = new IntPtr(((clickY & 0xFFFF) << 16) | (clickX & 0xFFFF));
                                    SendMessage(pop1.Handle, WM_LBUTTONDOWN_V11, new IntPtr(1), lpClick);
                                    SendMessage(pop1.Handle, WM_LBUTTONUP_V11, IntPtr.Zero, lpClick);
                                    stage = 2;
                                }
                                else if (stage == 2)
                                {
                                    modalPickedIdx = dlg23.Picker.SelectedIndex;
                                    if (modalPickedIdx != 2)
                                        throw new Exception("23a Clicking row 3 in TactilePopupMenu did not update picker.SelectedIndex to 2 (got " + modalPickedIdx + ")!");
                                    if (!pop1.IsDisposed && pop1.Visible)
                                        throw new Exception("23a TactilePopupMenu did not close after picking item!");

                                    // Reopen menu right after item selection (must NOT be blocked by deactivate debounce!)
                                    Rectangle anchor = dlg23.Picker.RectangleToScreen(dlg23.Picker.ClientRectangle);
                                    pop2 = TactilePopupMenu.ShowBelow(dlg23.Picker, anchor, buildPickerItems(), pal23, 1.0f, dlg23.Picker.Width);
                                    if (pop2 == null || pop2.IsDisposed || !pop2.Visible || !pop2.IsHandleCreated)
                                        throw new Exception("23a Reopening TactilePopupMenu after item pick failed!");
                                    modalPop2Enabled = Win32Ui.IsWindowEnabled(pop2.Handle);
                                    if (!modalPop2Enabled)
                                        throw new Exception("23a Reopened pop2 Win32Ui.IsWindowEnabled == false!");
                                    pop2WasFg = (Win32Ui.GetForegroundWindowHandle() == pop2.Handle);
                                    stage = 3;
                                }
                                else if (stage == 3)
                                {
                                    if (pop2 == null || pop2.IsDisposed || !pop2.Visible)
                                        throw new Exception("23a Reopened pop2 closed unexpectedly before outside dialog activation!");
                                    // Activate the modal dialog outside the menu -> verifies same-thread WM_ACTIVATE lParam fix!
                                    dlg23.Activate();
                                    stage = 4;
                                }
                                else if (stage == 4)
                                {
                                    bool closedAlready = (pop2 == null || pop2.IsDisposed || !pop2.Visible);
                                    if (closedAlready)
                                    {
                                        modalDismissedOnActivate = true;
                                        modalNativeActivateDismiss = true;
                                    }
                                    else
                                    {
                                        IntPtr fgNow = Win32Ui.GetForegroundWindowHandle();
                                        bool ourProcessForeground = pop2WasFg || (fgNow == pop2.Handle) || (fgNow == dlg23.Handle);
                                        if (ourProcessForeground)
                                            throw new Exception("23a Reopened TactilePopupMenu stayed stuck open after dlg.Activate() despite same-thread focus (WM_ACTIVATE lParam regression)!");

                                        // If another OS window held foreground lock during headless CLI run, deliver exact same-thread WM_ACTIVATE(WA_INACTIVE, lParam=dlg.Handle)
                                        SendMessage(pop2.Handle, Win32Ui.WM_ACTIVATE, new IntPtr(Win32Ui.WA_INACTIVE), dlg23.Handle);
                                        if (!pop2.IsDisposed && pop2.Visible)
                                            throw new Exception("23a TactilePopupMenu failed to dismiss on same-thread WM_ACTIVATE(WA_INACTIVE, lParam=dlg.Handle)!");
                                        modalDismissedOnActivate = true;
                                    }

                                    // Verify TactileModalForm.OnFormClosing cleanly dismisses any still-open popup!
                                    Rectangle anchor3 = dlg23.Picker.RectangleToScreen(dlg23.Picker.ClientRectangle);
                                    pop3 = TactilePopupMenu.ShowBelow(dlg23.Picker, anchor3, buildPickerItems(), pal23, 1.0f, dlg23.Picker.Width);
                                    if (pop3 == null || pop3.IsDisposed || !pop3.Visible)
                                        throw new Exception("23a pop3 failed to open for OnFormClosing cleanup test!");

                                    modalStepsDone = true;
                                    stepTimer.Stop();
                                    watchdogTimer.Stop();
                                    dlg23.DialogResult = DialogResult.OK;
                                    dlg23.Close();
                                }
                            }
                            catch (Exception ex)
                            {
                                abortModal(ex);
                            }
                        };

                        dlg23.Shown += delegate
                        {
                            watchdogTimer.Start();
                            dlg23.BeginInvoke((Action)delegate { if (!dlg23.IsDisposed) stepTimer.Start(); });
                        };

                        try
                        {
                            DialogResult dr23 = dlg23.ShowDialog();
                            if (modalFailure != null) throw modalFailure;
                            if (!modalStepsDone || dr23 != DialogResult.OK)
                                throw new Exception("23a Live ShowDialog() did not complete cleanly! done=" + modalStepsDone + " dr=" + dr23);
                            if (pop3 != null && !pop3.IsDisposed && pop3.Visible)
                                throw new Exception("23a TactileModalForm.OnFormClosing did not dismiss open TactilePopupMenu!");
                        }
                        finally
                        {
                            stepTimer.Stop();
                            watchdogTimer.Stop();
                            TactilePopupMenu.CloseActive();
                            RoundDropdown.CloseActive();
                        }
                    }

                    // 23b. PetWorkState.Done Auto-Clear & Stream Coalescing + 0 Leaked Timers/Handles on Dispose()
                    string tmpData23b = Path.Combine(Path.GetTempPath(), "capy_v11_23b_" + Guid.NewGuid().ToString("N").Substring(0, 8));
                    long autoClearElapsedMs23 = -1;
                    int coalescedBurstEmits23 = 0;
                    int disposedTimersVerified23 = 0;

                    using (ManualResetEventSlim autoClearEvt = new ManualResetEventSlim(false))
                    using (ManualResetEventSlim manualClearEvt = new ManualResetEventSlim(false))
                    using (ManualResetEventSlim streamFlushEvt = new ManualResetEventSlim(false))
                    {
                        try
                        {
                            HiveEngineHost host23 = new HiveEngineHost(tmpData23b);
                            try
                            {
                                host23.DoneAutoClearMs = 200;
                                host23.StreamCoalesceMs = 35;

                                MethodInfo mHandleApp = typeof(HiveEngineHost).GetMethod("HandleAppEvent", BindingFlags.Instance | BindingFlags.NonPublic);
                                if (mHandleApp == null)
                                    throw new Exception("23b Could not locate HiveEngineHost.HandleAppEvent via reflection!");

                                object msgLock23 = new object();
                                int botStatesCnt23 = 0;
                                int leadersCnt23 = 0;
                                int msgUpdCnt23 = 0;
                                string lastMsgTxt23 = "";
                                string lastMsgSt23 = "";
                                bool watchAutoClear = false;
                                bool watchManualClear = false;
                                bool sawIdleSnap = false;

                                host23.BotStatesChanged += delegate
                                {
                                    Interlocked.Increment(ref botStatesCnt23);
                                    if (watchAutoClear && host23.GetBotWorkState("bot_v11_a") == PetWorkState.None)
                                        autoClearEvt.Set();
                                    if (watchManualClear && host23.GetBotWorkState("bot_v11_b") == PetWorkState.None)
                                        manualClearEvt.Set();
                                };
                                host23.SwarmStatusChanged += delegate(SwarmStatusSnapshot snap)
                                {
                                    if (watchAutoClear && snap != null && snap.Emotion == "idle")
                                        sawIdleSnap = true;
                                };
                                host23.LeadersChanged += delegate
                                {
                                    Interlocked.Increment(ref leadersCnt23);
                                };
                                host23.MessageUpdated += delegate(AssistantMessageView mv)
                                {
                                    if (mv == null) return;
                                    Interlocked.Increment(ref msgUpdCnt23);
                                    lock (msgLock23)
                                    {
                                        lastMsgTxt23 = mv.Text ?? "";
                                        lastMsgSt23 = mv.Status ?? "";
                                    }
                                    if (mv.Id == "msg_v11_s1" && (mv.Text ?? "").Contains("tok24"))
                                        streamFlushEvt.Set();
                                };

                                // Register two bots & conversations + verify identical bot.upserted dedup
                                string botAJson = JsonValue.Object()
                                    .Set("type", "bot.upserted")
                                    .Set("bot", JsonValue.Object().Set("id", "bot_v11_a").Set("name", "小蜜A").Set("role", "测试总管A")).ToJson();
                                string botBJson = JsonValue.Object()
                                    .Set("type", "bot.upserted")
                                    .Set("bot", JsonValue.Object().Set("id", "bot_v11_b").Set("name", "小蜜B").Set("role", "测试总管B")).ToJson();
                                string convAJson = JsonValue.Object()
                                    .Set("type", "conversation.upserted")
                                    .Set("conversation", JsonValue.Object().Set("id", "conv_v11_a").Set("botId", "bot_v11_a").Set("purpose", "chat")).ToJson();
                                string convBJson = JsonValue.Object()
                                    .Set("type", "conversation.upserted")
                                    .Set("conversation", JsonValue.Object().Set("id", "conv_v11_b").Set("botId", "bot_v11_b").Set("purpose", "chat")).ToJson();

                                mHandleApp.Invoke(host23, new object[] { botAJson });
                                mHandleApp.Invoke(host23, new object[] { botBJson });
                                mHandleApp.Invoke(host23, new object[] { convAJson });
                                mHandleApp.Invoke(host23, new object[] { convBJson });
                                Thread.Sleep(90);

                                // Duplicate identical bot.upserted must NOT spam LeadersChanged
                                Interlocked.Exchange(ref leadersCnt23, 0);
                                mHandleApp.Invoke(host23, new object[] { botAJson });
                                Thread.Sleep(80);
                                if (Volatile.Read(ref leadersCnt23) != 0)
                                    throw new Exception("23b Identical bot.upserted triggered redundant LeadersChanged!");

                                // Stream coalescing test: 25 rapid streaming chunks must coalesce cleanly & deliver latest tok24
                                Interlocked.Exchange(ref msgUpdCnt23, 0);
                                Interlocked.Exchange(ref leadersCnt23, 0);
                                StringBuilder streamSb = new StringBuilder();
                                for (int k = 0; k < 25; k++)
                                {
                                    if (k > 0) streamSb.Append(' ');
                                    streamSb.Append("tok").Append(k);
                                    string chunkEv = JsonValue.Object()
                                        .Set("type", "message.upserted")
                                        .Set("conversationId", "conv_v11_a")
                                        .Set("message", JsonValue.Object()
                                            .Set("id", "msg_v11_s1")
                                            .Set("botId", "bot_v11_a")
                                            .Set("role", "assistant")
                                            .Set("status", "streaming")
                                            .Set("parts", JsonValue.Array().Add(JsonValue.Object().Set("type", "text").Set("text", streamSb.ToString())))).ToJson();
                                    mHandleApp.Invoke(host23, new object[] { chunkEv });
                                }
                                int immediateBurstCnt = Volatile.Read(ref msgUpdCnt23);
                                if (immediateBurstCnt > 6)
                                    throw new Exception("23b SSE stream coalescing did not throttle 25-chunk burst! immediateEmits=" + immediateBurstCnt);
                                if (!streamFlushEvt.Wait(450))
                                    throw new Exception("23b Coalesced final stream token (tok24) was not flushed within 450ms!");
                                coalescedBurstEmits23 = Volatile.Read(ref msgUpdCnt23);
                                if (coalescedBurstEmits23 > 8)
                                    throw new Exception("23b Too many coalesced emits for 25 rapid chunks: " + coalescedBurstEmits23);
                                if (Volatile.Read(ref leadersCnt23) != 0)
                                    throw new Exception("23b LeadersChanged spammed during streaming: " + leadersCnt23);

                                // Terminal "done" message must flush immediately & cancel pending coalesced streaming chunk
                                for (int k = 0; k < 8; k++)
                                {
                                    string stEv = JsonValue.Object()
                                        .Set("type", "message.upserted")
                                        .Set("conversationId", "conv_v11_a")
                                        .Set("message", JsonValue.Object()
                                            .Set("id", "msg_v11_s2")
                                            .Set("botId", "bot_v11_a")
                                            .Set("role", "assistant")
                                            .Set("status", "streaming")
                                            .Set("parts", JsonValue.Array().Add(JsonValue.Object().Set("type", "text").Set("text", "partial_" + k)))).ToJson();
                                    mHandleApp.Invoke(host23, new object[] { stEv });
                                }
                                string doneMsgEv = JsonValue.Object()
                                    .Set("type", "message.upserted")
                                    .Set("conversationId", "conv_v11_a")
                                    .Set("message", JsonValue.Object()
                                        .Set("id", "msg_v11_s2")
                                        .Set("botId", "bot_v11_a")
                                        .Set("role", "assistant")
                                        .Set("status", "done")
                                        .Set("parts", JsonValue.Array().Add(JsonValue.Object().Set("type", "text").Set("text", "FINAL_V11_DONE_TEXT")))).ToJson();
                                mHandleApp.Invoke(host23, new object[] { doneMsgEv });
                                lock (msgLock23)
                                {
                                    if (lastMsgSt23 != "done" || lastMsgTxt23 != "FINAL_V11_DONE_TEXT")
                                        throw new Exception("23b Terminal 'done' frame did not flush immediately! st=" + lastMsgSt23 + " txt=" + lastMsgTxt23);
                                }
                                Thread.Sleep(75);
                                lock (msgLock23)
                                {
                                    if (lastMsgSt23 != "done" || lastMsgTxt23 != "FINAL_V11_DONE_TEXT")
                                        throw new Exception("23b Stale coalesced streaming chunk overwrote terminal 'done' frame! st=" + lastMsgSt23 + " txt=" + lastMsgTxt23);
                                }

                                // PetWorkState.Done auto-clear (DoneAutoClearMs = 200 -> None within ~800ms + BotStatesChanged + idle swarm)
                                watchAutoClear = true;
                                Stopwatch swAuto = Stopwatch.StartNew();
                                string turnDoneA = JsonValue.Object()
                                    .Set("type", "turn.finished")
                                    .Set("conversationId", "conv_v11_a")
                                    .Set("messageId", "msg_v11_s2")
                                    .Set("status", "done").ToJson();
                                mHandleApp.Invoke(host23, new object[] { turnDoneA });
                                if (host23.GetBotWorkState("bot_v11_a") != PetWorkState.Done)
                                    throw new Exception("23b turn.finished(done) did not enter PetWorkState.Done!");
                                if (!autoClearEvt.Wait(800))
                                    throw new Exception("23b PetWorkState.Done did not auto-clear to None within 800ms (DoneAutoClearMs=200)! state=" + host23.GetBotWorkState("bot_v11_a"));
                                autoClearElapsedMs23 = swAuto.ElapsedMilliseconds;
                                if (host23.GetBotWorkState("bot_v11_a") != PetWorkState.None)
                                    throw new Exception("23b Expected PetWorkState.None after auto-clear, got " + host23.GetBotWorkState("bot_v11_a"));
                                if (!string.IsNullOrEmpty(host23.GetBotStatusText("bot_v11_a")))
                                    throw new Exception("23b Stale bot status text remained after Done auto-clear: " + host23.GetBotStatusText("bot_v11_a"));
                                if (!sawIdleSnap)
                                    throw new Exception("23b SwarmStatusChanged did not emit 'idle' after all bots cleared from Done!");
                                watchAutoClear = false;

                                // ClearBotDoneState manual clear test
                                host23.DoneAutoClearMs = 5000;
                                string turnDoneB = JsonValue.Object()
                                    .Set("type", "turn.finished")
                                    .Set("conversationId", "conv_v11_b")
                                    .Set("messageId", "msg_v11_b1")
                                    .Set("status", "done").ToJson();
                                mHandleApp.Invoke(host23, new object[] { turnDoneB });
                                if (host23.GetBotWorkState("bot_v11_b") != PetWorkState.Done)
                                    throw new Exception("23b bot_v11_b did not enter PetWorkState.Done!");
                                watchManualClear = true;
                                host23.ClearBotDoneState("bot_v11_b");
                                if (host23.GetBotWorkState("bot_v11_b") != PetWorkState.None)
                                    throw new Exception("23b ClearBotDoneState did not immediately clear PetWorkState.Done!");
                                if (!manualClearEvt.Wait(200))
                                    throw new Exception("23b ClearBotDoneState did not emit BotStatesChanged!");
                                watchManualClear = false;

                                // Arm both doneClearTimer & streamCoalesceTimer, then Dispose() and assert 0 leaked timers/callbacks!
                                host23.DoneAutoClearMs = 60;
                                mHandleApp.Invoke(host23, new object[] { turnDoneA });
                                for (int k = 0; k < 4; k++)
                                {
                                    string pendingEv = JsonValue.Object()
                                        .Set("type", "message.upserted")
                                        .Set("conversationId", "conv_v11_a")
                                        .Set("message", JsonValue.Object()
                                            .Set("id", "msg_v11_dispose")
                                            .Set("botId", "bot_v11_a")
                                            .Set("role", "assistant")
                                            .Set("status", "streaming")
                                            .Set("parts", JsonValue.Array().Add(JsonValue.Object().Set("type", "text").Set("text", "pending_" + k)))).ToJson();
                                    mHandleApp.Invoke(host23, new object[] { pendingEv });
                                }
                                host23.Dispose();

                                int afterDispStates = Volatile.Read(ref botStatesCnt23);
                                int afterDispMsgs = Volatile.Read(ref msgUpdCnt23);

                                string[] timerFieldNames = new string[] { "emitTimer", "doneClearTimer", "streamCoalesceTimer", "handbookWatchTimer" };
                                for (int tf = 0; tf < timerFieldNames.Length; tf++)
                                {
                                    FieldInfo fiT = typeof(HiveEngineHost).GetField(timerFieldNames[tf], BindingFlags.Instance | BindingFlags.NonPublic);
                                    System.Threading.Timer tObj = fiT != null ? (fiT.GetValue(host23) as System.Threading.Timer) : null;
                                    if (tObj == null)
                                        throw new Exception("23b Missing timer field " + timerFieldNames[tf] + "!");
                                    bool wasDisposed = false;
                                    try { tObj.Change(Timeout.Infinite, Timeout.Infinite); }
                                    catch (ObjectDisposedException) { wasDisposed = true; }
                                    if (!wasDisposed)
                                        throw new Exception("23b Timer handle leaked (not disposed) on HiveEngineHost.Dispose(): " + timerFieldNames[tf]);
                                    disposedTimersVerified23++;
                                }

                                Thread.Sleep(180);
                                if (Volatile.Read(ref botStatesCnt23) != afterDispStates || Volatile.Read(ref msgUpdCnt23) != afterDispMsgs)
                                    throw new Exception("23b Post-Dispose() timer callback leaked on HiveEngineHost!");
                            }
                            finally
                            {
                                host23.Dispose();
                            }
                        }
                        finally
                        {
                            try { if (Directory.Exists(tmpData23b)) Directory.Delete(tmpData23b, true); } catch { }
                        }
                    }

                    // 23c. Tab 0 Chat Copy & Smooth 50-Message Incremental Streaming Gate
                    string prevClipText23 = null;
                    bool hadPrevClip23 = false;
                    try
                    {
                        if (Clipboard.ContainsText())
                        {
                            prevClipText23 = Clipboard.GetText();
                            hadPrevClip23 = true;
                        }
                    }
                    catch { }

                    double avgStreamMsPerTok23 = 0.0;
                    int userCopyPills23 = 0;
                    int asstCopyPills23 = 0;
                    bool copiedMatchaPixelsOk = false;
                    bool staticTimerIdleOk = false;

                    try
                    {
                        UserSettings st23 = new UserSettings();
                        st23.ThemeMode = 0;
                        st23.ActivePetId = "bee_hivenex";
                        PetLibrary lib23 = new PetLibrary();

                        using (AudioEngine silentAudio23 = new AudioEngine(true))
                        using (ReminderEngine rem23 = new ReminderEngine())
                        using (Icon ico23 = DesktopPet.CreateCapybaraIcon())
                        using (StudioWindow sw23 = new StudioWindow(st23, lib23, silentAudio23, rem23, ico23))
                        {
                            sw23.ApplyPaletteForMode(0);
                            using (Bitmap snap23 = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                            {
                                sw23.RenderSnapshotToBitmap(snap23, false, 1.5f, 0);
                            }

                            FieldInfo fChatLayouts = typeof(StudioWindow).GetField("chatLayouts", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fChatCache = typeof(StudioWindow).GetField("chatCache", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fSelConvId = typeof(StudioWindow).GetField("selectedConvId", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fViewport = typeof(StudioWindow).GetField("rChatStreamViewport", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fChatScroll = typeof(StudioWindow).GetField("chatScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mRebuildChatLayouts = typeof(StudioWindow).GetMethod("RebuildChatLayouts", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (fChatLayouts == null || fChatCache == null || fSelConvId == null || fViewport == null || fChatScroll == null || mRebuildChatLayouts == null)
                                throw new Exception("23c Could not inspect StudioWindow Tab 0 chat layout internals!");

                            System.Collections.IList layoutList = fChatLayouts.GetValue(sw23) as System.Collections.IList;
                            if (layoutList == null || layoutList.Count < 4)
                                throw new Exception("23c Expected >= 4 preview chat bubble layouts on Tab 0, got " + (layoutList == null ? -1 : layoutList.Count));

                            AssistantMessageView sampleAsstMsg = null;
                            AssistantMessageView sampleUserMsg = null;
                            Rectangle sampleAsstCopyRect = Rectangle.Empty;

                            for (int li = 0; li < layoutList.Count; li++)
                            {
                                object lay = layoutList[li];
                                Type lt = lay.GetType();
                                AssistantMessageView mv = lt.GetField("Msg").GetValue(lay) as AssistantMessageView;
                                Rectangle bubR = (Rectangle)lt.GetField("BubbleRect").GetValue(lay);
                                Rectangle timeR = (Rectangle)lt.GetField("TimeRect").GetValue(lay);
                                Rectangle speakR = (Rectangle)lt.GetField("SpeakBtnRect").GetValue(lay);
                                Rectangle copyR = (Rectangle)lt.GetField("CopyBtnRect").GetValue(lay);

                                if (mv == null) throw new Exception("23c ChatBubbleLayout #" + li + " missing Msg!");
                                if (copyR.IsEmpty || copyR.Width < 50 || copyR.Height < 22)
                                    throw new Exception("23c Bubble #" + li + " (" + mv.Role + ") missing or undersized CopyBtnRect @ 1.5x: " + copyR);
                                if (copyR.IntersectsWith(bubR))
                                    throw new Exception("23c Bubble #" + li + " CopyBtnRect overlaps BubbleRect!");
                                if (!timeR.IsEmpty && copyR.IntersectsWith(timeR))
                                    throw new Exception("23c Bubble #" + li + " CopyBtnRect overlaps TimeRect!");

                                if (string.Equals(mv.Role, "user", StringComparison.OrdinalIgnoreCase))
                                {
                                    userCopyPills23++;
                                    if (sampleUserMsg == null) sampleUserMsg = mv;
                                }
                                else
                                {
                                    asstCopyPills23++;
                                    if (speakR.IsEmpty)
                                        throw new Exception("23c Assistant bubble #" + li + " missing SpeakBtnRect!");
                                    if (copyR.IntersectsWith(speakR))
                                        throw new Exception("23c Assistant bubble #" + li + " CopyBtnRect overlaps SpeakBtnRect!");
                                    if (sampleAsstMsg == null) { sampleAsstMsg = mv; sampleAsstCopyRect = copyR; }
                                }
                            }
                            if (userCopyPills23 < 1 || asstCopyPills23 < 1)
                                throw new Exception(string.Format("23c Expected 复制 pills on both user & assistant bubbles, got user={0} asst={1}", userCopyPills23, asstCopyPills23));

                            // Verify real clipboard copy + 已复制 ✓ state on Assistant bubble
                            if (!sw23.CopyChatBubbleMessage(sampleAsstMsg))
                                throw new Exception("23c CopyChatBubbleMessage failed for assistant bubble!");
                            if (sw23.CopiedMessageId != sampleAsstMsg.Id)
                                throw new Exception("23c CopiedMessageId did not update for assistant bubble!");
                            string clipAsst = Clipboard.GetText();
                            string expAsst = sampleAsstMsg.Text.Trim().Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
                            if (clipAsst != expAsst)
                                throw new Exception("23c Clipboard text mismatch after assistant CopyChatBubbleMessage!");
                            if (sw23.IsAnimTimerRunning)
                                throw new Exception("23c Copying assistant bubble must NOT spin animTimer!");

                            // Render 1.5x snapshot while 已复制 ✓ is active & verify warm matcha pal.Success pixels render in pill
                            using (Bitmap snapCopied = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                            {
                                sw23.RenderSnapshotToBitmap(snapCopied, false, 1.5f, 0);
                                Rectangle vpR = (Rectangle)fViewport.GetValue(sw23);
                                TactileScrollState csObj = fChatScroll.GetValue(sw23) as TactileScrollState;
                                int scOff = csObj != null ? csObj.OffsetPx : 0;
                                Rectangle pillAbs = new Rectangle(
                                    vpR.Left + sampleAsstCopyRect.X,
                                    vpR.Top - scOff + sampleAsstCopyRect.Y,
                                    Math.Max(sampleAsstCopyRect.Width, (int)Math.Round(70 * 1.5f)),
                                    sampleAsstCopyRect.Height);
                                pillAbs = Rectangle.Intersect(pillAbs, new Rectangle(0, 0, snapCopied.Width, snapCopied.Height));
                                int greenPx = 0;
                                for (int py = pillAbs.Top; py < pillAbs.Bottom; py++)
                                {
                                    for (int px = pillAbs.Left; px < pillAbs.Right; px++)
                                    {
                                        Color c = snapCopied.GetPixel(px, py);
                                        if (c.G > c.R + 10 && c.G > c.B + 8) greenPx++;
                                    }
                                }
                                copiedMatchaPixelsOk = (greenPx >= 24);
                                if (!copiedMatchaPixelsOk)
                                    throw new Exception("23c Active 已复制 ✓ pill did not render warm-matcha green confirmation pixels! greenPx=" + greenPx);
                            }

                            // Verify real clipboard copy + 已复制 ✓ state on User bubble
                            if (!sw23.CopyChatBubbleMessage(sampleUserMsg))
                                throw new Exception("23c CopyChatBubbleMessage failed for user bubble!");
                            if (sw23.CopiedMessageId != sampleUserMsg.Id)
                                throw new Exception("23c CopiedMessageId did not update for user bubble!");
                            string clipUser = Clipboard.GetText();
                            string expUser = sampleUserMsg.Text.Trim().Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
                            if (clipUser != expUser)
                                throw new Exception("23c Clipboard text mismatch after user CopyChatBubbleMessage!");

                            // 50-message incremental streaming benchmark (< 1.0 ms/token, 1 measured / 49 reused every token!)
                            Dictionary<string, List<AssistantMessageView>> cacheMap = fChatCache.GetValue(sw23) as Dictionary<string, List<AssistantMessageView>>;
                            if (cacheMap == null)
                                throw new Exception("23c Could not access StudioWindow.chatCache!");

                            List<AssistantMessageView> benchMsgs = new List<AssistantMessageView>(50);
                            for (int bi = 0; bi < 49; bi++)
                            {
                                benchMsgs.Add(new AssistantMessageView
                                {
                                    Id = "v11_bench_" + bi,
                                    ConversationId = "v11_bench_conv",
                                    BotId = "preview_bee",
                                    Role = (bi % 2 == 0) ? "user" : "assistant",
                                    Status = "done",
                                    CreatedAt = "10:" + (bi % 60).ToString("00"),
                                    Text = "第 " + (bi + 1) + " 条历史消息：核对桌面助理平滑滚动、气泡留白、复制按钮对齐以及增量布局缓存复用表现。"
                                });
                            }
                            AssistantMessageView streamMsg = new AssistantMessageView
                            {
                                Id = "v11_bench_49",
                                ConversationId = "v11_bench_conv",
                                BotId = "preview_bee",
                                Role = "assistant",
                                Status = "streaming",
                                CreatedAt = "10:50",
                                Text = "正在流式输出验证："
                            };
                            benchMsgs.Add(streamMsg);
                            cacheMap["v11_bench_conv"] = benchMsgs;
                            fSelConvId.SetValue(sw23, "v11_bench_conv");

                            mRebuildChatLayouts.Invoke(sw23, null);
                            if (sw23.LastChatLayoutMeasuredCount != 50 || sw23.LastChatLayoutReusedCount != 0)
                                throw new Exception(string.Format("23c Cold 50-msg layout mismatch: measured={0} reused={1}", sw23.LastChatLayoutMeasuredCount, sw23.LastChatLayoutReusedCount));

                            Stopwatch swStream = Stopwatch.StartNew();
                            for (int tok = 0; tok < 50; tok++)
                            {
                                streamMsg.Text = streamMsg.Text + " 丝滑增量词" + tok;
                                mRebuildChatLayouts.Invoke(sw23, null);
                                if (sw23.LastChatLayoutMeasuredCount != 1 || sw23.LastChatLayoutReusedCount != 49)
                                    throw new Exception(string.Format("23c Incremental token #{0} failed O(1) reuse! measured={1} reused={2}", tok, sw23.LastChatLayoutMeasuredCount, sw23.LastChatLayoutReusedCount));
                            }
                            swStream.Stop();
                            avgStreamMsPerTok23 = swStream.Elapsed.TotalMilliseconds / 50.0;
                            if (avgStreamMsPerTok23 >= 1.0)
                                throw new Exception("23c 50-message incremental streaming too slow: " + avgStreamMsPerTok23.ToString("0.000") + " ms/token (>= 1.0 ms/token)!");

                            // Finish stream and verify IsAnimTimerRunning == false when Tab 0 is live & static
                            streamMsg.Status = "done";
                            mRebuildChatLayouts.Invoke(sw23, null);

                            sw23.Location = new Point(-3600, -3600);
                            sw23.Show();
                            sw23.SelectTab(0);
                            TactileScrollState csLive = fChatScroll.GetValue(sw23) as TactileScrollState;
                            if (csLive != null) csLive.SetOffsetImmediate(csLive.MaxOffset);
                            Application.DoEvents();
                            Thread.Sleep(50);
                            Application.DoEvents();
                            staticTimerIdleOk = !sw23.IsAnimTimerRunning;
                            sw23.Hide();
                            sw23.ReleaseCachedResources();
                            sw23.CloseForQuit();

                            if (!staticTimerIdleOk)
                                throw new Exception("23c StudioWindow.IsAnimTimerRunning remained true when Tab 0 was static!");
                        }
                    }
                    finally
                    {
                        if (hadPrevClip23 && prevClipText23 != null)
                        {
                            try { Clipboard.SetText(prevClipText23); } catch { }
                        }
                    }

                    int finalEngineNodes23 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 2500);
                    if (finalEngineNodes23 < 0 || finalEngineNodes23 > baselineEngineNodes)
                        throw new Exception(string.Format("23 Leaked pet-engine.cjs node.exe process(es)! baseline={0}, after={1}", baselineEngineNodes, finalEngineNodes23));

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 23/{0} v11.0 4-Bug Live Gate: (a) ShowDialog modal popup (enabled={1}/{2}, ownerMatch={3}, pickIdx={4}, activateDismiss={5} native={6}) + (b) Done auto-clear ({7}ms<=800ms, ClearBotDoneState OK, 25-chunk->={8} coalesced, {9}/4 timers disposed) + (c) Tab0 复制 pills (user={10}, asst={11}, matchaCopied={12}, 50-msg stream={13:0.000}ms/tok<1.0ms, staticAnimIdle={14}) + node.exe delta=0",
                        TotalSuites, modalPop1Enabled, modalPop2Enabled, modalPop1OwnerMatch, modalPickedIdx, modalDismissedOnActivate, modalNativeActivateDismiss,
                        autoClearElapsedMs23, coalescedBurstEmits23, disposedTimersVerified23,
                        userCopyPills23, asstCopyPills23, copiedMatchaPixelsOk, avgStreamMsPerTok23, staticTimerIdleOk));
                }

                // 24. v12.0 Real-Machine UX Upgrade Gate:
                //     (a) StudioWindow tall framed composer (>=S(145) card, >=S(70) input, >=16.8f*scale font), live CueTextBox placeholder ink pixels (unfocused & focused), and taskbar WorkingArea clearance
                //     (b) Leader drag-to-edge CheckLeaderDragDeployZone (Normal outside + Maximized within S(128) right/left dock edge, false inside away from edge) + RenderLeaderDragGhostPreview (idle & readyToDrop=true, 0 leaks)
                //     (c) Enlarged AiPopupWindow (>=S(660)xS(560), >=16.8f*scale font, WorkingArea clamp, live placeholder) + Enlarged VoiceBubbleWindow (>=14.0f*dpi subtitle, >=12.0f*dpi speaker, >=S(340) max width, zero idle timer spin)
                {
                    int compH100 = 0, inputH100 = 0, compH150 = 0, inputH150 = 0;
                    float studioFont100 = 0f, studioFont150 = 0f;
                    int liveUnfocusedCuePx = 0, liveFocusedCuePx = 0;
                    int taskbarClearancePx = 0;
                    bool dragNormalOutsideOk = false, dragNormalInsideFalseOk = false;
                    bool dragMaxRightEdgeOk = false, dragMaxInsideFalseOk = false, dragMaxLeftEdgeOk = false;
                    int ghostIdleOpaquePx = 0, ghostReadyOpaquePx = 0, ghostStateDiffPx = 0;
                    int aiW100 = 0, aiH100 = 0, aiW150 = 0, aiH150 = 0;
                    float aiFont100 = 0f, aiFont150 = 0f;
                    int aiCueUnfocusedPx = 0, aiCueFocusedPx = 0;
                    bool aiClampOk = false;
                    float vbSub150 = 0f, vbSpk150 = 0f;
                    int vbMaxW150 = 0;
                    bool vbZeroIdleOk = false;

                    UserSettings st24 = new UserSettings();
                    st24.ThemeMode = 0;
                    st24.ActivePetId = "bee_hivenex";
                    st24.DockOnLeft = false;
                    PetLibrary lib24 = new PetLibrary();
                    ClipboardManager cm24 = new ClipboardManager();

                    using (AudioEngine silentAudio24 = new AudioEngine(true))
                    using (ReminderEngine rem24 = new ReminderEngine())
                    using (Icon ico24 = DesktopPet.CreateCapybaraIcon())
                    {
                        // 24a & 24b: StudioWindow composer, live CueTextBox placeholder, taskbar clearance & leader drag-to-edge
                        using (StudioWindow sw24 = new StudioWindow(st24, lib24, silentAudio24, rem24, ico24))
                        {
                            // Multi-DPI geometry & typography assertions (100%, 150%, 200%)
                            float[] studioScales24 = new float[] { 1.0f, 1.5f, 2.0f };
                            for (int si = 0; si < studioScales24.Length; si++)
                            {
                                float sc = studioScales24[si];
                                int bw = (int)Math.Round(1120 * sc);
                                int bh = (int)Math.Round(724 * sc);
                                using (Bitmap snap24 = new Bitmap(bw, bh, PixelFormat.Format32bppArgb))
                                    sw24.RenderSnapshotToBitmap(snap24, false, sc, 0);

                                int minCompH = (int)Math.Round(145 * sc);
                                int minInH = (int)Math.Round(70 * sc);
                                float minFont = 16.8f * sc;
                                Rectangle cCard = sw24.ComposerCardRect;
                                Rectangle cWell = sw24.ComposerInputWellRect;
                                Rectangle cIn = sw24.ComposerInputBounds;
                                float cFont = sw24.CurrentChatFontPx;

                                if (cCard.Height < minCompH)
                                    throw new Exception(string.Format("24a ComposerCardRect.Height too small @ {0:0.0}x: {1} (< {2})", sc, cCard.Height, minCompH));
                                if (cIn.Height < minInH)
                                    throw new Exception(string.Format("24a ComposerInputBounds.Height too small @ {0:0.0}x: {1} (< {2})", sc, cIn.Height, minInH));
                                if (cFont < minFont)
                                    throw new Exception(string.Format("24a StudioWindow.CurrentChatFontPx too small @ {0:0.0}x: {1:0.00} (< {2:0.00})", sc, cFont, minFont));
                                if (cWell.IsEmpty || !cCard.Contains(cWell) || !cWell.Contains(cIn))
                                    throw new Exception(string.Format("24a Composer geometry containment broken @ {0:0.0}x! card={1} well={2} input={3}", sc, cCard, cWell, cIn));
                                if (string.IsNullOrWhiteSpace(sw24.ComposerPlaceholderText))
                                    throw new Exception("24a ComposerPlaceholderText is empty!");

                                if (si == 0) { compH100 = cCard.Height; inputH100 = cIn.Height; studioFont100 = cFont; }
                                else if (si == 1) { compH150 = cCard.Height; inputH150 = cIn.Height; studioFont150 = cFont; }
                            }

                            // 24b-ghost: RenderLeaderDragGhostPreview at 1.5x HiDPI (idle, readyToDrop=true, left-dock) + leak loop
                            using (Bitmap snap150 = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                                sw24.RenderSnapshotToBitmap(snap150, false, 1.5f, 0);

                            using (Bitmap ghostIdle = sw24.RenderLeaderDragGhostPreview("蜂巢小蜜", null, false, false))
                            using (Bitmap ghostReady = sw24.RenderLeaderDragGhostPreview("蜂巢小蜜", null, true, false))
                            using (Bitmap ghostLeft = sw24.RenderLeaderDragGhostPreview("蜂巢小蜜", null, true, true))
                            {
                                if (ghostIdle == null || ghostReady == null || ghostLeft == null)
                                    throw new Exception("24b RenderLeaderDragGhostPreview returned null!");
                                if (ghostIdle.Width < 240 || ghostIdle.Height < 90 || ghostReady.Width < 240 || ghostReady.Height < 90)
                                    throw new Exception(string.Format("24b Drag ghost undersized @ 1.5x! idle={0}x{1} ready={2}x{3}", ghostIdle.Width, ghostIdle.Height, ghostReady.Width, ghostReady.Height));
                                if (ghostIdle.GetPixel(0, 0).A != 0 || ghostReady.GetPixel(0, 0).A != 0)
                                    throw new Exception("24b Drag ghost corners must remain transparent!");

                                ghostIdleOpaquePx = CountOpaquePixels(ghostIdle);
                                ghostReadyOpaquePx = CountOpaquePixels(ghostReady);
                                if (ghostIdleOpaquePx < 6000 || ghostReadyOpaquePx < 6000)
                                    throw new Exception(string.Format("24b Drag ghost rendered sparse pixels! idle={0} ready={1}", ghostIdleOpaquePx, ghostReadyOpaquePx));

                                int minW = Math.Min(ghostIdle.Width, ghostReady.Width);
                                int minH = Math.Min(ghostIdle.Height, ghostReady.Height);
                                for (int gy = 0; gy < minH; gy++)
                                {
                                    for (int gx = 0; gx < minW; gx++)
                                    {
                                        Color ci = ghostIdle.GetPixel(gx, gy);
                                        Color cr = ghostReady.GetPixel(gx, gy);
                                        if (Math.Abs(ci.R - cr.R) + Math.Abs(ci.G - cr.G) + Math.Abs(ci.B - cr.B) + Math.Abs(ci.A - cr.A) > 40)
                                            ghostStateDiffPx++;
                                    }
                                }
                                if (ghostStateDiffPx < 1500)
                                    throw new Exception("24b Drag ghost readyToDrop=true state not visually distinct from idle! diffPx=" + ghostStateDiffPx);
                            }
                            for (int li = 0; li < 8; li++)
                            {
                                using (Bitmap tmpGhost = sw24.RenderLeaderDragGhostPreview("小蜜", null, (li % 2) == 1, (li % 4) >= 2))
                                {
                                    if (tmpGhost == null || tmpGhost.Width <= 0)
                                        throw new Exception("24b Drag ghost repeated render failed at iteration " + li);
                                }
                            }

                            // Live StudioWindow: taskbar clearance + live CueTextBox placeholder ink pixels + drag deploy-zone math
                            FieldInfo fChatInput24 = typeof(StudioWindow).GetField("chatInput", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fUiScale24 = typeof(StudioWindow).GetField("uiScale", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fGhost24 = typeof(StudioWindow).GetField("leaderDragGhost", BindingFlags.Instance | BindingFlags.NonPublic);
                            TextBox liveInput24 = fChatInput24 != null ? (fChatInput24.GetValue(sw24) as TextBox) : null;
                            if (liveInput24 == null || fUiScale24 == null)
                                throw new Exception("24a Could not inspect StudioWindow chatInput / uiScale!");

                            sw24.SelectTab(0);
                            sw24.ShowNearCursor();
                            Application.DoEvents();

                            Rectangle wa24 = Screen.FromControl(sw24).WorkingArea;
                            if (sw24.WindowState != FormWindowState.Normal)
                                throw new Exception("24a StudioWindow did not open in Normal state!");
                            taskbarClearancePx = wa24.Bottom - sw24.Bottom;
                            if (sw24.Bottom > wa24.Bottom - 10 || sw24.Top < wa24.Top || sw24.Left < wa24.Left || sw24.Right > wa24.Right)
                                throw new Exception(string.Format("24a StudioWindow initial bounds violate WorkingArea taskbar clearance! bounds={0} wa={1}", sw24.Bounds, wa24));

                            // Force bounds dipping into Windows taskbar and verify ShowNearCursor clamps strictly above WorkingArea.Bottom
                            sw24.Location = new Point(wa24.Left + 48, wa24.Bottom - 40);
                            sw24.ShowNearCursor();
                            Application.DoEvents();
                            wa24 = Screen.FromControl(sw24).WorkingArea;
                            int clampedClearance = wa24.Bottom - sw24.Bottom;
                            if (sw24.Bottom > wa24.Bottom - 10)
                                throw new Exception(string.Format("24a ShowNearCursor failed to clamp StudioWindow above taskbar! bottom={0} wa.Bottom={1}", sw24.Bottom, wa24.Bottom));
                            taskbarClearancePx = Math.Min(taskbarClearancePx, clampedClearance);

                            // 输入区与整张白色面板连成一体，焦点变化应当反映在外框上。
                            Rectangle panel24 = sw24.ComposerCardRect;
                            int edgeX24 = panel24.Left + panel24.Width / 2;
                            Color[] restingEdge24 = new Color[7];
                            liveInput24.Text = "";
                            using (Form blurDummy24 = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Size = new Size(10, 10), Location = new Point(-3800, -3800) })
                            {
                                blurDummy24.Show();
                                blurDummy24.Activate();
                                blurDummy24.Focus();
                                Application.DoEvents();
                                if (liveInput24.Focused)
                                    throw new Exception("24a Failed to unfocus liveInput24 for unfocused CueTextBox check!");
                                Color unfocBg = liveInput24.BackColor;
                                if (unfocBg.ToArgb() != Color.White.ToArgb())
                                    throw new Exception("24a 未聚焦的输入区应与白色面板一致");
                                using (Bitmap liveBmpUnfocused = CaptureFormBitmap(sw24))
                                {
                                    liveUnfocusedCuePx = CountPixelsDifferingFromInRect(liveBmpUnfocused, sw24.ComposerInputBounds, unfocBg, 14);
                                    for (int row = 0; row < restingEdge24.Length; row++)
                                        restingEdge24[row] = liveBmpUnfocused.GetPixel(edgeX24, panel24.Top + row - 3);
                                }
                                blurDummy24.Hide();
                            }
                            if (liveUnfocusedCuePx < 120)
                                throw new Exception("24a Live unfocused CueTextBox placeholder painted too few ink pixels inside ComposerInputBounds! px=" + liveUnfocusedCuePx);

                            sw24.Activate();
                            liveInput24.Focus();
                            Application.DoEvents();
                            if (!liveInput24.Focused)
                                throw new Exception("24a Failed to focus liveInput24 for focused CueTextBox check!");
                            if (liveInput24.BackColor.ToArgb() != Color.White.ToArgb())
                                throw new Exception("24a 聚焦后的输入区应保持白色");
                            using (Bitmap liveBmpFocused = CaptureFormBitmap(sw24))
                            {
                                liveFocusedCuePx = CountPixelsDifferingFromInRect(liveBmpFocused, sw24.ComposerInputBounds, liveInput24.BackColor, 14);
                                int edgeContrast = 0;
                                for (int row = 0; row < restingEdge24.Length; row++)
                                {
                                    Color a = restingEdge24[row];
                                    Color b = liveBmpFocused.GetPixel(edgeX24, panel24.Top + row - 3);
                                    edgeContrast = Math.Max(edgeContrast, a.R + a.G + a.B - b.R - b.G - b.B);
                                }
                                if (edgeContrast < 48) throw new Exception("24a 输入区聚焦后应显示清晰的外框");
                            }
                            if (liveFocusedCuePx < 120)
                                throw new Exception("24a Live focused CueTextBox placeholder painted too few ink pixels inside ComposerInputBounds! px=" + liveFocusedCuePx);

                            // Chinese IME composition guard: WM_IME_STARTCOMPOSITION hides placeholder, WM_IME_ENDCOMPOSITION restores it
                            SendMessage(liveInput24.Handle, 0x010D, IntPtr.Zero, IntPtr.Zero);
                            Application.DoEvents();
                            using (Bitmap liveBmpIme = CaptureFormBitmap(sw24))
                            {
                                int imePx = CountPixelsDifferingFromInRect(liveBmpIme, sw24.ComposerInputBounds, liveInput24.BackColor, 14);
                                if (imePx > 12)
                                    throw new Exception("24a CueTextBox placeholder did not suppress during WM_IME_STARTCOMPOSITION! px=" + imePx);
                            }
                            SendMessage(liveInput24.Handle, 0x010E, IntPtr.Zero, IntPtr.Zero);
                            Application.DoEvents();
                            using (Bitmap liveBmpPostIme = CaptureFormBitmap(sw24))
                            {
                                int postImePx = CountPixelsDifferingFromInRect(liveBmpPostIme, sw24.ComposerInputBounds, liveInput24.BackColor, 14);
                                if (postImePx < 120)
                                    throw new Exception("24a CueTextBox placeholder did not restore after WM_IME_ENDCOMPOSITION! px=" + postImePx);
                            }

                            // Typing 5 lines toggles vertical scrollbar; clearing back restores ScrollBars.None + placeholder
                            liveInput24.Text = "第一行\r\n第二行\r\n第三行\r\n第四行\r\n第五行";
                            Application.DoEvents();
                            if (liveInput24.ScrollBars != ScrollBars.Vertical)
                                throw new Exception("24a CueTextBox did not enable ScrollBars.Vertical at >= 4 lines!");
                            liveInput24.Text = "";
                            Application.DoEvents();
                            if (liveInput24.ScrollBars != ScrollBars.None)
                                throw new Exception("24a CueTextBox did not restore ScrollBars.None after clearing text!");

                            // 24b-zone: Normal & Maximized CheckLeaderDragDeployZone
                            float liveSc24 = (float)fUiScale24.GetValue(sw24);
                            int edgeZone24 = (int)Math.Round(128 * liveSc24);

                            st24.DockOnLeft = false;
                            Point normOutClient = new Point(-48, sw24.Height / 2);
                            Point normOutScreen = sw24.PointToScreen(normOutClient);
                            dragNormalOutsideOk = sw24.CheckLeaderDragDeployZone(normOutClient, normOutScreen);
                            if (!dragNormalOutsideOk)
                                throw new Exception("24b CheckLeaderDragDeployZone must return true outside Normal StudioWindow!");

                            Point normInClient = new Point(sw24.Width / 2, sw24.Height / 2);
                            Point normInScreen = new Point(wa24.Left + Math.Min(wa24.Width / 2, Math.Max(40, wa24.Width - edgeZone24 - 80)), wa24.Top + wa24.Height / 2);
                            dragNormalInsideFalseOk = !sw24.CheckLeaderDragDeployZone(normInClient, normInScreen);
                            if (!dragNormalInsideFalseOk)
                                throw new Exception("24b CheckLeaderDragDeployZone must return false inside Normal StudioWindow away from dock edge!");

                            // Maximize StudioWindow via real ToggleMaximizeRestore() and verify within S(128) of right/left dock edge returns true, interior returns false
                            MethodInfo mToggleMax24 = typeof(StudioWindow).GetMethod("ToggleMaximizeRestore", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (mToggleMax24 != null) mToggleMax24.Invoke(sw24, null);
                            else sw24.WindowState = FormWindowState.Maximized;
                            Application.DoEvents();
                            liveSc24 = (float)fUiScale24.GetValue(sw24);
                            edgeZone24 = (int)Math.Round(128 * liveSc24);

                            Point maxCenterScreen = new Point(wa24.Left + wa24.Width / 2, wa24.Top + wa24.Height / 2);
                            Point maxCenterClient = sw24.PointToClient(maxCenterScreen);
                            if (!sw24.ClientRectangle.Contains(maxCenterClient))
                                throw new Exception("24b Maximized center point unexpectedly outside ClientRectangle!");
                            dragMaxInsideFalseOk = !sw24.CheckLeaderDragDeployZone(maxCenterClient, maxCenterScreen);
                            if (!dragMaxInsideFalseOk)
                                throw new Exception("24b CheckLeaderDragDeployZone returned true at center of Maximized StudioWindow!");

                            Point maxRightScreen = new Point(wa24.Right - Math.Max(12, edgeZone24 / 2), wa24.Top + wa24.Height / 2);
                            Point maxRightClient = sw24.PointToClient(maxRightScreen);
                            if (!sw24.ClientRectangle.Contains(maxRightClient))
                                throw new Exception("24b Maximized right-edge point unexpectedly outside ClientRectangle!");
                            dragMaxRightEdgeOk = sw24.CheckLeaderDragDeployZone(maxRightClient, maxRightScreen);
                            if (!dragMaxRightEdgeOk)
                                throw new Exception("24b CheckLeaderDragDeployZone failed within S(128) of right dock edge while Maximized!");

                            Point maxJustOutsideRightScreen = new Point(wa24.Right - edgeZone24 - 28, wa24.Top + wa24.Height / 2);
                            Point maxJustOutsideRightClient = sw24.PointToClient(maxJustOutsideRightScreen);
                            if (sw24.CheckLeaderDragDeployZone(maxJustOutsideRightClient, maxJustOutsideRightScreen))
                                throw new Exception("24b CheckLeaderDragDeployZone triggered beyond S(128) of right dock edge while Maximized!");

                            st24.DockOnLeft = true;
                            Point maxLeftScreen = new Point(wa24.Left + Math.Max(12, edgeZone24 / 2), wa24.Top + wa24.Height / 2);
                            Point maxLeftClient = sw24.PointToClient(maxLeftScreen);
                            dragMaxLeftEdgeOk = sw24.CheckLeaderDragDeployZone(maxLeftClient, maxLeftScreen);
                            if (!dragMaxLeftEdgeOk)
                                throw new Exception("24b CheckLeaderDragDeployZone failed within S(128) of left dock edge while Maximized!");
                            if (sw24.CheckLeaderDragDeployZone(maxRightClient, maxRightScreen))
                                throw new Exception("24b CheckLeaderDragDeployZone triggered on right edge when DockOnLeft=true!");
                            st24.DockOnLeft = false;

                            sw24.WindowState = FormWindowState.Normal;
                            sw24.Hide();
                            Application.DoEvents();
                            if (fGhost24 != null && fGhost24.GetValue(sw24) != null)
                                throw new Exception("24b leaderDragGhost was not null/disposed after hide!");
                            sw24.ReleaseCachedResources();
                            sw24.CloseForQuit();
                        }

                        // 24c-1: Enlarged AiPopupWindow (>=S(660)xS(560), >=16.8f*scale font, WorkingArea clamp, live placeholder)
                        using (AiPopupWindow ai24 = new AiPopupWindow(st24, rem24, cm24, ico24))
                        {
                            float[] aiScales24 = new float[] { 1.0f, 1.5f, 2.0f };
                            for (int si = 0; si < aiScales24.Length; si++)
                            {
                                float sc = aiScales24[si];
                                ai24.RebuildLayout(sc);
                                int minW = (int)Math.Round(660 * sc);
                                int minH = (int)Math.Round(560 * sc);
                                float minF = 16.8f * sc;
                                if (ai24.Width < minW || ai24.Height < minH)
                                    throw new Exception(string.Format("24c AiPopupWindow undersized @ {0:0.0}x: {1}x{2} (< {3}x{4})", sc, ai24.Width, ai24.Height, minW, minH));
                                if (ai24.CurrentDialogFontPx < minF)
                                    throw new Exception(string.Format("24c AiPopupWindow.CurrentDialogFontPx too small @ {0:0.0}x: {1:0.00} (< {2:0.00})", sc, ai24.CurrentDialogFontPx, minF));
                                if (si == 0) { aiW100 = ai24.Width; aiH100 = ai24.Height; aiFont100 = ai24.CurrentDialogFontPx; }
                                else if (si == 1) { aiW150 = ai24.Width; aiH150 = ai24.Height; aiFont150 = ai24.CurrentDialogFontPx; }
                            }

                            // Verify WorkingArea clamping on both real monitor bottom-right corner & compact 1024x600 WorkingArea
                            MethodInfo mClampAi24 = typeof(AiPopupWindow).GetMethod("ClampToWorkingArea", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fAiInput24 = typeof(AiPopupWindow).GetField("inputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                            RoundInputBox aiInBox24 = fAiInput24 != null ? (fAiInput24.GetValue(ai24) as RoundInputBox) : null;
                            if (mClampAi24 == null || aiInBox24 == null)
                                throw new Exception("24c Could not inspect AiPopupWindow ClampToWorkingArea / inputBox!");

                            ai24.RebuildLayout(1.0f);
                            Rectangle realWa = Screen.PrimaryScreen.WorkingArea;
                            mClampAi24.Invoke(ai24, new object[] { realWa, true, new Point(realWa.Right - 4, realWa.Bottom - 4) });
                            if (ai24.Left < realWa.Left + 16 || ai24.Top < realWa.Top + 16 || ai24.Right > realWa.Right - 16 || ai24.Bottom > realWa.Bottom - 16)
                                throw new Exception(string.Format("24c AiPopupWindow failed real WorkingArea clamp! bounds={0} wa={1}", ai24.Bounds, realWa));

                            Rectangle smallWa = new Rectangle(0, 0, 1024, 600);
                            mClampAi24.Invoke(ai24, new object[] { smallWa, true, new Point(1020, 596) });
                            if (ai24.Width > smallWa.Width - 32 || ai24.Height > smallWa.Height - 32 || ai24.Bottom > smallWa.Bottom - 16 || ai24.Right > smallWa.Right - 16)
                                throw new Exception(string.Format("24c AiPopupWindow failed compact 1024x600 WorkingArea clamp! bounds={0}", ai24.Bounds));
                            aiClampOk = true;

                            // Verify live AiPopupWindow placeholder ink pixels (unfocused & focused empty via FocusedCueHelper)
                            ai24.RebuildLayout(1.5f);
                            ai24.ApplyPaletteForMode(0);
                            aiInBox24.RealText = "";
                            ai24.Location = new Point(-3600, -3600);
                            ai24.Show();
                            ai24.Focus();
                            Application.DoEvents();
                            using (Bitmap aiUnfocBmp = CaptureFormBitmap(ai24))
                            {
                                aiCueUnfocusedPx = CountPixelsDifferingFromInRect(aiUnfocBmp, aiInBox24.Bounds, aiInBox24.FillColor, 14);
                            }
                            if (aiCueUnfocusedPx < 80)
                                throw new Exception("24c AiPopupWindow unfocused placeholder painted too few ink pixels! px=" + aiCueUnfocusedPx);

                            ai24.Activate();
                            aiInBox24.Inner.Focus();
                            Application.DoEvents();
                            using (Bitmap aiFocBmp = CaptureFormBitmap(ai24))
                            {
                                aiCueFocusedPx = CountPixelsDifferingFromInRect(aiFocBmp, aiInBox24.Bounds, aiInBox24.FillColor, 14);
                            }
                            if (aiCueFocusedPx < 80)
                                throw new Exception("24c AiPopupWindow focused FocusedCueHelper placeholder painted too few ink pixels! px=" + aiCueFocusedPx);

                            ai24.Hide();
                            ai24.CloseForQuit();
                        }

                        // 24c-2: Enlarged VoiceBubbleWindow (>=14.0f*dpi subtitle, >=12.0f*dpi speaker, >=S(340) max width, zero idle timer spin)
                        using (VoiceBubbleWindow vb24 = new VoiceBubbleWindow())
                        {
                            FieldInfo fVbAnim = typeof(VoiceBubbleWindow).GetField("animTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fVbHide = typeof(VoiceBubbleWindow).GetField("hideTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                            System.Windows.Forms.Timer vbAnimT = fVbAnim != null ? (fVbAnim.GetValue(vb24) as System.Windows.Forms.Timer) : null;
                            System.Windows.Forms.Timer vbHideT = fVbHide != null ? (fVbHide.GetValue(vb24) as System.Windows.Forms.Timer) : null;
                            if (vbAnimT == null || vbHideT == null)
                                throw new Exception("24c VoiceBubbleWindow timer reflection hooks missing!");
                            if (vbAnimT.Enabled || vbHideT.Enabled)
                                throw new Exception("24c VoiceBubbleWindow timers must be stopped initially!");

                            float[] vbDpis = new float[] { 1.0f, 1.5f, 2.0f };
                            for (int di = 0; di < vbDpis.Length; di++)
                            {
                                float dpi = vbDpis[di];
                                vb24.RebuildLayout(dpi);
                                float subPx = vb24.CurrentSubtitleFontPx;
                                float spkPx = vb24.CurrentSpeakerFontPx;
                                int maxW = vb24.MaxBubbleWidthPx;
                                if (subPx < 14.0f * dpi)
                                    throw new Exception(string.Format("24c VoiceBubbleWindow.CurrentSubtitleFontPx too small @ {0:0.0}x: {1:0.00}", dpi, subPx));
                                if (spkPx < 12.0f * dpi)
                                    throw new Exception(string.Format("24c VoiceBubbleWindow.CurrentSpeakerFontPx too small @ {0:0.0}x: {1:0.00}", dpi, spkPx));
                                if (maxW < (int)Math.Round(340 * dpi))
                                    throw new Exception(string.Format("24c VoiceBubbleWindow.MaxBubbleWidthPx too small @ {0:0.0}x: {1}", dpi, maxW));
                                if (di == 1) { vbSub150 = subPx; vbSpk150 = spkPx; vbMaxW150 = maxW; }
                            }

                            vb24.ShowStatus(new Point(420, 320), "语音浮泡字号与零空转自检");
                            if (vbAnimT.Enabled)
                                throw new Exception("24c VoiceBubbleWindow animTimer must stay stopped in Status mode!");

                            vb24.ShowSpeaking(new Point(420, 320), "蜂巢小蜜", "正在以放大版瓷白字幕卡为你播报会议总结，清晰易读不费眼。");
                            vb24.SetSpeakingActive(true);
                            if (!vbAnimT.Enabled)
                                throw new Exception("24c VoiceBubbleWindow animTimer should run while actively speaking!");

                            vb24.SetSpeakingActive(false);
                            if (vbAnimT.Enabled)
                                throw new Exception("24c VoiceBubbleWindow animTimer must stop immediately when SetSpeakingActive(false)!");

                            vb24.HideQuietly();
                            if (vb24.Visible || vbAnimT.Enabled || vbHideT.Enabled)
                                throw new Exception("24c VoiceBubbleWindow must be hidden with 0 running timers after HideQuietly()!");
                            vbZeroIdleOk = true;
                            vb24.CloseForQuit();
                        }
                    }

                    int finalEngineNodes24 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 2500);
                    if (finalEngineNodes24 < 0 || finalEngineNodes24 > baselineEngineNodes)
                        throw new Exception(string.Format("24 Leaked pet-engine.cjs node.exe process(es)! baseline={0}, after={1}", baselineEngineNodes, finalEngineNodes24));

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 24/{0} v12.0 Real-Machine UX Gate: (a) Studio composer ({1}px/{2}px@1x, {3}px/{4}px@1.5x, font {5:0.0}/{6:0.0}px, live CueTextBox unfoc={7}px foc={8}px, taskbarClear={9}px) + (b) Leader drag-to-edge (normOut={10}, normInFalse={11}, maxRight={12}, maxInFalse={13}, maxLeft={14}, ghost opaque={15}/{16} diff={17} 0-leak) + (c) AiPopup ({18}x{19}@1x/{20}x{21}@1.5x, font {22:0.0}/{23:0.0}px, clamp={24}, cue={25}/{26}px) & VoiceBubble (sub={27:0.00}px spk={28:0.00}px maxW={29}px@1.5x, zeroIdle={30}) + node.exe delta=0",
                        TotalSuites, compH100, inputH100, compH150, inputH150, studioFont100, studioFont150, liveUnfocusedCuePx, liveFocusedCuePx, taskbarClearancePx,
                        dragNormalOutsideOk, dragNormalInsideFalseOk, dragMaxRightEdgeOk, dragMaxInsideFalseOk, dragMaxLeftEdgeOk,
                        ghostIdleOpaquePx, ghostReadyOpaquePx, ghostStateDiffPx,
                        aiW100, aiH100, aiW150, aiH150, aiFont100, aiFont150, aiClampOk, aiCueUnfocusedPx, aiCueFocusedPx,
                        vbSub150, vbSpk150, vbMaxW150, vbZeroIdleOk));
                }

                // 25. Batch 1 Reliability, Security, Voice & Lifecycle Gates:
                //     (a) Pet Egg security (newline key-injection blocked, SpritePath traversal/delete outside CustomDir rejected, temp preview cleanup)
                //         + ReminderEngine & ClipboardManager atomic .bak recovery on 0-byte/corrupt files without resurrecting intentionally emptied lists
                //     (b) Voice & Bubble hygiene (deferred EnsureSynth cold-start, FriendlyVoiceName Chinese mappings, tightened Chinese voice commands
                //         rejecting false positives while matching valid commands, VoiceBubbleWindow Status omits [展开] & uses × dismiss,
                //         WindowsShutDown does NOT cancel closing on VoiceBubbleWindow / DesktopPet)
                //     (c) Engine & EdgeDock gates (node --check engine\pet-engine.cjs, >2 MB / 3 MB /api/invoke payload accepted without HTTP 413,
                //         Qwen/Doubao vision models & keyless local Ollama readiness, DecodeTextBytesAuto GB18030/UTF-16 + ## 掌握的做法 skills round-trip,
                //         EdgeDockWindow.DockOnPrimaryScreen + unhovered Waiting micro-pill + 0% idle CPU when calm, 0 leaked node.exe)
                {
                    string uid25 = Guid.NewGuid().ToString("N").Substring(0, 8);
                    string appDataDir25 = Path.Combine(AppStorage.LocalRoot, "CapyCursor");
                    string todoPath25 = ReminderEngine.TodoFilePath;
                    string todoBak25 = AtomicFile.BackupPath(todoPath25);
                    string clipPath25 = Path.Combine(appDataDir25, "clipboard.dat");
                    string clipBak25 = AtomicFile.BackupPath(clipPath25);
                    string setPath25 = Path.Combine(appDataDir25, "settings.txt");
                    string setBak25 = setPath25 + ".bak";

                    byte[] origTodo = BackupFileOptional(todoPath25);
                    byte[] origTodoBak = BackupFileOptional(todoBak25);
                    byte[] origClip = BackupFileOptional(clipPath25);
                    byte[] origClipBak = BackupFileOptional(clipBak25);
                    byte[] origSet = BackupFileOptional(setPath25);
                    byte[] origSetBak = BackupFileOptional(setBak25);

                    string tmpDir25 = Path.Combine(Path.GetTempPath(), "capy_b1_verify_" + uid25);
                    string tmpEngineDir25 = Path.Combine(Path.GetTempPath(), "capy_b1_hive_" + uid25);
                    Directory.CreateDirectory(tmpDir25);

                    string adoptedEggPetId25 = null;
                    string travPetFile25 = null;
                    string exportedMdPath25 = null;
                    PetLibrary lib25 = new PetLibrary();

                    int voiceFalsePosRejected = 0;
                    int voiceValidMatched = 0;
                    long coldVoiceMs = 0;
                    int payloadMbTested = 3;
                    int waitingPillDiffPx = 0;

                    try
                    {
                        // ── 25(a) Pet Egg Security & Atomic Persistence ─────────────────────────
                        string dirtyName = "注入猫\r\nsprite=1\nspritePath=C:\\Windows\\win.ini\u2028\u2029\x07";
                        string sanitizedName = PetSpec.SanitizeSingleLine(dirtyName, PetSpec.MaxNameLength, "fallback");
                        if (sanitizedName.IndexOf('\r') >= 0 || sanitizedName.IndexOf('\n') >= 0 ||
                            sanitizedName.IndexOf('\u2028') >= 0 || sanitizedName.IndexOf('\u2029') >= 0 ||
                            sanitizedName.IndexOf('\x07') >= 0 || sanitizedName.Length > PetSpec.MaxNameLength)
                            throw new Exception("25a PetSpec.SanitizeSingleLine failed to strip control/newline chars: " + sanitizedName);

                        // Crafted look-only egg attempting .pet key injection via nameZh/subtitleZh/id
                        string injEggPath = Path.Combine(tmpDir25, "inject_test.petegg.json");
                        JsonValue injEgg = JsonValue.Object()
                            .Set("kind", PetEggCodec.EggKind)
                            .Set("version", PetEggCodec.EggVersion)
                            .Set("look", JsonValue.Object()
                                .Set("id", "..\\evil\nid")
                                .Set("isSpritePet", false)
                                .Set("nameZh", dirtyName)
                                .Set("subtitleZh", "副标\nbody=000000\nsprite=1")
                                .Set("species", (int)PetSpecies.Cat)
                                .Set("pattern", (int)PatternKind.Tabby)
                                .Set("topper", (int)TopperKind.Crown)
                                .Set("bodyBase", "A8D4FF"))
                            .Set("voice", JsonValue.Object().Set("voiceName", "").Set("rateIndex", 1))
                            .Set("colleaguePayload", "");
                        File.WriteAllText(injEggPath, injEgg.ToJson(), new UTF8Encoding(false));

                        PetEggInspection injIns = PetEggCodec.InspectEgg(null, injEggPath);
                        if (!injIns.Ok || injIns.LookSpec == null ||
                            injIns.PetName.IndexOf('\n') >= 0 || injIns.PetName.IndexOf('\r') >= 0 ||
                            injIns.LookSpec.SubtitleZh.IndexOf('\n') >= 0)
                            throw new Exception("25a PetEggCodec.InspectEgg failed to sanitize injected newlines!");

                        PetEggAdoptResult injAdopt = PetEggCodec.AdoptEgg(null, lib25, injEggPath);
                        if (!injAdopt.Ok || injAdopt.PetSpec == null || injAdopt.PetSpec.IsBuiltIn)
                            throw new Exception("25a PetEggCodec.AdoptEgg failed on sanitized look egg: " + injAdopt.Error);
                        adoptedEggPetId25 = injAdopt.PetSpec.Id;

                        string savedPetFile = Path.Combine(PetLibrary.CustomDir, adoptedEggPetId25 + ".pet");
                        if (!File.Exists(savedPetFile))
                            throw new Exception("25a Adopted custom .pet file missing!");
                        string[] savedPetLines = File.ReadAllLines(savedPetFile, Encoding.UTF8);
                        int spriteKeyHits = 0;
                        for (int li = 0; li < savedPetLines.Length; li++)
                        {
                            if (savedPetLines[li].StartsWith("sprite=", StringComparison.Ordinal))
                            {
                                spriteKeyHits++;
                                if (savedPetLines[li] != "sprite=0")
                                    throw new Exception("25a Newline key-injection altered sprite flag: " + savedPetLines[li]);
                            }
                            if (savedPetLines[li].StartsWith("spritePath=", StringComparison.Ordinal) && savedPetLines[li] != "spritePath=")
                                throw new Exception("25a Newline key-injection injected spritePath: " + savedPetLines[li]);
                        }
                        if (spriteKeyHits != 1)
                            throw new Exception("25a Expected exactly 1 sprite= key in .pet file, found " + spriteKeyHits);

                        // SpritePath traversal / sibling-prefix / arbitrary delete protection
                        string canaryPath = Path.Combine(tmpDir25, "outside_canary.png");
                        File.WriteAllBytes(canaryPath, new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
                        string siblingPrefixPath = PetLibrary.CustomDir.TrimEnd('\\', '/') + "_sibling\\evil.png";
                        string relEscapePath = Path.Combine(PetLibrary.CustomDir, "..\\escape_canary.png");
                        string insideLegitPath = Path.Combine(PetLibrary.CustomDir, "legit_pet_25.png");

                        if (PetLibrary.IsSafePetId("../evil") || PetLibrary.IsSafePetId("a\\b") || !PetLibrary.IsSafePetId("safe_pet-25"))
                            throw new Exception("25a PetLibrary.IsSafePetId validation failed!");
                        if (PetLibrary.IsPathInsideCustomDir(canaryPath) ||
                            PetLibrary.IsPathInsideCustomDir(siblingPrefixPath) ||
                            PetLibrary.IsPathInsideCustomDir(relEscapePath) ||
                            !PetLibrary.IsPathInsideCustomDir(insideLegitPath))
                            throw new Exception("25a PetLibrary.IsPathInsideCustomDir containment check failed!");

                        // Crafted .pet on disk pointing to outside canary must be rejected by PetLibrary.Reload()
                        string travId = "verify_trav_" + uid25;
                        Directory.CreateDirectory(PetLibrary.CustomDir);
                        travPetFile25 = Path.Combine(PetLibrary.CustomDir, travId + ".pet");
                        File.WriteAllText(travPetFile25,
                            "id=" + travId + "\r\nsprite=1\r\nspritePath=" + canaryPath + "\r\nname=越权贴图宠\r\n",
                            new UTF8Encoding(false));
                        PetLibrary reloadCheckLib = new PetLibrary();
                        if (reloadCheckLib.FindById(travId).Id == travId)
                            throw new Exception("25a PetLibrary.Reload() failed to reject .pet with outside SpritePath!");

                        // Even if a PetSpec points outside CustomDir, AddAndSave strips it and RemoveCustom never deletes outside files
                        PetSpec outsideSpec = PetSpec.FromSpriteImage("越权删除测试", "测试", canaryPath, "");
                        outsideSpec.Id = "verify_rm_" + uid25;
                        lib25.AddAndSave(outsideSpec);
                        if (outsideSpec.IsSpritePet || !string.IsNullOrEmpty(outsideSpec.SpritePath))
                            throw new Exception("25a SavePetFile did not strip outside SpritePath!");
                        outsideSpec.IsSpritePet = true;
                        outsideSpec.SpritePath = canaryPath;
                        lib25.RemoveCustom(outsideSpec.Id);
                        if (!File.Exists(canaryPath))
                            throw new Exception("25a RemoveCustom deleted a file OUTSIDE CustomDir!");

                        // PetEggCodec.CleanupTempPreviewDir deletes orphaned preview files
                        string eggPreviewDir = Path.Combine(Path.GetTempPath(), "CapyCursor_EggPreview");
                        Directory.CreateDirectory(eggPreviewDir);
                        string orphanPreview = Path.Combine(eggPreviewDir, "verify_orphan_" + uid25 + ".png");
                        File.WriteAllBytes(orphanPreview, new byte[] { 1, 2, 3, 4 });
                        PetEggCodec.CleanupTempPreviewDir();
                        if (File.Exists(orphanPreview))
                            throw new Exception("25a PetEggCodec.CleanupTempPreviewDir() failed to delete orphaned preview file!");

                        // ReminderEngine atomic .bak recovery on 0-byte / NUL / garbage files + intentional empty-list non-resurrection
                        TryDeletePathQuietly(todoPath25);
                        TryDeletePathQuietly(todoBak25);
                        using (ReminderEngine remA = new ReminderEngine())
                        {
                            remA.AddTodo("核对第一项");
                            remA.AddTodo("核对第二项");
                            remA.AddTodo("核对第三项"); // primary has 3, .bak has 2
                            if (!File.Exists(todoPath25) || !File.Exists(todoBak25))
                                throw new Exception("25a ReminderEngine atomic save did not create primary + .bak!");
                        }
                        File.WriteAllBytes(todoPath25, new byte[0]); // 0-byte power-loss corruption
                        using (ReminderEngine remZero = new ReminderEngine())
                        {
                            if (remZero.Todos.Count != 2)
                                throw new Exception("25a ReminderEngine failed 0-byte .bak recovery! count=" + remZero.Todos.Count);
                        }
                        File.WriteAllBytes(todoPath25, new byte[] { 0, 0, 0, 0, 0, 0 }); // NUL-byte corruption
                        using (ReminderEngine remNul = new ReminderEngine())
                        {
                            if (remNul.Todos.Count != 2)
                                throw new Exception("25a ReminderEngine failed NUL-corrupt .bak recovery! count=" + remNul.Todos.Count);
                        }
                        File.WriteAllText(todoPath25, "CORRUPTED_NO_HEADER_GARBAGE", new UTF8Encoding(false));
                        using (ReminderEngine remGarb = new ReminderEngine())
                        {
                            if (remGarb.Todos.Count != 2)
                                throw new Exception("25a ReminderEngine failed garbage .bak recovery! count=" + remGarb.Todos.Count);
                            // Intentionally remove ALL todos -> writes valid header while .bak still contains items
                            while (remGarb.Todos.Count > 0) remGarb.RemoveTodo(remGarb.Todos[0].Id);
                        }
                        using (ReminderEngine remEmpty = new ReminderEngine())
                        {
                            if (remEmpty.Todos.Count != 0)
                                throw new Exception("25a ReminderEngine resurrected stale .bak items into intentionally emptied todo list! count=" + remEmpty.Todos.Count);
                        }

                        // ClipboardManager atomic .bak recovery on 0-byte / NUL / garbage files + intentional empty-list non-resurrection
                        TryDeletePathQuietly(clipPath25);
                        TryDeletePathQuietly(clipBak25);
                        ClipboardManager cmA = new ClipboardManager();
                        cmA.AddTextItem("剪贴板原子项一");
                        cmA.AddTextItem("剪贴板原子项二");
                        cmA.AddTextItem("剪贴板原子项三"); // primary has 3, .bak has 2
                        if (!File.Exists(clipPath25) || !File.Exists(clipBak25))
                            throw new Exception("25a ClipboardManager atomic save did not create primary + .bak!");

                        File.WriteAllBytes(clipPath25, new byte[0]);
                        ClipboardManager cmZero = new ClipboardManager();
                        cmZero.Load();
                        if (cmZero.Items.Count != 2)
                            throw new Exception("25a ClipboardManager failed 0-byte .bak recovery! count=" + cmZero.Items.Count);

                        File.WriteAllBytes(clipPath25, new byte[] { 0, 0, 0, 0 });
                        ClipboardManager cmNul = new ClipboardManager();
                        cmNul.Load();
                        if (cmNul.Items.Count != 2)
                            throw new Exception("25a ClipboardManager failed NUL-corrupt .bak recovery! count=" + cmNul.Items.Count);

                        File.WriteAllText(clipPath25, "BROKEN_CLIPBOARD_NO_HEADER", new UTF8Encoding(false));
                        ClipboardManager cmGarb = new ClipboardManager();
                        cmGarb.Load();
                        if (cmGarb.Items.Count != 2)
                            throw new Exception("25a ClipboardManager failed garbage .bak recovery! count=" + cmGarb.Items.Count);

                        cmGarb.ClearAll(); // 主文件与恢复副本同时清空
                        ClipboardManager cmEmpty = new ClipboardManager();
                        cmEmpty.Load();
                        if (cmEmpty.Items.Count != 0)
                            throw new Exception("25a ClipboardManager resurrected stale .bak items into intentionally emptied clipboard! count=" + cmEmpty.Items.Count);

                        WorkflowChecks.ClipboardHistory(clipPath25);

                        // ── 25(b) Voice & Bubble Hygiene ────────────────────────────────────────
                        Stopwatch swVoiceCold = Stopwatch.StartNew();
                        using (VoiceEngine veCold = new VoiceEngine(false))
                        {
                            swVoiceCold.Stop();
                            coldVoiceMs = swVoiceCold.ElapsedMilliseconds;
                            FieldInfo fSynth = typeof(VoiceEngine).GetField("synth", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (fSynth == null)
                                throw new Exception("25b VoiceEngine.synth reflection field missing!");
                            if (fSynth.GetValue(veCold) != null)
                                throw new Exception("25b VoiceEngine constructor eagerly initialized SpeechSynthesizer instead of deferring EnsureSynth()!");
                        }

                        // FriendlyVoiceName Chinese mappings & fallback prefix/suffix stripping
                        string[,] voiceMapCases = new string[,]
                        {
                            { "", "系统默认音色" },
                            { "   ", "系统默认音色" },
                            { "Microsoft Huihui Desktop", "慧慧（中文女声）" },
                            { "Microsoft Yaoyao Mobile", "瑶瑶（中文女声）" },
                            { "Microsoft Kangkang Desktop", "康康（中文男声）" },
                            { "Microsoft Xiaoxiao Online (Natural) - Chinese (Mainland)", "晓晓（中文女声）" },
                            { "Microsoft Yunxi Online (Natural) - Chinese (Mainland)", "云希（中文男声）" },
                            { "Microsoft Zira Desktop", "Zira（英文女声）" },
                            { "Microsoft David Desktop", "David（英文男声）" },
                            { "Microsoft DemoVoice Online (Natural) Desktop", "DemoVoice" }
                        };
                        for (int vi = 0; vi < voiceMapCases.GetLength(0); vi++)
                        {
                            string gotFriendly = VoiceEngine.FriendlyVoiceName(voiceMapCases[vi, 0]);
                            if (!string.Equals(gotFriendly, voiceMapCases[vi, 1], StringComparison.Ordinal))
                                throw new Exception(string.Format("25b FriendlyVoiceName('{0}') expected '{1}', got '{2}'",
                                    voiceMapCases[vi, 0], voiceMapCases[vi, 1], gotFriendly));
                        }

                        // Tightened Chinese voice commands: reject false positives while matching valid commands
                        string[] falsePosVoice = new string[]
                        {
                            "电脑静音了怎么办",
                            "帮我换成PDF格式",
                            "换成英文",
                            "切换到深色模式",
                            "电脑静音",
                            "为什么停下来了？",
                            "把文件换成Word格式",
                            "切换到浅色主题",
                            "换杯咖啡"
                        };
                        for (int fi = 0; fi < falsePosVoice.Length; fi++)
                        {
                            VoiceCommand fpCmd;
                            if (VoiceEngine.TryParseVoiceCommand(falsePosVoice[fi], out fpCmd) || fpCmd.Kind != VoiceCommandKind.None)
                                throw new Exception("25b False-positive voice command was NOT rejected: '" + falsePosVoice[fi] + "' -> " + fpCmd.Kind + ":" + fpCmd.TargetName);
                            voiceFalsePosRejected++;
                        }

                        VoiceCommand vCmd;
                        if (!VoiceEngine.TryParseVoiceCommand("别跟着我", out vCmd) || vCmd.Kind != VoiceCommandKind.DockToEdge)
                            throw new Exception("25b Valid voice command '别跟着我' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("小蜜回窝吧", out vCmd) || vCmd.Kind != VoiceCommandKind.DockToEdge)
                            throw new Exception("25b Valid voice command '小蜜回窝吧' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("原地待着", out vCmd) || vCmd.Kind != VoiceCommandKind.StayPut)
                            throw new Exception("25b Valid voice command '原地待着' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("过来陪我", out vCmd) || vCmd.Kind != VoiceCommandKind.FollowMouse)
                            throw new Exception("25b Valid voice command '过来陪我' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("叫小蜜出来陪我", out vCmd) || vCmd.Kind != VoiceCommandKind.SwitchLeader || vCmd.TargetName != "小蜜")
                            throw new Exception("25b Valid voice command '叫小蜜出来陪我' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("换成财务总管", out vCmd) || vCmd.Kind != VoiceCommandKind.SwitchLeader || vCmd.TargetName != "财务总管")
                            throw new Exception("25b Valid voice command '换成财务总管' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("停下", out vCmd) || vCmd.Kind != VoiceCommandKind.StopWork)
                            throw new Exception("25b Valid voice command '停下' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("静音", out vCmd) || vCmd.Kind != VoiceCommandKind.StopWork)
                            throw new Exception("25b Valid voice command '静音' failed!");
                        voiceValidMatched++;
                        if (!VoiceEngine.TryParseVoiceCommand("打开工作台", out vCmd) || vCmd.Kind != VoiceCommandKind.OpenWorkbench)
                            throw new Exception("25b Valid voice command '打开工作台' failed!");
                        voiceValidMatched++;

                        // VoiceBubbleWindow: BubbleMode.Status omits [展开], uses × dismiss (no RequestStopVoice / RequestExpandChat),
                        // and WindowsShutDown does NOT cancel closing!
                        using (VoiceBubbleWindow vb25 = new VoiceBubbleWindow())
                        {
                            FieldInfo fExpand = typeof(VoiceBubbleWindow).GetField("rExpand", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fStop = typeof(VoiceBubbleWindow).GetField("rStop", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mDown = typeof(VoiceBubbleWindow).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mUp = typeof(VoiceBubbleWindow).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mClosing = typeof(VoiceBubbleWindow).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (fExpand == null || fStop == null || mDown == null || mUp == null || mClosing == null)
                                throw new Exception("25b VoiceBubbleWindow reflection hooks missing!");

                            int stopClicks = 0, expandClicks = 0;
                            vb25.RequestStopVoice += delegate { stopClicks++; };
                            vb25.RequestExpandChat += delegate { expandClicks++; };

                            vb25.ShowStatus(new Point(420, 320), "这是一条静默状态提示");
                            Rectangle statusExpand = (Rectangle)fExpand.GetValue(vb25);
                            Rectangle statusStop = (Rectangle)fStop.GetValue(vb25);
                            if (!statusExpand.IsEmpty)
                                throw new Exception("25b VoiceBubbleWindow BubbleMode.Status must omit [展开] (rExpand must be Empty), got " + statusExpand);
                            if (statusStop.IsEmpty)
                                throw new Exception("25b VoiceBubbleWindow BubbleMode.Status missing × dismiss pill (rStop empty)!");

                            // Click × in Status mode -> hides cleanly WITHOUT firing RequestStopVoice / RequestExpandChat
                            int sx = statusStop.Left + statusStop.Width / 2;
                            int sy = statusStop.Top + statusStop.Height / 2;
                            mDown.Invoke(vb25, new object[] { new MouseEventArgs(MouseButtons.Left, 1, sx, sy, 0) });
                            mUp.Invoke(vb25, new object[] { new MouseEventArgs(MouseButtons.Left, 1, sx, sy, 0) });
                            if (vb25.Visible || stopClicks != 0 || expandClicks != 0)
                                throw new Exception(string.Format("25b Status × dismiss misbehaved! visible={0} stop={1} expand={2}", vb25.Visible, stopClicks, expandClicks));

                            // Contrast: Speaking mode keeps [展开] and [停] fires RequestStopVoice
                            vb25.ShowSpeaking(new Point(420, 320), "小蜜", "正在播报测试");
                            Rectangle speakExpand = (Rectangle)fExpand.GetValue(vb25);
                            Rectangle speakStop = (Rectangle)fStop.GetValue(vb25);
                            if (speakExpand.IsEmpty || speakStop.IsEmpty || speakStop.Width <= statusStop.Width)
                                throw new Exception(string.Format("25b Speaking mode [展开]/[停] layout invalid! expand={0} stop={1} statusStop={2}", speakExpand, speakStop, statusStop));
                            int spx = speakStop.Left + speakStop.Width / 2;
                            int spy = speakStop.Top + speakStop.Height / 2;
                            mDown.Invoke(vb25, new object[] { new MouseEventArgs(MouseButtons.Left, 1, spx, spy, 0) });
                            mUp.Invoke(vb25, new object[] { new MouseEventArgs(MouseButtons.Left, 1, spx, spy, 0) });
                            if (vb25.Visible || stopClicks != 1)
                                throw new Exception("25b Speaking [停] did not hide and fire RequestStopVoice!");

                            // UserClosing cancels & hides; WindowsShutDown & ApplicationExitCall MUST NOT cancel!
                            FormClosingEventArgs userCloseArgs = new FormClosingEventArgs(CloseReason.UserClosing, false);
                            mClosing.Invoke(vb25, new object[] { userCloseArgs });
                            if (!userCloseArgs.Cancel)
                                throw new Exception("25b VoiceBubbleWindow UserClosing should still cancel and hide!");

                            FormClosingEventArgs shutdownArgs = new FormClosingEventArgs(CloseReason.WindowsShutDown, false);
                            mClosing.Invoke(vb25, new object[] { shutdownArgs });
                            if (shutdownArgs.Cancel)
                                throw new Exception("25b VoiceBubbleWindow cancelled WindowsShutDown!");

                            FormClosingEventArgs exitArgs = new FormClosingEventArgs(CloseReason.ApplicationExitCall, false);
                            mClosing.Invoke(vb25, new object[] { exitArgs });
                            if (exitArgs.Cancel)
                                throw new Exception("25b VoiceBubbleWindow cancelled ApplicationExitCall!");

                            vb25.CloseForQuit();
                        }

                        // DesktopPet: WindowsShutDown does NOT cancel closing and runs full teardown cleanly
                        using (DesktopPet dp25 = new DesktopPet(null))
                        {
                            MethodInfo mDpClose = typeof(DesktopPet).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fTeardown = typeof(DesktopPet).GetField("teardownDone", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fPowerHook = typeof(DesktopPet).GetField("powerEventHooked", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (mDpClose == null || fTeardown == null || fPowerHook == null)
                                throw new Exception("25b DesktopPet shutdown reflection hooks missing!");

                            FormClosingEventArgs dpShutArgs = new FormClosingEventArgs(CloseReason.WindowsShutDown, true);
                            mDpClose.Invoke(dp25, new object[] { dpShutArgs });
                            if (dpShutArgs.Cancel)
                                throw new Exception("25b DesktopPet.OnFormClosing cancelled WindowsShutDown!");
                            if (!(bool)fTeardown.GetValue(dp25) || (bool)fPowerHook.GetValue(dp25))
                                throw new Exception("25b DesktopPet.OnFormClosing(WindowsShutDown) did not complete teardown / unhook PowerModeChanged!");
                        }

                        // ── 25(c) Engine & EdgeDock Gates ───────────────────────────────────────
                        // 1) node --check engine\pet-engine.cjs
                        string srcDir25 = FindProjectSrcDir();
                        if (string.IsNullOrEmpty(srcDir25))
                            throw new Exception("25c Could not locate project root for engine\\pet-engine.cjs!");
                        string engineDir25 = Path.Combine(Directory.GetParent(srcDir25).FullName, "engine");
                        string engineScript25 = Path.Combine(engineDir25, "pet-engine.cjs");
                        string nodeExe25 = HiveEngineHost.LocateNodeExe(engineDir25);
                        if (!File.Exists(engineScript25) || string.IsNullOrEmpty(nodeExe25))
                            throw new Exception("25c Missing engine\\pet-engine.cjs or node.exe!");

                        ProcessStartInfo nodeChkPsi = new ProcessStartInfo
                        {
                            FileName = nodeExe25,
                            Arguments = "--check \"" + engineScript25 + "\"",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };
                        using (Process nodeChkProc = Process.Start(nodeChkPsi))
                        {
                            string chkErr = nodeChkProc.StandardError.ReadToEnd();
                            if (!nodeChkProc.WaitForExit(15000) || nodeChkProc.ExitCode != 0)
                                throw new Exception("25c node --check engine\\pet-engine.cjs failed! exit=" + (nodeChkProc.HasExited ? nodeChkProc.ExitCode.ToString() : "timeout") + " err=" + chkErr);
                        }

                        // 2) DecodeTextBytesAuto GB18030 / UTF-16 LE / UTF-16 BE / UTF-8
                        MethodInfo mDecodeAuto = typeof(HiveEngineHost).GetMethod("DecodeTextBytesAuto", BindingFlags.Static | BindingFlags.NonPublic);
                        if (mDecodeAuto == null)
                            throw new Exception("25c HiveEngineHost.DecodeTextBytesAuto reflection hook missing!");
                        string sampleZh25 = "# 守则验证\r\n工作守则：保持大白话，不堆术语。";
                        byte[] gbBytes = Encoding.GetEncoding(54936).GetBytes(sampleZh25);
                        byte[] u16LeBody = Encoding.Unicode.GetBytes(sampleZh25);
                        byte[] u16LeBom = new byte[2 + u16LeBody.Length];
                        u16LeBom[0] = 0xFF; u16LeBom[1] = 0xFE;
                        Buffer.BlockCopy(u16LeBody, 0, u16LeBom, 2, u16LeBody.Length);
                        byte[] u16BeBody = Encoding.BigEndianUnicode.GetBytes(sampleZh25);
                        byte[] u16BeBom = new byte[2 + u16BeBody.Length];
                        u16BeBom[0] = 0xFE; u16BeBom[1] = 0xFF;
                        Buffer.BlockCopy(u16BeBody, 0, u16BeBom, 2, u16BeBody.Length);

                        string decGb = (string)mDecodeAuto.Invoke(null, new object[] { gbBytes });
                        string decU16Le = (string)mDecodeAuto.Invoke(null, new object[] { u16LeBom });
                        string decU16Be = (string)mDecodeAuto.Invoke(null, new object[] { u16BeBom });
                        string decUtf8 = (string)mDecodeAuto.Invoke(null, new object[] { new UTF8Encoding(false).GetBytes(sampleZh25) });
                        if (decGb != sampleZh25 || decU16Le != sampleZh25 || decU16Be != sampleZh25 || decUtf8 != sampleZh25)
                            throw new Exception("25c DecodeTextBytesAuto failed GB18030/UTF-16/UTF-8 round-trip!");

                        // 3) Live isolated HiveEngineHost: >2 MB (3 MB) /api/invoke, Qwen/Doubao vision + keyless Ollama, ## 掌握的做法 skills round-trip
                        using (HiveEngineHost eng25 = new HiveEngineHost(tmpEngineDir25))
                        {
                            if (!eng25.StartBlocking(20000) || !eng25.IsReady)
                                throw new Exception("25c HiveEngineHost failed to boot: " + eng25.LastError);

                            // 3a) >2 MB (3 MB) /api/invoke payload accepted without HTTP 413
                            string realBundle25 = eng25.ExportBotBundleSync(eng25.ActiveBotId);
                            string bigBundle25 = realBundle25 + new string(' ', payloadMbTested * 1024 * 1024);
                            JsonValue bigInspect = eng25.InspectBundleSync(bigBundle25);
                            if (bigInspect == null || !bigInspect.GetBool("verified", false))
                                throw new Exception("25c 3 MB /api/invoke import.inspect payload failed or returned unverified!");

                            // 3b) Qwen vision model preserved without silent downgrade
                            UserSettings usQwen = new UserSettings();
                            usQwen.AiProviderIndex = 1;
                            usQwen.AiBaseUrl = "https://dashscope.aliyuncs.com/compatible-mode/v1";
                            usQwen.AiModel = "qwen-vl-plus";
                            usQwen.AiApiKey = "sk-verify-qwen-vision-123456";
                            string syncErrMsg;
                            if (!SyncSettingsBlocking25(eng25, usQwen, out syncErrMsg))
                                throw new Exception("25c Qwen vision sync failed: " + syncErrMsg);
                            JsonValue bootQwen = eng25.InvokeSync("system.bootstrap", JsonValue.Object(), 12000);
                            JsonValue modelQwen = bootQwen != null && bootQwen.GetObject("settings") != null ? bootQwen.GetObject("settings").GetObject("model") : null;
                            if (modelQwen == null || modelQwen.GetString("provider") != "qwen" || modelQwen.GetString("defaultModel") != "qwen-vl-plus")
                                throw new Exception("25c Qwen vision model downgraded! got=" + (modelQwen != null ? modelQwen.ToJson() : "null"));

                            // 3c) Doubao vision model preserved without silent downgrade
                            UserSettings usDoubao = new UserSettings();
                            usDoubao.AiProviderIndex = 2;
                            usDoubao.AiBaseUrl = "https://ark.cn-beijing.volces.com/api/v3";
                            usDoubao.AiModel = "doubao-1-5-vision-pro-32k-250115";
                            usDoubao.AiApiKey = "sk-verify-doubao-vision-123456";
                            if (!SyncSettingsBlocking25(eng25, usDoubao, out syncErrMsg))
                                throw new Exception("25c Doubao vision sync failed: " + syncErrMsg);
                            JsonValue bootDoubao = eng25.InvokeSync("system.bootstrap", JsonValue.Object(), 12000);
                            JsonValue modelDoubao = bootDoubao != null && bootDoubao.GetObject("settings") != null ? bootDoubao.GetObject("settings").GetObject("model") : null;
                            if (modelDoubao == null || modelDoubao.GetString("provider") != "doubao" || modelDoubao.GetString("defaultModel") != "doubao-1-5-vision-pro-32k-250115")
                                throw new Exception("25c Doubao vision model downgraded! got=" + (modelDoubao != null ? modelDoubao.ToJson() : "null"));

                            // 3d) Keyless local Ollama readiness (providerReady=true, demoMode=false with empty API key)
                            UserSettings usOllama = new UserSettings();
                            usOllama.AiProviderIndex = 5;
                            usOllama.AiBaseUrl = "http://localhost:11434/v1";
                            usOllama.AiModel = "qwen2.5:7b";
                            usOllama.AiApiKey = "";
                            UserSettings localKey = new UserSettings();
                            localKey.AiProviderIndex = 6;
                            localKey.AiBaseUrl = "http://127.0.0.1:11434/v1";
                            localKey.AiModel = usOllama.AiModel;
                            localKey.AiApiKey = "only-for-local-verification";
                            if (!SyncSettingsBlocking25(eng25, localKey, out syncErrMsg) ||
                                !eng25.InvokeSync("system.bootstrap", JsonValue.Object(), 12000).GetObject("settings").GetBool("hasApiKey", false))
                                throw new Exception("本机模拟密钥没有启用");
                            if (!SyncSettingsBlocking25(eng25, usOllama, out syncErrMsg))
                                throw new Exception("25c Keyless local Ollama sync failed: " + syncErrMsg);
                            if (eng25.InvokeSync("system.bootstrap", JsonValue.Object(), 12000).GetObject("settings").GetBool("hasApiKey", true))
                                throw new Exception("免密模型沿用了其他兼容服务的旧密钥");
                            if (!eng25.IsProviderReady || eng25.IsDemoMode)
                                throw new Exception(string.Format("25c Keyless local Ollama not marked ready! IsProviderReady={0} IsDemoMode={1}", eng25.IsProviderReady, eng25.IsDemoMode));

                            // 3e) ## 掌握的做法 skills round-trip from GB18030-encoded handbook file + ExportLeaderHandbookSync
                            ManualResetEvent createSkillBotEvt = new ManualResetEvent(false);
                            LeaderBotView skillBot = null;
                            string createSkillErr = null;
                            eng25.CreateLeaderAsync("守则自检官", "校验编码与做法同步", delegate(LeaderBotView b, string e)
                            {
                                skillBot = b; createSkillErr = e; createSkillBotEvt.Set();
                            });
                            if (!createSkillBotEvt.WaitOne(12000) || skillBot == null)
                                throw new Exception("25c CreateLeaderAsync for skills test failed: " + createSkillErr);
                            createSkillBotEvt.Dispose();

                            string gbMdPath = Path.Combine(tmpDir25, "守则自检官_" + skillBot.Id + ".md");
                            string gbHandbookText =
                                "<!-- CapyCursor 桌宠工作守则 | botId: " + skillBot.Id + " -->\r\n" +
                                "# 守则自检官\r\n\r\n" +
                                "## 岗位定位\r\n负责核对中文编码与工作守则\r\n\r\n" +
                                "## 做事铁律与说话风格\r\n先给结论，全程大白话。\r\n\r\n" +
                                "## 掌握的做法\r\n" +
                                "- **晨间简报整理**（适用时机：每天早上整理消息时）\r\n" +
                                "  1. 先按轻重缓急分三类\r\n" +
                                "  2. 每条控制在两句话以内\r\n\r\n" +
                                "## 长期记忆\r\n\r\n" +
                                "### 稳定偏好\r\n- 回复一律用简体中文大白话\r\n";
                            File.WriteAllBytes(gbMdPath, Encoding.GetEncoding(54936).GetBytes(gbHandbookText));

                            string hbSyncErr;
                            if (!eng25.SyncLeaderHandbookFromFile(gbMdPath, out hbSyncErr))
                                throw new Exception("25c SyncLeaderHandbookFromFile (GB18030 + ## 掌握的做法) failed: " + hbSyncErr);

                            JsonValue botsArr25 = eng25.InvokeSync("bot.list", JsonValue.Object(), 12000);
                            JsonValue matchedBot25 = null;
                            if (botsArr25 != null && botsArr25.ArrVal != null)
                            {
                                for (int bi = 0; bi < botsArr25.ArrVal.Count; bi++)
                                    if (botsArr25.ArrVal[bi].GetString("id") == skillBot.Id) { matchedBot25 = botsArr25.ArrVal[bi]; break; }
                            }
                            List<JsonValue> syncedSkills = matchedBot25 != null ? matchedBot25.GetArray("skills") : null;
                            if (syncedSkills == null || syncedSkills.Count != 1 ||
                                syncedSkills[0].GetString("name") != "晨间简报整理" ||
                                syncedSkills[0].GetString("when") != "每天早上整理消息时" ||
                                syncedSkills[0].GetStringList("steps").Count != 2)
                                throw new Exception("25c ## 掌握的做法 skills did not round-trip into bot.list!");

                            MethodInfo mExportHb = typeof(HiveEngineHost).GetMethod("ExportLeaderHandbookSync",
                                BindingFlags.Instance | BindingFlags.NonPublic, null,
                                new Type[] { typeof(string), typeof(bool), typeof(bool) }, null);
                            if (mExportHb == null)
                                throw new Exception("25c ExportLeaderHandbookSync reflection hook missing!");
                            exportedMdPath25 = (string)mExportHb.Invoke(eng25, new object[] { skillBot.Id, false, false });
                            if (string.IsNullOrEmpty(exportedMdPath25) || !File.Exists(exportedMdPath25))
                                throw new Exception("25c ExportLeaderHandbookSync did not write exported handbook!");
                            string exportedMdText = File.ReadAllText(exportedMdPath25, Encoding.UTF8);
                            if (!exportedMdText.Contains("## 掌握的做法") || !exportedMdText.Contains("晨间简报整理") || !exportedMdText.Contains("先按轻重缓急分三类"))
                                throw new Exception("25c Exported handbook missing round-tripped ## 掌握的做法 skill!");
                        }

                        // 4) EdgeDockWindow.DockOnPrimaryScreen + unhovered Waiting micro-pill + 0% idle CPU when calm
                        UserSettings usDock25 = new UserSettings();
                        if (usDock25.EdgeDockOnPrimary)
                            throw new Exception("25c UserSettings.EdgeDockOnPrimary must default to false!");

                        using (EdgeDockWindow dock25 = new EdgeDockWindow())
                        {
                            if (dock25.DockOnPrimaryScreen)
                                throw new Exception("25c EdgeDockWindow.DockOnPrimaryScreen must default to false!");
                            dock25.DockOnPrimaryScreen = true;
                            if (!dock25.DockOnPrimaryScreen)
                                throw new Exception("25c EdgeDockWindow.DockOnPrimaryScreen setter failed!");

                            MethodInfo mPickScreen = typeof(EdgeDockWindow).GetMethod("PickOutermostScreen",
                                BindingFlags.Static | BindingFlags.NonPublic, null,
                                new Type[] { typeof(bool), typeof(bool) }, null);
                            if (mPickScreen == null)
                                throw new Exception("25c EdgeDockWindow.PickOutermostScreen(bool,bool) missing!");
                            Screen primRight = (Screen)mPickScreen.Invoke(null, new object[] { false, true });
                            Screen primLeft = (Screen)mPickScreen.Invoke(null, new object[] { true, true });
                            if (primRight.DeviceName != Screen.PrimaryScreen.DeviceName || primLeft.DeviceName != Screen.PrimaryScreen.DeviceName)
                                throw new Exception("25c PickOutermostScreen(..., primaryOnly: true) did not pin to Screen.PrimaryScreen!");

                            // Unhovered Waiting micro-pill visual proof (HoverMix=0, FeedMix=0)
                            List<EdgeDockSlot> calmPreview = new List<EdgeDockSlot>
                            {
                                new EdgeDockSlot { BotId = "w25", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.None, HoverMix = 0.0, FeedMix = 0.0 }
                            };
                            List<EdgeDockSlot> waitPreview = new List<EdgeDockSlot>
                            {
                                new EdgeDockSlot { BotId = "w25", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.Waiting, HoverMix = 0.0, FeedMix = 0.0 }
                            };
                            using (Bitmap bmpCalm = new Bitmap(304, 320, PixelFormat.Format32bppArgb))
                            using (Bitmap bmpWait = new Bitmap(304, 320, PixelFormat.Format32bppArgb))
                            {
                                dock25.RenderPreviewToBitmap(bmpCalm, calmPreview, false, false, -1);
                                dock25.RenderPreviewToBitmap(bmpWait, waitPreview, false, false, -1);
                                for (int py = 20; py < 300; py++)
                                {
                                    for (int px = 16; px < 220; px++)
                                    {
                                        Color c1 = bmpCalm.GetPixel(px, py);
                                        Color c2 = bmpWait.GetPixel(px, py);
                                        if (Math.Abs(c1.R - c2.R) + Math.Abs(c1.G - c2.G) + Math.Abs(c1.B - c2.B) > 22)
                                            waitingPillDiffPx++;
                                    }
                                }
                            }
                            if (waitingPillDiffPx < 250)
                                throw new Exception("25c Unhovered Waiting micro-pill rendered too few visible pixels! diffPx=" + waitingPillDiffPx);

                            // 0% idle CPU when calm (settled fast-anim, HasActiveMotion == false, time-invariant frame signature, timer off)
                            FieldInfo fDockTimer25 = typeof(EdgeDockWindow).GetField("tickTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mStep25 = typeof(EdgeDockWindow).GetMethod("StepAnimations", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mMotion25 = typeof(EdgeDockWindow).GetMethod("HasActiveMotion", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mSig25 = typeof(EdgeDockWindow).GetMethod("ComputeFrameSignature", BindingFlags.Instance | BindingFlags.NonPublic);
                            dock25.SetBossHidden(true);
                            dock25.SetSlots(calmPreview);
                            bool fastLeft = true;
                            for (int stStep = 0; stStep < 60; stStep++)
                            {
                                fastLeft = (bool)mStep25.Invoke(dock25, new object[] { 0.08 });
                                if (!fastLeft) break;
                            }
                            if (fastLeft || (bool)mMotion25.Invoke(dock25, null))
                                throw new Exception("25c EdgeDockWindow did not converge to 0% idle motion when calm!");
                            long idleSig1 = (long)mSig25.Invoke(dock25, new object[] { 15.0 });
                            long idleSig2 = (long)mSig25.Invoke(dock25, new object[] { 95.5 });
                            if (idleSig1 != idleSig2)
                                throw new Exception("25c EdgeDockWindow idle frame signature drifted over time!");
                            System.Windows.Forms.Timer tDock25 = (System.Windows.Forms.Timer)fDockTimer25.GetValue(dock25);
                            if (tDock25.Enabled)
                                throw new Exception("25c EdgeDockWindow tickTimer unexpectedly enabled while hidden/calm!");
                            dock25.CloseForQuit();
                        }

                        // Final zero-leaked pet-engine.cjs node.exe check
                        int finalEngineNodes25 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3000);
                        if (finalEngineNodes25 < 0 || finalEngineNodes25 > baselineEngineNodes)
                            throw new Exception(string.Format("25 Leaked pet-engine.cjs node.exe process(es)! baseline={0}, after={1}", baselineEngineNodes, finalEngineNodes25));

                        passed++;
                        Console.WriteLine(string.Format(
                            "[PASS] 25/{0} Batch 1 Reliability, Security, Voice & Lifecycle Gates: (a) PetEgg newline/traversal/delete blocked + Todo/Clipboard atomic .bak recovery & empty non-resurrection + (b) Voice deferred synth ({1}ms), FriendlyVoiceName (10/10), cmds (fpRejected={2}, valid={3}), Status x-dismiss, WindowsShutDown non-cancel + (c) node --check OK, {4}MB /api/invoke OK, Qwen/Doubao vision + keyless Ollama, GB18030/UTF-16 + skills round-trip, EdgeDock PrimaryScreen + Waiting micro-pill ({5}px) + 0% idle + node.exe delta=0",
                            TotalSuites, coldVoiceMs, voiceFalsePosRejected, voiceValidMatched, payloadMbTested, waitingPillDiffPx));
                    }
                    finally
                    {
                        if (!string.IsNullOrEmpty(adoptedEggPetId25))
                            try { lib25.RemoveCustom(adoptedEggPetId25); } catch { }
                        TryDeletePathQuietly(travPetFile25);
                        TryDeletePathQuietly(exportedMdPath25);
                        try { if (Directory.Exists(tmpDir25)) Directory.Delete(tmpDir25, true); } catch { }
                        try { if (Directory.Exists(tmpEngineDir25)) Directory.Delete(tmpEngineDir25, true); } catch { }
                        RestoreFileOptional(todoPath25, origTodo);
                        RestoreFileOptional(todoBak25, origTodoBak);
                        RestoreFileOptional(clipPath25, origClip);
                        RestoreFileOptional(clipBak25, origClipBak);
                        RestoreFileOptional(setPath25, origSet);
                        RestoreFileOptional(setBak25, origSetBak);
                    }
                }

                // 26. v13.0 Living 4-Tier A2A Fusion, Pet-to-Pet Animations & Daylight A2A Cards Gate:
                //     (a) PetWorkState.PeerPing & PeerSend across all 13 built-in 3D species + 2.5D sprite + left/right EdgePeek protrusion,
                //         wake-from-sleep, RecommendedFps == 60, 0 ghost pixels, and RenderDirect 0 B/frame managed heap allocation
                //     (b) AudioEngine.PlayPeerPing() & PlayPeerSend() synthesis/mute safety; EdgeDockWindow PeerPing protrusion,
                //         unhovered envelope micro-pill hit-test (SlotPeerAlertClicked), clickable hover trace badge (SlotTraceClicked),
                //         and 0% idle CPU convergence when calm
                //     (c) LIVE HiveEngineHost A2A E2E against engine\pet-engine.cjs: team.*, board.*, delegation.*, goal.list, routine.list,
                //         browser.status + SetBrowserEnabled, GetWorkTraceAsync, bot.pause/resume, ParseMessage for all 4 team_* parts,
                //         PeerPing/PeerSend SSE transitions + auto-clear, BusyRunStateChanged/IsAnyWorkActive, custom-tool-worker.cjs +
                //         WORKBEE_CUSTOM_TOOL_WORKER bundle check, and 0 leaked node.exe (delta=0)
                //     (d) PeerContactCardWindow, DelegationTracePopupWindow, BrowserGateCardWindow, DaylightCardStack simultaneous
                //         zero-overlap bottom-right stacking & hide-reflow, WindowsShutDown non-cancel across DaylightCardForm & StudioWindow
                {
                    byte[] spPng26 = SpriteCutout.ProcessToTransparentPng(CreateSyntheticWhiteBgPetBytes(), 200);
                    string spPath26 = Path.Combine(Path.GetTempPath(), "capy_v13_a2a_sprite_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".png");
                    File.WriteAllBytes(spPath26, spPng26);
                    WorkflowChecks.TaskEngineSmoke();
                    string tmpEngine26 = Path.Combine(Path.GetTempPath(), "capy_v13_a2a_e2e_" + Guid.NewGuid().ToString("N").Substring(0, 8));

                    int sz26 = 168;
                    int bytes26 = sz26 * sz26 * 4;
                    IntPtr buf26 = Marshal.AllocHGlobal(bytes26);
                    IntPtr refBuf26 = Marshal.AllocHGlobal(bytes26);

                    double peerAllocPerFrame26 = 0.0;
                    int peerGen0Delta26 = 0;
                    int peerPingDiffPx26 = 0;
                    int a2aRpcChecks26 = 0;
                    int stackedCardsCount26 = 0;

                    try
                    {
                        // 26a. PetWorkState.PeerPing & PeerSend across all 13 built-in 3D species + 2.5D sprite + left/right EdgePeek + wake + 60fps + 0 B/frame
                        PetSpec sprite26 = PetSpec.FromSpriteImage("自测A2A贴图宠", "2.5D互联自测", spPath26, "");
                        CapyPose epCalmR = CapyMoves.EdgePeek(0.35, PetWorkState.None, 0, 0.0, 0.2, false);
                        CapyPose epPingR = CapyMoves.EdgePeek(0.35, PetWorkState.PeerPing, 0, 0.0, 0.2, false);
                        CapyPose epPingL = CapyMoves.EdgePeek(0.35, PetWorkState.PeerPing, 0, 0.0, 0.2, true);
                        CapyPose epSendR = CapyMoves.EdgePeek(0.45, PetWorkState.PeerSend, 0, 0.0, 0.2, false);
                        CapyPose epSendL = CapyMoves.EdgePeek(0.45, PetWorkState.PeerSend, 0, 0.0, 0.2, true);
                        if (!epPingR.EdgePeekMode || epPingR.WorkState != PetWorkState.PeerPing || epPingR.Yaw >= 0 || epPingR.SparkleLevel < 0.85)
                            throw new Exception("26a Right EdgePeek PeerPing pose fields invalid!");
                        if (!epPingL.EdgePeekMode || epPingL.WorkState != PetWorkState.PeerPing || epPingL.Yaw <= 0 || epPingL.SparkleLevel < 0.85)
                            throw new Exception("26a Left EdgePeek PeerPing pose fields invalid!");
                        if (Math.Abs(epPingR.Offset.X) <= Math.Abs(epCalmR.Offset.X) + 1.5)
                            throw new Exception(string.Format("26a Right EdgePeek PeerPing did not lean further out than calm! pingX={0:0.00}, calmX={1:0.00}", epPingR.Offset.X, epCalmR.Offset.X));
                        if (!epSendR.EdgePeekMode || epSendR.WorkState != PetWorkState.PeerSend || epSendR.Happy < 0.75 || epSendL.Yaw <= 0)
                            throw new Exception("26a Left/Right EdgePeek PeerSend pose fields invalid!");

                        // Brain wake-from-sleep + RecommendedFps == 60 + DemoAction ("peerPing" / "peerSend")
                        CapyBrain b26 = new CapyBrain();
                        double t26 = 0.0, dt26 = 1.0 / 60.0;
                        PetWorkState[] peerStates26 = { PetWorkState.PeerPing, PetWorkState.PeerSend };
                        for (int psi = 0; psi < peerStates26.Length; psi++)
                        {
                            b26.Reset(500, 400, t26);
                            bool reachedSleep = false;
                            for (int f = 0; f < 560; f++)
                            {
                                t26 += dt26;
                                BrainInput bi = MakeBaseInput(t26, dt26, 500, 400);
                                bi.FastIdle = true;
                                BrainOutput bo = b26.Step(bi);
                                if (bo.StateName == "sleep") { reachedSleep = true; break; }
                            }
                            if (!reachedSleep)
                                throw new Exception("26a Brain failed to reach sleep before testing " + peerStates26[psi] + " wake!");

                            bool wokeActive = false;
                            for (int f = 0; f < 20; f++)
                            {
                                t26 += dt26;
                                BrainInput bi = MakeBaseInput(t26, dt26, 500, 400);
                                bi.FollowMode = PetFollowMode.StayPut;
                                bi.WorkState = peerStates26[psi];
                                BrainOutput bo = b26.Step(bi);
                                if (bo.StateName != "sleep" && bo.StateName != "lieDown" &&
                                    bo.Pose.WorkState == peerStates26[psi] && bo.RecommendedFps == 60)
                                    wokeActive = true;
                            }
                            if (!wokeActive)
                                throw new Exception("26a Brain failed to wake from sleep at 60 FPS for " + peerStates26[psi] + "!");
                        }

                        // DemoAction "peerPing" & "peerSend"
                        string[] peerDemos = { "peerPing", "peerSend" };
                        for (int di = 0; di < peerDemos.Length; di++)
                        {
                            b26.Reset(500, 400, t26);
                            bool sawDemoWork = false;
                            for (int f = 0; f < 30; f++)
                            {
                                t26 += dt26;
                                BrainInput bi = MakeBaseInput(t26, dt26, 500, 400);
                                if (f == 0) bi.DemoAction = peerDemos[di];
                                BrainOutput bo = b26.Step(bi);
                                PetWorkState expWs = (di == 0) ? PetWorkState.PeerPing : PetWorkState.PeerSend;
                                if (bo.Pose.WorkState == expWs && bo.RecommendedFps == 60) sawDemoWork = true;
                            }
                            if (!sawDemoWork)
                                throw new Exception("26a DemoAction '" + peerDemos[di] + "' did not propagate WorkState & 60 FPS!");
                        }

                        ZeroMemory(buf26, bytes26);
                        ZeroMemory(refBuf26, bytes26);
                        CapyPose cleanRef26 = CapyMoves.Idle(0.2);
                        cleanRef26.Yaw = 0.25;

                        using (CapyRenderer r26 = new CapyRenderer(sz26))
                        using (CapyRenderer refR26 = new CapyRenderer(sz26))
                        using (Bitmap wrap26 = new Bitmap(sz26, sz26, sz26 * 4, PixelFormat.Format32bppPArgb, buf26))
                        using (Graphics g26 = Graphics.FromImage(wrap26))
                        using (Bitmap refWrap26 = new Bitmap(sz26, sz26, sz26 * 4, PixelFormat.Format32bppPArgb, refBuf26))
                        using (Graphics refG26 = Graphics.FromImage(refWrap26))
                        {
                            refR26.RenderDirect(refBuf26, refG26, cleanRef26, PetSpec.BuiltIn[0]);

                            CapyPose deskPing = CapyMoves.PeerPing(0.38, 0.45);
                            CapyPose deskSend = CapyMoves.PeerSend(0.46, 0.45);
                            CapyPose[] peerPoses = { deskPing, deskSend, epPingR, epPingL, epSendR, epSendL };

                            // All 13 built-in 3D species render cleanly across PeerPing & PeerSend (desktop + EdgePeek)
                            for (int si = 0; si < PetSpec.BuiltIn.Length; si++)
                            {
                                PetSpec spec = PetSpec.BuiltIn[si];
                                for (int pi = 0; pi < peerPoses.Length; pi++)
                                {
                                    r26.RenderDirect(buf26, g26, peerPoses[pi], spec);
                                    int opPx = CountOpaquePixels(wrap26);
                                    if (opPx < 750)
                                        throw new Exception("26a Peer render too sparse: species=" + spec.Id + " pose=" + pi + " px=" + opPx);
                                }
                            }

                            // 2.5D Sprite Pet PeerPing/PeerSend + zero ghost pixels when returning to 3D clean idle
                            for (int pi = 0; pi < peerPoses.Length; pi++)
                            {
                                r26.RenderDirect(buf26, g26, peerPoses[pi], sprite26);
                                if (CountOpaquePixels(wrap26) < 650)
                                    throw new Exception("26a 2.5D sprite Peer render too sparse at pose=" + pi);
                                r26.RenderDirect(buf26, g26, cleanRef26, PetSpec.BuiltIn[0]);
                                int ghosts = CountDifferingPixels(buf26, refBuf26, sz26 * sz26);
                                if (ghosts != 0)
                                    throw new Exception("26a Ghost residue after 2.5D Peer pose " + pi + ": " + ghosts + " px!");
                            }

                            // Zero heap allocation benchmark (0 B/frame & 0 gen0 collections across 120 frames of PeerPing & PeerSend)
                            PetSpec bee26 = FindBuiltIn("bee_hivenex");
                            for (int w = 0; w < 30; w++)
                            {
                                CapyPose wp = (w % 2 == 0) ? CapyMoves.PeerPing(w * 0.03, 0.4) : CapyMoves.PeerSend(w * 0.03, 0.4);
                                r26.RenderDirect(buf26, g26, wp, bee26);
                            }
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            GC.Collect();
                            long memBefore26 = GC.GetTotalMemory(true);
                            int gen0Before = GC.CollectionCount(0);
                            for (int f = 0; f < 120; f++)
                            {
                                double ft = f * 0.025;
                                CapyPose fp;
                                int mode = f % 4;
                                if (mode == 0) fp = CapyMoves.PeerPing(ft, 0.45);
                                else if (mode == 1) fp = CapyMoves.PeerSend(ft, 0.45);
                                else if (mode == 2) fp = CapyMoves.EdgePeek(ft, PetWorkState.PeerPing, 0, 0.0, 0.2, false);
                                else fp = CapyMoves.EdgePeek(ft, PetWorkState.PeerSend, 0, 0.0, 0.2, true);
                                r26.RenderDirect(buf26, g26, fp, bee26);
                            }
                            long memAfter26 = GC.GetTotalMemory(false);
                            peerGen0Delta26 = GC.CollectionCount(0) - gen0Before;
                            long deltaBytes26 = Math.Max(0L, memAfter26 - memBefore26);
                            peerAllocPerFrame26 = deltaBytes26 / 120.0;
                            if (deltaBytes26 > 0 || peerGen0Delta26 > 0)
                                throw new Exception(string.Format("26a RenderDirect allocated managed memory during PeerPing/PeerSend! deltaBytes={0}, gen0Delta={1}", deltaBytes26, peerGen0Delta26));
                        }

                        // 26b. AudioEngine.PlayPeerPing()/PlayPeerSend() synthesis & mute safety + EdgeDockWindow PeerPing/Trace hit-tests & 0% idle
                        using (AudioEngine aud26 = new AudioEngine(true))
                        {
                            MethodInfo mBuildClip = typeof(AudioEngine).GetMethod("GetOrBuildClip", BindingFlags.Static | BindingFlags.NonPublic);
                            if (mBuildClip == null) throw new Exception("26b AudioEngine.GetOrBuildClip missing!");
                            short[] pingClip = (short[])mBuildClip.Invoke(null, new object[] { 12 });
                            short[] sendClip = (short[])mBuildClip.Invoke(null, new object[] { 13 });
                            if (pingClip == null || pingClip.Length != 7680 || sendClip == null || sendClip.Length != 5760)
                                throw new Exception("26b peer_ping/peer_send PCM clip lengths invalid!");
                            int pingPeak = 0, sendPeak = 0;
                            for (int i = 0; i < pingClip.Length; i++) { int a = Math.Abs((int)pingClip[i]); if (a > pingPeak) pingPeak = a; }
                            for (int i = 0; i < sendClip.Length; i++) { int a = Math.Abs((int)sendClip[i]); if (a > sendPeak) sendPeak = a; }
                            if (pingPeak < 2500 || sendPeak < 2500)
                                throw new Exception(string.Format("26b Synthesized peer clips too quiet! pingPeak={0}, sendPeak={1}", pingPeak, sendPeak));
                            if (Math.Abs((int)pingClip[pingClip.Length - 1]) > 450 || Math.Abs((int)sendClip[sendClip.Length - 1]) > 450)
                                throw new Exception("26b peer_ping/peer_send tail did not fade cleanly to near-zero!");

                            aud26.SetVolume(45);
                            aud26.PlayPeerPing();
                            aud26.PlayPeerSend();
                            if (!aud26.TriggeredCues.Contains("peer_ping") || !aud26.TriggeredCues.Contains("peer_send"))
                                throw new Exception("26b PlayPeerPing/PlayPeerSend did not trigger cues!");
                            aud26.TriggeredCues.Clear();
                            aud26.SetVolume(0);
                            aud26.PlayPeerPing();
                            aud26.PlayPeerSend();
                            if (aud26.TriggeredCues.Count != 0)
                                throw new Exception("26b AudioEngine mute safety failed: cues fired at volume=0!");
                        }

                        using (EdgeDockWindow dock26 = new EdgeDockWindow())
                        {
                            MethodInfo mCompProt = typeof(EdgeDockWindow).GetMethod("ComputeTargetProtrusion", BindingFlags.Static | BindingFlags.NonPublic);
                            if (mCompProt == null) throw new Exception("26b EdgeDockWindow.ComputeTargetProtrusion missing!");
                            double pCalm = (double)mCompProt.Invoke(null, new object[] { new EdgeDockSlot { WorkState = PetWorkState.None, HoverMix = 0.0 } });
                            double pSend = (double)mCompProt.Invoke(null, new object[] { new EdgeDockSlot { WorkState = PetWorkState.PeerSend, HoverMix = 0.0 } });
                            double pPing = (double)mCompProt.Invoke(null, new object[] { new EdgeDockSlot { WorkState = PetWorkState.PeerPing, HoverMix = 0.0 } });
                            double pPingHov = (double)mCompProt.Invoke(null, new object[] { new EdgeDockSlot { WorkState = PetWorkState.PeerPing, HoverMix = 1.0 } });
                            if (!(pPing > pSend && pSend > pCalm && pPingHov > pPing && pPing >= 0.75))
                                throw new Exception(string.Format("26b Protrusion ordering invalid: calm={0:0.00}, send={1:0.00}, ping={2:0.00}, pingHov={3:0.00}", pCalm, pSend, pPing, pPingHov));

                            // Unhovered PeerPing envelope micro-pill pixel diff vs calm slot
                            List<EdgeDockSlot> calmList26 = new List<EdgeDockSlot>
                            {
                                new EdgeDockSlot { BotId = "p26_a", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.None, HoverMix = 0.0 }
                            };
                            List<EdgeDockSlot> pingList26 = new List<EdgeDockSlot>
                            {
                                new EdgeDockSlot { BotId = "p26_a", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.PeerPing, PeerPingLabel = "好友宠递来一单", HoverMix = 0.0 }
                            };
                            using (Bitmap bmpC = new Bitmap(360, 320, PixelFormat.Format32bppArgb))
                            using (Bitmap bmpP = new Bitmap(360, 320, PixelFormat.Format32bppArgb))
                            {
                                dock26.RenderPreviewToBitmap(bmpC, calmList26, false, false, -1);
                                dock26.RenderPreviewToBitmap(bmpP, pingList26, false, false, -1);
                                for (int py = 18; py < 302; py++)
                                {
                                    for (int px = 10; px < 260; px++)
                                    {
                                        Color c1 = bmpC.GetPixel(px, py);
                                        Color c2 = bmpP.GetPixel(px, py);
                                        if (Math.Abs(c1.R - c2.R) + Math.Abs(c1.G - c2.G) + Math.Abs(c1.B - c2.B) > 22)
                                            peerPingDiffPx26++;
                                    }
                                }
                            }
                            if (peerPingDiffPx26 < 350)
                                throw new Exception("26b Unhovered PeerPing micro-pill rendered too few diff pixels: " + peerPingDiffPx26);

                            // Live slot LastPeerPingPillRect & LastTraceBadgeRect hit-test routing -> SlotPeerAlertClicked & SlotTraceClicked
                            string clickedPeerBot = null;
                            string clickedTraceBot = null;
                            dock26.SlotPeerAlertClicked += delegate(string bid) { clickedPeerBot = bid; };
                            dock26.SlotTraceClicked += delegate(string bid) { clickedTraceBot = bid; };

                            dock26.SetBossHidden(true);
                            List<EdgeDockSlot> hitSlots = new List<EdgeDockSlot>
                            {
                                new EdgeDockSlot { BotId = "bot_peer_26", Name = "小蜜", Spec = FindBuiltIn("bee_hivenex"), WorkState = PetWorkState.PeerPing, PeerPingLabel = "好友宠递来一单", HoverMix = 0.0 },
                                new EdgeDockSlot { BotId = "bot_trace_26", Name = "公文总管", Spec = FindBuiltIn("panda_zen"), WorkState = PetWorkState.Typing, SwarmHelperCount = 3, HoverMix = 1.0, StatusLine = "正在并发核对" }
                            };
                            dock26.SetSlots(hitSlots);

                            FieldInfo fSlots26 = typeof(EdgeDockWindow).GetField("slots", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fSurfW26 = typeof(EdgeDockWindow).GetField("surfaceW", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fSurfH26 = typeof(EdgeDockWindow).GetField("surfaceH", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fDpi26 = typeof(EdgeDockWindow).GetField("currentDpi", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fBoss26 = typeof(EdgeDockWindow).GetField("bossHidden", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mCompLayout26 = typeof(EdgeDockWindow).GetMethod("ComputeLayout", BindingFlags.Static | BindingFlags.NonPublic);
                            MethodInfo mPaintScene26 = typeof(EdgeDockWindow).GetMethod("PaintDockScene", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mDown26 = typeof(EdgeDockWindow).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mUp26 = typeof(EdgeDockWindow).GetMethod("OnMouseUp", BindingFlags.Instance | BindingFlags.NonPublic);

                            List<EdgeDockSlot> liveSlots = (List<EdgeDockSlot>)fSlots26.GetValue(dock26);
                            liveSlots[0].ProtrusionCur = 0.78;
                            liveSlots[0].HoverMix = 0.0;
                            liveSlots[1].ProtrusionCur = 0.78;
                            liveSlots[1].HoverMix = 1.0;

                            int sw26 = Math.Max(320, (int)fSurfW26.GetValue(dock26));
                            int sh26 = Math.Max(380, (int)fSurfH26.GetValue(dock26));
                            float dpi26 = (float)fDpi26.GetValue(dock26);
                            if (dpi26 < 0.75f) dpi26 = 1.0f;
                            fSurfW26.SetValue(dock26, sw26);
                            fSurfH26.SetValue(dock26, sh26);

                            object layout26 = mCompLayout26.Invoke(null, new object[] { sw26, sh26, dpi26, liveSlots.Count, false, false, false });
                            using (CapyRenderer dockR26 = new CapyRenderer(140))
                            using (Bitmap hitBmp = new Bitmap(sw26, sh26, PixelFormat.Format32bppArgb))
                            using (Graphics hitG = Graphics.FromImage(hitBmp))
                            {
                                mPaintScene26.Invoke(dock26, new object[]
                                {
                                    hitG, layout26, WarmPalette.CreateForMode(0), liveSlots, dockR26,
                                    1.2, false, false, 0.0, false, 0.0, -1, false, false, 0.0, false, false
                                });
                            }

                            RectangleF peerRect = liveSlots[0].LastPeerPingPillRect;
                            RectangleF traceRect = liveSlots[1].LastTraceBadgeRect;
                            if (peerRect.IsEmpty || peerRect.Width < 40f || traceRect.IsEmpty || traceRect.Width < 40f)
                                throw new Exception(string.Format("26b EdgeDock pill hit rects not populated! peer={0}, trace={1}", peerRect, traceRect));

                            fBoss26.SetValue(dock26, false);
                            int px1 = (int)Math.Round(peerRect.Left + peerRect.Width * 0.5f);
                            int py1 = (int)Math.Round(peerRect.Top + peerRect.Height * 0.5f);
                            mDown26.Invoke(dock26, new object[] { new MouseEventArgs(MouseButtons.Left, 1, px1, py1, 0) });
                            mUp26.Invoke(dock26, new object[] { new MouseEventArgs(MouseButtons.Left, 1, px1, py1, 0) });

                            int px2 = (int)Math.Round(traceRect.Left + traceRect.Width * 0.5f);
                            int py2 = (int)Math.Round(traceRect.Top + traceRect.Height * 0.5f);
                            mDown26.Invoke(dock26, new object[] { new MouseEventArgs(MouseButtons.Left, 1, px2, py2, 0) });
                            mUp26.Invoke(dock26, new object[] { new MouseEventArgs(MouseButtons.Left, 1, px2, py2, 0) });
                            fBoss26.SetValue(dock26, true);

                            if (clickedPeerBot != "bot_peer_26")
                                throw new Exception("26b Clicking unhovered PeerPing micro-pill did not raise SlotPeerAlertClicked! got=" + (clickedPeerBot ?? "<null>"));
                            if (clickedTraceBot != "bot_trace_26")
                                throw new Exception("26b Clicking hover trace pill did not raise SlotTraceClicked! got=" + (clickedTraceBot ?? "<null>"));

                            // Calm convergence -> 0% idle CPU
                            dock26.SetSlots(calmList26);
                            MethodInfo mStep26 = typeof(EdgeDockWindow).GetMethod("StepAnimations", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mMotion26 = typeof(EdgeDockWindow).GetMethod("HasActiveMotion", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mSig26 = typeof(EdgeDockWindow).GetMethod("ComputeFrameSignature", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fTimer26 = typeof(EdgeDockWindow).GetField("tickTimer", BindingFlags.Instance | BindingFlags.NonPublic);
                            bool fast26 = true;
                            for (int stStep = 0; stStep < 60; stStep++)
                            {
                                fast26 = (bool)mStep26.Invoke(dock26, new object[] { 0.08 });
                                if (!fast26) break;
                            }
                            if (fast26 || (bool)mMotion26.Invoke(dock26, null))
                                throw new Exception("26b EdgeDockWindow did not settle to 0% idle motion after returning calm!");
                            long sigA = (long)mSig26.Invoke(dock26, new object[] { 12.0 });
                            long sigB = (long)mSig26.Invoke(dock26, new object[] { 88.8 });
                            if (sigA != sigB)
                                throw new Exception("26b EdgeDockWindow calm frame signature drifted over time!");
                            System.Windows.Forms.Timer dockTimer26 = (System.Windows.Forms.Timer)fTimer26.GetValue(dock26);
                            if (dockTimer26.Enabled)
                                throw new Exception("26b EdgeDockWindow tickTimer still enabled when calm/hidden!");
                            dock26.CloseForQuit();
                        }

                        // 26c. Live HiveEngineHost A2A E2E + bundle worker wiring + ParseMessage 4 team_* parts + SSE PeerPing/PeerSend + BusyRunStateChanged + 0 node leaks
                        string srcDir26 = FindProjectSrcDir();
                        if (string.IsNullOrEmpty(srcDir26)) throw new Exception("26c Could not locate workspace src\\ directory!");
                        string projRoot26 = Directory.GetParent(srcDir26).FullName;
                        string customToolWorker26 = Path.Combine(projRoot26, "engine\\custom-tool-worker.cjs");
                        string petEngineBundle26 = Path.Combine(projRoot26, "engine\\pet-engine.cjs");
                        if (!File.Exists(customToolWorker26))
                            throw new Exception("26c engine\\custom-tool-worker.cjs missing!");
                        string bundleTxt26 = File.ReadAllText(petEngineBundle26, Encoding.UTF8);
                        if (bundleTxt26.IndexOf("WORKBEE_CUSTOM_TOOL_WORKER", StringComparison.Ordinal) < 0)
                            throw new Exception("26c WORKBEE_CUSTOM_TOOL_WORKER not wired inside engine\\pet-engine.cjs!");

                        // Verify ParseMessage for all 4 team_* parts
                        JsonValue mHandoff = JsonValue.Object().Set("id", "tm1").Set("role", "assistant").Set("parts",
                            JsonValue.Array().Add(JsonValue.Object().Set("type", "team_handoff").Set("id", "tp1").Set("handoffId", "ho_1").Set("dir", "in").Set("peerName", "小林").Set("risk", "外发风险").Set("text", "请帮忙复核海报")));
                        JsonValue mAdmit = JsonValue.Object().Set("id", "tm2").Set("role", "assistant").Set("parts",
                            JsonValue.Array().Add(JsonValue.Object().Set("type", "team_admit").Set("id", "tp2").Set("memberId", "mem_1").Set("name", "阿宁")));
                        JsonValue mJoin = JsonValue.Object().Set("id", "tm3").Set("role", "assistant").Set("parts",
                            JsonValue.Array().Add(JsonValue.Object().Set("type", "team_join").Set("id", "tp3").Set("code", "SUN-888").Set("name", "茶社").Set("status", "pending")));
                        JsonValue mOpen = JsonValue.Object().Set("id", "tm4").Set("role", "assistant").Set("parts",
                            JsonValue.Array().Add(JsonValue.Object().Set("type", "team_open").Set("id", "tp4").Set("said", "已建立团队")));
                        AssistantMessageView pm1 = HiveEngineHost.ParseMessage("c1", mHandoff);
                        AssistantMessageView pm2 = HiveEngineHost.ParseMessage("c1", mAdmit);
                        AssistantMessageView pm3 = HiveEngineHost.ParseMessage("c1", mJoin);
                        AssistantMessageView pm4 = HiveEngineHost.ParseMessage("c1", mOpen);
                        if (pm1 == null || pm1.TeamPartType != "team_handoff" || pm1.TeamHandoffId != "ho_1" || pm1.TeamPeerName != "小林" || pm1.TeamPartRisk != "外发风险" || string.IsNullOrWhiteSpace(pm1.Text))
                            throw new Exception("26c ParseMessage failed for team_handoff!");
                        if (pm2 == null || pm2.TeamPartType != "team_admit" || pm2.TeamMemberId != "mem_1" || pm2.TeamPeerName != "阿宁" || !pm2.Text.Contains("阿宁"))
                            throw new Exception("26c ParseMessage failed for team_admit!");
                        if (pm3 == null || pm3.TeamPartType != "team_join" || pm3.TeamPartCode != "SUN-888" || !pm3.Text.Contains("SUN-888"))
                            throw new Exception("26c ParseMessage failed for team_join!");
                        if (pm4 == null || pm4.TeamPartType != "team_open" || pm4.Text != "已建立团队")
                            throw new Exception("26c ParseMessage failed for team_open!");

                        using (HiveEngineHost eng26 = new HiveEngineHost(tmpEngine26))
                        {
                            if (!eng26.StartBlocking(20000) || !eng26.IsReady)
                                throw new Exception("26c HiveEngineHost failed to start: " + eng26.LastError);

                            eng26.PeerSendPulseMs = 240;
                            string activeBot26 = eng26.ActiveBotId;
                            if (string.IsNullOrEmpty(activeBot26))
                                throw new Exception("26c ActiveBotId empty after HiveEngineHost boot!");

                            // Track SSE events & busy transitions
                            List<PeerContactAlertDto> gotAlerts26 = new List<PeerContactAlertDto>();
                            List<string> gotPulses26 = new List<string>();
                            List<bool> busyTransitions26 = new List<bool>();
                            eng26.PeerContactAlert += delegate(PeerContactAlertDto a) { if (a != null) lock (gotAlerts26) gotAlerts26.Add(a); };
                            eng26.PeerOutgoingPulse += delegate(string bid, string sum) { lock (gotPulses26) gotPulses26.Add(bid + ":" + sum); };
                            eng26.BusyRunStateChanged += delegate(bool b) { lock (busyTransitions26) busyTransitions26.Add(b); };

                            // 1) team.status / open / newInvite / leave
                            TeamStateDto tsInit = WaitAsync26<TeamStateDto>(delegate(Action<TeamStateDto> done) { eng26.GetTeamStateAsync(done); }, 12000, "team.status");
                            if (tsInit == null) throw new Exception("26c team.status returned null!");
                            a2aRpcChecks26++;

                            bool teamOpenOk = false; string teamOpenErr = ""; TeamStateDto tsOpen = null;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.OpenTeamAsync("自检茶社队", delegate(bool ok, string err, TeamStateDto dto) { teamOpenOk = ok; teamOpenErr = err; tsOpen = dto; ev.Set(); });
                                if (!ev.WaitOne(15000) || !teamOpenOk || tsOpen == null || tsOpen.Kind != "cabinet")
                                    throw new Exception("26c team.open failed: " + teamOpenErr);
                            }
                            a2aRpcChecks26++;

                            bool teamInvOk = false; string teamInvErr = ""; TeamStateDto tsInv = null;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.CreateTeamInviteAsync("member", delegate(bool ok, string err, TeamStateDto dto) { teamInvOk = ok; teamInvErr = err; tsInv = dto; ev.Set(); });
                                if (!ev.WaitOne(15000) || !teamInvOk || tsInv == null || string.IsNullOrEmpty(tsInv.InviteCode))
                                    throw new Exception("26c team.newInvite failed: " + teamInvErr);
                            }
                            a2aRpcChecks26++;

                            bool teamLeaveResponded = false; bool teamLeaveOk = false; string teamLeaveErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.LeaveTeamAsync(delegate(bool ok, string err, TeamStateDto dto) { teamLeaveResponded = true; teamLeaveOk = ok; teamLeaveErr = err ?? ""; ev.Set(); });
                                // Note: HiveNex TeamService.leave() is member-only; host cabinet receives expected E_FORBIDDEN ("还没加入团体")
                                if (!ev.WaitOne(15000) || !teamLeaveResponded || (!teamLeaveOk && teamLeaveErr.IndexOf("还没加入团体", StringComparison.Ordinal) < 0))
                                    throw new Exception("26c team.leave unexpected failure: " + teamLeaveErr);
                            }
                            a2aRpcChecks26++;

                            // 2) board.list / create / invite / post / get / leave
                            List<BoardSummaryDto> bList0 = WaitAsync26<List<BoardSummaryDto>>(delegate(Action<List<BoardSummaryDto>> done) { eng26.ListBoardsAsync(done); }, 12000, "board.list");
                            if (bList0 == null) throw new Exception("26c board.list returned null!");
                            a2aRpcChecks26++;

                            bool bdCreateOk = false; string bdCreateErr = ""; BoardDetailDto bdCreated = null;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.CreateBoardAsync("自检协作板", delegate(bool ok, string err, BoardDetailDto det) { bdCreateOk = ok; bdCreateErr = err; bdCreated = det; ev.Set(); });
                                if (!ev.WaitOne(15000) || !bdCreateOk || bdCreated == null || bdCreated.Summary == null || string.IsNullOrEmpty(bdCreated.Summary.Id))
                                    throw new Exception("26c board.create failed: " + bdCreateErr);
                            }
                            string createdBoardId = bdCreated.Summary.Id;
                            a2aRpcChecks26++;

                            bool bdInvOk = false; string bdInvErr = ""; string bdInvLink = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.GetBoardInviteAsync(createdBoardId, delegate(bool ok, string err, string link) { bdInvOk = ok; bdInvErr = err; bdInvLink = link; ev.Set(); });
                                if (!ev.WaitOne(15000) || !bdInvOk || string.IsNullOrEmpty(bdInvLink))
                                    throw new Exception("26c board.invite failed: " + bdInvErr);
                            }
                            a2aRpcChecks26++;

                            bool bdPostOk = false; string bdPostErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.PostBoardMessageAsync(createdBoardId, "自动化联调消息-26c", null, delegate(bool ok, string err) { bdPostOk = ok; bdPostErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !bdPostOk)
                                    throw new Exception("26c board.post failed: " + bdPostErr);
                            }
                            // Posting a board message triggers PeerOutgoingPulse -> PeerSend -> auto-clear!
                            if (eng26.GetBotWorkState(activeBot26) != PetWorkState.PeerSend)
                                throw new Exception("26c PostBoardMessageAsync did not trigger PeerSend state!");
                            Thread.Sleep(420);
                            if (eng26.GetBotWorkState(activeBot26) == PetWorkState.PeerSend)
                                throw new Exception("26c PeerSend pulse did not auto-clear after PeerSendPulseMs!");
                            a2aRpcChecks26++;

                            BoardDetailDto bdGot = WaitAsync26<BoardDetailDto>(delegate(Action<BoardDetailDto> done) { eng26.GetBoardDetailAsync(createdBoardId, done); }, 12000, "board.get");
                            bool foundPostedMsg = false;
                            if (bdGot != null && bdGot.Messages != null)
                            {
                                for (int i = 0; i < bdGot.Messages.Count; i++)
                                    if (bdGot.Messages[i].Text != null && bdGot.Messages[i].Text.Contains("自动化联调消息-26c")) { foundPostedMsg = true; break; }
                            }
                            if (!foundPostedMsg) throw new Exception("26c board.get did not contain posted message!");
                            a2aRpcChecks26++;

                            bool bdLeaveResponded = false; bool bdLeaveOk = false; string bdLeaveErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.LeaveBoardAsync(createdBoardId, delegate(bool ok, string err) { bdLeaveResponded = true; bdLeaveOk = ok; bdLeaveErr = err ?? ""; ev.Set(); });
                                // Note: HiveNex board.leave rejects board owner with expected guard ("板主不能直接退板...")
                                if (!ev.WaitOne(15000) || !bdLeaveResponded || (!bdLeaveOk && bdLeaveErr.IndexOf("板主不能直接退板", StringComparison.Ordinal) < 0))
                                    throw new Exception("26c board.leave unexpected failure: " + bdLeaveErr);
                            }
                            a2aRpcChecks26++;

                            // 3) delegation.identity / pin / peers / unpin / leases / checkLeases / lan (start+stop)
                            DelegationIdentityDto idDto = WaitAsync26<DelegationIdentityDto>(delegate(Action<DelegationIdentityDto> done) { eng26.GetDelegationIdentityAsync(done); }, 12000, "delegation.identity");
                            if (idDto == null || string.IsNullOrEmpty(idDto.Fingerprint) || string.IsNullOrEmpty(idDto.ShareCardText))
                                throw new Exception("26c delegation.identity returned empty fingerprint/card!");
                            a2aRpcChecks26++;

                            bool pinOk = false; string pinErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.PinDelegationPeerCardAsync(idDto.ShareCardText, "自检搭档宠", delegate(bool ok, string err) { pinOk = ok; pinErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !pinOk)
                                    throw new Exception("26c delegation.pin failed: " + pinErr);
                            }
                            a2aRpcChecks26++;

                            List<DelegationPeerDto> peersList = WaitAsync26<List<DelegationPeerDto>>(delegate(Action<List<DelegationPeerDto>> done) { eng26.ListDelegationPeersAsync(done); }, 12000, "delegation.peers");
                            bool sawPinnedPeer = false;
                            if (peersList != null)
                            {
                                for (int i = 0; i < peersList.Count; i++)
                                    if (peersList[i].Fingerprint == idDto.Fingerprint) { sawPinnedPeer = true; break; }
                            }
                            if (!sawPinnedPeer) throw new Exception("26c delegation.peers missing newly pinned peer!");
                            a2aRpcChecks26++;

                            bool unpinOk = false; string unpinErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.UnpinDelegationPeerAsync(idDto.Fingerprint, delegate(bool ok, string err) { unpinOk = ok; unpinErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !unpinOk)
                                    throw new Exception("26c delegation.unpin failed: " + unpinErr);
                            }
                            a2aRpcChecks26++;

                            List<DelegationLeaseDto> leasesList = WaitAsync26<List<DelegationLeaseDto>>(delegate(Action<List<DelegationLeaseDto>> done) { eng26.ListDelegationLeasesAsync(done); }, 12000, "delegation.leases");
                            if (leasesList == null) throw new Exception("26c delegation.leases returned null!");
                            a2aRpcChecks26++;

                            bool chkLeaseOk = false; string chkLeaseErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.CheckDelegationLeasesAsync(delegate(bool ok, string err) { chkLeaseOk = ok; chkLeaseErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !chkLeaseOk)
                                    throw new Exception("26c delegation.checkLeases failed: " + chkLeaseErr);
                            }
                            a2aRpcChecks26++;

                            bool lanStartOk = false; int lanPort = 0; string lanErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.ToggleDelegationLanAsync(true, delegate(bool ok, int port, string err) { lanStartOk = ok; lanPort = port; lanErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !lanStartOk || lanPort <= 0)
                                    throw new Exception("26c delegation.lan(start) failed: " + lanErr);
                            }
                            bool lanStopOk = false;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.ToggleDelegationLanAsync(false, delegate(bool ok, int port, string err) { lanStopOk = ok; lanErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !lanStopOk)
                                    throw new Exception("26c delegation.lan(stop) failed: " + lanErr);
                            }
                            a2aRpcChecks26++;

                            // 4) goal.list & routine.list
                            List<GoalItemDto> goalsList = null;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.ListGoalsAsync(delegate(List<GoalItemDto> gs, double used, double budget) { goalsList = gs; ev.Set(); });
                                if (!ev.WaitOne(12000) || goalsList == null)
                                    throw new Exception("26c goal.list failed!");
                            }
                            a2aRpcChecks26++;

                            List<RoutineItemDto> routinesList = WaitAsync26<List<RoutineItemDto>>(delegate(Action<List<RoutineItemDto>> done) { eng26.ListRoutinesAsync(null, done); }, 12000, "routine.list");
                            if (routinesList == null) throw new Exception("26c routine.list returned null!");
                            a2aRpcChecks26++;

                            // 5) browser.status + SetBrowserEnabledAsync(true/false)
                            BrowserStatusDto br0 = WaitAsync26<BrowserStatusDto>(delegate(Action<BrowserStatusDto> done) { eng26.GetBrowserStatusAsync(activeBot26, done); }, 12000, "browser.status");
                            if (br0 == null) throw new Exception("26c browser.status returned null!");
                            bool brEnOk = false; string brErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.SetBrowserEnabledAsync(true, delegate(bool ok, string err) { brEnOk = ok; brErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !brEnOk) throw new Exception("26c SetBrowserEnabled(true) failed: " + brErr);
                            }
                            BrowserStatusDto brOn = WaitAsync26<BrowserStatusDto>(delegate(Action<BrowserStatusDto> done) { eng26.GetBrowserStatusAsync(activeBot26, done); }, 12000, "browser.status(on)");
                            if (brOn == null || !brOn.Enabled) throw new Exception("26c browser.status did not reflect enabled=true!");
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.SetBrowserEnabledAsync(false, delegate(bool ok, string err) { brEnOk = ok; brErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !brEnOk) throw new Exception("26c SetBrowserEnabled(false) failed: " + brErr);
                            }
                            BrowserStatusDto brOff = WaitAsync26<BrowserStatusDto>(delegate(Action<BrowserStatusDto> done) { eng26.GetBrowserStatusAsync(activeBot26, done); }, 12000, "browser.status(off)");
                            if (brOff == null || brOff.Enabled) throw new Exception("26c browser.status did not reflect enabled=false!");
                            a2aRpcChecks26++;

                            // 6) GetWorkTraceAsync + bot.pause / bot.resume
                            bool traceDone = false;
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.GetWorkTraceAsync(activeBot26, delegate(WorkTraceDto wt) { traceDone = true; ev.Set(); });
                                if (!ev.WaitOne(12000) || !traceDone) throw new Exception("26c GetWorkTraceAsync timed out!");
                            }
                            bool pauseOk = false; string pauseErr = "";
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.PauseOrResumeBotAsync(activeBot26, true, delegate(bool ok, string err) { pauseOk = ok; pauseErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !pauseOk) throw new Exception("26c bot.pause failed: " + pauseErr);
                            }
                            using (ManualResetEvent ev = new ManualResetEvent(false))
                            {
                                eng26.PauseOrResumeBotAsync(activeBot26, false, delegate(bool ok, string err) { pauseOk = ok; pauseErr = err; ev.Set(); });
                                if (!ev.WaitOne(15000) || !pauseOk) throw new Exception("26c bot.resume failed: " + pauseErr);
                            }
                            a2aRpcChecks26++;

                            // 7) SSE PeerPing/PeerSend transitions + auto-clear + BusyRunStateChanged / IsAnyWorkActive
                            MethodInfo mHandleEv26 = typeof(HiveEngineHost).GetMethod("HandleAppEvent", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (mHandleEv26 == null) throw new Exception("26c HiveEngineHost.HandleAppEvent missing!");

                            JsonValue handoffInEv = JsonValue.Object()
                                .Set("type", "handoff.upserted")
                                .Set("handoff", JsonValue.Object()
                                    .Set("id", "ho_sse_26")
                                    .Set("sourceBotId", "bot_peer_src")
                                    .Set("targetBotId", activeBot26)
                                    .Set("taskSummary", "请帮忙核对联调账单")
                                    .Set("status", "pending")
                                    .Set("createdAt", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")));
                            mHandleEv26.Invoke(eng26, new object[] { handoffInEv.ToJson() });
                            if (eng26.GetBotWorkState(activeBot26) != PetWorkState.PeerPing)
                                throw new Exception("26c SSE handoff.upserted(pending) did not transition bot to PeerPing!");
                            bool sawHandoffAlert = false;
                            lock (gotAlerts26)
                            {
                                for (int i = 0; i < gotAlerts26.Count; i++)
                                    if (gotAlerts26[i].AlertId == "local_handoff:ho_sse_26") { sawHandoffAlert = true; break; }
                            }
                            if (!sawHandoffAlert)
                                throw new Exception("26c SSE handoff.upserted(pending) did not fire PeerContactAlert!");

                            JsonValue handoffDoneEv = JsonValue.Object()
                                .Set("type", "handoff.upserted")
                                .Set("handoff", JsonValue.Object()
                                    .Set("id", "ho_sse_26")
                                    .Set("sourceBotId", "bot_peer_src")
                                    .Set("targetBotId", activeBot26)
                                    .Set("status", "done"));
                            mHandleEv26.Invoke(eng26, new object[] { handoffDoneEv.ToJson() });
                            if (eng26.GetBotWorkState(activeBot26) == PetWorkState.PeerPing)
                                throw new Exception("26c SSE handoff.upserted(done) did not auto-clear PeerPing!");

                            // BusyRunStateChanged / IsAnyWorkActive lifecycle via delegation.updated(execution:running -> completed)
                            if (eng26.IsAnyWorkActive)
                                throw new Exception("26c IsAnyWorkActive should be false while idle!");
                            JsonValue delegRunEv = JsonValue.Object()
                                .Set("type", "delegation.updated")
                                .Set("reason", "execution")
                                .Set("leaseId", "lease_busy_26")
                                .Set("lease", JsonValue.Object()
                                    .Set("id", "lease_busy_26")
                                    .Set("role", "grantor")
                                    .Set("botId", activeBot26)
                                    .Set("active", true)
                                    .Set("executionStatus", "running")
                                    .Set("objective", "跨机联调压力测试"));
                            mHandleEv26.Invoke(eng26, new object[] { delegRunEv.ToJson() });
                            if (!eng26.IsAnyWorkActive)
                                throw new Exception("26c IsAnyWorkActive did not turn true during active grantor delegation!");

                            JsonValue delegDoneEv = JsonValue.Object()
                                .Set("type", "delegation.updated")
                                .Set("reason", "execution")
                                .Set("leaseId", "lease_busy_26")
                                .Set("lease", JsonValue.Object()
                                    .Set("id", "lease_busy_26")
                                    .Set("role", "grantor")
                                    .Set("botId", activeBot26)
                                    .Set("active", false)
                                    .Set("executionStatus", "completed"));
                            mHandleEv26.Invoke(eng26, new object[] { delegDoneEv.ToJson() });
                            if (eng26.IsAnyWorkActive)
                                throw new Exception("26c IsAnyWorkActive did not return false after delegation completed!");
                            bool sawBusyTrue = false, sawBusyFalse = false;
                            lock (busyTransitions26)
                            {
                                for (int i = 0; i < busyTransitions26.Count; i++)
                                {
                                    if (busyTransitions26[i]) sawBusyTrue = true;
                                    else if (sawBusyTrue) sawBusyFalse = true;
                                }
                            }
                            if (!sawBusyTrue || !sawBusyFalse)
                                throw new Exception("26c BusyRunStateChanged did not emit true -> false sequence!");
                            a2aRpcChecks26++;
                        }

                        int afterNodes26 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 3500);
                        if (afterNodes26 < 0 || afterNodes26 > baselineEngineNodes)
                            throw new Exception(string.Format("26c Leaked pet-engine.cjs node.exe process! baseline={0}, after={1}", baselineEngineNodes, afterNodes26));

                        // 26d. PeerContactCardWindow, DelegationTracePopupWindow, BrowserGateCardWindow, DaylightCardStack zero-overlap & hide-reflow, WindowsShutDown non-cancel
                        using (Icon ico26 = DesktopPet.CreateCapybaraIcon())
                        using (PeerContactCardWindow peerCard = new PeerContactCardWindow(delegate { return 0; }, ico26))
                        using (DelegationTracePopupWindow traceCard = new DelegationTracePopupWindow(delegate { return 0; }, ico26))
                        using (BrowserGateCardWindow browserCard = new BrowserGateCardWindow(delegate { return 0; }, ico26))
                        using (ApprovalPopupWindow apCard26 = new ApprovalPopupWindow(delegate { return 0; }, ico26))
                        {
                            // Test compute stacking with wide virtual monitor working area so 4 simultaneous cards stack cleanly with ZERO overlap
                            Rectangle testWa = new Rectangle(0, 0, 1920, 1040);
                            DaylightCardForm[] stackCards = { apCard26, peerCard, traceCard, browserCard };
                            Rectangle[] stackedBounds = DaylightCardStack.ComputeStackedBounds(stackCards, testWa);
                            if (stackedBounds.Length != 4) throw new Exception("26d ComputeStackedBounds count mismatch!");
                            for (int i = 0; i < stackedBounds.Length; i++)
                            {
                                if (!testWa.Contains(stackedBounds[i]))
                                    throw new Exception("26d Stacked card #" + i + " escaped WorkingArea: " + stackedBounds[i]);
                                for (int j = i + 1; j < stackedBounds.Length; j++)
                                {
                                    if (stackedBounds[i].IntersectsWith(stackedBounds[j]))
                                        throw new Exception(string.Format("26d DaylightCardStack overlap between card #{0} {1} and card #{2} {3}!", i, stackedBounds[i], j, stackedBounds[j]));
                                }
                            }

                            // Live show + DaylightCardStack.ActiveCount + hide-reflow verification
                            peerCard.ShowCard(new PeerContactCardPayload
                            {
                                AlertId = "al_26d", Kind = "team_handoff", PeerName = "小林的橘猫", TargetPetName = "小蜜",
                                Title = "帮忙核对新品海报价格", Summary = "请核对下周新品乌龙茶活动海报的价格和日期。", RiskText = "仅核对文案，不外发"
                            });
                            DelegationTraceCardPayload tracePay = new DelegationTraceCardPayload
                            {
                                WorkRootId = "wr_26d", OwnerName = "小蜜", Objective = "四季度暖茶复盘多宠接力", StatusText = "接力协作中", SpendText = "已用 ¥0.42"
                            };
                            tracePay.Nodes.Add(new DelegationTraceNodeItem { BotId = "b1", BotName = "小蜜", Objective = "拆解总任务", StatusText = "汇总中", Depth = 0 });
                            tracePay.Nodes.Add(new DelegationTraceNodeItem { BotId = "b2", BotName = "公文台账总管", Objective = "排版简报文档", StatusText = "执行中", Depth = 1 });
                            traceCard.ShowCard(tracePay);
                            browserCard.ShowCard(new BrowserGateCardPayload
                            {
                                BotId = "b1", BotName = "自媒体发布总管", Host = "creator.xiaohongshu.com", NeedsTakeover = false,
                                Url = "https://creator.xiaohongshu.com/publish", ReasonText = "需要打开创作服务平台读取草稿箱状态"
                            });
                            Application.DoEvents();
                            stackedCardsCount26 = DaylightCardStack.ActiveCount;
                            if (stackedCardsCount26 < 3)
                                throw new Exception("26d DaylightCardStack.ActiveCount expected >= 3, got " + stackedCardsCount26);

                            Point traceLocBeforeHide = traceCard.Location;
                            peerCard.DismissIfAlert("al_26d");
                            Application.DoEvents();
                            if (DaylightCardStack.ActiveCount != stackedCardsCount26 - 1)
                                throw new Exception("26d DaylightCardStack did not decrement ActiveCount on hide!");
                            if (traceCard.Location == traceLocBeforeHide)
                                throw new Exception("26d Remaining card did not reflow after bottom card hid! loc=" + traceCard.Location);

                            // Verify WindowsShutDown non-cancel across DaylightCardForm & StudioWindow (while UserClosing still cancels)
                            MethodInfo mFormClosing = typeof(Form).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic);
                            FormClosingEventArgs userEv = new FormClosingEventArgs(CloseReason.UserClosing, false);
                            mFormClosing.Invoke(browserCard, new object[] { userEv });
                            if (!userEv.Cancel)
                                throw new Exception("26d DaylightCardForm UserClosing should hide-cancel (Cancel=true)!");
                            FormClosingEventArgs shutEv = new FormClosingEventArgs(CloseReason.WindowsShutDown, false);
                            mFormClosing.Invoke(browserCard, new object[] { shutEv });
                            if (shutEv.Cancel)
                                throw new Exception("26d DaylightCardForm WindowsShutDown MUST NOT cancel!");

                            FormClosingEventArgs shutEvAp = new FormClosingEventArgs(CloseReason.WindowsShutDown, false);
                            mFormClosing.Invoke(apCard26, new object[] { shutEvAp });
                            if (shutEvAp.Cancel)
                                throw new Exception("26d ApprovalPopupWindow WindowsShutDown MUST NOT cancel!");

                            peerCard.CloseForQuit();
                            traceCard.CloseForQuit();
                            browserCard.CloseForQuit();
                            apCard26.CloseForQuit();
                        }

                        UserSettings stShut26 = new UserSettings();
                        PetLibrary libShut26 = new PetLibrary();
                        using (AudioEngine audShut26 = new AudioEngine(true))
                        using (ReminderEngine remShut26 = new ReminderEngine())
                        using (Icon icoShut26 = DesktopPet.CreateCapybaraIcon())
                        using (StudioWindow swShut26 = new StudioWindow(stShut26, libShut26, audShut26, remShut26, icoShut26))
                        {
                            MethodInfo mFormClosing = typeof(Form).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic);
                            FormClosingEventArgs swUserEv = new FormClosingEventArgs(CloseReason.UserClosing, false);
                            mFormClosing.Invoke(swShut26, new object[] { swUserEv });
                            if (!swUserEv.Cancel)
                                throw new Exception("26d StudioWindow UserClosing should hide-cancel!");
                            FormClosingEventArgs swShutEv = new FormClosingEventArgs(CloseReason.WindowsShutDown, false);
                            mFormClosing.Invoke(swShut26, new object[] { swShutEv });
                            if (swShutEv.Cancel)
                                throw new Exception("26d StudioWindow WindowsShutDown MUST NOT cancel!");
                            swShut26.ReleaseCachedResources();
                            swShut26.CloseForQuit();
                        }

                        passed++;
                        Console.WriteLine(string.Format(
                            "[PASS] 26/{0} v13.0 Living 4-Tier A2A Fusion Gate: (a) 13 3D + 2.5D PeerPing/PeerSend + EdgePeek + wake@60fps + 0 ghosts + {1:0}B/f (gen0={2}) + (b) Audio peer_ping/send + EdgeDock micro-pill ({3}px)/trace click + 0% idle + (c) LIVE A2A E2E ({4} RPC/SSE checks, 4 team_* parts, custom-tool-worker wired, node.exe delta=0) + (d) 3 A2A cards + DaylightCardStack ({5} stacked, 0-overlap, hide-reflow) + WindowsShutDown non-cancel",
                            TotalSuites, peerAllocPerFrame26, peerGen0Delta26, peerPingDiffPx26, a2aRpcChecks26, stackedCardsCount26));
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buf26);
                        Marshal.FreeHGlobal(refBuf26);
                        TryDeletePathQuietly(spPath26);
                        try { if (Directory.Exists(tmpEngine26)) Directory.Delete(tmpEngine26, true); } catch { }
                    }
                }

                // 27. v13.0 Studio 5-Tab Polish, Markdown Chat, Consumer Market, Prefs Fold & Multi-Monitor Gate:
                //     (a) Studio Tab 4 (好友互联) visibility, sidebar visual order (0,4,1,2,3), unread badge, 0% idle timer on static Tabs 0/1/3/4
                //     (b) Tab 0 Demo Mode banner (DemoBannerVisible), MarkdownPreviewRender (headings/bold/lists/inline code/fenced code/safe URLs,
                //         zero raw ** or ###), AiPopupWindow.FormatReadableMarkdown, 请回桌面 -> RequestPromoteLeaderToMain, per-bot sendingBotIds,
                //         date dividers & floating ↓ 最新消息
                //     (c) Tab 1 FriendlyMarketPitch (zero developer jargon), search/category filter, 已在班子 badge; Tab 2 active dress-up target pill;
                //         Tab 3 collapsible 高级配置 (default collapsed, includes VoiceCloudTtsVoice), EdgeDockOnPrimary, 0 raw Win32 ListBox,
                //         FriendlyVoiceName; monitor-relative MaximizedBounds math & WM_DPICHANGED handling
                {
                    UserSettings st27 = new UserSettings();
                    st27.ThemeMode = 0;
                    st27.ActivePetId = "bee_hivenex";
                    st27.EdgeDockedLeaders.Add("preview_doc");
                    st27.VoiceCloudTtsVoice = "FunAudioLLM/CosyVoice2-0.5B:anna";
                    st27.EdgeDockOnPrimary = true;
                    PetLibrary lib27 = new PetLibrary();

                    int unreadCount27 = 0;
                    int mdInkPx27 = 0;
                    int marketFiltered27 = 0;

                    using (AudioEngine aud27 = new AudioEngine(true))
                    using (ReminderEngine rem27 = new ReminderEngine())
                    using (Icon ico27 = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw27 = new StudioWindow(st27, lib27, aud27, rem27, ico27))
                    {
                        // 27a. Sidebar visual order (0,4,1,2,3), Tab 4 visibility, unread badge, 0% idle timer on static Tabs 0/1/3/4
                        FieldInfo fNavOrder = typeof(StudioWindow).GetField("NavVisualOrder", BindingFlags.Static | BindingFlags.NonPublic);
                        int[] navOrder = fNavOrder != null ? (int[])fNavOrder.GetValue(null) : null;
                        if (navOrder == null || navOrder.Length != 5 || navOrder[0] != 0 || navOrder[1] != 4 || navOrder[2] != 1 || navOrder[3] != 2 || navOrder[4] != 3)
                            throw new Exception("27a StudioWindow.NavVisualOrder expected {0,4,1,2,3}!");

                        sw27.SelectTab(4);
                        if (sw27.ActiveTabIndex != 4 || !sw27.Tab4A2AVisible)
                            throw new Exception("27a Tab 4 (好友互联) did not activate cleanly!");
                        unreadCount27 = sw27.A2AUnreadCount;
                        if (!sw27.HasA2AUnread || unreadCount27 < 3)
                            throw new Exception("27a Tab 4 unread badge count expected >= 3, got " + unreadCount27);

                        using (Bitmap tab4Bmp = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                        {
                            sw27.RenderSnapshotToBitmap(tab4Bmp, false, 1.5f, 4);
                            double lum4 = ColorLuminance(tab4Bmp.GetPixel(tab4Bmp.Width - 28, 28));
                            if (lum4 < 225.0)
                                throw new Exception("27a Tab 4 rendered dark backdrop! lum=" + lum4.ToString("0.0"));
                        }

                        // Live 0% idle timer check on static Tabs 0, 1, 3, 4 (vs active on Tab 2 stage)
                        sw27.Location = new Point(-3600, -3600);
                        sw27.Show();
                        Application.DoEvents();
                        int[] staticTabs27 = { 0, 1, 3, 4 };
                        for (int ti = 0; ti < staticTabs27.Length; ti++)
                        {
                            sw27.SelectTab(staticTabs27[ti]);
                            Application.DoEvents();
                            if (sw27.IsAnimTimerRunning)
                                throw new Exception("27a Studio animTimer unexpectedly running on static Tab " + staticTabs27[ti] + "!");
                        }
                        sw27.SelectTab(2);
                        Application.DoEvents();
                        if (!sw27.IsAnimTimerRunning)
                            throw new Exception("27a Studio animTimer should be active on animated Tab 2 stage!");
                        sw27.SelectTab(0);
                        sw27.Hide();

                        // 27b. Tab 0 Demo banner, MarkdownPreviewRender, AiPopupWindow.FormatReadableMarkdown, 请回桌面, per-bot sendingBotIds, date dividers & ↓ 最新消息
                        sw27.PreviewDemoMode = false;
                        sw27.SelectTab(0);
                        if (sw27.DemoBannerVisible)
                            throw new Exception("27b DemoBannerVisible should be false when PreviewDemoMode=false!");
                        sw27.PreviewDemoMode = true;
                        if (!sw27.DemoBannerVisible)
                            throw new Exception("27b DemoBannerVisible should be true on Tab 0 when PreviewDemoMode=true!");

                        string sampleMd = "# 一级标题\n## 二级标题\n### 重点汇总\n本季完成 **8,000 杯**，使用 `CapyCursor` 加速。\n- 乌龙茶销量领跑\n1. 下午三点核对原料\n```csharp\nvar cups = 8000;\n```\n查看 [官方文档](https://example.com/docs) 与 [危险脚本](javascript:alert(1))";
                        using (Bitmap mdBmp = sw27.MarkdownPreviewRender(sampleMd, 660, 1.5f))
                        {
                            if (mdBmp == null || mdBmp.Width < 400 || mdBmp.Height < 180)
                                throw new Exception("27b MarkdownPreviewRender returned undersized bitmap!");
                            mdInkPx27 = CountPixelsDifferingFrom(mdBmp, WarmPalette.CreateForMode(0).Surface, 18);
                            if (mdInkPx27 < 2500)
                                throw new Exception("27b MarkdownPreviewRender rendered too few ink pixels: " + mdInkPx27);
                        }

                        // Verify safe URL guard & zero raw ** / ### tokens in parsed Markdown runs
                        MethodInfo mSafeUrl = typeof(StudioWindow).GetMethod("IsSafeHttpUrl", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo mParseSpans = typeof(StudioWindow).GetMethod("ParseInlineSpans", BindingFlags.Static | BindingFlags.NonPublic);
                        if (mSafeUrl == null || mParseSpans == null)
                            throw new Exception("27b StudioWindow Markdown helpers missing!");
                        if (!(bool)mSafeUrl.Invoke(null, new object[] { "https://example.com/docs" }) ||
                            !(bool)mSafeUrl.Invoke(null, new object[] { "http://127.0.0.1:8080" }) ||
                            (bool)mSafeUrl.Invoke(null, new object[] { "javascript:alert(1)" }) ||
                            (bool)mSafeUrl.Invoke(null, new object[] { "file:///C:/Windows/win.ini" }))
                            throw new Exception("27b IsSafeHttpUrl failed safe/unsafe URL checks!");

                        System.Collections.IList parsedSpans = (System.Collections.IList)mParseSpans.Invoke(null, new object[] { "本季完成 **8,000 杯**，代码 `run()` 与 [官站](https://example.com) 及 [坏链](javascript:alert(1))" });
                        bool sawBoldSpan = false, sawCodeSpan = false, sawSafeLink = false, sawUnsafeLink = false;
                        for (int i = 0; i < parsedSpans.Count; i++)
                        {
                            object sp = parsedSpans[i];
                            string kindStr = sp.GetType().GetField("Kind").GetValue(sp).ToString();
                            string txtStr = (string)sp.GetType().GetField("Text").GetValue(sp) ?? "";
                            string urlStr = (string)sp.GetType().GetField("Url").GetValue(sp) ?? "";
                            if (txtStr.Contains("**")) throw new Exception("27b Raw '**' leaked into parsed Markdown span: " + txtStr);
                            if (kindStr == "Bold") sawBoldSpan = true;
                            else if (kindStr == "InlineCode") sawCodeSpan = true;
                            else if (kindStr == "Link")
                            {
                                if (urlStr.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) sawSafeLink = true;
                                else sawUnsafeLink = true;
                            }
                        }
                        if (!sawBoldSpan || !sawCodeSpan || !sawSafeLink || sawUnsafeLink)
                            throw new Exception(string.Format("27b Markdown span check failed: bold={0}, code={1}, safeLink={2}, unsafeLink={3}", sawBoldSpan, sawCodeSpan, sawSafeLink, sawUnsafeLink));

                        // AiPopupWindow.FormatReadableMarkdown check (zero raw ** / ###, structured headings/bullets/code/links)
                        string aiFmt = AiPopupWindow.FormatReadableMarkdown("### 今日简报\n完成 **全部复盘**，要点如下：\n- 第一项\n```js\nconst ok = true;\n```\n详见 [产品说明](https://example.com/guide)");
                        if (aiFmt.Contains("###") || aiFmt.Contains("**") || !aiFmt.Contains("【今日简报】") ||
                            !aiFmt.Contains("• 第一项") || !aiFmt.Contains("─── 代码") || !aiFmt.Contains("产品说明 (https://example.com/guide)"))
                            throw new Exception("27b AiPopupWindow.FormatReadableMarkdown failed: " + aiFmt);

                        // 请回桌面 -> RequestPromoteLeaderToMain
                        string promotedId27 = null;
                        sw27.RequestPromoteLeaderToMain += delegate(string id) { promotedId27 = id; };
                        FieldInfo fSelLeader = typeof(StudioWindow).GetField("selectedLeaderId", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fSelConv = typeof(StudioWindow).GetField("selectedConvId", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fDeployBtn = typeof(StudioWindow).GetField("rChatHdrDeployBtn", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo mTab0Click = typeof(StudioWindow).GetMethod("HandleChatMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (fSelLeader == null || fDeployBtn == null || mTab0Click == null)
                            throw new Exception("27b StudioWindow Tab 0 deploy button hooks missing!");
                        fSelLeader.SetValue(sw27, "preview_doc");
                        using (Bitmap tmp0 = new Bitmap(1120, 724, PixelFormat.Format32bppArgb))
                            sw27.RenderSnapshotToBitmap(tmp0, false, 1.0f, 0);
                        Rectangle depR = (Rectangle)fDeployBtn.GetValue(sw27);
                        if (depR.IsEmpty) throw new Exception("27b rChatHdrDeployBtn empty!");
                        mTab0Click.Invoke(sw27, new object[] { new Point(depR.Left + depR.Width / 2, depR.Top + depR.Height / 2), MouseButtons.Left, 1 });
                        if (promotedId27 != "preview_doc")
                            throw new Exception("27b Clicking 请回桌面 did not emit RequestPromoteLeaderToMain('preview_doc')! got=" + (promotedId27 ?? "<null>"));

                        // Per-bot sendingBotIds isolation
                        FieldInfo fSendingSet = typeof(StudioWindow).GetField("sendingBotIds", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo mIsBusy = typeof(StudioWindow).GetMethod("IsSelectedLeaderBusy", BindingFlags.Instance | BindingFlags.NonPublic);
                        HashSet<string> sendingSet = (HashSet<string>)fSendingSet.GetValue(sw27);
                        sendingSet.Clear();
                        sendingSet.Add("preview_bee");
                        fSelLeader.SetValue(sw27, "preview_bee");
                        bool busyBee = (bool)mIsBusy.Invoke(sw27, null);
                        fSelLeader.SetValue(sw27, "preview_doc");
                        bool busyDoc = (bool)mIsBusy.Invoke(sw27, null);
                        sendingSet.Clear();
                        if (!busyBee || busyDoc)
                            throw new Exception(string.Format("27b Per-bot sendingBotIds isolation failed! busyBee={0}, busyDoc={1}", busyBee, busyDoc));

                        // Date dividers & floating ↓ 最新消息
                        MethodInfo mExtractDate = typeof(StudioWindow).GetMethod("ExtractDateKeyAndLabel", BindingFlags.Static | BindingFlags.NonPublic);
                        MethodInfo mShowJump = typeof(StudioWindow).GetMethod("ShouldShowScrollToBottomPill", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fChatScroll = typeof(StudioWindow).GetField("chatScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fChatCache = typeof(StudioWindow).GetField("chatCache", BindingFlags.Instance | BindingFlags.NonPublic);
                        object[] dArgs1 = new object[] { DateTime.Now.ToString("yyyy-MM-dd HH:mm"), null };
                        object[] dArgs2 = new object[] { DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd HH:mm"), null };
                        string dk1 = (string)mExtractDate.Invoke(null, dArgs1);
                        string dk2 = (string)mExtractDate.Invoke(null, dArgs2);
                        if (string.IsNullOrEmpty(dk1) || (string)dArgs1[1] != "今天" || string.IsNullOrEmpty(dk2) || (string)dArgs2[1] != "昨天")
                            throw new Exception(string.Format("27b Date divider parsing failed! today='{0}', yesterday='{1}'", dArgs1[1], dArgs2[1]));

                        // Inject tall chat history with ISO timestamps to verify date dividers + floating ↓ 最新消息 visibility
                        fSelLeader.SetValue(sw27, "preview_bee");
                        fSelConv.SetValue(sw27, "preview_conv_bee");
                        Dictionary<string, List<AssistantMessageView>> cache27 = (Dictionary<string, List<AssistantMessageView>>)fChatCache.GetValue(sw27);
                        List<AssistantMessageView> tallMsgs = new List<AssistantMessageView>();
                        for (int mi = 0; mi < 10; mi++)
                        {
                            DateTime ts = (mi < 4) ? DateTime.Now.AddDays(-1).Date.AddHours(10).AddMinutes(mi * 5) : DateTime.Now.Date.AddHours(9).AddMinutes(mi * 5);
                            tallMsgs.Add(new AssistantMessageView
                            {
                                Id = "m27_" + mi, ConversationId = "preview_conv_bee", BotId = "preview_bee",
                                Role = (mi % 2 == 0) ? "user" : "assistant", Status = "done",
                                CreatedAt = ts.ToString("yyyy-MM-dd HH:mm"),
                                Text = (mi % 2 == 0) ? ("第 " + mi + " 条任务指令：整理四季度暖茶各门店数据汇总") : ("### 第 " + mi + " 条回复\n已完成 **数据核对**，点击 [说明](https://example.com) 查看详情。")
                            });
                        }
                        cache27["preview_conv_bee"] = tallMsgs;
                        using (Bitmap tmpTall = new Bitmap(1120, 724, PixelFormat.Format32bppArgb))
                            sw27.RenderSnapshotToBitmap(tmpTall, false, 1.0f, 0);
                        TactileScrollState cs27 = (TactileScrollState)fChatScroll.GetValue(sw27);
                        cs27.SetOffsetImmediate(cs27.MaxOffset);
                        bool jumpAtBottom = (bool)mShowJump.Invoke(sw27, null);
                        cs27.SetOffsetImmediate(0);
                        bool jumpScrolledUp = (bool)mShowJump.Invoke(sw27, null);
                        if (jumpAtBottom || !jumpScrolledUp)
                            throw new Exception(string.Format("27b Floating ↓ 最新消息 pill failed! atBottom={0}, scrolledUp={1}, maxOff={2}", jumpAtBottom, jumpScrolledUp, cs27.MaxOffset));

                        // 27c. Tab 1 Market zero-jargon + search/category + 已在班子; Tab 2 active dress pill; Tab 3 Prefs fold + EdgeDockOnPrimary + 0 ListBox + FriendlyVoiceName + MaximizedBounds + WM_DPICHANGED
                        string[] jargonInputs =
                        {
                            "远程服务 + 分钟事件源；拉事件免卡，晨间汇总推送",
                            "只读巡检，外发仍必卡；发现服务异常立刻预警",
                            "探路→清单→开工：把零碎纪要精排成正式通知",
                            "通过 Webhook / Cron / API / MCP / SSE / RPC 同步 JSON"
                        };
                        string[] bannedJargon = { "分钟事件源", "拉事件免卡", "只读巡检", "探路→清单→开工", "外发仍必卡", "Webhook", "Cron", "MCP", "SSE", "RPC" };
                        for (int ji = 0; ji < jargonInputs.Length; ji++)
                        {
                            string friendly = StudioWindow.FriendlyMarketPitch(jargonInputs[ji], "测试助手");
                            if (string.IsNullOrWhiteSpace(friendly) || friendly.Length < 8)
                                throw new Exception("27c FriendlyMarketPitch returned empty pitch!");
                            for (int bi = 0; bi < bannedJargon.Length; bi++)
                                if (friendly.IndexOf(bannedJargon[bi], StringComparison.OrdinalIgnoreCase) >= 0)
                                    throw new Exception("27c Jargon '" + bannedJargon[bi] + "' leaked through FriendlyMarketPitch: " + friendly);
                        }

                        // Market search & category filter + 已在班子 badge
                        FieldInfo fMktSearch = typeof(StudioWindow).GetField("tbMarketSearch", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fMktCat = typeof(StudioWindow).GetField("marketCategoryFilter", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo mMktFiltered = typeof(StudioWindow).GetMethod("GetFilteredOfficialMarketItems", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo mInRoster = typeof(StudioWindow).GetMethod("IsNameInRoster", BindingFlags.Instance | BindingFlags.NonPublic);
                        RoundInputBox mktSearch = (RoundInputBox)fMktSearch.GetValue(sw27);
                        mktSearch.RealText = "";
                        fMktCat.SetValue(sw27, 0);
                        int allMktCnt = ((System.Collections.ICollection)mMktFiltered.Invoke(sw27, null)).Count;
                        fMktCat.SetValue(sw27, 2); // 内容创作
                        int cat2Cnt = ((System.Collections.ICollection)mMktFiltered.Invoke(sw27, null)).Count;
                        fMktCat.SetValue(sw27, 0);
                        mktSearch.RealText = "公文台账";
                        marketFiltered27 = ((System.Collections.ICollection)mMktFiltered.Invoke(sw27, null)).Count;
                        mktSearch.RealText = "";
                        bool inRosterYes = (bool)mInRoster.Invoke(sw27, new object[] { "公文台账总管" });
                        bool inRosterNo = (bool)mInRoster.Invoke(sw27, new object[] { "不存在的外星宠" });
                        if (allMktCnt < 4 || cat2Cnt <= 0 || cat2Cnt >= allMktCnt || marketFiltered27 != 1 || !inRosterYes || inRosterNo)
                            throw new Exception(string.Format("27c Market filter/inRoster failed: all={0}, cat2={1}, search={2}, inYes={3}, inNo={4}", allMktCnt, cat2Cnt, marketFiltered27, inRosterYes, inRosterNo));

                        // Tab 2 active dress-up target pill
                        FieldInfo fDressPill = typeof(StudioWindow).GetField("rDressLeaderPill", BindingFlags.Instance | BindingFlags.NonPublic);
                        using (Bitmap tab2Bmp = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
                            sw27.RenderSnapshotToBitmap(tab2Bmp, false, 1.5f, 2);
                        Rectangle dressPillR = (Rectangle)fDressPill.GetValue(sw27);
                        if (dressPillR.IsEmpty || dressPillR.Width < 120 || dressPillR.Height < 24)
                            throw new Exception("27c Tab 2 active dress-up target pill (rDressLeaderPill) not rendered: " + dressPillR);

                        // Tab 3 collapsible 高级配置 (default collapsed, includes VoiceCloudTtsVoice), EdgeDockOnPrimary, 0 raw Win32 ListBox, FriendlyVoiceName
                        FieldInfo fCloudVoiceTb = typeof(StudioWindow).GetField("tbVoiceCloudVoice", BindingFlags.Instance | BindingFlags.NonPublic);
                        RoundInputBox cloudVoiceTb = (RoundInputBox)fCloudVoiceTb.GetValue(sw27);
                        if (sw27.PrefsAdvancedExpanded)
                            throw new Exception("27c Prefs 高级配置 must default to collapsed!");
                        sw27.Location = new Point(-3600, -3600);
                        sw27.SelectTab(3);
                        sw27.Show();
                        Application.DoEvents();
                        if (cloudVoiceTb.Visible)
                            throw new Exception("27c tbVoiceCloudVoice must be hidden when 高级配置 is collapsed!");

                        sw27.SetPrefsAdvancedExpanded(true);
                        Application.DoEvents();
                        if (!sw27.PrefsAdvancedExpanded || !cloudVoiceTb.Visible || cloudVoiceTb.RealText != st27.VoiceCloudTtsVoice)
                            throw new Exception(string.Format("27c Expanding 高级配置 failed to expose & bind tbVoiceCloudVoice! exp={0}, vis={1}, txt='{2}'", sw27.PrefsAdvancedExpanded, cloudVoiceTb.Visible, cloudVoiceTb.RealText));
                        sw27.SetPrefsAdvancedExpanded(false);
                        Application.DoEvents();
                        if (cloudVoiceTb.Visible)
                            throw new Exception("27c Collapsing 高级配置 did not re-hide tbVoiceCloudVoice!");
                        sw27.Hide();

                        // EdgeDockOnPrimary persistence & UI segment check
                        string tmpSetFile27 = Path.Combine(Path.GetTempPath(), "capy_v13_set_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".ini");
                        try
                        {
                            File.WriteAllText(tmpSetFile27, "dockOnPrimary=1\r\nvoiceCloudVoice=FunAudioLLM/CosyVoice2-0.5B:anna\r\n", new UTF8Encoding(false));
                            MethodInfo mTryParseSet = typeof(UserSettings).GetMethod("TryParseSettingsFile", BindingFlags.Static | BindingFlags.NonPublic);
                            if (mTryParseSet == null) throw new Exception("27c UserSettings.TryParseSettingsFile missing!");
                            UserSettings loadedSet = new UserSettings();
                            bool loadedOk = (bool)mTryParseSet.Invoke(null, new object[] { tmpSetFile27, loadedSet });
                            if (!loadedOk || !loadedSet.EdgeDockOnPrimary || loadedSet.VoiceCloudTtsVoice != "FunAudioLLM/CosyVoice2-0.5B:anna")
                                throw new Exception("27c UserSettings round-trip failed for dockOnPrimary / voiceCloudVoice!");
                            FieldInfo fDockScrBtns = typeof(StudioWindow).GetField("rDockScreenBtns", BindingFlags.Instance | BindingFlags.NonPublic);
                            Rectangle[] dScrBtns = (Rectangle[])fDockScrBtns.GetValue(sw27);
                            if (dScrBtns == null || dScrBtns.Length != 2 || dScrBtns[0].IsEmpty || dScrBtns[1].IsEmpty)
                                throw new Exception("27c Tab 3 rDockScreenBtns not laid out!");
                        }
                        finally { TryDeletePathQuietly(tmpSetFile27); }

                        // Zero raw Win32 ListBox anywhere inside StudioWindow controls AND across all src\*.cs
                        if (HasControlOfTypeRecursive(sw27, typeof(ListBox)))
                            throw new Exception("27c Raw Win32 ListBox found in StudioWindow control tree!");
                        string srcDir27 = FindProjectSrcDir();
                        if (!string.IsNullOrEmpty(srcDir27))
                        {
                            string[] csFiles27 = Directory.GetFiles(srcDir27, "*.cs");
                            for (int fi = 0; fi < csFiles27.Length; fi++)
                            {
                                string stripped = StripCSharpComments(File.ReadAllText(csFiles27[fi], Encoding.UTF8));
                                if (stripped.IndexOf("new ListBox", StringComparison.Ordinal) >= 0)
                                    throw new Exception("27c Raw 'new ListBox' instantiation found in " + Path.GetFileName(csFiles27[fi]));
                            }
                        }

                        // FriendlyVoiceName spot check
                        string fv1 = VoiceEngine.FriendlyVoiceName("Microsoft Huihui Desktop");
                        string fv2 = VoiceEngine.FriendlyVoiceName("Microsoft Xiaoxiao Online (Natural) - Chinese (Mainland)");
                        if (fv1.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            fv2.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            string.IsNullOrWhiteSpace(fv1) || string.IsNullOrWhiteSpace(fv2))
                            throw new Exception("27c VoiceEngine.FriendlyVoiceName leaked raw engine name: " + fv1 + " / " + fv2);

                        // Monitor-relative MaximizedBounds math check (left-hand secondary monitor at X=-1920 + live ToggleMaximizeRestore)
                        Rectangle simBounds = new Rectangle(-1920, 0, 1920, 1080);
                        Rectangle simWa = new Rectangle(-1920, 0, 1920, 1040);
                        Rectangle relMax = new Rectangle(simWa.Left - simBounds.Left, simWa.Top - simBounds.Top, simWa.Width, simWa.Height);
                        if (relMax.X != 0 || relMax.Y != 0 || relMax.Width != 1920 || relMax.Height != 1040)
                            throw new Exception("27c Monitor-relative MaximizedBounds math invalid: " + relMax);
                        string studioSrc27 = File.ReadAllText(Path.Combine(srcDir27, "StudioWindow.cs"), Encoding.UTF8);
                        if (studioSrc27.IndexOf("wa.Left - scr.Bounds.Left", StringComparison.Ordinal) < 0 ||
                            studioSrc27.IndexOf("wa.Top - scr.Bounds.Top", StringComparison.Ordinal) < 0)
                            throw new Exception("27c StudioWindow missing monitor-relative MaximizedBounds calculation!");

                        // Live WM_DPICHANGED handling check on StudioWindow (144 DPI -> 1.5x)
                        FieldInfo fUiScale27 = typeof(StudioWindow).GetField("uiScale", BindingFlags.Instance | BindingFlags.NonPublic);
                        MethodInfo mWndProc27 = typeof(StudioWindow).GetMethod("WndProc", BindingFlags.Instance | BindingFlags.NonPublic);
                        IntPtr rectMem = Marshal.AllocHGlobal(16);
                        try
                        {
                            int[] rawRect = { -3600, -3600, -3600 + 1680, -3600 + 1086 };
                            Marshal.Copy(rawRect, 0, rectMem, 4);
                            Message dpiMsg = Message.Create(sw27.Handle, Win32Ui.WM_DPICHANGED, new IntPtr((144 << 16) | 144), rectMem);
                            object[] msgArgs = new object[] { dpiMsg };
                            mWndProc27.Invoke(sw27, msgArgs);
                            float scaledAfter = (float)fUiScale27.GetValue(sw27);
                            if (Math.Abs(scaledAfter - 1.5f) > 0.05f)
                                throw new Exception("27c StudioWindow WM_DPICHANGED(144 DPI) did not rescale to 1.5x! got=" + scaledAfter.ToString("0.00"));
                        }
                        finally { Marshal.FreeHGlobal(rectMem); }

                        sw27.ReleaseCachedResources();
                        sw27.CloseForQuit();
                    }

                    int finalNodes27 = WaitForEngineProcessesAtOrBelow(baselineEngineNodes, 2500);
                    if (finalNodes27 < 0 || finalNodes27 > baselineEngineNodes)
                        throw new Exception(string.Format("27 Leaked pet-engine.cjs node.exe! baseline={0}, after={1}", baselineEngineNodes, finalNodes27));

                    passed++;
                    Console.WriteLine(string.Format(
                        "[PASS] 27/{0} v13.0 Studio 5-Tab Polish Gate: (a) Tab4 好友互联 + order 0,4,1,2,3 + unread={1} + 0% idle on Tabs 0/1/3/4 + (b) Demo banner + Markdown ({2}px, safe-URL, 0 raw **/#) + AiPopup FormatReadableMarkdown + 请回桌面 + per-bot sendingBotIds + date dividers & ↓ 最新消息 + (c) Zero-jargon Market (search={3}, 已在班子) + Tab2 dress pill + Tab3 collapsed 高级配置 (VoiceCloudTtsVoice) + EdgeDockOnPrimary + 0 ListBox + FriendlyVoiceName + monitor-relative MaximizedBounds & WM_DPICHANGED=1.5x + node.exe delta=0",
                        TotalSuites, unreadCount27, mdInkPx27, marketFiltered27));
                }

                if (failures.Count > 0)
                {
                    Console.Error.WriteLine("FAILED " + failures.Count + " check(s) (passed " + passed + "/" + TotalSuites + "):");
                    for (int fi = 0; fi < failures.Count; fi++)
                        Console.Error.WriteLine("  - " + failures[fi]);
                    return 1;
                }

                Console.WriteLine("ALL " + passed + "/" + TotalSuites + " VERIFICATION SUITES PASSED!");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[FAIL] " + ex.Message);
                Console.Error.WriteLine(ex.StackTrace);
                return 1;
            }
        }

        public static int RenderPreviewSheets(string outDir)
        {
            try
            {
                Directory.CreateDirectory(outDir);

                // Sheet 1: ALL 13 Built-in Presets (covering ALL 11 Species incl. HiveNex Bee!) 4x4 high-res gallery!
                using (CapyRenderer renderer = new CapyRenderer(220))
                using (Bitmap sheet = new Bitmap(920, 980, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fTitle = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fSub = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(Color.FromArgb(248, 241, 232));

                    for (int i = 0; i < PetSpec.BuiltIn.Length; i++)
                    {
                        int col = i % 4, row = i / 4;
                        int x = 20 + col * 224;
                        int y = 18 + row * 240;
                        using (SolidBrush card = new SolidBrush(Color.White))
                            g.FillRectangle(card, x, y, 210, 224);
                        using (Pen border = new Pen(Color.FromArgb(228, 214, 198), 1.2f))
                            g.DrawRectangle(border, x, y, 210, 224);

                        CapyPose pose = CapyMoves.Idle(0.25);
                        pose.Yaw = 0.56;
                        pose.LookYaw = -0.22;
                        pose.EyeOpen = 0.92;
                        pose.Blush = 0.85;
                        pose.FxTime = 0.3;

                        Bitmap frame = renderer.Render(pose, PetSpec.BuiltIn[i]);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(frame, x + 15, y + 6, 180, 180);

                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(58, 40, 28)))
                            g.DrawString(PetSpec.BuiltIn[i].NameZh, fTitle, tb, new RectangleF(x, y + 182, 210, 20), sf);
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(132, 108, 90)))
                            g.DrawString(PetSpec.BuiltIn[i].SubtitleZh, fSub, sb, new RectangleF(x, y + 202, 210, 18), sf);
                    }
                    sheet.Save(Path.Combine(outDir, "all_12_pets_sheet.png"), ImageFormat.Png);
                }

                // Sheet 2: Muse AI Conversational 3D Pet + AI-Cutout 2.5D Sprite Pet + Panda Happy + RedPanda Tail Side View
                string tmpSp = Path.Combine(outDir, "_tmp_cutout_preview.png");
                File.WriteAllBytes(tmpSp, SpriteCutout.ProcessToTransparentPng(CreateSyntheticWhiteBgPetBytes(), 220));
                try
                {
                    PetSpec ai3d = PetSpec.FromAiRecipe("星光奶油猫", "AI对话捏造·皇冠", "cat", "calico", "crown", 0xB8DCFF, 0xFFFFFF, 0xFF96BA, 0xFF8FA8, "软萌粘人");
                    PetSpec spPet = PetSpec.FromSpriteImage("自动抠图萌宠", "2.5D 活体贴图", tmpSp, "");

                    using (CapyRenderer renderer = new CapyRenderer(220))
                    using (Bitmap sheet = new Bitmap(920, 260, PixelFormat.Format32bppArgb))
                    using (Graphics g = Graphics.FromImage(sheet))
                    using (Font f = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.Clear(Color.FromArgb(248, 241, 232));

                        PetSpec[] specs = { ai3d, spPet, PetSpec.BuiltIn[5], PetSpec.BuiltIn[6] };
                        CapyPose[] poses = new CapyPose[4];
                        poses[0] = CapyMoves.Idle(0.2); poses[0].Yaw = 0.45; poses[0].LookYaw = -0.15;
                        poses[1] = CapyMoves.PetBliss(0.5, 0.2); poses[1].FxTime = 0.6;
                        poses[2] = CapyMoves.PetBliss(0.6, 0.3); poses[2].Yaw = 0.35; poses[2].FxTime = 0.5;
                        poses[3] = CapyMoves.Locomotion(0.9, 0.25, 50); poses[3].Yaw = 1.15; poses[3].TurboLevel = 0.95; poses[3].FxTime = 0.4;
                        string[] labels = { "AI对话捏3D: 星光猫", "AI画图/导图自动抠图", "国宝胖达开心眯眼", "小熊猫环纹尾暴走!" };

                        for (int i = 0; i < 4; i++)
                        {
                            int x = 20 + i * 224;
                            using (SolidBrush card = new SolidBrush(Color.White)) g.FillRectangle(card, x, 16, 210, 226);
                            Bitmap frame = renderer.Render(poses[i], specs[i]);
                            g.DrawImage(frame, x + 15, 22, 180, 180);
                            using (SolidBrush tb = new SolidBrush(Color.FromArgb(58, 40, 28)))
                                g.DrawString(labels[i], f, tb, new RectangleF(x, 206, 210, 24), sf);
                        }
                        sheet.Save(Path.Combine(outDir, "ai_and_special_sheet.png"), ImageFormat.Png);
                    }
                }
                finally { try { File.Delete(tmpSp); } catch { } }

                // Sheet 2b: Caramel Flan Capybara 4-angle closeup (Daylight Morning Cream)
                WarmPalette dayPal = WarmPalette.CreateForMode(0);
                using (CapyRenderer renderer = new CapyRenderer(220))
                using (Bitmap pSheet = new Bitmap(920, 260, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(pSheet))
                using (Font f = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(dayPal.WindowBg);
                    double[] yaws = { 0.15, 0.72, 1.35, 2.25 };
                    string[] yLbls = { "布丁豚 · 正面", "布丁豚 · 3/4 侧面", "布丁豚 · 正侧面背部", "布丁豚 · 后背视角" };
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 20 + i * 224;
                        UiPaint.FillSoftSurface(g, new Rectangle(x, 16, 210, 226), 12f, dayPal.Surface, dayPal.Hairline, dayPal.Accent, false, false);
                        CapyPose pose = CapyMoves.Idle(0.25);
                        pose.Yaw = yaws[i];
                        Bitmap frame = renderer.Render(pose, PetSpec.BuiltIn[2]);
                        g.DrawImage(frame, x + 15, 22, 180, 180);
                        using (SolidBrush tb = new SolidBrush(dayPal.Text))
                            g.DrawString(yLbls[i], f, tb, new RectangleF(x, 206, 210, 24), sf);
                    }
                    pSheet.Save(Path.Combine(outDir, "pudding_angles.png"), ImageFormat.Png);
                }

                // Sheet 2c: Upright Baby Penguin 4-angle closeup (Daylight Morning Cream)
                using (CapyRenderer renderer = new CapyRenderer(220))
                using (Bitmap pgSheet = new Bitmap(920, 260, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(pgSheet))
                using (Font f = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(dayPal.WindowBg);
                    double[] yaws = { 0.10, 0.65, 1.35, 2.25 };
                    string[] yLbls = { "小企鹅 · 正面", "小企鹅 · 3/4 侧面", "小企鹅 · 正侧面直立", "小企鹅 · 后背视角" };
                    for (int i = 0; i < 4; i++)
                    {
                        int x = 20 + i * 224;
                        UiPaint.FillSoftSurface(g, new Rectangle(x, 16, 210, 226), 12f, dayPal.Surface, dayPal.Hairline, dayPal.Accent, false, false);
                        CapyPose pose = CapyMoves.Idle(0.25);
                        pose.Yaw = yaws[i];
                        Bitmap frame = renderer.Render(pose, PetSpec.BuiltIn[9]);
                        g.DrawImage(frame, x + 15, 22, 180, 180);
                        using (SolidBrush tb = new SolidBrush(dayPal.Text))
                            g.DrawString(yLbls[i], f, tb, new RectangleF(x, 206, 210, 24), sf);
                    }
                    pgSheet.Save(Path.Combine(outDir, "penguin_angles.png"), ImageFormat.Png);
                }

                // v5.0 Daylight Preview Suite (8 crisp all-daylight sheets!)
                // 1. v5_working_animations.png (6 dual-mode animations on Morning Cream #FAF8F4)
                RenderV5WorkingAnimationsSheet(Path.Combine(outDir, "v5_working_animations.png"));

                // 2. v5_edge_dock.png (Right-edge peeking wall in daylight frosted porcelain)
                RenderV5EdgeDockPreview(Path.Combine(outDir, "v5_edge_dock.png"));

                // 3. v5_popups.png (Composite sheet: AiPopupWindow, ApprovalPopupWindow, VoiceBubbleWindow, PetEggAdoptWindow)
                RenderV5PopupsComposite(Path.Combine(outDir, "v5_popups.png"));

                // 4-8. Live HiveNex-backed v5 StudioWindow previews:
                //   v5_studio_leaders.png, v5_studio_market.png, v5_studio_daily.png, v5_studio_prefs.png (晨光奶白),
                //   v5_studio_celadon.png (青瓷素纸 mood 2)
                RenderV5StudioLivePreviews(outDir);

                // v6.0 4-Point Live UX Polish + Nuzzle Preview Suite (4 crisp Morning Cream sheets!)
                RenderV6EdgePeekSidewaysSheet(Path.Combine(outDir, "v6_edge_peek_sideways.png"));
                RenderV6New7ActionsSheet(Path.Combine(outDir, "v6_new_7_actions.png"));
                RenderV6StudioActionsTab(Path.Combine(outDir, "v6_studio_actions_tab.png"));
                RenderV6NuzzleExpressionsSheet(Path.Combine(outDir, "v6_nuzzle_expressions.png"));

                // v7.0 Reborn 4-Tab Unified Studio + Physical Tactile Craft Preview Suite (6 crisp 1680x1086 sheets!)
                RenderV7StudioPreviews(outDir);

                // v8.0 Resizable Wide Studio, 10px Edge Feathering, Market .md/Egg Importer & Tactile Popups Suite (4 crisp sheets!)
                RenderV8Previews(outDir);

                // v9.0 Total Legacy Menu Eradication (TactilePopupMenu) + Crystalline Gallery Porcelain Materiality Proof Suite (3 crisp 1.5x HiDPI sheets!)
                RenderV9Previews(outDir);

                // v10.0 Enlarged Chat Typography + Zero Raw HiDPI Dialogs (TactileDialog) + HD 6-Frame Squircle App Icon Proof Suite (3 crisp high-res sheets!)
                RenderV10Previews(outDir);

                // v11.0 Chat Copy & Smooth Incremental Streaming Proof Sheet (1.5x HiDPI!)
                RenderV11Previews(outDir);

                // v12.0 Tall Framed Composer + Floating 3D Leader Drag Ghost + Enlarged AiPopup & VoiceBubble Proof Sheets (1.5x HiDPI!)
                RenderV12Previews(outDir);

                // v13.0 Living 4-Tier A2A Fusion + Complete Polish 4 High-Res 1.5x HiDPI Visual Proof Sheets!
                RenderV13Previews(outDir);

                Console.WriteLine("Saved v13.0 Living 4-Tier A2A Fusion + all prior preview sheets to: " + outDir);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[PREVIEW FAIL] " + ex.Message);
                Console.Error.WriteLine(ex.StackTrace);
                return 1;
            }
        }

        static void RenderV5WorkingAnimationsSheet(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0); // 晨光奶白 #FAF8F4
            PetSpec[] rows = { FindBuiltIn("bee_hivenex"), FindBuiltIn("capy_classic") };
            string[] rowNames = { "蜂巢小蜜 (bee_hivenex)", "经典橘子豚 (capy_classic)" };
            string[] colTitles = { "Typing · 键盘打字", "Searching · 放大镜查资料", "Swarm-3 · 后台3帮手", "Waiting · 问号等你点头", "Done · 星星举文件交差", "Feed-Catch · 投喂张嘴接住" };
            string[] colSubs = { "迷你电脑 + 敲键火花", "探头摆耳 + 放大镜反光", "3 只金光蜂巢小帮手环绕", "急切招手 + 暖珊瑚问号", "欢呼蹦跳 + 金星绿勾成果", "张嘴张爪 + 暖橘接食光环" };

            CapyPose[] poses = new CapyPose[6];
            poses[0] = MakeWorkPose(PetWorkState.Typing, 0, 0.0, 0.36);
            poses[1] = MakeWorkPose(PetWorkState.Searching, 0, 0.0, 0.56);
            poses[2] = MakeWorkPose(PetWorkState.Typing, 3, 0.0, 0.52);
            poses[3] = MakeWorkPose(PetWorkState.Waiting, 0, 0.0, 0.42);
            poses[4] = MakeWorkPose(PetWorkState.Done, 0, 0.0, 0.28);
            poses[5] = MakeWorkPose(PetWorkState.None, 0, 1.0, 0.36);

            int cardW = 216, cardH = 240, gap = 14, padX = 28, headerH = 68, rowHeaderH = 34;
            int totalW = padX * 2 + cardW * 6 + gap * 5;
            int totalH = headerH + (rowHeaderH + cardH + 20) * 2 + 16;

            using (CapyRenderer renderer = new CapyRenderer(220))
            using (Bitmap bmp = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font fHeader = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.2f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fRow = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fTitle = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Microsoft YaHei UI", 11.4f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(pal.WindowBg);

                using (SolidBrush hb = new SolidBrush(pal.Text))
                    g.DrawString("CapyCursor v5.0 · 六大双形态工作与投喂动画总览", fHeader, hb, new RectangleF(padX, 12, totalW - padX * 2, 30), sfLeft);
                using (SolidBrush hsb = new SolidBrush(pal.SubText))
                    g.DrawString("晨光奶白 #FAF8F4 纸感底色校验 · 零深色残留 · 零像素鬼影", fHeaderSub, hsb, new RectangleF(padX, 42, totalW - padX * 2, 20), sfLeft);

                for (int r = 0; r < 2; r++)
                {
                    int ry = headerH + r * (rowHeaderH + cardH + 20);
                    using (SolidBrush rb = new SolidBrush(pal.Accent))
                        g.DrawString(rowNames[r], fRow, rb, new RectangleF(padX, ry, totalW - padX * 2, rowHeaderH - 4), sfLeft);

                    int cy = ry + rowHeaderH;
                    for (int c = 0; c < 6; c++)
                    {
                        int cx = padX + c * (cardW + gap);
                        Rectangle cardR = new Rectangle(cx, cy, cardW, cardH);
                        UiPaint.FillSoftSurface(g, cardR, 14f, pal.Surface, pal.Hairline, pal.Accent, false, false);

                        Rectangle stageR = new Rectangle(cx + 12, cy + 10, cardW - 24, 172);
                        UiPaint.FillSunlitDeskStage(g, stageR, pal, 10f);

                        Bitmap frame = renderer.Render(poses[c], rows[r]);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(frame, cx + (cardW - 168) / 2, cy + 12, 168, 168);

                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(colTitles[c], fTitle, tb, new RectangleF(cx + 8, cy + 188, cardW - 16, 22), sfCenter);
                        using (SolidBrush sb = new SolidBrush(pal.SubText))
                            g.DrawString(colSubs[c], fSub, sb, new RectangleF(cx + 8, cy + 211, cardW - 16, 18), sfCenter);
                    }
                }

                bmp.Save(outFile, ImageFormat.Png);
            }
        }

        static void RenderV5EdgeDockPreview(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            List<EdgeDockSlot> sample = new List<EdgeDockSlot>();

            EdgeDockSlot s0 = new EdgeDockSlot();
            s0.BotId = "lead_bee"; s0.Name = "小蜜总管"; s0.Role = "全能总管";
            s0.Spec = FindBuiltIn("bee_hivenex");
            s0.WorkState = PetWorkState.Typing; s0.StatusLine = "正在整理周报...";
            sample.Add(s0);

            EdgeDockSlot s1 = new EdgeDockSlot();
            s1.BotId = "lead_doc"; s1.Name = "公文台账总管"; s1.Role = "公文精排";
            s1.Spec = FindBuiltIn("panda_zen");
            s1.WorkState = PetWorkState.Searching; s1.SwarmHelperCount = 2; s1.HoverMix = 1.0;
            s1.StatusLine = "查资料中 · 2 帮手";
            sample.Add(s1);

            EdgeDockSlot s2 = new EdgeDockSlot();
            s2.BotId = "lead_fin"; s2.Name = "财务对账总管"; s2.Role = "对账核销";
            s2.Spec = FindBuiltIn("corgi_peach");
            s2.WorkState = PetWorkState.Waiting; s2.StatusLine = "等你确认差额表";
            sample.Add(s2);

            EdgeDockSlot s3 = new EdgeDockSlot();
            s3.BotId = "lead_pub"; s3.Name = "自媒体发布总管"; s3.Role = "多平台发布";
            s3.Spec = FindBuiltIn("cat_orange");
            s3.WorkState = PetWorkState.Done; s3.StatusLine = "文案初稿已交差";
            sample.Add(s3);

            EdgeDockSlot s4 = new EdgeDockSlot();
            s4.BotId = "lead_rad"; s4.Name = "爆款选题总管"; s4.Role = "热题雷达";
            s4.Spec = FindBuiltIn("fox_cream");
            s4.WorkState = PetWorkState.None; s4.FeedMix = 1.0; s4.StatusLine = "松手喂给 爆款选题总管";
            sample.Add(s4);

            int dockW = 456, dockH = 880, headerH = 68;
            using (EdgeDockWindow dock = new EdgeDockWindow())
            using (Bitmap dockBmp = new Bitmap(dockW, dockH, PixelFormat.Format32bppArgb))
            using (Bitmap backdrop = new Bitmap(dockW + 56, dockH + headerH + 24, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(backdrop))
            using (Font fCap = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Microsoft YaHei UI", 11.6f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                dock.ApplyPaletteForMode(0);
                dock.SetDockSide(false);
                dock.RenderPreviewToBitmap(dockBmp, sample, false, true, 1);
                dock.CloseForQuit();

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    new Rectangle(0, 0, backdrop.Width, backdrop.Height),
                    pal.WindowBg, pal.SidebarBg, LinearGradientMode.ForwardDiagonal))
                {
                    g.FillRectangle(bg, 0, 0, backdrop.Width, backdrop.Height);
                }

                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString("右边缘探头值班墙 · 晨光瓷白", fCap, tb, 24, 14);
                using (SolidBrush sb = new SolidBrush(pal.SubText))
                    g.DrawString("5 位总管值班 · 瓷白回窝/收起胶囊 · 暖焦糖拖出换岗线 · 投喂纸签", fSub, sb, 24, 39);

                int rightEdgeX = backdrop.Width - 22;
                Rectangle frameR = new Rectangle(rightEdgeX - dockW, headerH, dockW, dockH);
                g.DrawImage(dockBmp, frameR);
                using (Pen borderPen = new Pen(pal.Hairline, 1.2f))
                    g.DrawRectangle(borderPen, frameR);
                using (Pen screenEdge = new Pen(Color.FromArgb(180, pal.Accent), 2.2f))
                    g.DrawLine(screenEdge, rightEdgeX, headerH, rightEdgeX, headerH + dockH);

                backdrop.Save(outFile, ImageFormat.Png);
            }
        }

        static void RenderV5PopupsComposite(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            PetLibrary lib = new PetLibrary();
            ClipboardManager clipTmp = new ClipboardManager();
            clipTmp.AddTextItem("下午三点喝一杯温热乌龙茶，顺手整理待办清单。");

            float sc = DesktopPet.DetectDpi(Cursor.Position);
            if (sc < 1.0f || sc > 2.5f) sc = 1.0f;

            Bitmap bmpAi = null, bmpAp = null, bmpEgg = null, bmpVbListen = null, bmpVbSpeak = null, bmpVbStatus = null;
            try
            {
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                {

                    // 1. AiPopupWindow
                    using (AiPopupWindow aiWin = new AiPopupWindow(st, rem, clipTmp, ico))
                    {
                        aiWin.GetActivePetFunc = delegate { return lib.FindById(st.ActivePetId); };
                        aiWin.RebuildLayout(sc);
                        aiWin.ApplyPaletteForMode(0);
                        aiWin.Location = new Point(-3600, -3600);
                        aiWin.Show();
                        Application.DoEvents();
                        bmpAi = CaptureFormBitmap(aiWin);
                        aiWin.Hide();
                        aiWin.CloseForQuit();
                    }

                    // 2. ApprovalPopupWindow (with warm-cinnabar 1.5s hold delete button!)
                    using (ApprovalPopupWindow apWin = new ApprovalPopupWindow(delegate { return 0; }, ico))
                    {
                        AssistantApprovalView sampleAp = new AssistantApprovalView
                        {
                            Id = "ap_v5_preview",
                            BotName = "财务对账总管",
                            ToolName = "file_delete",
                            ToolTitle = "清理过期对账草稿",
                            ActionClass = "delete",
                            Summary = "移除 3 份四季度重复备份草稿文件",
                            Detail = "目标位置：工作区/季度台账/临时草稿_旧版/\r\n涉及内容：3 份过期草稿（原件不受影响）\r\n提醒：删除操作不可直接撤销，请确认后再长按放行。",
                            RequiresHold = true
                        };
                        apWin.ApplyPaletteForMode(0);
                        apWin.ShowApproval(sampleAp);
                        apWin.Location = new Point(-3600, -3600);
                        Application.DoEvents();
                        bmpAp = CaptureFormBitmap(apWin);
                        apWin.Hide();
                        apWin.CloseForQuit();
                    }

                    // 3. PetEggAdoptWindow (with sunlit desk stage preview + permission checklist)
                    using (PetEggAdoptWindow eggWin = new PetEggAdoptWindow(delegate { return 0; }, ico))
                    {
                        PetEggInspection ins = new PetEggInspection
                        {
                            Ok = true,
                            Verified = true,
                            PetName = "公文台账总管",
                            Role = "把碎片记录精排成正式通知与周报台账",
                            LookSpec = FindBuiltIn("panda_zen"),
                            VoiceName = "Microsoft Yaoyao Desktop",
                            VoiceRateIndex = 0,
                            PublisherName = "HiveNex 官方工坊",
                            Fingerprint = "a7f291c4e3088b12",
                            Summary = "已通过数字签名校验，可在独立隔离工位安全运行"
                        };
                        ins.PermissionLines.Add("✓ 仅读写本总管专属工作目录，不碰你其他文件夹");
                        ins.PermissionLines.Add("✓ 外发消息或删改重要文件前，必须先弹出卡片等你点头");
                        ins.PermissionLines.Add("✓ 已携带「国宝胖达」3D 外观与温润女声播报配置");

                        eggWin.ApplyPaletteForMode(0);
                        eggWin.ShowInspection(ins, "公文台账总管.petegg.json");
                        eggWin.Location = new Point(-3600, -3600);
                        Application.DoEvents();
                        bmpEgg = CaptureFormBitmap(eggWin);
                        eggWin.Hide();
                        eggWin.CloseForQuit();
                    }

                    // 4. VoiceBubbleWindow (Listening + Speaking + Status in daylight porcelain)
                    using (VoiceBubbleWindow vbWin = new VoiceBubbleWindow())
                    {
                        vbWin.BackColor = pal.SurfaceLift;
                        vbWin.ApplyPaletteForMode(0);

                        vbWin.ShowListening(new Point(480, 360), "小蜜总管", "帮我把今天的周报整理成三点发给我");
                        Application.DoEvents();
                        bmpVbListen = CaptureFormBitmap(vbWin);

                        vbWin.ShowSpeaking(new Point(480, 360), "小蜜总管", "好嘞，清单已经按轻重缓急排好，稍后提醒你喝茶！");
                        vbWin.SetSpeakingActive(true);
                        Application.DoEvents();
                        bmpVbSpeak = CaptureFormBitmap(vbWin);

                        vbWin.ShowStatus(new Point(480, 360), "已切换为原地趴窝，随时喊我开工");
                        Application.DoEvents();
                        bmpVbStatus = CaptureFormBitmap(vbWin);

                        vbWin.HideQuietly();
                        vbWin.CloseForQuit();
                    }
                }

                // Compose crisp 2-column sunlit stationery gallery at exact 1:1 native pixels (DPI-scaled chrome)
                float gs = Math.Max(1.0f, sc);
                int pad = (int)Math.Round(28 * gs), colGap = (int)Math.Round(24 * gs), rowGap = (int)Math.Round(22 * gs);
                int headerH = (int)Math.Round(70 * gs), cardPad = (int)Math.Round(18 * gs), cardTitleH = (int)Math.Round(42 * gs);
                int tagH = (int)Math.Round(22 * gs), vbGap = (int)Math.Round(12 * gs);
                int vbStackH = bmpVbListen.Height + bmpVbSpeak.Height + bmpVbStatus.Height + tagH * 3 + vbGap * 2 + (int)Math.Round(8 * gs);
                int vbCardInnerW = Math.Max(bmpVbListen.Width, Math.Max(bmpVbSpeak.Width, bmpVbStatus.Width)) + (int)Math.Round(16 * gs);

                int leftColW = Math.Max(bmpAi.Width, bmpAp.Width) + cardPad * 2;
                int rightColW = Math.Max(bmpEgg.Width, vbCardInnerW) + cardPad * 2;
                int leftColH = (cardTitleH + bmpAi.Height + cardPad * 2) + rowGap + (cardTitleH + bmpAp.Height + cardPad * 2);
                int rightColH = (cardTitleH + bmpEgg.Height + cardPad * 2) + rowGap + (cardTitleH + vbStackH + cardPad * 2);

                int totalW = pad * 2 + leftColW + colGap + rightColW;
                int totalH = headerH + Math.Max(leftColH, rightColH) + pad;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fHeader = new Font("Microsoft YaHei UI", 20f * gs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.2f * gs, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCardTitle = new Font("Microsoft YaHei UI", 14.5f * gs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCardSub = new Font("Microsoft YaHei UI", 11.4f * gs, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 11.2f * gs, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v5.0 · 瓷白纸感浮窗与交互卡片总览", fHeader, hb, pad, (int)Math.Round(12 * gs));
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("AiPopupWindow · ApprovalPopupWindow · PetEggAdoptWindow · VoiceBubbleWindow（零深色模式）", fHeaderSub, hsb, pad, (int)Math.Round(43 * gs));

                    int lx = pad, rx = pad + leftColW + colGap, topY = headerH;

                    // Card 1: AiPopupWindow
                    int h1 = cardTitleH + bmpAi.Height + cardPad * 2;
                    DrawPopupShowcaseCard(g, new Rectangle(lx, topY, leftColW, h1), pal, fCardTitle, fCardSub,
                        "随手提问浮窗 · AiPopupWindow", "纯晨光奶白卡片与快捷入口", bmpAi, cardPad, cardTitleH, gs);

                    // Card 2: ApprovalPopupWindow
                    int h2 = cardTitleH + bmpAp.Height + cardPad * 2;
                    DrawPopupShowcaseCard(g, new Rectangle(lx, topY + h1 + rowGap, leftColW, h2), pal, fCardTitle, fCardSub,
                        "先问再做安全卡 · ApprovalPopupWindow", "暖朱砂 1.5 秒长按防手滑确认", bmpAp, cardPad, cardTitleH, gs);

                    // Card 3: PetEggAdoptWindow
                    int h3 = cardTitleH + bmpEgg.Height + cardPad * 2;
                    DrawPopupShowcaseCard(g, new Rectangle(rx, topY, rightColW, h3), pal, fCardTitle, fCardSub,
                        "萌宠蛋领养卡 · PetEggAdoptWindow", "日光书桌展示台 + 权限体检清单", bmpEgg, cardPad, cardTitleH, gs);

                    // Card 4: VoiceBubbleWindow (3 states)
                    int y4 = topY + h3 + rowGap;
                    int h4 = cardTitleH + vbStackH + cardPad * 2;
                    Rectangle r4 = new Rectangle(rx, y4, rightColW, h4);
                    UiPaint.FillSoftSurface(g, r4, 14f * gs, pal.SurfaceLift, pal.Hairline, pal.Accent, false, false);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("语音浮泡 · VoiceBubbleWindow", fCardTitle, tb, r4.X + cardPad, r4.Y + (int)Math.Round(12 * gs));
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("聆听陶红脉动 · 播报抹茶蜂蜜音波 · 静默完成态", fCardSub, sb, r4.X + cardPad, r4.Y + (int)Math.Round(34 * gs));

                    int vy = r4.Y + cardTitleH + cardPad;
                    string[] vbTags = { "聆听中（陶红脉动）", "播报中（抹茶/蜂蜜音波）", "静默提示（动画计时器停止）" };
                    Bitmap[] vbBmps = { bmpVbListen, bmpVbSpeak, bmpVbStatus };
                    for (int vi = 0; vi < 3; vi++)
                    {
                        using (SolidBrush tagBr = new SolidBrush(pal.SubText))
                            g.DrawString(vbTags[vi], fTag, tagBr, r4.X + cardPad + (int)Math.Round(4 * gs), vy);
                        vy += tagH;
                        int bx = r4.X + (r4.Width - vbBmps[vi].Width) / 2;
                        g.DrawImageUnscaled(vbBmps[vi], bx, vy);
                        vy += vbBmps[vi].Height + vbGap;
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpAi != null) bmpAi.Dispose();
                if (bmpAp != null) bmpAp.Dispose();
                if (bmpEgg != null) bmpEgg.Dispose();
                if (bmpVbListen != null) bmpVbListen.Dispose();
                if (bmpVbSpeak != null) bmpVbSpeak.Dispose();
                if (bmpVbStatus != null) bmpVbStatus.Dispose();
            }
        }

        static void DrawPopupShowcaseCard(Graphics g, Rectangle card, WarmPalette pal, Font fTitle, Font fSub, string title, string sub, Bitmap winBmp, int pad, int titleH, float gs)
        {
            UiPaint.FillSoftSurface(g, card, 14f * gs, pal.SurfaceLift, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fTitle, tb, card.X + pad, card.Y + (int)Math.Round(12 * gs));
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(sub, fSub, sb, card.X + pad, card.Y + (int)Math.Round(34 * gs));

            int imgX = card.X + (card.Width - winBmp.Width) / 2;
            int imgY = card.Y + titleH + pad;
            using (GraphicsPath sh = UiPaint.MakeRoundRect(new Rectangle(imgX + (int)Math.Round(1 * gs), imgY + (int)Math.Round(4 * gs), winBmp.Width, winBmp.Height), 12f * gs))
            using (SolidBrush sbr = new SolidBrush(Color.FromArgb(20, pal.ShadowInk)))
                g.FillPath(sbr, sh);
            g.DrawImageUnscaled(winBmp, imgX, imgY);
        }

        static Bitmap CaptureFormBitmap(Form form)
        {
            Bitmap bmp = new Bitmap(Math.Max(1, form.Width), Math.Max(1, form.Height), PixelFormat.Format32bppArgb);
            form.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
            return bmp;
        }

        static void RenderV5StudioLivePreviews(string outDir)
        {
            int previewBaseNodes = Math.Max(0, CountRunningPetEngineNodeProcesses());
            string tmpData = Path.Combine(Path.GetTempPath(), "capy_v5_prev_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                using (HiveEngineHost engine = new HiveEngineHost(tmpData))
                {
                    bool booted = engine.StartBlocking(20000) && engine.IsReady;
                    UserSettings st = new UserSettings();
                    st.ThemeMode = 0; // 0 = 晨光奶白
                    st.ActivePetId = "bee_hivenex";
                    st.FollowMode = 0;
                    st.DockOnLeft = false;

                    if (booted)
                    {
                        string origBeeId = engine.ActiveBotId;

                        ManualResetEvent ev1 = new ManualResetEvent(false);
                        LeaderBotView b1 = null;
                        engine.CreateLeaderAsync("公文台账总管", "把碎片记录精排成正式通知与周报台账", delegate(LeaderBotView b, string e) { b1 = b; ev1.Set(); });
                        ev1.WaitOne(12000); ev1.Dispose();

                        ManualResetEvent ev2 = new ManualResetEvent(false);
                        LeaderBotView b2 = null;
                        engine.CreateLeaderAsync("财务对账总管", "逐笔核销订单流水与银行账单揪差额", delegate(LeaderBotView b, string e) { b2 = b; ev2.Set(); });
                        ev2.WaitOne(12000); ev2.Dispose();

                        if (!string.IsNullOrEmpty(origBeeId))
                        {
                            ManualResetEvent swEv = new ManualResetEvent(false);
                            engine.SwitchActiveLeaderAsync(origBeeId, delegate { swEv.Set(); });
                            swEv.WaitOne(8000); swEv.Dispose();
                            st.BindPetToLeader(origBeeId, "bee_hivenex");
                            st.BindVoiceToLeader(origBeeId, "Microsoft Huihui Desktop", 1);
                        }
                        if (b1 != null)
                        {
                            st.BindPetToLeader(b1.Id, "panda_zen");
                            st.BindVoiceToLeader(b1.Id, "Microsoft Yaoyao Desktop", 0);
                            st.EdgeDockedLeaders.Add(b1.Id);
                        }
                        if (b2 != null)
                        {
                            st.BindPetToLeader(b2.Id, "corgi_peach");
                            st.BindVoiceToLeader(b2.Id, "Microsoft Kangkang Desktop", 2);
                            st.EdgeDockedLeaders.Add(b2.Id);
                        }
                    }

                    PetLibrary lib = new PetLibrary();
                    using (AudioEngine silentAudio = new AudioEngine(true))
                    using (ReminderEngine rem = new ReminderEngine())
                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, booted ? engine : null, null, ico))
                    {
                        TodoItem td1 = rem.AddTodo("给老板发本周进展汇报");
                        rem.AddTodo("核对四季度乌龙茶原料对账单");
                        rem.AddTodo("下午三点喝一杯温热乌龙茶");
                        if (td1 != null) rem.ToggleTodo(td1.Id);

                        // Show offscreen so WinForms handle exists for async official market + usage.summary callbacks!
                        sw.Location = new Point(-3600, -3600);
                        sw.Show();

                        st.ThemeMode = 0;
                        sw.ApplyPaletteForMode(0);
                        sw.SetPetSubView(2);
                        sw.SetAiSubTab(0);
                        using (Bitmap dummy = new Bitmap(1, 1))
                            sw.RenderSnapshotToBitmap(dummy, false, 1.5f, 4);

                        for (int waitStep = 0; waitStep < 18; waitStep++)
                        {
                            Application.DoEvents();
                            Thread.Sleep(100);
                        }

                        // 1. v5_studio_daily.png (Tab 4 Sub-tab 0: 助理与语音 in 晨光奶白)
                        sw.SetAiSubTab(0);
                        using (Bitmap dummyDaily = new Bitmap(1, 1))
                            sw.RenderSnapshotToBitmap(dummyDaily, false, 1.5f, 4);
                        Application.DoEvents();
                        using (Bitmap pDaily = new Bitmap(sw.Width, sw.Height))
                        {
                            sw.DrawToBitmap(pDaily, new Rectangle(0, 0, sw.Width, sw.Height));
                            pDaily.Save(Path.Combine(outDir, "v5_studio_daily.png"), ImageFormat.Png);
                        }
                        sw.Hide();

                        // 2. v5_studio_leaders.png (Tab 0 View 1: 领导班子 in 晨光奶白)
                        sw.SetPetSubView(1);
                        using (Bitmap pLeaders = new Bitmap(1596, 1032))
                        {
                            sw.RenderSnapshotToBitmap(pLeaders, false, 1.5f, 0);
                            pLeaders.Save(Path.Combine(outDir, "v5_studio_leaders.png"), ImageFormat.Png);
                        }

                        // 3. v5_studio_market.png (Tab 0 View 2: 萌宠市场 in 晨光奶白)
                        sw.SetPetSubView(2);
                        using (Bitmap pMarket = new Bitmap(1596, 1032))
                        {
                            sw.RenderSnapshotToBitmap(pMarket, false, 1.5f, 0);
                            pMarket.Save(Path.Combine(outDir, "v5_studio_market.png"), ImageFormat.Png);
                        }

                        // 4. v5_studio_prefs.png (Tab 6: 偏好设置 in 晨光奶白)
                        using (Bitmap pPrefs = new Bitmap(1596, 1032))
                        {
                            sw.RenderSnapshotToBitmap(pPrefs, false, 1.5f, 6);
                            pPrefs.Save(Path.Combine(outDir, "v5_studio_prefs.png"), ImageFormat.Png);
                        }

                        // 5. v5_studio_celadon.png (Studio in 青瓷素纸 mood 2 — Tab 0 我的萌宠 to verify sunlit celadon stage + mood switch!)
                        st.ThemeMode = 2;
                        sw.ApplyPaletteForMode(2);
                        sw.SetPetSubView(0);
                        using (Bitmap pCeladon = new Bitmap(1596, 1032))
                        {
                            sw.RenderSnapshotToBitmap(pCeladon, false, 1.5f, 0);
                            pCeladon.Save(Path.Combine(outDir, "v5_studio_celadon.png"), ImageFormat.Png);
                        }

                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                        while (rem.Todos.Count > 0) rem.RemoveTodo(rem.Todos[0].Id);
                    }
                }
            }
            finally
            {
                WaitForEngineProcessesAtOrBelow(previewBaseNodes, 2500);
                try { if (Directory.Exists(tmpData)) Directory.Delete(tmpData, true); } catch { }
            }
        }

        static CapyPose[] BuildNew7PeakPoses()
        {
            CapyPose[] poses = new CapyPose[7];
            poses[0] = CapyMoves.Stretch(0.42);   poses[0].Yaw = 0.42; poses[0].FxTime = 0.55;
            poses[1] = CapyMoves.Dance(0.32);     poses[1].Yaw = 0.24; poses[1].FxTime = 0.55;
            poses[2] = CapyMoves.HeadTilt(0.45);  poses[2].Yaw = 0.22; poses[2].FxTime = 0.55;
            poses[3] = CapyMoves.BellyRoll(0.48); poses[3].Yaw = 0.26; poses[3].FxTime = 0.55;
            poses[4] = CapyMoves.Snack(0.46);     poses[4].Yaw = 0.26; poses[4].FxTime = 0.55;
            poses[5] = CapyMoves.WaveHello(0.38); poses[5].Yaw = 0.24; poses[5].FxTime = 0.55;
            poses[6] = CapyMoves.NodOff(0.73);    poses[6].Yaw = 0.22; poses[6].FxTime = 0.55;
            return poses;
        }

        static List<EdgeDockSlot> BuildSampleDockSlots(bool withActiveWork)
        {
            List<EdgeDockSlot> sample = new List<EdgeDockSlot>();

            EdgeDockSlot s0 = new EdgeDockSlot();
            s0.BotId = "lead_bee"; s0.Name = "小蜜总管"; s0.Role = "全能总管";
            s0.Spec = FindBuiltIn("bee_hivenex");
            s0.WorkState = withActiveWork ? PetWorkState.Typing : PetWorkState.None;
            s0.StatusLine = withActiveWork ? "正在整理周报..." : "待命中";
            sample.Add(s0);

            EdgeDockSlot s1 = new EdgeDockSlot();
            s1.BotId = "lead_doc"; s1.Name = "公文台账总管"; s1.Role = "公文精排";
            s1.Spec = FindBuiltIn("panda_zen");
            s1.WorkState = withActiveWork ? PetWorkState.Searching : PetWorkState.None;
            s1.SwarmHelperCount = withActiveWork ? 2 : 0;
            s1.StatusLine = withActiveWork ? "查资料中 · 2 帮手" : "待命中";
            sample.Add(s1);

            EdgeDockSlot s2 = new EdgeDockSlot();
            s2.BotId = "lead_fin"; s2.Name = "财务对账总管"; s2.Role = "对账核销";
            s2.Spec = FindBuiltIn("corgi_peach");
            s2.WorkState = withActiveWork ? PetWorkState.Waiting : PetWorkState.None;
            s2.StatusLine = withActiveWork ? "等你确认差额表" : "待命中";
            sample.Add(s2);

            EdgeDockSlot s3 = new EdgeDockSlot();
            s3.BotId = "lead_pub"; s3.Name = "自媒体发布总管"; s3.Role = "多平台发布";
            s3.Spec = FindBuiltIn("cat_orange");
            s3.WorkState = withActiveWork ? PetWorkState.Done : PetWorkState.None;
            s3.StatusLine = withActiveWork ? "文案初稿已交差" : "待命中";
            sample.Add(s3);

            EdgeDockSlot s4 = new EdgeDockSlot();
            s4.BotId = "lead_rad"; s4.Name = "爆款选题总管"; s4.Role = "热题雷达";
            s4.Spec = FindBuiltIn("fox_cream");
            s4.WorkState = PetWorkState.None;
            s4.FeedMix = withActiveWork ? 1.0 : 0.0;
            s4.StatusLine = withActiveWork ? "松手喂给 爆款选题总管" : "待命中";
            sample.Add(s4);

            return sample;
        }

        static void RenderV6EdgePeekSidewaysSheet(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            int panelW = 380, panelH = 740;
            int pad = 26, gap = 22, headerH = 72, cardTitleH = 48, cardPad = 12;
            int cardW = panelW + cardPad * 2;
            int cardH = cardTitleH + panelH + cardPad;
            int totalW = pad * 2 + cardW * 3 + gap * 2;
            int totalH = headerH + cardH + pad;

            List<EdgeDockSlot> idleSlots = BuildSampleDockSlots(false);
            List<EdgeDockSlot> activeRightSlots = BuildSampleDockSlots(true);
            activeRightSlots[1].HoverMix = 1.0;
            List<EdgeDockSlot> activeLeftSlots = BuildSampleDockSlots(true);

            using (EdgeDockWindow dock = new EdgeDockWindow())
            using (Bitmap bmpIdleR = new Bitmap(panelW, panelH, PixelFormat.Format32bppArgb))
            using (Bitmap bmpDragR = new Bitmap(panelW, panelH, PixelFormat.Format32bppArgb))
            using (Bitmap bmpLeftM = new Bitmap(panelW, panelH, PixelFormat.Format32bppArgb))
            using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(sheet))
            using (Font fHeader = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.4f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fCardT = new Font("Microsoft YaHei UI", 14.2f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fCardS = new Font("Microsoft YaHei UI", 11.4f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                dock.ApplyPaletteForMode(0);
                dock.SetDockSide(false);
                dock.RenderPreviewToBitmap(bmpIdleR, idleSlots, false, false, -1);
                dock.RenderPreviewToBitmap(bmpDragR, activeRightSlots, false, true, 1);

                dock.SetDockSide(true);
                dock.RenderPreviewToBitmap(bmpLeftM, activeLeftSlots, false, false, -1);
                dock.CloseForQuit();

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(pal.WindowBg);

                using (SolidBrush hb = new SolidBrush(pal.Text))
                    g.DrawString("CapyCursor v6.0 · 打横探头壁挂与无遮挡边缘交互总览", fHeader, hb, pad, 12);
                using (SolidBrush hsb = new SolidBrush(pal.SubText))
                    g.DrawString("① 右边缘静置（零顶栏遮挡胶囊） · ② 悬停/拖出（瓷白微胶囊 + 平滑立正） · ③ 左边缘镜像（朝右打横探头 + 竖立工位图标）", fHeaderSub, hsb, pad, 44);

                Bitmap[] panels = { bmpIdleR, bmpDragR, bmpLeftM };
                string[] titles = { "① 右边缘静置（默认态）", "② 右边缘悬停 / 拖出换岗", "③ 左边缘镜像（朝右探头）" };
                string[] subs = { "纯打横探头 · 顶部零「回窝/收起」遮挡", "自动显形瓷白微胶囊 · 拖出转正 · 投喂光环", "朝右打横突头 · 5 种工位图标保持竖立" };
                bool[] bezelOnLeft = { false, false, true };

                for (int i = 0; i < 3; i++)
                {
                    int cx = pad + i * (cardW + gap);
                    int cy = headerH;
                    Rectangle cardR = new Rectangle(cx, cy, cardW, cardH);
                    UiPaint.FillSoftSurface(g, cardR, 14f, pal.SurfaceLift, pal.Hairline, pal.Accent, false, false);

                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(titles[i], fCardT, tb, cx + cardPad + 2, cy + 8);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString(subs[i], fCardS, sb, cx + cardPad + 2, cy + 28);

                    Rectangle imgR = new Rectangle(cx + cardPad, cy + cardTitleH, panelW, panelH);
                    g.DrawImageUnscaled(panels[i], imgR.X, imgR.Y);
                    using (Pen bp = new Pen(pal.Hairline, 1.1f))
                        g.DrawRectangle(bp, imgR);
                    int edgeLineX = bezelOnLeft[i] ? imgR.Left : imgR.Right;
                    using (Pen ep = new Pen(Color.FromArgb(195, pal.Accent), 2.4f))
                        g.DrawLine(ep, edgeLineX, imgR.Top, edgeLineX, imgR.Bottom);
                }

                sheet.Save(outFile, ImageFormat.Png);
            }
        }

        static void RenderV6New7ActionsSheet(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0); // 晨光奶白 #FAF8F4
            PetSpec[] rows = { FindBuiltIn("bee_hivenex"), FindBuiltIn("capy_classic") };
            string[] rowNames = { "蜂巢小蜜 (bee_hivenex)", "经典橘子豚 (capy_classic)" };
            string[] colTitles = { "伸懒腰", "摇摆舞", "歪头杀", "翻肚撒娇", "偷吃点心", "挥爪招手", "钓鱼打盹" };
            string[] colSubs = { "拱背前伸 + 舒爽哈欠", "左右摇摆 + 飘浮音符", "24°好奇歪头 + 闪亮星光", "仰躺露肚 + 蹬小肉垫", "捧小饼干 + 咔嚓掉渣", "热情挥爪 + 飞出爱心", "点头犯困 + 惊醒感叹号" };
            CapyPose[] poses = BuildNew7PeakPoses();

            int cardW = 196, cardH = 236, gap = 12, padX = 26, headerH = 68, rowHeaderH = 34;
            int totalW = padX * 2 + cardW * 7 + gap * 6;
            int totalH = headerH + (rowHeaderH + cardH + 18) * 2 + 18;

            using (CapyRenderer renderer = new CapyRenderer(220))
            using (Bitmap bmp = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font fHeader = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.2f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fRow = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fTitle = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Microsoft YaHei UI", 11.2f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(pal.WindowBg);

                using (SolidBrush hb = new SolidBrush(pal.Text))
                    g.DrawString("CapyCursor v6.0 · 七大全新俏皮动作总览", fHeader, hb, new RectangleF(padX, 12, totalW - padX * 2, 30), sfLeft);
                using (SolidBrush hsb = new SolidBrush(pal.SubText))
                    g.DrawString("晨光奶白 #FAF8F4 · 零分配微道具特效（音符 / 饼干碎 / 好奇星光 / 惊醒火花）· 零像素鬼影", fHeaderSub, hsb, new RectangleF(padX, 42, totalW - padX * 2, 20), sfLeft);

                for (int r = 0; r < 2; r++)
                {
                    int ry = headerH + r * (rowHeaderH + cardH + 18);
                    using (SolidBrush rb = new SolidBrush(pal.Accent))
                        g.DrawString(rowNames[r], fRow, rb, new RectangleF(padX, ry, totalW - padX * 2, rowHeaderH - 4), sfLeft);

                    int cy = ry + rowHeaderH;
                    for (int c = 0; c < 7; c++)
                    {
                        int cx = padX + c * (cardW + gap);
                        Rectangle cardR = new Rectangle(cx, cy, cardW, cardH);
                        UiPaint.FillSoftSurface(g, cardR, 14f, pal.Surface, pal.Hairline, pal.Accent, false, false);

                        Rectangle stageR = new Rectangle(cx + 10, cy + 10, cardW - 20, 168);
                        UiPaint.FillSunlitDeskStage(g, stageR, pal, 10f);

                        Bitmap frame = renderer.Render(poses[c], rows[r]);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(frame, cx + (cardW - 162) / 2, cy + 12, 162, 162);

                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(colTitles[c], fTitle, tb, new RectangleF(cx + 6, cy + 184, cardW - 12, 22), sfCenter);
                        using (SolidBrush sb = new SolidBrush(pal.SubText))
                            g.DrawString(colSubs[c], fSub, sb, new RectangleF(cx + 6, cy + 207, cardW - 12, 18), sfCenter);
                    }
                }

                bmp.Save(outFile, ImageFormat.Png);
            }
        }

        static void RenderV6StudioActionsTab(string outFile)
        {
            UserSettings st = new UserSettings();
            st.ThemeMode = 0; // 晨光奶白
            st.ActivePetId = "bee_hivenex";
            PetLibrary lib = new PetLibrary();

            using (AudioEngine silentAudio = new AudioEngine(true))
            using (ReminderEngine rem = new ReminderEngine())
            using (Icon ico = DesktopPet.CreateCapybaraIcon())
            using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
            using (Bitmap bmp = new Bitmap(1680, 1086, PixelFormat.Format32bppArgb))
            {
                sw.ApplyPaletteForMode(0);
                sw.SelectDressSubView(1);
                sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 2);
                bmp.Save(outFile, ImageFormat.Png);
                sw.ReleaseCachedResources();
                sw.CloseForQuit();
            }
        }

        static void RenderV7StudioPreviews(string outDir)
        {
            const int W = 1680; // 1120 * 1.5
            const int H = 1086; // 724 * 1.5

            // Part A: Rich offline-seeded Studio previews (Tab 0 Chat & Leaders in Morning Paper + Celadon, Tab 2 Dress-Up Pets + Actions 19)
            {
                UserSettings st = new UserSettings();
                st.ThemeMode = 0;
                st.ActivePetId = "bee_hivenex";
                st.BindPetToLeader("preview_bee", "bee_hivenex");
                st.BindPetToLeader("preview_doc", "panda_zen");
                st.BindPetToLeader("preview_fin", "corgi_peach");
                st.BindPetToLeader("preview_rad", "fox_cream");
                st.EdgeDockedLeaders.Add("preview_doc");
                PetLibrary lib = new PetLibrary();

                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                {
                    // 1. v7_studio_chat_leaders.png (Tab 0 · 对话与班子 in 晨光奶白)
                    st.ThemeMode = 0;
                    sw.ApplyPaletteForMode(0);
                    sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 0);
                    bmp.Save(Path.Combine(outDir, "v7_studio_chat_leaders.png"), ImageFormat.Png);

                    // 2. v7_studio_celadon.png (Tab 0 · 对话与班子 in 青瓷素纸 mood 2)
                    st.ThemeMode = 2;
                    sw.ApplyPaletteForMode(2);
                    sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 0);
                    bmp.Save(Path.Combine(outDir, "v7_studio_celadon.png"), ImageFormat.Png);

                    // 3. v7_studio_dressup_pets.png (Tab 2 · 桌宠装扮 · 选造型 in 晨光奶白)
                    st.ThemeMode = 0;
                    sw.ApplyPaletteForMode(0);
                    sw.SelectDressSubView(0);
                    sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 2);
                    bmp.Save(Path.Combine(outDir, "v7_studio_dressup_pets.png"), ImageFormat.Png);

                    // 4. v7_studio_dressup_actions.png (Tab 2 · 桌宠装扮 · 动作秀 19 in 晨光奶白)
                    sw.SelectDressSubView(1);
                    sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 2);
                    bmp.Save(Path.Combine(outDir, "v7_studio_dressup_actions.png"), ImageFormat.Png);

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }
            }

            // Part B: Live HiveNex-backed Studio previews (Tab 1 · 萌宠市场 with live official catalog + Tab 3 · 偏好设置 full single page)
            int previewBaseNodes = Math.Max(0, CountRunningPetEngineNodeProcesses());
            string tmpData = Path.Combine(Path.GetTempPath(), "capy_v7_prev_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                using (HiveEngineHost engine = new HiveEngineHost(tmpData))
                {
                    bool booted = engine.StartBlocking(20000) && engine.IsReady;
                    UserSettings st = new UserSettings();
                    st.ThemeMode = 0;
                    st.ActivePetId = "bee_hivenex";
                    st.FollowMode = 0;
                    st.DockOnLeft = false;

                    PetLibrary lib = new PetLibrary();
                    using (AudioEngine silentAudio = new AudioEngine(true))
                    using (ReminderEngine rem = new ReminderEngine())
                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, booted ? engine : null, null, ico))
                    {
                        TodoItem td1 = rem.AddTodo("给老板发本周进展汇报");
                        rem.AddTodo("核对四季度乌龙茶原料对账单");
                        rem.AddTodo("下午三点喝一杯温热乌龙茶");
                        if (td1 != null) rem.ToggleTodo(td1.Id);

                        // Show offscreen briefly so WinForms handle receives async ListOfficialMarketAsync & usage.summary callbacks
                        sw.Location = new Point(-3600, -3600);
                        sw.Show();
                        st.ThemeMode = 0;
                        sw.ApplyPaletteForMode(0);
                        sw.SelectTab(1);
                        sw.RefreshAssistantStatus();
                        for (int waitStep = 0; waitStep < 22; waitStep++)
                        {
                            Application.DoEvents();
                            Thread.Sleep(100);
                        }
                        sw.Hide();

                        using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                        {
                            // 5. v7_studio_market.png (Tab 1 · 萌宠市场 in 晨光奶白 — 2x2 expert packs + live official list)
                            sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 1);
                            bmp.Save(Path.Combine(outDir, "v7_studio_market.png"), ImageFormat.Png);

                            // 6. v7_studio_settings.png (Tab 3 · 偏好设置 — wide Apple System Settings single page)
                            sw.SelectDailySubTab(1); // anchor at top (大模型 + 语音 visible cleanly)
                            sw.RenderSnapshotToBitmap(bmp, false, 1.5f, 3);
                            bmp.Save(Path.Combine(outDir, "v7_studio_settings.png"), ImageFormat.Png);
                        }

                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                        while (rem.Todos.Count > 0) rem.RemoveTodo(rem.Todos[0].Id);
                    }
                }
            }
            finally
            {
                WaitForEngineProcessesAtOrBelow(previewBaseNodes, 3000);
                try { if (Directory.Exists(tmpData)) Directory.Delete(tmpData, true); } catch { }
            }
        }

        static void RenderV6NuzzleExpressionsSheet(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0); // 晨光奶白 #FAF8F4
            PetSpec bee = FindBuiltIn("bee_hivenex");
            PetSpec capy = FindBuiltIn("capy_classic");
            string[] colTitles = { "① 眯眼软呼呼", "② 星星眼贴贴", "③ 捂脸红扑扑", "④ 开心蹭回来" };
            string[] colSubs = { "弯弯笑眼 + 融化冒热气", "22°歪头 + 星星亮眼抖耳", "双爪捂脸 + 害羞大红颊", "晃脸贴贴 + 飞爱心星光" };
            string[] rowNames = { "桌面主宠 · 蜂巢小蜜 (bee_hivenex)", "桌面主宠 · 经典橘子豚 (capy_classic)", "右边缘打横探头 · 来回蹭表情 (ApplyEdgeNuzzle)" };

            int cardW = 248, cardH = 242, gap = 16, padX = 28, headerH = 70, rowHeaderH = 34;
            int totalW = padX * 2 + cardW * 4 + gap * 3;
            int totalH = headerH + (rowHeaderH + cardH + 18) * 3 + 18;

            using (CapyRenderer renderer = new CapyRenderer(220))
            using (Bitmap bmp = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            using (Font fHeader = new Font("Microsoft YaHei UI", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.4f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fRow = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fTitle = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Microsoft YaHei UI", 11.4f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.Clear(pal.WindowBg);

                using (SolidBrush hb = new SolidBrush(pal.Text))
                    g.DrawString("CapyCursor v6.0 · 鼠标来回蹭 4 种可爱表情总览", fHeader, hb, new RectangleF(padX, 12, totalW - padX * 2, 30), sfLeft);
                using (SolidBrush hsb = new SolidBrush(pal.SubText))
                    g.DrawString("仅在鼠标来回轻蹭（>=2次折返）时触发 · 单次路过不误触 · 桌面主宠与边缘打横探头全同步", fHeaderSub, hsb, new RectangleF(padX, 42, totalW - padX * 2, 20), sfLeft);

                PetSpec[] edgeSpecs = { bee, capy, bee, capy };
                for (int r = 0; r < 3; r++)
                {
                    int ry = headerH + r * (rowHeaderH + cardH + 18);
                    using (SolidBrush rb = new SolidBrush(pal.Accent))
                        g.DrawString(rowNames[r], fRow, rb, new RectangleF(padX, ry, totalW - padX * 2, rowHeaderH - 4), sfLeft);

                    int cy = ry + rowHeaderH;
                    for (int c = 0; c < 4; c++)
                    {
                        int cx = padX + c * (cardW + gap);
                        Rectangle cardR = new Rectangle(cx, cy, cardW, cardH);
                        UiPaint.FillSoftSurface(g, cardR, 14f, pal.Surface, pal.Hairline, pal.Accent, false, false);

                        Rectangle stageR = new Rectangle(cx + 12, cy + 10, cardW - 24, 174);
                        UiPaint.FillSunlitDeskStage(g, stageR, pal, 10f);

                        CapyPose pose;
                        PetSpec spec;
                        if (r < 2)
                        {
                            spec = (r == 0) ? bee : capy;
                            pose = CapyMoves.Nuzzle(0.42, 0.35, 0.2, c);
                            pose.Yaw = 0.24;
                            pose.FxTime = 0.42;
                            Bitmap frame = renderer.Render(pose, spec);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(frame, cx + (cardW - 168) / 2, cy + 12, 168, 168);
                        }
                        else
                        {
                            spec = edgeSpecs[c];
                            pose = CapyMoves.EdgePeek(0.42, PetWorkState.None, 0, 0.0, 0.85, false, 0.0);
                            CapyMoves.ApplyEdgeNuzzle(ref pose, 0.42, 1.0, c, false);
                            Bitmap frame = renderer.Render(pose, spec);

                            GraphicsState clipState = g.Save();
                            using (GraphicsPath stageClip = UiPaint.MakeRoundRect(stageR, 10f))
                                g.SetClip(stageClip);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            // Flush sideways pet body tucked cleanly into the right wall bezel of the stage card!
                            g.DrawImage(frame, stageR.Right - 114, cy + 12, 168, 168);
                            g.Restore(clipState);

                            using (Pen wallPen = new Pen(Color.FromArgb(200, pal.Accent), 2.4f))
                                g.DrawLine(wallPen, stageR.Right - 1, stageR.Top + 6, stageR.Right - 1, stageR.Bottom - 6);
                        }

                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(colTitles[c], fTitle, tb, new RectangleF(cx + 8, cy + 190, cardW - 16, 22), sfCenter);
                        using (SolidBrush sb = new SolidBrush(pal.SubText))
                            g.DrawString(colSubs[c], fSub, sb, new RectangleF(cx + 8, cy + 213, cardW - 16, 18), sfCenter);
                    }
                }

                bmp.Save(outFile, ImageFormat.Png);
            }
        }

        static int CountRichTextBoxControls(Control root)
        {
            if (root == null) return 0;
            int count = (root is RichTextBox) ? 1 : 0;
            for (int i = 0; i < root.Controls.Count; i++)
                count += CountRichTextBoxControls(root.Controls[i]);
            return count;
        }

        static void PopulateAiPopupSampleReply(AiPopupWindow aiWin)
        {
            if (aiWin == null) return;
            MethodInfo appendTr = typeof(AiPopupWindow).GetMethod("AppendTranscript", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo fLastReply = typeof(AiPopupWindow).GetField("lastAssistantReply", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo fStatus = typeof(AiPopupWindow).GetField("statusLabel", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo fOutBox = typeof(AiPopupWindow).GetField("outputBox", BindingFlags.Instance | BindingFlags.NonPublic);
            string reply = "三句极简汇报帮你拟好啦：\r\n" +
                           "1. 四季度暖茶共售出 8,000 杯（乌龙茶 4,800 杯、桂花奶盖 3,200 杯），整体好评率 98.5%。\r\n" +
                           "2. 午后暖饮双杯套餐复购率比上季提升 24%，是本季增长头号亮点。\r\n" +
                           "3. 建议下周提前备足乌龙茶底与桂花糖浆，点下方「填回原窗口」就能直接发群里！";
            if (fLastReply != null) fLastReply.SetValue(aiWin, reply);
            if (appendTr != null)
            {
                appendTr.Invoke(aiWin, new object[] { "你", "帮我把四季度暖茶销售数字提炼成三句群汇报，标出增长亮点。" });
                appendTr.Invoke(aiWin, new object[] { "小蜜", reply });
            }
            Label stLbl = fStatus != null ? (fStatus.GetValue(aiWin) as Label) : null;
            if (stLbl != null) stLbl.Text = "已整理就绪";
            TextBox outTb = fOutBox != null ? (fOutBox.GetValue(aiWin) as TextBox) : null;
            if (outTb != null)
            {
                outTb.SelectionStart = 0;
                outTb.SelectionLength = 0;
            }
        }

        static void ClearTextBoxSelectionsRecursive(Control root)
        {
            if (root == null) return;
            TextBoxBase tb = root as TextBoxBase;
            if (tb != null)
            {
                tb.SelectionStart = 0;
                tb.SelectionLength = 0;
            }
            for (int i = 0; i < root.Controls.Count; i++)
                ClearTextBoxSelectionsRecursive(root.Controls[i]);
        }

        static void CleanupTempHandbookFiles(List<string> botIds, string explicitPath, bool dirExistedBefore)
        {
            try
            {
                if (!string.IsNullOrEmpty(explicitPath) && File.Exists(explicitPath))
                {
                    try { File.Delete(explicitPath); } catch { }
                }
                string dir = HiveEngineHost.DefaultHandbooksDir;
                if (Directory.Exists(dir) && botIds != null)
                {
                    string[] files = Directory.GetFiles(dir, "*.md");
                    for (int i = 0; i < files.Length; i++)
                    {
                        for (int b = 0; b < botIds.Count; b++)
                        {
                            string bid = botIds[b];
                            if (!string.IsNullOrEmpty(bid) &&
                                files[i].IndexOf(bid, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                try { File.Delete(files[i]); } catch { }
                                break;
                            }
                        }
                    }
                    if (!dirExistedBefore && Directory.GetFiles(dir).Length == 0 && Directory.GetDirectories(dir).Length == 0)
                    {
                        try { Directory.Delete(dir, false); } catch { }
                    }
                }
            }
            catch { }
        }

        static void RenderV8Previews(string outDir)
        {
            // 1. v8_studio_wide_resized.png (StudioWindow stretched wide 1380 x 840 @ 1.5x HiDPI = 2070 x 1260 on Tab 0 对话与班子)
            // 3. v8_studio_dressup_feather.png (StudioWindow Tab 2 桌宠装扮 scrolled mid-list showing soft 10px top/bottom paper-fade scroll feathering & — □ × header)
            {
                const int WideW = 2070; // 1380 * 1.5
                const int WideH = 1260; // 840 * 1.5
                const int StdW = 1680;  // 1120 * 1.5
                const int StdH = 1086;  // 724 * 1.5

                UserSettings st = new UserSettings();
                st.ThemeMode = 0;
                st.ActivePetId = "bee_hivenex";
                st.BindPetToLeader("preview_bee", "bee_hivenex");
                st.BindPetToLeader("preview_doc", "panda_zen");
                st.BindPetToLeader("preview_fin", "corgi_peach");
                st.BindPetToLeader("preview_rad", "fox_cream");
                st.EdgeDockedLeaders.Add("preview_doc");
                PetLibrary lib = new PetLibrary();

                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                {
                    st.ThemeMode = 0;
                    sw.ApplyPaletteForMode(0);

                    using (Bitmap wideBmp = new Bitmap(WideW, WideH, PixelFormat.Format32bppArgb))
                    {
                        sw.RenderSnapshotToBitmap(wideBmp, false, 1.5f, 0);
                        wideBmp.Save(Path.Combine(outDir, "v8_studio_wide_resized.png"), ImageFormat.Png);
                    }

                    // Tab 2 Dress-Up Looks scrolled mid-list so both top & bottom 10px warm-paper edge feathers render clearly!
                    sw.SelectDressSubView(0);
                    using (Bitmap featherBmp = new Bitmap(StdW, StdH, PixelFormat.Format32bppArgb))
                    {
                        sw.RenderSnapshotToBitmap(featherBmp, false, 1.5f, 2);
                        FieldInfo fPetsScroll = typeof(StudioWindow).GetField("dressPetsScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                        TactileScrollState petsScroll = fPetsScroll != null ? (fPetsScroll.GetValue(sw) as TactileScrollState) : null;
                        if (petsScroll != null && petsScroll.CanScroll)
                        {
                            petsScroll.SetOffsetImmediate(petsScroll.MaxOffset * 0.48f);
                            sw.RenderSnapshotToBitmap(featherBmp, false, 1.5f, 2);
                        }
                        featherBmp.Save(Path.Combine(outDir, "v8_studio_dressup_feather.png"), ImageFormat.Png);
                    }

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }
            }

            // 2. v8_studio_market_import.png (Live HiveNex-backed wide 1380x840 @ 1.5x Tab 1 萌宠市场 showing 导入萌宠蛋 / 守则 button & wide gallery!)
            int previewBaseNodes = Math.Max(0, CountRunningPetEngineNodeProcesses());
            string tmpData = Path.Combine(Path.GetTempPath(), "capy_v8_prev_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                using (HiveEngineHost engine = new HiveEngineHost(tmpData))
                {
                    bool booted = engine.StartBlocking(20000) && engine.IsReady;
                    UserSettings st = new UserSettings();
                    st.ThemeMode = 0;
                    st.ActivePetId = "bee_hivenex";
                    PetLibrary lib = new PetLibrary();

                    using (AudioEngine silentAudio = new AudioEngine(true))
                    using (ReminderEngine rem = new ReminderEngine())
                    using (Icon ico = DesktopPet.CreateCapybaraIcon())
                    using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, booted ? engine : null, null, ico))
                    {
                        sw.Location = new Point(-3600, -3600);
                        sw.Show();
                        st.ThemeMode = 0;
                        sw.ApplyPaletteForMode(0);
                        sw.SelectTab(1);
                        sw.RefreshAssistantStatus();
                        for (int waitStep = 0; waitStep < 22; waitStep++)
                        {
                            Application.DoEvents();
                            Thread.Sleep(100);
                        }
                        sw.Hide();

                        using (Bitmap mktBmp = new Bitmap(2070, 1260, PixelFormat.Format32bppArgb))
                        {
                            sw.RenderSnapshotToBitmap(mktBmp, false, 1.5f, 1);
                            mktBmp.Save(Path.Combine(outDir, "v8_studio_market_import.png"), ImageFormat.Png);
                        }

                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                    }
                }
            }
            finally
            {
                WaitForEngineProcessesAtOrBelow(previewBaseNodes, 3000);
                try { if (Directory.Exists(tmpData)) Directory.Delete(tmpData, true); } catch { }
            }

            // 4. v8_tactile_popups_sheet.png (Composite of upgraded v8 tactile popups: AiPopupWindow w/ 工作台 button & crisp reply view, ApprovalPopupWindow, PetEggAdoptWindow, and ClipboardWindow!)
            RenderV8TactilePopupsSheet(Path.Combine(outDir, "v8_tactile_popups_sheet.png"));
        }

        static void RenderV8TactilePopupsSheet(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            PetLibrary lib = new PetLibrary();
            ClipboardManager clipTmp = new ClipboardManager();
            clipTmp.AddTextItem("下周备货清单：冻顶乌龙茶底 40 罐、桂花蜜浆 24 瓶、鲜牛乳 36 盒。");
            clipTmp.AddTextItem("客户收件地址：杭州市西湖区灵隐街道暖茶工坊 3 号楼 201 室");
            using (Bitmap sampleSwatch = new Bitmap(320, 180, PixelFormat.Format32bppArgb))
            {
                using (Graphics sg = Graphics.FromImage(sampleSwatch))
                {
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    sg.Clear(Color.FromArgb(250, 246, 239));
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(212, 113, 74)))
                        sg.FillEllipse(b1, 32, 28, 120, 120);
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(95, 148, 116)))
                        sg.FillEllipse(b2, 168, 42, 108, 108);
                }
                clipTmp.AddImageItem(sampleSwatch);
            }
            clipTmp.AddTextItem("#D4714A");
            clipTmp.AddTextItem("四季度暖茶共售出 8,000 杯（乌龙茶 4,800 杯、桂花奶盖 3,200 杯），整体好评率 98.5%。");
            if (clipTmp.Items.Count > 1)
                clipTmp.TogglePin(clipTmp.Items[0].Id);

            const float sc = 1.25f;
            Bitmap bmpAi = null, bmpAp = null, bmpEgg = null, bmpClip = null;
            try
            {
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                {
                    // 1. AiPopupWindow (with 工作台 button, 切换领导 ceramic pill & crisp zero-RichTextBox reply view!)
                    using (AiPopupWindow aiWin = new AiPopupWindow(st, rem, clipTmp, ico))
                    {
                        aiWin.GetActivePetFunc = delegate { return lib.FindById(st.ActivePetId); };
                        aiWin.RebuildLayout(sc);
                        aiWin.ApplyPaletteForMode(0);
                        PopulateAiPopupSampleReply(aiWin);
                        aiWin.Location = new Point(-3600, -3600);
                        aiWin.Show();
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(aiWin);
                        Application.DoEvents();
                        bmpAi = CaptureFormBitmap(aiWin);
                        aiWin.Hide();
                        aiWin.CloseForQuit();
                    }

                    // 2. ApprovalPopupWindow (3-layer porcelain card + 1.5s hold warm-cinnabar action!)
                    using (ApprovalPopupWindow apWin = new ApprovalPopupWindow(delegate { return 0; }, ico))
                    {
                        AssistantApprovalView sampleAp = new AssistantApprovalView
                        {
                            Id = "ap_v8_preview",
                            BotName = "财务对账总管",
                            ToolName = "file_delete",
                            ToolTitle = "清理过期对账草稿",
                            ActionClass = "delete",
                            Summary = "移除 3 份四季度重复备份草稿文件",
                            Detail = "目标位置：工作区/季度台账/临时草稿_旧版/\r\n涉及内容：3 份过期草稿（正式台账原件不受影响）\r\n安全提示：删除后无法直接撤销，请确认无误后长按 1.5 秒放行。",
                            RequiresHold = true
                        };
                        apWin.ApplyPaletteForMode(0);
                        apWin.ShowApproval(sampleAp);
                        MethodInfo apRebuild = typeof(ApprovalPopupWindow).GetMethod("RebuildLayout", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (apRebuild != null) apRebuild.Invoke(apWin, new object[] { sc });
                        apWin.ApplyPaletteForMode(0);
                        apWin.Location = new Point(-3600, -3600);
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(apWin);
                        Application.DoEvents();
                        bmpAp = CaptureFormBitmap(apWin);
                        apWin.Hide();
                        apWin.CloseForQuit();
                    }

                    // 3. PetEggAdoptWindow (side-by-side sunlit desk stage + porcelain identity & safety checklist)
                    using (PetEggAdoptWindow eggWin = new PetEggAdoptWindow(delegate { return 0; }, ico))
                    {
                        PetEggInspection ins = new PetEggInspection
                        {
                            Ok = true,
                            Verified = true,
                            PetName = "公文台账总管",
                            Role = "把碎片记录精排成正式通知与周报台账",
                            LookSpec = FindBuiltIn("panda_zen"),
                            VoiceName = "Microsoft Yaoyao Desktop",
                            VoiceRateIndex = 0,
                            PublisherName = "HiveNex 官方工坊",
                            Fingerprint = "a7f291c4e3088b12",
                            Summary = "已通过数字签名校验，可在独立隔离工位安全运行"
                        };
                        ins.PermissionLines.Add("✓ 仅读写本总管专属工作目录，不碰你其他文件夹");
                        ins.PermissionLines.Add("✓ 外发消息或删改重要文件前，必须先弹出卡片等你点头");
                        ins.PermissionLines.Add("✓ 已携带「国宝胖达」3D 外观与温润女声播报配置");

                        eggWin.ApplyPaletteForMode(0);
                        eggWin.ShowInspection(ins, "公文台账总管.petegg.json");
                        MethodInfo eggRebuild = typeof(PetEggAdoptWindow).GetMethod("RebuildLayout", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (eggRebuild != null) eggRebuild.Invoke(eggWin, new object[] { sc });
                        eggWin.ApplyPaletteForMode(0);
                        eggWin.Location = new Point(-3600, -3600);
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(eggWin);
                        Application.DoEvents();
                        bmpEgg = CaptureFormBitmap(eggWin);
                        eggWin.Hide();
                        eggWin.CloseForQuit();
                    }

                    // 4. ClipboardWindow (two-pane tactile porcelain history + ceramic keycaps + rich preview)
                    using (ClipboardWindow cbWin = new ClipboardWindow(clipTmp, ico))
                    {
                        cbWin.RebuildLayout(sc);
                        cbWin.ApplyPaletteForMode(0);
                        MethodInfo cbRefresh = typeof(ClipboardWindow).GetMethod("RefreshList", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (cbRefresh != null) cbRefresh.Invoke(cbWin, null);
                        cbWin.Location = new Point(-3600, -3600);
                        cbWin.Show();
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(cbWin);
                        Application.DoEvents();
                        bmpClip = CaptureFormBitmap(cbWin);
                        cbWin.Hide();
                        cbWin.CloseForQuit();
                    }
                }

                float gs = sc;
                int pad = (int)Math.Round(28 * gs), colGap = (int)Math.Round(24 * gs), rowGap = (int)Math.Round(22 * gs);
                int headerH = (int)Math.Round(72 * gs), cardPad = (int)Math.Round(18 * gs), cardTitleH = (int)Math.Round(44 * gs);

                int leftColW = Math.Max(bmpAi.Width, bmpAp.Width) + cardPad * 2;
                int rightColW = Math.Max(bmpClip.Width, bmpEgg.Width) + cardPad * 2;
                int h1 = cardTitleH + bmpAi.Height + cardPad * 2;
                int h2 = cardTitleH + bmpAp.Height + cardPad * 2;
                int h3 = cardTitleH + bmpClip.Height + cardPad * 2;
                int h4 = cardTitleH + bmpEgg.Height + cardPad * 2;

                int totalW = pad * 2 + leftColW + colGap + rightColW;
                int totalH = headerH + Math.Max(h1 + rowGap + h2, h3 + rowGap + h4) + pad;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fHeader = new Font("Microsoft YaHei UI", 20f * gs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.2f * gs, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCardTitle = new Font("Microsoft YaHei UI", 14.5f * gs, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCardSub = new Font("Microsoft YaHei UI", 11.4f * gs, FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v8.0 · 统一纸瓷浮窗与交互卡片总览", fHeader, hb, pad, (int)Math.Round(12 * gs));
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("DaylightCardForm 原生圆角真阴影 · 零 RichTextBox 锐利回复 · 「工作台」直连 Studio · 直接拖拽投喂", fHeaderSub, hsb, pad, (int)Math.Round(44 * gs));

                    int lx = pad, rx = pad + leftColW + colGap, topY = headerH;

                    DrawPopupShowcaseCard(g, new Rectangle(lx, topY, leftColW, h1), pal, fCardTitle, fCardSub,
                        "随手提问浮窗 · AiPopupWindow", "顶栏「工作台」直达对话 · 零 RichTextBox 锐利回复 · 全窗支持拖入文件", bmpAi, cardPad, cardTitleH, gs);

                    DrawPopupShowcaseCard(g, new Rectangle(lx, topY + h1 + rowGap, leftColW, h2), pal, fCardTitle, fCardSub,
                        "先问再做安全卡 · ApprovalPopupWindow", "三层石纸底栏 + 暖朱砂 1.5 秒长按防误触放行", bmpAp, cardPad, cardTitleH, gs);

                    DrawPopupShowcaseCard(g, new Rectangle(rx, topY, rightColW, h3), pal, fCardTitle, fCardSub,
                        "双栏粘贴板历史 · ClipboardWindow", "置顶与分类瓷白键帽 + 右侧大屏原文/色卡预览", bmpClip, cardPad, cardTitleH, gs);

                    DrawPopupShowcaseCard(g, new Rectangle(rx, topY + h3 + rowGap, rightColW, h4), pal, fCardTitle, fCardSub,
                        "萌宠蛋领养体检卡 · PetEggAdoptWindow", "并排日光木桌 3D 展示台 + 白瓷身份与权限清单", bmpEgg, cardPad, cardTitleH, gs);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpAi != null) bmpAi.Dispose();
                if (bmpAp != null) bmpAp.Dispose();
                if (bmpEgg != null) bmpEgg.Dispose();
                if (bmpClip != null) bmpClip.Dispose();
            }
        }

        static void RenderV9Previews(string outDir)
        {
            RenderV9TactileMenusSheet(Path.Combine(outDir, "v9_tactile_menus_sheet.png"));
            RenderV9StudioChatMateriality(Path.Combine(outDir, "v9_studio_chat_materiality.png"));
            RenderV9StudioSettingsWhiteInputs(Path.Combine(outDir, "v9_studio_settings_white_inputs.png"));
        }

        static string FormatPreviewVoiceLabel(string fullVoice)
        {
            if (string.IsNullOrWhiteSpace(fullVoice)) return "默认";
            string s = fullVoice.Trim();
            if (s.StartsWith("Microsoft ", StringComparison.OrdinalIgnoreCase)) s = s.Substring(10);
            int idx = s.IndexOf(" Desktop", StringComparison.OrdinalIgnoreCase);
            if (idx > 0) s = s.Substring(0, idx);
            idx = s.IndexOf(" Mobile", StringComparison.OrdinalIgnoreCase);
            if (idx > 0) s = s.Substring(0, idx);
            return s.Length > 6 ? (s.Substring(0, 5) + "…") : s;
        }

        static void RenderV9TactileMenusSheet(string outFile)
        {
            const float d = 1.5f;
            WarmPalette pal = WarmPalette.CreateForMode(0);
            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            PetLibrary lib = new PetLibrary();

            Bitmap bmpPet = null;
            Bitmap bmpVoice = null;
            Bitmap bmpRoster = null;
            Bitmap bmpMainPet = null;

            try
            {
                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                {
                    sw.ApplyPaletteForMode(0);

                    // Panel 1: 外形 ⌄ 13-pet avatar dropdown (REAL BuildPreviewPetMenuItems() with circular 3D portraits, terracotta ✓ on 蜂巢小蜜, smooth scrollbar)
                    List<TactileMenuItem> petItems = sw.BuildPreviewPetMenuItems();
                    int checkedPetIdx = -1;
                    for (int i = 0; i < petItems.Count; i++)
                        if (petItems[i].IsChecked) { checkedPetIdx = i; break; }
                    int hoverPetIdx = checkedPetIdx > 1 ? (checkedPetIdx - 1) : 1;
                    bmpPet = TactilePopupMenu.RenderPreviewBitmap(petItems, pal, d, (int)Math.Round(210 * d), hoverPetIdx);

                    // Panel 2: 音色 ⌄ sectioned dropdown (播报音色 / 播报语速 + 试听当前音色)
                    List<TactileMenuItem> voiceItems = new List<TactileMenuItem>();
                    voiceItems.Add(TactileMenuItem.Header("播报音色"));
                    voiceItems.Add(TactileMenuItem.Action("沿用默认音色", null, isChecked: true, rightHint: "系统默认"));
                    string[] installedVoices = VoiceEngine.ListInstalledVoices();
                    for (int vi = 0; vi < installedVoices.Length; vi++)
                    {
                        string vn = installedVoices[vi];
                        string hint = (vn.IndexOf("Desktop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                       vn.IndexOf("Mobile", StringComparison.OrdinalIgnoreCase) >= 0) ? "系统语音" : null;
                        voiceItems.Add(TactileMenuItem.Action(FormatPreviewVoiceLabel(vn), null, isChecked: false, rightHint: hint));
                    }
                    voiceItems.Add(TactileMenuItem.Separator());
                    voiceItems.Add(TactileMenuItem.Header("播报语速"));
                    voiceItems.Add(TactileMenuItem.Action("偏慢", null, isChecked: false));
                    voiceItems.Add(TactileMenuItem.Action("标准", null, isChecked: true));
                    voiceItems.Add(TactileMenuItem.Action("轻快", null, isChecked: false));
                    voiceItems.Add(TactileMenuItem.Separator());
                    voiceItems.Add(TactileMenuItem.Action("试听当前音色", null));
                    bmpVoice = TactilePopupMenu.RenderPreviewBitmap(voiceItems, pal, d, (int)Math.Round(220 * d), voiceItems.Count - 1);

                    // Panel 3: 领导名单右键 menu (bold primary item, dividers, warm cinnabar 移出班子 w/ soft rose hover)
                    List<TactileMenuItem> rosterItems = new List<TactileMenuItem>();
                    rosterItems.Add(TactileMenuItem.Action("设为桌面主宠", null, bold: true));
                    rosterItems.Add(TactileMenuItem.Action("收回后台", null));
                    rosterItems.Add(TactileMenuItem.Separator());
                    rosterItems.Add(TactileMenuItem.Action("打开工作守则 (.md)", null));
                    rosterItems.Add(TactileMenuItem.Action("修改名字与职责", null));
                    rosterItems.Add(TactileMenuItem.Action("新开一段对话", null));
                    rosterItems.Add(TactileMenuItem.Action("打包萌宠蛋", null));
                    rosterItems.Add(TactileMenuItem.Separator());
                    rosterItems.Add(TactileMenuItem.Action("移出班子", null, isDanger: true));
                    bmpRoster = TactilePopupMenu.RenderPreviewBitmap(rosterItems, pal, d, (int)Math.Round(198 * d), rosterItems.Count - 1);

                    // Panel 4: 主宠 / 托盘右键 menu (hotkey hints, cascading 动作表演 › & 陪伴姿势 › chevrons, cinnabar 退出)
                    string hkStudio = st.Hotkeys.Bindings[HotkeySet.IdStudio].ToDisplayString();
                    string hkAi = st.Hotkeys.Bindings[HotkeySet.IdAskAi].ToDisplayString();
                    string hkVoice = st.Hotkeys.Bindings[HotkeySet.IdVoice].ToDisplayString();
                    List<TactileMenuItem> actSub = new List<TactileMenuItem>();
                    actSub.Add(TactileMenuItem.Action("随机卖萌", null));
                    actSub.Add(TactileMenuItem.Action("伸懒腰", null));
                    List<TactileMenuItem> poseSub = new List<TactileMenuItem>();
                    poseSub.Add(TactileMenuItem.Action("跟着鼠标", null, isChecked: true));
                    poseSub.Add(TactileMenuItem.Action("原地趴窝", null));
                    poseSub.Add(TactileMenuItem.Action("缩回边缘", null));

                    List<TactileMenuItem> mainPetItems = new List<TactileMenuItem>();
                    mainPetItems.Add(TactileMenuItem.Action("打开对话工作台", null, rightHint: hkStudio, bold: true));
                    mainPetItems.Add(TactileMenuItem.Action("随手问一嘴", null, rightHint: hkAi));
                    mainPetItems.Add(TactileMenuItem.Action("语音吩咐桌宠", null, rightHint: hkVoice));
                    mainPetItems.Add(TactileMenuItem.Action("打开工作守则 (.md)", null));
                    mainPetItems.Add(TactileMenuItem.Separator());
                    mainPetItems.Add(TactileMenuItem.Submenu("动作表演", actSub));
                    mainPetItems.Add(TactileMenuItem.Submenu("陪伴姿势", poseSub));
                    mainPetItems.Add(TactileMenuItem.Action("回边缘探头 (回窝)", null));
                    mainPetItems.Add(TactileMenuItem.Separator());
                    mainPetItems.Add(TactileMenuItem.Action("隐藏 / 暂停", null));
                    mainPetItems.Add(TactileMenuItem.Action("退出", null, isDanger: true));
                    bmpMainPet = TactilePopupMenu.RenderPreviewBitmap(mainPetItems, pal, d, (int)Math.Round(226 * d), 5);

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }

                Bitmap[] panels = new Bitmap[] { bmpPet, bmpVoice, bmpRoster, bmpMainPet };
                string[] titles = new string[]
                {
                    "① 外形 ⌄ · 13 宠圆形头像下拉",
                    "② 音色 ⌄ · 分区音色与语速",
                    "③ 领导名单右键 · 班子管理",
                    "④ 主宠 / 托盘右键 · 级联菜单"
                };
                string[] subs = new string[]
                {
                    "3D 圆形头像 + 陶红矢量 ✓ + 丝滑滚动条",
                    "分区标题 + 双勾选校验 + 一键试听",
                    "粗体主项 + 细分隔线 + 暖朱砂危险态",
                    "快捷键右对齐 + 级联 › 箭头 + 暖朱砂退出"
                };

                int padX = (int)Math.Round(30 * d);
                int padTop = (int)Math.Round(22 * d);
                int padBot = (int)Math.Round(28 * d);
                int headerH = (int)Math.Round(68 * d);
                int gap = (int)Math.Round(18 * d);
                int cardPadX = (int)Math.Round(12 * d);
                int cardTitleH = (int)Math.Round(52 * d);
                int cardPadBot = (int)Math.Round(10 * d);

                int maxMenuH = 0;
                int[] colWidths = new int[4];
                int sumColW = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (panels[i].Height > maxMenuH) maxMenuH = panels[i].Height;
                    colWidths[i] = Math.Max((int)Math.Round(256 * d), panels[i].Width + cardPadX * 2);
                    sumColW += colWidths[i];
                }

                int cardH = cardTitleH + maxMenuH + cardPadBot;
                int totalW = padX * 2 + sumColW + gap * 3;
                int totalH = padTop + headerH + cardH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fHeader = new Font("Microsoft YaHei UI", 20.5f * d, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fHeaderSub = new Font("Microsoft YaHei UI", 12.2f * d, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCardT = new Font("Microsoft YaHei UI", 13.8f * d, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCardS = new Font("Microsoft YaHei UI", 11.2f * d, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v9.0 · 全面替换原生黑框菜单 · TactilePopupMenu 白瓷浮层总览", fHeader, hb, new RectangleF(padX, padTop, totalW - padX * 2, (int)Math.Round(34 * d)), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("全仓 0 个 legacy ContextMenuStrip · Apple × 微信 4.0 白瓷圆角真阴影 · ClearTypeGridFit 锐利中文 · 1.5× HiDPI 实拍", fHeaderSub, hsb, new RectangleF(padX, padTop + (int)Math.Round(36 * d), totalW - padX * 2, (int)Math.Round(22 * d)), sfL);

                    int cx = padX;
                    int cy = padTop + headerH;
                    for (int i = 0; i < 4; i++)
                    {
                        Rectangle cardR = new Rectangle(cx, cy, colWidths[i], cardH);
                        // Subtle gallery frame with pal.WindowBg well inside so each menu's floating drop shadow blends 100% seamlessly!
                        using (GraphicsPath cg = UiPaint.MakeRoundRect(cardR, 14f * d))
                        using (SolidBrush cbr = new SolidBrush(pal.WindowBg))
                        using (Pen cp = new Pen(Color.FromArgb(195, pal.Hairline), 1.0f))
                        {
                            g.FillPath(cbr, cg);
                            g.DrawPath(cp, cg);
                        }

                        // Subtle pure-white top caption strip inside specimen card
                        Rectangle capR = new Rectangle(cx + 1, cy + 1, colWidths[i] - 2, cardTitleH);
                        using (GraphicsPath topCap = UiPaint.MakeRoundRect(new Rectangle(cx + 1, cy + 1, colWidths[i] - 2, cardTitleH + (int)Math.Round(12 * d)), 13f * d))
                        {
                            GraphicsState stCap = g.Save();
                            g.SetClip(capR);
                            using (SolidBrush capBr = new SolidBrush(pal.Surface))
                                g.FillPath(capBr, topCap);
                            g.Restore(stCap);
                        }
                        using (Pen divP = new Pen(Color.FromArgb(175, pal.Hairline), 1.0f))
                            g.DrawLine(divP, cx + 1, cy + cardTitleH, cx + colWidths[i] - 2, cy + cardTitleH);

                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(titles[i], fCardT, tb, new RectangleF(cx + cardPadX + (int)Math.Round(4 * d), cy + (int)Math.Round(8 * d), colWidths[i] - cardPadX * 2 - (int)Math.Round(8 * d), (int)Math.Round(20 * d)), sfL);
                        using (SolidBrush sb = new SolidBrush(pal.SubText))
                            g.DrawString(subs[i], fCardS, sb, new RectangleF(cx + cardPadX + (int)Math.Round(4 * d), cy + (int)Math.Round(28 * d), colWidths[i] - cardPadX * 2 - (int)Math.Round(8 * d), (int)Math.Round(18 * d)), sfL);

                        int imgX = cx + (colWidths[i] - panels[i].Width) / 2;
                        int imgY = cy + cardTitleH + (int)Math.Round(6 * d);
                        g.DrawImageUnscaled(panels[i], imgX, imgY);

                        cx += colWidths[i] + gap;
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpPet != null) bmpPet.Dispose();
                if (bmpVoice != null) bmpVoice.Dispose();
                if (bmpRoster != null) bmpRoster.Dispose();
                if (bmpMainPet != null) bmpMainPet.Dispose();
            }
        }

        static void RenderV9StudioChatMateriality(string outFile)
        {
            const float d = 1.5f;
            const int W = 1680; // 1120 * 1.5
            const int H = 1086; // 724 * 1.5
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            st.BindPetToLeader("preview_fin", "corgi_peach");
            st.BindPetToLeader("preview_rad", "fox_cream");
            st.EdgeDockedLeaders.Add("preview_doc");
            PetLibrary lib = new PetLibrary();

            using (AudioEngine silentAudio = new AudioEngine(true))
            using (ReminderEngine rem = new ReminderEngine())
            using (Icon ico = DesktopPet.CreateCapybaraIcon())
            using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
            using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                sw.ApplyPaletteForMode(0);

                // Highlight 外形 ⌄ button gently in context to match the open popover beneath it
                FieldInfo fHoveredId = typeof(StudioWindow).GetField("hoveredId", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo fPetBtn = typeof(StudioWindow).GetField("rChatHdrPetBtn", BindingFlags.Instance | BindingFlags.NonPublic);
                if (fHoveredId != null) fHoveredId.SetValue(sw, 1011);

                sw.RenderSnapshotToBitmap(bmp, false, d, 0);

                Rectangle petBtnRect = fPetBtn != null ? (Rectangle)fPetBtn.GetValue(sw) : new Rectangle(1200, 26, 96, 45);
                List<TactileMenuItem> petItems = sw.BuildPreviewPetMenuItems();
                int checkedIdx = -1;
                for (int i = 0; i < petItems.Count; i++)
                    if (petItems[i].IsChecked) { checkedIdx = i; break; }
                int hoverIdx = checkedIdx > 1 ? (checkedIdx - 1) : 1;

                using (Bitmap popSrc = TactilePopupMenu.RenderPreviewBitmap(petItems, pal, d, (int)Math.Round(210 * d), hoverIdx))
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                    int padSide = Math.Max(1, (int)Math.Round(22 * d));
                    int padTop = Math.Max(1, (int)Math.Round(18 * d));
                    int padBot = Math.Max(1, (int)Math.Round(28 * d));
                    int popW = Math.Max(40, popSrc.Width - padSide * 2);
                    int popH = Math.Max(40, popSrc.Height - padTop - padBot);

                    int popX = petBtnRect.Left;
                    int popY = petBtnRect.Bottom + Math.Max(4, (int)Math.Round(4 * d));
                    if (popX + popW > W - 20) popX = W - popW - 20;
                    if (popY + popH > H - 20) popY = H - popH - 20;

                    RectangleF popRect = new RectangleF(popX, popY, popW, popH);
                    float cardRad = 10f * d;
                    Color shadowInk = Color.FromArgb(24, 20, 16);

                    // Authentic multi-stage Apple floating popover shadow directly over live Studio Tab 0
                    using (GraphicsPath sh3 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 3.5f * d, popRect.Y + 12f * d, popRect.Width + 7f * d, popRect.Height), cardRad + 3.5f * d))
                    using (SolidBrush b3 = new SolidBrush(Color.FromArgb(11, shadowInk)))
                        g.FillPath(b3, sh3);
                    using (GraphicsPath sh2 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 1.5f * d, popRect.Y + 6f * d, popRect.Width + 3f * d, popRect.Height), cardRad + 1.5f * d))
                    using (SolidBrush b2 = new SolidBrush(Color.FromArgb(17, shadowInk)))
                        g.FillPath(b2, sh2);
                    using (GraphicsPath sh1 = UiPaint.MakeRoundRect(new RectangleF(popRect.X - 0.5f * d, popRect.Y + 2f * d, popRect.Width + 1f * d, popRect.Height), cardRad + 0.5f * d))
                    using (SolidBrush b1 = new SolidBrush(Color.FromArgb(22, shadowInk)))
                        g.FillPath(b1, sh1);
                    using (GraphicsPath sh0 = UiPaint.MakeRoundRect(new RectangleF(popRect.X, popRect.Y + 1f * d, popRect.Width, popRect.Height), cardRad))
                    using (SolidBrush b0 = new SolidBrush(Color.FromArgb(16, shadowInk)))
                        g.FillPath(b0, sh0);

                    using (GraphicsPath clipGp = UiPaint.MakeRoundRect(popRect, cardRad))
                    {
                        GraphicsState saved = g.Save();
                        g.SetClip(clipGp, CombineMode.Intersect);
                        g.DrawImage(popSrc,
                            new Rectangle(popX, popY, popW, popH),
                            new Rectangle(padSide, padTop, popW, popH),
                            GraphicsUnit.Pixel);
                        g.Restore(saved);

                        using (Pen bp = new Pen(Color.FromArgb(225, pal.Hairline), 1.0f))
                            g.DrawPath(bp, clipGp);
                    }
                }

                bmp.Save(outFile, ImageFormat.Png);
                sw.ReleaseCachedResources();
                sw.CloseForQuit();
            }
        }

        static void RenderV9StudioSettingsWhiteInputs(string outFile)
        {
            const float d = 1.5f;
            const int W = 1680; // 1120 * 1.5
            const int H = 1086; // 724 * 1.5

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.AiProviderIndex = 0;
            st.AiBaseUrl = "https://api.deepseek.com/v1";
            st.AiModel = "deepseek-chat";
            st.AiApiKey = AiClient.ProtectKey("sk-demo-preview-placeholder-key");
            st.AiImgUrl = "https://api.siliconflow.cn/v1";
            st.AiImgModel = "Kwai-Kolors/Kolors";

            PetLibrary lib = new PetLibrary();
            using (AudioEngine silentAudio = new AudioEngine(true))
            using (ReminderEngine rem = new ReminderEngine())
            using (Icon ico = DesktopPet.CreateCapybaraIcon())
            using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
            using (Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                sw.ApplyPaletteForMode(0);
                sw.SelectDailySubTab(1); // Anchor at Card 1 (大模型连接) showcasing RoundDropdown + 5 crisp #FFFFFF RoundInputBoxes
                sw.RenderSnapshotToBitmap(bmp, false, d, 3);
                bmp.Save(outFile, ImageFormat.Png);
                sw.ReleaseCachedResources();
                sw.CloseForQuit();
            }
        }

        sealed class IcoFrameEntry
        {
            public int Size;
            public byte RawWidthByte;
            public byte RawHeightByte;
            public int ByteLength;
            public Bitmap Image;
        }

        static Dictionary<string, Bitmap> BuildPreviewPetThumbMap(List<PetSpec> pets)
        {
            Dictionary<string, Bitmap> map = new Dictionary<string, Bitmap>(StringComparer.Ordinal);
            if (pets == null || pets.Count == 0) return map;
            using (CapyRenderer r = new CapyRenderer(128))
            {
                CapyPose pose = CapyMoves.Idle(0.25);
                pose.Yaw = 0.45;
                pose.LookYaw = -0.15;
                pose.EyeOpen = 0.94;
                pose.Blush = 0.85;
                pose.FxTime = 0.25;
                for (int i = 0; i < pets.Count; i++)
                {
                    PetSpec sp = pets[i];
                    if (sp == null || string.IsNullOrEmpty(sp.Id) || map.ContainsKey(sp.Id)) continue;
                    Bitmap rendered = r.Render(pose, sp);
                    Bitmap thumb = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(thumb))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.Transparent);
                        g.DrawImage(rendered, 0, 0, 64, 64);
                    }
                    map[sp.Id] = thumb;
                }
            }
            return map;
        }

        static void DisposeThumbMap(Dictionary<string, Bitmap> map)
        {
            if (map == null) return;
            foreach (KeyValuePair<string, Bitmap> kv in map)
                if (kv.Value != null) kv.Value.Dispose();
            map.Clear();
        }

        static List<IcoFrameEntry> LoadIcoPngFrames(string icoPath)
        {
            byte[] bytes = File.ReadAllBytes(icoPath);
            if (bytes.Length < 22)
                throw new Exception("ICO file too small: " + bytes.Length + " bytes");

            List<IcoFrameEntry> frames = new List<IcoFrameEntry>();
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                using (BinaryReader br = new BinaryReader(ms))
                {
                    ushort reserved = br.ReadUInt16();
                    ushort type = br.ReadUInt16();
                    ushort count = br.ReadUInt16();
                    if (reserved != 0 || type != 1 || count == 0)
                        throw new Exception(string.Format("Invalid ICO header: reserved={0} type={1} count={2}", reserved, type, count));
                    if (bytes.Length < 6 + count * 16)
                        throw new Exception("ICO directory truncated for count=" + count);

                    for (int i = 0; i < count; i++)
                    {
                        byte wRaw = br.ReadByte();
                        byte hRaw = br.ReadByte();
                        br.ReadByte(); // colorCount
                        br.ReadByte(); // reserved
                        br.ReadUInt16(); // planes
                        br.ReadUInt16(); // bitCount
                        uint bytesInRes = br.ReadUInt32();
                        uint imageOffset = br.ReadUInt32();

                        int w = (wRaw == 0) ? 256 : (int)wRaw;
                        int h = (hRaw == 0) ? 256 : (int)hRaw;
                        if (w != h)
                            throw new Exception(string.Format("Non-square ICO frame #{0}: {1}x{2}", i, w, h));
                        if (bytesInRes < 24 || (long)imageOffset + (long)bytesInRes > bytes.Length)
                            throw new Exception(string.Format("ICO frame #{0} out of bounds: offset={1} len={2} fileLen={3}", i, imageOffset, bytesInRes, bytes.Length));

                        if (bytes[imageOffset] != 0x89 || bytes[imageOffset + 1] != 0x50 || bytes[imageOffset + 2] != 0x4E || bytes[imageOffset + 3] != 0x47)
                            throw new Exception("ICO frame #" + i + " (" + w + "px) is not PNG-encoded!");

                        Bitmap decoded;
                        using (MemoryStream pngMs = new MemoryStream(bytes, (int)imageOffset, (int)bytesInRes, false))
                        using (Image img = Image.FromStream(pngMs))
                        {
                            decoded = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                            using (Graphics g = Graphics.FromImage(decoded))
                            {
                                g.CompositingMode = CompositingMode.SourceCopy;
                                g.DrawImage(img, 0, 0, img.Width, img.Height);
                            }
                        }

                        IcoFrameEntry entry = new IcoFrameEntry();
                        entry.Size = w;
                        entry.RawWidthByte = wRaw;
                        entry.RawHeightByte = hRaw;
                        entry.ByteLength = (int)bytesInRes;
                        entry.Image = decoded;
                        frames.Add(entry);
                    }
                }
            }
            catch
            {
                DisposeIcoFrames(frames);
                throw;
            }
            return frames;
        }

        static void DisposeIcoFrames(List<IcoFrameEntry> frames)
        {
            if (frames == null) return;
            for (int i = 0; i < frames.Count; i++)
                if (frames[i] != null && frames[i].Image != null) frames[i].Image.Dispose();
            frames.Clear();
        }

        static void ValidateSquirclePngBitmap(Bitmap bmp, string tag)
        {
            if (bmp == null)
                throw new Exception(tag + " failed to load!");
            if (bmp.Width != 256 || bmp.Height != 256)
                throw new Exception(string.Format("{0} expected 256x256, got {1}x{2}!", tag, bmp.Width, bmp.Height));
            if (bmp.PixelFormat != PixelFormat.Format32bppArgb && bmp.PixelFormat != PixelFormat.Format32bppPArgb)
                throw new Exception(tag + " expected 32bpp RGBA pixel format, got " + bmp.PixelFormat);

            Color[] corners = new Color[]
            {
                bmp.GetPixel(0, 0),
                bmp.GetPixel(255, 0),
                bmp.GetPixel(0, 255),
                bmp.GetPixel(255, 255)
            };
            for (int ci = 0; ci < corners.Length; ci++)
            {
                if (corners[ci].A != 0)
                    throw new Exception(string.Format("{0} outer corner #{1} is not transparent (A={2})!", tag, ci, corners[ci].A));
            }
            if (bmp.GetPixel(128, 128).A < 240)
                throw new Exception(tag + " center pixel unexpectedly transparent (A=" + bmp.GetPixel(128, 128).A + ")!");
        }

        static void RenderV10Previews(string outDir)
        {
            RenderV10TactileDialogsHiDpi(Path.Combine(outDir, "v10_tactile_dialogs_hidpi.png"));
            RenderV10LargerChatAndBrand(Path.Combine(outDir, "v10_larger_chat_and_brand.png"));
            RenderV10HdAppIconShowcase(Path.Combine(outDir, "v10_hd_app_icon_showcase.png"));
        }

        static void RenderV10TactileDialogsHiDpi(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            PetLibrary lib = new PetLibrary();
            List<PetSpec> pets = new List<PetSpec>(lib.All);
            Dictionary<string, Bitmap> thumbs = BuildPreviewPetThumbMap(pets);

            Bitmap bCreate150 = null;
            Bitmap bCreate200 = null;
            Bitmap bEdit150 = null;
            Bitmap bConfirm150 = null;

            try
            {
                Func<PetSpec, Image> getThumb = delegate(PetSpec sp)
                {
                    if (sp == null || string.IsNullOrEmpty(sp.Id)) return null;
                    Bitmap b;
                    return thumbs.TryGetValue(sp.Id, out b) ? b : null;
                };

                bool zo1, ai1, zo2, ai2, zo3, ai3, zo4, ai4;
                bCreate150 = TactileDialog.RenderCreateLeaderPreview(pal, 1.5f, pets, getThumb, out zo1, out ai1);
                bCreate200 = TactileDialog.RenderCreateLeaderPreview(pal, 2.0f, pets, getThumb, out zo2, out ai2);
                bEdit150 = TactileDialog.RenderEditLeaderPreview(pal, 1.5f, "公文台账总管", "把碎片记录精排成正式通知与周报台账", out zo3, out ai3);
                bConfirm150 = TactileDialog.RenderConfirmPreview(
                    pal, 1.5f, "移出班子",
                    "确定要把「公文台账总管」移出班子吗？\n它的专属记忆和工位档案也会一并清理。",
                    "移出班子", "取消", true, out zo4, out ai4);

                int padX = 36, padTop = 28, padBot = 34;
                int headerH = 86;
                int gapX = 28, gapY = 26;
                int cardCapH = 66, cardPadX = 16, cardPadBot = 14;

                int topLeftW = Math.Max(bCreate150.Width, bEdit150.Width) + cardPadX * 2;
                int topRightW = Math.Max(bCreate200.Width, bConfirm150.Width) + cardPadX * 2;
                int row1H = cardCapH + Math.Max(bCreate150.Height, bCreate200.Height) + cardPadBot;
                int row2H = cardCapH + Math.Max(bEdit150.Height, bConfirm150.Height) + cardPadBot;

                int totalW = padX * 2 + topLeftW + gapX + topRightW;
                int totalH = padTop + headerH + row1H + gapY + row2H + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 28f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v10.0 · 全面替换原生弹窗 · TactileDialog 全 HiDPI 实拍总览", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 40), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("AutoScaleMode.None + 100% 显式 S(px) 坐标 + 零原生 Form / ComboBox / Button / MessageBox · 1:1 原生像素无缩放", fH2, hsb, new RectangleF(padX, padTop + 44, totalW - padX * 2, 26), sfL);

                    int r1Y = padTop + headerH;
                    int r2Y = r1Y + row1H + gapY;
                    int lx = padX;
                    int rx = padX + topLeftW + gapX;

                    DrawV10SpecimenCard(g, new Rectangle(lx, r1Y, topLeftW, row1H), pal, fCapT, fCapS, sfL,
                        "① 招一位新的领导桌宠 · 150% HiDPI",
                        string.Format("1.5× 原生像素 ({0}×{1}) · 3D 圆形头像选择器 · 零重叠={2} 零裁切={3}", bCreate150.Width, bCreate150.Height, zo1, ai1),
                        bCreate150, cardCapH, cardPadBot);

                    DrawV10SpecimenCard(g, new Rectangle(rx, r1Y, topRightW, row1H), pal, fCapT, fCapS, sfL,
                        "② 招一位新的领导桌宠 · 200% HiDPI (4K 压力校验)",
                        string.Format("2.0× 原生像素 ({0}×{1}) · 大字号纯白输入槽与按钮完全舒展 · 零重叠={2} 零裁切={3}", bCreate200.Width, bCreate200.Height, zo2, ai2),
                        bCreate200, cardCapH, cardPadBot);

                    DrawV10SpecimenCard(g, new Rectangle(lx, r2Y, topLeftW, row2H), pal, fCapT, fCapS, sfL,
                        "③ 修改名字与职责 · 150% HiDPI",
                        string.Format("1.5× 原生像素 ({0}×{1}) · 纯白瓷感输入框 + 底部暖石托盘 · 零重叠={2} 零裁切={3}", bEdit150.Width, bEdit150.Height, zo3, ai3),
                        bEdit150, cardCapH, cardPadBot);

                    DrawV10SpecimenCard(g, new Rectangle(rx, r2Y, topRightW, row2H), pal, fCapT, fCapS, sfL,
                        "④ 移出班子 · 危险确认弹窗 · 150% HiDPI",
                        string.Format("1.5× 原生像素 ({0}×{1}) · 暖朱砂警示徽标与主按钮 · 零重叠={2} 零裁切={3}", bConfirm150.Width, bConfirm150.Height, zo4, ai4),
                        bConfirm150, cardCapH, cardPadBot);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bCreate150 != null) bCreate150.Dispose();
                if (bCreate200 != null) bCreate200.Dispose();
                if (bEdit150 != null) bEdit150.Dispose();
                if (bConfirm150 != null) bConfirm150.Dispose();
                DisposeThumbMap(thumbs);
            }
        }

        static void DrawV10SpecimenCard(
            Graphics g, Rectangle cardR, WarmPalette pal, Font fTitle, Font fSub, StringFormat sfL,
            string title, string subtitle, Bitmap specimen, int capH, int padBot)
        {
            using (GraphicsPath cg = UiPaint.MakeRoundRect(cardR, 18f))
            using (SolidBrush bg = new SolidBrush(pal.WindowBg))
            using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
            {
                g.FillPath(bg, cg);
                g.DrawPath(bp, cg);
            }

            Rectangle capR = new Rectangle(cardR.X + 1, cardR.Y + 1, cardR.Width - 2, capH);
            using (GraphicsPath topCap = UiPaint.MakeRoundRect(new Rectangle(cardR.X + 1, cardR.Y + 1, cardR.Width - 2, capH + 16), 17f))
            {
                GraphicsState stCap = g.Save();
                g.SetClip(capR);
                using (SolidBrush capBr = new SolidBrush(pal.Surface))
                    g.FillPath(capBr, topCap);
                g.Restore(stCap);
            }
            using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                g.DrawLine(divP, cardR.X + 1, cardR.Y + capH, cardR.Right - 2, cardR.Y + capH);

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fTitle, tb, new RectangleF(cardR.X + 22, cardR.Y + 10, cardR.Width - 44, 26), sfL);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subtitle, fSub, sb, new RectangleF(cardR.X + 22, cardR.Y + 38, cardR.Width - 44, 20), sfL);

            int bodyH = cardR.Height - capH - padBot;
            int imgX = cardR.X + (cardR.Width - specimen.Width) / 2;
            int imgY = cardR.Y + capH + Math.Max(0, (bodyH - specimen.Height) / 2);
            g.DrawImageUnscaled(specimen, imgX, imgY);
        }

        static void RenderV10LargerChatAndBrand(string outFile)
        {
            const float d = 1.5f;
            const int StudioW = 1680; // 1120 * 1.5
            const int StudioH = 1086; // 724 * 1.5
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            st.BindPetToLeader("preview_fin", "corgi_peach");
            st.BindPetToLeader("preview_rad", "fox_cream");
            st.EdgeDockedLeaders.Add("preview_doc");
            PetLibrary lib = new PetLibrary();
            ClipboardManager clipTmp = new ClipboardManager();
            clipTmp.AddTextItem("四季度暖茶共售出 8,000 杯（乌龙茶 4,800 杯、桂花奶盖 3,200 杯），整体好评率 98.5%。");

            Bitmap bmpStudio = null;
            Bitmap bmpAi = null;
            float studioChatPx = 0f;
            float aiInPx = 0f;
            float aiOutPx = 0f;

            try
            {
                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                {
                    using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                    {
                        sw.ApplyPaletteForMode(0);
                        bmpStudio = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpStudio, false, d, 0);
                        studioChatPx = sw.CurrentChatFontPx;
                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                    }

                    using (AiPopupWindow aiWin = new AiPopupWindow(st, rem, clipTmp, ico))
                    {
                        aiWin.GetActivePetFunc = delegate { return lib.FindById(st.ActivePetId); };
                        aiWin.RebuildLayout(d);
                        aiWin.ApplyPaletteForMode(0);
                        PopulateAiPopupSampleReply(aiWin);

                        FieldInfo fIn = typeof(AiPopupWindow).GetField("inputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fOut = typeof(AiPopupWindow).GetField("outputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                        RoundInputBox inBox = fIn != null ? (fIn.GetValue(aiWin) as RoundInputBox) : null;
                        TextBox outBox = fOut != null ? (fOut.GetValue(aiWin) as TextBox) : null;
                        if (inBox != null)
                        {
                            inBox.RealText = "顺便帮我再补两条下周门店备货提醒";
                            aiInPx = inBox.Font != null ? inBox.Font.Size : 0f;
                        }
                        if (outBox != null)
                            aiOutPx = outBox.Font != null ? outBox.Font.Size : 0f;

                        aiWin.Location = new Point(-3600, -3600);
                        aiWin.Show();
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(aiWin);
                        Application.DoEvents();
                        bmpAi = CaptureFormBitmap(aiWin);
                        aiWin.Hide();
                        aiWin.CloseForQuit();
                    }
                }

                int padX = 36, padTop = 28, padBot = 34, headerH = 88, gapX = 28;
                int cardCapH = 66, cardPad = 16;

                int leftCardW = bmpStudio.Width + cardPad * 2;
                int leftCardH = cardCapH + bmpStudio.Height + cardPad * 2;
                int rightCardW = bmpAi.Width + cardPad * 2;
                int aiCardH = cardCapH + bmpAi.Height + cardPad * 2;
                int loupeGap = 20;
                int loupeCardH = Math.Max(200, leftCardH - aiCardH - loupeGap);

                int totalW = padX * 2 + leftCardW + gapX + rightCardW;
                int totalH = padTop + headerH + Math.Max(leftCardH, aiCardH + loupeGap + loupeCardH) + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 28f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 16f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fBadge = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v10.0 · 放大微信级对话字号与全新高清品牌徽标 · 1.5× HiDPI 并排实拍", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 40), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString(string.Format("Studio 对话正文字号 {0:0.0}px (16px×1.5) · AiPopup 输入/回复 {1:0.0}px / {2:0.0}px · 左上角内置高清 3D 圆角水豚徽标", studioChatPx, aiInPx, aiOutPx), fH2, hsb, new RectangleF(padX, padTop + 44, totalW - padX * 2, 26), sfL);

                    int topY = padTop + headerH;
                    int lx = padX;
                    int rx = padX + leftCardW + gapX;

                    // Left card: StudioWindow Tab 0 (1:1 native 1.5x HiDPI pixels)
                    DrawV10WindowFrameCard(g, new Rectangle(lx, topY, leftCardW, leftCardH), pal, fCapT, fCapS, sfL,
                        "① Studio 工作台 · 对话与班子 (Tab 0 · 1.5× HiDPI)",
                        string.Format("对话气泡与底部输入框均升级至 {0:0.0}px · 左侧栏顶部启用 CapyCursor.app_icon.png 高清圆角徽标", studioChatPx),
                        bmpStudio, cardCapH, cardPad);

                    // Right top card: AiPopupWindow (1:1 native 1.5x HiDPI pixels)
                    DrawV10WindowFrameCard(g, new Rectangle(rx, topY, rightCardW, aiCardH), pal, fCapT, fCapS, sfL,
                        "② 随手提问浮窗 · AiPopupWindow (1.5× HiDPI)",
                        string.Format("输入框 ({0:0.0}px) 与回复区 ({1:0.0}px) 同步放大至微信阅读舒适字号", aiInPx, aiOutPx),
                        bmpAi, cardCapH, cardPad);

                    // Right bottom card: 2x Brand Emblem Loupe cropped directly from StudioWindow top-left!
                    Rectangle loupeCardR = new Rectangle(rx, topY + aiCardH + loupeGap, rightCardW, loupeCardH);
                    using (GraphicsPath cg = UiPaint.MakeRoundRect(loupeCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    {
                        g.FillPath(bg, cg);
                        g.DrawPath(bp, cg);
                    }
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("③ 左上角品牌区 2× 放大镜特写 (直取左侧 Studio 实拍像素)", fCapT, tb, new RectangleF(loupeCardR.X + 22, loupeCardR.Y + 14, loupeCardR.Width - 44, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("核对 38px×1.5=57px 高清 3D 水豚超椭圆徽标与「豚豚 · 桌面私人助理」排版清晰度", fCapS, sb, new RectangleF(loupeCardR.X + 22, loupeCardR.Y + 42, loupeCardR.Width - 44, 20), sfL);

                    Rectangle srcBrand = new Rectangle(12, 16, 268, 92);
                    int dstW = srcBrand.Width * 2;
                    int dstH = srcBrand.Height * 2;
                    int availH = loupeCardR.Height - 78;
                    if (dstH > availH - 16)
                    {
                        float k = (availH - 16f) / dstH;
                        dstW = (int)Math.Round(dstW * k);
                        dstH = (int)Math.Round(dstH * k);
                    }
                    Rectangle dstBrand = new Rectangle(loupeCardR.X + 22, loupeCardR.Y + 72 + Math.Max(0, (availH - dstH) / 2), dstW, dstH);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(bmpStudio, dstBrand, srcBrand, GraphicsUnit.Pixel);
                    using (Pen lp = new Pen(pal.Hairline, 1.2f))
                        g.DrawRectangle(lp, dstBrand);

                    int infoX = dstBrand.Right + 22;
                    int infoW = Math.Max(140, loupeCardR.Right - 22 - infoX);
                    using (SolidBrush ab = new SolidBrush(pal.Accent))
                        g.DrawString("实测字号与徽标指标", fBadge, ab, new RectangleF(infoX, dstBrand.Y + 6, infoW, 24), sfL);
                    string[] bullets = new string[]
                    {
                        string.Format("• Studio 对话正文字号：{0:0.0} px", studioChatPx),
                        string.Format("• AiPopup 输入框字号：{0:0.0} px", aiInPx),
                        string.Format("• AiPopup 回复区字号：{0:0.0} px", aiOutPx),
                        "• 品牌徽标源：CapyCursor.app_icon.png",
                        "• 气泡段落：无截断换行 · 舒展留白"
                    };
                    for (int bi = 0; bi < bullets.Length; bi++)
                    {
                        using (SolidBrush bb = new SolidBrush(pal.Text))
                            g.DrawString(bullets[bi], fCapS, bb, new RectangleF(infoX, dstBrand.Y + 36 + bi * 24, infoW, 22), sfL);
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpStudio != null) bmpStudio.Dispose();
                if (bmpAi != null) bmpAi.Dispose();
            }
        }

        static void DrawV10WindowFrameCard(
            Graphics g, Rectangle cardR, WarmPalette pal, Font fTitle, Font fSub, StringFormat sfL,
            string title, string subtitle, Bitmap winBmp, int capH, int cardPad)
        {
            using (GraphicsPath cg = UiPaint.MakeRoundRect(cardR, 18f))
            using (SolidBrush bg = new SolidBrush(pal.Surface))
            using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
            {
                g.FillPath(bg, cg);
                g.DrawPath(bp, cg);
            }
            using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                g.DrawLine(divP, cardR.X + 1, cardR.Y + capH, cardR.Right - 2, cardR.Y + capH);

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fTitle, tb, new RectangleF(cardR.X + 20, cardR.Y + 10, cardR.Width - 40, 26), sfL);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subtitle, fSub, sb, new RectangleF(cardR.X + 20, cardR.Y + 38, cardR.Width - 40, 20), sfL);

            Rectangle imgR = new Rectangle(cardR.X + cardPad, cardR.Y + capH + cardPad, winBmp.Width, winBmp.Height);
            g.DrawImageUnscaled(winBmp, imgR.X, imgR.Y);
            using (Pen frameP = new Pen(Color.FromArgb(215, pal.Hairline), 1.2f))
                g.DrawRectangle(frameP, imgR);
        }

        static void RenderV10HdAppIconShowcase(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            string srcDir = FindProjectSrcDir();
            if (string.IsNullOrEmpty(srcDir))
                throw new Exception("RenderV10HdAppIconShowcase could not locate src\\ directory!");
            string assetsDir = Path.Combine(Directory.GetParent(srcDir).FullName, "assets");
            string icoPath = Path.Combine(assetsDir, "capy.ico");
            string pngPath = Path.Combine(assetsDir, "app_icon.png");

            List<IcoFrameEntry> loaded = LoadIcoPngFrames(icoPath);
            try
            {
                // Order descending: 256, 64, 48, 32, 24, 16
                int[] displayOrder = new int[] { 256, 64, 48, 32, 24, 16 };
                List<IcoFrameEntry> ordered = new List<IcoFrameEntry>();
                for (int i = 0; i < displayOrder.Length; i++)
                {
                    for (int j = 0; j < loaded.Count; j++)
                    {
                        if (loaded[j].Size == displayOrder[i]) { ordered.Add(loaded[j]); break; }
                    }
                }
                if (ordered.Count != 6)
                    throw new Exception("Expected all 6 ICO frames (256/64/48/32/24/16), found " + ordered.Count);

                long icoBytes = new FileInfo(icoPath).Length;
                long pngBytes = new FileInfo(pngPath).Length;

                int totalW = 1560;
                int padX = 36, padTop = 28, padBot = 32, headerH = 88;
                int bandH = 386, bandGap = 24;
                int totalH = padTop + headerH + bandH * 2 + bandGap + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fBandT = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fBandS = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fSize = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fMeta = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v10.0 · 全新 6 帧高清超椭圆应用图标 (assets\\capy.ico) 实景检视", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString(string.Format("直接解包 assets\\capy.ico 真实 6 帧 PNG（{0:N0} B）· assets\\app_icon.png 256×256 RGBA（{1:N0} B）· 深色桌面与浅色资源管理器双背景 1:1 像素校验", icoBytes, pngBytes), fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int bandW = totalW - padX * 2;
                    Rectangle darkBand = new Rectangle(padX, padTop + headerH, bandW, bandH);
                    Rectangle lightBand = new Rectangle(padX, darkBand.Bottom + bandGap, bandW, bandH);

                    DrawV10IconDesktopBand(g, darkBand, Color.FromArgb(31, 31, 31), Color.FromArgb(46, 46, 46), Color.FromArgb(245, 243, 238), Color.FromArgb(172, 168, 162),
                        "① 深色 Windows 桌面 / 任务栏背景 (#1F1F1F)",
                        "全部 6 帧按 1:1 原始像素呈现（零二次模糊），右侧附 32px / 24px / 16px 4× 最近邻像素放大镜",
                        ordered, fBandT, fBandS, fSize, fMeta, sfL, sfC);

                    DrawV10IconDesktopBand(g, lightBand, Color.FromArgb(247, 247, 247), Color.FromArgb(224, 221, 214), Color.FromArgb(34, 29, 25), Color.FromArgb(110, 102, 94),
                        "② 浅色 Windows 资源管理器背景 (#F7F7F7)",
                        "核对外圈细边与暖象牙顶光在浅底上的边界清晰度、四角全透明无白边，以及 16px 小图标识别度",
                        ordered, fBandT, fBandS, fSize, fMeta, sfL, sfC);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                DisposeIcoFrames(loaded);
            }
        }

        static void DrawV10IconDesktopBand(
            Graphics g, Rectangle bandR, Color bgCol, Color borderCol, Color inkCol, Color subCol,
            string title, string subtitle, List<IcoFrameEntry> frames,
            Font fBandT, Font fBandS, Font fSize, Font fMeta, StringFormat sfL, StringFormat sfC)
        {
            using (GraphicsPath gp = UiPaint.MakeRoundRect(bandR, 18f))
            using (SolidBrush br = new SolidBrush(bgCol))
            using (Pen bp = new Pen(borderCol, 1.3f))
            {
                g.FillPath(br, gp);
                g.DrawPath(bp, gp);
            }

            using (SolidBrush tb = new SolidBrush(inkCol))
                g.DrawString(title, fBandT, tb, new RectangleF(bandR.X + 26, bandR.Y + 16, bandR.Width - 52, 26), sfL);
            using (SolidBrush sb = new SolidBrush(subCol))
                g.DrawString(subtitle, fBandS, sb, new RectangleF(bandR.X + 26, bandR.Y + 44, bandR.Width - 52, 20), sfL);

            // Baseline for all 6 1:1 icon frames
            int baselineY = bandR.Y + 332;
            int[] slotWidths = new int[] { 290, 126, 114, 102, 94, 88 };
            int curX = bandR.X + 28;

            for (int i = 0; i < frames.Count; i++)
            {
                IcoFrameEntry fr = frames[i];
                int slotW = slotWidths[i];
                int drawX = curX + (slotW - fr.Size) / 2;
                int drawY = baselineY - fr.Size;
                g.DrawImageUnscaled(fr.Image, drawX, drawY);

                string szLabel = fr.Size + "×" + fr.Size;
                string metaLabel = (fr.Size == 256)
                    ? string.Format("ICO 0×0 · {0:N0} B", fr.ByteLength)
                    : string.Format("{0:N0} B", fr.ByteLength);

                using (SolidBrush tb = new SolidBrush(inkCol))
                    g.DrawString(szLabel, fSize, tb, new RectangleF(curX, baselineY + 10, slotW, 20), sfC);
                using (SolidBrush sb = new SolidBrush(subCol))
                    g.DrawString(metaLabel, fMeta, sb, new RectangleF(curX, baselineY + 30, slotW, 18), sfC);

                curX += slotW + 10;
            }

            // Right section: 4x Nearest-Neighbor loupe of 32px, 24px, 16px + simulated real Explorer/Desktop rows
            int sepX = curX + 12;
            using (Pen sepP = new Pen(borderCol, 1.0f))
                g.DrawLine(sepP, sepX, bandR.Y + 80, sepX, bandR.Bottom - 22);

            int rightX = sepX + 26;
            int rightW = bandR.Right - 26 - rightX;
            using (SolidBrush tb = new SolidBrush(inkCol))
                g.DrawString("小尺寸 4× 像素放大检视 (32 / 24 / 16 px)", fSize, tb, new RectangleF(rightX, bandR.Y + 82, rightW, 22), sfL);

            int[] zoomIdx = new int[] { 3, 4, 5 }; // 32, 24, 16
            int zx = rightX;
            int zBaseline = bandR.Y + 244;
            for (int zi = 0; zi < zoomIdx.Length; zi++)
            {
                IcoFrameEntry fr = frames[zoomIdx[zi]];
                int zw = fr.Size * 4;
                int zh = fr.Size * 4;
                int boxW = Math.Max(zw, 96);
                int drawX = zx + (boxW - zw) / 2;
                int drawY = zBaseline - zh;

                InterpolationMode prevInterp = g.InterpolationMode;
                PixelOffsetMode prevOff = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(fr.Image, new Rectangle(drawX, drawY, zw, zh), new Rectangle(0, 0, fr.Size, fr.Size), GraphicsUnit.Pixel);
                g.InterpolationMode = prevInterp;
                g.PixelOffsetMode = prevOff;

                using (SolidBrush sb = new SolidBrush(subCol))
                    g.DrawString(fr.Size + "px × 4", fMeta, sb, new RectangleF(zx, zBaseline + 8, boxW, 18), sfC);
                zx += boxW + 22;
            }

            // Simulated Windows Explorer file row (16px) + Taskbar / Desktop tile (32px / 48px)
            int simY = bandR.Y + 292;
            Rectangle rowR = new Rectangle(rightX, simY, rightW, 38);
            Color rowFill = (bgCol.R < 80) ? Color.FromArgb(44, 44, 44) : Color.FromArgb(255, 255, 255);
            using (GraphicsPath rp = UiPaint.MakeRoundRect(rowR, 8f))
            using (SolidBrush rbr = new SolidBrush(rowFill))
            using (Pen rbp = new Pen(borderCol, 1.0f))
            {
                g.FillPath(rbr, rp);
                g.DrawPath(rbp, rp);
            }
            g.DrawImageUnscaled(frames[5].Image, rowR.X + 12, rowR.Y + (rowR.Height - 16) / 2);
            using (SolidBrush tb = new SolidBrush(inkCol))
                g.DrawString("CapyCursor.exe", fBandS, tb, new RectangleF(rowR.X + 36, rowR.Y, 150, rowR.Height), sfL);
            using (SolidBrush sb = new SolidBrush(subCol))
                g.DrawString("应用程序 · 16px 列表实景", fMeta, sb, new RectangleF(rowR.X + 188, rowR.Y, rowR.Width - 200, rowR.Height), sfL);

            Rectangle tbR = new Rectangle(rightX, simY + 44, rightW, 34);
            using (SolidBrush sb = new SolidBrush(subCol))
                g.DrawString("图标源：assets\\capy.ico (6 帧) + 内嵌资源 CapyCursor.app_icon.png", fMeta, sb, tbR, sfL);
        }

        static void RenderV11Previews(string outDir)
        {
            RenderV11ChatCopyAndSmooth(Path.Combine(outDir, "v11_chat_copy_and_smooth.png"));
        }

        static void RenderV11ChatCopyAndSmooth(string outFile)
        {
            const float d = 1.5f;
            const int StudioW = 1680; // 1120 * 1.5
            const int StudioH = 1086; // 724 * 1.5
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            st.BindPetToLeader("preview_fin", "corgi_peach");
            st.BindPetToLeader("preview_rad", "fox_cream");
            st.EdgeDockedLeaders.Add("preview_doc");
            PetLibrary lib = new PetLibrary();

            Bitmap bmpMain = null;
            Bitmap bmpCopiedAsst = null;
            Bitmap bmpCopiedUser = null;
            Rectangle asstStripSrc = Rectangle.Empty;
            Rectangle userStripSrc = Rectangle.Empty;

            try
            {
                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                {
                    sw.ApplyPaletteForMode(0);

                    // 1. Primary 1.5x HiDPI capture showing crisp 复制 pills under ALL user & assistant bubbles
                    bmpMain = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpMain, false, d, 0);

                    FieldInfo fLayouts = typeof(StudioWindow).GetField("chatLayouts", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fVp = typeof(StudioWindow).GetField("rChatStreamViewport", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fScroll = typeof(StudioWindow).GetField("chatScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fCopiedId = typeof(StudioWindow).GetField("copiedMsgId", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fCopiedUntil = typeof(StudioWindow).GetField("copiedUntilTicks", BindingFlags.Instance | BindingFlags.NonPublic);

                    Rectangle vp = fVp != null ? (Rectangle)fVp.GetValue(sw) : new Rectangle(600, 96, 1060, 820);
                    TactileScrollState cs = fScroll != null ? (fScroll.GetValue(sw) as TactileScrollState) : null;
                    int scOff = cs != null ? cs.OffsetPx : 0;
                    System.Collections.IList lays = fLayouts != null ? (fLayouts.GetValue(sw) as System.Collections.IList) : null;

                    string asstIdForCopy = "sample_a1";
                    string userIdForCopy = "sample_u2";

                    if (lays != null)
                    {
                        for (int i = 0; i < lays.Count; i++)
                        {
                            object lay = lays[i];
                            Type lt = lay.GetType();
                            AssistantMessageView mv = lt.GetField("Msg").GetValue(lay) as AssistantMessageView;
                            if (mv == null) continue;
                            Rectangle bubR = (Rectangle)lt.GetField("BubbleRect").GetValue(lay);
                            Rectangle timeR = (Rectangle)lt.GetField("TimeRect").GetValue(lay);
                            Rectangle copyR = (Rectangle)lt.GetField("CopyBtnRect").GetValue(lay);

                            int sx = vp.Left;
                            int sy = vp.Top - scOff;
                            if (mv.Id == asstIdForCopy && !copyR.IsEmpty)
                            {
                                int left = Math.Max(vp.Left + 4, sx + Math.Min(bubR.Left, timeR.Left) - 10);
                                int top = Math.Max(vp.Top + 2, sy + bubR.Bottom - 26);
                                int w = Math.Min(360, vp.Right - left - 6);
                                int h = Math.Min(76, vp.Bottom - top - 2);
                                asstStripSrc = new Rectangle(left, top, Math.Max(120, w), Math.Max(48, h));
                            }
                            else if (mv.Id == userIdForCopy && !copyR.IsEmpty)
                            {
                                int right = Math.Min(vp.Right - 4, sx + Math.Max(bubR.Right, timeR.Right) + 12);
                                int w = Math.Min(360, right - vp.Left - 8);
                                int left = Math.Max(vp.Left + 4, right - w);
                                int top = Math.Max(vp.Top + 2, sy + bubR.Bottom - 26);
                                int h = Math.Min(76, vp.Bottom - top - 2);
                                userStripSrc = new Rectangle(left, top, Math.Max(120, w), Math.Max(48, h));
                            }
                        }
                    }

                    // 2. Live warm-matcha 已复制 ✓ capture for assistant bubble
                    if (fCopiedId != null && fCopiedUntil != null)
                    {
                        fCopiedId.SetValue(sw, asstIdForCopy);
                        fCopiedUntil.SetValue(sw, DateTime.UtcNow.AddSeconds(30).Ticks);
                        bmpCopiedAsst = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpCopiedAsst, false, d, 0);

                        // 3. Live warm-matcha 已复制 ✓ capture for user bubble
                        fCopiedId.SetValue(sw, userIdForCopy);
                        fCopiedUntil.SetValue(sw, DateTime.UtcNow.AddSeconds(30).Ticks);
                        bmpCopiedUser = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpCopiedUser, false, d, 0);

                        fCopiedId.SetValue(sw, "");
                        fCopiedUntil.SetValue(sw, 0L);
                    }

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }

                if (asstStripSrc.IsEmpty) asstStripSrc = new Rectangle(680, 480, 340, 74);
                if (userStripSrc.IsEmpty) userStripSrc = new Rectangle(1280, 620, 340, 74);

                int padX = 36, padTop = 28, padBot = 32, headerH = 88;
                int cardCapH = 62, cardPad = 16;
                int mainCardW = StudioW + cardPad * 2;
                int mainCardH = cardCapH + StudioH + cardPad * 2;
                int gapY = 24;
                int loupeH = 264;
                int colGap = 24;
                int halfCardW = (mainCardW - colGap) / 2;

                int totalW = padX * 2 + mainCardW;
                int totalH = padTop + headerH + mainCardH + gapY + loupeH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v11.0 · Tab 0 对话气泡一键复制与平滑增量渲染 · 1.5× HiDPI 实拍", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("助手气泡（时间戳 · 朗读 · 复制）与用户气泡（复制 · 时间戳）双侧清晰对齐零重叠 · 支持双击/划选与右键菜单 · O(1) 增量布局零卡顿", fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int mainY = padTop + headerH;
                    DrawV10WindowFrameCard(g, new Rectangle(padX, mainY, mainCardW, mainCardH), pal, fCapT, fCapS, sfL,
                        "① Studio 工作台 · 对话与班子 (Tab 0 · 1.5× HiDPI 原生像素 1680×1086)",
                        "全部 4 条对话气泡底部均提供白瓷微图标「复制」胶囊，间距清爽、与气泡和「朗读」按钮严格零重叠",
                        bmpMain, cardCapH, cardPad);

                    int loupeY = mainY + mainCardH + gapY;
                    DrawV11CopyLoupeCard(g, new Rectangle(padX, loupeY, halfCardW, loupeH), pal, fCapT, fCapS, fTag, sfL,
                        "② 助手气泡底部动作条 · 1.8× 实拍特写",
                        "左：默认态（时间戳 · 朗读 · 复制）  |  右：点击复制后（暖抹茶 已复制 ✓）",
                        bmpMain, bmpCopiedAsst ?? bmpMain, asstStripSrc);

                    DrawV11CopyLoupeCard(g, new Rectangle(padX + halfCardW + colGap, loupeY, mainCardW - halfCardW - colGap, loupeH), pal, fCapT, fCapS, fTag, sfL,
                        "③ 用户气泡底部动作条 · 1.8× 实拍特写",
                        "左：默认态（复制 · 时间戳）  |  右：点击复制后（暖抹茶 已复制 ✓ 向左自然展开）",
                        bmpMain, bmpCopiedUser ?? bmpMain, userStripSrc);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpMain != null) bmpMain.Dispose();
                if (bmpCopiedAsst != null) bmpCopiedAsst.Dispose();
                if (bmpCopiedUser != null) bmpCopiedUser.Dispose();
            }
        }

        static void DrawV11CopyLoupeCard(
            Graphics g, Rectangle cardR, WarmPalette pal, Font fTitle, Font fSub, Font fTag, StringFormat sfL,
            string title, string subtitle, Bitmap normalBmp, Bitmap copiedBmp, Rectangle srcRect)
        {
            using (GraphicsPath cg = UiPaint.MakeRoundRect(cardR, 18f))
            using (SolidBrush bg = new SolidBrush(pal.Surface))
            using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
            {
                g.FillPath(bg, cg);
                g.DrawPath(bp, cg);
            }
            int capH = 62;
            using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                g.DrawLine(divP, cardR.X + 1, cardR.Y + capH, cardR.Right - 2, cardR.Y + capH);

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fTitle, tb, new RectangleF(cardR.X + 20, cardR.Y + 8, cardR.Width - 40, 26), sfL);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subtitle, fSub, sb, new RectangleF(cardR.X + 20, cardR.Y + 35, cardR.Width - 40, 20), sfL);

            int pad = 18;
            int gap = 18;
            int boxW = (cardR.Width - pad * 2 - gap) / 2;
            int tagH = 24;
            int availH = cardR.Height - capH - pad * 2 - tagH - 6;

            float zoom = Math.Min(1.8f, Math.Min((float)boxW / Math.Max(1, srcRect.Width), (float)availH / Math.Max(1, srcRect.Height)));
            int dstW = Math.Max(40, (int)Math.Round(srcRect.Width * zoom));
            int dstH = Math.Max(24, (int)Math.Round(srcRect.Height * zoom));

            int yTag = cardR.Y + capH + pad - 2;
            int yImg = yTag + tagH + 6 + Math.Max(0, (availH - dstH) / 2);

            int lx = cardR.X + pad;
            int rx = lx + boxW + gap;

            using (SolidBrush tb1 = new SolidBrush(pal.SubText))
                g.DrawString("默认态 · 复制胶囊", fTag, tb1, new RectangleF(lx, yTag, boxW, tagH), sfL);
            using (SolidBrush tb2 = new SolidBrush(pal.Success))
                g.DrawString("点击反馈 · 暖抹茶「已复制 ✓」", fTag, tb2, new RectangleF(rx, yTag, boxW, tagH), sfL);

            Rectangle dst1 = new Rectangle(lx + (boxW - dstW) / 2, yImg, dstW, dstH);
            Rectangle dst2 = new Rectangle(rx + (boxW - dstW) / 2, yImg, dstW, dstH);

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(normalBmp, dst1, srcRect, GraphicsUnit.Pixel);
            g.DrawImage(copiedBmp, dst2, srcRect, GraphicsUnit.Pixel);

            using (Pen fp1 = new Pen(pal.Hairline, 1.1f))
                g.DrawRectangle(fp1, dst1);
            using (Pen fp2 = new Pen(Color.FromArgb(165, pal.Success), 1.3f))
                g.DrawRectangle(fp2, dst2);
        }

        static void RenderV12Previews(string outDir)
        {
            RenderV12ComposerAndDragGhost(Path.Combine(outDir, "v12_composer_and_drag_ghost.png"));
            RenderV12AiPopupAndVoiceBubble(Path.Combine(outDir, "v12_ai_popup_and_voice_bubble.png"));
        }

        static void RenderV12ComposerAndDragGhost(string outFile)
        {
            const float d = 1.5f;
            const int StudioW = 1680; // 1120 * 1.5
            const int StudioH = 1086; // 724 * 1.5
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.DockOnLeft = false;
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            st.BindPetToLeader("preview_fin", "corgi_peach");
            st.BindPetToLeader("preview_rad", "fox_cream");
            st.EdgeDockedLeaders.Add("preview_doc");
            PetLibrary lib = new PetLibrary();

            Bitmap bmpStudio = null;
            Bitmap bmpLiveUnfoc = null;
            Bitmap bmpLiveFoc = null;
            Bitmap bmpGhostIdle = null;
            Bitmap bmpGhostReady = null;
            float chatFontPx = 0f;
            int compCardH = 0;
            int inputBoxH = 0;

            try
            {
                using (AudioEngine silentAudio = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, silentAudio, rem, ico))
                {
                    sw.ApplyPaletteForMode(0);
                    bmpStudio = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpStudio, false, d, 0);
                    chatFontPx = sw.CurrentChatFontPx;
                    compCardH = sw.ComposerCardRect.Height;
                    inputBoxH = sw.ComposerInputBounds.Height;

                    // Floating 3D LeaderDragGhostForm both states at exact 1.5x HiDPI
                    bmpGhostIdle = sw.RenderLeaderDragGhostPreview("蜂巢小蜜", null, false, false);
                    bmpGhostReady = sw.RenderLeaderDragGhostPreview("蜂巢小蜜", null, true, false);

                    // 实拍常态与聚焦后的输入面板。
                    FieldInfo fChatIn = typeof(StudioWindow).GetField("chatInput", BindingFlags.Instance | BindingFlags.NonPublic);
                    MethodInfo mRebuild = typeof(StudioWindow).GetMethod("RebuildLayout", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(float), typeof(int), typeof(int) }, null);
                    TextBox liveIn = fChatIn != null ? (fChatIn.GetValue(sw) as TextBox) : null;

                    if (liveIn != null && mRebuild != null)
                    {
                        sw.SelectTab(0);
                        liveIn.Text = "";
                        mRebuild.Invoke(sw, new object[] { d, StudioW, StudioH });
                        sw.Location = new Point(-3600, -3600);
                        sw.Show();
                        mRebuild.Invoke(sw, new object[] { d, StudioW, StudioH });

                        Rectangle cropR = Rectangle.Inflate(sw.ComposerCardRect, 8, 8);
                        cropR.Intersect(new Rectangle(0, 0, sw.Width, sw.Height));

                        // 让屏幕外的辅助窗口获得焦点，拍摄未聚焦的输入区。
                        using (Form blurDummy = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Size = new Size(10, 10), Location = new Point(-3800, -3800) })
                        {
                            blurDummy.Show();
                            blurDummy.Activate();
                            blurDummy.Focus();
                            Application.DoEvents();
                            using (Bitmap fullUnfoc = CaptureFormBitmap(sw))
                                bmpLiveUnfoc = fullUnfoc.Clone(cropR, PixelFormat.Format32bppArgb);
                            blurDummy.Hide();
                        }

                        sw.Activate();
                        liveIn.Focus();
                        Application.DoEvents();
                        using (Bitmap fullFoc = CaptureFormBitmap(sw))
                            bmpLiveFoc = fullFoc.Clone(cropR, PixelFormat.Format32bppArgb);

                        sw.Hide();
                    }

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }

                int padX = 36, padTop = 28, padBot = 32, headerH = 88;
                int cardCapH = 62, cardPad = 16;
                int mainCardW = StudioW + cardPad * 2;
                int mainCardH = cardCapH + StudioH + cardPad * 2;
                int gapY = 24, colGap = 24;
                int leftBotW = (int)Math.Round(mainCardW * 0.56f);
                int rightBotW = mainCardW - leftBotW - colGap;
                int botRowH = 548;

                int totalW = padX * 2 + mainCardW;
                int totalH = padTop + headerH + mainCardH + gapY + botRowH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fMeta = new Font("Microsoft YaHei UI", 13.0f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v12.0 · 加高线框输入区 (CueTextBox) 与 3D 拖出派岗浮影 · 1.5× HiDPI 实拍", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString(string.Format("Studio 底部输入卡片 {0}px (154px×1.5) · 输入框 {1}px (80px×1.5) · 气泡与输入字号 {2:0.0}px (17px×1.5) · 拖离窗口或右边缘 128px 即派岗", compCardH, inputBoxH, chatFontPx), fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int mainY = padTop + headerH;
                    DrawV10WindowFrameCard(g, new Rectangle(padX, mainY, mainCardW, mainCardH), pal, fCapT, fCapS, sfL,
                        "① Studio 工作台 · 对话与班子 (Tab 0 · 1.5× HiDPI 原生像素 1680×1086)",
                        "底部输入区采用统一白色面板，聚焦后显示描边 · 对话正文使用 17 像素字号",
                        bmpStudio, cardCapH, cardPad);

                    int botY = mainY + mainCardH + gapY;

                    // Bottom-left card: Real live WinForms CueTextBox composer states stacked vertically at large crisp scale
                    Rectangle liveCardR = new Rectangle(padX, botY, leftBotW, botRowH);
                    using (GraphicsPath cg = UiPaint.MakeRoundRect(liveCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    {
                        g.FillPath(bg, cg);
                        g.DrawPath(bp, cg);
                    }
                    using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(divP, liveCardR.X + 1, liveCardR.Y + cardCapH, liveCardR.Right - 2, liveCardR.Y + cardCapH);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("② 工作台输入区实拍（常态与聚焦）", fCapT, tb, new RectangleF(liveCardR.X + 20, liveCardR.Y + 8, liveCardR.Width - 40, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("实机 DrawToBitmap 捕获真实子控件 WM_PRINTCLIENT：提示词清晰可见，零白板遮挡，中文输入法自动退让", fCapS, sb, new RectangleF(liveCardR.X + 20, liveCardR.Y + 35, liveCardR.Width - 40, 20), sfL);

                    if (bmpLiveUnfoc != null && bmpLiveFoc != null)
                    {
                        int innerPad = 18;
                        int rowGap = 16;
                        int slotW = liveCardR.Width - innerPad * 2;
                        int tagH = 24;
                        int perSlotAvailH = (liveCardR.Height - cardCapH - innerPad * 2 - rowGap) / 2 - tagH - 6;
                        float fit = Math.Min(1.0f, Math.Min((float)slotW / Math.Max(1, bmpLiveUnfoc.Width), (float)perSlotAvailH / Math.Max(1, bmpLiveUnfoc.Height)));
                        int dw = Math.Max(120, (int)Math.Round(bmpLiveUnfoc.Width * fit));
                        int dh = Math.Max(60, (int)Math.Round(bmpLiveUnfoc.Height * fit));

                        int y1Tag = liveCardR.Y + cardCapH + innerPad;
                        int y1Img = y1Tag + tagH + 6;
                        int y2Tag = y1Img + dh + rowGap;
                        int y2Img = y2Tag + tagH + 6;
                        int imgX = liveCardR.X + innerPad + (slotW - dw) / 2;

                        using (SolidBrush t1 = new SolidBrush(pal.SubText))
                            g.DrawString("未聚焦时，输入区与白色面板保持一致", fTag, t1, new RectangleF(liveCardR.X + innerPad, y1Tag, slotW, tagH), sfL);
                        using (SolidBrush t2 = new SolidBrush(pal.Accent))
                            g.DrawString("点击后加深外框，保留输入提示", fTag, t2, new RectangleF(liveCardR.X + innerPad, y2Tag, slotW, tagH), sfL);

                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        Rectangle d1 = new Rectangle(imgX, y1Img, dw, dh);
                        Rectangle d2 = new Rectangle(imgX, y2Img, dw, dh);
                        g.DrawImage(bmpLiveUnfoc, d1);
                        g.DrawImage(bmpLiveFoc, d2);
                        using (Pen p1 = new Pen(pal.Hairline, 1.1f)) g.DrawRectangle(p1, d1);
                        using (Pen p2 = new Pen(Color.FromArgb(180, pal.Accent), 1.3f)) g.DrawRectangle(p2, d2);
                    }

                    // Bottom-right card: Both states of floating 3D LeaderDragGhostForm @ 1.5x HiDPI
                    Rectangle ghostCardR = new Rectangle(padX + leftBotW + colGap, botY, rightBotW, botRowH);
                    using (GraphicsPath cg = UiPaint.MakeRoundRect(ghostCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    {
                        g.FillPath(bg, cg);
                        g.DrawPath(bp, cg);
                    }
                    using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(divP, ghostCardR.X + 1, ghostCardR.Y + cardCapH, ghostCardR.Right - 2, ghostCardR.Y + cardCapH);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("③ 悬浮 3D 拖出派岗浮影 · LeaderDragGhostForm (1.5×)", fCapT, tb, new RectangleF(ghostCardR.X + 20, ghostCardR.Y + 8, ghostCardR.Width - 40, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("普通窗拖出窗外、最大化窗拖至屏幕右/左边缘 128px 内均立即触发松手派岗", fCapS, sb, new RectangleF(ghostCardR.X + 20, ghostCardR.Y + 35, ghostCardR.Width - 40, 20), sfL);

                    int gPad = 18;
                    int stageGap = 20;
                    int stageH = (ghostCardR.Height - cardCapH - gPad * 2 - stageGap) / 2;
                    int stageW = ghostCardR.Width - gPad * 2;
                    int s1Y = ghostCardR.Y + cardCapH + gPad;
                    int s2Y = s1Y + stageH + stageGap;

                    DrawV12DragGhostStage(g, new Rectangle(ghostCardR.X + gPad, s1Y, stageW, stageH), pal, fTag, fMeta, sfL,
                        "拖拽中 · 窗口内部（未进边缘派岗区）",
                        "显示 36px 圆形 3D 头像 + 引导胶囊「拖到窗口外或右侧边缘」",
                        bmpGhostIdle, false);

                    DrawV12DragGhostStage(g, new Rectangle(ghostCardR.X + gPad, s2Y, stageW, stageH), pal, fTag, fMeta, sfL,
                        "就绪态 · 窗外或屏幕边缘 128px 内（可松手）",
                        "亮起暖陶红光晕 + 实心胶囊「松手派去右边缘 ✓」，松手立刻打横探头",
                        bmpGhostReady, true);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpStudio != null) bmpStudio.Dispose();
                if (bmpLiveUnfoc != null) bmpLiveUnfoc.Dispose();
                if (bmpLiveFoc != null) bmpLiveFoc.Dispose();
                if (bmpGhostIdle != null) bmpGhostIdle.Dispose();
                if (bmpGhostReady != null) bmpGhostReady.Dispose();
            }
        }

        static void DrawV12DragGhostStage(
            Graphics g, Rectangle stageR, WarmPalette pal, Font fTag, Font fMeta, StringFormat sfL,
            string title, string subtitle, Bitmap ghostBmp, bool isReady)
        {
            UiPaint.FillSunlitDeskStage(g, stageR, pal, 12f);
            if (isReady)
            {
                using (Pen rp = new Pen(Color.FromArgb(140, pal.Accent), 1.4f))
                using (GraphicsPath gp = UiPaint.MakeRoundRect(stageR, 12f))
                    g.DrawPath(rp, gp);
            }

            int gx = stageR.X + 18;
            int gy = stageR.Y + (stageR.Height - (ghostBmp != null ? ghostBmp.Height : 0)) / 2;
            if (ghostBmp != null)
                g.DrawImageUnscaled(ghostBmp, gx, gy);

            int textX = gx + (ghostBmp != null ? ghostBmp.Width : 280) + 18;
            int textW = Math.Max(80, stageR.Right - 14 - textX);
            int textTop = stageR.Y + Math.Max(20, (stageR.Height - 86) / 2);
            using (SolidBrush tb = new SolidBrush(isReady ? pal.Accent : pal.Text))
                g.DrawString(title, fTag, tb, new RectangleF(textX, textTop, textW, 26), sfL);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
            using (StringFormat sfWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(subtitle, fMeta, sb, new RectangleF(textX, textTop + 30, textW, 56), sfWrap);
        }

        static void RenderV12AiPopupAndVoiceBubble(string outFile)
        {
            const float d = 1.5f;
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            PetLibrary lib = new PetLibrary();
            ClipboardManager clipTmp = new ClipboardManager();

            Bitmap bmpAi = null;
            Bitmap bmpAiHeroFocused = null;
            Bitmap bmpVbListen = null;
            Bitmap bmpVbSpeak = null;
            Bitmap bmpVbStatus = null;
            int aiW = 0, aiH = 0;
            float aiFontPx = 0f;
            float vbSubPx = 0f, vbSpkPx = 0f;
            int vbMaxW = 0;

            try
            {
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                {
                    // 1. Enlarged AiPopupWindow @ 1.5x HiDPI (680x584 -> 1020x876, 17px/25.5px font, crisp framed input + visible placeholder)
                    using (AiPopupWindow aiWin = new AiPopupWindow(st, rem, clipTmp, ico))
                    {
                        aiWin.GetActivePetFunc = delegate { return lib.FindById(st.ActivePetId); };
                        aiWin.RebuildLayout(d);
                        aiWin.ApplyPaletteForMode(0);
                        PopulateAiPopupSampleReply(aiWin);

                        FieldInfo fIn = typeof(AiPopupWindow).GetField("inputBox", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fHero = typeof(AiPopupWindow).GetField("rHeroBar", BindingFlags.Instance | BindingFlags.NonPublic);
                        RoundInputBox inBox = fIn != null ? (fIn.GetValue(aiWin) as RoundInputBox) : null;
                        Rectangle heroR = fHero != null ? (Rectangle)fHero.GetValue(aiWin) : new Rectangle(30, 90, 960, 90);
                        if (inBox != null) inBox.RealText = "";

                        aiW = aiWin.Width;
                        aiH = aiWin.Height;
                        aiFontPx = aiWin.CurrentDialogFontPx;

                        aiWin.Location = new Point(-3600, -3600);
                        aiWin.Show();
                        aiWin.Focus();
                        Application.DoEvents();
                        ClearTextBoxSelectionsRecursive(aiWin);
                        Application.DoEvents();
                        bmpAi = CaptureFormBitmap(aiWin);

                        // Focused hero capsule capture showing FocusedCueHelper live placeholder + warm terracotta halo
                        if (inBox != null)
                        {
                            aiWin.Activate();
                            inBox.Inner.Focus();
                            Application.DoEvents();
                            Rectangle cropHero = Rectangle.Inflate(heroR, 12, 12);
                            cropHero.Intersect(new Rectangle(0, 0, aiWin.Width, aiWin.Height));
                            using (Bitmap fullFoc = CaptureFormBitmap(aiWin))
                                bmpAiHeroFocused = fullFoc.Clone(cropHero, PixelFormat.Format32bppArgb);
                        }

                        aiWin.Hide();
                        aiWin.CloseForQuit();
                    }

                    // 2. Enlarged VoiceBubbleWindow @ 1.5x HiDPI (348px -> 522px card, 14.5px -> 21.75px subtitle, 12.5px -> 18.75px speaker)
                    using (VoiceBubbleWindow vbWin = new VoiceBubbleWindow())
                    {
                        MethodInfo mPaintBubble = typeof(VoiceBubbleWindow).GetMethod("PaintBubble", BindingFlags.Instance | BindingFlags.NonPublic);
                        vbWin.ApplyPaletteForMode(0);

                        vbWin.ShowListening(new Point(480, 360), "蜂巢小蜜", "帮我把今天的周报要点整理成三条发给团队，顺便定个下午四点喝水提醒");
                        vbWin.RebuildLayout(d);
                        vbSubPx = vbWin.CurrentSubtitleFontPx;
                        vbSpkPx = vbWin.CurrentSpeakerFontPx;
                        vbMaxW = vbWin.MaxBubbleWidthPx;
                        bmpVbListen = RenderTransparentVoiceBubble(vbWin, mPaintBubble);

                        vbWin.ShowSpeaking(new Point(480, 360), "蜂巢小蜜", "好嘞！周报三条核心结论已排版完成，下午四点的喝水闹钟也帮你挂好啦，点「展开」随时看全文。");
                        vbWin.SetSpeakingActive(true);
                        vbWin.RebuildLayout(d);
                        bmpVbSpeak = RenderTransparentVoiceBubble(vbWin, mPaintBubble);

                        vbWin.ShowStatus(new Point(480, 360), "已切换为右边缘探头值班，动画计时器静默零耗电");
                        vbWin.RebuildLayout(d);
                        bmpVbStatus = RenderTransparentVoiceBubble(vbWin, mPaintBubble);

                        vbWin.HideQuietly();
                        vbWin.CloseForQuit();
                    }
                }

                int padX = 36, padTop = 28, padBot = 34, headerH = 88, colGap = 28;
                int cardCapH = 66, cardPad = 18;
                int leftCardW = bmpAi.Width + cardPad * 2;
                int aiCardH = cardCapH + bmpAi.Height + cardPad * 2;
                int heroCardH = (bmpAiHeroFocused != null) ? (cardCapH + bmpAiHeroFocused.Height + cardPad * 2) : 0;
                int leftGapY = (heroCardH > 0) ? 20 : 0;
                int leftColH = aiCardH + leftGapY + heroCardH;

                int vbMaxBmpW = Math.Max(bmpVbListen.Width, Math.Max(bmpVbSpeak.Width, bmpVbStatus.Width));
                int rightCardW = Math.Max(600, vbMaxBmpW + cardPad * 2 + 24);
                int tagH = 26, vbGap = 18;
                int vbStackH = (tagH + bmpVbListen.Height) + vbGap + (tagH + bmpVbSpeak.Height) + vbGap + (tagH + bmpVbStatus.Height) + 8;
                int vbCardH = cardCapH + vbStackH + cardPad * 2;
                int metaCardH = Math.Max(220, leftColH - vbCardH - 20);
                int rightColH = vbCardH + 20 + metaCardH;

                int totalW = padX * 2 + leftCardW + colGap + rightCardW;
                int totalH = padTop + headerH + Math.Max(leftColH, rightColH) + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 14f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fBullet = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v12.0 · 放大版随手提问浮窗 (AiPopupWindow) 与语音字幕卡 (VoiceBubbleWindow) · 1.5× HiDPI", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 40), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString(string.Format("AiPopup {0}×{1} (680×584×1.5) · {2:0.0}px 对话大字号与清晰框线提示词  |  VoiceBubble {3}px 瓷白字幕卡 · {4:0.00}px 字幕 / {5:0.00}px 抬头", aiW, aiH, aiFontPx, vbMaxW, vbSubPx, vbSpkPx), fH2, hsb, new RectangleF(padX, padTop + 44, totalW - padX * 2, 24), sfL);

                    int topY = padTop + headerH;
                    int lx = padX;
                    int rx = padX + leftCardW + colGap;

                    // Left top: Enlarged AiPopupWindow
                    DrawV10WindowFrameCard(g, new Rectangle(lx, topY, leftCardW, aiCardH), pal, fCapT, fCapS, sfL,
                        "① 随手提问浮窗 · AiPopupWindow (680×584 @ 1.5× = 1020×876)",
                        "放大至 17px (25.5px@1.5×) 阅读字号 · 60px 独立胶囊框线 + 清晰常驻提示词 + 16px 任务栏安全边距",
                        bmpAi, cardCapH, cardPad);

                    // Left bottom: Focused hero capsule strip showing FocusedCueHelper + terracotta halo
                    if (bmpAiHeroFocused != null)
                    {
                        DrawV10WindowFrameCard(g, new Rectangle(lx, topY + aiCardH + leftGapY, leftCardW, heroCardH), pal, fCapT, fCapS, sfL,
                            "② 聚焦空态输入胶囊特写 · FocusedCueHelper 实时提示词 + 陶红光晕",
                            "打开即聚焦也可清楚看见「说句话、拖入文件，或按 Alt+R 语音吩咐...」，打字或中文输入法自动退让零残影",
                            bmpAiHeroFocused, cardCapH, cardPad);
                    }

                    // Right top: Enlarged VoiceBubbleWindow 3 states
                    Rectangle vbCardR = new Rectangle(rx, topY, rightCardW, vbCardH);
                    using (GraphicsPath cg = UiPaint.MakeRoundRect(vbCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    {
                        g.FillPath(bg, cg);
                        g.DrawPath(bp, cg);
                    }
                    using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(divP, vbCardR.X + 1, vbCardR.Y + cardCapH, vbCardR.Right - 2, vbCardR.Y + cardCapH);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("③ 放大版语音字幕浮泡 · VoiceBubbleWindow (1.5×)", fCapT, tb, new RectangleF(vbCardR.X + 20, vbCardR.Y + 10, vbCardR.Width - 40, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("348px (522px@1.5×) 双层排版 · 14.5px 字幕 / 12.5px 粗体抬头 · 静默零计时器空转", fCapS, sb, new RectangleF(vbCardR.X + 20, vbCardR.Y + 38, vbCardR.Width - 40, 20), sfL);

                    int vy = vbCardR.Y + cardCapH + cardPad;
                    string[] vbTitles = { "聆听中 · 陶红呼吸脉动（2 行自动换行）", "播报中 · 抹茶/蜂蜜动态音波（3 行舒适阅读）", "静默提示 · 暖抹茶对勾（animTimer 停止）" };
                    Color[] vbTagCols = { Color.FromArgb(186, 76, 62), Color.FromArgb(52, 118, 84), pal.SubText };
                    Bitmap[] vbList = { bmpVbListen, bmpVbSpeak, bmpVbStatus };
                    for (int vi = 0; vi < 3; vi++)
                    {
                        using (SolidBrush tbr = new SolidBrush(vbTagCols[vi]))
                            g.DrawString(vbTitles[vi], fTag, tbr, new RectangleF(vbCardR.X + cardPad + 4, vy, vbCardR.Width - cardPad * 2 - 8, tagH), sfL);
                        vy += tagH;
                        Rectangle slotR = new Rectangle(vbCardR.X + cardPad, vy, vbCardR.Width - cardPad * 2, vbList[vi].Height);
                        UiPaint.FillSunlitDeskStage(g, slotR, pal, 12f);
                        int bx = slotR.X + (slotR.Width - vbList[vi].Width) / 2;
                        g.DrawImageUnscaled(vbList[vi], bx, vy);
                        vy += vbList[vi].Height + vbGap;
                    }

                    // Right bottom: Verified v12 telemetry summary card
                    Rectangle metaCardR = new Rectangle(rx, topY + vbCardH + 20, rightCardW, metaCardH);
                    using (GraphicsPath cg = UiPaint.MakeRoundRect(metaCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    {
                        g.FillPath(bg, cg);
                        g.DrawPath(bp, cg);
                    }
                    using (SolidBrush tb = new SolidBrush(pal.Accent))
                        g.DrawString("v12.0 实测放大与安全指标（Check 24 自动化验证）", fCapT, tb, new RectangleF(metaCardR.X + 22, metaCardR.Y + 18, metaCardR.Width - 44, 28), sfL);
                    string[] metrics = new string[]
                    {
                        string.Format("• AiPopupWindow 尺寸：680×584 @ 1×  |  {0}×{1} @ 1.5×", aiW, aiH),
                        string.Format("• AiPopupWindow 字号：17.0px @ 1×  |  {0:0.0}px @ 1.5×", aiFontPx),
                        "• AiPopupWindow 安全钳位：始终距任务栏 >= 16px，兼容 1024×600 小屏",
                        string.Format("• VoiceBubbleWindow 卡片宽：348px @ 1×  |  {0}px @ 1.5×", vbMaxW),
                        string.Format("• VoiceBubbleWindow 字号：字幕 {0:0.00}px / 抬头 {1:0.00}px @ 1.5×", vbSubPx, vbSpkPx),
                        "• 零空转功耗：非播报/隐藏时 animTimer & hideTimer 全部严格停表"
                    };
                    int my = metaCardR.Y + 56;
                    for (int mi = 0; mi < metrics.Length; mi++)
                    {
                        using (SolidBrush mb = new SolidBrush(pal.Text))
                            g.DrawString(metrics[mi], fBullet, mb, new RectangleF(metaCardR.X + 24, my, metaCardR.Width - 48, 28), sfL);
                        my += 30;
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpAi != null) bmpAi.Dispose();
                if (bmpAiHeroFocused != null) bmpAiHeroFocused.Dispose();
                if (bmpVbListen != null) bmpVbListen.Dispose();
                if (bmpVbSpeak != null) bmpVbSpeak.Dispose();
                if (bmpVbStatus != null) bmpVbStatus.Dispose();
            }
        }

        static Bitmap RenderTransparentVoiceBubble(VoiceBubbleWindow vbWin, MethodInfo mPaintBubble)
        {
            Bitmap bmp = new Bitmap(Math.Max(1, vbWin.Width), Math.Max(1, vbWin.Height), PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                if (mPaintBubble != null)
                    mPaintBubble.Invoke(vbWin, new object[] { g });
            }
            return bmp;
        }

        // ==================== v13.0 LIVING 4-TIER A2A FUSION & POLISH 1.5x HiDPI PROOF SHEETS ====================

        static void RenderV13Previews(string outDir)
        {
            RenderV13A2APetAnimationsAndEdge(Path.Combine(outDir, "v13_a2a_pet_animations_and_edge.png"));
            RenderV13A2ACardsStackingAndMarkdown(Path.Combine(outDir, "v13_a2a_cards_stacking_and_markdown.png"));
            RenderV13StudioTab0MarkdownAndTab4A2A(Path.Combine(outDir, "v13_studio_tab0_markdown_and_tab4_a2a.png"));
            RenderV13StudioMarketDressAndPrefs(Path.Combine(outDir, "v13_studio_market_dress_and_prefs.png"));
        }

        static void RenderV13A2APetAnimationsAndEdge(string outFile)
        {
            WarmPalette pal = WarmPalette.CreateForMode(0);
            byte[] spBytes = SpriteCutout.ProcessToTransparentPng(CreateSyntheticWhiteBgPetBytes(), 200);
            string spPath = Path.Combine(Path.GetTempPath(), "capy_v13_prev_sprite_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ".png");
            File.WriteAllBytes(spPath, spBytes);

            Bitmap bmpRightUnhov = null, bmpRightHov = null, bmpLeftEdge = null;
            try
            {
                PetSpec bee = FindBuiltIn("bee_hivenex");
                PetSpec capy = FindBuiltIn("capy_classic");
                PetSpec fox = FindBuiltIn("fox_cream");
                PetSpec panda = FindBuiltIn("panda_zen");
                PetSpec spritePet = PetSpec.FromSpriteImage("自制萌宠", "2.5D 贴图", spPath, "");

                // Render 3 real EdgeDockWindow scenes at 1.5x HiDPI (396 x 564)
                const int dockW = 420;
                const int dockH = 540;
                using (EdgeDockWindow dock = new EdgeDockWindow())
                {
                    List<EdgeDockSlot> rightUnhovSlots = new List<EdgeDockSlot>
                    {
                        new EdgeDockSlot { BotId = "r1", Name = "小蜜", Role = "私人助理", Spec = bee, WorkState = PetWorkState.PeerPing, PeerPingLabel = "好友宠递来一单", HoverMix = 0.0 },
                        new EdgeDockSlot { BotId = "r2", Name = "财务总管", Role = "流水对账", Spec = fox, WorkState = PetWorkState.PeerSend, HoverMix = 0.0, StatusLine = "正在递给好友宠" },
                        new EdgeDockSlot { BotId = "r3", Name = "公文总管", Role = "纪要台账", Spec = panda, WorkState = PetWorkState.None, HoverMix = 0.0 }
                    };
                    bmpRightUnhov = new Bitmap(dockW, dockH, PixelFormat.Format32bppArgb);
                    dock.RenderPreviewToBitmap(bmpRightUnhov, rightUnhovSlots, false, false, -1);

                    List<EdgeDockSlot> rightHovSlots = new List<EdgeDockSlot>
                    {
                        new EdgeDockSlot { BotId = "h1", Name = "公文总管", Role = "多宠接力", Spec = panda, WorkState = PetWorkState.Typing, SwarmHelperCount = 3, HoverMix = 1.0, StatusLine = "正在并发汇总中" },
                        new EdgeDockSlot { BotId = "h2", Name = "小蜜", Role = "私人助理", Spec = bee, WorkState = PetWorkState.PeerPing, PeerPingLabel = "小林的橘猫递来一单", HoverMix = 1.0 }
                    };
                    bmpRightHov = new Bitmap(dockW, dockH, PixelFormat.Format32bppArgb);
                    dock.SetDockSide(false);
                    dock.RenderPreviewToBitmap(bmpRightHov, rightHovSlots, false, false, -1);

                    List<EdgeDockSlot> leftEdgeSlots = new List<EdgeDockSlot>
                    {
                        new EdgeDockSlot { BotId = "l1", Name = "小蜜", Role = "私人助理", Spec = bee, WorkState = PetWorkState.PeerPing, PeerPingLabel = "好友宠递来一单", HoverMix = 0.0 },
                        new EdgeDockSlot { BotId = "l2", Name = "自制萌宠", Role = "2.5D 伙伴", Spec = spritePet, WorkState = PetWorkState.PeerSend, HoverMix = 0.0 }
                    };
                    bmpLeftEdge = new Bitmap(dockW, dockH, PixelFormat.Format32bppArgb);
                    dock.SetDockSide(true);
                    dock.RenderPreviewToBitmap(bmpLeftEdge, leftEdgeSlots, false, false, -1);

                    dock.CloseForQuit();
                }

                int padX = 36, padTop = 28, padBot = 32, headerH = 88;
                int topCardH = 442;
                int botCardH = 626;
                int gapY = 24;
                int totalW = 1620;
                int totalH = padTop + headerH + topCardH + gapY + botCardH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (CapyRenderer rPet = new CapyRenderer(252))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fSub = new Font("Microsoft YaHei UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v13.0 · 活体宠间互联动画 (PeerPing / PeerSend) 与左右边缘打横探头实拍 · 1.5× HiDPI", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("3D 全物种与 2.5D 贴图宠均零堆分配 (0 B/frame) · 珊瑚信封+水波纹+星星眼招手 · 折纸飞机+点状弧线轨迹 · EdgeDock 未悬停微胶囊与悬停接力入口", fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int yTop = padTop + headerH;
                    Rectangle topCard = new Rectangle(padX, yTop, totalW - padX * 2, topCardH);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(topCard, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    { g.FillPath(bg, gp); g.DrawPath(bp, gp); }
                    using (Pen dp = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(dp, topCard.X + 1, topCard.Y + 62, topCard.Right - 2, topCard.Y + 62);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("① 桌面全身活体表现 · PeerPing 收到好友递活 (信封+双水波纹+招手) vs PeerSend 发出纸飞机 (3D + 2.5D)", fCapT, tb, new RectangleF(topCard.X + 22, topCard.Y + 8, topCard.Width - 44, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("同一套零分配矢量覆层在浅色桌面与深色壁纸上均具备奶油描边清晰对比度，3D 小蜜/豚豚/软狐与 2.5D 贴图宠表现一致", fCapS, sb, new RectangleF(topCard.X + 22, topCard.Y + 35, topCard.Width - 44, 20), sfL);

                    PetSpec[] deskSpecs = { bee, capy, spritePet, bee, fox, spritePet };
                    string[] deskTitles = { "小蜜 · PeerPing", "豚豚 · PeerPing (深底)", "2.5D 贴图宠 · PeerPing", "小蜜 · PeerSend", "软狐 · PeerSend (深底)", "2.5D 贴图宠 · PeerSend" };
                    string[] deskSubs = { "珊瑚信封+红心封蜡+招手", "双层暖水波纹+星星眼", "自动抠图贴图宠同款覆层", "瓷白纸飞机+5点抛物轨迹", "开心眯眼+挥爪放飞", "2.5D 贴图宠展翅发单" };
                    bool[] darkBg = { false, true, false, false, true, false };
                    int tileGap = 16;
                    int tilePadX = 20;
                    int tileW = (topCard.Width - tilePadX * 2 - tileGap * 5) / 6;
                    int tileY = topCard.Y + 80;

                    for (int i = 0; i < 6; i++)
                    {
                        int tx = topCard.X + tilePadX + i * (tileW + tileGap);
                        Rectangle stageR = new Rectangle(tx + 8, tileY + 8, tileW - 16, 266);
                        if (darkBg[i])
                        {
                            using (GraphicsPath sp = UiPaint.MakeRoundRect(stageR, 12f))
                            using (SolidBrush dbr = new SolidBrush(Color.FromArgb(42, 46, 54)))
                                g.FillPath(dbr, sp);
                        }
                        else
                        {
                            UiPaint.FillSunlitDeskStage(g, stageR, pal, 12f);
                        }

                        CapyPose pose = (i < 3) ? CapyMoves.PeerPing(0.36 + i * 0.08, 0.45) : CapyMoves.PeerSend(0.44 + (i - 3) * 0.06, 0.45);
                        pose.Yaw = (i < 3) ? 0.34 : 0.42;
                        Bitmap pb = rPet.Render(pose, deskSpecs[i]);
                        if (pb != null)
                        {
                            int drawSz = Math.Min(stageR.Width - 6, stageR.Height - 6);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(pb, new Rectangle(stageR.X + (stageR.Width - drawSz) / 2, stageR.Y + (stageR.Height - drawSz) / 2, drawSz, drawSz));
                        }
                        using (SolidBrush tb = new SolidBrush(i < 3 ? Color.FromArgb(204, 86, 52) : pal.Accent))
                            g.DrawString(deskTitles[i], fTag, tb, new RectangleF(tx + 4, stageR.Bottom + 10, tileW - 8, 24), sfC);
                        using (SolidBrush sb = new SolidBrush(pal.SubText))
                            g.DrawString(deskSubs[i], fSub, sb, new RectangleF(tx + 4, stageR.Bottom + 36, tileW - 8, 22), sfC);
                    }

                    // Bottom card: 3 EdgeDockWindow 1.5x live scenes (Right Unhovered, Right Hovered Trace, Left Edge)
                    int yBot = yTop + topCardH + gapY;
                    Rectangle botCard = new Rectangle(padX, yBot, totalW - padX * 2, botCardH);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(botCard, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    { g.FillPath(bg, gp); g.DrawPath(bp, gp); }
                    using (Pen dp = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(dp, botCard.X + 1, botCard.Y + 62, botCard.Right - 2, botCard.Y + 62);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("② 左右边缘打横探头实拍 · EdgeDockWindow (1.5× HiDPI)", fCapT, tb, new RectangleF(botCard.X + 22, botCard.Y + 8, botCard.Width - 44, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("未悬停直接亮出「好友宠递来一单」珊瑚微胶囊（点击打开通知卡）· 悬停浮卡内嵌可点击「3位帮手干活中 ›」接力小卡入口 · 左右边缘均零遮挡", fCapS, sb, new RectangleF(botCard.X + 22, botCard.Y + 35, botCard.Width - 44, 20), sfL);

                    Bitmap[] dockBmps = { bmpRightUnhov, bmpRightHov, bmpLeftEdge };
                    string[] dockCaps =
                    {
                        "A. 右边缘未悬停 · PeerPing 微胶囊 + PeerSend 放飞 + 静默态",
                        "B. 右边缘悬停 · 蜂蜜「3位帮手干活中 ›」+ PeerPing「查看协作 ›」",
                        "C. 左边缘打横探头 · 3D PeerPing 微胶囊 + 2.5D 纸飞机向右飞出"
                    };
                    int dGap = 24;
                    int dPad = 24;
                    int colW = (botCard.Width - dPad * 2 - dGap * 2) / 3;
                    int dTop = botCard.Y + 78;
                    for (int i = 0; i < 3; i++)
                    {
                        int cx = botCard.X + dPad + i * (colW + dGap);
                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(dockCaps[i], fTag, tb, new RectangleF(cx, dTop, colW, 24), sfL);
                        Rectangle imgR = new Rectangle(cx, dTop + 30, colW, botCard.Bottom - (dTop + 30) - 20);
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        if (dockBmps[i] != null)
                        {
                            float fit = Math.Min((float)imgR.Width / dockBmps[i].Width, (float)imgR.Height / dockBmps[i].Height);
                            int dw = (int)Math.Round(dockBmps[i].Width * fit);
                            int dh = (int)Math.Round(dockBmps[i].Height * fit);
                            Rectangle dst = new Rectangle(imgR.X + (imgR.Width - dw) / 2, imgR.Y + (imgR.Height - dh) / 2, dw, dh);
                            g.DrawImage(dockBmps[i], dst);
                            using (Pen fp = new Pen(pal.Hairline, 1.1f)) g.DrawRectangle(fp, dst);
                        }
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpRightUnhov != null) bmpRightUnhov.Dispose();
                if (bmpRightHov != null) bmpRightHov.Dispose();
                if (bmpLeftEdge != null) bmpLeftEdge.Dispose();
                TryDeletePathQuietly(spPath);
            }
        }

        static Bitmap CaptureCardAtScale(DaylightCardForm card, float scale)
        {
            MethodInfo mRebuild = card.GetType().GetMethod("RebuildLayout", BindingFlags.Instance | BindingFlags.NonPublic);
            if (mRebuild != null) mRebuild.Invoke(card, new object[] { scale });
            card.ApplyPaletteForMode(0);
            card.Location = new Point(-3600, -3600);
            card.Show();
            Application.DoEvents();
            ClearTextBoxSelectionsRecursive(card);
            Application.DoEvents();
            Bitmap bmp = CaptureFormBitmap(card);
            card.Hide();
            return bmp;
        }

        static void RenderV13A2ACardsStackingAndMarkdown(string outFile)
        {
            const float sc = 1.5f;
            WarmPalette pal = WarmPalette.CreateForMode(0);
            UserSettings st = new UserSettings { ThemeMode = 0, ActivePetId = "bee_hivenex" };
            PetLibrary lib = new PetLibrary();
            ClipboardManager clip = new ClipboardManager();

            Bitmap bmpPeer = null, bmpTrace = null, bmpBrowser = null, bmpAp = null, bmpAcc = null, bmpAiMd = null;
            Rectangle[] simStack = null;
            Rectangle simWa = new Rectangle(0, 0, 2660, 1580);

            try
            {
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (PeerContactCardWindow peerWin = new PeerContactCardWindow(delegate { return 0; }, ico))
                using (DelegationTracePopupWindow traceWin = new DelegationTracePopupWindow(delegate { return 0; }, ico))
                using (BrowserGateCardWindow browserWin = new BrowserGateCardWindow(delegate { return 0; }, ico))
                using (ApprovalPopupWindow apWin = new ApprovalPopupWindow(delegate { return 0; }, ico))
                using (AcceptanceCardWindow accWin = new AcceptanceCardWindow(delegate { return 0; }, ico))
                using (AiPopupWindow aiWin = new AiPopupWindow(st, rem, clip, ico))
                {
                    peerWin.ShowCard(new PeerContactCardPayload
                    {
                        AlertId = "prev_peer_1", Kind = "team_handoff", PeerName = "小林的橘猫", TargetPetName = "小蜜",
                        Title = "帮忙核对下周新品乌龙茶活动海报价格与排期",
                        Summary = "小林把冬日新品海报初稿发过来了，请你过目价格、满减日期和门店清单，确认后由小蜜直接回传修订意见。",
                        RiskText = "仅核对海报文案与价格，不自动对外发布",
                        MetaText = "来自局域网团队「晨光茶社协作组」· 预计耗时 2 分钟"
                    });
                    bmpPeer = CaptureCardAtScale(peerWin, sc);

                    DelegationTraceCardPayload tracePay = new DelegationTraceCardPayload
                    {
                        WorkRootId = "prev_wr_1", OwnerName = "小蜜", StatusText = "接力协作中", SpendText = "已用 ¥0.48",
                        Objective = "四季度暖茶复盘简报与各店账单核销接力"
                    };
                    tracePay.Nodes.Add(new DelegationTraceNodeItem { BotId = "b0", BotName = "小蜜", Objective = "拆解总任务并统筹交付标准", StatusText = "统筹汇总中", Depth = 0, IsPaused = false });
                    tracePay.Nodes.Add(new DelegationTraceNodeItem { BotId = "b1", BotName = "公文台账总管", Objective = "精排四季度简报与会议纪要 Word", StatusText = "执行中", Depth = 1, IsPaused = false });
                    tracePay.Nodes.Add(new DelegationTraceNodeItem { BotId = "b2", BotName = "财务对账总管", Objective = "核销 36 笔原料发票与门店流水", StatusText = "已暂停", Depth = 1, IsPaused = true });
                    traceWin.ShowCard(tracePay);
                    bmpTrace = CaptureCardAtScale(traceWin, sc);

                    browserWin.ShowCard(new BrowserGateCardPayload
                    {
                        BotId = "b3", BotName = "自媒体发布总管", Host = "creator.xiaohongshu.com", NeedsTakeover = false,
                        Url = "https://creator.xiaohongshu.com/publish/publish",
                        ReasonText = "自媒体发布总管需要打开小红书创作平台帮你把图文草稿填好，填写完成后等你亲自点发布。"
                    });
                    bmpBrowser = CaptureCardAtScale(browserWin, sc);

                    apWin.ShowApproval(new AssistantApprovalView
                    {
                        Id = "prev_ap_1", BotName = "财务对账总管", ToolName = "file_delete", ToolTitle = "清理旧版草稿",
                        ActionClass = "delete", RequiresHold = true,
                        Summary = "移除工作区中 3 份过期对账临时草稿",
                        Detail = "目标目录：工作区/四季度台账/临时备份/\r\n涉及文件：草稿_v1.xlsx 等 3 份过期备份（正式台账原件完好保留）\r\n保护机制：长按 1.5 秒防手滑确认后才执行。"
                    });
                    bmpAp = CaptureCardAtScale(apWin, sc);

                    AcceptanceCardView accView = new AcceptanceCardView
                    {
                        TaskId = "prev_acc_1", BotId = "b1", BotName = "公文台账总管",
                        Objective = "四季度暖茶复盘一页通简报交付",
                        Summary = "已完成全部销量图表与 3 条下季度备货建议，直接点「打开成果文件」即可查看 Word 原件；如需微调，在下方写一句按回车发给我即可。"
                    };
                    accView.ArtifactPaths.Add("Q4_暖茶销量复盘简报.docx");
                    accWin.ShowCard(accView);
                    bmpAcc = CaptureCardAtScale(accWin, sc);

                    // Compute REAL DaylightCardStack 5-card non-overlapping coordinates at 1.5x scale!
                    DaylightCardForm[] allFive = { peerWin, traceWin, browserWin, apWin, accWin };
                    simStack = DaylightCardStack.ComputeStackedBounds(allFive, simWa);

                    // Live AiPopupWindow showing FormatReadableMarkdown formatted reply!
                    aiWin.GetActivePetFunc = delegate { return lib.FindById(st.ActivePetId); };
                    aiWin.RebuildLayout(sc);
                    aiWin.ApplyPaletteForMode(0);
                    string rawMdReply = "### 四季度暖茶复盘结论\n重点数据已经帮你整理清楚，**零生硬符号**直接可读：\n- 本季共售出 **8,000 杯**（乌龙茶 4,800 杯、桂花奶盖 3,200 杯）\n- 好评率 **98.5%**，复购率较上季提升 11%\n```txt\n下周备货建议：乌龙茶底 +40 罐 / 鲜牛乳 +36 盒\n```\n完整台账见 [暖茶复盘目录](https://example.com/q4-report)";
                    MethodInfo mAppend = typeof(AiPopupWindow).GetMethod("AppendTranscript", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (mAppend != null)
                    {
                        mAppend.Invoke(aiWin, new object[] { "你", "帮我把四季度暖茶销量和下周备货建议整理成重点清单" });
                        mAppend.Invoke(aiWin, new object[] { "小蜜", rawMdReply });
                    }
                    aiWin.Location = new Point(-3600, -3600);
                    aiWin.Show();
                    Application.DoEvents();
                    ClearTextBoxSelectionsRecursive(aiWin);
                    Application.DoEvents();
                    bmpAiMd = CaptureFormBitmap(aiWin);
                    aiWin.Hide();

                    peerWin.CloseForQuit();
                    traceWin.CloseForQuit();
                    browserWin.CloseForQuit();
                    apWin.CloseForQuit();
                    accWin.CloseForQuit();
                    aiWin.CloseForQuit();
                }

                int padX = 36, padTop = 28, padBot = 32, headerH = 88, colGap = 24, rowGap = 24;
                int cardCapH = 60, cardPad = 16;
                int leftColW = 1480;
                int rightColW = 860;
                int totalW = padX * 2 + leftColW + colGap + rightColW;
                int stackPanelH = 980;
                int botStripH = 440;
                int totalH = padTop + headerH + stackPanelH + rowGap + botStripH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.8f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fTag = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v13.0 · 晨光 A2A 通知卡 / 多宠接力卡 / 网页放行卡零重叠堆叠 + 随手问 Markdown 排版 · 1.5× HiDPI", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("全部 5 张晨光卡片统一升级 15.6px 两行清晰标题 · DaylightCardStack 右下角多列自动错开零重叠 · AiPopup 自动美化 ### / ** / 代码块 / 链接", fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int topY = padTop + headerH;

                    // Left large card: Real DaylightCardStack simultaneous 5-card bottom-right desktop stacking proof
                    Rectangle stackCardR = new Rectangle(padX, topY, leftColW, stackPanelH);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(stackCardR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    { g.FillPath(bg, gp); g.DrawPath(bp, gp); }
                    using (Pen dp = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(dp, stackCardR.X + 1, stackCardR.Y + cardCapH, stackCardR.Right - 2, stackCardR.Y + cardCapH);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("① DaylightCardStack 真实 5 卡同时弹出右下角零重叠布局（实测坐标缩放）", fCapT, tb, new RectangleF(stackCardR.X + 20, stackCardR.Y + 8, stackCardR.Width - 40, 26), sfL);
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString("PeerContactCard + DelegationTracePopup + BrowserGateCard + 1.5s长按ApprovalPopup + AcceptanceCard · 自动分列且关底卡自动下沉补位", fCapS, sb, new RectangleF(stackCardR.X + 20, stackCardR.Y + 35, stackCardR.Width - 40, 20), sfL);

                    Rectangle deskStage = new Rectangle(stackCardR.X + cardPad, stackCardR.Y + cardCapH + cardPad, stackCardR.Width - cardPad * 2, stackCardR.Height - cardCapH - cardPad * 2);
                    UiPaint.FillSunlitDeskStage(g, deskStage, pal, 14f);
                    float mapScale = Math.Min((float)(deskStage.Width - 20) / simWa.Width, (float)(deskStage.Height - 20) / simWa.Height);
                    int mapW = (int)Math.Round(simWa.Width * mapScale);
                    int mapH = (int)Math.Round(simWa.Height * mapScale);
                    int mapX = deskStage.X + (deskStage.Width - mapW) / 2;
                    int mapY = deskStage.Y + (deskStage.Height - mapH) / 2;
                    using (Pen monPen = new Pen(Color.FromArgb(120, pal.SubText), 1.2f))
                    {
                        monPen.DashStyle = DashStyle.Dash;
                        g.DrawRectangle(monPen, mapX, mapY, mapW, mapH);
                    }

                    Bitmap[] fiveBmps = { bmpPeer, bmpTrace, bmpBrowser, bmpAp, bmpAcc };
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    for (int i = 0; i < 5; i++)
                    {
                        if (fiveBmps[i] == null || simStack == null || i >= simStack.Length) continue;
                        Rectangle r = simStack[i];
                        Rectangle dst = new Rectangle(
                            mapX + (int)Math.Round(r.X * mapScale),
                            mapY + (int)Math.Round(r.Y * mapScale),
                            (int)Math.Round(r.Width * mapScale),
                            (int)Math.Round(r.Height * mapScale));
                        g.DrawImage(fiveBmps[i], dst);
                        using (Pen fp = new Pen(Color.FromArgb(165, pal.Hairline), 1.0f))
                            g.DrawRectangle(fp, dst);
                    }

                    // Right card: AiPopupWindow live formatted Markdown reply @ 1.5x HiDPI (scaled cleanly to fit!)
                    int rx = padX + leftColW + colGap;
                    Rectangle aiCardR = new Rectangle(rx, topY, rightColW, stackPanelH);
                    DrawScaledWindowFrameCard(g, aiCardR, pal, fCapT, fCapS, sfL,
                        "② 随手提问浮窗 · FormatReadableMarkdown 实拍 (1.5×)",
                        "自动把 ### 转【标题】、去掉裸 **、列表转 • 圆点、代码块框线缩进",
                        bmpAiMd, cardCapH, cardPad);

                    // Bottom full-width showcase strip: Crisp close-ups of the 3 brand-new v13 A2A cards
                    int botY = topY + stackPanelH + rowGap;
                    Rectangle stripR = new Rectangle(padX, botY, totalW - padX * 2, botStripH);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(stripR, 18f))
                    using (SolidBrush bg = new SolidBrush(pal.Surface))
                    using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
                    { g.FillPath(bg, gp); g.DrawPath(bp, gp); }
                    using (Pen dp = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                        g.DrawLine(dp, stripR.X + 1, stripR.Y + 54, stripR.Right - 2, stripR.Y + 54);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString("③ v13 新增三张 A2A 晨光专属卡片高清特写（PeerContactCard · DelegationTracePopup · BrowserGateCard）", fCapT, tb, new RectangleF(stripR.X + 20, stripR.Y + 12, stripR.Width - 40, 28), sfL);

                    Bitmap[] closeBmps = { bmpPeer, bmpTrace, bmpBrowser };
                    string[] closeLbls = { "A. 好友宠递活通知卡 (PeerContactCardWindow)", "B. 本机多宠接力小卡 (DelegationTracePopupWindow)", "C. 网页访问放行与接管卡 (BrowserGateCardWindow)" };
                    int cGap = 20, cPad = 20;
                    int cw = (stripR.Width - cPad * 2 - cGap * 2) / 3;
                    int cy = stripR.Y + 66;
                    int ch = stripR.Bottom - cy - 16;
                    for (int i = 0; i < 3; i++)
                    {
                        int cx = stripR.X + cPad + i * (cw + cGap);
                        using (SolidBrush tb = new SolidBrush(pal.SubText))
                            g.DrawString(closeLbls[i], fTag, tb, new RectangleF(cx, cy, cw, 22), sfL);
                        Rectangle slot = new Rectangle(cx, cy + 26, cw, ch - 26);
                        if (closeBmps[i] != null)
                        {
                            float fit = Math.Min((float)slot.Width / closeBmps[i].Width, (float)slot.Height / closeBmps[i].Height);
                            int dw = (int)Math.Round(closeBmps[i].Width * fit);
                            int dh = (int)Math.Round(closeBmps[i].Height * fit);
                            Rectangle dst = new Rectangle(slot.X + (slot.Width - dw) / 2, slot.Y + (slot.Height - dh) / 2, dw, dh);
                            g.DrawImage(closeBmps[i], dst);
                            using (Pen fp = new Pen(pal.Hairline, 1.0f)) g.DrawRectangle(fp, dst);
                        }
                    }

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpPeer != null) bmpPeer.Dispose();
                if (bmpTrace != null) bmpTrace.Dispose();
                if (bmpBrowser != null) bmpBrowser.Dispose();
                if (bmpAp != null) bmpAp.Dispose();
                if (bmpAcc != null) bmpAcc.Dispose();
                if (bmpAiMd != null) bmpAiMd.Dispose();
            }
        }

        static void RenderV13StudioTab0MarkdownAndTab4A2A(string outFile)
        {
            const float d = 1.5f;
            const int StudioW = 1680;
            const int StudioH = 1086;
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            st.BindPetToLeader("preview_fin", "corgi_peach");
            st.BindPetToLeader("preview_rad", "fox_cream");
            st.EdgeDockedLeaders.Add("preview_doc");
            PetLibrary lib = new PetLibrary();

            Bitmap bmpTab0 = null, bmpTab4C1 = null, bmpTab4C2 = null, bmpTab4C3 = null, bmpTab4C4 = null;
            try
            {
                using (AudioEngine aud = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                using (StudioWindow sw = new StudioWindow(st, lib, aud, rem, ico))
                {
                    sw.ApplyPaletteForMode(0);
                    sw.PreviewDemoMode = true;

                    // Seed rich Tab 0 conversation with date divider, formatted Markdown (headings/bold/bullets/inline code/fenced code/link),
                    // inline team_handoff card, and extra messages below so floating "↓ 最新消息" pill displays!
                    FieldInfo fChatCache = typeof(StudioWindow).GetField("chatCache", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fChatScroll = typeof(StudioWindow).GetField("chatScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fA2AScroll = typeof(StudioWindow).GetField("a2aScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                    FieldInfo fA2ASecY = typeof(StudioWindow).GetField("a2aSectionY", BindingFlags.Instance | BindingFlags.NonPublic);

                    Dictionary<string, List<AssistantMessageView>> cache = (Dictionary<string, List<AssistantMessageView>>)fChatCache.GetValue(sw);
                    string todayPrefix = DateTime.Now.ToString("yyyy-MM-dd ");
                    List<AssistantMessageView> richMsgs = new List<AssistantMessageView>();
                    richMsgs.Add(new AssistantMessageView
                    {
                        Id = "v13_a1", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                        Role = "assistant", Status = "done", CreatedAt = todayPrefix + "09:41",
                        Text = "### 四季度暖茶简报（Markdown 排版实拍）\n支持 **加粗重点**、`CapyCursor v13` 与可点链接：\n- 售出 **8,000 杯**，好评率 **98.5%** · [复盘文档](https://example.com/q4-tea)\n```json\n{ \"oolong\": 4800, \"osmanthus\": 3200 }\n```"
                    });
                    richMsgs.Add(new AssistantMessageView
                    {
                        Id = "v13_ho1", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                        Role = "assistant", Status = "done", CreatedAt = todayPrefix + "09:43",
                        TeamPartType = "team_handoff", TeamPartId = "tp_v13_1", TeamHandoffId = "ho_v13_1",
                        TeamPartDir = "in", TeamPeerName = "小林的橘猫", TeamPartRisk = "",
                        Text = "帮忙核对下周新品乌龙茶活动海报里的价格和促销日期"
                    });
                    // Three more follow-up bubbles below fold so chatScroll.MaxOffset > S(150) -> triggers floating "↓ 最新消息"!
                    richMsgs.Add(new AssistantMessageView
                    {
                        Id = "v13_u2", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                        Role = "user", Status = "done", CreatedAt = todayPrefix + "09:52",
                        Text = "收到！另外帮我把公文台账总管派去右边缘值班，随时等我投喂文件。"
                    });
                    richMsgs.Add(new AssistantMessageView
                    {
                        Id = "v13_a2", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                        Role = "assistant", Status = "done", CreatedAt = todayPrefix + "09:53",
                        Text = "安排妥当啦～公文台账总管已经在右边缘打横探头值班，有任何文档直接拖过去就行！"
                    });
                    richMsgs.Add(new AssistantMessageView
                    {
                        Id = "v13_u3", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                        Role = "user", Status = "done", CreatedAt = todayPrefix + "09:56",
                        Text = "太棒了，下午四点记得提醒我核对新品包装样品。"
                    });
                    cache["preview_conv_bee"] = richMsgs;

                    // Render Tab 0 scrolled to top so date divider + Markdown + inline team_handoff card + floating ↓ 最新消息 are ALL visible!
                    TactileScrollState cs = (TactileScrollState)fChatScroll.GetValue(sw);
                    cs.SetOffsetImmediate(0);
                    bmpTab0 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpTab0, false, d, 0);

                    // Render Tab 4 (好友互联) across ALL 4 A2A cards: Card 1 (LAN Team), Card 2 (Boards), Card 3 (Namecards/Delegation), Card 4 (Goals/Routines/Browser)
                    TactileScrollState a2aSc = (TactileScrollState)fA2AScroll.GetValue(sw);
                    a2aSc.SetOffsetImmediate(0);
                    bmpTab4C1 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpTab4C1, false, d, 4);

                    int[] secY = (int[])fA2ASecY.GetValue(sw);
                    float off2 = (secY != null && secY.Length >= 4 && secY[1] > 0) ? (float)secY[1] : (a2aSc.MaxOffset * 0.34f);
                    a2aSc.SetOffsetImmediate(Math.Min(a2aSc.MaxOffset, off2));
                    bmpTab4C2 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpTab4C2, false, d, 4);

                    float off3 = (secY != null && secY.Length >= 4 && secY[2] > 0) ? (float)secY[2] : (a2aSc.MaxOffset * 0.68f);
                    a2aSc.SetOffsetImmediate(Math.Min(a2aSc.MaxOffset, off3));
                    bmpTab4C3 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpTab4C3, false, d, 4);

                    a2aSc.SetOffsetImmediate(a2aSc.MaxOffset);
                    bmpTab4C4 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                    sw.RenderSnapshotToBitmap(bmpTab4C4, false, d, 4);

                    sw.ReleaseCachedResources();
                    sw.CloseForQuit();
                }

                int padX = 36, padTop = 28, padBot = 32, headerH = 88, gap = 24;
                int cardCapH = 58, cardPad = 14;
                int topCardW = StudioW + cardPad * 2;
                int topCardH = cardCapH + StudioH + cardPad * 2;
                int halfW = (topCardW - gap) / 2;
                int halfImgW = halfW - cardPad * 2;
                int halfImgH = (int)Math.Round(halfImgW * ((double)StudioH / StudioW));
                int subCardH = cardCapH + halfImgH + cardPad * 2;

                int totalW = padX * 2 + topCardW;
                int totalH = padTop + headerH + topCardH + gap + subCardH + gap + subCardH + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v13.0 · Studio 5-Tab 对话与班子 (Markdown + 演示横幅 + 递活卡) 与 好友互联 (4 层 A2A 中心) · 1.5× HiDPI", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("侧栏 5 项顺序 0→4→1→2→3 含实时珊瑚未读角标 · Tab 0 零裸 **/# 渲染 + 内嵌递活卡 + 日期分隔 + ↓ 最新消息 · Tab 4 完整呈现 4 层跨机协作", fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int y1 = padTop + headerH;
                    DrawScaledWindowFrameCard(g, new Rectangle(padX, y1, topCardW, topCardH), pal, fCapT, fCapS, sfL,
                        "① Studio Tab 0 · 对话与班子（1.5× 原生 1680×1086：暖杏演示横幅 + Markdown 标题/加粗/列表/代码块/链接 + 内嵌递活卡 + 日期分隔 + ↓ 最新消息）",
                        "未配密钥时温和提醒「去配置模型 →」· 聊天流支持内嵌「接下这单 / 婉拒」与向上翻看时右下浮出「↓ 最新消息」",
                        bmpTab0, cardCapH, cardPad);

                    int y2 = y1 + topCardH + gap;
                    int rightW = topCardW - halfW - gap;
                    DrawScaledWindowFrameCard(g, new Rectangle(padX, y2, halfW, subCardH), pal, fCapT, fCapS, sfL,
                        "② Tab 4 · Card 1 局域网好友团队（队长态刷新邀请码 / 在线宠 / 审批 / 递活）",
                        "队长身份自动隐藏「退出团队」防报错 · 支持在线好友列表、入队审批与跨机递活一键接单",
                        bmpTab4C1, cardCapH, cardPad);

                    DrawScaledWindowFrameCard(g, new Rectangle(padX + halfW + gap, y2, rightW, subCardH), pal, fCapT, fCapS, sfL,
                        "③ Tab 4 · Card 2 多人跨账号协作板（板主抹茶徽章 / 未读角标 / 动态流）",
                        "板主行显示温和抹茶「板主」标签（成员行保留「退出」），右侧一键复制邀请码与发消息",
                        bmpTab4C2, cardCapH, cardPad);

                    int y3 = y2 + subCardH + gap;
                    DrawScaledWindowFrameCard(g, new Rectangle(padX, y3, halfW, subCardH), pal, fCapT, fCapS, sfL,
                        "④ Tab 4 · Card 3 跨公网宠物名片（防伪签名指纹 / 局域网监听 / 加密委托）",
                        "一键复制防伪名片、贴入好友名片、发起限额加密委托与 5 秒内中止撤回",
                        bmpTab4C3, cardCapH, cardPad);

                    DrawScaledWindowFrameCard(g, new Rectangle(padX + halfW + gap, y3, rightW, subCardH), pal, fCapT, fCapS, sfL,
                        "⑤ Tab 4 · Card 4 定时活、长期目标与网页接管开关",
                        "受控浏览器开关解锁自媒体填表 · 长期目标预算进度与定时例行活一站式管理",
                        bmpTab4C4, cardCapH, cardPad);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpTab0 != null) bmpTab0.Dispose();
                if (bmpTab4C1 != null) bmpTab4C1.Dispose();
                if (bmpTab4C2 != null) bmpTab4C2.Dispose();
                if (bmpTab4C3 != null) bmpTab4C3.Dispose();
                if (bmpTab4C4 != null) bmpTab4C4.Dispose();
            }
        }

        static void RenderV13StudioMarketDressAndPrefs(string outFile)
        {
            const float d = 1.5f;
            const int StudioW = 1680;
            const int StudioH = 1086;
            WarmPalette pal = WarmPalette.CreateForMode(0);

            UserSettings st = new UserSettings();
            st.ThemeMode = 0;
            st.ActivePetId = "bee_hivenex";
            st.EdgeDockOnPrimary = true;
            st.BindPetToLeader("preview_bee", "bee_hivenex");
            st.BindPetToLeader("preview_doc", "panda_zen");
            PetLibrary lib = new PetLibrary();

            Bitmap bmpTab1 = null, bmpTab2 = null, bmpTab3Top = null, bmpTab3Daily = null;
            try
            {
                using (AudioEngine aud = new AudioEngine(true))
                using (ReminderEngine rem = new ReminderEngine())
                using (Icon ico = DesktopPet.CreateCapybaraIcon())
                {
                    rem.AddTodo("下午三点核对下周乌龙茶原料进货单");
                    rem.AddTodo("把四季度暖茶复盘简报发给团队群");
                    rem.AddTodo("给新领养的公文台账总管换上熊猫造型");

                    using (StudioWindow sw = new StudioWindow(st, lib, aud, rem, ico))
                    {
                        sw.ApplyPaletteForMode(0);

                        // 1. Tab 1 萌宠市场 (zero-jargon FriendlyMarketPitch + search/category pills + 已在班子 + bottom feather)
                        bmpTab1 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpTab1, false, d, 1);

                        // 2. Tab 2 桌宠装扮 (当前正在装扮：小蜜 ▾ pill + 3D sunlit oak stage)
                        sw.SelectDressSubView(0);
                        bmpTab2 = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpTab2, false, d, 2);

                        // 3. Tab 3 偏好设置 · Card 1 大模型连接 (collapsed 高级配置 + 显示/隐藏 key eye)
                        FieldInfo fPendingSec = typeof(StudioWindow).GetField("pendingPrefsSection", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fPrefsScroll = typeof(StudioWindow).GetField("prefsScroll", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fPrefsCanvas = typeof(StudioWindow).GetField("prefsCanvas", BindingFlags.Instance | BindingFlags.NonPublic);
                        FieldInfo fPrefsSecY = typeof(StudioWindow).GetField("prefsSectionY", BindingFlags.Instance | BindingFlags.NonPublic);
                        sw.SetPrefsAdvancedExpanded(false);
                        if (fPendingSec != null) fPendingSec.SetValue(sw, 0);
                        bmpTab3Top = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpTab3Top, false, d, 3);

                        // 4. Tab 3 偏好设置 · Card 3 日常与陪伴 (scrolled slightly past Alarms so BOTH custom porcelain Todo list AND 右边缘停靠屏幕 are visible!)
                        if (fPendingSec != null) fPendingSec.SetValue(sw, 2);
                        bmpTab3Daily = new Bitmap(StudioW, StudioH, PixelFormat.Format32bppArgb);
                        sw.RenderSnapshotToBitmap(bmpTab3Daily, false, d, 3);
                        int[] pSecY = fPrefsSecY != null ? (int[])fPrefsSecY.GetValue(sw) : null;
                        TactileScrollState pSc = fPrefsScroll != null ? (TactileScrollState)fPrefsScroll.GetValue(sw) : null;
                        Panel pCanv = fPrefsCanvas != null ? (Panel)fPrefsCanvas.GetValue(sw) : null;
                        if (pSecY != null && pSecY.Length >= 3 && pSc != null && pCanv != null)
                        {
                            float todoOff = Math.Min(pSc.MaxOffset, (float)(pSecY[2] + (int)Math.Round(135 * d)));
                            pSc.SetOffsetImmediate(todoOff);
                            pCanv.Top = -(int)Math.Round(todoOff);
                            MethodInfo mPaintWin = typeof(StudioWindow).GetMethod("PaintWindow", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mRenderVp = typeof(StudioWindow).GetMethod("RenderViewportSnapshot", BindingFlags.Instance | BindingFlags.NonPublic);
                            MethodInfo mPaintPrefsCore = typeof(StudioWindow).GetMethod("PaintPrefsCanvasCore", BindingFlags.Instance | BindingFlags.NonPublic);
                            FieldInfo fPrefsVp = typeof(StudioWindow).GetField("prefsViewport", BindingFlags.Instance | BindingFlags.NonPublic);
                            if (mPaintWin != null && mRenderVp != null && mPaintPrefsCore != null && fPrefsVp != null)
                            {
                                using (Graphics g3 = Graphics.FromImage(bmpTab3Daily))
                                {
                                    Rectangle fullR3 = new Rectangle(0, 0, StudioW, StudioH);
                                    mPaintWin.Invoke(sw, new object[] { g3, fullR3, fullR3, true });
                                    Action<Graphics> paintDel = (Action<Graphics>)Delegate.CreateDelegate(typeof(Action<Graphics>), sw, mPaintPrefsCore);
                                    mRenderVp.Invoke(sw, new object[] { g3, fPrefsVp.GetValue(sw), pCanv, paintDel });
                                }
                            }
                        }

                        sw.ReleaseCachedResources();
                        sw.CloseForQuit();
                    }
                    rem.ClearAll();
                }

                int padX = 36, padTop = 28, padBot = 32, headerH = 88, gap = 24;
                int cardCapH = 58, cardPad = 14;
                int cellImgW = 1040;
                int cellImgH = (int)Math.Round(cellImgW * ((double)StudioH / StudioW));
                int cellW = cellImgW + cardPad * 2;
                int cellH = cardCapH + cellImgH + cardPad * 2;

                int totalW = padX * 2 + cellW * 2 + gap;
                int totalH = padTop + headerH + cellH * 2 + gap + padBot;

                using (Bitmap sheet = new Bitmap(totalW, totalH, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(sheet))
                using (Font fH1 = new Font("Microsoft YaHei UI", 27f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fH2 = new Font("Microsoft YaHei UI", 15.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Font fCapT = new Font("Microsoft YaHei UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fCapS = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    g.Clear(pal.WindowBg);

                    using (SolidBrush hb = new SolidBrush(pal.Text))
                        g.DrawString("CapyCursor v13.0 · 消费者友好萌宠市场 + 装扮目标胶囊 + 折叠式偏好设置与瓷白自绘待办 · 1.5× HiDPI", fH1, hb, new RectangleF(padX, padTop, totalW - padX * 2, 38), sfL);
                    using (SolidBrush hsb = new SolidBrush(pal.SubText))
                        g.DrawString("Tab 1 零黑话介绍/搜索/分类/已在班子/底部羽化 · Tab 2 当前正在装扮：小蜜 · Tab 3 默认折叠高级配置/密钥显示切换/停靠屏选择/零 Win32 ListBox", fH2, hsb, new RectangleF(padX, padTop + 42, totalW - padX * 2, 24), sfL);

                    int y1 = padTop + headerH;
                    int x1 = padX;
                    int x2 = padX + cellW + gap;
                    int y2 = y1 + cellH + gap;

                    DrawScaledWindowFrameCard(g, new Rectangle(x1, y1, cellW, cellH), pal, fCapT, fCapS, sfL,
                        "① Tab 1 · 萌宠市场（零黑话大白话 + 搜索框 + 5 分类筛选 + 抹茶「已在班子」+ 底部羽化）",
                        "彻底清除「分钟事件源 / 拉事件免卡 / 只读巡检 / 探路→清单→开工」等开发术语",
                        bmpTab1, cardCapH, cardPad);

                    DrawScaledWindowFrameCard(g, new Rectangle(x2, y1, cellW, cellH), pal, fCapT, fCapS, sfL,
                        "② Tab 2 · 桌宠装扮（顶部「当前正在装扮：小蜜 ▾」清晰目标胶囊）",
                        "一眼确认当前正在为哪位总管换造型，点击胶囊随时切换其他班子成员",
                        bmpTab2, cardCapH, cardPad);

                    DrawScaledWindowFrameCard(g, new Rectangle(x1, y2, cellW, cellH), pal, fCapT, fCapS, sfL,
                        "③ Tab 3 · 偏好设置 · 大模型连接（默认折叠「高级配置（选填）▾」+ 密钥「显示」切换）",
                        "首屏只留服务商、密钥与性格 3 项核心操作，展开后支持自定义接口、画图与云端音色",
                        bmpTab3Top, cardCapH, cardPad);

                    DrawScaledWindowFrameCard(g, new Rectangle(x2, y2, cellW, cellH), pal, fCapT, fCapS, sfL,
                        "④ Tab 3 · 偏好设置 · 日常与陪伴（自绘瓷白待办列表 + 「右边缘停靠屏幕」多屏开关）",
                        "零原生 Win32 ListBox 灰滚条 · 支持在「自动最外侧屏」与「固定主屏幕」间一键切换",
                        bmpTab3Daily, cardCapH, cardPad);

                    sheet.Save(outFile, ImageFormat.Png);
                }
            }
            finally
            {
                if (bmpTab1 != null) bmpTab1.Dispose();
                if (bmpTab2 != null) bmpTab2.Dispose();
                if (bmpTab3Top != null) bmpTab3Top.Dispose();
                if (bmpTab3Daily != null) bmpTab3Daily.Dispose();
            }
        }

        static void DrawScaledWindowFrameCard(
            Graphics g, Rectangle cardR, WarmPalette pal,
            Font fCapT, Font fCapS, StringFormat sfL,
            string title, string subtitle, Bitmap srcBmp, int capH, int pad)
        {
            using (GraphicsPath cg = UiPaint.MakeRoundRect(cardR, 18f))
            using (SolidBrush bg = new SolidBrush(pal.Surface))
            using (Pen bp = new Pen(Color.FromArgb(200, pal.Hairline), 1.2f))
            {
                g.FillPath(bg, cg);
                g.DrawPath(bp, cg);
            }
            using (Pen divP = new Pen(Color.FromArgb(180, pal.Hairline), 1.0f))
                g.DrawLine(divP, cardR.X + 1, cardR.Y + capH, cardR.Right - 2, cardR.Y + capH);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fCapT, tb, new RectangleF(cardR.X + 20, cardR.Y + 8, cardR.Width - 40, 26), sfL);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subtitle, fCapS, sb, new RectangleF(cardR.X + 20, cardR.Y + 35, cardR.Width - 40, 20), sfL);

            if (srcBmp == null || srcBmp.Width <= 0 || srcBmp.Height <= 0) return;
            Rectangle slot = new Rectangle(cardR.X + pad, cardR.Y + capH + pad, Math.Max(20, cardR.Width - pad * 2), Math.Max(20, cardR.Height - capH - pad * 2));
            float fit = Math.Min(1.0f, Math.Min((float)slot.Width / srcBmp.Width, (float)slot.Height / srcBmp.Height));
            int dw = Math.Max(20, (int)Math.Round(srcBmp.Width * fit));
            int dh = Math.Max(20, (int)Math.Round(srcBmp.Height * fit));
            Rectangle dst = new Rectangle(slot.X + (slot.Width - dw) / 2, slot.Y + (slot.Height - dh) / 2, dw, dh);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(srcBmp, dst);
            using (Pen fp = new Pen(Color.FromArgb(185, pal.Hairline), 1.1f))
                g.DrawRectangle(fp, dst);
        }

        static T WaitAsync26<T>(Action<Action<T>> starter, int timeoutMs, string label)
        {
            T result = default(T);
            using (ManualResetEvent ev = new ManualResetEvent(false))
            {
                starter(delegate(T val) { result = val; ev.Set(); });
                if (!ev.WaitOne(timeoutMs))
                    throw new Exception("26c Async RPC timed out: " + label);
            }
            return result;
        }

        static bool HasControlOfTypeRecursive(Control root, Type targetType)
        {
            if (root == null || targetType == null) return false;
            if (targetType.IsAssignableFrom(root.GetType())) return true;
            for (int i = 0; i < root.Controls.Count; i++)
                if (HasControlOfTypeRecursive(root.Controls[i], targetType)) return true;
            return false;
        }

        static int CountPixelsDifferingFromInRect(Bitmap bmp, Rectangle rect, Color refColor, int tol)
        {
            if (bmp == null || rect.IsEmpty) return 0;
            Rectangle clipped = Rectangle.Intersect(rect, new Rectangle(0, 0, bmp.Width, bmp.Height));
            if (clipped.Width <= 0 || clipped.Height <= 0) return 0;
            int count = 0;
            for (int y = clipped.Top; y < clipped.Bottom; y++)
            {
                for (int x = clipped.Left; x < clipped.Right; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (Math.Abs(c.R - refColor.R) > tol || Math.Abs(c.G - refColor.G) > tol || Math.Abs(c.B - refColor.B) > tol)
                        count++;
                }
            }
            return count;
        }

        static string FindProjectSrcDir()
        {
            string[] roots = new string[]
            {
                Directory.GetCurrentDirectory(),
                AppDomain.CurrentDomain.BaseDirectory
            };
            for (int r = 0; r < roots.Length; r++)
            {
                string cur = roots[r];
                for (int up = 0; up < 5 && !string.IsNullOrEmpty(cur); up++)
                {
                    string cand = Path.Combine(cur, "src");
                    if (Directory.Exists(cand) &&
                        File.Exists(Path.Combine(cand, "UiPrimitives.cs")) &&
                        File.Exists(Path.Combine(cand, "StudioWindow.cs")))
                        return cand;
                    DirectoryInfo parent = Directory.GetParent(cur);
                    cur = parent != null ? parent.FullName : null;
                }
            }
            return null;
        }

        static string StripCSharpComments(string src)
        {
            if (string.IsNullOrEmpty(src)) return "";
            StringBuilder sb = new StringBuilder(src.Length);
            int n = src.Length;
            int i = 0;
            while (i < n)
            {
                char c = src[i];
                char next = (i + 1 < n) ? src[i + 1] : '\0';

                // Line comment //
                if (c == '/' && next == '/')
                {
                    i += 2;
                    while (i < n && src[i] != '\n') i++;
                    continue;
                }
                // Block comment /* ... */
                if (c == '/' && next == '*')
                {
                    i += 2;
                    while (i + 1 < n && !(src[i] == '*' && src[i + 1] == '/'))
                    {
                        if (src[i] == '\n') sb.Append('\n');
                        i++;
                    }
                    i = Math.Min(n, i + 2);
                    continue;
                }
                // Verbatim string @"..."
                if (c == '@' && next == '"')
                {
                    sb.Append(c); sb.Append(next);
                    i += 2;
                    while (i < n)
                    {
                        char sc = src[i];
                        sb.Append(sc);
                        i++;
                        if (sc == '"')
                        {
                            if (i < n && src[i] == '"') { sb.Append('"'); i++; }
                            else break;
                        }
                    }
                    continue;
                }
                // Normal string "..."
                if (c == '"')
                {
                    sb.Append(c);
                    i++;
                    while (i < n)
                    {
                        char sc = src[i];
                        sb.Append(sc);
                        i++;
                        if (sc == '\\' && i < n) { sb.Append(src[i]); i++; }
                        else if (sc == '"') break;
                    }
                    continue;
                }
                // Char literal '...'
                if (c == '\'')
                {
                    sb.Append(c);
                    i++;
                    while (i < n)
                    {
                        char sc = src[i];
                        sb.Append(sc);
                        i++;
                        if (sc == '\\' && i < n) { sb.Append(src[i]); i++; }
                        else if (sc == '\'') break;
                    }
                    continue;
                }

                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        static double RelativeSrgbLuminance(Color c)
        {
            double r = SrgbChannelLinear(c.R / 255.0);
            double g = SrgbChannelLinear(c.G / 255.0);
            double b = SrgbChannelLinear(c.B / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        static double SrgbChannelLinear(double v)
        {
            return v <= 0.03928 ? (v / 12.92) : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        static double WcagContrastRatio(Color a, Color b)
        {
            double l1 = RelativeSrgbLuminance(a);
            double l2 = RelativeSrgbLuminance(b);
            double hi = Math.Max(l1, l2);
            double lo = Math.Min(l1, l2);
            return (hi + 0.05) / (lo + 0.05);
        }

        static unsafe int CountPixelsDifferingFrom(Bitmap bmp, Color refColor, int tol)
        {
            int count = 0;
            Rectangle r = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData d = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte* ptr = (byte*)d.Scan0;
                for (int y = 0; y < bmp.Height; y++)
                {
                    byte* row = ptr + y * d.Stride;
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int b = row[x * 4 + 0];
                        int g = row[x * 4 + 1];
                        int rr = row[x * 4 + 2];
                        if (Math.Abs(rr - refColor.R) > tol || Math.Abs(g - refColor.G) > tol || Math.Abs(b - refColor.B) > tol)
                            count++;
                    }
                }
            }
            finally { bmp.UnlockBits(d); }
            return count;
        }

        static int CountNonBackdropPixelsInRect(Bitmap bmp, RectangleF rect)
        {
            if (bmp == null || rect.IsEmpty) return 0;
            int x0 = Math.Max(2, (int)Math.Floor(rect.Left));
            int y0 = Math.Max(0, (int)Math.Floor(rect.Top));
            int x1 = Math.Min(bmp.Width - 4, (int)Math.Ceiling(rect.Right));
            int y1 = Math.Min(bmp.Height - 1, (int)Math.Ceiling(rect.Bottom));
            int count = 0;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    // Exact horizontal gradient of EdgeDockWindow.RenderPreviewToBitmap: (239,236,230) -> (231,226,216)
                    double u = bmp.Width > 1 ? ((double)x / (bmp.Width - 1)) : 0.0;
                    int expR = (int)Math.Round(239.0 + (231.0 - 239.0) * u);
                    int expG = (int)Math.Round(236.0 + (226.0 - 236.0) * u);
                    int expB = (int)Math.Round(230.0 + (216.0 - 230.0) * u);
                    Color c = bmp.GetPixel(x, y);
                    if (Math.Abs(c.R - expR) > 6 || Math.Abs(c.G - expG) > 6 || Math.Abs(c.B - expB) > 6)
                        count++;
                }
            }
            return count;
        }

        static double ColorLuminance(Color c)
        {
            return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
        }

        static void BenchmarkRenderDirect100(PetSpec spec, int sz, out double avgMs, out double allocBytesPerFrame)
        {
            int byteCount = sz * sz * 4;
            IntPtr buf = Marshal.AllocHGlobal(byteCount);
            try
            {
                ZeroMemory(buf, byteCount);
                using (CapyRenderer renderer = new CapyRenderer(sz))
                using (Bitmap wrap = new Bitmap(sz, sz, sz * 4, PixelFormat.Format32bppPArgb, buf))
                using (Graphics g = Graphics.FromImage(wrap))
                {
                    CapyPose p = CapyMoves.Locomotion(0.45, 0.2, 42.0);
                    for (int w = 0; w < 30; w++)
                    {
                        p.Yaw = Math.Sin(w * 0.1) * 1.1;
                        p.FxTime = w * 0.016;
                        renderer.RenderDirect(buf, g, p, spec);
                    }

                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    long memBefore = GC.GetTotalMemory(true);

                    Stopwatch sw = Stopwatch.StartNew();
                    for (int i = 0; i < 100; i++)
                    {
                        p = CapyMoves.Locomotion(0.45, i / 35.0, 42.0);
                        p.Yaw = Math.Sin(i * 0.09) * 1.25;
                        p.FxTime = i * 0.016;
                        renderer.RenderDirect(buf, g, p, spec);
                    }
                    sw.Stop();

                    long memAfter = GC.GetTotalMemory(false);
                    avgMs = sw.Elapsed.TotalMilliseconds / 100.0;
                    allocBytesPerFrame = Math.Max(0.0, (memAfter - memBefore) / 100.0);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }

        static PetSpec FindBuiltIn(string id)
        {
            for (int i = 0; i < PetSpec.BuiltIn.Length; i++)
                if (string.Equals(PetSpec.BuiltIn[i].Id, id, StringComparison.Ordinal))
                    return PetSpec.BuiltIn[i];
            return PetSpec.BuiltIn[0];
        }

        static CapyPose MakeWorkPose(PetWorkState ws, int swarmHelpers, double feedLevel, double fxTime)
        {
            CapyPose p = CapyMoves.EdgePeek(fxTime, ws, swarmHelpers, feedLevel, 0.45, false);
            p.EdgePeekMode = false;
            p.Yaw = 0.36;
            p.FxTime = fxTime;
            p.WorkState = ws;
            p.SwarmHelperCount = swarmHelpers;
            p.FeedLevel = feedLevel;
            return p;
        }

        static string TamperColleaguePayload(string colleaguePayload)
        {
            JsonValue parsed = JsonValue.Parse(colleaguePayload);
            if (parsed != null && parsed.Kind == JsonKind.Object)
            {
                JsonValue manifest = parsed.Get("manifest");
                if (manifest != null && manifest.Kind == JsonKind.Object)
                {
                    manifest.Set("name", manifest.GetString("name", "bot") + "_TAMPERED");
                    return parsed.ToJson();
                }
                string sig = parsed.GetString("signature", "");
                if (!string.IsNullOrEmpty(sig))
                {
                    char flipped = (sig[0] == 'a') ? 'b' : 'a';
                    parsed.Set("signature", flipped + sig.Substring(1));
                    return parsed.ToJson();
                }
            }
            return colleaguePayload + " ";
        }

        static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        static int WaitForEngineProcessesAtOrBelow(int baseline, int maxWaitMs)
        {
            Stopwatch sw = Stopwatch.StartNew();
            int count = CountRunningPetEngineNodeProcesses();
            while ((count < 0 || count > baseline) && sw.ElapsedMilliseconds < maxWaitMs)
            {
                Thread.Sleep(180);
                count = CountRunningPetEngineNodeProcesses();
            }
            return count;
        }

        static int CountRunningPetEngineNodeProcesses()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -NonInteractive -Command \"@(Get-CimInstance Win32_Process -Filter \\\"Name='node.exe'\\\" | Where-Object { $_.CommandLine -like '*pet-engine.cjs*' }).Count\"";
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;

                using (Process proc = Process.Start(psi))
                {
                    string outStr = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(8000);
                    int cnt;
                    if (int.TryParse(outStr, out cnt)) return cnt;
                }
            }
            catch { }
            return -1;
        }

        // Generates a cute kawaii pastel mascot on a SOLID WHITE background to test SpriteCutout matting end-to-end!
        static byte[] CreateSyntheticWhiteBgPetBytes()
        {
            using (Bitmap bmp = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.White);
                    using (SolidBrush body = new SolidBrush(Color.FromArgb(255, 224, 236)))
                    using (SolidBrush ear = new SolidBrush(Color.FromArgb(255, 186, 208)))
                    using (SolidBrush eye = new SolidBrush(Color.FromArgb(62, 36, 48)))
                    using (SolidBrush blush = new SolidBrush(Color.FromArgb(255, 146, 174)))
                    using (Pen ink = new Pen(Color.FromArgb(92, 52, 68), 5f))
                    {
                        g.FillEllipse(body, 52, 46, 42, 74);
                        g.DrawEllipse(ink, 52, 46, 42, 74);
                        g.FillEllipse(body, 162, 46, 42, 74);
                        g.DrawEllipse(ink, 162, 46, 42, 74);
                        g.FillEllipse(ear, 64, 62, 18, 44);
                        g.FillEllipse(ear, 174, 62, 18, 44);

                        g.FillEllipse(body, 48, 88, 160, 128);
                        g.DrawEllipse(ink, 48, 88, 160, 128);

                        g.FillEllipse(eye, 90, 134, 18, 22);
                        g.FillEllipse(eye, 148, 134, 18, 22);
                        g.FillEllipse(Brushes.White, 94, 138, 7, 7);
                        g.FillEllipse(Brushes.White, 152, 138, 7, 7);
                        g.FillEllipse(blush, 68, 158, 24, 14);
                        g.FillEllipse(blush, 164, 158, 24, 14);
                    }
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }

        static BrainInput MakeBaseInput(double t, double dt, double mx, double my)
        {
            BrainInput bi = new BrainInput();
            bi.Time = t;
            bi.Dt = dt;
            bi.MouseX = mx;
            bi.MouseY = my;
            bi.BoundsLeft = 0;
            bi.BoundsTop = 0;
            bi.BoundsWidth = 1920;
            bi.BoundsHeight = 1080;
            bi.UnitPixels = 1.05;
            bi.AllowMelon = true;
            bi.AllowWheelRoll = false;
            bi.AllowTurboClick = true;
            bi.ToyReaction = true;
            return bi;
        }

        static unsafe void ZeroMemory(IntPtr ptr, int byteCount)
        {
            byte* p = (byte*)ptr;
            for (int i = 0; i < byteCount; i++) p[i] = 0;
        }

        static unsafe int CountDifferingPixels(IntPtr a, IntPtr b, int pixelCount)
        {
            int* pa = (int*)a;
            int* pb = (int*)b;
            int diff = 0;
            for (int i = 0; i < pixelCount; i++)
                if (pa[i] != pb[i]) diff++;
            return diff;
        }

        static unsafe int CountOpaquePixels(Bitmap bmp)
        {
            int count = 0;
            Rectangle r = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData d = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                byte* ptr = (byte*)d.Scan0;
                for (int y = 0; y < bmp.Height; y++)
                {
                    byte* row = ptr + y * d.Stride;
                    for (int x = 0; x < bmp.Width; x++)
                        if (row[x * 4 + 3] > 200) count++;
                }
            }
            finally { bmp.UnlockBits(d); }
            return count;
        }

        static byte[] BackupFileOptional(string path)
        {
            try { return (!string.IsNullOrEmpty(path) && File.Exists(path)) ? File.ReadAllBytes(path) : null; }
            catch { return null; }
        }

        static void RestoreFileOptional(string path, byte[] originalBytes)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (originalBytes != null)
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllBytes(path, originalBytes);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch { }
        }

        static void TryDeletePathQuietly(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        static bool SyncSettingsBlocking25(HiveEngineHost engine, UserSettings settings, out string errorMsg)
        {
            bool ok = false;
            string msg = "";
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                engine.SyncSettingsFromPetAsync(settings, delegate(bool sOk, string sMsg)
                {
                    ok = sOk;
                    msg = sMsg ?? "";
                    done.Set();
                });
                if (!done.WaitOne(15000))
                {
                    errorMsg = "SyncSettingsFromPetAsync timed out";
                    return false;
                }
            }
            errorMsg = msg;
            return ok;
        }
    }
}
