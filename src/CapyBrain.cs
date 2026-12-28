using System;

namespace CapyCursor
{
    internal struct BrainInput
    {
        public double Time;
        public double Dt;
        public double MouseX;       // Relative to virtual desktop / stage
        public double MouseY;
        public double BoundsLeft;
        public double BoundsTop;
        public double BoundsWidth;
        public double BoundsHeight;
        public double UnitPixels;   // Pixels per model unit
        public int ClickMask;       // 1=Left, 2=Right, 4=Middle
        public int WheelDelta;
        public bool WatchingDrag;
        public bool VolumePressed;
        public bool AllowMelon;
        public bool AllowWheelRoll;  // Off by default so browsing pages never triggers unwanted rolls!
        public bool AllowTurboClick; // On by default: rapid clicking speeds up the capybara!
        public int ActiveToy;
        public bool ToyReaction;
        public bool AiThinking;      // True while AI is streaming a reply
        public string ReminderText;  // Non-null when an alarm triggers
        public string DemoAction;
        public bool FastIdle;        // True in automated verification
        public PetWorkState WorkState;
        public int SwarmHelperCount;
        public double FeedLevel;
        public PetFollowMode FollowMode;
        public bool ScurryToEdge;
        public double ScreenScale;  // 起跑屏幕的缩放，与桌宠本身的大小无关。
        public double EdgeTargetX;
        public double EdgeTargetY;
    }

    internal struct BrainOutput
    {
        public double PosX;         // Screen/stage X of capybara ground center
        public double PosY;         // Screen/stage Y of capybara ground center
        public CapyPose Pose;
        public string StateName;
        public string SoundCue;     // Non-null when a new one-shot/loop sound cue triggers
        public int RecommendedFps;  // Adaptive power-saving FPS (60 active, 20 chill, 10 sleeping)
        public bool ArrivedAtEdge;
        public double RunProgress;
    }

    internal sealed class CapyBrain
    {
        readonly Random rng = new Random(Guid.NewGuid().GetHashCode());

        // Position & motion state in screen/stage pixels
        double posX, posY;
        double runFromX, runFromY, runToX, runToY, runTime, runLength;
        bool runningToDock;
        double velX, velY;
        double yaw;
        double turnLeadYaw;
        double prevMouseX, prevMouseY;
        double mouseSpeedSmooth;
        double pointerRest, arrivalLead;
        const double WalkSpeed = 125.0, ApproachFloor = 0.18, FirstQuirkDelay = 5.0;
        bool initialized;

        // Gait & state machine
        string state = "idle";
        bool spontaneousAction;
        int triplePawStep;
        double triplePawNextAt;
        double stateAge;
        double stateDuration;
        double melonAnchorX, melonAnchorY, melonDwell, melonProgress;
        double stillSeconds;
        double stridePhase;
        double gaitMix;

        // Smooth pose crossfading
        CapyPose prevPose = CapyPose.Default();
        CapyPose curPose = CapyPose.Default();
        double blendDur = 0.20;
        double blendAge = 1.0;

        // Overlays (paw slap & squeak can play on top of idle/sit/walk!)
        int slapMask;
        double slapTimer = -1.0;
        bool slapHitFired;
        double squeakTimer = -1.0;

        // Pounce / hop trajectory
        double hopStartX, hopStartY, hopEndX, hopEndY;
        double hopCooldown;

        // Petting (back-and-forth nuzzle), shake, startle & idle quirks
        double petCharge, petLean, petLeanY;
        int nuzzleStyle = 3;
        double nuzzleStyleTimer;
        double rubAccumX, rubAccumY;
        int rubDirX, rubDirY, rubReversals;
        double rubWindow;
        double shakeScore, shakeLastDir, shakeDirChanges, shakeWindow;
        double startleCooldown;
        double quirkCooldown = 5.5;
        double sleepPeek;
        double lastSleepCue = -10.0;
        double lastMunchCue = -10.0;
        double lastPurrCue = -10.0;
        bool nodJoltFired;
        int lastQuirkIdx = -1;

        // Rapid-click turbo boost ("狂点鼠标越跑越快"!) + AI thinking & reminder bubble timers
        double turboCharge;
        double lastClickTime = -10.0;
        double reminderUntil;
        string activeReminderText;

        // Eye blink & ear wiggle timers
        double blinkTimer, nextBlink = 2.8, blinkDur = 0.16;
        double earTimer, nextEar = 3.5;
        int earSide = 1;

        // Signature 2D spring-damper physics for the head-balanced tangerine/topper!
        double topTiltX, topVelX;
        double topTiltZ, topVelZ;
        double topBounceY, topBounceVel;
        double prevSpeed;

        public string CurrentState { get { return state; } }

        public void Reset(double x, double y, double now)
        {
            posX = x;
            posY = y;
            runningToDock = false;
            Recalling = false;
            velX = velY = 0.0;
            yaw = 0.28;
            turnLeadYaw = 0.0;
            prevMouseX = x;
            prevMouseY = y;
            mouseSpeedSmooth = pointerRest = arrivalLead = 0.0;
            state = "idle";
            spontaneousAction = false;
            triplePawStep = 0;
            stateAge = 0.0;
            stateDuration = 0.0;
            stillSeconds = 0.0;
            stridePhase = 0.0;
            gaitMix = 0.0;
            slapMask = 0;
            slapTimer = -1.0;
            squeakTimer = -1.0;
            petCharge = petLean = petLeanY = 0.0;
            nuzzleStyle = 3;
            nuzzleStyleTimer = 0.0;
            ClearRubGesture();
            shakeScore = shakeDirChanges = shakeWindow = 0.0;
            hopCooldown = startleCooldown = sleepPeek = 0.0;
            quirkCooldown = 5.5;
            nodJoltFired = false;
            lastQuirkIdx = -1;
            turboCharge = 0.0;
            lastClickTime = -10.0;
            reminderUntil = 0.0;
            activeReminderText = null;
            topTiltX = topVelX = topTiltZ = topVelZ = topBounceY = topBounceVel = 0.0;
            prevSpeed = 0.0;
            prevPose = curPose = CapyMoves.Idle(now);
            blendAge = 1.0;
            initialized = true;
        }

        internal bool Recalling { get; private set; }
        internal CapyPose CurrentPose { get { return curPose; } }

        // 直接从已经画出的姿势迈步。转身与位移同时发生，召唤没有独立的出场动画。
        internal void BeginRecall(double x, double y, double now, CapyPose start)
        {
            Reset(x, y, now);
            Recalling = true;
            yaw = start.Yaw;
            prevPose = curPose = start;
            SwitchState("walk", 0.18, 0);
        }

        // 在屏幕边缘点它时，从屏幕内侧接近鼠标。只调整落脚方向，速度和收步沿用日常跟随。
        void AimFromEdge(BrainInput input, double unitPx, ref double toX, ref double toY, ref double distance)
        {
            double gap = 52.0 * unitPx, margin = gap + 42.0 * unitPx;
            double x = input.MouseX, y = input.MouseY;
            if (x < input.BoundsLeft + margin) x += gap;
            else if (x > input.BoundsLeft + input.BoundsWidth - margin) x -= gap;
            else if (y < input.BoundsTop + margin) y += gap;
            else if (y > input.BoundsTop + input.BoundsHeight - margin) y -= gap;
            else return;

            ClampToWorkspace(input, unitPx, ref x, ref y);
            toX = x - posX; toY = y - posY;
            double remaining = Math.Sqrt(toX * toX + toY * toY);
            // 跟随会在目标前提前停步，把目标放在安全落点的前方。
            distance = remaining + gap;
            double ratio = distance / Math.Max(remaining, 0.01);
            toX *= ratio; toY *= ratio;
        }

        void ClearRubGesture()
        {
            rubAccumX = rubAccumY = 0.0;
            rubDirX = rubDirY = rubReversals = 0;
            rubWindow = 0.0;
        }

        void SwitchState(string next, double crossfadeSec, double durationSec)
        {
            if (state == next && durationSec <= 0.0) return;
            prevPose = curPose;
            state = next;
            spontaneousAction = false;
            stateAge = 0.0;
            stateDuration = durationSec;
            blendDur = Math.Max(0.06, crossfadeSec);
            blendAge = 0.0;
        }

        static void ClampToWorkspace(BrainInput input, double unitPx, ref double x, ref double y)
        {
            double pad = 42.0 * unitPx;
            if (input.BoundsWidth > pad * 2)
                x = MathUtil.Clamp(x, input.BoundsLeft + pad, input.BoundsLeft + input.BoundsWidth - pad);
            if (input.BoundsHeight > pad * 2)
                y = MathUtil.Clamp(y, input.BoundsTop + pad, input.BoundsTop + input.BoundsHeight - pad * 0.65);
        }

