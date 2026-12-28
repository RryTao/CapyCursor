using System;

namespace CapyCursor
{
    internal enum PetWorkState
    {
        None = 0,
        Typing = 1,
        Searching = 2,
        Waiting = 3,
        Done = 4,
        PeerPing = 5,
        PeerSend = 6
    }

    internal enum PetFollowMode
    {
        FollowMouse = 0,
        StayPut = 1,
        EdgeOnly = 2
    }

    // Articulated pose of our ultra-chubby, short-legged Japanese kawaii Capybara!
    // Model coordinate frame:
    //   +X = capybara's left side
    //   +Y = up from floor (floor is Y = 0)
    //   +Z = forward toward nose
    internal struct CapyPose
    {
        public Vec3 Offset;          // Global vertical hop / body sway offset
        public double Yaw;           // Horizontal heading (0 = facing viewer/+Z, +PI/2 = right)
        public double Pitch;         // Nose up/down (+Pitch tilts nose UP)
        public double Roll;          // Side tilt / belly-up roll
        public double Squash;        // Vertical stretch (>1 tall, <1 squishy flat)
        public double PivotY;        // Rotation pivot height

        // Compact ultra-chubby body anchors
        public Vec3 Hips;
        public Vec3 Chest;
        public Vec3 HeadOffset;      // Relative to chest (snugly nestled into plump shoulders!)
        public double ChestRoll;
        public double HipRoll;

        // Head & kawaii facial expression
        public double LookYaw;
        public double LookPitch;
        public double LookRoll;
        public double GazeX;
        public double GazeY;
        public double Eager;       // 拖动时湿润、放大的期待眼神
        public double EyeOpen;       // 0 = closed, 0.78 = cute soft chill, 1.0 = big bright kawaii eyes
        public double Happy;         // 0..1 blissful curved crescent eyes (⌒ ⌒)
        public double Blush;         // 0..1 rosy coral cheek blush + cute /// hatch marks
        public double MouthOpen;     // 0..1 happy smiling open mouth
        public double EarPerk;
        public double EarWiggleL;
        public double EarWiggleR;
        public double Breath;

        // Four ULTRA-SHORT stubby tiny bean feet: 0=FL, 1=FR, 2=BL, 3=BR
        public Vec3 FootFL;
        public Vec3 FootFR;
        public Vec3 FootBL;
        public Vec3 FootBR;
        public double PawLiftL;
        public double PawLiftR;
        public double Tuck;

        // Head topper spring motion
        public Vec3 TopperOffset;
        public double TopperTiltX;
        public double TopperTiltZ;
        public double TopperSpin;
        public double TopperSquash;

        // Watermelon & particle effects
        public double MelonHold;
        public double MelonSpin;
        public double SteamLevel;
        public double HeartLevel;
        public double DizzyLevel;
        public double SleepLevel;
        public double SqueakLevel;
        public double TurboLevel;    // 0..1 rapid-click speed boost + anime speed lines!
        public double ThinkLevel;    // 0..1 AI thinking cute tilt & bubble!
        public double MusicLevel;    // 0..1 floating warm musical notes during dance!
        public double SnackLevel;    // 0..1 golden honey-biscuit + crumbs during snack!
        public double NodJoltLevel;  // 0..1 startled '!' wake spark during nodOff!
        public double SparkleLevel;  // 0..1 subtle curious golden sparkle during headTilt!
        public string BubbleText;    // Optional custom bubble ("思考中..." / "⏰ 喝水啦!")
        public int ImpactPaw;
        public double ImpactAlpha;
        public double CarryLevel;
        public int StrideFrame;      // 贴图跟着实际步伐换脚，静止时为 0
        public double FxTime;

        // Assistant work-status, swarm helpers, file-drop feeding & edge-peeking fields
        public PetWorkState WorkState;
        public int SwarmHelperCount;
        public double FeedLevel;
        public bool EdgePeekMode;
        public double EdgePeekTiltRad;
        public double EdgeReach;
        public bool EdgeDockOnLeft;

        public Vec3 GetFoot(int idx)
        {
            switch (idx)
            {
                case 0: return FootFL;
                case 1: return FootFR;
                case 2: return FootBL;
                default: return FootBR;
            }
        }

        public void SetFoot(int idx, Vec3 v)
        {
            switch (idx)
            {
                case 0: FootFL = v; break;
                case 1: FootFR = v; break;
                case 2: FootBL = v; break;
                default: FootBR = v; break;
            }
        }

        public static CapyPose Default()
        {
            CapyPose p = new CapyPose();
            p.Squash = 1.0;
            p.PivotY = 17.0;

            // SUPER CHUBBY, LOW-SLUNG, COMPACT MOCHI-LOAF PROPORTIONS!
            // Belly sits right close to the floor; tiny stubby feet barely peek out!
            p.Hips = new Vec3(0, 16.5, -10.0);
            p.Chest = new Vec3(0, 18.0, 6.8);
            p.HeadOffset = new Vec3(0, 12.2, 6.8); // Big round head nestled warmly onto plump chest!
            p.EyeOpen = 0.92; // Big sweet sparkling kawaii eyes (squints softly into cute dashes when sleepy!)
            p.Blush = 0.84;   // Always rosy & adorable like a Japanese picture-book sticker!
            p.TopperSquash = 1.0;

            // Ultra-short stubby bean paws tucked snugly under the fat round body!
            p.FootFL = new Vec3(10.5, 0, 9.5);
            p.FootFR = new Vec3(-10.5, 0, 9.5);
            p.FootBL = new Vec3(11.8, 0, -9.5);
            p.FootBR = new Vec3(-11.8, 0, -9.5);
            return p;
        }

        public static CapyPose Lerp(CapyPose a, CapyPose b, double t)
        {
            t = MathUtil.Clamp01(t);
            CapyPose r = new CapyPose();
            r.Offset = Vec3.Lerp(a.Offset, b.Offset, t);
            r.Yaw = MathUtil.LerpAngle(a.Yaw, b.Yaw, t);
            r.Pitch = MathUtil.Lerp(a.Pitch, b.Pitch, t);
            r.Roll = MathUtil.Lerp(a.Roll, b.Roll, t);
            r.Squash = MathUtil.Lerp(a.Squash, b.Squash, t);
            r.PivotY = MathUtil.Lerp(a.PivotY, b.PivotY, t);
            r.Hips = Vec3.Lerp(a.Hips, b.Hips, t);
            r.Chest = Vec3.Lerp(a.Chest, b.Chest, t);
            r.HeadOffset = Vec3.Lerp(a.HeadOffset, b.HeadOffset, t);
            r.ChestRoll = MathUtil.Lerp(a.ChestRoll, b.ChestRoll, t);
            r.HipRoll = MathUtil.Lerp(a.HipRoll, b.HipRoll, t);
            r.LookYaw = MathUtil.Lerp(a.LookYaw, b.LookYaw, t);
            r.LookPitch = MathUtil.Lerp(a.LookPitch, b.LookPitch, t);
            r.LookRoll = MathUtil.Lerp(a.LookRoll, b.LookRoll, t);
            r.GazeX = MathUtil.Lerp(a.GazeX, b.GazeX, t);
            r.GazeY = MathUtil.Lerp(a.GazeY, b.GazeY, t);
            r.Eager = MathUtil.Lerp(a.Eager, b.Eager, t);
            r.EyeOpen = MathUtil.Lerp(a.EyeOpen, b.EyeOpen, t);
            r.Happy = MathUtil.Lerp(a.Happy, b.Happy, t);
            r.Blush = MathUtil.Lerp(a.Blush, b.Blush, t);
            r.MouthOpen = MathUtil.Lerp(a.MouthOpen, b.MouthOpen, t);
            r.EarPerk = MathUtil.Lerp(a.EarPerk, b.EarPerk, t);
            r.EarWiggleL = MathUtil.Lerp(a.EarWiggleL, b.EarWiggleL, t);
            r.EarWiggleR = MathUtil.Lerp(a.EarWiggleR, b.EarWiggleR, t);
            r.Breath = MathUtil.Lerp(a.Breath, b.Breath, t);
            r.FootFL = Vec3.Lerp(a.FootFL, b.FootFL, t);
            r.FootFR = Vec3.Lerp(a.FootFR, b.FootFR, t);
            r.FootBL = Vec3.Lerp(a.FootBL, b.FootBL, t);
            r.FootBR = Vec3.Lerp(a.FootBR, b.FootBR, t);
            r.PawLiftL = MathUtil.Lerp(a.PawLiftL, b.PawLiftL, t);
            r.PawLiftR = MathUtil.Lerp(a.PawLiftR, b.PawLiftR, t);
            r.Tuck = MathUtil.Lerp(a.Tuck, b.Tuck, t);
            r.TopperOffset = Vec3.Lerp(a.TopperOffset, b.TopperOffset, t);
            r.TopperTiltX = MathUtil.Lerp(a.TopperTiltX, b.TopperTiltX, t);
            r.TopperTiltZ = MathUtil.Lerp(a.TopperTiltZ, b.TopperTiltZ, t);
            r.TopperSpin = MathUtil.Lerp(a.TopperSpin, b.TopperSpin, t);
            r.TopperSquash = MathUtil.Lerp(a.TopperSquash, b.TopperSquash, t);
            r.MelonHold = MathUtil.Lerp(a.MelonHold, b.MelonHold, t);
            r.MelonSpin = MathUtil.Lerp(a.MelonSpin, b.MelonSpin, t);
            r.SteamLevel = MathUtil.Lerp(a.SteamLevel, b.SteamLevel, t);
            r.HeartLevel = MathUtil.Lerp(a.HeartLevel, b.HeartLevel, t);
            r.DizzyLevel = MathUtil.Lerp(a.DizzyLevel, b.DizzyLevel, t);
            r.SleepLevel = MathUtil.Lerp(a.SleepLevel, b.SleepLevel, t);
            r.SqueakLevel = MathUtil.Lerp(a.SqueakLevel, b.SqueakLevel, t);
            r.TurboLevel = MathUtil.Lerp(a.TurboLevel, b.TurboLevel, t);
            r.ThinkLevel = MathUtil.Lerp(a.ThinkLevel, b.ThinkLevel, t);
            r.MusicLevel = MathUtil.Lerp(a.MusicLevel, b.MusicLevel, t);
            r.SnackLevel = MathUtil.Lerp(a.SnackLevel, b.SnackLevel, t);
            r.NodJoltLevel = MathUtil.Lerp(a.NodJoltLevel, b.NodJoltLevel, t);
            r.SparkleLevel = MathUtil.Lerp(a.SparkleLevel, b.SparkleLevel, t);
            r.BubbleText = t > 0.5 ? b.BubbleText : a.BubbleText;
            r.ImpactPaw = t > 0.5 ? b.ImpactPaw : a.ImpactPaw;
            r.ImpactAlpha = MathUtil.Lerp(a.ImpactAlpha, b.ImpactAlpha, t);
            r.CarryLevel = MathUtil.Lerp(a.CarryLevel, b.CarryLevel, t);
            r.StrideFrame = t > .5 ? b.StrideFrame : a.StrideFrame;
            r.FxTime = b.FxTime;
            r.WorkState = t > 0.5 ? b.WorkState : a.WorkState;
            r.SwarmHelperCount = t > 0.5 ? b.SwarmHelperCount : a.SwarmHelperCount;
            r.FeedLevel = MathUtil.Lerp(a.FeedLevel, b.FeedLevel, t);
            r.EdgePeekMode = t > 0.5 ? b.EdgePeekMode : a.EdgePeekMode;
            r.EdgePeekTiltRad = MathUtil.Lerp(a.EdgePeekTiltRad, b.EdgePeekTiltRad, t);
            r.EdgeReach = MathUtil.Lerp(a.EdgeReach, b.EdgeReach, t);
            r.EdgeDockOnLeft = t > 0.5 ? b.EdgeDockOnLeft : a.EdgeDockOnLeft;
            return r;
        }
    }

