using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    // 按下不算拖动。一旦越过抖动范围就保持到松手，即使折返到起点。
    internal struct PointerDrag
    {
        Point origin;
        public bool Down { get; private set; }
        public bool Dragging { get; private set; }

        public void Begin(Point start)
        {
            origin = start;
            Down = true;
            Dragging = false;
        }

        public bool Update(bool down, Point at, double scale)
        {
            if (!down) { this = new PointerDrag(); return false; }
            if (!Down) Begin(at);
            if (!Dragging)
            {
                double dx = at.X - origin.X, dy = at.Y - origin.Y;
                double threshold = 4 * Math.Max(1, scale);
                Dragging = dx * dx + dy * dy >= threshold * threshold;
            }
            return Dragging;
        }
    }

    internal sealed partial class DesktopPet
    {
        const int ScreenPollInterval = 235;
        readonly Timer presenceTimer = new Timer { Interval = 40 };
        EdgeMouseShortcut edgeShortcut;
        PetGrip mainGrip;
        bool prepareGrab, grabbingWithAlt, waitAltUp;
        double grabAt, previousGripX, altPressedAt = -1, lastEdgeToggle = -1;
        bool CanUsePetGestures
        {
            get { return !shuttingDown && !bossHidden && !settings.Paused && activeSnip == null && !mainCovered; }
        }

        bool CanWatchDockDrag
        {
            get { return settings.FollowMode == (int)PetFollowMode.EdgeOnly && CanUsePetGestures &&
                !IsStudioVisible && !scurryActive && !dockCovered && edgeDock != null && !edgeDock.IsDisposed &&
                edgeDock.Visible && !edgeDock.IsCollapsed && !edgeDock.IsPulling; }
        }

        bool offerDrop;
        double lastDragHold;
        bool CanOfferDrop
        {
            get { return CanUsePetGestures && !scurryActive && !IsStudioVisible && !prepareGrab && !grabbingWithAlt &&
                !stayPutMouseDown && settings.FollowMode == (int)PetFollowMode.FollowMouse; }
        }
        bool CanReceiveDrop
        {
            get { return IsStayPutInteractive || (offerDrop && CanOfferDrop); }
        }

        // 只在已有按键拖动靠近时站稳。窗口仍只接收宠物实心区域上的拖放。
        void UpdateDropTarget(bool down, Point at, double now)
        {
            if (!CanOfferDrop) { SetDropTarget(false); return; }
            if (!down)
            {
                // 系统有时先通知按键抬起，再交付 OLE 数据。
                if (!feedDragActive || now - lastDragHold > .22) SetDropTarget(false);
                return;
            }
            lastDragHold = now;
            if (!offerDrop && !pointerDrag.Dragging) return;
            double dx = at.X - lastPetWorldX, dy = at.Y - lastPetWorldY;
            double reach = Math.Max(surfaceSize, 160 * currentDpi) * (offerDrop ? 1.6 : 1);
            SetDropTarget(feedDragActive || dx * dx + dy * dy < reach * reach);
        }

        void SetDropTarget(bool active)
        {
            if (offerDrop == active) return;
            offerDrop = active;
            SyncMainPetHitTestMode();
        }

        bool MainInteractive
        {
            get { return CanReceiveDrop || ((prepareGrab || grabbingWithAlt) && CanUsePetGestures &&
                !scurryActive && !IsStudioVisible && settings.FollowMode == (int)PetFollowMode.FollowMouse); }
        }

        void StartPresence()
        {
            if (singleInstanceWakeEvent == null || shuttingDown) return;
            presenceTimer.Tick -= PollPresence;
            presenceTimer.Tick += PollPresence;
            UpdateMouseBinding();
            presenceTimer.Start();
        }

        void UpdateMouseBinding()
        {
            nextScreenCheck = 0;
            PollPresence(null, EventArgs.Empty);
        }

        // 显示状态切换和落地时立即更新，避免等下一次全屏检测才响应。
        void SyncPetInput()
        {
            if (singleInstanceWakeEvent == null || !IsHandleCreated || shuttingDown || teardownDone) return;
            if (offerDrop && !CanOfferDrop) SetDropTarget(false);
            bool active = CanUsePetGestures;
            bool trackMain = active && !IsStudioVisible && !scurryActive && settings.FollowMode != (int)PetFollowMode.EdgeOnly;
            if (!trackMain) pointerDrag = new PointerDrag();
            SetRawMouseInput(trackMain);

            bool needed = settings.AltMiddle && active && !dockCovered;
            if (needed && edgeShortcut == null) edgeShortcut = new EdgeMouseShortcut(Handle);
            if (edgeShortcut == null) return;
            // 先于边缘窗口首帧启用按下通知，消息到达时再核对窗口是否可交互。
            edgeShortcut.WatchDockDrag = needed && !IsStudioVisible && !scurryActive &&
                settings.FollowMode == (int)PetFollowMode.EdgeOnly;
            edgeShortcut.WatchAlt = (active && !IsStudioVisible) || (!dockCovered && edgeDock != null && edgeDock.Visible);
            edgeShortcut.Enabled = needed && !stayPutMouseDown && !scurryActive &&
                (edgeDock == null || !edgeDock.IsPulling) &&
                (coveringBounds.IsEmpty || !coveringBounds.Contains(Cursor.Position));
            // 已接收的中键按下必须配对处理抬起，避免把半次点击交给别的软件。
            if (!needed && !edgeShortcut.Captured)
            {
                edgeShortcut.Dispose();
                edgeShortcut = null;
            }
        }

        void StopPresence()
        {
            presenceTimer.Stop();
            SetRawMouseInput(false);
            if (edgeShortcut != null) { edgeShortcut.Dispose(); edgeShortcut = null; }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (!teardownDone) StopPresence();
            base.OnHandleDestroyed(e);
        }

        void PollPresence(object sender, EventArgs e)
        {
            if (singleInstanceWakeEvent == null || shuttingDown || teardownDone || IsDisposed) return;
            double now = clock.Elapsed.TotalSeconds;
            CheckCoveredScreens(now);
            if (taskToasts.Count > 0 || activeTaskToast != null) DeliverTaskToast();
            SyncPetInput();
            if (edgeShortcut != null && edgeShortcut.Failed)
            {
                edgeShortcut.Failed = false;
                ShowFloatingStatus(I18n.T("Alt + 滚轮按键暂不可用，可在工作台派去边缘", "Alt + middle click unavailable. Dock from Studio."));
            }
            if (offerDrop && !CanOfferDrop) SetDropTarget(false);
            bool active = CanUsePetGestures;
            bool fallback = (edgeShortcut == null || !edgeShortcut.Sampling) &&
                (active || (!dockCovered && edgeDock != null && edgeDock.Visible));
            // 主宠活动时借动画帧检查全屏，定时器只做兜底。收起后独立检测以便及时恢复。
            int want = fallback ? 46 : (Visible && tickTimer.Enabled ? 1200 : ScreenPollInterval);
            if (presenceTimer.Interval != want) presenceTimer.Interval = want;
            if (fallback)
            {
                UpdateAltResponse(now, EdgeMouseShortcut.AltOnly());
                if (CanWatchDockDrag && EdgeMouseShortcut.LeftDown)
                    edgeDock.BeginPointerDrag(hiveEngine.ActiveBotId, Cursor.Position, true);
            }
            else if ((waitAltUp || prepareGrab) && !EdgeMouseShortcut.AltOnly())
                UpdateAltResponse(now, false);
        }

        void ReceiveAlt(bool down)
        {
            double now = clock.Elapsed.TotalSeconds;
            if (down) altPressedAt = now - 0.04;
            UpdateAltResponse(now, down);
        }

        void UpdateAltResponse(double now, bool down)
        {
            if (!down) { waitAltUp = false; altPressedAt = -1; }
            else if (altPressedAt < 0) altPressedAt = now;
            bool ready = down && !waitAltUp && now - altPressedAt >= 0.028 && !scurryActive && activeSnip == null &&
                !settings.Paused && !bossHidden && !shuttingDown;
            if (edgeDock != null && !edgeDock.IsDisposed) edgeDock.SetAltHeld(ready && !dockCovered);
            ready = ready && !mainCovered && !IsStudioVisible && settings.FollowMode != (int)PetFollowMode.EdgeOnly;
            if (prepareGrab == ready) return;
            prepareGrab = ready;
            SyncMainPetHitTestMode();
            WakeMainLoop();
        }

        void ToggleEdgeFromMouse()
        {
            double now = clock.Elapsed.TotalSeconds;
            if (!settings.AltMiddle || !CanUsePetGestures || dockCovered || stayPutMouseDown ||
                scurryActive || (edgeDock != null && edgeDock.IsPulling) || now - lastEdgeToggle < 0.36) return;
            lastEdgeToggle = now;
            waitAltUp = EdgeMouseShortcut.AltOnly();
            UpdateAltResponse(now, waitAltUp);
            lastLeftDownTime = -10;
            if (settings.FollowMode == (int)PetFollowMode.EdgeOnly)
            {
                if (IsStudioVisible) studio.Hide();
                SetFollowMode(PetFollowMode.FollowMouse, false);
            }
            else StartScurryMainPetToEdge();
        }

        bool OnPaintedPet(Point screen)
        {
            // 下一帧已安排重画时，屏幕上仍显示上一帧，沿用其透明度做点击判断。
            if (!surface.IsReady || lastRenderedSize != surfaceSize) return false;
            int x = screen.X - lastRenderedDstX, y = screen.Y - lastRenderedDstY;
            if (x < 0 || y < 0 || x >= surfaceSize || y >= surfaceSize) return false;
            return Marshal.ReadByte(surface.Bits, 4 * (y * surfaceSize + x) + 3) >= 96;
        }

        void BeginPetGrab(Point where, bool withAlt)
        {
            if (!MainInteractive || scurryActive) return;
            grabbingWithAlt = withAlt;
            grabAt = clock.Elapsed.TotalSeconds;
            previousGripX = lastPetWorldX;
            stayPutMouseDown = true;
            stayPutDraggingPet = false;
            stayPutDownScreen = where;
            stayPutStartWorldX = stayPutDragX = lastPetWorldX;
            stayPutStartWorldY = stayPutDragY = lastPetWorldY;
            if (grabbingWithAlt) pendingClickMask &= ~1;
            Capture = true;
            SyncPetInput();
            WakeMainLoop();
        }

        void MovePetGrab(Point cur)
        {
            if (!stayPutMouseDown || !MainInteractive) return;
            int dx = cur.X - stayPutDownScreen.X, dy = cur.Y - stayPutDownScreen.Y;
            if (!stayPutDraggingPet && dx * dx + dy * dy >= 25)
            {
                stayPutDraggingPet = true;
                lastLeftDownTime = -10;
                Cursor = Cursors.SizeAll;
            }
            if (!stayPutDraggingPet) return;
            Rectangle vb = SystemInformation.VirtualScreen;
            stayPutDragX = MathUtil.Clamp(stayPutStartWorldX + dx, vb.Left + 36, vb.Right - 36);
            stayPutDragY = MathUtil.Clamp(stayPutStartWorldY + dy, vb.Top + 48, vb.Bottom - 24);
            WakeMainLoop();
        }

        void EndPetGrab(Point release, bool cancelled)
        {
            if (!stayPutMouseDown) return;
            if (!cancelled) MovePetGrab(release);
            bool moved = stayPutDraggingPet;
            bool altDrop = grabbingWithAlt && !cancelled && moved;
            grabbingWithAlt = stayPutMouseDown = stayPutDraggingPet = false;
            if (Capture) Capture = false;
            SyncPetInput();
            Cursor = Cursors.Default;
            if (moved && !cancelled)
            {
                brain.Reset(stayPutDragX, stayPutDragY, clock.Elapsed.TotalSeconds);
                lastPetWorldX = stayPutDragX;
                lastPetWorldY = stayPutDragY;
                if (altDrop)
                {
                    Rectangle bounds = Screen.FromPoint(release).Bounds;
                    int margin = (int)Math.Round(30 * currentDpi);
                    if (release.X < bounds.Left + margin || release.X >= bounds.Right - margin)
                    {
                        settings.DockOnLeft = release.X < bounds.Left + margin;
                        EnsureEdgeDock().SetDockSide(settings.DockOnLeft);
                        StartScurryMainPetToEdge();
                    }
                    else if (settings.FollowMode != (int)PetFollowMode.StayPut)
                    {
                        settings.PlacedSize100 = PetSizing.PlacedSizeFor(surfaceSize, currentDpi, settings.PetSizeAdjust);
                        settings.FollowMode = lastAppliedFollowMode = (int)PetFollowMode.StayPut;
                        settings.Save();
                        SyncMainPetVisibility(); RefreshTrayMenu();
                    }
                }
            }
            SyncMainPetHitTestMode();
            WakeMainLoop();
        }
    }
}