        // 头尾各用四分之一路程时间加减速。中段保持匀速，避免在屏幕中央突然窜出去。
        static double DockTravel(double progress, out double pace)
        {
            const double ramp = 0.25;
            double edge = Math.Min(progress, 1.0 - progress);
            if (edge >= ramp)
            {
                pace = 1.0;
                return (progress - ramp * 0.5) / (1.0 - ramp);
            }
            double u = edge / ramp;
            pace = u * u * (3.0 - 2.0 * u);
            double distance = ramp * u * u * u * (1.0 - 0.5 * u) / (1.0 - ramp);
            return progress < 0.5 ? distance : 1.0 - distance;
        }

        void StartWatching(bool preview = false)
        {
            SwitchState(preview ? "eager" : "watchDrag", 0.16, preview ? 2.65 : 0);
            melonDwell = melonProgress = 0;
            velX = velY = gaitMix = turnLeadYaw = 0;
            stillSeconds = arrivalLead = turboCharge = petCharge = 0;
            slapTimer = -1;
            slapMask = triplePawStep = 0;
            shakeWindow = shakeDirChanges = shakeScore = shakeLastDir = 0;
            ClearRubGesture();
        }

        // 锚点取相对脚底的位置。微小手抖不重置计时，持续慢拖仍会离开锚点。
        double UpdateMelonDwell(double dx, double dy, double unitPx, double dt, bool enabled)
        {
            const double radius = 52, tolerance = 2, delay = 0.9;
            double x = dx / unitPx, y = dy / unitPx + 30;
            double mx = x - melonAnchorX, my = y - melonAnchorY;
            if (!enabled || x * x + y * y > radius * radius)
                melonDwell = 0;
            else if (melonDwell == 0 || mx * mx + my * my > tolerance * tolerance)
            {
                melonAnchorX = x;
                melonAnchorY = y;
                melonDwell = dt;
            }
            else melonDwell = Math.Min(delay, melonDwell + dt);

            melonProgress = MathUtil.Clamp01(melonProgress + (melonDwell >= delay ? dt / .32 : -dt / .20));
            return MathUtil.SmoothStep(0, 1, melonProgress);
        }

        CapyPose WatchPointer(double dx, double dy, double unitPx, double dt, double melon)
        {
            // 相对眼睛而非脚底计算视线。离脸很近时缩小转角，避免来回跳。
            dx /= unitPx;
            dy = -dy / unitPx - 34;
            double distance = Math.Sqrt(dx * dx + dy * dy + 34 * 34);
            double x = dx / distance, y = dy / distance;
            double focus = MathUtil.DampFactor(26, dt);
            double eyeX = MathUtil.Lerp(curPose.GazeX, MathUtil.Clamp(x * 1.25, -1, 1), focus);
            double eyeY = MathUtil.Lerp(curPose.GazeY, MathUtil.Clamp(y * 1.25, -1, 1), focus);
            CapyPose pose = CapyMoves.WatchDrag(stateAge, eyeX, eyeY, melon);
            yaw = MathUtil.LerpAngle(yaw, x * 0.26, MathUtil.DampFactor(9.5, dt));
            pose.LookYaw = MathUtil.Lerp(curPose.LookYaw, x * 0.30, MathUtil.DampFactor(15, dt));
            pose.LookPitch = MathUtil.Lerp(curPose.LookPitch, pose.LookPitch, MathUtil.DampFactor(15, dt));
            return pose;
        }

