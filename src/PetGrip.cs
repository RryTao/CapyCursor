using System;

namespace CapyCursor
{
    // 每只宠物各自保存提起、惯性和落地进度，反复拖动时从当前姿态接着过渡。
    internal struct PetGrip
    {
        double ready, lift, lean, wave, landing, held;
        bool wasHeld;
        public bool Active { get { return ready > 0 || lift > 0 || landing > 0; } }
        public bool Moving { get { return (ready > 0 && ready < 1) || lift > 0 || landing > 0; } }
        public double Ready { get { return ready; } }
        public double Lift { get { return lift; } }

        public bool Step(double elapsed, bool prepare, bool grabbing, double moveX)
        {
            if (!prepare && !grabbing && !Active) return false;
            double dt = MathUtil.Clamp(elapsed, 0.001, 0.05);
            ready = MathUtil.Clamp01(ready + dt * (prepare ? 8.5 : -7.5));
            if (grabbing)
            {
                held += dt;
                wave += dt * (22.0 + 3.3 * Math.Cos(held * 6.1));
                landing = 0;
            }
            else
            {
                if (wasHeld && lift > 0.18) landing = 1;
                held = 0;
                landing = Math.Max(0, landing - dt * 2.8);
            }
            wasHeld = grabbing;
            lift = MathUtil.Clamp01(lift + dt * (grabbing ? 7.1 : -8.2));
            double goal = grabbing ? MathUtil.Clamp(moveX / (dt * 1650.0), -1, 1) : 0;
            lean += (goal - lean) * MathUtil.DampFactor(10.0, dt);
            if (lift == 0) { wave = 0; lean = 0; }
            return Moving;
        }

        public void Land()
        {
            this = new PetGrip();
            landing = 0.72;
        }

        public void Apply(ref CapyPose pose, double t)
        {
            if (!Active) return;
            double up = MathUtil.SmoothStep(0, 1, lift);
            double notice = MathUtil.SmoothStep(0, 1, ready) * (1 - up);
            double rebound = landing * Math.Sin((1 - landing) * 11.0 - 1.8) * (1 - up);
            pose.Squash *= 1 - 0.085 * notice - 0.14 * rebound;
            pose.EarPerk += notice * 0.60;
            pose.EyeOpen = MathUtil.Lerp(pose.EyeOpen, 1, notice);
            pose.LookPitch += 0.17 * notice;
            pose.LookRoll += 0.105 * notice;
            pose.Offset.Y += Math.Max(0, -rebound * 3.2);
            if (up <= 0) return;

            CapyPose kid = CapyMoves.Idle(t);
            double kick = Math.Sin(wave), tilt = Math.Cos(wave * 0.49);
            kid.FxTime = t;
            kid.Offset.Y = 13.0 + 1.25 * Math.Cos(wave * 1.1);
            kid.Offset.X = -4.0 * lean;
            kid.Yaw = 0.36 + 0.20 * tilt - 0.18 * lean;
            kid.Pitch = 0.15;
            kid.Roll = 0.16 * tilt + 0.24 * lean;
            kid.Squash = 1.055 + 0.028 * kick;
            kid.ChestRoll = 0.055 * kick;
            kid.HipRoll = -0.095 * tilt;
            kid.LookRoll = -kid.Roll * 0.62;
            kid.LookPitch = 0.18;
            kid.GazeY = 0.56;
            kid.EyeOpen = 1.0;
            kid.Happy = 0;
            kid.Blush = 1.0;
            kid.MouthOpen = 0.64 + kick * 0.20;
            kid.EarPerk = 0.68;
            kid.EarWiggleL = 0.55 * kick;
            kid.EarWiggleR = -0.52 * Math.Sin(wave + 0.45);
            kid.TopperTiltX = 0.21 * kick;
            kid.TopperTiltZ = -kid.Roll * 0.9;
            kid.TopperOffset.Y = Math.Max(0, 2.1 * kick);
            kid.PawLiftL = 0.5 + 0.5 * kick;
            kid.PawLiftR = 1.0 - kid.PawLiftL;
            for (int i = 0; i < 4; i++)
            {
                double side = i % 2 == 0 ? 1 : -1;
                double phase = wave + (i >= 2 ? 2.40 : 0) + (side < 0 ? Math.PI : 0);
                double reach = 0.5 + Math.Sin(phase) * 0.5;
                Vec3 paw = kid.GetFoot(i);
                paw.X += side * (2.2 + 3.4 * reach);
                paw.Y += (i < 2 ? 11.5 : 6.0) * reach - 2.6;
                paw.Z += (i < 2 ? 4.8 : 0.4) + Math.Cos(phase) * 4.2;
                kid.SetFoot(i, paw);
            }
            kid.CarryLevel = 1;
            pose = CapyPose.Lerp(pose, kid, up);
        }
    }
}
