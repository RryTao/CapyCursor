using System;

namespace CapyCursor
{
    internal struct Vec3
    {
        public double X, Y, Z;

        public Vec3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 UnitX = new Vec3(1, 0, 0);
        public static readonly Vec3 UnitY = new Vec3(0, 1, 0);
        public static readonly Vec3 UnitZ = new Vec3(0, 0, 1);

        public double LengthSq
        {
            get { return X * X + Y * Y + Z * Z; }
        }

        public double Length
        {
            get { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static Vec3 operator *(Vec3 a, double s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator *(double s, Vec3 a) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator /(Vec3 a, double s) { double inv = 1.0 / s; return new Vec3(a.X * inv, a.Y * inv, a.Z * inv); }
        public double Dot(Vec3 b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public Vec3 Cross(Vec3 b) { return new Vec3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }

        public Vec3 Normalized(Vec3 fallback)
        {
            double lenSq = X * X + Y * Y + Z * Z;
            if (lenSq < 1e-16) return fallback;
            double inv = 1.0 / Math.Sqrt(lenSq);
            return new Vec3(X * inv, Y * inv, Z * inv);
        }

        public Vec3 Reject(Vec3 unitAxis)
        {
            double d = X * unitAxis.X + Y * unitAxis.Y + Z * unitAxis.Z;
            return new Vec3(X - unitAxis.X * d, Y - unitAxis.Y * d, Z - unitAxis.Z * d);
        }

        public static Vec3 Lerp(Vec3 a, Vec3 b, double t)
        {
            return new Vec3(
                a.X + (b.X - a.X) * t,
                a.Y + (b.Y - a.Y) * t,
                a.Z + (b.Z - a.Z) * t);
        }
    }

    internal struct Frame3
    {
        public Vec3 Right;
        public Vec3 Up;
        public Vec3 Forward;

        // Slightly elevated 3/4 desktop camera so the pet's chubby back,
        // snout, and balanced head topper are all clearly visible.
        public static readonly Frame3 Camera = BuildCamera(0.42);

        public Frame3(Vec3 right, Vec3 up, Vec3 forward)
        {
            Right = right;
            Up = up;
            Forward = forward;
        }

        static Frame3 BuildCamera(double tiltRadians)
        {
            double c = Math.Cos(tiltRadians);
            double s = Math.Sin(tiltRadians);
            return new Frame3(
                new Vec3(1, 0, 0),
                new Vec3(0, -c, s),
                new Vec3(0, s, c));
        }

        public Vec3 ToWorld(Vec3 local)
        {
            return new Vec3(
                Right.X * local.X + Up.X * local.Y + Forward.X * local.Z,
                Right.Y * local.X + Up.Y * local.Y + Forward.Y * local.Z,
                Right.Z * local.X + Up.Z * local.Y + Forward.Z * local.Z);
        }

        public Vec3 ToWorld(double x, double y, double z)
        {
            return new Vec3(
                Right.X * x + Up.X * y + Forward.X * z,
                Right.Y * x + Up.Y * y + Forward.Y * z,
                Right.Z * x + Up.Z * y + Forward.Z * z);
        }

        public Vec3 ToLocal(Vec3 world)
        {
            return new Vec3(
                world.X * Right.X + world.Y * Right.Y + world.Z * Right.Z,
                world.X * Up.X + world.Y * Up.Y + world.Z * Up.Z,
                world.X * Forward.X + world.Y * Forward.Y + world.Z * Forward.Z);
        }

        public Frame3 Rotate(double yaw, double pitch, double roll)
        {
            Vec3 r = Right;
            Vec3 u = Up;
            Vec3 f = Forward;

            if (yaw != 0.0)
            {
                double cy = Math.Cos(yaw), sy = Math.Sin(yaw);
                Vec3 r1 = new Vec3(r.X * cy - f.X * sy, r.Y * cy - f.Y * sy, r.Z * cy - f.Z * sy);
                f = new Vec3(r.X * sy + f.X * cy, r.Y * sy + f.Y * cy, r.Z * sy + f.Z * cy);
                r = r1;
            }
            if (pitch != 0.0)
            {
                double cp = Math.Cos(pitch), sp = Math.Sin(pitch);
                Vec3 u2 = new Vec3(u.X * cp - f.X * sp, u.Y * cp - f.Y * sp, u.Z * cp - f.Z * sp);
                f = new Vec3(u.X * sp + f.X * cp, u.Y * sp + f.Y * cp, u.Z * sp + f.Z * cp);
                u = u2;
            }
            if (roll != 0.0)
            {
                double cr = Math.Cos(roll), sr = Math.Sin(roll);
                Vec3 r3 = new Vec3(r.X * cr + u.X * sr, r.Y * cr + u.Y * sr, r.Z * cr + u.Z * sr);
                u = new Vec3(u.X * cr - r.X * sr, u.Y * cr - r.Y * sr, u.Z * cr - r.Z * sr);
                r = r3;
            }

            return new Frame3(r, u, f);
        }
    }

    internal static class MathUtil
    {
        public const double TwoPi = Math.PI * 2.0;

        public static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static double Clamp01(double v) { return v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v); }
        public static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        public static double DampFactor(double speed, double dt) { return dt <= 0.0 ? 0.0 : 1.0 - Math.Exp(-speed * dt); }
        public static double LerpAngle(double a, double b, double t) { return WrapAngle(a + WrapAngle(b - a) * t); }
        public static double Frac(double x) { return x - Math.Floor(x); }
        public static int Rgb(int hex) { return unchecked((int)0xFF000000) | (hex & 0xFFFFFF); }

        public static double SmoothStep(double edge0, double edge1, double x)
        {
            double span = edge1 - edge0;
            if (span > -1e-9 && span < 1e-9) return x >= edge1 ? 1.0 : 0.0;
            double t = (x - edge0) / span;
            if (t <= 0.0) return 0.0;
            if (t >= 1.0) return 1.0;
            return t * t * (3.0 - 2.0 * t);
        }

        // Division-free SmoothStep for hot pixel loops where invSpan = 1.0 / (edge1 - edge0) is constant.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public static double SmoothStepInv(double edge0, double invSpan, double x)
        {
            double t = (x - edge0) * invSpan;
            if (t <= 0.0) return 0.0;
            if (t >= 1.0) return 1.0;
            return t * t * (3.0 - 2.0 * t);
        }

        public static double WrapAngle(double angle)
        {
            if (angle >= -Math.PI && angle <= Math.PI) return angle;
            while (angle > Math.PI) angle -= TwoPi;
            while (angle < -Math.PI) angle += TwoPi;
            return angle;
        }

        // Bit-exact division-free SWAR ARGB blend (matches (v + 127) / 255 for all 0..255 inputs).
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public static int BlendArgb(int c0, int c1, double t)
        {
            if (t <= 0.0) return unchecked((int)0xFF000000) | c0;
            if (t >= 1.0) return unchecked((int)0xFF000000) | c1;
            uint uw = (uint)(int)(t * 255.0 + 0.5);
            uint iw = 255u - uw;
            uint rb = (uint)(c0 & 0x00FF00FF) * iw + (uint)(c1 & 0x00FF00FF) * uw + 0x00800080u;
            rb = ((rb + ((rb >> 8) & 0x00FF00FFu)) >> 8) & 0x00FF00FFu;
            uint gg = (uint)((c0 >> 8) & 255) * iw + (uint)((c1 >> 8) & 255) * uw + 128u;
            gg = (gg + (gg >> 8)) & 0xFF00u;
            return unchecked((int)(0xFF000000u | rb | gg));
        }

        public static int BlendArgbW(int c0, int c1, int w)
        {
            uint uw = (uint)w;
            uint iw = 255u - uw;
            uint rb = (uint)(c0 & 0x00FF00FF) * iw + (uint)(c1 & 0x00FF00FF) * uw + 0x00800080u;
            rb = ((rb + ((rb >> 8) & 0x00FF00FFu)) >> 8) & 0x00FF00FFu;
            uint gg = (uint)((c0 >> 8) & 255) * iw + (uint)((c1 >> 8) & 255) * uw + 128u;
            gg = (gg + (gg >> 8)) & 0xFF00u;
            return unchecked((int)(0xFF000000u | rb | gg));
        }
    }
}