        public BrainOutput Step(BrainInput input)
        {
            double dt = MathUtil.Clamp(input.Dt, 0.001, 0.08);
            if (!initialized) Reset(input.MouseX, input.MouseY, input.Time);

            if (Recalling && (input.ScurryToEdge || input.FollowMode != PetFollowMode.FollowMouse ||
                !string.IsNullOrEmpty(input.DemoAction))) Recalling = false;
            bool watching = input.WatchingDrag && !input.ScurryToEdge && !Recalling && string.IsNullOrEmpty(input.DemoAction);
            if (!watching && state == "watchDrag") SwitchState("idle", 0.18, 0);
            string soundCue = null;

            // Mouse delta & speed
            double mdx = input.MouseX - prevMouseX;
            double mdy = input.MouseY - prevMouseY;
            double mDist = Math.Sqrt(mdx * mdx + mdy * mdy);
            double mSpeed = mDist / dt;
            pointerRest = mDist == 0.0 ? pointerRest + dt : 0.0;
            mouseSpeedSmooth = MathUtil.Lerp(mouseSpeedSmooth, mSpeed, MathUtil.DampFactor(14.0, dt));
            prevMouseX = input.MouseX;
            prevMouseY = input.MouseY;

            // Vector from capybara center to mouse
            double toX = input.MouseX - posX;
            double toY = input.MouseY - posY;
            double distToMouse = Math.Sqrt(toX * toX + toY * toY);
            double unitPx = Math.Max(0.6, input.UnitPixels);

            // Cooldowns
            if (hopCooldown > 0) hopCooldown = Math.Max(0, hopCooldown - dt);
            if (startleCooldown > 0) startleCooldown = Math.Max(0, startleCooldown - dt);
            if (quirkCooldown > 0) quirkCooldown = Math.Max(0, quirkCooldown - dt);
            if (sleepPeek > 0) sleepPeek = Math.Max(0, sleepPeek - dt * 0.9);

            // 1. Handle Studio Demo action requests
            if (!string.IsNullOrEmpty(input.DemoAction))
            {
                TriggerDemo(input.DemoAction, input.Time, ref soundCue);
            }
            if (triplePawStep > 0 && input.Time >= triplePawNextAt)
            {
                int mask = triplePawStep == 1 ? 1 : (triplePawStep == 2 ? 2 : 3);
                StartPawSlap(mask);
                triplePawStep = triplePawStep == 3 ? 0 : triplePawStep + 1;
                triplePawNextAt = input.Time + 0.42;
            }

            // 直接触发的提醒、按键、滚轮、点击与拖动。
            if (!string.IsNullOrEmpty(input.ReminderText))
            {
                activeReminderText = input.ReminderText;
                reminderUntil = input.Time + 8.0;
                if (!Recalling && !watching) SwitchState("juggle", 0.16, 1.65);
                soundCue = "squeak";
            }
            if (input.Time >= reminderUntil) activeReminderText = null;

            if (input.VolumePressed)
            {
                squeakTimer = 0.0;
                topBounceVel += 18.0;
                soundCue = "squeak";
                if (state == "sleep" || state == "lieDown")
                    SwitchState("idle", 0.20, 0);
            }

            bool scurryActive = input.ScurryToEdge || Recalling;
            bool arrivedAtEdge = false;
            if (!scurryActive) runningToDock = false;
            double runProgress = 0.0;
            double stopRadius = 54.0 * unitPx;
            double wakeRadius = 76.0 * unitPx;
            double slowRadius = stopRadius + 150.0 * unitPx;

            if (watching)
            {
                if (state != "watchDrag") StartWatching();
            }
            else if (!scurryActive)
            {
                if (input.AllowWheelRoll && input.WheelDelta != 0 && state != "roll" && state != "dizzy")
                {
                    SwitchState("roll", 0.14, 0.95);
                    velX *= 0.3; velY *= 0.3;
                    soundCue = "roll";
                }

                bool nearCursor = distToMouse <= stopRadius * 1.35 || input.FollowMode != PetFollowMode.FollowMouse;
                if (input.ClickMask != 0 && state != "roll" && state != "dizzy" && state != "melon")
                {
                    int paw = (input.ClickMask & 4) != 0 ? 3 : ((input.ClickMask & 2) != 0 ? 2 : 1);
                    StartPawSlap(paw);
                    if (state == "sleep") SwitchState("wake", 0.18, 1.35);

                    // Rapid-click turbo boost: accelerates long-distance catch-up, never revs up right next to cursor!
                    if (input.AllowTurboClick)
                    {
                        double distScale = input.FollowMode == PetFollowMode.FollowMouse
                            ? MathUtil.SmoothStep(stopRadius * 0.95, slowRadius, distToMouse)
                            : 0.0;
                        double gap = input.Time - lastClickTime;
                        lastClickTime = input.Time;
                        if (distScale > 0.01)
                        {
                            double add = (gap < 0.70) ? (gap < 0.30 ? 0.24 : 0.16) : 0.08;
                            turboCharge = Math.Min(1.0, turboCharge + add * distScale);
                            if (gap < 0.70) topBounceVel += 6.0 * turboCharge * distScale;
                        }
                    }
                }
                else if (turboCharge > 0)
                {
                    // Rapid discharge inside slowRadius / near cursor so arrival brakes smoothly without lingering surge!
                    double coolRate = nearCursor
                        ? 2.2
                        : MathUtil.Lerp(1.6, 0.65, MathUtil.SmoothStep(stopRadius * 1.35, slowRadius, distToMouse));
                    turboCharge = Math.Max(0.0, turboCharge - dt * coolRate);
                }
                if (nearCursor && turboCharge > 0)
                {
                    turboCharge = Math.Max(0.0, turboCharge - dt * 2.2);
                }

                // 3. Shake detector (gentle wiggle outside pet -> happy spin, frantic shake -> dizzy tumble!)
                bool inPetZone = distToMouse < 56.0 * unitPx &&
                                 input.MouseY < posY + 28.0 * unitPx &&
                                 input.MouseY > posY - 72.0 * unitPx;
                if (!(inPetZone && mSpeed < 1050.0) && state != "pet")
                    UpdateShakeDetector(mdx, mSpeed, dt, ref soundCue);

                // 4. Startle detector (super fast cursor dash straight at a calm capybara!)
                if (startleCooldown <= 0 &&
                    (state == "idle" || state == "sit" || state == "lieDown") &&
                    distToMouse < 46.0 * unitPx && mSpeed > 1850.0)
                {
                    // Check if mouse is moving TOWARD the capybara
                    double dot = (mdx * (-toX) + mdy * (-toY));
                    if (dot > 0)
                    {
                        SwitchState("startle", 0.07, 0.92);
                        startleCooldown = 5.0;
                        soundCue = "pop";
                    }
                }

                // 5. Back-and-forth rub ("来回蹭") detector: requires >= 2 stroke reversals inside the pet zone!
                //    A single straight pass-through or stationary hover never triggers nuzzle.
                bool gentleRubMove = inPetZone && mSpeed > 15.0 && mSpeed < 1050.0;
                bool canNuzzle = (state == "idle" || state == "sit" || state == "pet" || state == "walk" || state == "lieDown");
                // 手势超时与指针是否还在微动无关。过期的折返不能触发下一次抚摸。
                if (rubWindow > 0.0)
                {
                    rubWindow -= dt;
                    if (rubWindow <= 0.0) ClearRubGesture();
                }
                else if (!inPetZone && (rubDirX != 0 || rubDirY != 0)) ClearRubGesture();
                if (gentleRubMove && canNuzzle)
                {
                    double minStroke = 10.0 * unitPx;
                    if (Math.Abs(mdx) > 0.35)
                    {
                        int dirX = mdx > 0.0 ? 1 : -1;
                        if (rubDirX == 0) { rubDirX = dirX; rubAccumX = Math.Abs(mdx); }
                        else if (dirX == rubDirX) { rubAccumX += Math.Abs(mdx); }
                        else if (rubAccumX >= minStroke)
                        {
                            rubReversals++;
                            rubWindow = 0.85;
                            rubDirX = dirX;
                            rubAccumX = Math.Abs(mdx);
                        }
                        else
                        {
                            rubAccumX = Math.Max(0.0, rubAccumX - Math.Abs(mdx));
                            if (rubAccumX <= 0.01) { rubDirX = dirX; rubAccumX = Math.Abs(mdx); }
                        }
                        if (rubAccumX >= minStroke && rubWindow < 0.85) rubWindow = 0.85;
                    }
                    if (Math.Abs(mdy) > 0.35)
                    {
                        int dirY = mdy > 0.0 ? 1 : -1;
                        if (rubDirY == 0) { rubDirY = dirY; rubAccumY = Math.Abs(mdy); }
                        else if (dirY == rubDirY) { rubAccumY += Math.Abs(mdy); }
                        else if (rubAccumY >= minStroke)
                        {
                            rubReversals++;
                            rubWindow = 0.85;
                            rubDirY = dirY;
                            rubAccumY = Math.Abs(mdy);
                        }
                        else
                        {
                            rubAccumY = Math.Max(0.0, rubAccumY - Math.Abs(mdy));
                            if (rubAccumY <= 0.01) { rubDirY = dirY; rubAccumY = Math.Abs(mdy); }
                        }
                        if (rubAccumY >= minStroke && rubWindow < 0.85) rubWindow = 0.85;
                    }

                    petLean = MathUtil.Lerp(petLean, MathUtil.Clamp(toX / (38.0 * unitPx), -1.0, 1.0), MathUtil.DampFactor(12.0, dt));
                    petLeanY = MathUtil.Lerp(petLeanY, MathUtil.Clamp((posY - 26.0 * unitPx - input.MouseY) / (38.0 * unitPx), -1.0, 1.0), MathUtil.DampFactor(12.0, dt));

                    if (state == "pet")
                    {
                        petCharge = Math.Min(1.25, petCharge + dt * 3.8);
                        if (rubWindow < 0.55) rubWindow = 0.55;
                        nuzzleStyleTimer += dt;
                        if (nuzzleStyleTimer >= 2.4)
                        {
                            nuzzleStyleTimer = 0.0;
                            nuzzleStyle = (nuzzleStyle + 1) % 4;
                        }
                    }
                    else if (rubReversals >= 2)
                    {
                        petCharge = Math.Min(1.25, petCharge + dt * 4.5 + 0.22);
                        if (petCharge >= 0.16)
                        {
                            nuzzleStyle = (nuzzleStyle + 1) % 4;
                            nuzzleStyleTimer = 0.0;
                            velX = 0.0; velY = 0.0; gaitMix = 0.0;
                            SwitchState("pet", 0.16, 0);
                            soundCue = "purr";
                            lastPurrCue = input.Time;
                        }
                    }
                }
                else
                {
                    petCharge = Math.Max(0.0, petCharge - dt * 2.2);
                    if (state == "pet" && stateDuration <= 0.0 && petCharge <= 0.05)
                    {
                        SwitchState("sit", 0.24, 0);
                        ClearRubGesture();
                    }
                }
            }

            // Wake up cleanly when an active work state begins so pet doesn't sleep through a job
            if (!scurryActive && input.WorkState != PetWorkState.None)
            {
                stillSeconds = 0.0;
                if (state == "sleep" || state == "lieDown")
                    SwitchState("sit", 0.22, 0);
            }

            // 6. State update & locomotion
            stateAge += dt;
            blendAge += dt;
            // 指定时长的散步预览原地迈步，不能在同一帧被静止鼠标切回待机。
            bool demoWalk = state == "walk" && stateDuration > 0;
            // 只有自己发起的小动作可以让位给跟随，手动预览、互动仍播完。沿用走路的姿势过渡。
            bool resumeFollow = spontaneousAction && input.FollowMode == PetFollowMode.FollowMouse &&
                                mDist > 0.0 && distToMouse > wakeRadius;
            bool lockMotion = !scurryActive && !resumeFollow && (watching || state == "eager" || demoWalk || state == "roll" || state == "dizzy" || state == "startle" ||
                               state == "juggle" || state == "cheekRub" || state == "pet" ||
                               state == "melon" || state == "wake" || state == "spin" ||
                               state == "stretch" || state == "dance" || state == "headTilt" ||
                               state == "bellyRoll" || state == "snack" || state == "waveHello" ||
                               state == "nodOff" || state == "peerPing" || state == "peerSend");

            if (!scurryActive && stateDuration > 0.0 && stateAge >= stateDuration)
            {
                string finished = state;
                if (finished == "pounce")
                {
                    posX = hopEndX;
                    posY = hopEndY;
                    velX = 0.0;
                    velY = 0.0;
                    gaitMix = 0.0;
                    topBounceVel += 12.0;
                }
                else if (finished == "sleep")
                {
                    // Demo sleep transitions smoothly into wake stretch!
                    SwitchState("wake", 0.25, 1.45);
                    soundCue = "wake";
                    finished = "";
                }
                if (finished == "juggle" || finished == "cheekRub" || finished == "headTilt" ||
                    finished == "snack" || finished == "waveHello" || finished == "nodOff" ||
                    finished == "dance" || finished == "peerPing" || finished == "peerSend")
                {
                    SwitchState("sit", 0.24, 0);
                }
                else if (finished != "")
                {
                    SwitchState("idle", 0.22, 0);
                }
            }

            // Autonomous movement & rest transitions
            if (input.ScurryToEdge)
            {
                // 起步、匀速段与刹车按本次路程分配。长帧只补一小段，避免切页后跳到终点。
                stillSeconds = petCharge = 0.0;
                if (!runningToDock || runToX != input.EdgeTargetX || runToY != input.EdgeTargetY)
                {
                    runningToDock = true;
                    runFromX = posX; runFromY = posY;
                    runToX = input.EdgeTargetX; runToY = input.EdgeTargetY;
                    double dx = runToX - runFromX, dy = runToY - runFromY;
                    double distance = Math.Sqrt(dx * dx + dy * dy) / MathUtil.Clamp(input.ScreenScale, 1.0, 4.0);
                    double takeoff = 0.40 + 0.36 * MathUtil.SmoothStep(0.0, 110.0, distance);
                    runLength = Math.Min(4.8, takeoff + distance / 900.0);
                    runTime = 0.0;
                }
                double step = Math.Min(dt, 1.0 / 30.0);
                runTime += step;
                runProgress = Math.Min(1.0, runTime / runLength);
                double pace;
                double t = DockTravel(runProgress, out pace);
                double nextX = MathUtil.Lerp(runFromX, runToX, t);
                double nextY = MathUtil.Lerp(runFromY, runToY, t);
                velX = (nextX - posX) / dt;
                velY = (nextY - posY) / dt;
                posX = nextX; posY = nextY;
                double heading = Math.Atan2(runToX - runFromX, runToY - runFromY);
                double turn = MathUtil.WrapAngle(heading - yaw);
                turnLeadYaw = MathUtil.Lerp(turnLeadYaw, MathUtil.Clamp(turn * 0.48, -0.45, 0.45), MathUtil.DampFactor(14.0, step));
                yaw = MathUtil.LerpAngle(yaw, heading, MathUtil.DampFactor(15.0, step));
                // 近处用小碎步，远处跑开后再放慢，脚步和身体移动共用同一速度曲线。
                double effort = Math.Min(1.0, runLength / 1.7);
                gaitMix = MathUtil.Lerp(gaitMix, 0.16 + (0.44 + 0.34 * effort) * pace, MathUtil.DampFactor(14.0, step));
                stridePhase = MathUtil.Frac(stridePhase + step * (1.25 + (0.8 + 1.55 * effort) * pace));
                if (state != "charge") SwitchState("charge", 0.10, 0);
                arrivedAtEdge = runProgress >= 1.0;
            }
            else if (!lockMotion)
            {
                if (state == "pounce")
                {
                    double u = MathUtil.Clamp01(stateAge / Math.Max(0.2, stateDuration));
                    double travelT = MathUtil.SmoothStep(0.24, 0.82, u);
                    posX = MathUtil.Lerp(hopStartX, hopEndX, travelT);
                    posY = MathUtil.Lerp(hopStartY, hopEndY, travelT);
                    velX = velY = 0.0;
                }
                else if (state == "sleep")
                {
                    bool allowChaseWake = (input.FollowMode == PetFollowMode.FollowMouse);
                    // Light nudge = peek one eye open; big move = stretch & wake up!
                    if (mDist > 2.5 && mDist < 22.0 && distToMouse < 180.0 * unitPx)
                    {
                        sleepPeek = Math.Min(1.0, sleepPeek + 0.55);
                    }
                    else if ((allowChaseWake && (distToMouse > wakeRadius * 1.45 || mSpeed > 280.0)) ||
                             (!allowChaseWake && distToMouse < 120.0 * unitPx && mSpeed > 280.0))
                    {
                        SwitchState("wake", 0.25, 1.35);
                        soundCue = "wake";
                    }
                    else if (input.Time - lastSleepCue > 4.2)
                    {
                        lastSleepCue = input.Time;
                        soundCue = "sleep";
                    }
                }
                else
                {
                    // Should we chase the mouse? (Disabled in StayPut / EdgeOnly so pet stays calmly at its spot!)
                    if (Recalling) AimFromEdge(input, unitPx, ref toX, ref toY, ref distToMouse);
                    bool allowChase = (input.FollowMode == PetFollowMode.FollowMouse);
                    bool wantChase = allowChase && distToMouse > (state == "walk" || state == "charge" ? stopRadius : wakeRadius);
                    if (wantChase)
                    {
                        // 屏幕角落的两侧留白叠加后会超过停止半径。到达最近可停位置就刹车。
                        double nearestX = input.MouseX, nearestY = input.MouseY;
                        ClampToWorkspace(input, unitPx, ref nearestX, ref nearestY);
                        double dx = nearestX - input.MouseX, dy = nearestY - input.MouseY;
                        if (dx != 0 || dy != 0) wantChase = distToMouse > Math.Sqrt(dx * dx + dy * dy) + 0.5;
                    }
                    if (wantChase)
                    {
                        stillSeconds = 0.0;
                        if (mDist > 0 || (state != "walk" && state != "charge")) arrivalLead = 0.0;
                        double desiredYaw = Math.Atan2(toX, toY);
                        double yawDiff = MathUtil.WrapAngle(desiredYaw - yaw);
                        turnLeadYaw = MathUtil.Lerp(turnLeadYaw, MathUtil.Clamp(yawDiff * 0.48, -0.45, 0.45), MathUtil.DampFactor(12.0, dt));
                        yaw = MathUtil.LerpAngle(yaw, desiredYaw, MathUtil.DampFactor(7.5, dt));

                        // Smooth arrival deceleration ramp: turbo boosts far catch-up and brakes cleanly near cursor!
                        bool eagerToy = input.ToyReaction && input.ActiveToy > 0;
                        double arrivalEase = MathUtil.SmoothStep(stopRadius * 0.85, slowRadius, distToMouse);
                        double farMix = MathUtil.SmoothStep(110.0 * unitPx, 260.0 * unitPx, distToMouse);
                        double baseSpd = MathUtil.Lerp(WalkSpeed, 250.0, farMix);
                        double effectiveTurbo = turboCharge * MathUtil.SmoothStep(stopRadius * 1.05, slowRadius, distToMouse);
                        double maxSpeed = baseSpd * (eagerToy ? 1.10 : 1.0) * (1.0 + effectiveTurbo * 1.45) * Math.Max(ApproachFloor, arrivalEase);
                        // 鼠标停住后，用剩余距离决定收步速度。短暂停顿不触发，靠近时仍减速到原来的落脚速度。
                        // 避免大尺寸宠物在放大的减速区内以固定小步挪动数秒。
                        if (pointerRest > 0.045 && maxSpeed < WalkSpeed)
                        {
                            double closingSpeed = Math.Min(WalkSpeed, WalkSpeed * ApproachFloor + (distToMouse - stopRadius) * 4.0);
                            if (closingSpeed > maxSpeed)
                            {
                                double gain = (closingSpeed - maxSpeed) * MathUtil.SmoothStep(0.045, 0.16, pointerRest);
                                // 按目标速度估算提前量。给随机小动作留出原来的等待时间，最多补回三秒。
                                arrivalLead = Math.Min(3.0, arrivalLead + gain * dt / maxSpeed);
                                maxSpeed += gain;
                            }
                        }

                        double invDist = 1.0 / Math.Max(1.0, distToMouse);
                        double dirX = toX * invDist;
                        double dirY = toY * invDist;
                        double targetVx = dirX * maxSpeed;
                        double targetVy = dirY * maxSpeed;

                        double curVelMag = Math.Sqrt(velX * velX + velY * velY);
                        double velTrackRate = (curVelMag > maxSpeed)
                            ? MathUtil.Lerp(17.0, 10.5, arrivalEase)
                            : (6.5 + effectiveTurbo * 7.0);
                        velX = MathUtil.Lerp(velX, targetVx, MathUtil.DampFactor(velTrackRate, dt));
                        velY = MathUtil.Lerp(velY, targetVy, MathUtil.DampFactor(velTrackRate, dt));

                        // Anti-overshoot clamp: never step past stopRadius * 0.80 toward the cursor!
                        double stepX = velX * dt;
                        double stepY = velY * dt;
                        double maxToward = Math.Max(0.0, distToMouse - stopRadius * 0.80);
                        double stepToward = stepX * dirX + stepY * dirY;
                        if (stepToward > maxToward)
                        {
                            double excess = stepToward - maxToward;
                            stepX -= dirX * excess;
                            stepY -= dirY * excess;
                            double velToward = velX * dirX + velY * dirY;
                            if (velToward > maxSpeed)
                            {
                                double vExcess = velToward - maxSpeed;
                                velX -= dirX * vExcess;
                                velY -= dirY * vExcess;
                            }
                        }
                        posX += stepX;
                        posY += stepY;

                        double speed = Math.Sqrt(velX * velX + velY * velY);
                        double targetGait = MathUtil.SmoothStep(105.0, 200.0, speed);
                        gaitMix = MathUtil.Lerp(gaitMix, targetGait, MathUtil.DampFactor(8.0, dt));
                        double cadenceMul = 1.0 + effectiveTurbo * 1.45;
                        stridePhase = MathUtil.Frac(stridePhase + dt * MathUtil.Lerp(1.65, 3.1, gaitMix) * cadenceMul);

                        string moveState = (gaitMix > 0.45 || effectiveTurbo > 0.40) ? "charge" : "walk";
                        if (state != moveState) SwitchState(moveState, 0.14, 0);

                        // Occasional cute hop-pounce when closing in from afar (never right on top of cursor)
                        if (!Recalling && hopCooldown <= 0 && distToMouse > stopRadius + 85.0 * unitPx && distToMouse < 250.0 * unitPx &&
                            speed > 175.0 && rng.NextDouble() < dt * 0.9)
                        {
                            StartPounce(input.MouseX, input.MouseY, unitPx);
                            soundCue = "pop";
                        }
                    }
                    else
                    {
                        // Crisp post-arrival braking with zero drift past cursor
                        const double brakeRate = 20.0;
                        velX = MathUtil.Lerp(velX, 0.0, MathUtil.DampFactor(brakeRate, dt));
                        velY = MathUtil.Lerp(velY, 0.0, MathUtil.DampFactor(brakeRate, dt));
                        gaitMix = MathUtil.Lerp(gaitMix, 0.0, MathUtil.DampFactor(16.0, dt));

                        double stepX = velX * dt;
                        double stepY = velY * dt;
                        if (allowChase && distToMouse > 1.0)
                        {
                            double invDist = 1.0 / distToMouse;
                            double dirX = toX * invDist;
                            double dirY = toY * invDist;
                            double maxToward = Math.Max(0.0, distToMouse - stopRadius * 0.80);
                            double stepToward = stepX * dirX + stepY * dirY;
                            if (stepToward > maxToward)
                            {
                                double excess = stepToward - maxToward;
                                stepX -= dirX * excess;
                                stepY -= dirY * excess;
                                velX *= 0.25;
                                velY *= 0.25;
                            }
                        }
                        posX += stepX;
                        posY += stepY;
                        double speed = Math.Sqrt(velX * velX + velY * velY);

                        if (speed < 24.0)
                        {
                            Recalling = false;
                            velX = 0.0;
                            velY = 0.0;
                            gaitMix = 0.0;
                            turnLeadYaw = MathUtil.Lerp(turnLeadYaw, 0.0, MathUtil.DampFactor(8.0, dt));
                            // Gently turn toward an adorable 3/4 front-facing view looking at the mouse
                            // so the capybara never sits showing only its back!
                            double cuteYaw = Math.Atan2(toX, Math.Max(65.0 * unitPx, toY + 145.0 * unitPx));
                            cuteYaw = MathUtil.Clamp(cuteYaw, -0.95, 0.95);
                            yaw = MathUtil.LerpAngle(yaw, cuteYaw, MathUtil.DampFactor(3.4, dt));

                            if (state == "walk" || state == "charge")
                            {
                                if (arrivalLead > 0.0) quirkCooldown = Math.Max(quirkCooldown, FirstQuirkDelay + arrivalLead);
                                SwitchState("idle", 0.20, 0);
                            }

                            if (input.WorkState == PetWorkState.None)
                            {
                                // 运动步长限制在 80 毫秒，正常慢帧的等待时间应完整累计。
                                // 超过四分之一秒的中断不跨过多个状态。
                                stillSeconds += MathUtil.Clamp(input.Dt, 0.001, 0.25) * (input.FastIdle ? 4.5 : 1.0);

                                // Idle -> Sit -> Rich spontaneous idle quirks -> LieDown -> Sleep
                                if (state == "idle" && stillSeconds > 3.2)
                                {
                                    SwitchState("sit", 0.35, 0);
                                }
                                else if (state == "sit")
                                {
                                    if (quirkCooldown <= 0 && stillSeconds > FirstQuirkDelay && stillSeconds < 14.0)
                                    {
                                        quirkCooldown = 7.0 + rng.NextDouble() * 4.5;
                                        TriggerRandomIdleQuirk(input.Time, ref soundCue);
                                        spontaneousAction = true;
                                    }
                                    else if (stillSeconds > 15.0)
                                    {
                                        SwitchState("lieDown", 0.45, 0);
                                    }
                                }
                                else if (state == "lieDown" && stillSeconds > 21.0)
                                {
                                    SwitchState("sleep", 0.55, 0);
                                    lastSleepCue = input.Time - 3.0;
                                }
                            }
                        }
                        else
                        {
                            stridePhase = MathUtil.Frac(stridePhase + dt * (speed / 78.0));
                        }
                    }
                }
            }
            else if (state == "spin")
            {
                // Happy 360 waddle spin!
                yaw = MathUtil.WrapAngle(yaw + dt * MathUtil.TwoPi * 1.15);
                stridePhase = MathUtil.Frac(stridePhase + dt * 2.4);
            }
            else if (state == "pet")
            {
                if (input.Time - lastPurrCue > 1.85)
                {
                    lastPurrCue = input.Time;
                    soundCue = "purr";
                }
            }
            else if (state == "melon" || state == "snack")
            {
                if (input.Time - lastMunchCue > 0.58)
                {
                    lastMunchCue = input.Time;
                    soundCue = "munch";
                }
            }
            else if (state == "nodOff")
            {
                double nodU = stateAge / Math.Max(0.3, stateDuration);
                if (!nodJoltFired && nodU >= 0.67)
                {
                    nodJoltFired = true;
                    topBounceVel += 14.0;
                    soundCue = "pop";
                }
            }

            // Clamp softly inside workspace/desktop bounds (skip inner padding while scurrying into screen edge!)
            if (!scurryActive) ClampToWorkspace(input, unitPx, ref posX, ref posY);

            // 7. Update head-topper 2D spring-damper physics!
            double curSpeedSq = velX * velX + velY * velY;
            double curSpeed = curSpeedSq > 1e-8 ? Math.Sqrt(curSpeedSq) : 0.0;
            UpdateTopperSpring(dt, curSpeed);

            // 8. Build target pose for active state
            CapyPose targetPose;
            if (watching)
            {
                double melon = UpdateMelonDwell(toX, toY, unitPx, dt, input.AllowMelon && input.FeedLevel <= .005);
                targetPose = WatchPointer(toX, toY, unitPx, dt, melon * (1 - MathUtil.Clamp01(input.FeedLevel)));
            }
            else if (state == "eager")
            {
                // 点击预览时演示一次左右折返，实际拖动仍以真实指针为准。
                double wave = (stateAge - .38) * 2.9;
                targetPose = WatchPointer(134 * Math.Cos(wave), -112 - 44 * Math.Sin(wave), 1, dt, 0);
            }
            else targetPose = EvaluateStatePose(input.Time, input.ActiveToy, input.ToyReaction);
            targetPose.Yaw = yaw;

            // Smooth crossfade from previous pose
            double bt = MathUtil.SmoothStep(0.0, blendDur, blendAge);
            curPose = bt >= 1.0 ? targetPose : CapyPose.Lerp(prevPose, targetPose, bt);
            curPose.Yaw = yaw;
            if (Recalling && prevPose.EdgePeekMode && bt < 1.0)
            {
                // 保留侧身的旋转方向，避免贴图和头饰在转到一半时突然翻面。
                curPose.EdgePeekMode = true;
                curPose.EdgeDockOnLeft = prevPose.EdgeDockOnLeft;
            }

            // 9. Apply micro-expressions: natural eye blinking, ear twitch, live mouse gaze, topper spring!
            ApplyMicroExpressions(ref curPose, dt, toX, toY, unitPx);

            // 10. Apply active paw-slap & squeak overlays
            if (slapTimer >= 0.0)
            {
                slapTimer += dt;
                double dur = 0.36;
                double prog = slapTimer / dur;
                if (!slapHitFired && prog >= 0.52)
                {
                    slapHitFired = true;
                    topBounceVel += (slapMask == 3 ? 20.0 : 11.0);
                    soundCue = slapMask == 3 ? "both" : (slapMask == 2 ? "tap" : "pat");
                }
                if (prog >= 1.0)
                {
                    slapTimer = -1.0;
                    slapMask = 0;
                }
                else
                {
                    CapyMoves.ApplyPawSlap(ref curPose, slapMask, prog);
                }
            }

            if (squeakTimer >= 0.0)
            {
                squeakTimer += dt;
                double prog = squeakTimer / 0.85;
                if (prog >= 1.0) squeakTimer = -1.0;
                else CapyMoves.ApplySqueak(ref curPose, prog);
            }

            // Apply Rapid-Click Turbo Zoomies visuals ONLY while genuinely moving fast (never while stopped!)
            double visualTurbo = turboCharge * MathUtil.SmoothStep(90.0, 240.0, curSpeed);
            if (visualTurbo > 0.12)
            {
                curPose.TurboLevel = visualTurbo;
                curPose.Blush = Math.Min(1.0, curPose.Blush + visualTurbo * 0.25);
                curPose.EyeOpen = Math.Min(1.0, curPose.EyeOpen + visualTurbo * 0.20);
                // Wind pushes tangerine/topper back excitedly during high-speed turbo!
                curPose.TopperTiltX -= visualTurbo * 0.28;
            }
            else
            {
                curPose.TurboLevel = 0.0;
            }

            // Apply Scurry-to-Edge energetic speed lines & tilt!
            if (input.ScurryToEdge)
            {
                double scurryTurbo = 0.34 * Math.Sin(runProgress * Math.PI);
                curPose.TurboLevel = Math.Max(curPose.TurboLevel, scurryTurbo);
                curPose.Blush = Math.Min(1.0, curPose.Blush + 0.16);
                curPose.EyeOpen = Math.Min(1.0, curPose.EyeOpen + 0.15);
                curPose.TopperTiltX -= 0.24 * scurryTurbo;
            }

            // Apply live AI Assistant WorkState body/paw/head animations!
            bool lockedForWork = scurryActive || state == "roll" || state == "dizzy" ||
                                 state == "melon" || state == "startle" || state == "pounce" || state == "wake" ||
                                 state == "peerPing" || state == "peerSend";
            bool movingBody = (state == "walk" || state == "charge" || state == "spin");
            if (input.WorkState != PetWorkState.None && !lockedForWork && !watching)
            {
                double wt = input.Time;
                switch (input.WorkState)
                {
                    case PetWorkState.Typing:
                    {
                        double tap = Math.Sin(wt * 17.0);
                        double liftL = Math.Max(0.0, tap);
                        double liftR = Math.Max(0.0, -tap);
                        curPose.PawLiftL = Math.Max(curPose.PawLiftL, 0.26 + liftL * 0.70);
                        curPose.PawLiftR = Math.Max(curPose.PawLiftR, 0.26 + liftR * 0.70);
                        if (!movingBody && slapTimer < 0.0)
                        {
                            curPose.FootFL = new Vec3(9.6, 8.2 + liftL * 6.8, 15.6 + liftL * 1.8);
                            curPose.FootFR = new Vec3(-9.6, 8.2 + liftR * 6.8, 15.6 + liftR * 1.8);
                        }
                        curPose.LookPitch = -0.14 + Math.Sin(wt * 8.5) * 0.08;
                        curPose.LookYaw += Math.Sin(wt * 4.8) * 0.08;
                        curPose.GazeY = -0.35;
                        curPose.EyeOpen = Math.Max(curPose.EyeOpen, 0.94);
                        curPose.EarPerk = Math.Max(curPose.EarPerk, 0.40);
                        curPose.Squash *= (0.985 + Math.Abs(tap) * 0.03);
                        break;
                    }
                    case PetWorkState.Searching:
                    {
                        double scan = Math.Sin(wt * 2.8);
                        curPose.LookYaw = MathUtil.Clamp(scan * 0.42, -0.52, 0.52);
                        curPose.LookPitch = 0.05 + Math.Cos(wt * 2.2) * 0.09;
                        curPose.LookRoll += scan * 0.12;
                        curPose.GazeX = MathUtil.Clamp(scan * 0.95, -1.0, 1.0);
                        curPose.GazeY = Math.Sin(wt * 1.9) * 0.30;
                        curPose.EarPerk = Math.Max(curPose.EarPerk, 0.74 + Math.Sin(wt * 6.0) * 0.14);
                        curPose.EarWiggleL += Math.Sin(wt * 7.0) * 0.42;
                        curPose.EarWiggleR -= Math.Sin(wt * 7.0) * 0.42;
                        curPose.EyeOpen = 1.0;
                        if (!movingBody && slapTimer < 0.0)
                        {
                            curPose.PawLiftL = Math.Max(curPose.PawLiftL, 0.20 + Math.Max(0.0, scan) * 0.35);
                            curPose.FootFL = Vec3.Lerp(curPose.FootFL, new Vec3(10.8, 8.0 + Math.Max(0.0, scan) * 5.0, 14.2), 0.75);
                        }
                        break;
                    }
                    case PetWorkState.Waiting:
                    {
                        double wave = Math.Sin(wt * 9.5);
                        double bounce = Math.Abs(Math.Sin(wt * 4.75));
                        curPose.PawLiftL = Math.Max(curPose.PawLiftL, 0.70 + wave * 0.26);
                        if (!movingBody && slapTimer < 0.0)
                        {
                            curPose.FootFL = new Vec3(13.2 + wave * 3.2, 18.2 + wave * 3.2, 13.8);
                        }
                        curPose.EarWiggleL += Math.Sin(wt * 11.0) * 0.85;
                        curPose.EarWiggleR += Math.Cos(wt * 11.0) * 0.85;
                        curPose.EarPerk = Math.Max(curPose.EarPerk, 0.82);
                        curPose.LookRoll += 0.14 + wave * 0.08;
                        curPose.LookPitch = Math.Max(curPose.LookPitch, 0.10);
                        curPose.Offset.Y += bounce * 2.6;
                        curPose.EyeOpen = 1.0;
                        curPose.MouthOpen = Math.Max(curPose.MouthOpen, 0.26 + bounce * 0.22);
                        curPose.Blush = Math.Max(curPose.Blush, 0.94);
                        break;
                    }
                    case PetWorkState.Done:
                    {
                        double hop = Math.Abs(Math.Sin(wt * 6.4));
                        curPose.Offset.Y += hop * 6.2;
                        curPose.Squash *= (0.95 + hop * 0.10);
                        if (!movingBody && slapTimer < 0.0)
                        {
                            curPose.PawLiftL = Math.Max(curPose.PawLiftL, 0.52 + hop * 0.42);
                            curPose.PawLiftR = Math.Max(curPose.PawLiftR, 0.52 + hop * 0.42);
                            curPose.FootFL = new Vec3(12.4, 14.0 + hop * 5.5, 14.0);
                            curPose.FootFR = new Vec3(-12.4, 14.0 + hop * 5.5, 14.0);
                        }
                        curPose.Happy = Math.Max(curPose.Happy, 0.92);
                        curPose.MouthOpen = Math.Max(curPose.MouthOpen, 0.42 + hop * 0.25);
                        curPose.Blush = Math.Max(curPose.Blush, 0.96);
                        curPose.HeartLevel = Math.Max(curPose.HeartLevel, 0.88);
                        curPose.TopperOffset = new Vec3(curPose.TopperOffset.X, curPose.TopperOffset.Y + hop * 4.0, curPose.TopperOffset.Z);
                        break;
                    }
                    case PetWorkState.PeerPing:
                    {
                        CapyMoves.ApplyPeerPingOverlay(ref curPose, wt, 1.0, !movingBody && slapTimer < 0.0);
                        break;
                    }
                    case PetWorkState.PeerSend:
                    {
                        CapyMoves.ApplyPeerSendOverlay(ref curPose, wt, 1.0, !movingBody && slapTimer < 0.0);
                        break;
                    }
                }
            }

            // Propagate work status (preserving peerPing/peerSend demos), swarm helpers & file-drop feed state onto pose
            PetWorkState effectiveWorkState = input.WorkState != PetWorkState.None
                ? input.WorkState
                : (state == "peerPing" ? PetWorkState.PeerPing
                   : (state == "peerSend" ? PetWorkState.PeerSend : PetWorkState.None));
            curPose.WorkState = effectiveWorkState;
            curPose.SwarmHelperCount = input.SwarmHelperCount > 0 ? input.SwarmHelperCount : 0;
            curPose.FeedLevel = MathUtil.Clamp01(input.FeedLevel);
            if (curPose.FeedLevel > 0.2 && !lockedForWork)
            {
                double fMix = MathUtil.SmoothStep(0.2, 1.0, curPose.FeedLevel);
                double nomBob = Math.Sin(input.Time * 9.0) * 0.5 + 0.5;
                curPose.MouthOpen = Math.Max(curPose.MouthOpen, (0.76 + 0.24 * nomBob) * fMix);
                curPose.EyeOpen = 1.0;
                curPose.Happy = Math.Min(curPose.Happy, 0.35 * (1.0 - fMix));
                curPose.EarPerk = Math.Max(curPose.EarPerk, 0.85 * fMix);
                curPose.Blush = Math.Max(curPose.Blush, 0.95);
            }

            // Apply AI Thinking tilt + custom reminder / thinking bubble!
            if (input.AiThinking)
            {
                curPose.ThinkLevel = 1.0;
                if (!watching) curPose.LookRoll += 0.18 + Math.Sin(input.Time * 3.2) * 0.06;
                curPose.BubbleText = I18n.T("思考中…", "Thinking…");
            }
            else if (!string.IsNullOrEmpty(activeReminderText))
            {
                curPose.BubbleText = activeReminderText;
            }

            curPose.FxTime = input.Time;

            // 11. Compute adaptive FPS to keep CPU & battery usage near-zero when resting!
            int recFps = 60;
            bool workOrScurryActive = effectiveWorkState != PetWorkState.None || scurryActive ||
                                      input.SwarmHelperCount > 0 || input.FeedLevel > 0.08;
            // 尚未触发的抚摸只记手势，真正的互动和可见特效才需要持续刷新。
            bool overlaysActive = workOrScurryActive || slapTimer >= 0 || squeakTimer >= 0 || turboCharge > 0.10 ||
                                  state == "pet" || petCharge > 0.02 ||
                                  input.AiThinking ||
                                  Math.Abs(topBounceY) > 0.3 || Math.Abs(topBounceVel) > 0.6;
            if (!overlaysActive && bt >= 0.99 && curSpeedSq < 4.0)
            {
                bool nonFollow = input.FollowMode != PetFollowMode.FollowMouse;
                if (state == "sleep" && sleepPeek < 0.05 &&
                    ((mSpeed < 10.0 && mouseSpeedSmooth < 16.0) || (nonFollow && distToMouse > 140.0 * unitPx)))
                {
                    recFps = 6;
                }
                else if (state == "lieDown" &&
                    ((mSpeed < 12.0 && mouseSpeedSmooth < 18.0) || (nonFollow && distToMouse > 160.0 * unitPx)))
                {
                    recFps = 10;
                }
                else if (watching && stateAge > 0.65 && pointerRest > 0.22 && blinkTimer < nextBlink &&
                    (melonProgress == 0 || melonProgress == 1)) recFps = 16;
                else if (state == "idle" || state == "sit")
                {
                    bool microQuiet = blinkTimer < nextBlink && earTimer < nextEar;
                    if (state == "sit" && stillSeconds > 6.0 && microQuiet && mSpeed < 6.0 && mouseSpeedSmooth < 10.0)
                        recFps = 10;
                    else if ((mSpeed < 18.0 && mouseSpeedSmooth < 25.0) || (nonFollow && distToMouse > 180.0 * unitPx))
                        recFps = 16;
                }
            }

            BrainOutput outp = new BrainOutput();
            outp.PosX = posX;
            outp.PosY = posY;
            outp.Pose = curPose;
            outp.StateName = state;
            outp.SoundCue = soundCue;
            outp.RecommendedFps = recFps;
            outp.ArrivedAtEdge = arrivedAtEdge;
            outp.RunProgress = runProgress;
            return outp;
        }