    internal static class CapyMoves
    {
        public static CapyPose Idle(double t)
        {
            CapyPose p = CapyPose.Default();
            double breath = Math.Sin(t * 2.1);
            p.Breath = breath * 0.5 + 0.5;
            p.Squash = 0.96 + breath * 0.025;
            p.Chest.Y += breath * 0.45;
            p.Hips.Y += breath * 0.35;
            p.LookPitch = Math.Sin(t * 0.9) * 0.04;
            p.EyeOpen = 0.92;
            p.Blush = 0.84;
            return p;
        }

        static Vec3 LocomotionFoot(double phase, double bx, double bz, double lift, double reach)
        {
            double s = Math.Sin(phase);
            double c = Math.Cos(phase);
            double y = 0.0;
            if (s > 0.0)
            {
                double sr = Math.Sqrt(s);
                y = sr * Math.Sqrt(sr) * lift;
            }
            return new Vec3(bx, y, bz - c * reach);
        }

        // Adorable tiny-bean-leg bouncy waddle (gait=0) -> chubby mochi trot/charge (gait=1)
        public static CapyPose Locomotion(double gait, double phase, double strideLen)
        {
            CapyPose p = CapyPose.Default();
            double ph = MathUtil.Frac(phase) * MathUtil.TwoPi;
            p.StrideFrame = ph < Math.PI ? 1 : 2;
            // Shorter, super cute pattering steps for stubby short legs!
            double reach = MathUtil.Clamp(strideLen * 0.14, 3.6, 7.6);
            double lift = MathUtil.Lerp(2.8, 5.6, gait);

            p.FootFL = LocomotionFoot(ph, 10.6, 9.5, lift, reach);
            p.FootFR = LocomotionFoot(ph + MathUtil.Lerp(Math.PI, 0.42, gait), -10.6, 9.5, lift, reach);
            p.FootBL = LocomotionFoot(ph + MathUtil.Lerp(Math.PI * 0.85, Math.PI + 0.25, gait), 11.8, -9.5, lift, reach);
            p.FootBR = LocomotionFoot(ph + MathUtil.Lerp(Math.PI * 1.85, Math.PI + 0.62, gait), -11.8, -9.5, lift, reach);

            // Extra squishy chubby jelly-waddle bounce!
            double sway = Math.Sin(ph);
            double bounce = Math.Abs(sway) * MathUtil.Lerp(1.6, 4.4, gait);
            p.Offset.Y = bounce;
            p.ChestRoll = sway * MathUtil.Lerp(0.12, 0.07, gait);
            p.HipRoll = -sway * MathUtil.Lerp(0.15, 0.09, gait);
            p.Roll = sway * MathUtil.Lerp(0.08, 0.04, gait);
            p.Pitch = Math.Cos(ph) * MathUtil.Lerp(0.03, 0.12, gait);
            p.Squash = 0.96 + Math.Sin(ph * 2.0) * MathUtil.Lerp(0.03, 0.07, gait);
            p.EyeOpen = MathUtil.Lerp(0.88, 1.0, gait);
            p.Blush = MathUtil.Lerp(0.76, 0.88, gait);
            p.EarPerk = MathUtil.Lerp(0.1, 0.35, gait);
            return p;
        }

        // Squishy mochi crouch -> joyful little chubby hop -> jelly bounce landing
        public static CapyPose Pounce(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            if (u < 0.28)
            {
                double k = MathUtil.SmoothStep(0.0, 0.28, u);
                p.Squash = MathUtil.Lerp(0.98, 0.74, k);
                p.Hips.Y = MathUtil.Lerp(16.5, 13.0, k);
                p.Chest.Y = MathUtil.Lerp(18.0, 13.8, k);
                p.Pitch = MathUtil.Lerp(0.0, -0.10, k);
                p.EyeOpen = 1.0;
                p.EarPerk = 0.5 * k;
                p.Blush = 0.86;
            }
            else if (u < 0.80)
            {
                double k = (u - 0.28) / 0.52;
                double arc = Math.Sin(k * Math.PI);
                p.Offset.Y = 16.0 * arc;
                p.Squash = 1.0 + 0.12 * arc;
                p.Pitch = MathUtil.Lerp(0.24, -0.20, k);
                p.FootFL = new Vec3(11.0, 5.5 * arc, 12.5);
                p.FootFR = new Vec3(-11.0, 5.5 * arc, 12.5);
                p.FootBL = new Vec3(12.0, 4.5 * arc, -13.0);
                p.FootBR = new Vec3(-12.0, 4.5 * arc, -13.0);
                p.EyeOpen = 1.0;
                p.MouthOpen = 0.45 * arc;
                p.EarPerk = 0.65;
                p.Blush = 0.92;
            }
            else
            {
                double k = (u - 0.80) / 0.20;
                double squish = Math.Sin(k * Math.PI);
                p.Squash = 1.0 - 0.20 * squish;
                p.Chest.Y -= 2.8 * squish;
                p.Hips.Y -= 2.2 * squish;
                p.EyeOpen = 0.86;
                p.Blush = 0.80;
            }
            return p;
        }

        // Ultra-round squishy pear-drop Zen sitting loaf (like Plan 3 middle/right!)
        public static CapyPose Sit(double t, bool withSteam)
        {
            CapyPose p = CapyPose.Default();
            double breath = Math.Sin(t * 1.75);
            p.Breath = breath * 0.5 + 0.5;
            p.Squash = 0.94 + breath * 0.025;
            p.Hips = new Vec3(0, 14.5, -6.5);
            p.Chest = new Vec3(0, 21.5 + breath * 0.45, 3.2);
            p.HeadOffset = new Vec3(0, 14.2, 4.2);
            // Tiny stubby feet resting cutely in front!
            p.FootFL = new Vec3(10.0, 1.5, 11.2);
            p.FootFR = new Vec3(-10.0, 1.5, 11.2);
            p.FootBL = new Vec3(13.8, 0, -2.5);
            p.FootBR = new Vec3(-13.8, 0, -2.5);
            p.EyeOpen = withSteam ? 0.55 : 0.86; // Sweet calm eyes when sitting, happy arcs with steam!
            p.Happy = withSteam ? 0.65 : 0.08;
            p.Blush = withSteam ? 0.95 : 0.78;
            p.SteamLevel = withSteam ? 1.0 : 0.0;
            return p;
        }

        // Squishy flat mochi loaf lie-down
        public static CapyPose LieDown(double t)
        {
            CapyPose p = CapyPose.Default();
            double breath = Math.Sin(t * 1.5);
            p.Breath = breath * 0.5 + 0.5;
            p.Squash = 0.78;
            p.Hips = new Vec3(0, 12.2, -9.5);
            p.Chest = new Vec3(0, 13.0 + breath * 0.45, 7.5);
            p.HeadOffset = new Vec3(0, 9.5, 7.5);
            p.FootFL = new Vec3(11.5, 0, 12.0);
            p.FootFR = new Vec3(-11.5, 0, 12.0);
            p.FootBL = new Vec3(12.5, 0, -9.0);
            p.FootBR = new Vec3(-12.5, 0, -9.0);
            p.EyeOpen = 0.42;
            p.Blush = 0.80;
            return p;
        }

        // Super cozy flat bread-loaf sleep with peaceful ◡ ◡ eyes & Zzz
        public static CapyPose Sleep(double t, double peek)
        {
            CapyPose p = LieDown(t);
            double snore = Math.Sin(t * 1.25);
            p.Squash = 0.75 + snore * 0.03;
            p.Chest.Y += snore * 0.6;
            p.HeadOffset = new Vec3(0, 7.8, 8.8);
            p.LookPitch = -0.12 + peek * 0.10;
            p.LookRoll = 0.09 * (1.0 - peek);
            p.EyeOpen = peek * 0.55;
            p.Happy = 0.0;
            p.Blush = 0.82;
            p.SleepLevel = 1.0 - peek * 0.8;
            p.SteamLevel = 0.35;
            return p;
        }

        // Big stretch & cute yawn when waking up
        public static CapyPose WakeStretch(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double stretch = Math.Sin(MathUtil.Clamp01(u / 0.72) * Math.PI);
            double yawn = Math.Sin(MathUtil.Clamp01((u - 0.15) / 0.55) * Math.PI);
            p.Hips = new Vec3(0, 16.5 + 4.5 * stretch, -11.0 - 2.5 * stretch);
            p.Chest = new Vec3(0, 18.0 - 5.2 * stretch, 7.8 + 3.5 * stretch);
            p.HeadOffset = new Vec3(0, 12.2 + 2.0 * yawn, 7.2 + 1.5 * stretch);
            p.FootFL = new Vec3(9.5, 0, 14.5 * stretch + 9.5 * (1.0 - stretch));
            p.FootFR = new Vec3(-9.5, 0, 14.5 * stretch + 9.5 * (1.0 - stretch));
            p.LookPitch = 0.30 * yawn;
            p.MouthOpen = 0.85 * yawn;
            p.EyeOpen = MathUtil.Lerp(0.12, 0.86, MathUtil.SmoothStep(0.55, 1.0, u));
            p.Happy = 0.55 * stretch;
            p.Blush = 0.84;
            return p;
        }

