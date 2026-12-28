using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CapyCursor
{
    // Data model for one standby/working leader pet peeking from the outer screen edge.
    internal sealed class EdgeDockSlot
    {
        public string BotId = "";
        public string Name = "";
        public string Role = "";
        public PetSpec Spec;
        public PetWorkState WorkState = PetWorkState.None;
        public int SwarmHelperCount = 0;
        public string StatusLine = "";
        public string PeerPingLabel = "";
        public double HoverMix = 0.0;
        public double FeedMix = 0.0;
        public double IntroBounce = 0.0;
        public double NuzzleMix = 0.0;
        public int NuzzleStyle = 0;

        internal PetGrip Grip;
        internal double ProtrusionCur = 0.44;
        internal double AimY, DesiredAimY, WatchMix, Inward;
        internal bool LastWatching;
        internal int LastAimBucket;
        internal double DragVisualX, DragVisualY, DragVelX, DragVelY, PhaseSeed;
        internal double RubAccumX, RubAccumY, RubWindowTimer, NuzzleHoldTimer, NuzzleSessionTime;
        internal int RubLastDirX, RubLastDirY, RubReversals;
        internal bool NuzzleActive, HasEverNuzzled, HasLastHoverPt;
        internal Point LastHoverLocalPt;
        internal RectangleF LastPeerPingPillRect, LastTraceBadgeRect, LastHoverCardRect;

        internal Bitmap CachedBmp;
        internal int CachedSize;
        internal Rectangle CachedInk;
        internal CapyPose PaintedPose;
        internal double LastRenderTime = -10.0;
        internal string LastSpecId = "";
        internal PetWorkState LastWorkState = PetWorkState.None;
        internal int LastHelperCount = -1;
        internal int LastHoverBucket = -1;
        internal int LastFeedBucket = -1;
        internal int LastUprightBucket = -1;
        internal int LastNuzzleBucket = -1;
        internal int LastNuzzleStyle = -1;
        internal bool LastDockOnLeft, LastReady;

        internal bool Matches(EdgeDockSlot src)
        {
            // 持续中的动画属于当前窗口。只有更强的动画请求才需要重新合并。
            return src != null && !string.IsNullOrEmpty(BotId) && BotId == src.BotId
                && Name == (string.IsNullOrWhiteSpace(src.Name) ? I18n.T("助手", "Assistant") : src.Name.Trim())
                && Role == (src.Role ?? "") && ReferenceEquals(Spec, src.Spec ?? PetSpec.BuiltIn[0])
                && WorkState == src.WorkState && SwarmHelperCount == Math.Max(0, src.SwarmHelperCount)
                && StatusLine == (src.StatusLine ?? "") && PeerPingLabel == (src.PeerPingLabel ?? "")
                && HoverMix >= src.HoverMix && FeedMix >= src.FeedMix
                && IntroBounce >= src.IntroBounce && NuzzleMix >= src.NuzzleMix;
        }

        internal void CopyStateFrom(EdgeDockSlot prev, EdgeDockSlot src)
        {
            Grip = prev.Grip;
            HoverMix = Math.Max(src.HoverMix, prev.HoverMix);
            FeedMix = Math.Max(src.FeedMix, prev.FeedMix);
            IntroBounce = Math.Max(src.IntroBounce, prev.IntroBounce);
            NuzzleMix = Math.Max(src.NuzzleMix, prev.NuzzleMix);
            NuzzleStyle = prev.NuzzleStyle;
            ProtrusionCur = prev.ProtrusionCur;
            AimY = prev.AimY;
            WatchMix = prev.WatchMix;
            Inward = prev.Inward;
            DesiredAimY = prev.DesiredAimY;
            LastAimBucket = prev.LastAimBucket;
            DragVisualX = prev.DragVisualX;
            DragVisualY = prev.DragVisualY;
            DragVelX = prev.DragVelX;
            DragVelY = prev.DragVelY;
            PhaseSeed = prev.PhaseSeed;
            RubAccumX = prev.RubAccumX;
            RubAccumY = prev.RubAccumY;
            RubLastDirX = prev.RubLastDirX;
            RubLastDirY = prev.RubLastDirY;
            RubReversals = prev.RubReversals;
            RubWindowTimer = prev.RubWindowTimer;
            NuzzleHoldTimer = prev.NuzzleHoldTimer;
            NuzzleSessionTime = prev.NuzzleSessionTime;
            NuzzleActive = prev.NuzzleActive;
            HasEverNuzzled = prev.HasEverNuzzled;
            HasLastHoverPt = prev.HasLastHoverPt;
            LastHoverLocalPt = prev.LastHoverLocalPt;
            LastPeerPingPillRect = prev.LastPeerPingPillRect;
            LastTraceBadgeRect = prev.LastTraceBadgeRect;
            LastHoverCardRect = prev.LastHoverCardRect;
            // 自定义形象重新载入后，标识可能相同，图片却已变化。
            if (!ReferenceEquals(Spec, prev.Spec)) prev.DisposeCache();
            CachedBmp = prev.CachedBmp;
            CachedSize = prev.CachedSize;
            CachedInk = prev.CachedInk;
            PaintedPose = prev.PaintedPose;
            LastRenderTime = prev.LastRenderTime;
            LastSpecId = prev.LastSpecId;
            LastWorkState = prev.LastWorkState;
            LastHelperCount = prev.LastHelperCount;
            LastHoverBucket = prev.LastHoverBucket;
            LastFeedBucket = prev.LastFeedBucket;
            LastUprightBucket = prev.LastUprightBucket;
            LastNuzzleBucket = prev.LastNuzzleBucket;
            LastNuzzleStyle = prev.LastNuzzleStyle;
            LastDockOnLeft = prev.LastDockOnLeft;
            LastReady = prev.LastReady;
            prev.CachedBmp = null;
        }

        internal void DisposeCache()
        {
            if (CachedBmp != null) { CachedBmp.Dispose(); CachedBmp = null; }
            CachedSize = 0;
            CachedInk = Rectangle.Empty;
            LastRenderTime = -10.0;
        }
    }

    // Per-pixel alpha layered frosted porcelain-white edge-peeking dock hosting up to 10 leader pets.
    // Zero WS_EX_TRANSPARENT: Alpha == 0 passes clicks through; Alpha > 0 catches hover, click, drag-out & OLE drops.
    // Idle 0% CPU dirty-frame skip: skips all painting and Present when slots are calm and unchanged.
    internal sealed class EdgeDockWindow : Form
    {
        public const int MaxSlots = 10;

        const float BaseWindowWidth = 304f;
        const float BaseCollapsedWidth = 32f;
        const float BaseCollapsedHeight = 64f;
        const float BaseTopMargin = 156f;
        const float BaseBottomMargin = 80f;
        const float BaseDragThreshold = 110f;
        const double DragStartDistancePx = 8.0;
        const double ControlsGraceSeconds = 0.65;
        const double ControlsHitThreshold = 0.15;

        // Daylight porcelain-white stationery tokens (zero dark mode anywhere)
        static readonly Color PorcelainFill = Color.FromArgb(255, 253, 249);  // #FFFDF9
        static readonly Color PorcelainHover = Color.FromArgb(247, 239, 228); // #F7EFE4
        static readonly Color PorcelainBorder = Color.FromArgb(223, 213, 199);// #DFD5C7
        static readonly Color EspressoInk = Color.FromArgb(52, 44, 38);       // #342C26
        static readonly Color MutedInk = Color.FromArgb(120, 110, 101);       // #786E65
        static readonly Color CaramelDash = Color.FromArgb(212, 126, 58);     // #D47E3A
        static readonly Color FeedCreamFill = Color.FromArgb(255, 251, 242);  // #FFFBF2
        static readonly Color FeedApricotBdr = Color.FromArgb(218, 138, 72);  // #DA8A48
        static readonly Color PeerCoral = Color.FromArgb(224, 108, 66);       // #E06C42
        static readonly Color PeerCreamFill = Color.FromArgb(255, 249, 243);  // #FFF9F3
        static readonly Color PeerDeepInk = Color.FromArgb(148, 56, 32);      // #943820
        static readonly Color WarmShadowInk = Color.FromArgb(58, 42, 28);

        internal struct LayoutMetrics
        {
            public int CanvasW, CanvasH, TopPillY, StackStartY, SlotPitch, DrawPetSize, RenderPetSize;
            public float Dpi, DragThresholdX;
            public bool DockOnLeft, Collapsed, ShowRecall;
            public RectangleF CollapseBtnRect, RecallBtnRect, CollapsedTabRect, EdgeRimHoverRect, ControlsKeepRect;
        }

        public event Action<string> LeaderClicked;
        internal event Action<PetSpec> RequestSizePicker;
        int petSizeAdjust;
        public event Action<string> LeaderRequestOpenChat;
        public event Action<string> LeaderRequestOpenHandbook;
        public event Action<string, Point, bool> LeaderDraggedOut;
        public event Action<string> LeaderPromoteToMain;
        public event Action<string> LeaderRequestFeedDialog;
        public event Action<string> LeaderRequestExportEgg;
        public event Action<string> LeaderRequestHideToBack;
        public event Action<string, ClipboardManager.PastedAttachment> DroppedOnLeader;
        public event Action RequestRecallMainPet;
        public event Action<string> SlotPeerAlertClicked;
        public event Action<string> SlotTraceClicked;

        public bool DockOnLeft { get { return dockOnLeft; } }
        public bool DockOnPrimaryScreen
        {
            get { return dockOnPrimaryScreen; }
            set
            {
                if (IsDisposed || shuttingDown || dockOnPrimaryScreen == value) return;
                dockOnPrimaryScreen = value;
                InvalidateAllSlotCaches();
                RecalculateAnchorMetrics();
                forceDirty = true;
                WakeAnimation();
                RenderNowIfVisible();
            }
        }
        public bool IsCollapsed { get { return collapsed; } }
        public bool ShowRecallButton { get { return showRecallButton; } }
        public float DragThresholdPx { get { return BaseDragThreshold * currentDpi; } }

        readonly List<EdgeDockSlot> slots = new List<EdgeDockSlot>();
        readonly LayeredDibSurface surface = new LayeredDibSurface();
        readonly Timer tickTimer = new Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();

        CapyRenderer petRenderer;
        WarmPalette palette = WarmPalette.CreateForMode(0);

        Rectangle anchorWorkArea;
        internal Point AnchorPoint
        {
            get { return new Point(anchorWorkArea.Left + anchorWorkArea.Width / 2, anchorWorkArea.Top + anchorWorkArea.Height / 2); }
        }
        int surfaceW, surfaceH, winScreenX, winScreenY, themeMode;
        float currentDpi = 1.0f;
        bool dockOnLeft, dockOnPrimaryScreen, showRecallButton, bossHidden, collapsed, shuttingDown;
        bool stealthCapture = true;

        int hoveredSlotIndex = -1, pressedSlotIndex = -1, oleDragSlotIndex = -1;
        bool hoverCollapseBtn, hoverRecallBtn, hoverEdgeRimZone, hoverTraceBadge, isDraggingOut, dragCrossedThreshold, oleDragActive;
        double collapsedHoverMix, controlsRevealMix, controlsGraceTimer, dragLineMix, lastFrameTime, lastRaiseTime;
        Point pressDownScreen;
        bool altHeld, holdAtDrop;
        double downTime;
        CarriedPetWindow carriedPet;
        int previousDragX;
        internal bool IsPulling { get { return pressedSlotIndex >= 0; } }

        PointerDrag pointerDrag;
        string watchedBot;

        internal void BeginPointerDrag(string mainId, Point at, bool polling = false)
        {
            // 实际按下总是新手势。轮询只补上起点，不能每一帧重置它。
            if ((polling && pointerDrag.Down) || pressedSlotIndex >= 0 || altHeld || collapsed || !Visible || slots.Count == 0) return;
            watchedBot = FindSlotIndex(mainId) >= 0 ? mainId : slots[0].BotId;
            pointerDrag.Begin(at);
            WakeAnimation();
        }

        int DragAim(out double inward, out double vertical)
        {
            inward = vertical = 0;
            if (!pointerDrag.Down) return -1;
            Point pt = Cursor.Position;
            bool down = !altHeld && pressedSlotIndex < 0 && !showRecallButton && EdgeMouseShortcut.LeftDown;
            if (!pointerDrag.Update(down, pt, currentDpi)) return -1;
            int i = FindSlotIndex(watchedBot);
            if (i < 0) return -1;
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
            double dx = (dockOnLeft ? pt.X - winScreenX : winScreenX + surfaceW - pt.X) - layout.DrawPetSize * 0.1;
            double dy = pt.Y - winScreenY - layout.StackStartY - (i + 0.5) * layout.SlotPitch;
            double soften = layout.DrawPetSize * 0.18;
            double dist = Math.Sqrt(dx * dx + dy * dy + soften * soften);
            inward = dx / dist;
            vertical = dy / dist;
            return i;
        }

        void EndPointerDrag()
        {
            pointerDrag = new PointerDrag();
            for (int i = 0; i < slots.Count; i++)
            {
                EdgeDockSlot s = slots[i];
                if (s.WatchMix > 0) s.WatchMix = s.Inward = s.AimY = 0;
            }
        }

        internal void SetAltHeld(bool held)
        {
            if (altHeld == held || shuttingDown || IsDisposed) return;
            altHeld = held;
            if (held) EndPointerDrag();
            WakeAnimation();
        }

        void ReleaseCarriedPet()
        {
            if (carriedPet == null) return;
            carriedPet.Dispose();
            carriedPet = null;
            forceDirty = true;
        }


        long lastFrameSignature, lastHoverSignature;
        int lastSteadyHover = -1;
        const double SlotFramePeriod = 0.015;
        bool hasRenderedFrame, forceDirty = true;

        readonly StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        public EdgeDockWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AllowDrop = true;

            RecalculateAnchorMetrics();

            lastFrameTime = clock.Elapsed.TotalSeconds;
            tickTimer.Interval = 500;
            tickTimer.Tick += OnFrameTick;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TOOLWINDOW | Win32Ui.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Ui.WM_MOUSEACTIVATE) { m.Result = new IntPtr(Win32Ui.MA_NOACTIVATE); return; }
            base.WndProc(ref m);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
            forceDirty = true;
            if (ShouldBeVisible()) RenderAndPresent(clock.Elapsed.TotalSeconds);
            if (!bossHidden && ShouldBeVisible() && !shuttingDown) tickTimer.Start();
        }

        void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed || shuttingDown) return;
            Action refresh = delegate
            {
                if (IsDisposed || shuttingDown) return;
                RecalculateAnchorMetrics();
                InvalidateAllSlotCaches();
                forceDirty = true;
                WakeAnimation();
            };
            if (IsHandleCreated) { try { BeginInvoke(refresh); } catch { } }
            else RecalculateAnchorMetrics();
        }

        // ==================== PUBLIC API ====================

        bool SlotsUnchanged(List<EdgeDockSlot> incoming)
        {
            int count = incoming == null ? 0 : Math.Min(MaxSlots, incoming.Count);
            if (count != slots.Count) return false;
            for (int i = 0; i < count; i++)
                if (!slots[i].Matches(incoming[i])) return false;
            return true;
        }

        public void SetSlots(List<EdgeDockSlot> incoming)
        {
            if (IsDisposed || shuttingDown) return;

            if (SlotsUnchanged(incoming))
            {
                // 仍检查任务栏、缩放和屏幕位置，静止时保留原有画面和低频计时器。
                SyncVisibilityAndGeometry();
                if (forceDirty) RenderNowIfVisible();
                return;
            }

            Dictionary<string, EdgeDockSlot> prevById = new Dictionary<string, EdgeDockSlot>(StringComparer.Ordinal);
            for (int i = 0; i < slots.Count; i++)
                if (!string.IsNullOrEmpty(slots[i].BotId) && !prevById.ContainsKey(slots[i].BotId))
                    prevById[slots[i].BotId] = slots[i];

            string prevHovId = (hoveredSlotIndex >= 0 && hoveredSlotIndex < slots.Count) ? slots[hoveredSlotIndex].BotId : null;
            string prevPrsId = (pressedSlotIndex >= 0 && pressedSlotIndex < slots.Count) ? slots[pressedSlotIndex].BotId : null;
            string prevOleId = (oleDragSlotIndex >= 0 && oleDragSlotIndex < slots.Count) ? slots[oleDragSlotIndex].BotId : null;

            List<EdgeDockSlot> nextList = new List<EdgeDockSlot>();
            bool hasNewArrival = false;
            if (incoming != null)
            {
                int limit = Math.Min(MaxSlots, incoming.Count);
                for (int i = 0; i < limit; i++)
                {
                    EdgeDockSlot src = incoming[i];
                    if (src == null) continue;
                    EdgeDockSlot item = new EdgeDockSlot
                    {
                        BotId = src.BotId ?? "",
                        Name = string.IsNullOrWhiteSpace(src.Name) ? I18n.T("助手", "Assistant") : src.Name.Trim(),
                        Role = src.Role ?? "",
                        Spec = src.Spec ?? PetSpec.BuiltIn[0],
                        WorkState = src.WorkState,
                        SwarmHelperCount = Math.Max(0, src.SwarmHelperCount),
                        StatusLine = src.StatusLine ?? "",
                        PeerPingLabel = src.PeerPingLabel ?? ""
                    };
                    EdgeDockSlot prev;
                    if (!string.IsNullOrEmpty(item.BotId) && prevById.TryGetValue(item.BotId, out prev))
                        item.CopyStateFrom(prev, src);
                    else
                    {
                        hasNewArrival = true;
                        item.HoverMix = MathUtil.Clamp01(src.HoverMix);
                        item.FeedMix = MathUtil.Clamp01(src.FeedMix);
                        item.IntroBounce = src.IntroBounce > 0.01 ? MathUtil.Clamp01(src.IntroBounce) : 1.0;
                        item.NuzzleMix = MathUtil.Clamp01(src.NuzzleMix);
                        item.NuzzleStyle = ((src.NuzzleStyle % 4) + 4) % 4;
                        item.ProtrusionCur = 0.12;
                        item.PhaseSeed = (i * 1.37) % 6.283;
                    }
                    nextList.Add(item);
                }
            }

            InvalidateAllSlotCaches();
            slots.Clear();
            slots.AddRange(nextList);

            if (slots.Count == 0)
            {
                hoverCollapseBtn = hoverRecallBtn = hoverEdgeRimZone = false;
                controlsRevealMix = controlsGraceTimer = collapsedHoverMix = 0.0;
            }
            else if (collapsed && hasNewArrival)
            {
                collapsed = false;
                collapsedHoverMix = 0.0;
            }

            hoveredSlotIndex = FindSlotIndex(prevHovId);
            pressedSlotIndex = FindSlotIndex(prevPrsId);
            if (pressedSlotIndex < 0) { ReleaseCarriedPet(); isDraggingOut = dragCrossedThreshold = false; if (Capture) Capture = false; }
            oleDragSlotIndex = FindSlotIndex(prevOleId);

            forceDirty = true;
            SyncVisibilityAndGeometry();
            WakeAnimation();
            RenderNowIfVisible();
        }

        public void SetPetSizeAdjust(int value)
        {
            value = PetSizing.Clamp(value);
            if (IsDisposed || shuttingDown || petSizeAdjust == value) return;
            petSizeAdjust = value;
            InvalidateAllSlotCaches();
            RecalculateAnchorMetrics();
            forceDirty = true;
            RenderNowIfVisible();
        }

        public void SetDockSide(bool leftSide)
        {
            if (IsDisposed || shuttingDown || dockOnLeft == leftSide) return;
            dockOnLeft = leftSide;
            InvalidateAllSlotCaches();
            RecalculateAnchorMetrics();
            forceDirty = true;
            WakeAnimation();
            RenderNowIfVisible();
        }

        public void SetThemeMode(int mode) { ApplyPaletteForMode(mode); }
        public void ApplyTheme(bool dark) { ApplyPaletteForMode(0); }

        public void ApplyPaletteForMode(int mode)
        {
            if (IsDisposed || shuttingDown) return;
            int nextMode = WarmPalette.NormalizeMode(mode);
            if (themeMode == nextMode) return;
            themeMode = nextMode;
            palette = WarmPalette.CreateForMode(themeMode);
            forceDirty = true;
            RenderNowIfVisible();
        }

        public void SetStealth(bool stealth)
        {
            if (IsDisposed || shuttingDown) return;
            stealthCapture = stealth;
            if (IsHandleCreated) Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
        }

        public void SetShowRecallButton(bool show)
        {
            if (IsDisposed || shuttingDown || showRecallButton == show) return;
            showRecallButton = show;
            forceDirty = true;
            SyncVisibilityAndGeometry();
            RenderNowIfVisible();
        }

        public void SetBossHidden(bool hidden)
        {
            if (IsDisposed || shuttingDown) return;
            if (bossHidden == hidden && Visible == ShouldBeVisible() && tickTimer.Enabled == Visible) return;
            bossHidden = hidden;
            if (bossHidden)
            {
                CancelActiveDrag();
                CloseContextMenuIfOpen();
                hoverCollapseBtn = hoverRecallBtn = hoverEdgeRimZone = false;
                hoveredSlotIndex = -1;
                controlsRevealMix = controlsGraceTimer = 0.0;
                ClearAllSlotNuzzleTracking(true);
                HideAndRelease();
                return;
            }
            SyncVisibilityAndGeometry();
            if (ShouldBeVisible())
            {
                if (IsHandleCreated) Win32Ui.ApplyStealthAffinity(Handle, stealthCapture);
                EnsureTopMost();
                forceDirty = true;
                lastFrameTime = clock.Elapsed.TotalSeconds;
                WakeAnimation();
                RenderNowIfVisible();
            }
        }

        // 以展开时主宠所在的位置为准。主宠被拖出后，仍要为它预留一格。
        LayoutMetrics GetSlotLayout(string botId, out int idx, out int safeTop)
        {
            idx = FindSlotIndex(botId);
            int targetCount = slots.Count;
            if (idx < 0) { idx = Math.Min(MaxSlots - 1, slots.Count); targetCount = Math.Min(MaxSlots, slots.Count + 1); }

            int safeH;
            ComputeSafeBand(anchorWorkArea, currentDpi, targetCount, out safeTop, out safeH);
            return ComputeScaledLayout(Math.Max(240, (int)Math.Round(BaseWindowWidth * currentDpi)), safeH, currentDpi, targetCount, false, showRecallButton, dockOnLeft, petSizeAdjust);
        }

        internal static int PetDrawSize(float dpi, float pitch = float.MaxValue, int adjust = 0)
        {
            return CapyRenderer.ClampPixelSize((int)Math.Round(Math.Min(118 * dpi * PetSizing.Factor(adjust), pitch * 1.40f)));
        }

        internal int GetPlacedSize100(string botId)
        {
            int idx, top;
            LayoutMetrics layout = GetSlotLayout(botId, out idx, out top);
            return PetSizing.PlacedSizeFor(layout.DrawPetSize, layout.Dpi, petSizeAdjust);
        }

        internal int GetFollowSize(string botId, float dpi)
        {
            int idx, top;
            LayoutMetrics layout = GetSlotLayout(botId, out idx, out top);
            // 跨屏跟随时按鼠标所在屏幕的缩放显示，沿用边缘容纳多位助手时的间距。
            if (dpi == layout.Dpi) return layout.DrawPetSize;
            return PetDrawSize(dpi, layout.SlotPitch * dpi / layout.Dpi, petSizeAdjust);
        }

        // 主助手到达后排在首位。落点与真正画出的第一帧探头姿势共用同一套布局。
        internal Point GetLandingPoint(string botId, bool first)
        {
            RecalculateAnchorMetrics();
            int idx, safeTop;
            LayoutMetrics m = GetSlotLayout(botId, out idx, out safeTop);
            if (first && FindSlotIndex(botId) < 0) idx = 0;
            RectangleF pet = ComputeSlotPetRect(m, idx, 0.12, 0, 0);
            int left = dockOnLeft ? anchorWorkArea.Left : anchorWorkArea.Right - m.CanvasW;
            return new Point(left + (int)Math.Round(pet.Left + pet.Width * CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits),
                safeTop + (int)Math.Round(pet.Top + pet.Height * CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits));
        }

        // 切走槽位前读取屏幕上的位置和最后画出的姿势，探头、按 Alt 和多只并排时都从原处起跑。
        internal bool TryGetRecallStart(string botId, out Point start, out CapyPose pose, out float dpi)
        {
            int idx = FindSlotIndex(string.IsNullOrEmpty(botId) ? "__local_main__" : botId);
            start = Point.Empty; pose = new CapyPose(); dpi = currentDpi;
            if (idx < 0 || surfaceW <= 0 || surfaceH <= 0) return false;
            EdgeDockSlot slot = slots[idx];
            double now = clock.Elapsed.TotalSeconds + slot.PhaseSeed;
            if (collapsed)
            {
                start = new Point(dockOnLeft ? anchorWorkArea.Left : anchorWorkArea.Right, winScreenY + surfaceH / 2);
                pose = CapyMoves.EdgePeek(now, slot.WorkState, slot.SwarmHelperCount, 0, 0, dockOnLeft);
                return true;
            }
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count,
                false, showRecallButton, dockOnLeft, petSizeAdjust);
            RectangleF pet = ComputeSlotPetRect(layout, idx, slot.ProtrusionCur, slot.DragVisualX, slot.DragVisualY);
            start = new Point(winScreenX + (int)Math.Round(pet.Left + pet.Width * CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits),
                winScreenY + (int)Math.Round(pet.Top + pet.Height * CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits));
            pose = slot.PaintedPose.EdgePeekMode && slot.PaintedPose.EdgeDockOnLeft == dockOnLeft
                ? slot.PaintedPose
                : CapyMoves.EdgePeek(now, slot.WorkState, slot.SwarmHelperCount, slot.FeedMix, slot.HoverMix, dockOnLeft);
            return true;
        }

        public Point GetSlotEntryPoint(string botId)
        {
            RecalculateAnchorMetrics();
            int idx, safeTop;
            LayoutMetrics layout = GetSlotLayout(botId, out idx, out safeTop);
            int slotCenterY = safeTop + layout.StackStartY + (int)Math.Round((idx + 0.5) * layout.SlotPitch);
            int insetPx = (int)Math.Round(26f * currentDpi);
            return new Point(dockOnLeft ? (anchorWorkArea.Left + insetPx) : (anchorWorkArea.Right - insetPx), slotCenterY);
        }

        // Headless visual verification renderer for SelfVerify (--render-preview & --test).
        // Always renders on a sunlit warm-cream daylight desktop backdrop (#EFECE6) — zero dark mode!
        public void RenderPreviewToBitmap(Bitmap target, List<EdgeDockSlot> sampleSlots, bool dark, bool showDragLine, int dragSlotIdx)
        {
            if (target == null || target.Width < 32 || target.Height < 32) return;

            WarmPalette previewPal = WarmPalette.CreateForMode(themeMode);
            float previewDpi = (float)MathUtil.Clamp(target.Width / 304.0, 0.85, 2.2);

            List<EdgeDockSlot> list = new List<EdgeDockSlot>();
            if (sampleSlots != null && sampleSlots.Count > 0)
            {
                int limit = Math.Min(MaxSlots, sampleSlots.Count);
                for (int i = 0; i < limit; i++)
                {
                    EdgeDockSlot src = sampleSlots[i];
                    if (src == null) continue;
                    EdgeDockSlot clone = new EdgeDockSlot
                    {
                        BotId = src.BotId ?? ("slot_" + i),
                        Name = string.IsNullOrWhiteSpace(src.Name) ? (I18n.T("助手 ", "Assistant ") + (i + 1)) : src.Name,
                        Role = src.Role ?? "",
                        Spec = src.Spec ?? PetSpec.BuiltIn[i % PetSpec.BuiltIn.Length],
                        WorkState = src.WorkState,
                        SwarmHelperCount = Math.Max(0, src.SwarmHelperCount),
                        StatusLine = src.StatusLine ?? "",
                        PeerPingLabel = src.PeerPingLabel ?? "",
                        HoverMix = MathUtil.Clamp01(src.HoverMix),
                        FeedMix = MathUtil.Clamp01(src.FeedMix),
                        IntroBounce = MathUtil.Clamp01(src.IntroBounce),
                        NuzzleMix = MathUtil.Clamp01(src.NuzzleMix),
                        NuzzleStyle = ((src.NuzzleStyle % 4) + 4) % 4,
                        PhaseSeed = i * 1.15
                    };
                    clone.ProtrusionCur = ComputeTargetProtrusion(clone);
                    list.Add(clone);
                }
            }
            else
            {
                list.Add(new EdgeDockSlot { BotId = "preview_0", Name = I18n.T("小蜜总管", "Honey"), Spec = PetSpec.BuiltIn[0], WorkState = PetWorkState.Typing, StatusLine = I18n.T("整理文档中...", "Organizing…"), HoverMix = 1.0, ProtrusionCur = 0.78 });
            }

            int effDragIdx = showDragLine && list.Count > 0 ? (dragSlotIdx >= 0 && dragSlotIdx < list.Count ? dragSlotIdx : 0) : -1;
            bool dragActive = effDragIdx >= 0;
            if (dragActive)
            {
                EdgeDockSlot ds = list[effDragIdx];
                ds.HoverMix = 1.0; ds.ProtrusionCur = 0.78;
                ds.DragVisualX = 76.0 * previewDpi; ds.DragVisualY = -6.0 * previewDpi;
            }

            double previewControlsMix = showDragLine ? 1.0 : 0.0;
            LayoutMetrics layout = ComputeLayout(target.Width, target.Height, previewDpi, list.Count, false, true, dockOnLeft);
            using (CapyRenderer previewRenderer = new CapyRenderer(layout.RenderPetSize))
            using (Graphics g = Graphics.FromImage(target))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = UiFonts.Rendering;

                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, target.Width, target.Height),
                    Color.FromArgb(239, 236, 230), Color.FromArgb(231, 226, 216), LinearGradientMode.Horizontal))
                    g.FillRectangle(bgBrush, 0, 0, target.Width, target.Height);

                float edgeX = dockOnLeft ? 1f : (target.Width - 1.5f);
                using (Pen bezel = new Pen(Color.FromArgb(140, PorcelainBorder), 2f))
                    g.DrawLine(bezel, edgeX, 0, edgeX, target.Height);

                PaintDockScene(g, layout, previewPal, list, previewRenderer, 1.25, false, false, previewControlsMix, false, 0.0,
                    effDragIdx, dragActive, false, dragActive ? 1.0 : 0.0, false, false);
            }
        }

        public void CloseForQuit()
        {
            shuttingDown = true;
            tickTimer.Stop();
            CloseContextMenuIfOpen();
            Hide();
            Close();
        }

        // ==================== MULTI-MONITOR EDGE & LAYOUT ====================

        static Screen PickOutermostScreen(bool leftSide) { return PickOutermostScreen(leftSide, false); }

        static Screen PickOutermostScreen(bool leftSide, bool primaryOnly)
        {
            if (primaryOnly) return Screen.PrimaryScreen;
            Screen[] all = Screen.AllScreens;
            if (all == null || all.Length == 0) return Screen.PrimaryScreen;
            Screen best = all[0];
            for (int i = 1; i < all.Length; i++)
            {
                Screen c = all[i];
                bool better = leftSide
                    ? (c.Bounds.Left < best.Bounds.Left || (c.Bounds.Left == best.Bounds.Left && (c.Primary || c.WorkingArea.Height > best.WorkingArea.Height)))
                    : (c.Bounds.Right > best.Bounds.Right || (c.Bounds.Right == best.Bounds.Right && (c.Primary || c.WorkingArea.Height > best.WorkingArea.Height)));
                if (better) best = c;
            }
            return best;
        }

        internal static void ComputeSafeBand(Rectangle wa, float dpi, int count, out int top, out int height)
        {
            int topM = (int)Math.Round(BaseTopMargin * dpi);
            int botM = (int)Math.Round(BaseBottomMargin * dpi);
            height = wa.Height - topM - botM;
            if (height < (int)Math.Round(200f * dpi))
            {
                topM = Math.Max(16, (int)Math.Round(36f * dpi));
                height = Math.Max(160, wa.Height - (int)Math.Round(72f * dpi));
            }
            // 多宠优先借用上下留白，保留操作空间。预计落点和实际展示走同一套计算。
            if (count > 0)
            {
                int minPitch = Math.Max(44, (int)Math.Round(48f * dpi));
                int needed = (int)Math.Ceiling(29f * dpi) + (int)Math.Ceiling(10f * dpi) + 4
                    + Math.Min(MaxSlots, count) * minPitch;
                int available = Math.Max(1, wa.Height - (int)Math.Ceiling(16f * dpi));
                int expanded = Math.Min(available, Math.Max(needed, height));
                if (expanded != height)
                {
                    height = expanded;
                    topM = (int)Math.Round((wa.Height - height) * BaseTopMargin / (BaseTopMargin + BaseBottomMargin));
                }
            }
            top = wa.Top + topM;
        }

        void RecalculateAnchorMetrics()
        {
            anchorWorkArea = PickOutermostScreen(dockOnLeft, dockOnPrimaryScreen).WorkingArea;
            Point probe = new Point(dockOnLeft ? anchorWorkArea.Left + 8 : anchorWorkArea.Right - 8, anchorWorkArea.Top + anchorWorkArea.Height / 2);
            float detected = DesktopPet.DetectDpi(probe);
            currentDpi = (detected >= 0.75f && detected <= 4.0f) ? detected : 1.0f;

            int safeTop, safeH;
            ComputeSafeBand(anchorWorkArea, currentDpi, collapsed ? 0 : slots.Count, out safeTop, out safeH);

            int newW = collapsed ? Math.Max(26, (int)Math.Round(BaseCollapsedWidth * currentDpi)) : Math.Max(240, (int)Math.Round(BaseWindowWidth * currentDpi));
            int newH = collapsed ? Math.Max(56, (int)Math.Round(BaseCollapsedHeight * currentDpi)) : safeH;
            int newX = dockOnLeft ? anchorWorkArea.Left : (anchorWorkArea.Right - newW);
            int newY = collapsed ? (safeTop + (int)Math.Round(16f * currentDpi)) : safeTop;

            if (!collapsed && slots.Count > 0)
            {
                // 只保留宠物栈和上下拖动所需的空间。用两次布局的偏移差保持所有屏幕坐标不变。
                double factor = PetSizing.Factor(petSizeAdjust);
                int compact = Math.Min(safeH, (int)Math.Ceiling((360 * Math.Max(.9, factor) + 92 * slots.Count * factor) * currentDpi));
                if (compact < safeH)
                {
                    LayoutMetrics full = ComputeScaledLayout(newW, safeH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
                    LayoutMetrics crop = ComputeScaledLayout(newW, compact, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
                    if (full.SlotPitch == crop.SlotPitch)
                    {
                        newY += full.StackStartY - crop.StackStartY;
                        newH = compact;
                    }
                }
            }

            if (newX != winScreenX || newY != winScreenY || newW != surfaceW || newH != surfaceH) forceDirty = true;
            winScreenX = newX; winScreenY = newY; surfaceW = newW; surfaceH = newH;

            if (!IsHandleCreated) { Size = new Size(surfaceW, surfaceH); Location = new Point(winScreenX, winScreenY); }
        }

        static LayoutMetrics ComputeLayout(int canvasW, int canvasH, float dpi, int slotCount, bool isCollapsed, bool showRecall, bool leftSide)
        {
            return ComputeScaledLayout(canvasW, canvasH, dpi, slotCount, isCollapsed, showRecall, leftSide, 0);
        }

        internal static LayoutMetrics ComputeScaledLayout(int canvasW, int canvasH, float dpi, int slotCount, bool isCollapsed, bool showRecall, bool leftSide, int adjust)
        {
            LayoutMetrics m = new LayoutMetrics
            {
                CanvasW = canvasW, CanvasH = canvasH, Dpi = dpi, DockOnLeft = leftSide, Collapsed = isCollapsed, ShowRecall = showRecall,
                DragThresholdX = leftSide ? (BaseDragThreshold * dpi) : (canvasW - BaseDragThreshold * dpi)
            };

            if (isCollapsed)
            {
                float restW = 10f * dpi, tabH = 52f * dpi, ty = Math.Max(4f * dpi, (canvasH - tabH) * 0.5f);
                m.CollapsedTabRect = leftSide ? new RectangleF(0f, ty, restW, tabH) : new RectangleF(canvasW - restW, ty, restW, tabH);
                return m;
            }

            int count = Math.Min(MaxSlots, Math.Max(0, slotCount));
            float pillH = 23f * dpi, edgePad = 4f * dpi, gap = 4f * dpi, collapseW = 49f * dpi, recallW = showRecall ? 54f * dpi : 0f;
            int topPillZone = (int)Math.Ceiling(pillH + 6f * dpi);
            int availForSlots = Math.Max(1, canvasH - topPillZone - (int)Math.Ceiling(10f * dpi));

            int desiredPitch = (int)Math.Round(92 * dpi * PetSizing.Factor(adjust));
            int slotPitch = count > 0 ? Math.Min(desiredPitch, Math.Max(1, availForSlots / count)) : desiredPitch;
            int topOffset = Math.Max(4, (int)Math.Round((canvasH - (topPillZone + count * slotPitch)) * 0.24));

            m.TopPillY = topOffset;
            m.StackStartY = topOffset + topPillZone;
            m.SlotPitch = slotPitch;
            m.DrawPetSize = PetDrawSize(dpi, slotPitch, adjust);
            m.RenderPetSize = Math.Max(96, Math.Min(320, (int)Math.Round(m.DrawPetSize * 1.08f)));

            float zoneY = Math.Max(0f, topOffset - 4f * dpi);
            float rimH = topPillZone + 14f * dpi;
            float keepH = topPillZone + 20f * dpi;
            if (leftSide)
            {
                m.CollapseBtnRect = new RectangleF(edgePad, topOffset, collapseW, pillH);
                if (showRecall) m.RecallBtnRect = new RectangleF(m.CollapseBtnRect.Right + gap, topOffset, recallW, pillH);
                float spanW = showRecall ? (m.RecallBtnRect.Right + 6f * dpi) : (m.CollapseBtnRect.Right + 6f * dpi);
                m.EdgeRimHoverRect = new RectangleF(0f, zoneY, 16f * dpi, rimH);
                m.ControlsKeepRect = new RectangleF(0f, zoneY, spanW, keepH);
            }
            else
            {
                m.CollapseBtnRect = new RectangleF(canvasW - edgePad - collapseW, topOffset, collapseW, pillH);
                if (showRecall) m.RecallBtnRect = new RectangleF(m.CollapseBtnRect.Left - gap - recallW, topOffset, recallW, pillH);
                float leftBound = showRecall ? (m.RecallBtnRect.Left - 6f * dpi) : (m.CollapseBtnRect.Left - 6f * dpi);
                m.EdgeRimHoverRect = new RectangleF(canvasW - 16f * dpi, zoneY, 16f * dpi, rimH);
                m.ControlsKeepRect = new RectangleF(leftBound, zoneY, canvasW - leftBound, keepH);
            }
            return m;
        }

        // 到达屏幕边缘后腰部不再随悬停、投喂一起平移。只有实际拖动才会把整只拉出来。
        internal static double BodyReveal(double response)
        {
            return MathUtil.Lerp(0.12, 0.315, MathUtil.Clamp01((response - 0.12) / 0.32));
        }

        static RectangleF ComputeSlotPetRect(LayoutMetrics layout, int idx, double protrusion, double dragOffsetX, double dragOffsetY)
        {
            protrusion = BodyReveal(protrusion);
            float drawSz = layout.DrawPetSize, bodySpan = drawSz * 0.56f, frontInset = drawSz * 0.25f;
            float centerY = layout.StackStartY + (idx + 0.5f) * layout.SlotPitch + (float)dragOffsetY;
            float left = layout.DockOnLeft
                ? (float)(protrusion * bodySpan - (drawSz - frontInset) + dragOffsetX)
                : (float)(layout.CanvasW - protrusion * bodySpan - frontInset - dragOffsetX);
            return new RectangleF(left, centerY - drawSz * 0.52f, drawSz, drawSz);
        }

        static double ComputeTargetProtrusion(EdgeDockSlot slot)
        {
            double baseP;
            if (slot.WorkState == PetWorkState.PeerPing) baseP = 0.78;
            else if (slot.WorkState == PetWorkState.PeerSend) baseP = 0.68;
            else if (slot.WorkState != PetWorkState.None || slot.SwarmHelperCount > 0) baseP = 0.62;
            else baseP = 0.44;

            double hoverTarget = (slot.WorkState == PetWorkState.PeerPing) ? 0.86 : 0.78;
            double withHover = MathUtil.Lerp(baseP, hoverTarget, MathUtil.Clamp01(slot.HoverMix));
            double withFeed = MathUtil.Lerp(withHover, 0.96, MathUtil.Clamp01(slot.FeedMix));
            return withFeed + Math.Sin(MathUtil.Clamp01(slot.IntroBounce) * Math.PI) * 0.12;
        }

        // ==================== VISIBILITY, ANIMATION & IDLE DIRTY-FRAME SKIP ====================

        bool ShouldBeVisible() { return !bossHidden && !shuttingDown && slots.Count > 0; }

        void HideAndRelease()
        {
            EndPointerDrag();
            tickTimer.Stop();
            if (Visible) Hide();
            surface.Release();
            if (petRenderer != null) { petRenderer.Dispose(); petRenderer = null; }
            InvalidateAllSlotCaches();
            forceDirty = true;
        }

        void SyncVisibilityAndGeometry()
        {
            RecalculateAnchorMetrics();
            if (!ShouldBeVisible()) { HideAndRelease(); return; }
            if (!Visible && !shuttingDown) { Show(); Win32Ui.ApplyStealthAffinity(Handle, stealthCapture); EnsureTopMost(); forceDirty = true; }
            if (!tickTimer.Enabled && IsHandleCreated) tickTimer.Start();
        }

        void WakeAnimation()
        {
            if (IsDisposed || shuttingDown || !ShouldBeVisible()) return;
            if (tickTimer.Interval != 15) { lastFrameTime = clock.Elapsed.TotalSeconds; tickTimer.Interval = 15; }
            if (IsHandleCreated && !tickTimer.Enabled) { lastFrameTime = clock.Elapsed.TotalSeconds; tickTimer.Start(); }
        }

        void RenderNowIfVisible() { if (!IsDisposed && !shuttingDown && IsHandleCreated && Visible) RenderAndPresent(clock.Elapsed.TotalSeconds); }

        void UpdateEdgeRimHoverFromCursor()
        {
            if (!Visible || bossHidden || shuttingDown || collapsed || slots.Count == 0 || pressedSlotIndex >= 0 || oleDragActive)
            {
                hoverEdgeRimZone = false;
                return;
            }
            Point scr = Cursor.Position;
            Point loc = new Point(scr.X - winScreenX, scr.Y - winScreenY);
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
            RectangleF probeZone = (controlsRevealMix >= ControlsHitThreshold) ? layout.ControlsKeepRect : layout.EdgeRimHoverRect;
            // 捕获期间可能收不到 MouseLeave，松手后不能一直保留悬停高帧率。
            if (loc.X < 0 || loc.X >= surfaceW || loc.Y < 0 || loc.Y >= surfaceH)
            {
                hoveredSlotIndex = -1;
                hoverCollapseBtn = hoverRecallBtn = hoverTraceBadge = false;
            }
            bool inZone = probeZone.Contains(loc.X, loc.Y);
            if (inZone != hoverEdgeRimZone)
            {
                hoverEdgeRimZone = inZone;
                if (inZone) controlsGraceTimer = ControlsGraceSeconds;
            }
        }

        void OnFrameTick(object sender, EventArgs e)
        {
            if (IsDisposed || shuttingDown || bossHidden || !Visible) { tickTimer.Stop(); return; }
            double now = clock.Elapsed.TotalSeconds;
            double dt = now - lastFrameTime;
            if (dt < 0.004) return;
            if (dt > 0.12) dt = 0.12;
            lastFrameTime = now;

            UpdateEdgeRimHoverFromCursor();
            bool needsFast = StepAnimations(dt);
            if (isDraggingOut && pressedSlotIndex >= 0 && pressedSlotIndex < slots.Count)
            {
                EdgeDockSlot lifted = slots[pressedSlotIndex];
                if (carriedPet == null)
                    carriedPet = new CarriedPetWindow(GetFollowSize(lifted.BotId, currentDpi), stealthCapture);
                carriedPet.PaintAt(Cursor.Position, now, lifted.Spec, lifted.Grip);
            }
            RenderAndPresent(now);

            if (now - lastRaiseTime > 2.0) { lastRaiseTime = now; EnsureTopMost(); }
            int targetInterval = needsFast ? 15 : (pointerDrag.Down ? 40 : 500);
            if (tickTimer.Interval != targetInterval) tickTimer.Interval = targetInterval;
        }

        bool StepAnimations(double dt)
        {
            bool fast = false;
            double mixK = MathUtil.DampFactor(14.0, dt);
            double fastK = MathUtil.DampFactor(18.0, dt);
            double leanOut = MathUtil.DampFactor(10.8, dt), leanBack = MathUtil.DampFactor(8.5, dt);

            if (collapsed)
            {
                hoverEdgeRimZone = false;
                controlsRevealMix = controlsGraceTimer = 0.0;
                double targetHov = hoverCollapseBtn ? 1.0 : 0.0;
                collapsedHoverMix += (targetHov - collapsedHoverMix) * mixK;
                if (Math.Abs(targetHov - collapsedHoverMix) <= 0.004) collapsedHoverMix = targetHov; else fast = true;
                for (int i = 0; i < slots.Count; i++)
                    if (slots[i].WorkState != PetWorkState.None || slots[i].SwarmHelperCount > 0) { fast = true; break; }
                return fast;
            }

            bool wantsControlsNow = (hoveredSlotIndex >= 0 || hoverCollapseBtn || hoverRecallBtn || hoverEdgeRimZone || pressedSlotIndex >= 0 || isDraggingOut);
            if (wantsControlsNow)
            {
                controlsGraceTimer = ControlsGraceSeconds;
                fast = true;
            }
            else if (controlsGraceTimer > 0.0)
            {
                controlsGraceTimer = Math.Max(0.0, controlsGraceTimer - dt);
                if (controlsGraceTimer > 0.0) fast = true;
            }

            double targetControls = (wantsControlsNow || controlsGraceTimer > 0.0) ? 1.0 : 0.0;
            double ctrlK = targetControls > controlsRevealMix ? MathUtil.DampFactor(16.0, dt) : MathUtil.DampFactor(11.0, dt);
            controlsRevealMix += (targetControls - controlsRevealMix) * ctrlK;
            if (Math.Abs(targetControls - controlsRevealMix) <= 0.004) controlsRevealMix = targetControls; else fast = true;

            if (oleDragActive || oleDragSlotIndex >= 0) fast = true;

            double inward, vertical;
            int watching = DragAim(out inward, out vertical);
            double targetLine = isDraggingOut ? 1.0 : 0.0;
            dragLineMix += (targetLine - dragLineMix) * fastK;
            if (Math.Abs(targetLine - dragLineMix) <= 0.004) dragLineMix = targetLine; else fast = true;

            for (int i = 0; i < slots.Count; i++)
            {
                EdgeDockSlot s = slots[i];
                double targetHover = (i == hoveredSlotIndex || i == pressedSlotIndex) ? 1.0 : 0.0;
                double targetFeed = (oleDragActive && i == oleDragSlotIndex) ? 1.0 : 0.0;

                double aim = targetHover > 0 && !isDraggingOut ? s.DesiredAimY : 0;
                if (watching == i || s.WatchMix > 0)
                {
                    double target = watching == i && !oleDragActive ? 1 : 0;
                    s.WatchMix += (target - s.WatchMix) * mixK;
                    if (Math.Abs(target - s.WatchMix) < .005) s.WatchMix = target; else fast = true;
                    s.Inward += (inward - s.Inward) * fastK;
                    if (Math.Abs(inward - s.Inward) > .008) fast = true;
                    if (target > 0) aim = vertical;
                }
                s.AimY += (aim - s.AimY) * fastK;
                if (Math.Abs(aim - s.AimY) < .008) s.AimY = aim; else fast = true;
                s.HoverMix += (targetHover - s.HoverMix) * (targetHover > 0 ? leanOut : leanBack);
                s.FeedMix += (targetFeed - s.FeedMix) * fastK;
                if (Math.Abs(targetHover - s.HoverMix) <= 0.004) s.HoverMix = targetHover; else fast = true;
                if (Math.Abs(targetFeed - s.FeedMix) <= 0.004) s.FeedMix = targetFeed; else fast = true;

                bool canNuzzle = (i == hoveredSlotIndex && watching != i && !isDraggingOut && !oleDragActive && pressedSlotIndex < 0 && s.FeedMix < 0.08);
                if (s.RubWindowTimer > 0.0)
                {
                    s.RubWindowTimer = Math.Max(0.0, s.RubWindowTimer - dt);
                    if (s.RubWindowTimer <= 0.0)
                    {
                        s.RubReversals = 0;
                        s.RubLastDirX = s.RubLastDirY = 0;
                        s.RubAccumX = s.RubAccumY = 0.0;
                    }
                }
                if (canNuzzle && s.NuzzleActive)
                {
                    s.NuzzleHoldTimer = Math.Max(0.0, s.NuzzleHoldTimer - dt);
                    if (s.NuzzleHoldTimer <= 0.0)
                    {
                        s.NuzzleActive = false;
                        s.NuzzleSessionTime = 0.0;
                    }
                    else
                    {
                        s.NuzzleSessionTime += dt;
                        if (s.NuzzleSessionTime >= 2.4)
                        {
                            s.NuzzleSessionTime = 0.0;
                            s.NuzzleStyle = (s.NuzzleStyle + 1) % 4;
                        }
                    }
                }
                else
                {
                    s.NuzzleActive = false;
                    s.NuzzleHoldTimer = 0.0;
                    s.NuzzleSessionTime = 0.0;
                }

                double targetNuzzle = (canNuzzle && s.NuzzleActive) ? 1.0 : 0.0;
                double nuzK = targetNuzzle > s.NuzzleMix ? MathUtil.DampFactor(16.0, dt) : leanBack;
                s.NuzzleMix += (targetNuzzle - s.NuzzleMix) * nuzK;
                if (Math.Abs(targetNuzzle - s.NuzzleMix) <= 0.004) s.NuzzleMix = targetNuzzle; else fast = true;
                if (s.NuzzleMix > 0.004 || s.NuzzleActive || s.NuzzleHoldTimer > 0.004) fast = true;

                if (s.IntroBounce > 0.0) { s.IntroBounce = Math.Max(0.0, s.IntroBounce - dt * 2.4); if (s.IntroBounce > 0.0) fast = true; }

                bool grabbed = i == pressedSlotIndex && (isDraggingOut || clock.Elapsed.TotalSeconds - downTime > 0.095);
                double motion = 0;
                if (grabbed)
                {
                    int x = Cursor.Position.X;
                    motion = x - previousDragX;
                    previousDragX = x;
                }
                if (s.Grip.Step(dt, altHeld, grabbed, motion) || i == pressedSlotIndex) fast = true;
                double targetP = ComputeTargetProtrusion(s);
                if (altHeld) targetP = Math.Max(targetP, 0.67);
                s.ProtrusionCur += (targetP - s.ProtrusionCur) * mixK;
                if (Math.Abs(targetP - s.ProtrusionCur) <= 0.002) s.ProtrusionCur = targetP; else fast = true;

                if (!(isDraggingOut && i == pressedSlotIndex))
                {
                    if (Math.Abs(s.DragVisualX) > 0.25 || Math.Abs(s.DragVelX) > 0.5 || Math.Abs(s.DragVisualY) > 0.25 || Math.Abs(s.DragVelY) > 0.5)
                    {
                        s.DragVelX += (-220.0 * s.DragVisualX - 18.5 * s.DragVelX) * dt;
                        s.DragVelY += (-220.0 * s.DragVisualY - 18.5 * s.DragVelY) * dt;
                        s.DragVisualX = Math.Max(-6.0 * currentDpi, s.DragVisualX + s.DragVelX * dt);
                        s.DragVisualY += s.DragVelY * dt;
                        fast = true;
                    }
                    else { s.DragVisualX = s.DragVisualY = s.DragVelX = s.DragVelY = 0.0; }
                }

                if (s.WorkState != PetWorkState.None || s.SwarmHelperCount > 0) fast = true;
            }
            return fast;
        }

        bool HasActiveMotion()
        {
            // 抓出后只有指针旁的小窗口需要逐帧更新。边缘提示条的变化已计入帧签名。
            if (oleDragActive) return true;
            for (int i = 0; i < slots.Count; i++)
            {
                EdgeDockSlot s = slots[i];
                if (i == pressedSlotIndex && carriedPet != null) continue;
                if (s.Grip.Moving || s.WorkState != PetWorkState.None || s.SwarmHelperCount > 0 || s.HoverMix > 0.004 || s.FeedMix > 0.004 ||
                    s.NuzzleMix > 0.004 || s.NuzzleActive || s.NuzzleHoldTimer > 0.004 ||
                    s.IntroBounce > 0.004 || Math.Abs(s.DragVisualX) > 0.1 || Math.Abs(s.DragVisualY) > 0.1)
                    return true;
            }
            return false;
        }

        static void Mix(ref long h, long v) { unchecked { h = (h ^ v) * 1099511628211L; } }

        long ComputeFrameSignature(double now)
        {
            long h = 1469598103934665603L;
            Mix(ref h, themeMode); Mix(ref h, dockOnLeft ? 1 : 0); Mix(ref h, dockOnPrimaryScreen ? 1 : 0); Mix(ref h, collapsed ? 1 : 0); Mix(ref h, showRecallButton ? 1 : 0);
            Mix(ref h, surfaceW); Mix(ref h, surfaceH); Mix(ref h, winScreenX); Mix(ref h, winScreenY);
            Mix(ref h, hoverCollapseBtn ? 1 : 0); Mix(ref h, hoverRecallBtn ? 1 : 0); Mix(ref h, hoverTraceBadge ? 1 : 0); Mix(ref h, (int)Math.Round(collapsedHoverMix * 64.0));
            Mix(ref h, (int)Math.Round(controlsRevealMix * 64.0));
            Mix(ref h, pressedSlotIndex); Mix(ref h, isDraggingOut ? 1 : 0); Mix(ref h, dragCrossedThreshold ? 1 : 0);
            Mix(ref h, (int)Math.Round(dragLineMix * 64.0)); Mix(ref h, oleDragActive ? 1 : 0); Mix(ref h, oleDragSlotIndex);
            Mix(ref h, slots.Count);

            for (int i = 0; i < slots.Count; i++)
            {
                EdgeDockSlot s = slots[i];
                Mix(ref h, s.BotId != null ? s.BotId.GetHashCode() : 0);
                Mix(ref h, s.Spec != null && s.Spec.Id != null ? s.Spec.Id.GetHashCode() : 0);
                Mix(ref h, s.Name != null ? s.Name.GetHashCode() : 0);
                Mix(ref h, s.StatusLine != null ? s.StatusLine.GetHashCode() : 0);
                Mix(ref h, s.PeerPingLabel != null ? s.PeerPingLabel.GetHashCode() : 0);
                Mix(ref h, (int)s.WorkState); Mix(ref h, s.SwarmHelperCount);
                Mix(ref h, (int)Math.Round(s.ProtrusionCur * 1000.0));
                Mix(ref h, (int)Math.Round(s.Grip.Ready * 100));
                Mix(ref h, (int)Math.Round(s.Grip.Lift * 100));
                Mix(ref h, (int)Math.Round(s.HoverMix * 255.0));
                Mix(ref h, (int)Math.Round(s.AimY * 24));
                if (s.WatchMix > 0)
                {
                    Mix(ref h, (int)Math.Round(s.WatchMix * 100));
                    Mix(ref h, (int)Math.Round(s.Inward * 24));
                    Mix(ref h, (long)(now * 24));
                }
                Mix(ref h, (int)Math.Round(s.FeedMix * 255.0));
                Mix(ref h, (int)Math.Round(s.NuzzleMix * 255.0));
                Mix(ref h, s.NuzzleStyle);
                Mix(ref h, (int)Math.Round(s.IntroBounce * 255.0));
                if (i != pressedSlotIndex || carriedPet == null)
                {
                    Mix(ref h, (int)Math.Round(s.DragVisualX * 4.0));
                    Mix(ref h, (int)Math.Round(s.DragVisualY * 4.0));
                }
            }

            // Omit clock when all slots are completely calm -> constant signature -> 0 redraws & 0 Present calls at idle!
            if (HasActiveMotion()) Mix(ref h, (long)(now * 60.0));
            return h;
        }

        // ==================== PAINTING & LAYERED PRESENT ====================

        // 只有单只宠物保持探头、其它内容完全静止时才可复用上一帧的背景。
        int SteadyHoverIndex()
        {
            if (collapsed || hoveredSlotIndex < 0 || hoveredSlotIndex >= slots.Count || controlsRevealMix != 1 ||
                isDraggingOut || pressedSlotIndex >= 0 || oleDragActive || dragLineMix != 0) return -1;
            for (int i = 0; i < slots.Count; ++i)
            {
                EdgeDockSlot slot = slots[i];
                if (slot.WatchMix > 0 || slot.WorkState != PetWorkState.None || slot.SwarmHelperCount != 0 || slot.Grip.Active ||
                    slot.FeedMix != 0 || slot.IntroBounce != 0 || slot.NuzzleMix != 0 || slot.NuzzleActive ||
                    slot.DragVisualX != 0 || slot.DragVisualY != 0 || slot.HoverMix != (i == hoveredSlotIndex ? 1 : 0) ||
                    slot.ProtrusionCur != ComputeTargetProtrusion(slot)) return -1;
            }
            return hoveredSlotIndex;
        }

        static RectangleF SlotInk(LayoutMetrics layout, EdgeDockSlot slot, int index)
        {
            RectangleF dest = ComputeSlotPetRect(layout, index, slot.ProtrusionCur, 0, 0);
            float scale = dest.Width / layout.RenderPetSize;
            Rectangle src = slot.CachedInk;
            var ink = new RectangleF(dest.X + src.X * scale, dest.Y + src.Y * scale, src.Width * scale, src.Height * scale);
            // 为双三次插值的采样与像素取整留出边界。
            float pad = 2 * scale + 3;
            ink.Inflate(pad, pad);
            return ink;
        }

        // 仅更新探头动画。原位置、新轮廓必须都在同一行且不碰到卡片，覆盖不到相邻伙伴。
        // 直接在原画布清除空白背景，不裁剪缩放位图，也不增加整窗缓存。
        bool PaintHoverOnly(LayoutMetrics layout, int index, double now)
        {
            EdgeDockSlot slot = slots[index];
            RectangleF card = slot.LastHoverCardRect;
            if (card.IsEmpty) return false;
            int top = layout.StackStartY + index * layout.SlotPitch;
            float gap = 5 * layout.Dpi;
            int left = dockOnLeft ? 0 : (int)Math.Ceiling(card.Right + gap);
            int right = dockOnLeft ? (int)Math.Floor(card.Left - gap) : surfaceW;
            if (right <= left) return false;
            Rectangle tile = new Rectangle(left, top, right - left, layout.SlotPitch);
            RectangleF region = tile;
            RectangleF canvas = new RectangleF(0, 0, surfaceW, surfaceH);
            for (int i = 0; i < slots.Count; ++i)
            {
                EdgeDockSlot other = slots[i];
                if (other.CachedBmp == null || other.CachedInk.IsEmpty || other.CachedSize != layout.RenderPetSize) return false;
                RectangleF ink = RectangleF.Intersect(SlotInk(layout, other, i), canvas);
                if (i == index ? !region.Contains(ink) : region.IntersectsWith(ink)) return false;
            }
            Bitmap pet = RenderOrGetCachedPetBitmap(slot, petRenderer, layout.RenderPetSize, now, 0, 1, dockOnLeft, 0, 0, slot.NuzzleStyle, true);
            if (!region.Contains(RectangleF.Intersect(SlotInk(layout, slot, index), canvas))) return false;
            Graphics g = surface.Graphics;
            g.SmoothingMode = SmoothingMode.None;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.FillRectangle(Brushes.Transparent, tile);
            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawImage(pet, ComputeSlotPetRect(layout, index, slot.ProtrusionCur, 0, 0));
            return true;
        }

        void RenderAndPresent(double now)
        {
            if (!IsHandleCreated || IsDisposed) return;

            long sig = ComputeFrameSignature(now);
            if (hasRenderedFrame && !forceDirty && sig == lastFrameSignature) return;

            int hover = SteadyHoverIndex();
            // 去掉动画时钟后，卡片、伙伴、按钮和布局也必须保持不变。
            long hoverSignature = hover >= 0 ? ComputeFrameSignature(0) : 0;
            bool partial = hover >= 0 && hasRenderedFrame && !forceDirty && surface.IsReady &&
                lastSteadyHover == hover && lastHoverSignature == hoverSignature;
            if (partial && slots[hover].CachedBmp != null && now - slots[hover].LastRenderTime < SlotFramePeriod)
            {
                // 本次仍会命中原有的同一张位图，不必再次合成并提交整窗。
                lastFrameSignature = sig;
                return;
            }
            if (surface.EnsureSize(surfaceW, surfaceH)) partial = false;
            if (!surface.IsReady) return;

            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, collapsed, showRecallButton, dockOnLeft, petSizeAdjust);
            if (!collapsed)
            {
                if (petRenderer == null) petRenderer = new CapyRenderer(layout.RenderPetSize);
                else if (petRenderer.PixelWidth != layout.RenderPetSize) petRenderer.Resize(layout.RenderPetSize);
            }

            if (!partial || !PaintHoverOnly(layout, hover, now))
            {
                surface.ClearTransparent();
                Graphics g = surface.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = UiFonts.Rendering;

                PaintDockScene(g, layout, palette, slots, petRenderer, now, hoverCollapseBtn, hoverRecallBtn, controlsRevealMix, collapsed, collapsedHoverMix,
                    pressedSlotIndex, isDraggingOut, dragCrossedThreshold, dragLineMix, oleDragActive, true);
            }

            surface.Present(Handle, winScreenX, winScreenY);
            lastSteadyHover = hover;
            lastHoverSignature = hoverSignature;
            lastFrameSignature = sig;
            hasRenderedFrame = true;
            forceDirty = false;
        }

        static void FillPorcelainCard(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderW, int shadowAlpha, float d)
        {
            if (shadowAlpha > 1)
            {
                using (GraphicsPath sp1 = UiPaint.MakeRoundRect(new RectangleF(r.X - 0.3f, r.Y + 2.0f * d, r.Width + 0.6f, r.Height), radius))
                using (SolidBrush sb1 = new SolidBrush(Color.FromArgb(shadowAlpha, WarmShadowInk)))
                    g.FillPath(sb1, sp1);
                using (GraphicsPath sp2 = UiPaint.MakeRoundRect(new RectangleF(r.X, r.Y + 0.9f * d, r.Width, r.Height), radius))
                using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(Math.Min(40, (int)(shadowAlpha * 1.35)), WarmShadowInk)))
                    g.FillPath(sb2, sp2);
            }

            using (GraphicsPath gp = UiPaint.MakeRoundRect(r, radius))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                int sheenA = (int)(fill.A * 0.70);
                if (sheenA > 4)
                {
                    using (Pen sheen = new Pen(Color.FromArgb(sheenA, 255, 255, 255), 0.9f))
                        g.DrawLine(sheen, r.Left + radius * 0.7f, r.Top + 1.0f, r.Right - radius * 0.7f, r.Top + 1.0f);
                }
                if (border.A > 2)
                {
                    using (Pen pen = new Pen(border, Math.Max(1.0f, borderW * d))) g.DrawPath(pen, gp);
                }
            }
        }

        void PaintDockScene(
            Graphics g, LayoutMetrics layout, WarmPalette pal, List<EdgeDockSlot> slotList, CapyRenderer renderer,
            double now, bool hovCollapse, bool hovRecall, double ctrlRevealMix, bool isCollapsed, double colHoverMix,
            int dragIdx, bool draggingOut, bool crossedThresh, double threshLineMix, bool oleActive, bool useSlotCache)
        {
            float d = layout.Dpi;
            Font fBold = UiFonts.Medium(13f * d);
            Font fSub = UiFonts.GetPx(11.5f * d);
            Font fMini = UiFonts.Medium(11f * d);
            Font fWaitPill = UiFonts.Medium(12f * d);
            Font fBadge = UiFonts.Medium(11f * d);

            if (isCollapsed) { DrawCollapsedTab(g, layout, pal, slotList, now, colHoverMix); return; }

            if (oleActive && slotList.Count > 0)
            {
                float stripW = 108f * d, stripX = layout.DockOnLeft ? 0f : (layout.CanvasW - stripW);
                float stripY = Math.Max(0f, layout.StackStartY - 12f * d);
                float stripH = Math.Min(layout.CanvasH - stripY, slotList.Count * layout.SlotPitch + 24f * d);
                using (SolidBrush catchBr = new SolidBrush(Color.FromArgb(4, FeedApricotBdr)))
                    g.FillRectangle(catchBr, stripX, stripY, stripW, stripH);
            }

            // 1. Auto-hidden ultra-slim porcelain micro-pills (收起 & 回窝) — ZERO drawn at rest (ctrlRevealMix == 0)!
            double reveal = MathUtil.Clamp01(ctrlRevealMix);
            if (reveal > 0.015)
            {
                float slideX = (float)((1.0 - reveal) * 6.0 * d) * (layout.DockOnLeft ? -1f : 1f);
                RectangleF colRect = new RectangleF(layout.CollapseBtnRect.X + slideX, layout.CollapseBtnRect.Y, layout.CollapseBtnRect.Width, layout.CollapseBtnRect.Height);
                DrawPorcelainPillChip(g, colRect, colRect.Height * 0.48f, hovCollapse, false, layout.DockOnLeft ? I18n.T("‹ 收起", "‹ Hide") : I18n.T("收起 ›", "Hide ›"), fMini, reveal, d);
                if (layout.ShowRecall && !layout.RecallBtnRect.IsEmpty)
                {
                    RectangleF recRect = new RectangleF(layout.RecallBtnRect.X + slideX, layout.RecallBtnRect.Y, layout.RecallBtnRect.Width, layout.RecallBtnRect.Height);
                    DrawPorcelainPillChip(g, recRect, recRect.Height * 0.48f, hovRecall, true, I18n.T("回窝", "Dock"), fMini, reveal, d);
                }
            }

            // 2. Gentle caramel dashed drag-out line behind pets
            bool showGuide = (threshLineMix > 0.02 && dragIdx >= 0 && dragIdx < slotList.Count);
            if (showGuide) DrawDragThresholdLine(g, layout, pal, slotList[dragIdx], dragIdx, slotList.Count, crossedThresh, threshLineMix);

            // 3. Non-dragged slots first, then dragged slot on top
            for (int i = 0; i < slotList.Count; i++)
                if (!(draggingOut && i == dragIdx))
                    DrawSingleSlot(g, layout, pal, slotList[i], i, renderer, now, false, fBold, fSub, fBadge, fWaitPill, useSlotCache);
            if (draggingOut && dragIdx >= 0 && dragIdx < slotList.Count && (!useSlotCache || carriedPet == null))
                DrawSingleSlot(g, layout, pal, slotList[dragIdx], dragIdx, renderer, now, true, fBold, fSub, fBadge, fWaitPill, useSlotCache);

            // 4. Clean porcelain-white floating drag-threshold paper tag
            if (showGuide) DrawDragThresholdLabel(g, layout, pal, slotList[dragIdx], dragIdx, crossedThresh, threshLineMix, fBold);
        }

        void DrawCollapsedTab(Graphics g, LayoutMetrics layout, WarmPalette pal, List<EdgeDockSlot> slotList, double now, double hovMix)
        {
            float d = layout.Dpi;
            double m = MathUtil.Clamp01(hovMix);
            float liveW = (float)MathUtil.Lerp(10.0, 24.0, m) * d;
            float rad = (float)MathUtil.Lerp(5.0, 10.0, m) * d;
            RectangleF baseR = layout.CollapsedTabRect;
            RectangleF r = layout.DockOnLeft
                ? new RectangleF(0f, baseR.Y, liveW, baseR.Height)
                : new RectangleF(layout.CanvasW - liveW, baseR.Y, liveW, baseR.Height);

            int shadowA = (int)MathUtil.Lerp(14.0, 24.0, m);
            using (GraphicsPath sp = MakeEdgeTabPath(new RectangleF(r.X + (layout.DockOnLeft ? 1.2f : -1.2f) * d, r.Y + 1.6f * d, r.Width, r.Height), rad, layout.DockOnLeft))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(shadowA, WarmShadowInk))) g.FillPath(sb, sp);

            int fillA = (int)MathUtil.Lerp(196.0, 246.0, m);
            int rimA = (int)MathUtil.Lerp(182.0, 232.0, m);
            using (GraphicsPath gp = MakeEdgeTabPath(r, rad, layout.DockOnLeft))
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(fillA, UiPaint.Blend(PorcelainFill, PorcelainHover, (float)m)))) g.FillPath(br, gp);
                using (Pen rim = new Pen(Color.FromArgb(rimA, PorcelainBorder), Math.Max(1.0f, 1.0f * d))) g.DrawPath(rim, gp);
            }

            bool anyWaiting = false, anyPeerPing = false, anyBusy = false;
            for (int i = 0; i < slotList.Count; i++)
            {
                if (slotList[i].WorkState == PetWorkState.Waiting) anyWaiting = true;
                else if (slotList[i].WorkState == PetWorkState.PeerPing) anyPeerPing = true;
                else if (slotList[i].WorkState != PetWorkState.None || slotList[i].SwarmHelperCount > 0) anyBusy = true;
            }
            bool anyAlert = anyWaiting || anyPeerPing || anyBusy;

            float cx = r.X + r.Width * 0.5f;
            float cy = r.Y + r.Height * 0.5f;

            // Whisper-thin frosted grip hairline when calm & resting (fades away as chevron expands on hover)
            if (!anyAlert && m < 0.85)
            {
                int gripA = (int)((1.0 - MathUtil.SmoothStep(0.05, 0.75, m)) * 135.0);
                if (gripA > 6)
                {
                    using (Pen gpPen = new Pen(Color.FromArgb(gripA, MutedInk), Math.Max(1.4f, 1.6f * d)))
                    {
                        gpPen.StartCap = gpPen.EndCap = LineCap.Round;
                        g.DrawLine(gpPen, cx, cy - 7.5f * d, cx, cy + 7.5f * d);
                    }
                }
            }

            // Crisp inward chevron smoothly revealed only on hover
            double chevFade = MathUtil.SmoothStep(0.14, 0.85, m);
            if (chevFade > 0.04)
            {
                float chevY = anyAlert ? (cy - 6.0f * d) : cy;
                float cs = 3.6f * d, dir = layout.DockOnLeft ? 1f : -1f;
                using (Pen cp = new Pen(Color.FromArgb((int)(chevFade * 245.0), EspressoInk), Math.Max(1.5f, 1.7f * d)))
                {
                    cp.StartCap = cp.EndCap = LineCap.Round; cp.LineJoin = LineJoin.Round;
                    g.DrawLines(cp, new PointF[]
                    {
                        new PointF(cx - dir * cs * 0.45f, chevY - cs),
                        new PointF(cx + dir * cs * 0.55f, chevY),
                        new PointF(cx - dir * cs * 0.45f, chevY + cs)
                    });
                }
            }

            // Tiny soft terracotta/coral indicator dot whenever any docked leader is actively working/waiting/pinged
            if (anyAlert)
            {
                double pulse = 0.86 + 0.18 * (0.5 + 0.5 * Math.Sin(now * 4.6));
                float dr = (float)(2.4 * d * pulse);
                float dotY = (float)MathUtil.Lerp(cy, cy + 9.0f * d, chevFade);
                Color dotCol = anyWaiting ? pal.Danger : (anyPeerPing ? PeerCoral : CaramelDash);
                using (SolidBrush halo = new SolidBrush(Color.FromArgb(62, dotCol)))
                    g.FillEllipse(halo, cx - dr * 1.6f, dotY - dr * 1.6f, dr * 3.2f, dr * 3.2f);
                using (SolidBrush db = new SolidBrush(Color.FromArgb(238, dotCol)))
                    g.FillEllipse(db, cx - dr, dotY - dr, dr * 2f, dr * 2f);
            }
        }

        void DrawPorcelainPillChip(Graphics g, RectangleF r, float radius, bool hovered, bool drawPaw, string label, Font font, double revealMix, float d)
        {
            double rev = MathUtil.Clamp01(revealMix);
            int fillA = (int)(rev * (hovered ? 248.0 : 238.0));
            int bdrA = (int)(rev * (hovered ? 236.0 : 216.0));
            int inkA = (int)(rev * 250.0);
            if (fillA < 6) return;

            Color fill = Color.FromArgb(fillA, hovered ? PorcelainHover : PorcelainFill);
            Color border = (drawPaw && hovered) ? Color.FromArgb(bdrA, FeedApricotBdr) : Color.FromArgb(bdrA, PorcelainBorder);
            FillPorcelainCard(g, r, radius, fill, border, 0.95f, (int)(rev * 11.0), d);

            if (inkA < 10) return;
            if (drawPaw)
            {
                DrawTinyPawIcon(g, r.X + 10.5f * d, r.Y + r.Height * 0.52f, 2.35f * d, Color.FromArgb(inkA, CaramelDash));
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(inkA, EspressoInk)))
                    g.DrawString(label, font, tb, new RectangleF(r.X + 16f * d, r.Y, r.Width - 18f * d, r.Height), sfCenter);
            }
            else
            {
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(inkA, EspressoInk)))
                    g.DrawString(label, font, tb, r, sfCenter);
            }
        }

        static void DrawTinyPawIcon(Graphics g, float cx, float cy, float s, Color color)
        {
            using (SolidBrush br = new SolidBrush(color))
            {
                g.FillEllipse(br, cx - s * 1.05f, cy - s * 0.35f, s * 2.1f, s * 1.65f);
                float tr = s * 0.50f;
                g.FillEllipse(br, cx - s * 1.25f - tr, cy - s * 0.95f - tr, tr * 2f, tr * 2f);
                g.FillEllipse(br, cx - tr, cy - s * 1.32f - tr, tr * 2f, tr * 2f);
                g.FillEllipse(br, cx + s * 1.25f - tr, cy - s * 0.95f - tr, tr * 2f, tr * 2f);
            }
        }

        void DrawDragThresholdLine(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, int slotIdx, int slotCount, bool crossed, double mix)
        {
            float d = layout.Dpi, lineX = layout.DragThresholdX;
            float petCenterY = layout.StackStartY + (slotIdx + 0.5f) * layout.SlotPitch + (float)slot.DragVisualY;
            float topY = Math.Max(layout.TopPillY + 26f * d, Math.Min(layout.StackStartY - 8f * d, petCenterY - 125f * d));
            float botY = Math.Min(layout.CanvasH - 12f * d, Math.Max(layout.StackStartY + Math.Max(1, slotCount) * layout.SlotPitch, petCenterY + 125f * d));
            if (botY <= topY + 40f * d) { topY = layout.TopPillY + 26f * d; botY = layout.CanvasH - 12f * d; }

            int lineAlpha = (int)(MathUtil.Clamp01(mix) * (crossed ? 235 : 205));
            Color lineCol = Color.FromArgb(lineAlpha, crossed ? pal.Success : CaramelDash);
            if (crossed)
            {
                using (Pen glow = new Pen(Color.FromArgb((int)(lineAlpha * 0.18), pal.Success), 6f * d))
                {
                    glow.StartCap = glow.EndCap = LineCap.Round;
                    g.DrawLine(glow, lineX, topY, lineX, botY);
                }
            }
            using (Pen dashPen = new Pen(lineCol, Math.Max(1.7f, 2.0f * d)))
            {
                dashPen.DashPattern = new float[] { 5.0f, 4.0f };
                dashPen.StartCap = dashPen.EndCap = LineCap.Round;
                g.DrawLine(dashPen, lineX, topY, lineX, botY);
            }
        }

        void DrawDragThresholdLabel(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, int slotIdx, bool crossed, double mix, Font fBold)
        {
            float d = layout.Dpi;
            RectangleF pet = ComputeSlotPetRect(layout, slotIdx, slot.ProtrusionCur, slot.DragVisualX, slot.DragVisualY);
            float centerX = pet.X + pet.Width * (layout.DockOnLeft ? 0.56f : 0.44f);
            float centerY = pet.Y + pet.Height * 0.52f;
            // 贴在本行较空的一侧，避开上一个助手的待确认提示。
            string hint = crossed ? I18n.T("松开设为主宠", "Release to make main pet") : (layout.DockOnLeft ? I18n.T("拖过虚线换主宠 →", "Drag past the line →") : I18n.T("← 拖过虚线换主宠", "← Drag past the line"));
            float pillW = g.MeasureString(hint, fBold).Width + 20f * d;
            float pillH = 28f * d;
            float offset = layout.DrawPetSize * 0.36f;
            float pillX = centerX > layout.CanvasW / 2f ? centerX - offset - pillW : centerX + offset;
            pillX = (float)MathUtil.Clamp(pillX, 6f * d, Math.Max(6f * d, layout.CanvasW - 6f * d - pillW));
            float minY = layout.TopPillY + 26f * d;
            float pillY = (float)MathUtil.Clamp(centerY - pillH / 2f, minY, Math.Max(minY, layout.CanvasH - pillH - 5f * d));

            RectangleF pr = new RectangleF(pillX, pillY, pillW, pillH);
            int alpha = (int)(MathUtil.Clamp01(mix) * 248);
            Color bg = crossed ? Color.FromArgb(alpha, 245, 251, 246) : Color.FromArgb(alpha, PorcelainFill);
            Color bdr = Color.FromArgb(alpha, crossed ? pal.Success : CaramelDash);
            Color fg = crossed ? Color.FromArgb(alpha, 44, 114, 68) : Color.FromArgb(alpha, EspressoInk);

            FillPorcelainCard(g, pr, pillH * 0.48f, bg, bdr, 1.15f, (int)(alpha * 0.08), d);
            using (SolidBrush tb = new SolidBrush(fg)) g.DrawString(hint, fBold, tb, pr, sfCenter);
        }

        void DrawSingleSlot(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, int idx, CapyRenderer renderer, double now, bool isBeingDragged, Font fBold, Font fSub, Font fBadge, Font fWaitPill, bool useSlotCache)
        {
            slot.LastPeerPingPillRect = RectangleF.Empty;
            slot.LastTraceBadgeRect = RectangleF.Empty;
            slot.LastHoverCardRect = RectangleF.Empty;

            float d = layout.Dpi;
            RectangleF petRect = ComputeSlotPetRect(layout, idx, slot.ProtrusionCur, slot.DragVisualX, slot.DragVisualY);
            float cx = petRect.X + petRect.Width * (layout.DockOnLeft ? 0.56f : 0.44f), cy = petRect.Y + petRect.Height * 0.52f;

            if (slot.FeedMix > 0.05) DrawFeedCatchHalo(g, cx, cy, layout.DrawPetSize * 0.42f, slot.FeedMix, now, d);
            else if (slot.WorkState == PetWorkState.Waiting)
            {
                double pulse = 0.60 + 0.40 * Math.Sin(now * 4.6 + slot.PhaseSeed);
                FillRadialGlow(g, cx, cy, layout.DrawPetSize * (0.40f + 0.04f * (float)pulse), Color.FromArgb((int)(68 * pulse), CaramelDash));
            }
            else if (slot.WorkState == PetWorkState.PeerPing)
            {
                double pulse = 0.58 + 0.42 * Math.Sin(now * 5.2 + slot.PhaseSeed);
                FillRadialGlow(g, cx, cy, layout.DrawPetSize * (0.42f + 0.045f * (float)pulse), Color.FromArgb((int)(78 * pulse), PeerCoral));
            }
            else if (slot.WorkState == PetWorkState.PeerSend)
            {
                FillRadialGlow(g, cx, cy, layout.DrawPetSize * 0.40f, Color.FromArgb(56, 232, 156, 68));
            }
            else if (slot.WorkState == PetWorkState.Done)
                FillRadialGlow(g, cx, cy, layout.DrawPetSize * 0.38f, Color.FromArgb(56, pal.Success));

            double uprightMix = (isBeingDragged || slot.DragVisualX > 2.0 * d)
                ? MathUtil.SmoothStep(16.0 * d, BaseDragThreshold * d * 0.92, Math.Max(0.0, slot.DragVisualX))
                : 0.0;
            double effectiveNuzzle = (!isBeingDragged && slot.FeedMix < 0.08) ? MathUtil.Clamp01(slot.NuzzleMix) : 0.0;

            Bitmap petBmp = RenderOrGetCachedPetBitmap(slot, renderer, layout.RenderPetSize, now,
                MathUtil.Clamp01(slot.FeedMix), MathUtil.Clamp01(Math.Max(slot.HoverMix, isBeingDragged ? 1.0 : 0.0)), layout.DockOnLeft, uprightMix, effectiveNuzzle, slot.NuzzleStyle, useSlotCache);
            if (petBmp != null) g.DrawImage(petBmp, petRect);

            double pillStrength = Math.Max(slot.HoverMix, slot.FeedMix);
            if (!isBeingDragged && slot.WorkState == PetWorkState.PeerPing)
            {
                double pingVis = 1.0 - MathUtil.SmoothStep(0.08, 0.42, pillStrength);
                if (pingVis > 0.04)
                    DrawPeerPingMicroPill(g, layout, pal, slot, petRect, pingVis, now, d, fWaitPill);
            }
            else if (!isBeingDragged && slot.WorkState == PetWorkState.Waiting)
            {
                double waitVis = 1.0 - MathUtil.SmoothStep(0.08, 0.42, pillStrength);
                if (waitVis > 0.04)
                    DrawWaitingMicroPill(g, layout, pal, slot, petRect, waitVis, now, d, fWaitPill);
            }
            if (!isBeingDragged && pillStrength > 0.10)
                DrawSlotFloatingPill(g, layout, pal, slot, idx, petRect, pillStrength, d, fBold, fSub, fBadge);
        }

        void DrawPeerPingMicroPill(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, RectangleF petRect, double visibility, double now, float d, Font fPill)
        {
            double fade = MathUtil.Clamp01(visibility);
            int baseAlpha = (int)(fade * 248.0);
            if (baseAlpha < 10) return;

            string label = !string.IsNullOrWhiteSpace(slot.PeerPingLabel) ? slot.PeerPingLabel.Trim() : I18n.T("好友宠来找你", "Pet update");
            double pulse = 0.5 + 0.5 * Math.Sin(now * 4.8 + slot.PhaseSeed);

            float iconW = 10.5f * d;
            float iconH = 7.4f * d;
            float padL = 7.5f * d;
            float padR = 8.5f * d;
            float textW = g.MeasureString(label, fPill).Width;
            float petFrontX = layout.DockOnLeft ? (petRect.Right - layout.DrawPetSize * 0.14f) : (petRect.Left + layout.DrawPetSize * 0.14f);
            float availW = Math.Max(88f * d, (layout.DockOnLeft ? (layout.CanvasW - petFrontX) : petFrontX) - 12f * d);
            float pillW = Math.Min(Math.Min(156f * d, availW), Math.Max(84f * d, padL + iconW + 5.0f * d + textW + padR));
            float pillH = 23.0f * d;

            float gapPx = 10.5f * d;
            float pillX = layout.DockOnLeft
                ? Math.Min(layout.CanvasW - 6f * d - pillW, petFrontX + gapPx)
                : Math.Max(6f * d, petFrontX - gapPx - pillW);
            float minY = layout.TopPillY + 26f * d;
            float pillY = (float)MathUtil.Clamp(petRect.Y + petRect.Height * 0.57f - pillH * 0.5f, minY, Math.Max(minY, layout.CanvasH - pillH - 6f * d));

            RectangleF pr = new RectangleF(pillX, pillY, pillW, pillH);
            slot.LastPeerPingPillRect = pr;

            Color fillBase = UiPaint.Blend(PeerCreamFill, Color.FromArgb(255, 236, 222), (float)(0.22 + 0.52 * pulse));
            Color bdrBase = UiPaint.Blend(Color.FromArgb(228, 128, 82), PeerCoral, (float)pulse);
            Color fill = Color.FromArgb(baseAlpha, fillBase);
            Color bdr = Color.FromArgb((int)(fade * (192.0 + 52.0 * pulse)), bdrBase);
            FillPorcelainCard(g, pr, pillH * 0.48f, fill, bdr, 1.1f, (int)(fade * 12.0), d);

            // Warm coral envelope badge icon with soft pulsing halo
            float envX = pr.X + padL;
            float envY = pr.Y + (pr.Height - iconH) * 0.5f;
            float envCx = envX + iconW * 0.5f;
            float envCy = envY + iconH * 0.5f;
            float haloR = (float)(6.6 * d * (0.92 + 0.14 * pulse));
            using (SolidBrush halo = new SolidBrush(Color.FromArgb((int)(fade * (34.0 + 38.0 * pulse)), PeerCoral)))
                g.FillEllipse(halo, envCx - haloR, envCy - haloR, haloR * 2f, haloR * 2f);

            RectangleF envR = new RectangleF(envX, envY, iconW, iconH);
            using (GraphicsPath ep = UiPaint.MakeRoundRect(envR, 1.8f * d))
            using (SolidBrush efill = new SolidBrush(Color.FromArgb((int)(fade * 250.0), 255, 252, 246)))
            using (Pen epen = new Pen(Color.FromArgb((int)(fade * 246.0), PeerCoral), Math.Max(1.0f, 1.1f * d)))
            {
                g.FillPath(efill, ep);
                g.DrawPath(epen, ep);
                g.DrawLines(epen, new PointF[]
                {
                    new PointF(envR.Left + 0.8f * d, envR.Top + 1.0f * d),
                    new PointF(envCx, envR.Top + iconH * 0.56f),
                    new PointF(envR.Right - 0.8f * d, envR.Top + 1.0f * d)
                });
            }
            float sealR = 1.35f * d;
            using (SolidBrush seal = new SolidBrush(Color.FromArgb((int)(fade * 248.0), pal.Danger)))
                g.FillEllipse(seal, envCx - sealR, envR.Top + iconH * 0.54f - sealR * 0.7f, sealR * 2f, sealR * 2f);

            float textX = envR.Right + 5.0f * d;
            RectangleF tr = new RectangleF(textX, pr.Y, Math.Max(16f * d, pr.Right - padR * 0.5f - textX), pr.Height);
            using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 250.0), PeerDeepInk)))
                g.DrawString(label, fPill, tb, tr, sfLeft);
        }

        static void DrawTinyBeeIcon(Graphics g, float cx, float cy, float d, int alpha)
        {
            if (alpha < 10) return;
            float bw = 7.4f * d, bh = 5.4f * d;
            // Soft translucent upper wing
            using (SolidBrush wingBr = new SolidBrush(Color.FromArgb((int)(alpha * 0.75), 255, 255, 255)))
                g.FillEllipse(wingBr, cx - 1.6f * d, cy - bh * 0.72f, 3.8f * d, 2.8f * d);
            // Honey-gold rounded body
            RectangleF bodyR = new RectangleF(cx - bw * 0.5f, cy - bh * 0.45f, bw, bh);
            using (SolidBrush bodyBr = new SolidBrush(Color.FromArgb(alpha, 240, 178, 56)))
                g.FillEllipse(bodyBr, bodyR);
            // Cute espresso stripe + outline
            using (Pen stripePen = new Pen(Color.FromArgb(alpha, EspressoInk), Math.Max(1.0f, 1.05f * d)))
            {
                g.DrawLine(stripePen, cx - 0.8f * d, bodyR.Top + 0.6f * d, cx - 0.8f * d, bodyR.Bottom - 0.6f * d);
                g.DrawLine(stripePen, cx + 1.4f * d, bodyR.Top + 0.9f * d, cx + 1.4f * d, bodyR.Bottom - 0.9f * d);
                g.DrawEllipse(stripePen, bodyR);
            }
        }

        void DrawWaitingMicroPill(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, RectangleF petRect, double visibility, double now, float d, Font fWaitPill)
        {
            double fade = MathUtil.Clamp01(visibility);
            int baseAlpha = (int)(fade * 244.0);
            if (baseAlpha < 10) return;

            string label = I18n.T("等你点头", "Review");
            double pulse = 0.5 + 0.5 * Math.Sin(now * 4.2 + slot.PhaseSeed);

            float dotD = 5.4f * d;
            float padL = 7.5f * d;
            float padR = 8.0f * d;
            float textW = g.MeasureString(label, fWaitPill).Width;
            float pillW = Math.Min(layout.CanvasW - 14f * d, padL + dotD + 4.5f * d + textW + padR);
            float pillH = 24f * d;

            float petFrontX = layout.DockOnLeft ? (petRect.Right - layout.DrawPetSize * 0.14f) : (petRect.Left + layout.DrawPetSize * 0.14f);
            float gapPx = 5.0f * d;
            float pillX = layout.DockOnLeft
                ? Math.Min(layout.CanvasW - 6f * d - pillW, petFrontX + gapPx)
                : Math.Max(6f * d, petFrontX - gapPx - pillW);
            float minY = layout.TopPillY + 26f * d;
            float pillY = (float)MathUtil.Clamp(petRect.Y + petRect.Height * 0.50f - pillH * 0.5f, minY, Math.Max(minY, layout.CanvasH - pillH - 6f * d));

            RectangleF pr = new RectangleF(pillX, pillY, pillW, pillH);
            Color fillBase = UiPaint.Blend(Color.FromArgb(255, 250, 242), Color.FromArgb(255, 240, 224), (float)(0.25 + 0.55 * pulse));
            Color bdrBase = UiPaint.Blend(Color.FromArgb(224, 148, 86), Color.FromArgb(208, 102, 74), (float)pulse);
            Color fill = Color.FromArgb(baseAlpha, fillBase);
            Color bdr = Color.FromArgb((int)(fade * (178.0 + 54.0 * pulse)), bdrBase);
            FillPorcelainCard(g, pr, pillH * 0.48f, fill, bdr, 1.05f, (int)(fade * 10.0), d);

            float dotCx = pr.X + padL + dotD * 0.5f;
            float dotCy = pr.Y + pr.Height * 0.5f;
            float liveR = (float)(dotD * 0.5 * (0.90 + 0.14 * pulse));
            Color dotCol = UiPaint.Blend(CaramelDash, pal.Danger, 0.55f);
            using (SolidBrush halo = new SolidBrush(Color.FromArgb((int)(fade * (36.0 + 44.0 * pulse)), dotCol)))
                g.FillEllipse(halo, dotCx - liveR * 1.65f, dotCy - liveR * 1.65f, liveR * 3.3f, liveR * 3.3f);
            using (SolidBrush db = new SolidBrush(Color.FromArgb((int)(fade * 246.0), dotCol)))
                g.FillEllipse(db, dotCx - liveR, dotCy - liveR, liveR * 2f, liveR * 2f);

            float textX = pr.X + padL + dotD + 4.0f * d;
            RectangleF tr = new RectangleF(textX, pr.Y, Math.Max(12f * d, pr.Right - padR * 0.5f - textX), pr.Height);
            using (SolidBrush tb = new SolidBrush(Color.FromArgb((int)(fade * 248.0), 146, 62, 38)))
                g.DrawString(label, fWaitPill, tb, tr, sfLeft);
        }

        static void FillRadialGlow(Graphics g, float cx, float cy, float r, Color centerColor)
        {
            if (r < 4f || centerColor.A <= 1) return;
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
                using (PathGradientBrush pgb = new PathGradientBrush(gp))
                {
                    pgb.CenterPoint = new PointF(cx, cy);
                    pgb.CenterColor = centerColor;
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, centerColor.R, centerColor.G, centerColor.B) };
                    g.FillEllipse(pgb, cx - r, cy - r, r * 2f, r * 2f);
                }
            }
        }

        static void DrawFeedCatchHalo(Graphics g, float cx, float cy, float baseR, double feedMix, double now, float d)
        {
            double m = MathUtil.Clamp01(feedMix);
            float rOuter = baseR * (float)(1.05 + 0.06 * (0.5 + 0.5 * Math.Sin(now * 6.4)));
            FillRadialGlow(g, cx, cy, rOuter * 1.15f, Color.FromArgb((int)(96 * m), 244, 184, 98));
            using (Pen ring = new Pen(Color.FromArgb((int)(210 * m), FeedApricotBdr), Math.Max(1.7f, 2.0f * d)))
            {
                ring.DashPattern = new float[] { 4.5f, 3.5f };
                ring.DashOffset = (float)(-(now * 14.0) % 8.0);
                ring.StartCap = ring.EndCap = LineCap.Round;
                g.DrawEllipse(ring, cx - rOuter * 0.90f, cy - rOuter * 0.90f, rOuter * 1.80f, rOuter * 1.80f);
            }
        }

        void DrawSlotFloatingPill(Graphics g, LayoutMetrics layout, WarmPalette pal, EdgeDockSlot slot, int idx, RectangleF petRect, double strength, float d, Font fBold, Font fSub, Font fBadge)
        {
            bool isFeed = slot.FeedMix > 0.12;
            bool isPeerPing = (!isFeed && slot.WorkState == PetWorkState.PeerPing);
            bool hasTraceBadge = (!isFeed && slot.SwarmHelperCount > 0);
            double fade = MathUtil.Clamp01((strength - 0.08) / 0.65);
            int alpha = (int)(fade * 248);
            if (alpha < 12) return;

            // 给探出的鼻尖、触角和局部重绘的插值边界留位。悬停与接收拖放共用同一基线。
            const float frontFrac = 0.068f;
            float petFrontX = layout.DockOnLeft ? (petRect.Right - layout.DrawPetSize * frontFrac) : (petRect.Left + layout.DrawPetSize * frontFrac);
            string title = isFeed ? (I18n.T("松手喂给 ", "Drop for ") + slot.Name) : slot.Name;
            string sub = isFeed ? I18n.T("松手后选择处理方式", "Drop to choose an action") : ResolveStatusSubtitle(slot);
            string topTag = isPeerPing ? I18n.T("查看协作 ›", "Show team ›") : null;
            string traceLabel = hasTraceBadge ? (slot.SwarmHelperCount + I18n.T(" 位助手协作中 ›", " helpers active ›")) : null;

            float topTagW = topTag != null ? (g.MeasureString(topTag, fBadge).Width + 12f * d) : 0f;
            float traceNeededW = hasTraceBadge ? (g.MeasureString(traceLabel, fBadge).Width + 28f * d) : 0f;
            float padX = 10f * d;
            float contentW = Math.Max(
                g.MeasureString(title, fBold).Width + (isFeed ? 4f : 12f) * d + topTagW,
                Math.Max(g.MeasureString(sub, fSub).Width, traceNeededW));
            float maxAvailW = Math.Max(92f * d, (layout.DockOnLeft ? (layout.CanvasW - petFrontX) : petFrontX) - 19f * d);
            float pillW = Math.Min(Math.Min(206f * d, maxAvailW), Math.Max(104f * d, contentW + padX * 2f + 4f * d));
            float pillH = hasTraceBadge ? (70f * d) : (46f * d);

            float slide = (float)((1.0 - fade) * 7.0 * d);
            float gapPx = (isPeerPing ? 12.5f : 10f) * d;
            float pillX = layout.DockOnLeft
                ? Math.Min(layout.CanvasW - 6f * d - pillW, petFrontX + gapPx - slide)
                : Math.Max(6f * d, petFrontX - gapPx - pillW + slide);
            float minY = layout.TopPillY + 26f * d;
            float anchorFracY = isPeerPing ? 0.58f : 0.52f;
            float pillY = (float)MathUtil.Clamp(petRect.Y + petRect.Height * anchorFracY - pillH * 0.5f, minY, Math.Max(minY, layout.CanvasH - pillH - 6f * d));

            RectangleF pr = new RectangleF(pillX, pillY, pillW, pillH);
            slot.LastHoverCardRect = pr;
            if (isPeerPing) slot.LastPeerPingPillRect = pr;

            Color fillCol = Color.FromArgb(alpha, isFeed ? FeedCreamFill : (isPeerPing ? PeerCreamFill : PorcelainFill));
            Color bdrCol = isFeed ? Color.FromArgb(alpha, FeedApricotBdr)
                : (isPeerPing ? Color.FromArgb(alpha, PeerCoral) : Color.FromArgb((int)(alpha * 0.90), PorcelainBorder));
            FillPorcelainCard(g, pr, 10.5f * d, fillCol, bdrCol, (isFeed || isPeerPing) ? 1.25f : 1.0f, (int)(alpha * 0.08), d);

            float textLeft = pr.X + padX, line1Y = pr.Y + 3.5f * d, line1H = 19f * d;
            if (!isFeed)
            {
                float dr = 3.0f * d;
                using (SolidBrush db = new SolidBrush(Color.FromArgb(alpha, ResolveWorkStateColor(slot.WorkState, pal))))
                    g.FillEllipse(db, textLeft, line1Y + line1H * 0.5f - dr, dr * 2f, dr * 2f);
                textLeft += 10.5f * d;
            }

            float titleMaxW = Math.Max(24f * d, pr.Right - padX - textLeft - (topTag != null ? topTagW + 4f * d : 0f));
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(alpha, EspressoInk)))
                g.DrawString(title, fBold, tb, new RectangleF(textLeft, line1Y, titleMaxW, line1H), sfLeft);

            if (topTag != null)
            {
                RectangleF brRect = new RectangleF(pr.Right - padX - topTagW, line1Y + 0.5f * d, topTagW, line1H - 1.5f * d);
                using (GraphicsPath bgp = UiPaint.MakeRoundRect(brRect, (line1H - 1.5f * d) * 0.48f))
                using (SolidBrush bbg = new SolidBrush(Color.FromArgb(alpha, 253, 236, 224))) g.FillPath(bbg, bgp);
                using (SolidBrush bfg = new SolidBrush(Color.FromArgb(alpha, PeerDeepInk))) g.DrawString(topTag, fBadge, bfg, brRect, sfCenter);
            }

            using (SolidBrush subBr = new SolidBrush(Color.FromArgb(alpha, isPeerPing ? PeerDeepInk : MutedInk)))
                g.DrawString(sub, fSub, subBr, new RectangleF(pr.X + padX, pr.Y + 23f * d, pr.Width - padX * 2f, 18f * d), sfLeft);

            if (hasTraceBadge)
            {
                float badgeH = 20.5f * d;
                RectangleF traceRect = new RectangleF(pr.X + padX, pr.Y + 44f * d, pr.Width - padX * 2f, badgeH);
                slot.LastTraceBadgeRect = traceRect;
                bool hovTrace = (hoverTraceBadge && idx == hoveredSlotIndex);

                Color tBg = Color.FromArgb(alpha, hovTrace ? Color.FromArgb(255, 240, 214) : Color.FromArgb(255, 247, 232));
                Color tBdr = Color.FromArgb((int)(alpha * (hovTrace ? 0.96 : 0.72)), hovTrace ? CaramelDash : FeedApricotBdr);
                using (GraphicsPath tgp = UiPaint.MakeRoundRect(traceRect, badgeH * 0.48f))
                {
                    using (SolidBrush tbBg = new SolidBrush(tBg)) g.FillPath(tbBg, tgp);
                    using (Pen tbPen = new Pen(tBdr, Math.Max(0.95f, 1.0f * d))) g.DrawPath(tbPen, tgp);
                }

                DrawTinyBeeIcon(g, traceRect.X + 10.5f * d, traceRect.Y + traceRect.Height * 0.52f, d, alpha);
                using (SolidBrush tfg = new SolidBrush(Color.FromArgb(alpha, hovTrace ? PeerDeepInk : EspressoInk)))
                    g.DrawString(traceLabel, fBadge, tfg, new RectangleF(traceRect.X + 18.5f * d, traceRect.Y, Math.Max(20f * d, traceRect.Width - 22f * d), traceRect.Height), sfLeft);
            }
        }

        static string ResolveStatusSubtitle(EdgeDockSlot slot)
        {
            if (slot.WorkState == PetWorkState.PeerPing)
                return !string.IsNullOrWhiteSpace(slot.PeerPingLabel) ? slot.PeerPingLabel.Trim() : I18n.T("好友宠来找你，点我查看", "New team request");
            if (slot.WorkState == PetWorkState.PeerSend)
                return !string.IsNullOrWhiteSpace(slot.StatusLine) ? slot.StatusLine.Trim() : I18n.T("正在给好友宠递消息...", "Sending…");
            if (!string.IsNullOrWhiteSpace(slot.StatusLine)) return slot.StatusLine.Trim();
            switch (slot.WorkState)
            {
                case PetWorkState.Typing: return I18n.T("正在埋头干活...", "Working…");
                case PetWorkState.Searching: return I18n.T("正在翻资料查找...", "Looking up info…");
                case PetWorkState.Waiting: return I18n.T("等你点一下确认", "Needs review");
                case PetWorkState.Done: return I18n.T("刚干完活，点我验收", "Ready for review");
                default:
                    if (!string.IsNullOrWhiteSpace(slot.Role))
                    {
                        string r = slot.Role.Trim();
                        return r.Length <= 6 ? (r + I18n.T(" · 来回蹭它可撒娇", " · Rub to pet")) : r;
                    }
                    return I18n.T("轻点说话 · 来回蹭它可撒娇", "Click to chat or rub to pet.");
            }
        }

        static Color ResolveWorkStateColor(PetWorkState ws, WarmPalette pal)
        {
            if (ws == PetWorkState.PeerPing) return PeerCoral;
            if (ws == PetWorkState.PeerSend) return CaramelDash;
            if (ws == PetWorkState.Typing || ws == PetWorkState.Searching) return CaramelDash;
            if (ws == PetWorkState.Waiting) return pal.Danger;
            return ws == PetWorkState.Done ? pal.Success : pal.Muted;
        }

        static void FollowPointer(ref CapyPose pose, EdgeDockSlot slot, double up)
        {
            // 侧身时眼睛的局部横轴指向屏幕上、下方，左右侧需要镜像。
            double aim = slot.AimY * (pose.EdgeDockOnLeft ? 1 : -1) * (1 - up);
            pose.GazeX = MathUtil.Clamp(pose.GazeX + .76 * aim, -1, 1);
            pose.LookYaw += .19 * aim;
            pose.LookRoll -= .11 * aim;
            // 在边缘身体已侧转，将屏幕上的上下方向映射到脸部的左右方向。
            double watch = slot.WatchMix * (1 - up) * (1 - pose.FeedLevel);
            if (watch > 0)
            {
                // 只伸出头，避免手爪盖住眼睛。悬停时已有的探头距离不重复叠加。
                pose.EdgeReach += Math.Max(0, 5.5 - pose.EdgeReach) * watch;
                pose.Eager = watch;
                pose.EyeOpen = MathUtil.Lerp(pose.EyeOpen, 1, watch);
                pose.Happy *= 1 - watch;
                pose.Blush = MathUtil.Lerp(pose.Blush, 0.98, watch);
                pose.GazeX = MathUtil.Lerp(pose.GazeX, aim, watch);
                pose.GazeY = MathUtil.Lerp(pose.GazeY, slot.Inward, watch);
                pose.LookYaw += 0.13 * aim * watch;
                pose.LookPitch += (0.31 * slot.Inward - 0.08) * watch;
                pose.MouthOpen = MathUtil.Lerp(pose.MouthOpen, 0.27 + 0.055 * Math.Sin(pose.FxTime * 4), watch);
                pose.EarPerk += 0.46 * watch;
            }
        }

        static Bitmap RenderOrGetCachedPetBitmap(EdgeDockSlot slot, CapyRenderer renderer, int renderSize, double now, double feedLevel, double hoverMix, bool leftSide, double uprightMix, double nuzzleMix, int nuzzleStyle, bool useCache)
        {
            PetSpec spec = slot.Spec ?? PetSpec.BuiltIn[0];
            double animT = now + slot.PhaseSeed;
            double up = MathUtil.Clamp01(uprightMix);
            double nuz = MathUtil.Clamp01(nuzzleMix);
            int nuzStyle = ((nuzzleStyle % 4) + 4) % 4;
            double reach = MathUtil.Clamp01((slot.ProtrusionCur - .44) / .34);
            hoverMix = Math.Max(slot.Grip.Ready * .75, .66 * hoverMix + .34 * reach);
            int aimBucket = (int)Math.Round(slot.AimY * 24);
            if (!useCache || slot.Grip.Moving)
            {
                // 手势过程中直接绘制，避免把提起的姿势留在静止缓存里。
                CapyPose pose = CapyMoves.EdgePeek(animT, slot.WorkState, slot.SwarmHelperCount, feedLevel, hoverMix, leftSide, up);
                FollowPointer(ref pose, slot, up);
                if (nuz > 0.01) CapyMoves.ApplyEdgeNuzzle(ref pose, animT, nuz, nuzStyle, leftSide);
                pose.FxTime = animT;
                slot.Grip.Apply(ref pose, animT);
                slot.PaintedPose = pose;
                return renderer.Render(pose, spec);
            }

            bool isActive = (slot.WatchMix > 0 || slot.WorkState != PetWorkState.None || slot.SwarmHelperCount > 0 || feedLevel > 0.02 || hoverMix > 0.02 || up > 0.02 || nuz > 0.02 || slot.IntroBounce > 0.02);
            int hovBucket = (int)Math.Round(hoverMix * 24.0), feedBucket = (int)Math.Round(feedLevel * 24.0), upBucket = (int)Math.Round(up * 24.0), nuzBucket = (int)Math.Round(nuz * 24.0);
            string specId = spec.Id ?? "";

            bool valid = slot.CachedBmp != null && slot.LastWatching == (slot.WatchMix > 0) && slot.LastReady == slot.Grip.Active && slot.CachedSize == renderSize && slot.LastSpecId == specId &&
                slot.LastWorkState == slot.WorkState && slot.LastHelperCount == slot.SwarmHelperCount && slot.LastAimBucket == aimBucket &&
                         slot.LastHoverBucket == hovBucket && slot.LastFeedBucket == feedBucket && slot.LastUprightBucket == upBucket &&
                         slot.LastNuzzleBucket == nuzBucket && slot.LastNuzzleStyle == nuzStyle && slot.LastDockOnLeft == leftSide &&
                         (!isActive || (now - slot.LastRenderTime) < SlotFramePeriod);
            if (valid) return slot.CachedBmp;

            CapyPose livePose = CapyMoves.EdgePeek(animT, slot.WorkState, slot.SwarmHelperCount, feedLevel, hoverMix, leftSide, up);
            FollowPointer(ref livePose, slot, up);
            slot.LastAimBucket = aimBucket;
            slot.LastWatching = slot.WatchMix > 0;
            if (nuz > 0.01) CapyMoves.ApplyEdgeNuzzle(ref livePose, animT, nuz, nuzStyle, leftSide);
            livePose.FxTime = animT;
            slot.Grip.Apply(ref livePose, animT);
            slot.PaintedPose = livePose;
            if (slot.CachedBmp == null || slot.CachedSize != renderSize)
            {
                slot.DisposeCache();
                slot.CachedBmp = new Bitmap(renderSize, renderSize, PixelFormat.Format32bppPArgb);
                slot.CachedSize = renderSize;
            }
            renderer.RenderInto(slot.CachedBmp, livePose, spec);

            slot.CachedInk = renderer.PaintedBounds(livePose);
            slot.LastReady = slot.Grip.Active;
            slot.LastRenderTime = now; slot.LastSpecId = specId; slot.LastWorkState = slot.WorkState;
            slot.LastHelperCount = slot.SwarmHelperCount; slot.LastHoverBucket = hovBucket; slot.LastFeedBucket = feedBucket; slot.LastUprightBucket = upBucket;
            slot.LastNuzzleBucket = nuzBucket; slot.LastNuzzleStyle = nuzStyle; slot.LastDockOnLeft = leftSide;
            return slot.CachedBmp;
        }

        static GraphicsPath MakeEdgeTabPath(RectangleF r, float radius, bool dockLeft)
        {
            float rad = Math.Max(2f, Math.Min(radius, Math.Min(r.Width, r.Height) * 0.48f)), d = rad * 2f;
            GraphicsPath p = new GraphicsPath();
            if (dockLeft)
            {
                p.AddLine(r.Left, r.Top, r.Right - rad, r.Top);
                p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddLine(r.Right - rad, r.Bottom, r.Left, r.Bottom);
            }
            else
            {
                p.AddArc(r.Left, r.Top, d, d, 180, 90);
                p.AddLine(r.Left + rad, r.Top, r.Right, r.Top);
                p.AddLine(r.Right, r.Top, r.Right, r.Bottom);
                p.AddLine(r.Right, r.Bottom, r.Left + rad, r.Bottom);
                p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            }
            p.CloseFigure();
            return p;
        }

        // ==================== HIT TESTING, MOUSE & OLE DRAG-AND-DROP ====================

        void HitTestLocal(Point pt, out bool hitCollapse, out bool hitRecall, out int hitSlot)
        {
            hitCollapse = hitRecall = false; hitSlot = -1;
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, collapsed, showRecallButton, dockOnLeft, petSizeAdjust);

            if (collapsed)
            {
                float liveW = (float)MathUtil.Lerp(10.0, 24.0, MathUtil.Clamp01(collapsedHoverMix)) * currentDpi;
                RectangleF liveTab = dockOnLeft
                    ? new RectangleF(0f, layout.CollapsedTabRect.Y, liveW, layout.CollapsedTabRect.Height)
                    : new RectangleF(layout.CanvasW - liveW, layout.CollapsedTabRect.Y, liveW, layout.CollapsedTabRect.Height);
                hitCollapse = RectangleF.Inflate(liveTab, 2f * currentDpi, 3f * currentDpi).Contains(pt.X, pt.Y);
                return;
            }

            // Tight hit-testing: never intercept stray clicks on hidden control pills!
            if (controlsRevealMix >= ControlsHitThreshold)
            {
                if (layout.CollapseBtnRect.Contains(pt.X, pt.Y)) { hitCollapse = true; return; }
                if (layout.ShowRecall && !layout.RecallBtnRect.IsEmpty && layout.RecallBtnRect.Contains(pt.X, pt.Y)) { hitRecall = true; return; }
            }

            if (hoveredSlotIndex >= 0 && hoveredSlotIndex < slots.Count && IsPointInSlotHitBox(layout, hoveredSlotIndex, pt)) { hitSlot = hoveredSlotIndex; return; }
            for (int i = 0; i < slots.Count; i++)
                if (i != hoveredSlotIndex && IsPointInSlotHitBox(layout, i, pt)) { hitSlot = i; return; }
        }

        bool IsPointInSlotHitBox(LayoutMetrics layout, int idx, Point pt)
        {
            EdgeDockSlot s = slots[idx];
            RectangleF petRect = ComputeSlotPetRect(layout, idx, s.ProtrusionCur, s.DragVisualX, s.DragVisualY);
            float pad = 3f * layout.Dpi;
            if (new RectangleF(petRect.X - pad, petRect.Y + layout.DrawPetSize * 0.14f, petRect.Width + pad * 2f, layout.DrawPetSize * 0.74f).Contains(pt.X, pt.Y)) return true;

            if (!s.LastPeerPingPillRect.IsEmpty && RectangleF.Inflate(s.LastPeerPingPillRect, 2f * layout.Dpi, 2f * layout.Dpi).Contains(pt.X, pt.Y))
                return true;

            if (!s.LastTraceBadgeRect.IsEmpty && RectangleF.Inflate(s.LastTraceBadgeRect, 3f * layout.Dpi, 3f * layout.Dpi).Contains(pt.X, pt.Y))
                return true;

            if (s.WorkState == PetWorkState.PeerPing && pt.Y >= petRect.Y + layout.DrawPetSize * 0.22f && pt.Y <= petRect.Y + layout.DrawPetSize * 0.80f)
                if (layout.DockOnLeft ? (pt.X >= 0 && pt.X <= petRect.Right + 162f * layout.Dpi) : (pt.X >= petRect.Left - 162f * layout.Dpi && pt.X <= layout.CanvasW))
                    return true;

            if (s.WorkState == PetWorkState.Waiting && pt.Y >= petRect.Y + layout.DrawPetSize * 0.24f && pt.Y <= petRect.Y + layout.DrawPetSize * 0.78f)
                if (layout.DockOnLeft ? (pt.X >= 0 && pt.X <= petRect.Right + 86f * layout.Dpi) : (pt.X >= petRect.Left - 86f * layout.Dpi && pt.X <= layout.CanvasW))
                    return true;

            if (s.HoverMix > 0.25 && idx == hoveredSlotIndex)
            {
                if (!s.LastHoverCardRect.IsEmpty && RectangleF.Inflate(s.LastHoverCardRect, 4f * layout.Dpi, 4f * layout.Dpi).Contains(pt.X, pt.Y))
                    return true;
                if (pt.Y >= petRect.Y + layout.DrawPetSize * 0.12f && pt.Y <= petRect.Y + layout.DrawPetSize * 0.94f)
                    return layout.DockOnLeft ? (pt.X >= 0 && pt.X <= petRect.Right + 204f * layout.Dpi) : (pt.X >= petRect.Left - 204f * layout.Dpi && pt.X <= layout.CanvasW);
            }
            return false;
        }

        int FindNearestSlotByLocalY(int localY)
        {
            if (slots.Count == 0) return -1;
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
            int bestIdx = 0; float bestDist = float.MaxValue;
            for (int i = 0; i < slots.Count; i++)
            {
                float dist = Math.Abs(localY - (layout.StackStartY + (i + 0.5f) * layout.SlotPitch));
                if (dist < bestDist) { bestDist = dist; bestIdx = i; }
            }
            return bestIdx;
        }

        void ClearSlotRubTracking(EdgeDockSlot s, bool cancelActive)
        {
            s.HasLastHoverPt = false;
            s.RubAccumX = s.RubAccumY = 0.0;
            s.RubLastDirX = s.RubLastDirY = 0;
            s.RubReversals = 0;
            s.RubWindowTimer = 0.0;
            s.NuzzleSessionTime = 0.0;
            if (cancelActive)
            {
                s.NuzzleActive = false;
                s.NuzzleHoldTimer = 0.0;
            }
        }

        void ClearAllSlotNuzzleTracking(bool cancelActive)
        {
            for (int i = 0; i < slots.Count; i++) ClearSlotRubTracking(slots[i], cancelActive);
        }

        static bool StepRubAxis(ref double accum, ref int lastDir, double delta, double minStroke, out bool reversed)
        {
            reversed = false;
            if (Math.Abs(delta) < 0.25) return false;
            int deltaDir = delta > 0.0 ? 1 : -1;
            if (accum != 0.0 && Math.Sign(accum) != deltaDir) accum = delta;
            else accum += delta;

            if (Math.Abs(accum) < minStroke) return false;
            int strokeDir = accum > 0.0 ? 1 : -1;
            accum = 0.0;
            if (lastDir != 0 && lastDir != strokeDir) reversed = true;
            lastDir = strokeDir;
            return true;
        }

        bool RecordSlotRubMovement(EdgeDockSlot s, Point loc)
        {
            if (!s.HasLastHoverPt)
            {
                s.LastHoverLocalPt = loc;
                s.HasLastHoverPt = true;
                return false;
            }
            double dx = loc.X - s.LastHoverLocalPt.X;
            double dy = loc.Y - s.LastHoverLocalPt.Y;
            s.LastHoverLocalPt = loc;

            double stepDist = Math.Sqrt(dx * dx + dy * dy);
            if (stepDist < 1.0 || stepDist > 120.0 * currentDpi) return false;

            double minStroke = 8.0 * currentDpi;
            bool revX, revY;
            bool strokeX = StepRubAxis(ref s.RubAccumX, ref s.RubLastDirX, dx, minStroke, out revX);
            bool strokeY = StepRubAxis(ref s.RubAccumY, ref s.RubLastDirY, dy, minStroke, out revY);
            if (strokeX || strokeY) s.RubWindowTimer = 0.85;

            int newRevs = (revX ? 1 : 0) + (revY ? 1 : 0);
            if (newRevs > 0)
            {
                s.RubReversals += newRevs;
                s.RubWindowTimer = 0.85;
            }

            if (s.NuzzleActive)
            {
                s.NuzzleHoldTimer = 0.55;
                return true;
            }
            if (s.RubReversals >= 2)
            {
                if (s.HasEverNuzzled) s.NuzzleStyle = (s.NuzzleStyle + 1) % 4;
                s.HasEverNuzzled = true;
                s.NuzzleActive = true;
                s.NuzzleHoldTimer = 0.55;
                s.NuzzleSessionTime = 0.0;
                return true;
            }
            return false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (shuttingDown || bossHidden) return;
            if (pressedSlotIndex >= 0 && pressedSlotIndex < slots.Count) { HandleDragMove(); return; }

            bool hc, hr; int hs;
            HitTestLocal(e.Location, out hc, out hr, out hs);
            bool rimHit = false;
            if (!collapsed && slots.Count > 0)
            {
                LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
                RectangleF probeZone = (controlsRevealMix >= ControlsHitThreshold) ? layout.ControlsKeepRect : layout.EdgeRimHoverRect;
                rimHit = probeZone.Contains(e.Location.X, e.Location.Y);
                if (hs >= 0 && hs < slots.Count)
                {
                    double center = layout.StackStartY + (hs + .5) * layout.SlotPitch;
                    slots[hs].DesiredAimY = MathUtil.Clamp((e.Y - center) / (layout.DrawPetSize * .19), -1, 1);
                }
            }
            bool traceHit = (!collapsed && hs >= 0 && hs < slots.Count && slots[hs].SwarmHelperCount > 0 &&
                             !slots[hs].LastTraceBadgeRect.IsEmpty &&
                             RectangleF.Inflate(slots[hs].LastTraceBadgeRect, 3f * currentDpi, 3f * currentDpi).Contains(e.X, e.Y));
            bool changed = (hc != hoverCollapseBtn || hr != hoverRecallBtn || hs != hoveredSlotIndex || rimHit != hoverEdgeRimZone || traceHit != hoverTraceBadge);
            hoverCollapseBtn = hc; hoverRecallBtn = hr; hoveredSlotIndex = hs; hoverEdgeRimZone = rimHit; hoverTraceBadge = traceHit;
            if (!collapsed && (hc || hr || hs >= 0 || rimHit)) controlsGraceTimer = ControlsGraceSeconds;

            bool rubTriggered = false;
            if (!collapsed && !oleDragActive && hs >= 0 && hs < slots.Count)
            {
                for (int i = 0; i < slots.Count; i++)
                    if (i != hs) ClearSlotRubTracking(slots[i], true);
                rubTriggered = RecordSlotRubMovement(slots[hs], e.Location);
            }
            else
            {
                ClearAllSlotNuzzleTracking(true);
            }

            Cursor = (hc || hr || hs >= 0) ? Cursors.Hand : Cursors.Default;
            if (changed || rubTriggered) WakeAnimation();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (pressedSlotIndex >= 0) return;
            bool hadHover = hoverCollapseBtn || hoverRecallBtn || hoverEdgeRimZone || hoverTraceBadge || hoveredSlotIndex >= 0;
            if (!collapsed && (hadHover || controlsRevealMix > ControlsHitThreshold))
                controlsGraceTimer = Math.Max(controlsGraceTimer, ControlsGraceSeconds);
            hoverCollapseBtn = hoverRecallBtn = hoverEdgeRimZone = hoverTraceBadge = false; hoveredSlotIndex = -1;
            ClearAllSlotNuzzleTracking(true);
            Cursor = Cursors.Default;
            if (hadHover || controlsGraceTimer > 0.0) WakeAnimation();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (shuttingDown || bossHidden || e.Button != MouseButtons.Left) return;

            bool hc, hr; int hs;
            HitTestLocal(e.Location, out hc, out hr, out hs);
            if (hc) { ToggleCollapsed(); return; }
            if (hr) { Action cb = RequestRecallMainPet; if (cb != null) cb(); return; }
            if (hs >= 0 && hs < slots.Count)
            {
                pressedSlotIndex = hoveredSlotIndex = hs;
                pressDownScreen = Cursor.Position;
                previousDragX = pressDownScreen.X;
                downTime = clock.Elapsed.TotalSeconds;
                holdAtDrop = altHeld || EdgeMouseShortcut.AltOnly();
                isDraggingOut = dragCrossedThreshold = false;
                ClearSlotRubTracking(slots[hs], true);
                Capture = true;
                WakeAnimation();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (shuttingDown || bossHidden) return;

            if (e.Button == MouseButtons.Left && pressedSlotIndex >= 0 && pressedSlotIndex < slots.Count)
            {
                EdgeDockSlot slot = slots[pressedSlotIndex];
                Point upScreen = Cursor.Position;
                bool wasDragging = isDraggingOut;
                if (wasDragging) hoveredSlotIndex = -1;
                ReleaseCarriedPet();

                pressedSlotIndex = -1; isDraggingOut = dragCrossedThreshold = false;
                if (Capture) Capture = false;
                Cursor = Cursors.Hand;

                double moved = Math.Sqrt(Math.Pow(upScreen.X - pressDownScreen.X, 2) + Math.Pow(upScreen.Y - pressDownScreen.Y, 2));
                if (!wasDragging && moved < DragStartDistancePx)
                {
                    if (holdAtDrop) { WakeAnimation(); return; }
                    bool hitTrace = slot.SwarmHelperCount > 0 && !slot.LastTraceBadgeRect.IsEmpty &&
                                    RectangleF.Inflate(slot.LastTraceBadgeRect, 3f * currentDpi, 3f * currentDpi).Contains(e.X, e.Y);
                    bool hitPeerAlert = slot.WorkState == PetWorkState.PeerPing &&
                                        ((!slot.LastPeerPingPillRect.IsEmpty &&
                                          RectangleF.Inflate(slot.LastPeerPingPillRect, 3f * currentDpi, 3f * currentDpi).Contains(e.X, e.Y)) ||
                                         SlotPeerAlertClicked != null);
                    if (hitTrace && SlotTraceClicked != null)
                    {
                        Action<string> cb = SlotTraceClicked; if (cb != null) cb(slot.BotId);
                    }
                    else if (hitPeerAlert && SlotPeerAlertClicked != null)
                    {
                        Action<string> cb = SlotPeerAlertClicked; if (cb != null) cb(slot.BotId);
                    }
                    else
                    {
                        Action<string> cb = LeaderClicked; if (cb != null) cb(slot.BotId);
                    }
                }
                else if (ComputeInwardFromScreenEdge(upScreen.X) >= DragThresholdPx)
                {
                    slot.DragVisualX = slot.DragVisualY = slot.DragVelX = slot.DragVelY = 0.0;
                    Action<string, Point, bool> cb = LeaderDraggedOut;
                    if (cb != null) cb(slot.BotId, upScreen, holdAtDrop);
                }
                else
                {
                    slot.DragVelX = -Math.Max(120.0, slot.DragVisualX * 4.5);
                    slot.DragVelY = -slot.DragVisualY * 4.0;
                }
                WakeAnimation();
                return;
            }

            if (e.Button == MouseButtons.Right)
            {
                bool hc, hr; int hs;
                HitTestLocal(e.Location, out hc, out hr, out hs);
                if (hs >= 0 && hs < slots.Count) ShowSlotContextMenu(slots[hs], Cursor.Position);
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && pressedSlotIndex >= 0) CancelActiveDrag();
        }

        void HandleDragMove()
        {
            if (pressedSlotIndex < 0 || pressedSlotIndex >= slots.Count) return;
            Point curScreen = Cursor.Position;
            if (!isDraggingOut && Math.Sqrt(Math.Pow(curScreen.X - pressDownScreen.X, 2) + Math.Pow(curScreen.Y - pressDownScreen.Y, 2)) >= DragStartDistancePx)
            {
                isDraggingOut = true;
                Cursor = Cursors.SizeAll;
            }
            if (!isDraggingOut) return;

            EdgeDockSlot slot = slots[pressedSlotIndex];
            LayoutMetrics layout = ComputeScaledLayout(surfaceW, surfaceH, currentDpi, slots.Count, false, showRecallButton, dockOnLeft, petSizeAdjust);
            double inward = ComputeInwardFromScreenEdge(curScreen.X);
            dragCrossedThreshold = (inward >= DragThresholdPx);

            float bodySpan = layout.DrawPetSize * 0.56f;
            slot.DragVisualX = MathUtil.Clamp(inward - (BodyReveal(slot.ProtrusionCur) * bodySpan - 0.10 * bodySpan), 0.0, Math.Max(DragThresholdPx + 50.0 * currentDpi, surfaceW - layout.DrawPetSize * 0.58));
            double maxDy = Math.Max(layout.SlotPitch * 0.9, 64.0 * currentDpi);
            slot.DragVisualY = MathUtil.Clamp((curScreen.Y - winScreenY) - (layout.StackStartY + (pressedSlotIndex + 0.5f) * layout.SlotPitch), -maxDy, maxDy);
            slot.DragVelX = slot.DragVelY = 0.0;
            WakeAnimation();
        }

        double ComputeInwardFromScreenEdge(int screenX) { return dockOnLeft ? Math.Max(0.0, screenX - anchorWorkArea.Left) : Math.Max(0.0, anchorWorkArea.Right - screenX); }

        void CancelActiveDrag()
        {
            ReleaseCarriedPet();
            if (pressedSlotIndex >= 0 && pressedSlotIndex < slots.Count)
            {
                slots[pressedSlotIndex].DragVelX = -slots[pressedSlotIndex].DragVisualX * 4.5;
                slots[pressedSlotIndex].DragVelY = -slots[pressedSlotIndex].DragVisualY * 4.5;
            }
            pressedSlotIndex = -1; isDraggingOut = dragCrossedThreshold = false;
            if (Capture) Capture = false;
            Cursor = Cursors.Default;
            WakeAnimation();
        }

        public void SetCollapsed(bool value)
        {
            if (IsDisposed || shuttingDown || collapsed == value) return;
            collapsed = value;
            if (collapsed) EndPointerDrag();
            hoverCollapseBtn = hoverRecallBtn = hoverEdgeRimZone = false; hoveredSlotIndex = -1;
            controlsRevealMix = controlsGraceTimer = collapsedHoverMix = 0.0;
            ClearAllSlotNuzzleTracking(true);
            CancelActiveDrag();
            if (!collapsed) for (int i = 0; i < slots.Count; i++) slots[i].IntroBounce = 0.72;
            RecalculateAnchorMetrics();
            forceDirty = true;
            WakeAnimation();
            RenderNowIfVisible();
        }

        void ToggleCollapsed() { SetCollapsed(!collapsed); }

        void ShowSlotContextMenu(EdgeDockSlot slot, Point screenPt)
        {
            if (slot == null) return;
            CloseContextMenuIfOpen();
            string botId = slot.BotId;
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            if (slot.WorkState == PetWorkState.PeerPing)
                items.Add(TactileMenuItem.Action(I18n.T("查看好友宠协作提醒", "Team requests"), delegate { Action<string> cb = SlotPeerAlertClicked; if (cb != null) cb(botId); }, bold: true));
            if (slot.SwarmHelperCount > 0)
                items.Add(TactileMenuItem.Action(I18n.T("查看多宠接力分工", "Team progress"), delegate { Action<string> cb = SlotTraceClicked; if (cb != null) cb(botId); }, bold: slot.WorkState != PetWorkState.PeerPing));
            items.Add(TactileMenuItem.Action(I18n.T("打开对话工作台", "Open Studio"), delegate { Action<string> cb = LeaderRequestOpenChat; if (cb != null) cb(botId); }, bold: slot.WorkState != PetWorkState.PeerPing && slot.SwarmHelperCount <= 0));
            items.Add(TactileMenuItem.Action(I18n.T("请回桌面当主宠", "Make main pet"), delegate { Action<string> cb = LeaderPromoteToMain; if (cb != null) cb(botId); }));
            items.Add(TactileMenuItem.Separator());
            Action<PetSpec> showSize = RequestSizePicker;
            if (showSize != null)
                items.Add(TactileMenuItem.Action(PetSizing.MenuTitle, delegate { showSize(slot.Spec); }));
            items.Add(TactileMenuItem.Action(I18n.T("投喂文件...", "Attach files…"), delegate { Action<string> cb = LeaderRequestFeedDialog; if (cb != null) cb(botId); }));
            items.Add(TactileMenuItem.Action(I18n.T("打开工作守则", "Open instructions"), delegate { Action<string> cb = LeaderRequestOpenHandbook; if (cb != null) cb(botId); }));
            items.Add(TactileMenuItem.Action(I18n.T("打包成萌宠蛋", "Export pet egg"), delegate { Action<string> cb = LeaderRequestExportEgg; if (cb != null) cb(botId); }));
            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(I18n.T("收进后台", "Hide pet"), delegate { Action<string> cb = LeaderRequestHideToBack; if (cb != null) cb(botId); }));

            TactilePopupMenu.ShowAt(this, screenPt, items, palette, currentDpi, (int)Math.Round(192f * currentDpi));
        }

        void CloseContextMenuIfOpen()
        {
            TactilePopupMenu.CloseActive();
        }

        protected override void OnDragEnter(DragEventArgs e)
        {
            base.OnDragEnter(e);
            if (shuttingDown || bossHidden || !ClipboardManager.AcceptsDrop(e)) { e.Effect = DragDropEffects.None; return; }
            if (collapsed && slots.Count > 0) { collapsed = false; RecalculateAnchorMetrics(); }
            if (slots.Count == 0) { e.Effect = DragDropEffects.None; return; }

            e.Effect = DragDropEffects.Copy;
            oleDragActive = true;
            oleDragSlotIndex = FindNearestSlotByLocalY(e.Y - winScreenY);
            forceDirty = true;
            WakeAnimation();
            RenderNowIfVisible();
        }

        protected override void OnDragOver(DragEventArgs e)
        {
            base.OnDragOver(e);
            if (shuttingDown || bossHidden || slots.Count == 0 || !ClipboardManager.AcceptsDrop(e)) { e.Effect = DragDropEffects.None; return; }
            e.Effect = DragDropEffects.Copy;
            oleDragActive = true;
            int nextIdx = FindNearestSlotByLocalY(e.Y - winScreenY);
            if (nextIdx != oleDragSlotIndex) { oleDragSlotIndex = nextIdx; WakeAnimation(); }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            oleDragActive = false; oleDragSlotIndex = -1;
            WakeAnimation();
        }

        protected override void OnDragDrop(DragEventArgs e)
        {
            base.OnDragDrop(e);
            oleDragActive = false;
            int idx = (oleDragSlotIndex >= 0 && oleDragSlotIndex < slots.Count) ? oleDragSlotIndex : FindNearestSlotByLocalY(e.Y - winScreenY);
            oleDragSlotIndex = -1;
            if (shuttingDown || bossHidden || idx < 0 || idx >= slots.Count || e.Data == null) { WakeAnimation(); return; }

            EdgeDockSlot targetSlot = slots[idx];
            targetSlot.IntroBounce = 0.85;
            string botId = targetSlot.BotId;
            ClipboardManager.PastedAttachment item = ClipboardManager.ReadDrop(e);
            WakeAnimation();
            if (item == null) return;
            DispatchAsync(delegate
            {
                Action<string, ClipboardManager.PastedAttachment> cb = DroppedOnLeader;
                if (!bossHidden && cb != null) cb(botId, item);
            });
        }

        void DispatchAsync(Action act)
        {
            Action safe = delegate { if (!IsDisposed && !shuttingDown) act(); };
            if (IsHandleCreated) BeginInvoke(safe); else safe();
        }

        int FindSlotIndex(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return -1;
            for (int i = 0; i < slots.Count; i++)
                if (string.Equals(slots[i].BotId, botId, StringComparison.Ordinal)) return i;
            return -1;
        }

        void InvalidateAllSlotCaches() { for (int i = 0; i < slots.Count; i++) slots[i].DisposeCache(); }
        void EnsureTopMost() { if (IsHandleCreated && Visible) Win32Ui.RaiseTopMostNoActivate(Handle); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                shuttingDown = true;
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                ReleaseCarriedPet();
                tickTimer.Stop(); tickTimer.Dispose();
                CloseContextMenuIfOpen();
                InvalidateAllSlotCaches();
                if (petRenderer != null) { petRenderer.Dispose(); petRenderer = null; }
                surface.Dispose();
                sfCenter.Dispose(); sfLeft.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