        void TriggerDemo(string demo, double now, ref string soundCue)
        {
            triplePawStep = 0; velX = velY = 0; stillSeconds = 0;
            switch (demo)
            {
                case "eager": StartWatching(true); break;
                case "walk": SwitchState("walk", 0.16, 2.2); gaitMix = 0.15; break;
                case "pounce": hopStartX = hopEndX = posX; hopStartY = hopEndY = posY; SwitchState("pounce", 0.12, 0.85); soundCue = "pop"; break;
                case "swats3":
                    if (state == "sleep" || state == "lieDown") SwitchState("idle", 0.14, 0);
                    triplePawStep = 1; triplePawNextAt = now;
                    break;
                case "melon": SwitchState("melon", 0.18, 2.8); soundCue = "munch"; lastMunchCue = now; break;
                case "roll": SwitchState("roll", 0.14, 1.05); soundCue = "roll"; break;
                case "pet":
                    nuzzleStyle = (nuzzleStyle + 1) % 4;
                    nuzzleStyleTimer = 0.0;
                    SwitchState("pet", 0.18, 2.8);
                    petLean = 0.35; petLeanY = 0.14;
                    soundCue = "purr"; lastPurrCue = now;
                    break;
                case "juggle": SwitchState("juggle", 0.20, 1.65); soundCue = "pop"; break;
                case "startle": SwitchState("startle", 0.08, 1.0); soundCue = "pop"; break;
                case "spin": SwitchState("spin", 0.16, 1.85); soundCue = "purr"; break;
                case "dizzy": SwitchState("dizzy", 0.18, 2.5); soundCue = "dizzy"; break;
                case "squeak":
                    if (state == "sleep" || state == "lieDown") SwitchState("idle", 0.15, 0);
                    squeakTimer = 0.0; topBounceVel += 18.0; soundCue = "squeak";
                    break;
                case "sleep": SwitchState("sleep", 0.35, 2.2); soundCue = "sleep"; lastSleepCue = now; break;
                case "stretch": SwitchState("stretch", 0.18, 2.2); soundCue = "wake"; break;
                case "dance": SwitchState("dance", 0.16, 2.8); soundCue = "purr"; break;
                case "headTilt": SwitchState("headTilt", 0.16, 2.1); soundCue = "squeak"; break;
                case "bellyRoll": SwitchState("bellyRoll", 0.18, 2.5); soundCue = "purr"; break;
                case "snack": SwitchState("snack", 0.18, 2.6); soundCue = "munch"; lastMunchCue = now; break;
                case "waveHello": SwitchState("waveHello", 0.16, 2.0); soundCue = "squeak"; break;
                case "nodOff": SwitchState("nodOff", 0.22, 2.7); nodJoltFired = false; soundCue = "sleep"; break;
                case "peerPing": SwitchState("peerPing", 0.16, 2.8); soundCue = "squeak"; break;
                case "peerSend": SwitchState("peerSend", 0.16, 2.4); soundCue = "pop"; break;
            }
        }