        // Blissful petting: delegates to Nuzzle style 0 (keeps existing callers 100% compatible)
        public static CapyPose PetBliss(double t, double lean)
        {
            CapyPose p = Nuzzle(t, lean, 0.12, 0);
            p.SteamLevel = 1.0;
            return p;
        }

        // 4 adorable back-and-forth mouse-nuzzle ("来回蹭") expressions (0-alloc):
        //   0 = 眯眼软呼呼 (crescent melt)    1 = 星星眼贴贴 (starry wide-eyed tilt)
        //   2 = 捂脸红扑扑 (shy paws on cheeks) 3 = 开心蹭回来 (joyful rub-back)
        public static CapyPose Nuzzle(double t, double leanX, double leanY, int style)
        {
            CapyPose p = Sit(t, false);
            double lx = MathUtil.Clamp(leanX, -1.0, 1.0);
            double ly = MathUtil.Clamp(leanY, -1.0, 1.0);
            int s = ((style % 4) + 4) % 4;

            switch (s)
            {
                case 0: // 眯眼软呼呼
                {
                    double sway = Math.Sin(t * 3.8);
                    p.Squash = 0.87 + Math.Sin(t * 4.8) * 0.025;
                    p.LookRoll = lx * 0.28 + sway * 0.07;
                    p.LookPitch = 0.14 + ly * 0.14 + Math.Sin(t * 3.0) * 0.03;
                    p.LookYaw = lx * 0.18;
                    p.ChestRoll = lx * 0.10 + sway * 0.05;
                    p.FootFL = new Vec3(9.6, 3.2, 11.8);
                    p.FootFR = new Vec3(-9.6, 3.2, 11.8);
                    p.EyeOpen = 0.08;
                    p.Happy = 1.0;
                    p.Blush = 1.0;
                    p.EarPerk = -0.22;
                    p.SteamLevel = 0.65;
                    p.HeartLevel = 1.0;
                    break;
                }
                case 1: // 星星眼贴贴
                {
                    double tiltDir = Math.Abs(lx) > 0.12 ? (lx >= 0.0 ? 1.0 : -1.0) : 1.0;
                    double bob = Math.Abs(Math.Sin(t * 5.2));
                    p.LookRoll = tiltDir * 0.38 + Math.Sin(t * 5.2) * 0.05;
                    p.LookPitch = 0.16 + ly * 0.14;
                    p.LookYaw = lx * 0.16;
                    p.ChestRoll = tiltDir * 0.09;
                    p.GazeX = lx * 0.55;
                    p.GazeY = 0.25 + ly * 0.30;
                    p.EyeOpen = 1.0;
                    p.Happy = 0.0;
                    p.MouthOpen = 0.55 + Math.Sin(t * 7.0) * 0.08;
                    p.Blush = 0.96;
                    p.EarPerk = 0.78;
                    p.EarWiggleL = Math.Sin(t * 11.0) * 0.68;
                    p.EarWiggleR = Math.Cos(t * 11.0) * 0.68;
                    p.Squash = 0.95 + Math.Sin(t * 6.0) * 0.035;
                    p.Offset.Y = bob * 2.2;
                    p.FootFL = new Vec3(11.4, 9.2 + bob * 2.4, 13.8);
                    p.FootFR = new Vec3(-11.4, 9.2 + bob * 2.4, 13.8);
                    p.PawLiftL = 0.45;
                    p.PawLiftR = 0.45;
                    p.SparkleLevel = 1.0;
                    p.HeartLevel = 0.55;
                    break;
                }
                case 2: // 捂脸红扑扑
                {
                    double shy = Math.Sin(t * 5.4);
                    p.FootFL = new Vec3(12.2 + shy * 1.1, 24.6 + Math.Abs(shy) * 1.4, 16.4);
                    p.FootFR = new Vec3(-12.2 + shy * 1.1, 24.6 + Math.Abs(shy) * 1.4, 16.4);
                    p.PawLiftL = 0.92;
                    p.PawLiftR = 0.92;
                    p.LookRoll = lx * 0.14 + shy * 0.13;
                    p.LookPitch = -0.04 + ly * 0.10;
                    p.LookYaw = lx * 0.10;
                    p.ChestRoll = shy * 0.09;
                    p.Squash = 0.91 + Math.Sin(t * 4.2) * 0.025;
                    p.Happy = 0.75;
                    p.EyeOpen = 0.16;
                    p.MouthOpen = 0.26 + Math.Abs(shy) * 0.08;
                    p.Blush = 1.0;
                    p.EarPerk = 0.20;
                    p.HeartLevel = 0.90;
                    break;
                }
                default: // 3 = 开心蹭回来
                {
                    double rub = Math.Sin(t * 8.2);
                    double hop = Math.Abs(Math.Sin(t * 4.1));
                    p.LookYaw = lx * 0.22 + rub * 0.26;
                    p.LookRoll = lx * 0.18 + rub * 0.22;
                    p.LookPitch = 0.16 + ly * 0.12 + hop * 0.06;
                    p.ChestRoll = rub * 0.14;
                    p.Offset.X = rub * 2.8;
                    p.Offset.Y = hop * 3.4;
                    p.Squash = 0.94 + Math.Sin(t * 8.2) * 0.055;
                    p.TopperOffset = new Vec3(rub * 2.2, 2.2 + hop * 4.2, 0);
                    p.TopperTiltZ = -rub * 0.24;
                    p.FootFL = new Vec3(12.2 + Math.Max(0.0, rub) * 2.5, 11.5 + Math.Max(0.0, rub) * 6.5, 14.2);
                    p.FootFR = new Vec3(-12.2 - Math.Max(0.0, -rub) * 2.5, 11.5 + Math.Max(0.0, -rub) * 6.5, 14.2);
                    p.PawLiftL = 0.45 + Math.Max(0.0, rub) * 0.45;
                    p.PawLiftR = 0.45 + Math.Max(0.0, -rub) * 0.45;
                    p.Happy = 0.86;
                    p.EyeOpen = 0.24;
                    p.MouthOpen = 0.70 + hop * 0.14;
                    p.Blush = 1.0;
                    p.EarPerk = 0.62;
                    p.EarWiggleL = rub * 0.55;
                    p.EarWiggleR = -rub * 0.55;
                    p.HeartLevel = 0.95;
                    p.SparkleLevel = 0.85;
                    break;
                }
            }
            return p;
        }

        // Applies the exact same 4 adorable nuzzle expressions onto a sideways (or upright) edge-peeking pet!
        public static void ApplyEdgeNuzzle(ref CapyPose p, double t, double nuzzleMix, int style, bool dockOnLeft)
        {
            double m = MathUtil.Clamp01(nuzzleMix);
            if (m <= 0.005) return;
            int s = ((style % 4) + 4) % 4;
            double inwardSign = dockOnLeft ? 1.0 : -1.0;
            double sideMix = MathUtil.Clamp01(Math.Abs(p.EdgePeekTiltRad) / 1.1);

            switch (s)
            {
                case 0: // 眯眼软呼呼
                {
                    double sway = Math.Sin(t * 3.8);
                    p.Happy = MathUtil.Lerp(p.Happy, 1.0, m);
                    p.EyeOpen = MathUtil.Lerp(p.EyeOpen, 0.08, m);
                    p.Blush = MathUtil.Lerp(p.Blush, 1.0, m);
                    p.Squash = MathUtil.Lerp(p.Squash, 0.88 + Math.Sin(t * 4.8) * 0.025, m);
                    p.LookRoll += (inwardSign * 0.14 + sway * 0.08) * m;
                    p.LookPitch += 0.10 * m;
                    p.EarPerk = MathUtil.Lerp(p.EarPerk, -0.18, m);
                    p.SteamLevel = Math.Max(p.SteamLevel, 0.55 * m);
                    p.HeartLevel = Math.Max(p.HeartLevel, m);
                    break;
                }
                case 1: // 星星眼贴贴
                {
                    p.EyeOpen = MathUtil.Lerp(p.EyeOpen, 1.0, m);
                    p.Happy = MathUtil.Lerp(p.Happy, 0.0, m);
                    p.MouthOpen = Math.Max(p.MouthOpen, (0.55 + Math.Sin(t * 7.0) * 0.08) * m);
                    p.Blush = Math.Max(p.Blush, 0.96 * m);
                    p.LookRoll += (inwardSign * 0.24 + Math.Sin(t * 5.2) * 0.06) * m;
                    p.LookPitch += 0.12 * m;
                    p.EarPerk = Math.Max(p.EarPerk, 0.80 * m);
                    p.EarWiggleL += Math.Sin(t * 11.0) * 0.65 * m;
                    p.EarWiggleR += Math.Cos(t * 11.0) * 0.65 * m;
                    p.SparkleLevel = Math.Max(p.SparkleLevel, m);
                    p.HeartLevel = Math.Max(p.HeartLevel, 0.55 * m);
                    break;
                }
                case 2: // 捂脸红扑扑
                {
                    double shy = Math.Sin(t * 5.4);
                    p.Happy = MathUtil.Lerp(p.Happy, 0.78, m);
                    p.EyeOpen = MathUtil.Lerp(p.EyeOpen, 0.16, m);
                    p.MouthOpen = Math.Max(p.MouthOpen, (0.26 + Math.Abs(shy) * 0.08) * m);
                    p.Blush = MathUtil.Lerp(p.Blush, 1.0, m);
                    p.LookRoll += shy * 0.12 * m;
                    p.Squash = MathUtil.Lerp(p.Squash, 0.91, m);
                    Vec3 shyFL = Vec3.Lerp(new Vec3(10.4, 21.6, 14.8), new Vec3(9.4, 26.8 + Math.Abs(shy) * 1.4, 15.8), sideMix);
                    Vec3 shyFR = Vec3.Lerp(new Vec3(-10.4, 21.6, 14.8), new Vec3(-9.4, 26.8 + Math.Abs(shy) * 1.4, 15.8), sideMix);
                    p.FootFL = Vec3.Lerp(p.FootFL, shyFL, m);
                    p.FootFR = Vec3.Lerp(p.FootFR, shyFR, m);
                    p.PawLiftL = Math.Max(p.PawLiftL, 0.85 * m);
                    p.PawLiftR = Math.Max(p.PawLiftR, 0.85 * m);
                    p.HeartLevel = Math.Max(p.HeartLevel, 0.90 * m);
                    break;
                }
                default: // 3 = 开心蹭回来
                {
                    double rub = Math.Sin(t * 8.2);
                    double hop = Math.Abs(Math.Sin(t * 4.1));
                    p.Happy = MathUtil.Lerp(p.Happy, 0.86, m);
                    p.EyeOpen = MathUtil.Lerp(p.EyeOpen, 0.24, m);
                    p.MouthOpen = Math.Max(p.MouthOpen, (0.70 + hop * 0.14) * m);
                    p.Blush = MathUtil.Lerp(p.Blush, 1.0, m);
                    p.LookYaw += rub * 0.24 * m;
                    p.LookRoll += rub * 0.18 * m;
                    p.LookPitch += (0.10 + hop * 0.06) * m;
                    p.Offset.X += inwardSign * (1.2 + hop * 2.6) * sideMix * m;
                    p.Offset.Y += hop * 3.0 * (1.0 - sideMix) * m;
                    p.EarPerk = Math.Max(p.EarPerk, 0.65 * m);
                    p.EarWiggleL += rub * 0.55 * m;
                    p.EarWiggleR -= rub * 0.55 * m;
                    p.HeartLevel = Math.Max(p.HeartLevel, 0.95 * m);
                    p.SparkleLevel = Math.Max(p.SparkleLevel, 0.85 * m);
                    break;
                }
            }
        }