        void TriggerRandomIdleQuirk(double now, ref string soundCue)
        {
            int pick = rng.Next(9);
            if (pick == lastQuirkIdx) pick = (pick + 1) % 9;
            lastQuirkIdx = pick;
            switch (pick)
            {
                case 0: SwitchState("juggle", 0.22, 1.55); soundCue = "pop"; break;
                case 1: SwitchState("cheekRub", 0.24, 2.0); break;
                case 2: SwitchState("stretch", 0.20, 2.2); soundCue = "wake"; break;
                case 3: SwitchState("headTilt", 0.18, 2.1); soundCue = "squeak"; break;
                case 4: SwitchState("snack", 0.20, 2.6); soundCue = "munch"; lastMunchCue = now; break;
                case 5: SwitchState("waveHello", 0.18, 2.0); soundCue = "squeak"; break;
                case 6: SwitchState("nodOff", 0.22, 2.7); nodJoltFired = false; soundCue = "sleep"; break;
                case 7: SwitchState("dance", 0.18, 2.8); soundCue = "purr"; break;
                default: SwitchState("bellyRoll", 0.20, 2.5); soundCue = "purr"; break;
            }
        }

        void StartPawSlap(int mask) { slapMask = mask; slapTimer = 0.0; slapHitFired = false; }

        void StartPounce(double targetX, double targetY, double unitPx)
        {
            hopStartX = posX;
            hopStartY = posY;
            double dx = targetX - posX;
            double dy = targetY - posY;
            double d = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            double landMargin = 54.0 * unitPx * 1.05;
            double span = Math.Min(d - landMargin, 165.0 * unitPx);
            if (span < 18.0) span = 18.0;
            hopEndX = posX + (dx / d) * span;
            hopEndY = posY + (dy / d) * span;
            velX = 0.0;
            velY = 0.0;
            yaw = Math.Atan2(dx, dy);
            hopCooldown = 3.2;
            SwitchState("pounce", 0.10, 0.72);
        }

        void UpdateShakeDetector(double mdx, double mSpeed, double dt, ref string soundCue)
        {
            if (Math.Abs(mdx) > 7.0 && mSpeed > 450.0)
            {
                double dir = mdx > 0 ? 1.0 : -1.0;
                if (shakeLastDir != 0 && dir != shakeLastDir)
                {
                    shakeDirChanges += 1.0;
                    shakeScore += Math.Min(2.4, mSpeed / 750.0);
                    shakeWindow = 0.55;
                }
                shakeLastDir = dir;
            }

            if (shakeWindow > 0)
            {
                shakeWindow -= dt;
                if (shakeWindow <= 0)
                {
                    if (shakeDirChanges >= 6 && shakeScore >= 9.5 && state != "dizzy")
                    {
                        SwitchState("dizzy", 0.16, 2.5);
                        soundCue = "dizzy";
                    }
                    else if (shakeDirChanges >= 3 && shakeScore >= 3.0 &&
                             (state == "idle" || state == "sit" || state == "walk"))
                    {
                        SwitchState("spin", 0.16, 1.45);
                        soundCue = "purr";
                    }
                    shakeDirChanges = 0;
                    shakeScore = 0;
                    shakeLastDir = 0;
                }
            }
        }