        // 眼睛先追上指针，头和爪子稍后跟上，后脚始终落地。
        internal static CapyPose WatchDrag(double age, double x, double y, double melon)
        {
            CapyPose p = Sit(age, false);
            double lift = MathUtil.SmoothStep(0.075, 0.33, age);
            double tip = Math.Sin(Math.PI * MathUtil.SmoothStep(0.12, 0.55, age));
            double breath = Math.Sin(age * 3.55);
            double reach = Math.Max(0, Math.Sin(age * 3.55 - 0.40));
            reach *= reach * reach;
            double ask = lift * (1 - melon);
            double nibble = melon * (0.5 + 0.5 * Math.Sin(age * 9.5));

            p.GazeX = x; p.GazeY = y;
            p.LookPitch = 0.15 + 0.42 * y + 0.045 * tip + 0.016 * breath - 0.045 * nibble;
            p.LookRoll = -0.095 * x + 0.065 * Math.Sin(age * 2.4) * lift;
            p.HeadOffset.Y += lift * (1.3 + 0.32 * breath) + 0.75 * tip;
            p.HeadOffset.Z += 1.45 * lift;
            p.Squash += 0.035 * lift + 0.025 * tip;
            p.EyeOpen = 1;
            p.Eager = MathUtil.SmoothStep(0.035, 0.25, age) * (0.95 + 0.05 * breath);
            p.EarPerk = 0.84 + 0.14 * tip;
            p.Blush = 0.98;
            p.MouthOpen = 0.19 + 0.085 * lift + 0.12 * tip + 0.047 * breath + 0.17 * nibble;
            double up = 13.2 + ask * (5.8 + reach * 2.1) + 1.7 * tip - 1.5 * melon;
            double side = 8.4 - 3.4 * ask;
            double paw = ask * (0.95 * Math.Sin(age * 6.8) + 0.85 * x);
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(side, up + paw, 18.4), lift);
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-side, up - paw, 18.4), lift);
            p.PawLiftL = p.PawLiftR = 0.40 * ask;
            p.MelonHold = 0.84 * melon;
            p.MelonSpin = age * 1.1;
            return p;
        }

        // Hugging & munching a cute striped mini watermelon between stubby paws!
        public static CapyPose HugMelon(double t)
        {
            CapyPose p = Sit(t, false);
            double munch = Math.Sin(t * 11.0);
            double pat = Math.Sin(t * 7.5);
            p.LookPitch = -0.18 + munch * 0.06;
            p.FootFL = new Vec3(8.5, 11.0 + pat * 1.3, 15.5);
            p.FootFR = new Vec3(-8.5, 11.0 - pat * 1.3, 15.5);
            p.MouthOpen = Math.Max(0.0, munch) * 0.55;
            p.EyeOpen = 0.65;
            p.Happy = 0.78;
            p.Blush = 0.92;
            p.MelonHold = 1.0;
            p.MelonSpin = t * 2.2;
            return p;
        }

        // Ultra-round mochi ball forward roll!
        public static CapyPose PotatoRoll(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double tuck = Math.Sin(u * Math.PI);
            double tuckStrong = MathUtil.SmoothStep(0.0, 0.18, u) * (1.0 - MathUtil.SmoothStep(0.82, 1.0, u));
            p.Tuck = tuckStrong;
            p.Pitch = -u * MathUtil.TwoPi;
            p.PivotY = 18.0;
            p.Offset.Y = 4.0 * tuck;
            p.Hips = new Vec3(0, 16.0, -6.5 * (1.0 - 0.3 * tuckStrong));
            p.Chest = new Vec3(0, 17.2, 6.5 * (1.0 - 0.3 * tuckStrong));
            p.HeadOffset = new Vec3(0, 10.0, 5.5);
            p.FootFL = new Vec3(10.0, 5.0 * tuckStrong, 6.0);
            p.FootFR = new Vec3(-10.0, 5.0 * tuckStrong, 6.0);
            p.FootBL = new Vec3(10.5, 4.5 * tuckStrong, -6.0);
            p.FootBR = new Vec3(-10.5, 4.5 * tuckStrong, -6.0);
            p.EyeOpen = 0.15;
            p.Happy = 0.90;
            p.Blush = 0.88;
            p.TopperOffset = new Vec3(0, 26.0 * tuck, 0);
            p.TopperSpin = u * MathUtil.TwoPi;
            return p;
        }

        // Startled chubby bounce + topper pops high into the air!
        public static CapyPose Startled(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double jump = Math.Sin(MathUtil.Clamp01(u / 0.58) * Math.PI);
            double topperArc = Math.Sin(MathUtil.Clamp01((u - 0.05) / 0.82) * Math.PI);
            double landSquish = Math.Sin(MathUtil.Clamp01((u - 0.55) / 0.25) * Math.PI);

            p.Offset.Y = 16.0 * jump;
            p.Squash = 1.0 + 0.13 * jump - 0.18 * landSquish;
            p.Pitch = 0.16 * jump;
            p.FootFL = new Vec3(14.5, 11.0 * jump, 11.5);
            p.FootFR = new Vec3(-14.5, 11.0 * jump, 11.5);
            p.FootBL = new Vec3(13.0, 4.0 * jump, -10.5);
            p.FootBR = new Vec3(-13.0, 4.0 * jump, -10.5);
            p.EyeOpen = 1.0;
            p.MouthOpen = 0.65 * jump;
            p.EarPerk = 1.0 * jump;
            p.Blush = 0.92;

            p.TopperOffset = new Vec3(0, 30.0 * topperArc, 0);
            p.TopperSpin = topperArc * Math.PI * 1.4;
            p.TopperSquash = u > 0.82 ? (1.0 - 0.26 * Math.Sin((u - 0.82) / 0.18 * Math.PI)) : 1.0;
            return p;
        }

        // Cute head-bump tangerine juggle flip!
        public static CapyPose TopperJuggle(double u)
        {
            CapyPose p = Sit(u * 2.0, false);
            u = MathUtil.Clamp01(u);
            double dip = Math.Sin(MathUtil.Clamp01(u / 0.24) * Math.PI);
            double flip = Math.Sin(MathUtil.Clamp01((u - 0.20) / 0.62) * Math.PI);
            double catchSquish = Math.Sin(MathUtil.Clamp01((u - 0.80) / 0.20) * Math.PI);

            p.Squash = 0.95 - 0.14 * dip + 0.07 * (u > 0.18 && u < 0.34 ? 1.0 : 0.0) - 0.10 * catchSquish;
            p.LookPitch = -0.12 * dip + 0.22 * flip;
            p.EyeOpen = u > 0.80 ? 0.45 : 0.95;
            p.Happy = u > 0.78 ? 0.95 : 0.20;
            p.Blush = 0.90;

            p.TopperOffset = new Vec3(0, 26.0 * flip, 0);
            p.TopperSpin = MathUtil.Clamp01((u - 0.20) / 0.62) * MathUtil.TwoPi;
            p.TopperSquash = 1.0 - 0.25 * catchSquish;
            if (u > 0.76) p.HeartLevel = (u - 0.76) / 0.24;
            return p;
        }

        // Cheek wash quirk: raises tiny stubby paw to wipe chubby cheek
        public static CapyPose CheekRub(double u)
        {
            CapyPose p = Sit(u * 2.4, false);
            double lift = MathUtil.SmoothStep(0.0, 0.18, u) * (1.0 - MathUtil.SmoothStep(0.82, 1.0, u));
            double wipe = Math.Sin(u * MathUtil.TwoPi * 3.0);
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(12.5 + wipe * 2.0, 22.0 + wipe * 2.8, 13.5), lift);
            p.PawLiftL = lift;
            p.LookRoll = -0.16 * lift + wipe * 0.06 * lift;
            p.LookYaw = 0.14 * lift;
            p.EyeOpen = MathUtil.Lerp(0.72, 0.08, lift);
            p.Happy = 0.85 * lift;
            p.Blush = 0.88;
            return p;
        }

        // Super cute belly-up tumble showing round cream tummy, pink paw pads & dizzy stars!
        public static CapyPose DizzyTumble(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double flipIn = MathUtil.SmoothStep(0.0, 0.22, u);
            double flipOut = 1.0 - MathUtil.SmoothStep(0.80, 1.0, u);
            double bellyUp = flipIn * flipOut;
            double wiggle = Math.Sin(u * MathUtil.TwoPi * 4.5);

            p.Roll = Math.PI * bellyUp + wiggle * 0.14 * bellyUp;
            p.PivotY = 17.0;
            p.Hips = new Vec3(0, 15.0, -9.0);
            p.Chest = new Vec3(0, 16.0, 7.0);
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(12.5, 4.0 + wiggle * 2.5, 9.5), bellyUp);
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-12.5, 4.0 - wiggle * 2.5, 9.5), bellyUp);
            p.FootBL = Vec3.Lerp(p.FootBL, new Vec3(13.0, 3.5 - wiggle * 2.0, -9.5), bellyUp);
            p.FootBR = Vec3.Lerp(p.FootBR, new Vec3(-13.0, 3.5 + wiggle * 2.0, -9.5), bellyUp);
            p.EyeOpen = 0.22;
            p.MouthOpen = 0.40 * bellyUp;
            p.Blush = 0.90;
            p.DizzyLevel = bellyUp;
            p.TopperOffset = new Vec3(13.0 * bellyUp, 10.0 * bellyUp, 0);
            return p;
        }

        // Super lively Plan-3-style chubby paw wave / pat overlay!
        public static void ApplyPawSlap(ref CapyPose p, int pawMask, double progress)
        {
            double lift, forward, squish;
            if (progress < 0.38)
            {
                double k = MathUtil.SmoothStep(0.0, 0.38, progress);
                lift = k;
                forward = 0.30 * k;
                squish = 1.0 + 0.06 * k;
            }
            else if (progress < 0.62)
            {
                double k = MathUtil.SmoothStep(0.38, 0.62, progress);
                lift = 1.0 - k;
                forward = MathUtil.Lerp(0.30, 1.0, k);
                squish = MathUtil.Lerp(1.06, 0.88, k);
            }
            else
            {
                double k = MathUtil.SmoothStep(0.62, 1.0, progress);
                lift = 0.0;
                forward = 1.0 - k;
                squish = MathUtil.Lerp(0.88, 1.0, k);
            }

            p.Squash *= squish;
            if ((pawMask & 1) != 0)
            {
                p.FootFL = new Vec3(
                    p.FootFL.X + 7.5 * lift,
                    Math.Max(p.FootFL.Y, 18.5 * lift),
                    p.FootFL.Z + 5.5 * forward + 3.0 * lift);
                p.PawLiftL = Math.Max(p.PawLiftL, lift);
            }
            if ((pawMask & 2) != 0)
            {
                p.FootFR = new Vec3(
                    p.FootFR.X - 7.5 * lift,
                    Math.Max(p.FootFR.Y, 18.5 * lift),
                    p.FootFR.Z + 5.5 * forward + 3.0 * lift);
                p.PawLiftR = Math.Max(p.PawLiftR, lift);
            }
            if (pawMask == 3)
            {
                p.Chest.Y += 4.2 * lift;
                p.Pitch += 0.14 * lift;
                p.MouthOpen = Math.Max(p.MouthOpen, 0.75 * Math.Max(lift, forward));
                p.Blush = Math.Max(p.Blush, 0.92);
            }
            p.EyeOpen = Math.Max(p.EyeOpen, 0.96);
            if (progress > 0.50 && progress < 0.84)
            {
                p.ImpactPaw = pawMask;
                p.ImpactAlpha = 1.0 - Math.Abs(progress - 0.64) / 0.20;
                if (p.ImpactAlpha < 0) p.ImpactAlpha = 0;
            }
        }

        // Cute happy "咕噜!" squeak overlay
        public static void ApplySqueak(ref CapyPose p, double progress)
        {
            double env = Math.Sin(MathUtil.Clamp01(progress) * Math.PI);
            p.LookPitch += 0.20 * env;
            p.MouthOpen = Math.Max(p.MouthOpen, 0.88 * env);
            p.EyeOpen = Math.Max(p.EyeOpen, 0.96);
            p.Blush = Math.Max(p.Blush, 0.92 * env);
            p.SqueakLevel = env;
        }

        // 1. Cozy full-body arch stretch finishing with a happy little bounce!
        public static CapyPose Stretch(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double arch = MathUtil.SmoothStep(0.0, 0.24, u) * (1.0 - MathUtil.SmoothStep(0.62, 0.80, u));
            double yawn = Math.Sin(MathUtil.Clamp01((u - 0.14) / 0.52) * Math.PI);
            double hop = Math.Sin(MathUtil.Clamp01((u - 0.78) / 0.22) * Math.PI);

            p.Hips = new Vec3(0, 16.5 + 6.4 * arch, -10.0 - 2.6 * arch);
            p.Chest = new Vec3(0, 18.0 - 6.8 * arch, 6.8 + 4.2 * arch);
            p.Pitch = -0.12 * arch;
            p.HeadOffset = new Vec3(0, 12.2 - 1.2 * arch, 6.8 + 3.2 * arch);
            p.FootFL = new Vec3(MathUtil.Lerp(10.5, 10.2, arch), 0, MathUtil.Lerp(9.5, 18.8, arch));
            p.FootFR = new Vec3(MathUtil.Lerp(-10.5, -10.2, arch), 0, MathUtil.Lerp(9.5, 18.8, arch));
            p.FootBL = new Vec3(11.6, 0, MathUtil.Lerp(-9.5, -11.6, arch));
            p.FootBR = new Vec3(-11.6, 0, MathUtil.Lerp(-9.5, -11.6, arch));
            p.Offset.Y = 5.4 * hop;
            p.Squash = 0.96 - 0.10 * arch + 0.08 * hop;
            p.LookPitch = 0.22 * arch + 0.08 * hop;
            p.MouthOpen = 0.46 * yawn;
            p.Happy = 0.86 * arch;
            p.EyeOpen = Math.Max(MathUtil.Lerp(0.90, 0.16, arch), 0.92 * MathUtil.SmoothStep(0.76, 0.92, u));
            p.Blush = 0.90;
            p.EarPerk = 0.36 * arch + 0.28 * hop;
            p.SteamLevel = 0.42 * arch;
            p.TopperOffset = new Vec3(0, 4.4 * hop, 0);
            return p;
        }

        // 2. Joyful rhythmic sway dance with alternating front paw taps & floating music notes!
        public static CapyPose Dance(double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(u * 2.8, false);
            double env = MathUtil.SmoothStep(0.0, 0.12, u) * (1.0 - MathUtil.SmoothStep(0.88, 1.0, u));
            double beat = u * MathUtil.TwoPi * 4.0;
            double sway = Math.Sin(beat);
            double bounce = Math.Abs(Math.Sin(beat));
            double tapL = Math.Max(0.0, sway) * env;
            double tapR = Math.Max(0.0, -sway) * env;

            p.Offset.X = sway * 3.8 * env;
            p.Offset.Y = (2.4 + 5.2 * bounce) * env;
            p.Roll = sway * 0.20 * env;
            p.ChestRoll = sway * 0.22 * env;
            p.HipRoll = -sway * 0.14 * env;
            p.LookRoll = -sway * 0.16 * env;
            p.LookPitch = 0.08 + bounce * 0.10 * env;
            p.Squash = 0.94 + Math.Sin(beat * 2.0) * 0.08 * env;

            p.PawLiftL = 0.25 * env + tapL * 0.75;
            p.PawLiftR = 0.25 * env + tapR * 0.75;
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(12.2 + tapL * 3.8, 7.8 + tapL * 14.5, 13.5 + tapL * 2.5), env);
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-12.2 - tapR * 3.8, 7.8 + tapR * 14.5, 13.5 + tapR * 2.5), env);

            p.Happy = 0.88 * env;
            p.EyeOpen = MathUtil.Lerp(0.88, 0.35, env);
            p.MouthOpen = (0.30 + 0.34 * bounce) * env;
            p.Blush = 0.96;
            p.EarPerk = 0.44 + bounce * 0.35;
            p.EarWiggleL = sway * 0.55 * env;
            p.EarWiggleR = -sway * 0.55 * env;
            p.TopperOffset = new Vec3(sway * 2.2 * env, (2.0 + bounce * 5.2) * env, 0);
            p.TopperTiltZ = -sway * 0.28 * env;
            p.MusicLevel = env;
            return p;
        }

        // 3. Curious ~24-degree head tilt with big sparkling eyes, perked ear & golden sparkle!
        public static CapyPose HeadTilt(double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(u * 2.1, false);
            double hold = MathUtil.SmoothStep(0.0, 0.22, u) * (1.0 - MathUtil.SmoothStep(0.80, 1.0, u));
            double snap = Math.Sin(MathUtil.Clamp01((u - 0.14) / 0.22) * Math.PI) * 0.07;

            p.LookRoll = (0.42 + snap) * hold + Math.Sin(u * Math.PI * 3.0) * 0.03 * hold;
            p.LookYaw = 0.10 * hold;
            p.LookPitch = 0.14 * hold;
            p.ChestRoll = 0.08 * hold;
            p.EyeOpen = 1.0;
            p.Happy = 0.0;
            p.GazeX = 0.22 * hold;
            p.GazeY = 0.24 * hold;
            p.MouthOpen = 0.16 * hold;
            p.Blush = 0.90;
            p.EarPerk = 0.65 * hold;
            p.EarWiggleL = 1.15 * hold;
            p.EarWiggleR = -0.25 * hold;
            p.TopperTiltZ = 0.22 * hold;
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(10.8, 9.5, 13.6), hold * 0.72);
            p.PawLiftL = 0.36 * hold;
            p.SparkleLevel = hold;
            return p;
        }

        // 4. Playful roll onto chubby back waving all 4 bean paws in air with big grin & hearts!
        public static CapyPose BellyRoll(double u)
        {
            CapyPose p = CapyPose.Default();
            u = MathUtil.Clamp01(u);
            double flipIn = MathUtil.SmoothStep(0.0, 0.22, u);
            double flipOut = 1.0 - MathUtil.SmoothStep(0.80, 1.0, u);
            double bellyUp = flipIn * flipOut;
            double wiggle = Math.Sin(u * MathUtil.TwoPi * 3.0);
            double pawWave = Math.Sin(u * MathUtil.TwoPi * 6.0);

            // Roll swings ~155 deg to ~205 deg (PI +/- 0.44 rad) while wiggling joyfully!
            p.Roll = (Math.PI + wiggle * 0.44) * bellyUp;
            p.PivotY = 17.5;
            p.Hips = new Vec3(0, 15.2, -8.5);
            p.Chest = new Vec3(0, 16.4, 6.8);
            p.Offset.Y = (2.0 + Math.Abs(wiggle) * 1.4) * bellyUp;
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(13.2 + pawWave * 2.4, 6.2 + pawWave * 3.4, 10.5), bellyUp);
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-13.2 + pawWave * 2.4, 6.2 - pawWave * 3.4, 10.5), bellyUp);
            p.FootBL = Vec3.Lerp(p.FootBL, new Vec3(13.8 - pawWave * 2.0, 5.4 - pawWave * 3.0, -9.2), bellyUp);
            p.FootBR = Vec3.Lerp(p.FootBR, new Vec3(-13.8 - pawWave * 2.0, 5.4 + pawWave * 3.0, -9.2), bellyUp);
            p.PawLiftL = 0.72 * bellyUp;
            p.PawLiftR = 0.72 * bellyUp;
            p.LookPitch = 0.18 * bellyUp;
            p.Happy = 0.92 * bellyUp;
            p.EyeOpen = MathUtil.Lerp(0.90, 0.16, bellyUp);
            p.MouthOpen = (0.52 + 0.20 * Math.Abs(wiggle)) * bellyUp;
            p.Blush = 1.0;
            p.HeartLevel = bellyUp;
            p.TopperOffset = new Vec3(14.0 * bellyUp, 14.5 * bellyUp, 0);
            p.TopperTiltZ = 0.32 * bellyUp;
            return p;
        }

        // 5. Sits upright holding a golden honey-biscuit in front paws, munching happily!
        public static CapyPose Snack(double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(u * 2.6, false);
            double env = MathUtil.SmoothStep(0.0, 0.14, u) * (1.0 - MathUtil.SmoothStep(0.86, 1.0, u));
            double chew = Math.Sin(u * MathUtil.TwoPi * 5.5);
            double chewPos = Math.Max(0.0, chew);

            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(7.6, 13.8 + chewPos * 1.8, 16.0), env);
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-7.6, 13.8 + chewPos * 1.8, 16.0), env);
            p.PawLiftL = 0.65 * env;
            p.PawLiftR = 0.65 * env;
            p.LookPitch = (-0.16 + chew * 0.08) * env;
            p.LookRoll = Math.Sin(u * MathUtil.TwoPi * 2.75) * 0.10 * env;
            p.MouthOpen = (0.14 + chewPos * 0.66) * env;
            p.Squash = 0.94 + chew * 0.032 * env;
            p.Happy = 0.88 * env;
            p.EyeOpen = MathUtil.Lerp(0.88, 0.22, env);
            p.Blush = MathUtil.Clamp01(0.88 + chewPos * 0.12);
            p.EarWiggleL = chew * 0.35 * env;
            p.EarWiggleR = -chew * 0.35 * env;
            p.SnackLevel = env;
            return p;
        }

        // 6. Sits upright leaning warmly forward, waving front paw side-to-side enthusiastically!
        public static CapyPose WaveHello(double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(u * 2.0, false);
            double env = MathUtil.SmoothStep(0.0, 0.16, u) * (1.0 - MathUtil.SmoothStep(0.82, 1.0, u));
            double wave = Math.Sin(u * MathUtil.TwoPi * 3.5);

            p.Pitch = -0.10 * env;
            p.Chest.Z += 1.6 * env;
            p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(18.2 + wave * 4.5, 25.5 + Math.Abs(wave) * 2.5, 15.6), env);
            p.PawLiftL = 0.95 * env;
            p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-10.5, 4.0, 12.2), env);
            p.LookRoll = (-0.12 + wave * 0.09) * env;
            p.LookPitch = 0.14 * env;
            p.Offset.Y = Math.Abs(wave) * 2.6 * env;
            p.EyeOpen = 1.0;
            p.Happy = 0.0;
            p.MouthOpen = (0.35 + 0.20 * Math.Abs(wave)) * env;
            p.EarPerk = 0.78 * env;
            p.EarWiggleL = wave * 0.45 * env;
            p.Blush = 0.94;
            p.HeartLevel = 0.55 * env;
            return p;
        }

        // 7. Sleepy head-droop ("钓鱼打盹") -> sudden startled upright jolt at u ~ 0.68 -> sheepish settle!
        public static CapyPose NodOff(double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(u * 2.7, false);
            if (u < 0.66)
            {
                double dp = u / 0.66;
                double droop = MathUtil.SmoothStep(0.0, 0.66, u);
                double bob = Math.Sin(dp * Math.PI * 2.5) * 0.07;
                p.LookPitch = -0.06 - droop * 0.44 + bob;
                p.LookRoll = 0.12 * droop;
                p.Pitch = -0.10 * droop;
                p.HeadOffset.Y -= 2.4 * droop;
                p.Squash = 0.95 - 0.07 * droop;
                p.EyeOpen = MathUtil.Lerp(0.76, 0.15, droop);
                p.Happy = 0.0;
                p.Blush = 0.80;
                p.SleepLevel = droop * 0.55;
            }
            else
            {
                double jolt = Math.Sin(MathUtil.Clamp01((u - 0.66) / 0.16) * Math.PI);
                double awake = MathUtil.SmoothStep(0.66, 0.71, u);
                double settle = MathUtil.SmoothStep(0.82, 1.0, u);
                double sheepish = MathUtil.SmoothStep(0.80, 0.90, u) * (1.0 - MathUtil.SmoothStep(0.94, 1.0, u));

                p.Offset.Y = 8.5 * jolt;
                p.LookPitch = MathUtil.Lerp(-0.48, 0.22, awake) * (1.0 - settle) + 0.04 * settle;
                p.LookRoll = MathUtil.Lerp(0.12, -0.08 * jolt, awake) + 0.12 * sheepish;
                p.Squash = 0.94 + 0.14 * jolt - 0.03 * sheepish;
                p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(13.0, 10.5, 13.0), jolt);
                p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-13.0, 10.5, 13.0), jolt);
                p.PawLiftL = 0.65 * jolt;
                p.PawLiftR = 0.65 * jolt;
                p.EyeOpen = MathUtil.Lerp(1.0, 0.88, settle);
                p.Happy = 0.0;
                p.MouthOpen = 0.56 * jolt;
                p.Blush = MathUtil.Lerp(0.98, 0.90, settle);
                p.EarPerk = 0.95 * jolt;
                p.TopperOffset = new Vec3(0, 11.5 * jolt, 0);
                p.NodJoltLevel = MathUtil.SmoothStep(0.66, 0.70, u) * (1.0 - MathUtil.SmoothStep(0.84, 0.96, u));
            }
            return p;
        }

        // 8. Incoming Agent-to-Agent peer ping ("另一只桌宠来找你啦!"):
        //    Alternating perked ear wiggle, rhythmic joyful mini-bounce, playful head tilt,
        //    enthusiastic front-paw wave, sparkling StarEye & rosy blush!
        public static void ApplyPeerPingOverlay(ref CapyPose p, double t, double env, bool allowPawOverride)
        {
            double e = MathUtil.Clamp01(env);
            if (e <= 0.005) return;

            double wave = Math.Sin(t * 11.5);
            double waveUp = wave * 0.5 + 0.5;
            double beat = t * 7.6;
            double bounce = Math.Abs(Math.Sin(beat * 0.5));
            double tilt = Math.Sin(beat * 0.5);

            p.Offset.Y += bounce * 4.2 * e;
            p.Squash *= MathUtil.Lerp(1.0, 0.95 + bounce * 0.085, e);
            p.Roll += tilt * 0.065 * e;
            p.ChestRoll += tilt * 0.085 * e;
            p.LookRoll += (0.16 + tilt * 0.14) * e;
            p.LookPitch = Math.Max(p.LookPitch, (0.14 + bounce * 0.06) * e);
            p.LookYaw += tilt * 0.12 * e;
            p.GazeX = MathUtil.Clamp(tilt * 0.28, -1.0, 1.0);
            p.GazeY = Math.Max(p.GazeY, 0.24 * e);

            p.EarPerk = Math.Max(p.EarPerk, (0.88 + Math.Sin(t * 9.0) * 0.12) * e);
            p.EarWiggleL += Math.Sin(t * 12.5) * 0.95 * e;
            p.EarWiggleR -= Math.Sin(t * 12.5) * 0.95 * e;

            p.PawLiftL = Math.Max(p.PawLiftL, (0.58 + waveUp * 0.42) * e);
            p.PawLiftR = Math.Max(p.PawLiftR, (0.18 + bounce * 0.16) * e);
            if (allowPawOverride)
            {
                Vec3 waveFL = new Vec3(18.6 + wave * 3.8, 25.0 + waveUp * 4.4, 15.2);
                Vec3 braceFR = new Vec3(-10.4, 4.4 + bounce * 2.2, 12.6);
                p.FootFL = Vec3.Lerp(p.FootFL, waveFL, e);
                p.FootFR = Vec3.Lerp(p.FootFR, braceFR, e * 0.85);
            }

            p.EyeOpen = MathUtil.Lerp(p.EyeOpen, 1.0, e);
            p.Happy = MathUtil.Lerp(p.Happy, 0.0, e);
            p.SparkleLevel = Math.Max(p.SparkleLevel, 0.92 * e);
            p.MouthOpen = Math.Max(p.MouthOpen, (0.36 + bounce * 0.22) * e);
            p.Blush = Math.Max(p.Blush, 0.98 * e);
            p.TopperOffset = new Vec3(p.TopperOffset.X + tilt * 1.4 * e, p.TopperOffset.Y + bounce * 2.6 * e, p.TopperOffset.Z);
            p.TopperTiltZ += -tilt * 0.18 * e;
        }

        // 9. Outgoing Agent-to-Agent peer send ("正在传信/递活给别的宠!"):
        //    Cheerful forward sending-paw flourish, proud beaming crescent smile & buoyant lift
        //    synchronized to the periodic gliding paper airplane arc (0.78 Hz, +0.38 phase).
        public static void ApplyPeerSendOverlay(ref CapyPose p, double t, double env, bool allowPawOverride)
        {
            double e = MathUtil.Clamp01(env);
            if (e <= 0.005) return;

            double cyc = MathUtil.Frac(t * 0.78 + 0.38);
            double sendArc = Math.Sin(cyc * Math.PI);
            double flourish = MathUtil.SmoothStep(0.06, 0.30, cyc) * (1.0 - MathUtil.SmoothStep(0.80, 1.0, cyc));
            double sway = Math.Sin(t * 5.2);

            p.Offset.Y += sendArc * 3.4 * e;
            p.Squash *= MathUtil.Lerp(1.0, 0.96 + sendArc * 0.07, e);
            p.Pitch += -0.06 * flourish * e;
            p.Roll += (-0.07 * flourish + sway * 0.04) * e;
            p.ChestRoll += -0.08 * flourish * e;
            p.LookPitch = Math.Max(p.LookPitch, (0.14 + flourish * 0.12) * e);
            p.LookYaw += (0.14 * flourish + sway * 0.06) * e;
            p.LookRoll += (-0.10 * flourish + sway * 0.05) * e;

            p.EarPerk = Math.Max(p.EarPerk, (0.68 + flourish * 0.22) * e);
            p.EarWiggleL += flourish * 0.48 * e;
            p.EarWiggleR -= flourish * 0.36 * e;

            p.PawLiftL = Math.Max(p.PawLiftL, (0.42 + flourish * 0.56) * e);
            p.PawLiftR = Math.Max(p.PawLiftR, (0.20 + sendArc * 0.22) * e);
            if (allowPawOverride)
            {
                Vec3 sendFL = new Vec3(14.8 + flourish * 4.4, 17.5 + flourish * 8.2, 16.2 + flourish * 5.4);
                Vec3 braceFR = new Vec3(-10.8, 5.2 + sendArc * 3.2, 13.0);
                p.FootFL = Vec3.Lerp(p.FootFL, sendFL, e);
                p.FootFR = Vec3.Lerp(p.FootFR, braceFR, e * 0.85);
            }

            p.Happy = Math.Max(p.Happy, (0.82 + flourish * 0.14) * e);
            p.MouthOpen = Math.Max(p.MouthOpen, (0.42 + flourish * 0.24) * e);
            p.Blush = Math.Max(p.Blush, 0.94 * e);
            p.TopperOffset = new Vec3(p.TopperOffset.X, p.TopperOffset.Y + sendArc * 2.4 * e, p.TopperOffset.Z);
            p.TopperTiltX += -0.14 * flourish * e;
        }

        // Demo-friendly standalone PeerPing pose
        public static CapyPose PeerPing(double t, double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(t, false);
            double env = MathUtil.SmoothStep(0.0, 0.12, u) * (1.0 - MathUtil.SmoothStep(0.88, 1.0, u));
            ApplyPeerPingOverlay(ref p, t, env, true);
            p.WorkState = PetWorkState.PeerPing;
            p.FxTime = t;
            return p;
        }

        // Demo-friendly standalone PeerSend pose
        public static CapyPose PeerSend(double t, double u)
        {
            u = MathUtil.Clamp01(u);
            CapyPose p = Sit(t, false);
            double env = MathUtil.SmoothStep(0.0, 0.12, u) * (1.0 - MathUtil.SmoothStep(0.88, 1.0, u));
            ApplyPeerSendOverlay(ref p, t, env, true);
            p.WorkState = PetWorkState.PeerSend;
            p.FxTime = t;
            return p;
        }

        // Compatibility 6-arg overload: delegates to 7-arg sideways wall-peek with uprightMix = 0.0
        public static CapyPose EdgePeek(double t, PetWorkState workState, int swarmHelpers, double feedLevel, double hoverMix, bool dockOnLeft)
        {
            return EdgePeek(t, workState, swarmHelpers, feedLevel, hoverMix, dockOnLeft, 0.0);
        }

        // True 3D sideways wall-peek ("打横突头"): leans horizontally (~+/-80 deg) out from the screen edge,
        // and smoothly rotates upright onto its feet as uprightMix transitions 0.0 -> 1.0 during drag-out!
        public static CapyPose EdgePeek(double t, PetWorkState workState, int swarmHelpers, double feedLevel, double hoverMix, bool dockOnLeft, double uprightMix)
        {
            CapyPose p = Sit(t, false);
            double inwardSign = dockOnLeft ? 1.0 : -1.0;
            double hover = MathUtil.Clamp01(hoverMix);
            double feed = MathUtil.Clamp01(feedLevel);
            double upright = MathUtil.Clamp01(uprightMix);
            double sideMix = 1.0 - upright;
            double attention = Math.Max(hover, feed);

            // Frame3.Rotate(+roll) tilts local +Y (head) toward world -X (LEFT = inward on RIGHT wall)!
            // Frame3.Rotate(-roll) tilts local +Y (head) toward world +X (RIGHT = inward on LEFT wall)!
            double sideAngle = (dockOnLeft ? -1.40 : 1.40) * sideMix;

            p.EdgePeekMode = true;
            p.EdgeDockOnLeft = dockOnLeft;
            p.EdgePeekTiltRad = sideAngle;
            p.WorkState = workState;
            p.SwarmHelperCount = swarmHelpers > 0 ? swarmHelpers : 0;
            p.FeedLevel = feed;
            p.FxTime = t;

            // Smooth blend between horizontal sideways wall-peek and upright 3/4 seated pose
            double breathe = Math.Sin(t * 2.2);
            p.Roll = sideAngle + inwardSign * Math.Sin(t * 2.0) * 0.035 * sideMix;
            p.Yaw = inwardSign * MathUtil.Lerp(0.06, MathUtil.Lerp(0.62, 0.44, attention), upright);
            p.LookYaw = MathUtil.Lerp(inwardSign * (0.04 + Math.Sin(t * 1.7) * 0.04), -inwardSign * (0.14 + hover * 0.10), upright);
            p.LookPitch = MathUtil.Lerp(0.14 + hover * 0.08 + breathe * 0.03, 0.05 + hover * 0.10 + breathe * 0.03, upright);
            p.LookRoll = MathUtil.Lerp(inwardSign * (0.04 + hover * 0.08 + Math.Sin(t * 2.2) * 0.04), inwardSign * (-0.07 + Math.Sin(t * 2.2) * 0.04 + hover * 0.10), upright);
            p.GazeX = MathUtil.Lerp(Math.Sin(t * 1.4) * 0.14, inwardSign * (0.26 + hover * 0.28), upright);
            p.GazeY = MathUtil.Lerp(0.28 + hover * 0.22, 0.08 + hover * 0.14, upright);
            p.EyeOpen = MathUtil.Lerp(0.94, 1.0, attention);
            p.Blush = MathUtil.Lerp(0.86, 0.96, attention);
            p.EarPerk = 0.22 + hover * 0.48;
            p.EarWiggleL = Math.Sin(t * 2.6) * 0.18;
            p.EarWiggleR = -Math.Sin(t * 2.6 + 0.7) * 0.18;
            p.Squash = 0.95 + breathe * 0.024 + hover * 0.03;

            // Center the sideways head nicely vertically (Y ~ 0.56 of canvas) and frame head+paws at the wall rim
            p.Offset = new Vec3(
                inwardSign * (-2.0 * sideMix),
                12.5 * sideMix + hover * 1.8 * upright,
                0.0);

            // Position both tiny front paws right beside/under the chin gripping the vertical screen rim when sideways!
            Vec3 gripFL = new Vec3(12.5, 32.8 + breathe * 0.22, 15.6);
            Vec3 gripFR = new Vec3(-12.5, 32.8 + breathe * 0.22, 15.6);
            p.FootFL = Vec3.Lerp(p.FootFL, gripFL, sideMix);
            p.FootFR = Vec3.Lerp(p.FootFR, gripFR, sideMix);

            // Gentle upper-paw hello wave when hovered while idle
            if (workState == PetWorkState.None && hover > 0.15)
            {
                double greetWave = Math.Sin(t * 7.8) * 0.5 + 0.5;
                if (sideMix > 0.5)
                {
                    // On right edge (+roll), FootFL (+X) is upper paw; on left edge (-roll), FootFR (-X) is upper paw!
                    if (!dockOnLeft)
                    {
                        p.PawLiftL = hover * (0.45 + 0.45 * greetWave);
                        p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(14.8 + greetWave * 1.7, 34.5 + greetWave * 2.6, 16.8), hover * 0.85);
                    }
                    else
                    {
                        p.PawLiftR = hover * (0.45 + 0.45 * greetWave);
                        p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-14.8 - greetWave * 1.7, 34.5 + greetWave * 2.6, 16.8), hover * 0.85);
                    }
                }
                else if (dockOnLeft)
                {
                    p.PawLiftL = hover * (0.35 + 0.40 * greetWave);
                    p.FootFL = Vec3.Lerp(p.FootFL, new Vec3(12.2, 11.5 + greetWave * 3.8, 14.6), hover * 0.80);
                }
                else
                {
                    p.PawLiftR = hover * (0.35 + 0.40 * greetWave);
                    p.FootFR = Vec3.Lerp(p.FootFR, new Vec3(-12.2, 11.5 + greetWave * 3.8, 14.6), hover * 0.80);
                }
            }

            // Energetic live work-state motions while peeking from the screen edge
            switch (workState)
            {
                case PetWorkState.Typing:
                {
                    double tap = Math.Sin(t * 16.5);
                    double liftL = Math.Max(0.0, tap);
                    double liftR = Math.Max(0.0, -tap);
                    p.PawLiftL = 0.28 + liftL * 0.68;
                    p.PawLiftR = 0.28 + liftR * 0.68;
                    Vec3 upFL = new Vec3(9.6, 8.5 + liftL * 6.8, 15.6 + liftL * 2.0);
                    Vec3 upFR = new Vec3(-9.6, 8.5 + liftR * 6.8, 15.6 + liftR * 2.0);
                    Vec3 sideFL = new Vec3(9.4, 21.8 + liftL * 5.2, 15.8 + liftL * 2.2);
                    Vec3 sideFR = new Vec3(-9.4, 21.8 + liftR * 5.2, 15.8 + liftR * 2.2);
                    p.FootFL = Vec3.Lerp(upFL, sideFL, sideMix);
                    p.FootFR = Vec3.Lerp(upFR, sideFR, sideMix);
                    p.LookPitch = MathUtil.Lerp(-0.15, 0.04, sideMix) + Math.Sin(t * 8.2) * 0.07;
                    p.LookYaw += Math.Sin(t * 5.0) * 0.08;
                    p.GazeY = MathUtil.Lerp(-0.35, 0.18, sideMix);
                    p.EyeOpen = 0.96;
                    p.EarPerk = 0.44;
                    p.Squash = 0.94 + Math.Abs(tap) * 0.035;
                    p.TopperTiltX = Math.Sin(t * 8.2) * 0.14;
                    break;
                }
                case PetWorkState.Searching:
                {
                    double scan = Math.Sin(t * 2.8);
                    p.LookYaw = scan * 0.34 - inwardSign * 0.08 * upright;
                    p.LookPitch = 0.10 + Math.Cos(t * 2.1) * 0.10;
                    p.LookRoll += scan * 0.14;
                    p.GazeX = MathUtil.Clamp(scan * 0.90, -1.0, 1.0);
                    p.GazeY = MathUtil.Lerp(Math.Sin(t * 1.9) * 0.32, 0.26 + Math.Sin(t * 1.9) * 0.28, sideMix);
                    p.EarPerk = 0.74 + Math.Sin(t * 6.0) * 0.14;
                    p.EarWiggleL = Math.Sin(t * 7.2) * 0.45;
                    p.EarWiggleR = -Math.Sin(t * 7.2) * 0.45;
                    p.EyeOpen = 1.0;
                    p.PawLiftL = 0.22 + (scan > 0.0 ? scan * 0.35 : 0.0);
                    p.FootFL = Vec3.Lerp(
                        new Vec3(10.8, 7.8 + Math.Max(0.0, scan) * 5.2, 14.2),
                        new Vec3(11.6, 23.0 + Math.Max(0.0, scan) * 4.2, 14.8), sideMix);
                    break;
                }
                case PetWorkState.Waiting:
                {
                    double wave = Math.Sin(t * 9.5);
                    double bounce = Math.Abs(Math.Sin(t * 4.75));
                    if (sideMix > 0.5 && dockOnLeft)
                    {
                        p.PawLiftR = 0.72 + wave * 0.24;
                        p.FootFR = new Vec3(-13.8 - wave * 3.0, 26.8 + wave * 3.4, 15.0);
                    }
                    else
                    {
                        p.PawLiftL = 0.72 + wave * 0.24;
                        p.FootFL = Vec3.Lerp(
                            new Vec3(13.2 + wave * 3.0, 18.5 + wave * 3.2, 13.8),
                            new Vec3(13.8 + wave * 3.0, 26.8 + wave * 3.4, 15.0), sideMix);
                    }
                    p.EarWiggleL = Math.Sin(t * 11.0) * 0.85;
                    p.EarWiggleR = Math.Cos(t * 11.0) * 0.85;
                    p.EarPerk = 0.85;
                    p.LookRoll += inwardSign * 0.10 + wave * 0.08;
                    p.LookPitch = 0.16;
                    p.Offset.X += inwardSign * bounce * 2.4 * sideMix;
                    p.Offset.Y += bounce * 2.8 * upright;
                    p.EyeOpen = 1.0;
                    p.MouthOpen = 0.28 + bounce * 0.20;
                    p.Blush = 0.95;
                    break;
                }
                case PetWorkState.Done:
                {
                    double hop = Math.Abs(Math.Sin(t * 6.2));
                    p.Offset.X += inwardSign * hop * 4.2 * sideMix;
                    p.Offset.Y += hop * 5.8 * upright;
                    p.Squash = 0.93 + hop * 0.11;
                    p.PawLiftL = 0.55 + hop * 0.40;
                    p.PawLiftR = 0.55 + hop * 0.40;
                    p.FootFL = Vec3.Lerp(
                        new Vec3(12.6, 14.5 + hop * 5.5, 14.0),
                        new Vec3(13.2, 24.5 + hop * 4.5, 15.0), sideMix);
                    p.FootFR = Vec3.Lerp(
                        new Vec3(-12.6, 14.5 + hop * 5.5, 14.0),
                        new Vec3(-13.2, 24.5 + hop * 4.5, 15.0), sideMix);
                    p.Happy = 0.95;
                    p.EyeOpen = 0.20;
                    p.MouthOpen = 0.45 + hop * 0.25;
                    p.Blush = 0.98;
                    p.HeartLevel = 0.88;
                    p.TopperOffset = new Vec3(inwardSign * hop * 3.5 * sideMix, hop * 4.5 * upright, 0);
                    break;
                }
                case PetWorkState.PeerPing:
                {
                    double wave = Math.Sin(t * 11.5);
                    double waveUp = wave * 0.5 + 0.5;
                    double bob = Math.Abs(Math.Sin(t * 4.2));
                    double tilt = Math.Sin(t * 4.2);

                    // Lean noticeably further out from the screen wall + lively excited bob!
                    p.Offset.X += inwardSign * (4.8 + bob * 3.4) * sideMix;
                    p.Offset.Y += Math.Sin(t * 8.4) * 1.6 * sideMix + bob * 4.2 * upright;
                    p.Squash = 0.94 + bob * 0.085;
                    p.Roll += tilt * 0.055;
                    p.LookRoll += inwardSign * 0.14 + tilt * 0.12;
                    p.LookPitch = 0.18 + bob * 0.05;
                    p.LookYaw += tilt * 0.10;
                    p.GazeX = MathUtil.Clamp(tilt * 0.28, -1.0, 1.0);
                    p.GazeY = MathUtil.Lerp(0.24, 0.34, sideMix);

                    // Active upper-paw wave clearly popping past the sideways silhouette (right wall -> FootFL, left wall -> FootFR)
                    if (sideMix > 0.5 && dockOnLeft)
                    {
                        p.PawLiftR = 0.58 + waveUp * 0.42;
                        p.PawLiftL = 0.18 + bob * 0.14;
                        p.FootFR = new Vec3(-19.4 - wave * 3.4, 29.8 + waveUp * 4.6, 16.0);
                    }
                    else
                    {
                        p.PawLiftL = 0.58 + waveUp * 0.42;
                        p.PawLiftR = 0.18 + bob * 0.14;
                        p.FootFL = Vec3.Lerp(
                            new Vec3(18.6 + wave * 3.8, 25.0 + waveUp * 4.4, 15.2),
                            new Vec3(19.4 + wave * 3.4, 29.8 + waveUp * 4.6, 16.0), sideMix);
                    }

                    p.EarPerk = 0.90 + Math.Sin(t * 9.0) * 0.10;
                    p.EarWiggleL = Math.Sin(t * 12.5) * 0.95;
                    p.EarWiggleR = -Math.Sin(t * 12.5) * 0.95;
                    p.EyeOpen = 1.0;
                    p.Happy = 0.0;
                    p.SparkleLevel = 0.92;
                    p.MouthOpen = 0.36 + bob * 0.22;
                    p.Blush = 0.98;
                    p.TopperOffset = new Vec3(inwardSign * bob * 2.4 * sideMix, bob * 2.8 * upright, 0);
                    p.TopperTiltZ = -tilt * 0.18;
                    break;
                }
                case PetWorkState.PeerSend:
                {
                    double cyc = MathUtil.Frac(t * 0.78 + 0.38);
                    double sendArc = Math.Sin(cyc * Math.PI);
                    double flourish = MathUtil.SmoothStep(0.06, 0.30, cyc) * (1.0 - MathUtil.SmoothStep(0.80, 1.0, cyc));
                    double sway = Math.Sin(t * 5.2);

                    p.Offset.X += inwardSign * (3.6 + flourish * 3.2) * sideMix;
                    p.Offset.Y += sendArc * 3.4 * upright + Math.Sin(cyc * Math.PI) * 1.1 * sideMix;
                    p.Squash = 0.95 + sendArc * 0.07;
                    p.Pitch += -0.06 * flourish * upright;
                    p.Roll += (-inwardSign * 0.06 * flourish + sway * 0.035);
                    p.LookRoll += -inwardSign * 0.09 * flourish + sway * 0.04;
                    p.LookPitch = 0.16 + flourish * 0.10;
                    p.LookYaw += inwardSign * 0.10 * flourish;

                    // Cheerful forward sending-paw flourish on leading upper paw
                    if (sideMix > 0.5 && dockOnLeft)
                    {
                        p.PawLiftR = 0.42 + flourish * 0.56;
                        p.PawLiftL = 0.20 + sendArc * 0.18;
                        p.FootFR = new Vec3(-17.8 - flourish * 4.4, 27.6 + flourish * 5.6, 16.8 + flourish * 4.6);
                    }
                    else
                    {
                        p.PawLiftL = 0.42 + flourish * 0.56;
                        p.PawLiftR = 0.20 + sendArc * 0.18;
                        p.FootFL = Vec3.Lerp(
                            new Vec3(15.4 + flourish * 4.6, 18.2 + flourish * 8.4, 16.4 + flourish * 5.4),
                            new Vec3(17.8 + flourish * 4.4, 27.6 + flourish * 5.6, 16.8 + flourish * 4.6), sideMix);
                    }

                    p.EarPerk = 0.70 + flourish * 0.22;
                    p.EarWiggleL = flourish * 0.48;
                    p.EarWiggleR = -flourish * 0.36;
                    p.Happy = 0.86 + flourish * 0.10;
                    p.EyeOpen = 0.22;
                    p.MouthOpen = 0.42 + flourish * 0.24;
                    p.Blush = 0.95;
                    p.TopperOffset = new Vec3(inwardSign * sendArc * 2.0 * sideMix, sendArc * 2.4 * upright, 0);
                    p.TopperTiltX = -0.14 * flourish;
                    break;
                }
            }

            // Wide-open hungry welcoming mouth + open catching paws when dragging a file over!
            if (feed > 0.2)
            {
                double fMix = MathUtil.SmoothStep(0.2, 1.0, feed);
                double nomBob = Math.Sin(t * 9.0) * 0.5 + 0.5;
                p.Yaw = inwardSign * MathUtil.Lerp(Math.Abs(p.Yaw), MathUtil.Lerp(0.08, 0.34, upright), fMix);
                p.LookYaw = MathUtil.Lerp(p.LookYaw, -inwardSign * 0.12 * upright, fMix);
                p.LookPitch = MathUtil.Lerp(p.LookPitch, 0.24 + nomBob * 0.06, fMix);
                p.LookRoll = MathUtil.Lerp(p.LookRoll, inwardSign * 0.08, fMix);
                p.EyeOpen = 1.0;
                p.Happy = Math.Min(p.Happy, 0.35 * (1.0 - fMix));
                p.MouthOpen = MathUtil.Lerp(p.MouthOpen, 0.78 + 0.22 * nomBob, fMix);
                p.Blush = Math.Max(p.Blush, 0.96);
                p.EarPerk = Math.Max(p.EarPerk, 0.90);
                p.Offset.X += inwardSign * fMix * (3.2 + nomBob * 2.2) * sideMix;
                p.Offset.Y += fMix * (2.5 + nomBob * 2.5) * upright;
                p.Squash = MathUtil.Lerp(p.Squash, 1.04 + nomBob * 0.04, fMix);
                p.PawLiftL = Math.Max(p.PawLiftL, 0.72 * fMix);
                p.PawLiftR = Math.Max(p.PawLiftR, 0.72 * fMix);
                Vec3 feedFL = Vec3.Lerp(new Vec3(14.0, 15.5 + nomBob * 2.5, 15.0), new Vec3(14.2, 25.0 + nomBob * 2.5, 16.0), sideMix);
                Vec3 feedFR = Vec3.Lerp(new Vec3(-14.0, 15.5 + nomBob * 2.5, 15.0), new Vec3(-14.2, 25.0 + nomBob * 2.5, 16.0), sideMix);
                p.FootFL = Vec3.Lerp(p.FootFL, feedFL, fMix);
                p.FootFR = Vec3.Lerp(p.FootFR, feedFR, fMix);
            }

            // 窗口和腰背留在屏幕外。耳朵先竖起，头伸出后稍微歪一歪，拖离边缘时平滑回正。
            double look = MathUtil.SmoothStep(.05, .92, attention);
            double lean = MathUtil.SmoothStep(.30, 1, attention);
            double stretch = (look + .075 * Math.Sin(Math.PI * attention)) * sideMix;
            p.EdgeReach = (11.4 * stretch + (workState == PetWorkState.None ? 0 : 2.6 * (1 - look) * sideMix));
            p.LookRoll += inwardSign * (0.30 * lean + 0.035 * Math.Sin(t * 3.1) * look) * sideMix;
            p.LookPitch -= .115 * stretch;
            p.EarPerk += .18 * Math.Sin(Math.PI * attention) * sideMix;
            p.TopperTiltX += inwardSign * .13 * Math.Sin(Math.PI * attention) * sideMix;

            return p;
        }
    }
}