        void UpdateTopperSpring(double dt, double speed)
        {
            if (speed == 0.0 && prevSpeed == 0.0 && topBounceY == 0.0 && topBounceVel == 0.0 &&
                Math.Abs(topTiltX) < 1e-4 && Math.Abs(topVelX) < 1e-4 &&
                Math.Abs(topTiltZ) < 1e-4 && Math.Abs(topVelZ) < 1e-4)
            {
                topTiltX = topVelX = topTiltZ = topVelZ = 0.0;
                return;
            }

            double accel = (speed - prevSpeed) / dt;
            prevSpeed = speed;

            // Lag behind horizontal acceleration so tangerine wobbles naturally!
            double targetTiltX = MathUtil.Clamp(-accel * 0.00035, -0.35, 0.35);
            double targetTiltZ = MathUtil.Clamp(velX * 0.00075, -0.25, 0.25);

            // Spring-damper integration
            const double k = 95.0;
            const double damp = 9.5;
            topVelX += ((targetTiltX - topTiltX) * k - topVelX * damp) * dt;
            topTiltX = MathUtil.Clamp(topTiltX + topVelX * dt, -0.45, 0.45);

            topVelZ += ((targetTiltZ - topTiltZ) * k - topVelZ * damp) * dt;
            topTiltZ = MathUtil.Clamp(topTiltZ + topVelZ * dt, -0.45, 0.45);

            // Vertical bounce with gravity + soft head catch
            if (topBounceY > 0.0 || topBounceVel > 0.0)
            {
                topBounceVel -= 145.0 * dt;
                topBounceY += topBounceVel * dt;
                if (topBounceY < 0.0)
                {
                    topBounceY = 0.0;
                    topBounceVel = -topBounceVel * 0.22;
                    if (Math.Abs(topBounceVel) < 2.2) topBounceVel = 0.0;
                }
            }
        }

        CapyPose EvaluateStatePose(double now, int toy, bool toyReact)
        {
            CapyPose p;
            double dur = Math.Max(0.3, stateDuration);
            switch (state)
            {
                case "walk":
                case "charge":
                    if (stateDuration > 0.0) stridePhase = MathUtil.Frac(stateAge * 1.65);
                    p = CapyMoves.Locomotion(state == "charge" && !runningToDock ? Math.Max(0.75, gaitMix) : gaitMix, stridePhase, 45.0);
                    break;
                case "pounce": p = CapyMoves.Pounce(stateAge / Math.Max(0.2, stateDuration)); break;
                case "sit": p = CapyMoves.Sit(now, stillSeconds > 8.0); break;
                case "lieDown": p = CapyMoves.LieDown(now); break;
                case "sleep": p = CapyMoves.Sleep(now, sleepPeek); break;
                case "wake": p = CapyMoves.WakeStretch(stateAge / dur); break;
                case "pet": p = CapyMoves.Nuzzle(now, petLean, petLeanY, nuzzleStyle); break;
                case "melon": p = CapyMoves.HugMelon(now); break;
                case "roll": p = CapyMoves.PotatoRoll(stateAge / dur); break;
                case "startle": p = CapyMoves.Startled(stateAge / dur); break;
                case "juggle": p = CapyMoves.TopperJuggle(stateAge / dur); break;
                case "cheekRub": p = CapyMoves.CheekRub(stateAge / dur); break;
                case "dizzy": p = CapyMoves.DizzyTumble(stateAge / dur); break;
                case "stretch": p = CapyMoves.Stretch(stateAge / dur); break;
                case "dance": p = CapyMoves.Dance(stateAge / dur); break;
                case "headTilt": p = CapyMoves.HeadTilt(stateAge / dur); break;
                case "bellyRoll": p = CapyMoves.BellyRoll(stateAge / dur); break;
                case "snack": p = CapyMoves.Snack(stateAge / dur); break;
                case "waveHello": p = CapyMoves.WaveHello(stateAge / dur); break;
                case "nodOff": p = CapyMoves.NodOff(stateAge / dur); break;
                case "peerPing": p = CapyMoves.PeerPing(now, stateAge / dur); break;
                case "peerSend": p = CapyMoves.PeerSend(now, stateAge / dur); break;
                case "spin":
                    p = CapyMoves.Locomotion(0.35, stridePhase, 38.0);
                    p.Happy = 0.85; p.HeartLevel = 1.0; p.Blush = 0.82;
                    break;
                default: p = CapyMoves.Idle(now); break;
            }
            if (toyReact && (toy == 1 || toy == 2 || toy == 4) &&
                (state == "walk" || state == "charge" || state == "sit" || state == "idle"))
            {
                p.EyeOpen = Math.Min(1.0, p.EyeOpen + 0.22);
                p.Blush = Math.Min(1.0, p.Blush + 0.18);
            }
            return p;
        }

        void ApplyMicroExpressions(ref CapyPose p, double dt, double toX, double toY, double unitPx)
        {
            // Natural irregular blinking (when eyes are open)
            blinkTimer += dt;
            if (blinkTimer >= nextBlink)
            {
                double bProgress = (blinkTimer - nextBlink) / blinkDur;
                if (bProgress >= 1.0)
                {
                    blinkTimer = 0.0;
                    nextBlink = 2.4 + rng.NextDouble() * 3.8;
                    blinkDur = 0.13 + rng.NextDouble() * 0.08;
                }
                else if (p.EyeOpen > 0.25 && p.Happy < 0.5)
                {
                    double closeAmt = Math.Sin(bProgress * Math.PI);
                    p.EyeOpen *= (1.0 - closeAmt * 0.92);
                }
            }

            // Occasional tiny cute ear flick
            earTimer += dt;
            if (earTimer >= nextEar)
            {
                double ep = (earTimer - nextEar) / 0.22;
                if (ep >= 1.0)
                {
                    earTimer = 0.0;
                    nextEar = 3.2 + rng.NextDouble() * 5.0;
                    earSide = rng.Next(2) == 0 ? 1 : -1;
                }
                else
                {
                    double flick = Math.Sin(ep * Math.PI * 2.0) * 0.85;
                    if (earSide > 0) p.EarWiggleL += flick;
                    else p.EarWiggleR += flick;
                }
            }

            // Head-first turning lead when running/walking + live gaze when resting!
            if (state == "walk" || state == "charge")
            {
                p.LookYaw += turnLeadYaw;
            }
            else if (state == "idle" || state == "sit" || state == "lieDown")
            {
                double desiredYaw = Math.Atan2(toX, Math.Max(20.0 * unitPx, Math.Abs(toY) + 30.0 * unitPx));
                double relYaw = MathUtil.WrapAngle(desiredYaw - yaw);
                p.LookYaw += MathUtil.Clamp(relYaw, -0.45, 0.45);
                p.LookPitch += MathUtil.Clamp(-toY / (260.0 * unitPx), -0.22, 0.26);
                p.GazeX = MathUtil.Clamp(toX / (160.0 * unitPx), -1.0, 1.0);
                p.GazeY = MathUtil.Clamp(-toY / (160.0 * unitPx), -1.0, 1.0);
            }

            // Add spring-physics wobble & bounce onto head topper!
            p.TopperTiltX += topTiltX;
            p.TopperTiltZ += topTiltZ;
            p.TopperOffset = new Vec3(p.TopperOffset.X, p.TopperOffset.Y + topBounceY, p.TopperOffset.Z);
            if (topBounceY < 0.8 && Math.Abs(topBounceVel) > 1.5)
                p.TopperSquash = Math.Min(p.TopperSquash, 0.86);
        }
    }
}
