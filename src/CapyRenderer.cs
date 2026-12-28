using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.CompilerServices;

namespace CapyCursor
{
    // High-speed, zero-allocation Japanese picture-book cel-shaded Dual-Engine Pet Renderer:
    //   Engine 1: Real-time 3D articulated ellipsoid/sphere renderer (all 11 species, 7 patterns, 15 toppers).
    //   Engine 2: Lively 2.5D animated sprite renderer for AI-painted & user-imported cutout pets.
    // Supports zero-copy Win32 DIBSection rendering (DesktopPet) and standalone Bitmap rendering (Studio/EdgeDock).
    internal sealed class CapyRenderer : IDisposable
    {
        public const double CanvasWidthUnits = 148.0;
        public const double CanvasHeightUnits = 148.0;
        public const double OriginXUnits = 74.0;
        public const double OriginYUnits = 112.0;

        const byte PartNone = 0, PartTorso = 1, PartHead = 2, PartSnout = 3;
        const byte PartEarL = 4, PartEarR = 5;
        const byte PartLegFL = 6, PartLegFR = 7, PartLegBL = 8, PartLegBR = 9;
        const byte PartPawFL = 10, PartPawFR = 11, PartPawBL = 12, PartPawBR = 13;
        const byte PartTopper = 14, PartTopperSub = 15, PartTopperLeaf = 16;
        const byte PartMelon = 17, PartTail = 18, PartBeak = 19, PartFlipperL = 20, PartFlipperR = 21;
        const byte PartOutline = 250;

        const uint FuseHeadMask = (1u << PartTorso) | (1u << PartSnout);
        const uint FuseSnoutMask = (1u << PartHead);
        const uint FuseLegMask = (1u << PartTorso);

        static readonly int[] TorsoOrderFwd = { 7, 0, 4, 2, 6, 1, 3, 5 };
        static readonly int[] TorsoOrderBack = { 0, 7, 3, 5, 1, 6, 4, 2 };

        struct ShadeCtx
        {
            public PetSpecies Species;
            public TopperKind Topper;
            public int TorsoPatMode; // 0=none, 1=Pudding, 2=Tabby, 3=Calico, 4=BeeStripe
            public int HeadPatMode;  // 0=none, 1=Penguin, 2=ShibaMask, 3=Bear, 4=Pudding, 5=Tabby, 6=Calico
            public int BodyBase, BodyBelly, BodyHi, BodyLo, SnoutPad, EarInner;
            public int PawCol, PadCol, EyeCol, BlushCol, BlushTickCol, InkCol, AccentCol;
            public int PandaDark, StripeCol, CaramelCap, CaramelHi, CaramelLo;
            public int TopMain, TopSub, TopLeaf, TopHi, TopLo;
            public int GlintCol, Glint2Col, PandaLineCol, NoseCol, MouthInnerCol, MouthRimCol;
            public bool HasSnoutPad;

            public double Aa, EyeOpen, Happy, Blush, MouthOpen, CarryLevel, GazeX, GazeY, MelonSpin, StarEye;
            public double Eager, EyeArea, GlintOffset;
            public double EyeOffX, EyeRy, InvEyeRx2, InvEyeRy2, EyeMinR, EyeMaxNormSq, EyeCovInv;
            public double G1Max, G1MaxSq, G1Inv, G2Max, G2MaxSq, G2Inv;
            public double HappyArcInv, ClosedArcInv, BlushScale;
            public double InvMrx2, InvMry2, MouthCenterY, MouthEdge0, MouthMaxSq, MouthInv;
            public double NoseOffY, InvNoseRx, InvNoseRy, NoseEdge0, NoseMaxSq, NoseInv;
            public double StemEdge0, StemInv, SmileEdge0, SmileInv, WhiskEdge0, WhiskInv;
            public double InvTailLen;
            public double Wy, BdyX, BdyY, BdyZ, HdyX, HdyY, HdyZ;
        }

        int width, height;
        float unitScale;
        float[] depthBuf;
        byte[] partBuf;
        int rasterCapacity;
        Bitmap lastBitmapTarget;
        short[] rowMinX, rowMaxX, prevRowMinX, prevRowMaxX;
        Bitmap outputBmp;

        int prevMinX, prevMaxX, prevMinY, prevMaxY;
        int curMinX, curMaxX, curMinY, curMaxY;
        bool fullDirty, lastRenderedSprite, lastTargetDirect;
        IntPtr lastDibBits;

        string cachedSpritePath;
        Bitmap cachedSpriteBmp;

        Vec3 worldCenter, worldHips, worldChest, worldHead, worldSnout;
        Vec3 worldEarL, worldEarR, worldCrown, worldTopper, worldMelon;
        Vec3 worldTailBase, worldTailTip, worldTailDir;
        double tailLength = 10.0;
        readonly Vec3[] mounts = new Vec3[4];
        readonly Vec3[] knees = new Vec3[4];
        readonly Vec3[] paws = new Vec3[4];
        Frame3 bodyFrame, headFrame, topperFrame, earFrameL, earFrameR;
        double squish, wide;
        Vec3 spineRight;
        ShadeCtx sctx;

        // Cached zero-allocation GDI+ overlay primitives (round caps/joins set once in ctor)
        readonly Font bubbleFont = UiFonts.Medium(11f);
        string measuredBubble;
        float bubbleTextWidth;
        readonly Font zzzFont = UiFonts.Keycap(12f);
        readonly SolidBrush reusableBrush = new SolidBrush(Color.White);
        readonly Pen reusablePen = new Pen(Color.White, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        readonly GraphicsPath reusablePath = new GraphicsPath();
        readonly StringFormat centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };

        public int PixelWidth { get { return width; } }
        public int PixelHeight { get { return height; } }

        public CapyRenderer(int pixelSize) { Resize(pixelSize); }

        // 300% 系统缩放下，最大桌宠约为 637 像素。绘制和窗口缓冲区须严格同宽。
        internal static int ClampPixelSize(int pixelSize) { return Math.Max(64, Math.Min(640, pixelSize)); }

        public void Resize(int pixelSize)
        {
            pixelSize = ClampPixelSize(pixelSize);
            if (pixelSize == width) return;

            int previousWidth = width;
            width = pixelSize;
            height = pixelSize;
            unitScale = (float)(pixelSize / CanvasWidthUnits);

            // 连续微调复用深度和部位数组。只为小步放大预留少量空间，明显缩小即回收。
            // fullDirty 使下一帧先清空实际尺寸的区域，窗口位图始终按精确像素重建。
            int count = width * height;
            if (depthBuf == null || depthBuf.Length < count || depthBuf.Length > count + count / 4)
            {
                int side = previousWidth > 0 && width > previousWidth && width - previousWidth <= 8
                    ? ClampPixelSize(width + width / 16) : width;
                rasterCapacity = side * side;
                depthBuf = null;
                partBuf = null;
            }
            lastBitmapTarget = null;
            rowMinX = new short[height];
            rowMaxX = new short[height];
            prevRowMinX = new short[height];
            prevRowMaxX = new short[height];
            short emptyMin = (short)width;
            for (int y = 0; y < height; y++)
            {
                rowMinX[y] = prevRowMinX[y] = emptyMin;
                rowMaxX[y] = prevRowMaxX[y] = -1;
            }
            if (outputBmp != null) { outputBmp.Dispose(); outputBmp = null; }
            prevMinX = 0; prevMaxX = -1; prevMinY = 0; prevMaxY = -1;
            fullDirty = true;
        }

        unsafe void RenderModel(int* pixels, ref CapyPose pose, PetSpec spec)
        {
            // 纯贴图造型用不到深度和部位缓冲。第一次绘制三维造型时再申请。
            if (depthBuf == null)
            {
                depthBuf = new float[rasterCapacity];
                partBuf = new byte[rasterCapacity];
            }
            ClearDirtyRaw(pixels);
            SolveSkeleton(pose, spec);
            RasterizeScene(pose, spec);
            ShadeCelPixelsRaw(pixels, pose, spec);
            DrawSmoothHandDrawnInkRaw(pixels, spec);
            DrawGroundAndOnsenRippleRaw(pixels, pose);
        }

        public unsafe void RenderDirect(IntPtr dibBits, Graphics dibGraphics, CapyPose pose, PetSpec spec)
        {
            if (spec == null) spec = PetSpec.BuiltIn[0];
            int* dst = (int*)dibBits;

            if (spec.IsSpritePet)
            {
                // 桌面和预览各自只画一只宠物。换成贴图时放开原有 3D 缓冲。
                depthBuf = null;
                partBuf = null;
                dibGraphics.Clear(Color.Transparent);
                SolveMinimalAnchorsForSprite(pose);
                DrawSpritePetOnGraphics(dibGraphics, pose, spec);
                DrawOverlays(dibGraphics, pose);
                dibGraphics.Flush();
                InvalidateFullSurface();
                lastRenderedSprite = true;
                return;
            }

            if (lastRenderedSprite || !lastTargetDirect || lastDibBits != dibBits)
            {
                ReleaseSprite();
                InvalidateFullSurface();
                lastRenderedSprite = false;
                lastTargetDirect = true;
                lastDibBits = dibBits;
                lastBitmapTarget = null;
            }

            RenderModel(dst, ref pose, spec);
            if (DrawOverlays(dibGraphics, pose))
            {
                dibGraphics.Flush();
                InvalidateFullSurface();
            }
        }

        public Bitmap Render(CapyPose pose, PetSpec spec)
        {
            if (outputBmp == null) outputBmp = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            RenderInto(outputBmp, pose, spec);
            return outputBmp;
        }

        // 只写入调用方持有的等尺寸预乘位图。边缘多个槽位共用绘制器，换目标时需整张清空。
        internal unsafe void RenderInto(Bitmap target, CapyPose pose, PetSpec spec)
        {
            if (spec == null) spec = PetSpec.BuiltIn[0];
            if (spec.IsSpritePet)
            {
                SolveMinimalAnchorsForSprite(pose);
                using (Graphics g = Graphics.FromImage(target))
                {
                    g.Clear(Color.Transparent);
                    DrawSpritePetOnGraphics(g, pose, spec);
                    DrawOverlays(g, pose);
                }
                lastRenderedSprite = true;
                InvalidateFullSurface();
                return;
            }

            if (lastRenderedSprite || lastBitmapTarget != target)
            {
                InvalidateFullSurface();
                lastRenderedSprite = false;
                lastTargetDirect = false;
                lastDibBits = IntPtr.Zero;
                lastBitmapTarget = target;
            }

            BitmapData data = target.LockBits(new Rectangle(0, 0, width, height),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                if (data.Stride != width * 4 || data.Scan0 == IntPtr.Zero)
                    throw new ArgumentException("Unexpected bitmap stride", "target");
                RenderModel((int*)data.Scan0, ref pose, spec);
            }
            finally { target.UnlockBits(data); }
            if (HasActiveOverlays(pose))
            {
                InvalidateFullSurface();
                using (Graphics g = Graphics.FromImage(target)) DrawOverlays(g, pose);
            }
        }

        public PointF ProjectPointToPixel(Vec3 worldPos)
        {
            return new PointF((float)((worldPos.X + OriginXUnits) * unitScale), (float)((worldPos.Y + OriginYUnits) * unitScale));
        }

        public void InvalidateFullSurface()
        {
            fullDirty = true;
            prevMinX = 0; prevMaxX = width - 1;
            prevMinY = 0; prevMaxY = height - 1;
        }

        void ReleaseSprite()
        {
            if (cachedSpriteBmp != null) cachedSpriteBmp.Dispose();
            cachedSpriteBmp = null;
            cachedSpritePath = null;
        }

        Bitmap EnsureSpriteLoaded(string path)
        {
            if (string.IsNullOrEmpty(path)) { ReleaseSprite(); return null; }
            if (cachedSpriteBmp != null && string.Equals(cachedSpritePath, path, StringComparison.OrdinalIgnoreCase))
                return cachedSpriteBmp;

            ReleaseSprite();
            cachedSpritePath = path;
            try
            {
                if (!File.Exists(path)) return null;
                using (Image img = Image.FromFile(path))
                {
                    cachedSpriteBmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppPArgb);
                    using (Graphics g = Graphics.FromImage(cachedSpriteBmp)) g.DrawImage(img, 0, 0, img.Width, img.Height);
                }
            }
            catch { ReleaseSprite(); }
            return cachedSpriteBmp;
        }

        void SolveMinimalAnchorsForSprite(CapyPose pose)
        {
            bodyFrame = Frame3.Camera.Rotate(pose.Yaw, pose.Pitch, pose.Roll);
            headFrame = bodyFrame.Rotate(pose.LookYaw, pose.LookPitch, pose.LookRoll);
            double hop = pose.Offset.Y;
            double faceSign = SpriteFacesLeft(pose) ? -1.0 : 1.0;

            if (pose.EdgePeekMode && Math.Abs(pose.EdgePeekTiltRad) > 0.05)
            {
                // Rotate head/crown/paws anchors cleanly around sprite pivot so upright overlays track sideways peek!
                double pivotY = 26.0 + hop;
                double rad = pose.EdgePeekTiltRad; // +rad tilts head LEFT (-X), -rad tilts head RIGHT (+X)
                double sr = Math.Sin(rad), cr = Math.Cos(rad);
                double ox = pose.Offset.X;
                worldCenter = Frame3.Camera.ToWorld(ox, pivotY, 0);
                worldHips = Frame3.Camera.ToWorld(ox + sr * 8.0, pivotY - cr * 8.0, -6.0);
                worldHead = Frame3.Camera.ToWorld(ox - sr * 17.5, pivotY + cr * 17.5, 0);
                worldCrown = Frame3.Camera.ToWorld(ox - sr * 31.0, pivotY + cr * 31.0, 0);
                worldTopper = worldCrown + Frame3.Camera.ToWorld(pose.TopperOffset);
                paws[0] = Frame3.Camera.ToWorld(ox - sr * 7.0 + cr * 9.0, pivotY + cr * 7.0 + sr * 9.0, 10.0);
                paws[1] = Frame3.Camera.ToWorld(ox - sr * 7.0 - cr * 9.0, pivotY + cr * 7.0 - sr * 9.0, 10.0);
                return;
            }

            worldCenter = Frame3.Camera.ToWorld(pose.Offset.X, 22.0 + hop, 0);
            worldHips = Frame3.Camera.ToWorld(pose.Offset.X, 16.0 + hop, -8.0);
            worldHead = Frame3.Camera.ToWorld(pose.Offset.X, 38.0 + hop, 0);
            worldCrown = Frame3.Camera.ToWorld(pose.Offset.X, 56.0 + hop, 0);
            worldTopper = worldCrown + Frame3.Camera.ToWorld(pose.TopperOffset);
            paws[0] = Frame3.Camera.ToWorld(pose.Offset.X + faceSign * 14.0, 9.0 + hop, 10.0);
            paws[1] = Frame3.Camera.ToWorld(pose.Offset.X + faceSign * 4.0, 9.0 + hop, 10.0);
        }

        static bool SpriteFacesLeft(CapyPose pose)
        {
            if (pose.Eager > .27 && Math.Abs(pose.GazeX) > .10) return pose.GazeX < 0;
            return pose.EdgePeekMode ? !pose.EdgeDockOnLeft : (Math.Sin(pose.Yaw) < -.12);
        }

        void DrawSpritePetOnGraphics(Graphics g, CapyPose pose, PetSpec spec)
        {
            if (g == null) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            double edgeSideFade = pose.EdgePeekMode
                ? (1.0 - MathUtil.SmoothStep(0.15, 0.75, Math.Abs(pose.EdgePeekTiltRad)))
                : 1.0;
            float cx = (float)((OriginXUnits + pose.Offset.X) * unitScale);
            float groundY = (float)((OriginYUnits + 1.5) * unitScale);
            double hopFactor = MathUtil.Clamp01(1.0 - pose.Offset.Y / 44.0) * edgeSideFade;
            if (hopFactor > 0.08)
            {
                float shRx = (float)(30.0 * unitScale * (0.72 + 0.28 * hopFactor));
                float shRy = (float)(8.8 * unitScale * (0.72 + 0.28 * hopFactor));
                reusableBrush.Color = Color.FromArgb((int)(50.0 * hopFactor), 62, 42, 26);
                g.FillEllipse(reusableBrush, cx - shRx, groundY - shRy, shRx * 2f, shRy * 2f);
                if (pose.SteamLevel > 0.45 && hopFactor > 0.85)
                {
                    double rp = MathUtil.Frac(pose.FxTime * 0.48);
                    float r1 = (float)(29.0 + rp * 11.0) * unitScale;
                    int ra = (int)(Math.Sin(rp * Math.PI) * pose.SteamLevel * 120.0);
                    if (ra > 8)
                    {
                        SetPen(Color.FromArgb(ra, 165, 212, 232), Math.Max(1.4f, 1.8f * unitScale));
                        g.DrawEllipse(reusablePen, cx - r1, groundY - r1 * 0.34f, r1 * 2f, r1 * 0.68f);
                    }
                }
            }

            Bitmap sprite = EnsureSpriteLoaded(spec.SpritePath);
            float baseSz = (float)(86.0 * unitScale);
            double sq = MathUtil.Clamp(pose.Squash, 0.68, 1.30);
            float scaleY = (float)(sq * (1.0 + (pose.Breath - 0.5) * 0.045) * (1.0 - pose.SleepLevel * 0.14));
            float scaleX = (float)(1.0 / Math.Sqrt(sq) * (1.0 + pose.SleepLevel * 0.08));
            bool faceLeft = SpriteFacesLeft(pose);
            if (faceLeft) scaleX = -scaleX;

            // GDI+ RotateTransform(+deg) rotates clockwise (head -> RIGHT), opposite to Frame3.Rotate(+roll) (head -> LEFT)!
            float angleDeg;
            if (pose.EdgePeekMode)
            {
                double extraRoll = (pose.Roll - pose.EdgePeekTiltRad) + pose.LookRoll * 0.45;
                angleDeg = (float)((-pose.EdgePeekTiltRad - extraRoll) * 57.2958);
            }
            else
            {
                angleDeg = (float)((pose.Roll + pose.LookRoll * 0.55) * 57.2958);
                if (Math.Abs(pose.Pitch) > 0.45) angleDeg += (float)(-pose.Pitch * 57.2958 * (faceLeft ? -1.0 : 1.0));
                angleDeg += (float)((faceLeft ? 1 : -1) * 8 * pose.GazeY * pose.Eager);
            }

            GraphicsState saved = g.Save();
            try
            {
                float yLiftMul = pose.EdgePeekMode ? (float)MathUtil.Lerp(0.18, 0.92, edgeSideFade) : 0.92f;
                float feet = groundY - (float)(pose.Offset.Y * unitScale * yLiftMul) + 5.5f * unitScale;
                spriteTop = (int)Math.Floor(feet - baseSz * Math.Max(1f, scaleY));
                g.TranslateTransform(cx, feet);
                if (Math.Abs(angleDeg) > 0.2f)
                {
                    float pivot = baseSz * 0.45f;
                    g.TranslateTransform(0, -pivot);
                    g.RotateTransform(angleDeg);
                    g.TranslateTransform(0, pivot);
                }
                g.ScaleTransform(scaleX, scaleY);
                if (SpriteActions.IsStrip(sprite))
                {
                    int size = sprite.Height;
                    int frame = SpriteActions.Frame(pose);
                    g.DrawImage(sprite, new RectangleF(-baseSz * .5f, -baseSz, baseSz, baseSz),
                        new RectangleF(frame * size, 0, size, size), GraphicsUnit.Pixel);
                }
                else if (sprite != null) g.DrawImage(sprite, -baseSz * 0.5f, -baseSz, baseSz, baseSz);
                else
                {
                    reusableBrush.Color = Color.FromArgb(245, 224, 188);
                    g.FillEllipse(reusableBrush, -baseSz * 0.38f, -baseSz * 0.72f, baseSz * 0.76f, baseSz * 0.72f);
                    SetPen(Color.FromArgb(90, 57, 39), 2f);
                    g.DrawEllipse(reusablePen, -baseSz * 0.38f, -baseSz * 0.72f, baseSz * 0.76f, baseSz * 0.72f);
                }
            }
            finally { g.Restore(saved); }
        }

        static unsafe void ZeroSpan(byte* bp, int* ip, int n)
        {
            while (n >= 8)
            {
                *(long*)bp = 0; bp += 8;
                *(long*)ip = 0; *(long*)(ip + 2) = 0; *(long*)(ip + 4) = 0; *(long*)(ip + 6) = 0;
                ip += 8; n -= 8;
            }
            while (n-- > 0) { *bp++ = 0; *ip++ = 0; }
        }

        unsafe void ClearDirtyRaw(int* pPix)
        {
            short emptyMin = (short)width;
            fixed (byte* pPart = partBuf)
            {
                if (fullDirty)
                {
                    ZeroSpan(pPart, pPix, width * height);
                    for (int y = 0; y < height; y++) { prevRowMinX[y] = emptyMin; prevRowMaxX[y] = -1; }
                    fullDirty = false;
                }
                else if (prevMaxY >= prevMinY)
                {
                    int y0 = prevMinY < 0 ? 0 : prevMinY;
                    int y1 = prevMaxY >= height ? height - 1 : prevMaxY;
                    for (int y = y0; y <= y1; y++)
                    {
                        int rx0 = prevRowMinX[y], rx1 = prevRowMaxX[y];
                        prevRowMinX[y] = emptyMin; prevRowMaxX[y] = -1;
                        if (rx0 > rx1) continue;
                        if (rx0 < 0) rx0 = 0;
                        if (rx1 >= width) rx1 = width - 1;
                        int off = y * width + rx0;
                        ZeroSpan(pPart + off, pPix + off, rx1 - rx0 + 1);
                    }
                }
            }
            curMinX = width; curMaxX = -1; curMinY = height; curMaxY = -1;
        }

        Vec3 PlaceBody(Vec3 local, CapyPose pose)
        {
            return worldCenter + bodyFrame.ToWorld(local.X * wide, (local.Y - pose.PivotY) * squish, local.Z * wide);
        }

        void SolveSkeleton(CapyPose pose, PetSpec spec)
        {
            squish = MathUtil.Clamp(pose.Squash, 0.70, 1.30);
            wide = 1.0 / Math.Sqrt(squish);
            bodyFrame = Frame3.Camera.Rotate(pose.Yaw, pose.Pitch, pose.Roll);
            worldCenter = Frame3.Camera.ToWorld(pose.Offset + Vec3.UnitY * pose.PivotY);
            worldHips = PlaceBody(pose.Hips, pose);
            worldChest = PlaceBody(pose.Chest, pose);

            bool sidewaysPeek = pose.EdgePeekMode && Math.Abs(pose.EdgePeekTiltRad) > 0.05;
            if (!sidewaysPeek)
            {
                double minBodyH = 14.5 + pose.Offset.Y;
                double lowest = Math.Min(worldHips.Dot(Frame3.Camera.Up), worldChest.Dot(Frame3.Camera.Up));
                if (lowest < minBodyH)
                {
                    Vec3 lift = Frame3.Camera.Up * (minBodyH - lowest);
                    worldCenter += lift; worldHips += lift; worldChest += lift;
                }
            }

            Vec3 spineVec = pose.Chest - pose.Hips;
            Vec3 flatFwd = new Vec3(spineVec.X, 0, Math.Max(5.0, spineVec.Z)).Normalized(Vec3.UnitZ);
            spineRight = Vec3.UnitY.Cross(flatFwd).Normalized(Vec3.UnitX);

            headFrame = bodyFrame.Rotate(pose.LookYaw, pose.LookPitch, pose.LookRoll);
            Vec3 headLocal = spec.Species == PetSpecies.Penguin
                ? Vec3.Lerp(pose.Hips, pose.Chest, 0.56) + new Vec3(0, 18.8, 1.6)
                : pose.Chest + pose.HeadOffset;
            if (sidewaysPeek) headLocal.Y += pose.EdgeReach;
            worldHead = PlaceBody(headLocal, pose);

            if (!sidewaysPeek)
            {
                double chinFloor = 13.8 + pose.Offset.Y;
                double headH = worldHead.Dot(Frame3.Camera.Up);
                if (headH < chinFloor)
                {
                    Vec3 rise = Frame3.Camera.Up * (chinFloor - headH);
                    worldHead += rise;
                    if (pose.Tuck > 0.01)
                    {
                        Vec3 carry = rise * pose.Tuck;
                        worldCenter += carry; worldHips += carry; worldChest += carry;
                    }
                }
            }

            double snoutZ = spec.Species == PetSpecies.Capybara ? 9.6
                          : (spec.Species == PetSpecies.Fox || spec.Species == PetSpecies.Corgi || spec.Species == PetSpecies.Shiba) ? 9.2 : 8.6;
            worldSnout = worldHead + headFrame.ToWorld(0, spec.Species == PetSpecies.Capybara ? -1.5 : -2.6, snoutZ);

            double perk = pose.EarPerk * 1.6 + (pose.Breath - 0.5) * 0.45;
            switch (spec.Species)
            {
                case PetSpecies.Cat: case PetSpecies.Shiba: case PetSpecies.Fox: case PetSpecies.Corgi: case PetSpecies.RedPanda:
                    SetEars(10.8, 12.2 + perk, -0.4, 1.0, 0.18, -0.08, -0.26, pose); break;
                case PetSpecies.Bunny:
                    SetEars(12.2, 9.8 + perk * 0.7, -0.6, 1.4, 0.15, 0.08, -0.22, pose); break;
                case PetSpecies.Panda: case PetSpecies.Bear:
                    SetEars(12.6, 12.6 + perk * 0.8, -0.8, 0.9, 0.16, -0.10, -0.32, pose); break;
                default:
                    SetEars(12.5, 11.6 + perk, -2.0, 1.1, 0.24, -0.14, -0.36, pose); break;
            }

            double crownY = (spec.Species == PetSpecies.Penguin ? 13.6 : 14.3) + (pose.Breath - 0.5) * 0.65;
            worldCrown = worldHead + headFrame.ToWorld(0, crownY, 0.8);
            Vec3 baseTopper = worldCrown + Frame3.Camera.ToWorld(pose.TopperOffset);
            if (!sidewaysPeek)
            {
                double topperH = baseTopper.Dot(Frame3.Camera.Up);
                if (topperH < 10.0) baseTopper += Frame3.Camera.Up * (10.0 - topperH);
            }
            worldTopper = baseTopper;

            Frame3 uprightTopper = Frame3.Camera.Rotate(
                pose.Yaw + pose.LookYaw + pose.TopperSpin,
                pose.LookPitch * 0.40 + pose.TopperTiltX,
                pose.LookRoll * 0.40 + pose.TopperTiltZ);
            if (pose.EdgePeekMode && Math.Abs(pose.EdgePeekTiltRad) > 1e-4)
            {
                double k = MathUtil.SmoothStep(0.0, 0.45, Math.Abs(pose.EdgePeekTiltRad));
                Frame3 attachedTopper = headFrame.Rotate(pose.TopperSpin, pose.TopperTiltX, pose.TopperTiltZ);
                Vec3 r = Vec3.Lerp(uprightTopper.Right, attachedTopper.Right, k).Normalized(attachedTopper.Right);
                Vec3 u = Vec3.Lerp(uprightTopper.Up, attachedTopper.Up, k).Reject(r).Normalized(attachedTopper.Up);
                Vec3 f = u.Cross(r).Normalized(attachedTopper.Forward);
                topperFrame = new Frame3(r, u, f);
            }
            else
            {
                topperFrame = uprightTopper;
            }

            for (int i = 0; i < 4; i++) SolveShortStubbyLeg(i, pose, flatFwd);
            if (pose.MelonHold > 0.02)
                worldMelon = (paws[0] + paws[1]) * 0.5 + bodyFrame.Forward * 3.5 + Frame3.Camera.Up * 3.2;
        }

        void SetEars(double ex, double ey, double ez, double wigMul, double ry, double rp, double rr, CapyPose pose)
        {
            worldEarL = worldHead + headFrame.ToWorld(ex + pose.EarWiggleL * wigMul, ey, ez);
            worldEarR = worldHead + headFrame.ToWorld(-ex - pose.EarWiggleR * wigMul, ey, ez);
            earFrameL = headFrame.Rotate(ry, rp, rr);
            earFrameR = headFrame.Rotate(-ry, rp, -rr);
        }

        void SolveShortStubbyLeg(int idx, CapyPose pose, Vec3 flatFwd)
        {
            bool front = idx < 2;
            double sideSign = (idx & 1) == 0 ? 1.0 : -1.0;
            double rollTilt = front ? pose.ChestRoll : pose.HipRoll;
            double mountX = sideSign * (front ? 10.6 : 11.8);
            double mountY = front ? -9.8 : -10.2;
            double cr = Math.Cos(rollTilt), sr = Math.Sin(rollTilt);

            Vec3 jointLocal = (front ? pose.Chest : pose.Hips)
                + spineRight * (mountX * cr - mountY * sr)
                + Vec3.UnitY * (mountX * sr + mountY * cr)
                + flatFwd * (front ? 1.4 : -0.6);

            Vec3 footLocal = pose.GetFoot(idx) + Vec3.UnitY * 2.7;
            if (!pose.EdgePeekMode && (Math.Abs(pose.Pitch) > 0.01 || Math.Abs(pose.Roll) > 0.01))
            {
                double floorGap = 2.7 - PlaceBody(footLocal, pose).Dot(Frame3.Camera.Up);
                if (floorGap > 0.0 && Math.Abs(pose.Roll) < 1.2)
                {
                    Vec3 liftLocal = bodyFrame.ToLocal(Frame3.Camera.Up) * floorGap;
                    footLocal += new Vec3(liftLocal.X / wide, liftLocal.Y / squish, liftLocal.Z / wide);
                }
            }

            Vec3 ray = footLocal - jointLocal;
            double bone = front ? 4.8 : 5.0;
            double clamped = Math.Min(ray.Length, bone * 1.92);
            double bendAmt = Math.Sqrt(Math.Max(0.05, bone * bone - 0.25 * clamped * clamped));
            Vec3 bendDir = (flatFwd * (front ? -0.42 : 0.52) + spineRight * (sideSign * 0.55))
                .Reject(ray.Normalized(new Vec3(0, -1, 0))).Normalized(spineRight * sideSign);

            mounts[idx] = PlaceBody(jointLocal, pose);
            knees[idx] = PlaceBody((jointLocal + footLocal) * 0.5 + bendDir * (bendAmt * 0.50), pose);
            paws[idx] = PlaceBody(footLocal, pose);
        }

        void RasterizeScene(CapyPose pose, PetSpec spec)
        {
            double breathGrow = 1.0 + (pose.Breath - 0.5) * 0.048;

            if (spec.Species == PetSpecies.Penguin)
            {
                Vec3 uprightBase = Vec3.Lerp(worldHips, worldChest, 0.56);
                Vec3 eggLow = uprightBase - bodyFrame.Up * 3.0;
                Vec3 eggMid = uprightBase + bodyFrame.Up * 6.4 + bodyFrame.Forward * 0.6;
                if (eggMid.Z >= eggLow.Z)
                {
                    DrawEllipsoid(eggMid, bodyFrame, 18.2 * wide * breathGrow, 14.8 * squish * breathGrow, 16.4 * wide, PartTorso);
                    DrawEllipsoid(eggLow, bodyFrame, 20.6 * wide * breathGrow, 15.8 * squish * breathGrow, 18.2 * wide, PartTorso);
                }
                else
                {
                    DrawEllipsoid(eggLow, bodyFrame, 20.6 * wide * breathGrow, 15.8 * squish * breathGrow, 18.2 * wide, PartTorso);
                    DrawEllipsoid(eggMid, bodyFrame, 18.2 * wide * breathGrow, 14.8 * squish * breathGrow, 16.4 * wide, PartTorso);
                }
                DrawEllipsoid(worldHead, headFrame, 16.6, 14.6, 15.8, PartHead);
                DrawEllipsoid(worldHead + headFrame.ToWorld(0, -1.4, 14.6), headFrame, 4.3, 2.4, 4.0, PartBeak);
                DrawEllipsoid(worldHead + headFrame.ToWorld(0, -2.5, 13.7), headFrame, 3.5, 1.8, 3.2, PartBeak);

                double flapL = 0.24 + Math.Sin(pose.FxTime * 6.5) * 0.12 + pose.PawLiftL * 0.65 + pose.TurboLevel * 0.45;
                double flapR = 0.24 + Math.Sin(pose.FxTime * 6.5 + 0.6) * 0.12 + pose.PawLiftR * 0.65 + pose.TurboLevel * 0.45;
                DrawEllipsoid(eggMid + bodyFrame.ToWorld(18.0 * wide, -1.6 + flapL * 4.5, -0.5),
                    bodyFrame.Rotate(0.14, -0.10, -0.40 - flapL * 0.55), 4.2, 11.0, 5.4, PartFlipperL);
                DrawEllipsoid(eggMid + bodyFrame.ToWorld(-18.0 * wide, -1.6 + flapR * 4.5, -0.5),
                    bodyFrame.Rotate(-0.14, -0.10, 0.40 + flapR * 0.55), 4.2, 11.0, 5.4, PartFlipperR);

                for (int i = 0; i < 2; i++)
                {
                    double side = (i == 0) ? 1.0 : -1.0;
                    double stepZ = (paws[i] - mounts[i]).Dot(bodyFrame.Forward) * 0.45;
                    double liftY = Math.Max(0, paws[i].Dot(Frame3.Camera.Up) - 2.7);
                    DrawEllipsoid(PlaceBody(new Vec3(side * 8.2, 2.2 + liftY, 6.2 + stepZ), pose), bodyFrame, 5.8, 2.5, 6.8, (byte)(PartPawFL + i));
                }
            }
            else
            {
                // Coarse-to-fine front-first PartTorso rasterization: fills max-Z across full silhouette early!
                Vec3 rump = worldHips - bodyFrame.Forward * 8.4 - bodyFrame.Up * 0.7;
                Vec3 neck = Vec3.Lerp(worldChest + bodyFrame.Up * 5.0, worldHead - headFrame.Forward * 2.5, 0.50);
                bool fwdFirst = bodyFrame.Forward.Z >= 0.0;
                int[] order = fwdFirst ? TorsoOrderFwd : TorsoOrderBack;
                if (fwdFirst) DrawEllipsoid(neck, headFrame, 16.4 * wide, 14.4 * squish, 14.8 * wide, PartTorso);
                else DrawEllipsoid(rump, bodyFrame, 18.2 * wide, 15.8 * squish, 13.4 * wide, PartTorso);

                for (int step = 0; step < 8; step++)
                {
                    int s = order[step];
                    double u = s * (1.0 / 7.0);
                    double sinU = Math.Sin(u * Math.PI);
                    DrawEllipsoid(Vec3.Lerp(worldHips, worldChest, u) + bodyFrame.Up * (sinU * 1.4), bodyFrame,
                        (21.6 - 2.6 * u + sinU * 2.6) * wide * breathGrow,
                        (17.8 - 1.2 * u + sinU * 1.9) * squish * breathGrow,
                        (18.4 - 1.0 * u) * wide, PartTorso);
                }

                if (fwdFirst) DrawEllipsoid(rump, bodyFrame, 18.2 * wide, 15.8 * squish, 13.4 * wide, PartTorso);
                else DrawEllipsoid(neck, headFrame, 16.4 * wide, 14.4 * squish, 14.8 * wide, PartTorso);

                DrawEllipsoid(worldHead, headFrame, 17.0, 14.8, 15.6, PartHead);
                Vec3 cheekL = worldHead + headFrame.ToWorld(8.2, -4.0, 4.0);
                Vec3 cheekR = worldHead + headFrame.ToWorld(-8.2, -4.0, 4.0);
                if (cheekL.Z >= cheekR.Z)
                {
                    DrawEllipsoid(cheekL, headFrame, 11.0, 9.6, 10.6, PartHead);
                    DrawEllipsoid(cheekR, headFrame, 11.0, 9.6, 10.6, PartHead);
                }
                else
                {
                    DrawEllipsoid(cheekR, headFrame, 11.0, 9.6, 10.6, PartHead);
                    DrawEllipsoid(cheekL, headFrame, 11.0, 9.6, 10.6, PartHead);
                }

                if (spec.Species == PetSpecies.Capybara)
                {
                    DrawEllipsoid(worldSnout, headFrame, 10.5, 9.0, 9.3, PartSnout);
                    DrawEllipsoid(worldHead + headFrame.ToWorld(0, 4.3, 7.6), headFrame, 9.8, 6.2, 8.2, PartSnout);
                }
                else if (spec.Species == PetSpecies.Fox || spec.Species == PetSpecies.Corgi || spec.Species == PetSpecies.Shiba)
                    DrawEllipsoid(worldSnout, headFrame, 7.8, 6.0, 8.4, PartSnout);
                else if (spec.Species == PetSpecies.Bear || spec.Species == PetSpecies.Panda || spec.Species == PetSpecies.RedPanda)
                    DrawEllipsoid(worldSnout, headFrame, 8.2, 6.6, 7.2, PartSnout);
                else
                    DrawEllipsoid(worldSnout, headFrame, 6.6, 5.4, 6.2, PartSnout);

                RasterizeSpeciesEars(pose, spec);
                RasterizeSpeciesTail(pose, spec, rump);

                for (int i = 0; i < 4; i++)
                {
                    byte legPart = (byte)(PartLegFL + i);
                    Vec3 a = mounts[i], b = knees[i], c = paws[i];
                    RasterSphere(Vec3.Lerp(a, b, 0.45), 5.4f, legPart);
                    RasterSphere(b, 4.7f, legPart);
                    RasterSphere(Vec3.Lerp(b, c, 0.65), 4.2f, legPart);
                    DrawEllipsoid(c + bodyFrame.Forward * 1.4, bodyFrame, 4.4, 3.5, 4.9, (byte)(PartPawFL + i));
                }
            }

            if (pose.MelonHold > 0.05)
            {
                double r = 9.6 * pose.MelonHold;
                DrawEllipsoid(worldMelon, bodyFrame.Rotate(pose.MelonSpin, 0.25, 0.15), r * 1.06, r * 0.94, r * 1.02, PartMelon);
            }
            DrawHeadTopper(pose, spec);
        }

        void RasterizeSpeciesEars(CapyPose pose, PetSpec spec)
        {
            switch (spec.Species)
            {
                case PetSpecies.Capybara:
                    DrawEllipsoid(worldEarL, earFrameL, 4.4, 5.0, 2.8, PartEarL);
                    DrawEllipsoid(worldEarR, earFrameR, 4.4, 5.0, 2.8, PartEarR);
                    break;
                case PetSpecies.Panda: case PetSpecies.Bear:
                    DrawEllipsoid(worldEarL, earFrameL, 6.2, 6.0, 3.8, PartEarL);
                    DrawEllipsoid(worldEarR, earFrameR, 6.2, 6.0, 3.8, PartEarR);
                    break;
                case PetSpecies.Bunny:
                {
                    double bounce = Math.Sin(pose.FxTime * 4.2) * 0.08 + pose.Offset.Y * 0.032 + pose.EarPerk * 0.42;
                    for (int side = 0; side < 2; side++)
                    {
                        double sgn = side == 0 ? 1.0 : -1.0;
                        byte part = side == 0 ? PartEarL : PartEarR;
                        Vec3 root = side == 0 ? worldEarL : worldEarR;
                        double swing = bounce + (side == 0 ? pose.EarWiggleL : pose.EarWiggleR) * 0.25;
                        Frame3 ef = headFrame.Rotate(sgn * 0.15, 0.08, sgn * (-0.38 - swing * 0.45));
                        for (int k = 0; k < 4; k++)
                        {
                            double u = k * (1.0 / 3.0);
                            DrawEllipsoid(root + headFrame.ToWorld(sgn * (2.6 + u * 6.8 + swing * u * 5.2), 1.2 - u * 13.8 + swing * u * 7.5, -0.2 + u * 2.4),
                                ef, 4.2 + u * 1.3, 5.4 - u * 0.3, 3.0, part);
                        }
                    }
                    break;
                }
                case PetSpecies.Cat: case PetSpecies.Shiba: case PetSpecies.RedPanda:
                {
                    double hMul = spec.Species == PetSpecies.RedPanda ? 0.88 : 1.04;
                    double wMul = spec.Species == PetSpecies.RedPanda ? 1.12 : 1.0;
                    for (int side = 0; side < 2; side++)
                    {
                        double sgn = side == 0 ? 1.0 : -1.0;
                        byte part = side == 0 ? PartEarL : PartEarR;
                        Vec3 root = side == 0 ? worldEarL : worldEarR;
                        Frame3 ef = side == 0 ? earFrameL : earFrameR;
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 0.4, 1.0, 0.2), ef, 5.4 * wMul, 5.2 * hMul, 3.4, part);
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 1.6, 5.0 * hMul, 0.4), ef, 4.0 * wMul, 4.5 * hMul, 2.9, part);
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 2.6, 8.6 * hMul, 0.5), ef, 2.4 * wMul, 3.2 * hMul, 2.2, part);
                    }
                    break;
                }
                case PetSpecies.Corgi: case PetSpecies.Fox:
                {
                    bool isCorgi = spec.Species == PetSpecies.Corgi;
                    double sSpread = isCorgi ? 1.38 : 1.12, tall = isCorgi ? 1.24 : 1.32;
                    for (int side = 0; side < 2; side++)
                    {
                        double sgn = side == 0 ? 1.0 : -1.0;
                        byte part = side == 0 ? PartEarL : PartEarR;
                        Vec3 root = side == 0 ? worldEarL : worldEarR;
                        Frame3 ef = headFrame.Rotate(sgn * 0.16, -0.06, sgn * (isCorgi ? -0.44 : -0.28));
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 0.8 * sSpread, 1.4, 0.2), ef, 5.9, 5.6 * tall, 3.4, part);
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 2.8 * sSpread, 5.8 * tall, 0.4), ef, 4.6, 5.0 * tall, 2.9, part);
                        DrawEllipsoid(root + headFrame.ToWorld(sgn * 4.5 * sSpread, 9.8 * tall, 0.5), ef, 3.0, 3.6 * tall, 2.3, part);
                    }
                    break;
                }
                case PetSpecies.Bee:
                {
                    double buzz = Math.Sin(pose.FxTime * (15.0 + pose.TurboLevel * 18.0)) * (0.28 + pose.TurboLevel * 0.24);
                    double lift = 9.2 + Math.Abs(buzz) * 2.4;
                    for (int side = 0; side < 2; side++)
                    {
                        double sgn = side == 0 ? 1.0 : -1.0;
                        Vec3 wBase = worldCenter + bodyFrame.ToWorld(sgn * 9.5, lift, -3.5);
                        Frame3 wf = bodyFrame.Rotate(sgn * -0.38, 0.25, sgn * (-0.52 - buzz));
                        DrawEllipsoid(wBase + wf.ToWorld(sgn * 4.5, 3.2, -1.0), wf, 8.6, 4.6, 2.0, PartTopperSub);
                        DrawEllipsoid(wBase + wf.ToWorld(sgn * 3.0, 0.2, -3.2), wf, 5.4, 3.2, 1.6, PartTopperSub);
                    }
                    break;
                }
            }
        }

        void RasterizeSpeciesTail(CapyPose pose, PetSpec spec, Vec3 rump)
        {
            if (spec.Species == PetSpecies.Capybara || spec.Species == PetSpecies.Penguin) return;
            double wag = Math.Sin(pose.FxTime * (4.5 + pose.TurboLevel * 7.0)) * (0.28 + pose.Happy * 0.22 + pose.TurboLevel * 0.25);
            worldTailBase = rump - bodyFrame.Forward * 10.5 + bodyFrame.Up * 3.0;
            worldTailTip = worldTailBase - bodyFrame.Forward * 10.0;

            switch (spec.Species)
            {
                case PetSpecies.Bee:
                    worldTailTip = rump - bodyFrame.Forward * 10.6 + bodyFrame.Up * 1.2;
                    DrawEllipsoid(worldTailTip, bodyFrame.Rotate(wag * 0.35, -0.25, 0), 3.4, 3.0, 4.6, PartTail);
                    break;
                case PetSpecies.Bunny: case PetSpecies.Panda: case PetSpecies.Bear:
                    worldTailTip = rump - bodyFrame.Forward * 11.8 + bodyFrame.Up * 2.5 + bodyFrame.Right * (wag * 3.0);
                    RasterSphere(worldTailTip, spec.Species == PetSpecies.Bunny ? 6.8f : 5.4f, PartTail);
                    break;
                case PetSpecies.Corgi:
                    worldTailTip = rump - bodyFrame.Forward * 11.2 + bodyFrame.Up * 4.2 + bodyFrame.Right * (wag * 5.0);
                    DrawEllipsoid(worldTailTip, bodyFrame.Rotate(wag, 0.25, 0), 5.6, 4.8, 5.2, PartTail);
                    break;
                case PetSpecies.Cat:
                    for (int k = 0; k < 6; k++)
                    {
                        double u = k * 0.2;
                        Vec3 tp = worldTailBase + bodyFrame.ToWorld(Math.Sin(u * 2.4 + wag * 2.8) * (4.0 + u * 6.5), 1.5 + u * 16.5 + Math.Sin(u * Math.PI) * 3.5, -u * 13.0 + u * u * 5.5);
                        RasterSphere(tp, (float)(4.1 - u * 0.7), PartTail);
                        worldTailTip = tp;
                    }
                    break;
                case PetSpecies.Shiba:
                    for (int k = 0; k < 6; k++)
                    {
                        double u = k * 0.2, ang = u * Math.PI * 1.45;
                        Vec3 tp = rump + bodyFrame.ToWorld(wag * 4.5 * u + Math.Sin(u * 1.8) * 1.8, 5.5 + Math.Sin(ang) * 7.2, -6.5 + Math.Cos(ang) * 7.5);
                        RasterSphere(tp, (float)(4.8 - u * 0.5), PartTail);
                        worldTailTip = tp;
                    }
                    break;
                case PetSpecies.RedPanda: case PetSpecies.Fox:
                {
                    bool isFx = spec.Species == PetSpecies.Fox;
                    for (int k = 0; k < 7; k++)
                    {
                        double u = k * (1.0 / 6.0), sinU = Math.Sin(u * Math.PI);
                        Vec3 tp = worldTailBase + bodyFrame.ToWorld(
                            (isFx ? -1.0 : 1.0) * (Math.Sin(u * 1.5) * (isFx ? 15.5 : 11.5)) + wag * (3.5 + u * 8.0),
                            1.5 + u * (isFx ? 11.5 : 7.5) + sinU * 3.5, -3.0 - u * (isFx ? 18.5 : 21.0));
                        RasterSphere(tp, (float)(5.6 + sinU * 3.2 - u * 1.1), PartTail);
                        worldTailTip = tp;
                    }
                    break;
                }
            }
            Vec3 diff = worldTailTip - worldTailBase;
            tailLength = Math.Max(1.0, diff.Length);
            worldTailDir = diff / tailLength;
        }

        void DrawHeadTopper(CapyPose pose, PetSpec spec)
        {
            if (spec.Topper == TopperKind.None) return;
            double sq = MathUtil.Clamp(pose.TopperSquash, 0.72, 1.25);
            double wd = 1.0 / Math.Sqrt(sq);
            Vec3 c = worldTopper;

            switch (spec.Topper)
            {
                case TopperKind.Tangerine: case TopperKind.GoldTangerine:
                    DrawEllipsoid(c + topperFrame.Up * 5.8, topperFrame, 8.6 * wd, 7.0 * sq, 8.6 * wd, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(4.8, 13.0 * sq, 0.5), topperFrame.Rotate(0.3, 0.2, -0.52), 4.8, 1.8, 2.7, PartTopperLeaf);
                    RasterSphere(c + topperFrame.Up * (12.8 * sq), 1.35f, PartTopperSub);
                    break;
                case TopperKind.OnsenTowel:
                    DrawEllipsoid(c + topperFrame.Up * 2.9, topperFrame, 12.0 * wd, 3.6 * sq, 9.6 * wd, PartTopperSub);
                    DrawEllipsoid(c + topperFrame.Up * 9.8, topperFrame, 7.2 * wd, 6.0 * sq, 7.2 * wd, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(4.2, 15.8 * sq, 0.4), topperFrame.Rotate(0.2, 0.1, -0.5), 4.0, 1.5, 2.2, PartTopperLeaf);
                    break;
                case TopperKind.RubberDuck:
                    DrawEllipsoid(c + topperFrame.ToWorld(0, 4.4 * sq, -0.8), topperFrame, 7.1 * wd, 5.2 * sq, 8.5 * wd, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(0, 10.6 * sq, 3.1), topperFrame, 5.2 * wd, 5.0 * sq, 5.2 * wd, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(0, 9.8 * sq, 8.0), topperFrame, 2.9, 1.8, 3.1, PartTopperSub);
                    DrawEllipsoid(c + topperFrame.ToWorld(0, 7.0 * sq, -8.0), topperFrame.Rotate(0, 0.5, 0), 2.6, 2.8, 3.3, PartTopper);
                    break;
                case TopperKind.Strawberry:
                    DrawEllipsoid(c + topperFrame.Up * 5.4, topperFrame, 7.7 * wd, 6.6 * sq, 7.7 * wd, PartTopper);
                    DrawEllipsoid(c + topperFrame.Up * 9.8, topperFrame, 5.4 * wd, 5.0 * sq, 5.4 * wd, PartTopper);
                    for (int k = 0; k < 4; k++)
                    {
                        double ang = k * Math.PI * 0.5 + 0.4;
                        DrawEllipsoid(c + topperFrame.ToWorld(Math.Cos(ang) * 4.4, 2.6 * sq, Math.Sin(ang) * 4.4), topperFrame.Rotate(ang, 0, 0.25), 3.6, 1.5, 2.5, PartTopperLeaf);
                    }
                    break;
                case TopperKind.MatchaDango:
                    RasterSphere(c + topperFrame.ToWorld(-6.0, 5.2 * sq, 0), 4.9f, PartTopperLeaf);
                    RasterSphere(c + topperFrame.ToWorld(0.0, 6.6 * sq, 0), 5.0f, PartTopperSub);
                    RasterSphere(c + topperFrame.ToWorld(6.0, 8.0 * sq, 0), 4.9f, PartTopper);
                    break;
                case TopperKind.PuddingCherry:
                    RasterSphere(c + topperFrame.Up * (6.0 * sq), 6.3f, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(2.3, 13.0 * sq, 0), topperFrame.Rotate(0, 0, -0.35), 1.35, 4.6, 1.35, PartTopperLeaf);
                    break;
                case TopperKind.SakuraFlower:
                {
                    Vec3 fc = c + topperFrame.Up * (4.4 * sq);
                    for (int k = 0; k < 5; k++)
                    {
                        double ang = k * (MathUtil.TwoPi / 5.0);
                        DrawEllipsoid(fc + topperFrame.ToWorld(Math.Cos(ang) * 5.4, 0.7, Math.Sin(ang) * 5.4), topperFrame.Rotate(ang, 0.15, 0), 4.3, 2.3, 3.6, PartTopper);
                    }
                    RasterSphere(fc + topperFrame.Up * 1.7, 3.0f, PartTopperSub);
                    break;
                }
                case TopperKind.Crown:
                    DrawEllipsoid(c + topperFrame.Up * (3.6 * sq), topperFrame, 7.6 * wd, 3.2 * sq, 7.0 * wd, PartTopper);
                    for (int k = 0; k < 5; k++)
                    {
                        double ang = k * (MathUtil.TwoPi / 5.0);
                        DrawEllipsoid(c + topperFrame.ToWorld(Math.Cos(ang) * 5.8 * wd, 7.8 * sq, Math.Sin(ang) * 5.2 * wd), topperFrame, 2.3, 3.8 * sq, 2.3, PartTopper);
                    }
                    RasterSphere(c + topperFrame.ToWorld(0, 5.2 * sq, 6.2), 2.1f, PartTopperSub);
                    break;
                case TopperKind.Halo:
                {
                    double floatY = (18.2 + Math.Sin(pose.FxTime * 3.0) * 1.2) * sq;
                    for (int k = 0; k < 18; k++)
                    {
                        double ang = k * (MathUtil.TwoPi / 18.0);
                        RasterSphere(c + topperFrame.ToWorld(Math.Cos(ang) * 9.0, floatY, Math.Sin(ang) * 6.8), 1.75f, PartTopper);
                    }
                    break;
                }
                case TopperKind.Bow:
                    DrawEllipsoid(c + topperFrame.ToWorld(-5.6 * wd, 4.6 * sq, 0.8), topperFrame.Rotate(0, 0, 0.25), 5.6 * wd, 3.6 * sq, 3.4, PartTopper);
                    DrawEllipsoid(c + topperFrame.ToWorld(5.6 * wd, 4.6 * sq, 0.8), topperFrame.Rotate(0, 0, -0.25), 5.6 * wd, 3.6 * sq, 3.4, PartTopper);
                    RasterSphere(c + topperFrame.ToWorld(0, 4.5 * sq, 1.6), 3.1f, PartTopperSub);
                    break;
                case TopperKind.LeafSprout:
                    DrawEllipsoid(c + topperFrame.Up * (4.6 * sq), topperFrame, 1.5, 4.6 * sq, 1.5, PartTopperLeaf);
                    DrawEllipsoid(c + topperFrame.ToWorld(-4.6, 8.6 * sq, 0.4), topperFrame.Rotate(0, 0, 0.48), 4.8, 2.2, 2.8, PartTopperLeaf);
                    DrawEllipsoid(c + topperFrame.ToWorld(4.6, 9.0 * sq, -0.2), topperFrame.Rotate(0, 0, -0.45), 4.8, 2.2, 2.8, PartTopperLeaf);
                    break;
                case TopperKind.Star:
                {
                    Vec3 sc = c + topperFrame.Up * (5.2 * sq);
                    Frame3 sf = topperFrame.Rotate(0, 0.65, 0);
                    RasterSphere(sc, 4.2f, PartTopper);
                    for (int k = 0; k < 5; k++)
                    {
                        double ang = -Math.PI * 0.5 + k * (MathUtil.TwoPi / 5.0);
                        DrawEllipsoid(sc + sf.ToWorld(Math.Cos(ang) * 5.0, -Math.Sin(ang) * 5.0, 0), sf.Rotate(0, 0, ang), 3.3, 2.5, 3.0, PartTopper);
                    }
                    break;
                }
                case TopperKind.BeeAntenna:
                {
                    double sway = Math.Sin(pose.FxTime * 4.8) * 1.1;
                    for (int side = 0; side < 2; side++)
                    {
                        double sgn = side == 0 ? 1.0 : -1.0;
                        DrawEllipsoid(c + topperFrame.ToWorld(sgn * 3.8 * wd, 1.8 * sq, 0.6), topperFrame.Rotate(0, 0, -sgn * 0.25), 1.4, 3.2 * sq, 1.4, PartPawFL);
                        DrawEllipsoid(c + topperFrame.ToWorld(sgn * 5.4 * wd + sway * 0.4, 6.2 * sq, 1.0), topperFrame.Rotate(0, 0, -sgn * 0.32), 1.35, 3.0 * sq, 1.35, PartPawFL);
                        RasterSphere(c + topperFrame.ToWorld(sgn * 7.2 * wd + sway, 10.2 * sq, 1.4), 3.1f, PartTopper);
                    }
                    break;
                }
            }
        }

        // 扫描线左端向上取整。右端小于零时整行会被左裁剪边界挡掉，可直接截断。
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int ScanStart(float left)
        {
            int first = (int)left;
            return first < left ? first + 1 : first;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static uint GetFuseMask(byte partId)
        {
            if (partId == PartHead) return FuseHeadMask;
            if (partId == PartSnout) return FuseSnoutMask;
            if (partId >= PartLegFL && partId <= PartLegBR) return FuseLegMask;
            return 0u;
        }

        // Dedicated ultra-fast sphere rasterizer (zero skew/zx/zy math, forward-differenced quadratic)
        unsafe void RasterSphere(Vec3 center, float radius, byte partId)
        {
            float cx = (float)((center.X + OriginXUnits) * unitScale - 0.5);
            float cy = (float)((center.Y + OriginYUnits) * unitScale - 0.5);
            float radPx = radius * unitScale + 1.5f;
            int x0 = (int)(cx - radPx); if (x0 < 4) x0 = 4;
            int x1 = (int)(cx + radPx); if (x1 > width - 5) x1 = width - 5;
            int y0 = (int)(cy - radPx); if (y0 < 4) y0 = 4;
            int y1 = (int)(cy + radPx); if (y1 > height - 5) y1 = height - 5;
            if (x0 > x1 || y0 > y1) return;

            float invScale = 1f / unitScale;
            float r2 = radius * radius;
            float cz = (float)center.Z;
            float ddInside = -2f * invScale * invScale;
            uint fuseMask = GetFuseMask(partId);

            const float fuseK = 6.0f, invFuseK = 1f / fuseK, quarterFuseK = 0.25f * fuseK;

            fixed (byte* pPart = partBuf)
            fixed (float* pDepth = depthBuf)
            fixed (short* pRowMin = rowMinX)
            fixed (short* pRowMax = rowMaxX)
            {
                for (int y = y0; y <= y1; y++)
                {
                    float dy = (y - cy) * invScale;
                    float lineZ = r2 - dy * dy;
                    if (lineZ <= 0f) continue;

                    float halfPx = (float)Math.Sqrt(lineZ) * unitScale;
                    int rx0 = ScanStart(cx - halfPx); if (rx0 < x0) rx0 = x0;
                    int rx1 = (int)(cx + halfPx); if (rx1 > x1) rx1 = x1;
                    if (rx0 > rx1) continue;

                    if (rx0 < pRowMin[y]) pRowMin[y] = (short)rx0;
                    if (rx1 > pRowMax[y]) pRowMax[y] = (short)rx1;
                    if (rx0 < curMinX) curMinX = rx0;
                    if (rx1 > curMaxX) curMaxX = rx1;
                    if (y < curMinY) curMinY = y;
                    if (y > curMaxY) curMaxY = y;

                    int off = y * width + rx0;
                    byte* bp = pPart + off;
                    float* dp = pDepth + off;
                    float dx0 = (rx0 - cx) * invScale;
                    float insideZ = lineZ - dx0 * dx0;
                    float dInside = -(2f * dx0 + invScale) * invScale;

                    if (fuseMask == 0u)
                    {
                        for (int x = rx0; x <= rx1; x++, insideZ += dInside, dInside += ddInside, bp++, dp++)
                        {
                            if (insideZ <= 0f) continue;
                            byte old = *bp;
                            if (old != 0)
                            {
                                float dzNeed = *dp - cz;
                                if (dzNeed >= 0f && insideZ <= dzNeed * dzNeed) continue;
                            }
                            *bp = partId;
                            *dp = cz + (float)Math.Sqrt(insideZ);
                        }
                    }
                    else
                    {
                        for (int x = rx0; x <= rx1; x++, insideZ += dInside, dInside += ddInside, bp++, dp++)
                        {
                            if (insideZ <= 0f) continue;
                            byte old = *bp;
                            if (old == 0)
                            {
                                *bp = partId;
                                *dp = cz + (float)Math.Sqrt(insideZ);
                            }
                            else if (((fuseMask >> old) & 1u) == 0u)
                            {
                                float dzNeed = *dp - cz;
                                if (dzNeed >= 0f && insideZ <= dzNeed * dzNeed) continue;
                                *bp = partId;
                                *dp = cz + (float)Math.Sqrt(insideZ);
                            }
                            else
                            {
                                float zOld = *dp;
                                float dzMin = zOld - fuseK - cz;
                                if (dzMin >= 0f && insideZ <= dzMin * dzMin) continue;
                                float z = cz + (float)Math.Sqrt(insideZ);
                                float adiff = Math.Abs(z - zOld);
                                if (adiff < fuseK)
                                {
                                    float h = 1f - adiff * invFuseK;
                                    *dp = (z > zOld ? z : zOld) + h * h * quarterFuseK;
                                    if (z > zOld) *bp = partId;
                                }
                                else if (z > zOld) { *bp = partId; *dp = z; }
                            }
                        }
                    }
                }
            }
        }

        void DrawEllipsoid(Vec3 center, Frame3 axes, double rx, double ry, double rz, byte partId)
        {
            double ix = 1.0 / rx, iy = 1.0 / ry, iz = 1.0 / rz;
            double ux = axes.Right.X * ix, uy = axes.Right.Y * ix, uz = axes.Right.Z * ix;
            double vx = axes.Up.X * iy, vy = axes.Up.Y * iy, vz = axes.Up.Z * iy;
            double qx = axes.Forward.X * iz, qy = axes.Forward.Y * iz, qz = axes.Forward.Z * iz;

            float xx = (float)(ux * ux + vx * vx + qx * qx);
            float yy = (float)(uy * uy + vy * vy + qy * qy);
            float zz = (float)(uz * uz + vz * vz + qz * qz);
            float izz = 1f / zz;
            float xy = (float)(ux * uy + vx * vy + qx * qy);
            float xz = (float)(ux * uz + vx * vz + qx * qz);
            float yz = (float)(uy * uz + vy * vz + qy * qz);

            float pxx = xx - xz * xz * izz;
            float pyy = yy - yz * yz * izz;
            float pxy = 2f * (xy - xz * yz * izz);
            float det = 4f * pxx * pyy - pxy * pxy;
            if (det <= 1e-12f) return;
            float invDet = 1f / det;
            RasterEllipsoid(center, (float)Math.Sqrt(4f * pyy * invDet), (float)Math.Sqrt(4f * pxx * invDet),
                partId, pxx, pyy, pxy, -xz * izz, -yz * izz, izz);
        }

        unsafe void RasterEllipsoid(
            Vec3 center, float dxMaxUnits, float dyMaxUnits, byte partId,
            float xx, float yy, float xy, float zx, float zy, float zz)
        {
            float cx = (float)((center.X + OriginXUnits) * unitScale - 0.5);
            float cy = (float)((center.Y + OriginYUnits) * unitScale - 0.5);
            float radX = dxMaxUnits * unitScale + 1.5f;
            float radY = dyMaxUnits * unitScale + 1.5f;

            int x0 = (int)(cx - radX); if (x0 < 4) x0 = 4;
            int x1 = (int)(cx + radX); if (x1 > width - 5) x1 = width - 5;
            int y0 = (int)(cy - radY); if (y0 < 4) y0 = 4;
            int y1 = (int)(cy + radY); if (y1 > height - 5) y1 = height - 5;
            if (x0 > x1 || y0 > y1) return;

            float invScale = 1f / unitScale;
            float cz = (float)center.Z;
            float inv2xx = 0.5f / xx;
            float fourXX = 4f * xx;
            float xxZ = xx * zz;
            float ddInside = -2f * xxZ * invScale * invScale;
            float dzxStep = invScale * zx;
            uint fuseMask = GetFuseMask(partId);

            const float fuseK = 6.0f, invFuseK = 1f / fuseK, quarterFuseK = 0.25f * fuseK;

            fixed (byte* pPart = partBuf)
            fixed (float* pDepth = depthBuf)
            fixed (short* pRowMin = rowMinX)
            fixed (short* pRowMax = rowMaxX)
            {
                for (int y = y0; y <= y1; y++)
                {
                    float dy = (y - cy) * invScale;
                    float line = 1f - yy * dy * dy;
                    float skew = dy * xy;
                    float disc = skew * skew + fourXX * line;
                    if (disc <= 0f) continue;

                    float half = (float)Math.Sqrt(disc) * inv2xx;
                    float mid = -skew * inv2xx;
                    int rx0 = ScanStart(cx + (mid - half) * unitScale); if (rx0 < x0) rx0 = x0;
                    int rx1 = (int)(cx + (mid + half) * unitScale); if (rx1 > x1) rx1 = x1;
                    if (rx0 > rx1) continue;

                    if (rx0 < pRowMin[y]) pRowMin[y] = (short)rx0;
                    if (rx1 > pRowMax[y]) pRowMax[y] = (short)rx1;
                    if (rx0 < curMinX) curMinX = rx0;
                    if (rx1 > curMaxX) curMaxX = rx1;
                    if (y < curMinY) curMinY = y;
                    if (y > curMaxY) curMaxY = y;

                    float lineZ = line * zz;
                    float skewZ = skew * zz;
                    int off = y * width + rx0;
                    byte* bp = pPart + off;
                    float* dp = pDepth + off;
                    float dx0 = (rx0 - cx) * invScale;
                    float insideZ = lineZ - dx0 * (xxZ * dx0 + skewZ);
                    float dInside = -(2f * xxZ * dx0 + skewZ + xxZ * invScale) * invScale;
                    float zBase = cz + dy * zy + dx0 * zx;

                    if (fuseMask == 0u)
                    {
                        for (int x = rx0; x <= rx1; x++, insideZ += dInside, dInside += ddInside, zBase += dzxStep, bp++, dp++)
                        {
                            if (insideZ <= 0f) continue;
                            byte old = *bp;
                            if (old != 0)
                            {
                                float dzNeed = *dp - zBase;
                                if (dzNeed >= 0f && insideZ <= dzNeed * dzNeed) continue;
                            }
                            *bp = partId;
                            *dp = zBase + (float)Math.Sqrt(insideZ);
                        }
                    }
                    else
                    {
                        for (int x = rx0; x <= rx1; x++, insideZ += dInside, dInside += ddInside, zBase += dzxStep, bp++, dp++)
                        {
                            if (insideZ <= 0f) continue;
                            byte old = *bp;
                            if (old == 0)
                            {
                                *bp = partId;
                                *dp = zBase + (float)Math.Sqrt(insideZ);
                            }
                            else if (((fuseMask >> old) & 1u) == 0u)
                            {
                                float dzNeed = *dp - zBase;
                                if (dzNeed >= 0f && insideZ <= dzNeed * dzNeed) continue;
                                *bp = partId;
                                *dp = zBase + (float)Math.Sqrt(insideZ);
                            }
                            else
                            {
                                float zOld = *dp;
                                float dzMin = zOld - fuseK - zBase;
                                if (dzMin >= 0f && insideZ <= dzMin * dzMin) continue;
                                float z = zBase + (float)Math.Sqrt(insideZ);
                                float adiff = Math.Abs(z - zOld);
                                if (adiff < fuseK)
                                {
                                    float h = 1f - adiff * invFuseK;
                                    *dp = (z > zOld ? z : zOld) + h * h * quarterFuseK;
                                    if (z > zOld) *bp = partId;
                                }
                                else if (z > zOld) { *bp = partId; *dp = z; }
                            }
                        }
                    }
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int ApplyCelShade(int col, float ndl, int hiCol, int loCol)
        {
            if (ndl < 0.14f) return MathUtil.BlendArgb(col, loCol, MathUtil.SmoothStepInv(0.14, -4.166666666666667, ndl) * 0.54);
            if (ndl > 0.80f) return MathUtil.BlendArgb(col, hiCol, MathUtil.SmoothStepInv(0.80, 7.142857142857143, ndl) * 0.30);
            return col;
        }

        int ShadeCaramelGlaze(int baseCol, float ndl, double capT)
        {
            int glaze = sctx.CaramelCap;
            if (ndl > 0.86f) glaze = MathUtil.BlendArgb(glaze, sctx.CaramelHi, MathUtil.SmoothStepInv(0.86, 8.333333333333334, ndl) * 0.36);
            else if (ndl < 0.24f) glaze = MathUtil.BlendArgb(glaze, sctx.CaramelLo, MathUtil.SmoothStepInv(0.24, -3.4482758620689653, ndl) * 0.40);
            return MathUtil.BlendArgb(baseCol, glaze, capT);
        }

        void PrepareShadeCtx(CapyPose pose, PetSpec spec, float invScale)
        {
            sctx.Species = spec.Species;
            sctx.Topper = spec.Topper;
            sctx.TorsoPatMode = spec.Pattern == PatternKind.PuddingCap ? 1
                              : spec.Pattern == PatternKind.Tabby ? 2
                              : spec.Pattern == PatternKind.Calico ? 3
                              : (spec.Pattern == PatternKind.BeeStripe || spec.Species == PetSpecies.Bee) ? 4 : 0;
            sctx.HeadPatMode = spec.Species == PetSpecies.Penguin ? 1
                             : spec.Pattern == PatternKind.ShibaMask ? 2
                             : spec.Species == PetSpecies.Bear ? 3
                             : spec.Pattern == PatternKind.PuddingCap ? 4
                             : spec.Pattern == PatternKind.Tabby ? 5
                             : spec.Pattern == PatternKind.Calico ? 6 : 0;
            sctx.BodyBase = MathUtil.Rgb(spec.BodyBase);
            sctx.BodyBelly = MathUtil.Rgb(spec.BodyBelly);
            sctx.BodyHi = MathUtil.Rgb(spec.BodyHighlight);
            sctx.BodyLo = MathUtil.Rgb(spec.BodyShadow);
            sctx.SnoutPad = MathUtil.Rgb(spec.SnoutPad);
            sctx.EarInner = MathUtil.Rgb(spec.EarInner);
            sctx.PawCol = MathUtil.Rgb(spec.PawColor);
            sctx.PadCol = MathUtil.Rgb(spec.PadColor);
            sctx.EyeCol = MathUtil.Rgb(spec.EyeColor);
            sctx.BlushCol = MathUtil.Rgb(spec.CheekBlush);
            sctx.BlushTickCol = MathUtil.BlendArgb(sctx.BlushCol, MathUtil.Rgb(0xD84C58), 0.48);
            sctx.InkCol = MathUtil.Rgb(spec.Outline);
            sctx.AccentCol = MathUtil.Rgb(spec.AccentColor);
            sctx.PandaDark = MathUtil.Rgb(0x32323B);
            sctx.StripeCol = MathUtil.BlendArgb(sctx.BodyBase, sctx.InkCol, 0.46);
            sctx.CaramelCap = MathUtil.Rgb(0x965428);
            sctx.CaramelHi = MathUtil.Rgb(0xC88148);
            sctx.CaramelLo = MathUtil.Rgb(0x6B3818);
            GetTopperColors(spec.Topper, out sctx.TopMain, out sctx.TopSub, out sctx.TopLeaf, out sctx.TopHi, out sctx.TopLo);

            bool isDarkBody = (((spec.BodyBase >> 16) & 255) + ((spec.BodyBase >> 8) & 255) + (spec.BodyBase & 255)) < 340;
            bool smallNose = spec.Species == PetSpecies.Cat || spec.Species == PetSpecies.Bunny;
            sctx.HasSnoutPad = spec.Species != PetSpecies.Penguin && spec.Species != PetSpecies.Panda &&
                               spec.Species != PetSpecies.Bear && spec.Pattern != PatternKind.ShibaMask;

            double aa = 0.72 * invScale;
            sctx.Aa = aa;
            sctx.EyeOpen = MathUtil.Clamp01(pose.EyeOpen);
            double eager = sctx.Eager = MathUtil.Clamp01(pose.Eager);
            sctx.EyeArea = 1 + 1.55 * eager;
            sctx.GlintOffset = 0.76 + 0.43 * eager;
            sctx.Happy = MathUtil.Clamp01(pose.Happy);
            sctx.Blush = MathUtil.Clamp01(pose.Blush);
            sctx.MouthOpen = MathUtil.Clamp01(pose.MouthOpen);
            sctx.CarryLevel = pose.CarryLevel;
            sctx.GazeX = MathUtil.Clamp(pose.GazeX, -1.0, 1.0) * (0.85 + 0.58 * eager);
            sctx.GazeY = MathUtil.Clamp(pose.GazeY, -1.0, 1.0) * (0.65 + 0.53 * eager);
            sctx.MelonSpin = pose.MelonSpin;
            double starSrc = pose.SparkleLevel;
            if (pose.WorkState == PetWorkState.PeerPing && starSrc < 0.92) starSrc = 0.92;
            sctx.StarEye = (starSrc > 0.45 && sctx.EyeOpen > 0.85 && sctx.Happy < 0.40)
                ? MathUtil.SmoothStep(0.45, 0.85, starSrc) : 0.0;

            sctx.EyeOffX = (spec.Species == PetSpecies.Penguin ? 7.4 : 8.9) - 0.55 * eager;
            double eyeRx = 2.45 + sctx.EyeOpen * (0.30 + 0.82 * eager);
            double eyeRy = 1.05 + sctx.EyeOpen * (2.05 + 1.00 * eager);
            sctx.EyeRy = eyeRy;
            sctx.InvEyeRx2 = 1.0 / (eyeRx * eyeRx); sctx.InvEyeRy2 = 1.0 / (eyeRy * eyeRy);
            sctx.EyeMinR = eyeRx < eyeRy ? eyeRx : eyeRy;
            double em = 1.0 + aa / sctx.EyeMinR;
            sctx.EyeMaxNormSq = em * em;
            sctx.EyeCovInv = -1.0 / (aa * 1.6);

            double glintSize = ((isDarkBody || spec.Species == PetSpecies.Panda) ? 1.18 : 0.96) + 0.50 * eager;
            sctx.G1Max = glintSize + aa * 0.4; sctx.G1MaxSq = sctx.G1Max * sctx.G1Max;
            sctx.G1Inv = 1.0 / (glintSize * 0.68 - aa * 0.2 - sctx.G1Max);
            sctx.G2Max = 0.58 + 0.32 * eager + aa * 0.3; sctx.G2MaxSq = sctx.G2Max * sctx.G2Max;
            sctx.G2Inv = 1.0 / (0.32 - sctx.G2Max);
            sctx.GlintCol = isDarkBody ? MathUtil.Rgb(0xFFF6D6) : unchecked((int)0xFFFFFFFF);
            sctx.Glint2Col = MathUtil.Rgb(0xFFEBD6);
            sctx.PandaLineCol = MathUtil.Rgb(0xFFFDF8);

            sctx.HappyArcInv = 1.0 / ((0.52 - aa * 0.3) - (0.72 + aa));
            sctx.ClosedArcInv = 1.0 / ((0.48 - aa * 0.3) - (0.68 + aa));
            sctx.BlushScale = sctx.Blush * (isDarkBody ? 0.88 : 0.80);

            double mrx = 2.2 + sctx.MouthOpen * 1.45 - 0.82 * eager;
            double mry = 1.0 + sctx.MouthOpen * 2.55 - 0.07 * eager;
            mrx *= 1 - 0.42 * sctx.CarryLevel;
            sctx.InvMrx2 = 1.0 / (mrx * mrx); sctx.InvMry2 = 1.0 / (mry * mry);
            sctx.MouthCenterY = -4.5 - sctx.MouthOpen * 0.65;
            sctx.MouthEdge0 = 1.0 + aa * 0.25; sctx.MouthMaxSq = sctx.MouthEdge0 * sctx.MouthEdge0;
            sctx.MouthInv = -1.0 / (aa * 0.45);
            sctx.MouthInnerCol = MathUtil.Rgb(0xFF949E);
            sctx.MouthRimCol = MathUtil.BlendArgb(MathUtil.Rgb(0xB84A58), sctx.InkCol, eager * 0.67);

            sctx.NoseOffY = smallNose ? 0.9 : 0.15;
            sctx.InvNoseRx = smallNose ? (1.0 / 2.4) : (1.0 / 4.2);
            sctx.InvNoseRy = smallNose ? (1.0 / 1.45) : (1.0 / 1.65);
            sctx.NoseEdge0 = 1.0 + aa * 0.3; sctx.NoseMaxSq = sctx.NoseEdge0 * sctx.NoseEdge0;
            sctx.NoseInv = -1.0 / (aa * 0.55);
            sctx.NoseCol = smallNose ? MathUtil.Rgb(0xFF8EA2) : MathUtil.BlendArgb(sctx.InkCol, sctx.SnoutPad, 0.12);

            sctx.StemEdge0 = 0.55 + aa * 0.5; sctx.StemInv = 1.0 / (0.36 - sctx.StemEdge0);
            sctx.SmileEdge0 = 0.56 + aa * 0.55; sctx.SmileInv = 1.0 / (0.36 - sctx.SmileEdge0);
            sctx.WhiskEdge0 = 0.48 + aa * 0.4; sctx.WhiskInv = 1.0 / (0.26 - sctx.WhiskEdge0);
            sctx.InvTailLen = 1.0 / tailLength;
        }

        // Lean fused shading + inner-ink crease pass (~14 locals -> full CPU register allocation on .NET 4.0 x64 JIT)
        unsafe void ShadeCelPixelsRaw(int* pPix, CapyPose pose, PetSpec spec)
        {
            if (curMaxX < curMinX || curMaxY < curMinY) return;
            float invScale = 1f / unitScale;
            float inv2Step = 0.5f * unitScale;
            int wStride = width;
            short emptyMin = (short)width;
            PrepareShadeCtx(pose, spec, invScale);
            int inkSolid = sctx.InkCol;

            const float lx = -0.26f, ly = -0.55f, lz = 0.79f;

            fixed (byte* pPart = partBuf)
            fixed (float* pDepth = depthBuf)
            fixed (short* pRowMin = rowMinX)
            fixed (short* pRowMax = rowMaxX)
            fixed (short* pOutMin = prevRowMinX)
            fixed (short* pOutMax = prevRowMaxX)
            {
                for (int y = curMinY; y <= curMaxY; y++)
                {
                    int rx0 = pRowMin[y], rx1 = pRowMax[y];
                    if (rx0 > rx1) continue;

                    double wy = (y + 0.5) * invScale - OriginYUnits;
                    double bdy = wy - worldCenter.Y;
                    double hdy = wy - worldHead.Y;
                    sctx.Wy = wy;
                    sctx.BdyX = bdy * bodyFrame.Right.Y; sctx.BdyY = bdy * bodyFrame.Up.Y; sctx.BdyZ = bdy * bodyFrame.Forward.Y;
                    sctx.HdyX = hdy * headFrame.Right.Y; sctx.HdyY = hdy * headFrame.Up.Y; sctx.HdyZ = hdy * headFrame.Forward.Y;

                    double wx = (rx0 + 0.5) * invScale - OriginXUnits;
                    int off = y * wStride + rx0;
                    byte* bp = pPart + off;
                    float* dp = pDepth + off;
                    int* ip = pPix + off;

                    for (int x = rx0; x <= rx1; x++, wx += invScale, bp++, dp++, ip++)
                    {
                        byte part = *bp;
                        if (part == PartNone) continue;

                        float z = *dp;
                        byte pr = bp[1], pl = bp[-1];
                        float dzx = 0f, dzy = 0f;
                        if (pr != 0 && pl != 0) dzx = (dp[1] - dp[-1]) * inv2Step;
                        else if (pr != 0) dzx = (dp[1] - z) * unitScale;
                        else if (pl != 0) dzx = (z - dp[-1]) * unitScale;

                        byte pd = bp[wStride], pu = bp[-wStride];
                        if (pd != 0 && pu != 0) dzy = (dp[wStride] - dp[-wStride]) * inv2Step;
                        else if (pd != 0) dzy = (dp[wStride] - z) * unitScale;
                        else if (pu != 0) dzy = (z - dp[-wStride]) * unitScale;

                        if (dzx > 2.0f) dzx = 2.0f; else if (dzx < -2.0f) dzx = -2.0f;
                        if (dzy > 2.0f) dzy = 2.0f; else if (dzy < -2.0f) dzy = -2.0f;
                        float ndl = (-dzx * lx - dzy * ly + lz) / (float)Math.Sqrt(dzx * dzx + dzy * dzy + 1f);

                        int col = part == PartTorso ? ShadeTorsoPixel(wx, z, ndl)
                                : (part == PartHead || part == PartSnout) ? ShadeHeadPixel(wx, z, ndl)
                                : ShadeOtherPixel(part, wx, z, ndl);

                        // Fused inner ink crease detection (reuses already-loaded pr, pd, dp[1], dp[wStride]!)
                        int inkW = 0;
                        if (pr != 0)
                        {
                            if (part != pr && IsInkBoundaryPair(part, pr)) inkW = 199;
                            else if (Math.Abs(z - dp[1]) > 8.6f) inkW = 148;
                        }
                        if (pd != 0)
                        {
                            if (part != pd && IsInkBoundaryPair(part, pd)) inkW = 199;
                            else if (inkW < 148 && Math.Abs(z - dp[wStride]) > 8.6f) inkW = 148;
                        }
                        if (inkW > 0) col = MathUtil.BlendArgbW(col, inkSolid, inkW);
                        *ip = col;
                    }

                    // Expand tight row spans by +/-2 into prevRowMin/Max for outer outline & next-frame clear, then reset rowMin/Max
                    int ex0 = rx0 - 2; if (ex0 < 2) ex0 = 2;
                    int ex1 = rx1 + 2; if (ex1 > width - 3) ex1 = width - 3;
                    int ey0 = y - 2; if (ey0 < 2) ey0 = 2;
                    int ey1 = y + 2; if (ey1 > height - 3) ey1 = height - 3;
                    for (int ey = ey0; ey <= ey1; ey++)
                    {
                        if (ex0 < pOutMin[ey]) pOutMin[ey] = (short)ex0;
                        if (ex1 > pOutMax[ey]) pOutMax[ey] = (short)ex1;
                    }
                    pRowMin[y] = emptyMin; pRowMax[y] = -1;
                }
            }
        }

        int ShadeTorsoPixel(double wx, float z, float ndl)
        {
            double dx = wx - worldCenter.X, dz = z - worldCenter.Z;
            double rlx = dx * bodyFrame.Right.X + sctx.BdyX + dz * bodyFrame.Right.Z;
            double rly = dx * bodyFrame.Up.X + sctx.BdyY + dz * bodyFrame.Up.Z;
            double rlz = dx * bodyFrame.Forward.X + sctx.BdyZ + dz * bodyFrame.Forward.Z;
            int col = sctx.BodyBase;

            switch (sctx.Species)
            {
                case PetSpecies.Penguin:
                {
                    double pBelly = (rlx * rlx) * (1.0 / 260.0) + ((rly + 2.5) * (rly + 2.5)) * (1.0 / 270.0);
                    if (pBelly < 1.15 && rlz > -1.0)
                        col = MathUtil.BlendArgb(col, sctx.BodyBelly,
                            MathUtil.SmoothStepInv(1.06, -2.9411764705882355, pBelly) * MathUtil.SmoothStepInv(-1.0, 0.16666666666666666, rlz));
                    break;
                }
                case PetSpecies.Panda:
                    if (rlz > -3.0 && rlz < 14.5)
                    {
                        double saddle = MathUtil.SmoothStepInv(-3.0, 0.2, rlz) * MathUtil.SmoothStepInv(14.5, -0.2, rlz);
                        if (saddle > 0.02) col = MathUtil.BlendArgb(col, sctx.PandaDark, saddle);
                    }
                    break;
                case PetSpecies.RedPanda:
                    if (rly < -2.5)
                        col = MathUtil.BlendArgb(col, sctx.PawCol, MathUtil.SmoothStepInv(-2.5, -0.14285714285714285, rly) * 0.92);
                    break;
                default:
                {
                    double bellyOval = (rlx * rlx) * (1.0 / 182.0) + ((rly + 4.8) * (rly + 4.8)) * (1.0 / 150.0);
                    if (bellyOval < 1.06 && (rlz > -3.5 || rly < -3.5))
                    {
                        double frontOrUnder = MathUtil.SmoothStepInv(-3.5, 0.1111111111111111, rlz) + MathUtil.SmoothStepInv(-3.5, -0.125, rly);
                        if (frontOrUnder > 0.05)
                            col = MathUtil.BlendArgb(col, sctx.BodyBelly,
                                MathUtil.SmoothStepInv(1.06, -3.5714285714285716, bellyOval) * MathUtil.Clamp01(frontOrUnder) * 0.94);
                    }
                    break;
                }
            }

            if (sctx.TorsoPatMode != 0)
            {
                switch (sctx.TorsoPatMode)
                {
                    case 1:
                        if (rly > 3.5)
                        {
                            double drip = 8.4 + Math.Sin(rlx * 0.34) * 1.9 + Math.Cos(rlz * 0.30) * 1.7;
                            if (rly > drip - 1.3)
                            {
                                double capT = MathUtil.SmoothStepInv(drip - 1.3, 0.38461538461538464, rly);
                                col = ShadeCaramelGlaze(col, ndl, capT);
                                if (capT > 0.80) return col;
                            }
                        }
                        break;
                    case 2:
                        if (rly > -2.0)
                        {
                            double sWave = Math.Sin(rlz * 0.62) * MathUtil.SmoothStepInv(14.0, -0.1, Math.Abs(rlx));
                            if (sWave > 0.32)
                                col = MathUtil.BlendArgb(col, sctx.StripeCol,
                                    MathUtil.SmoothStepInv(0.32, 2.7777777777777777, sWave) * MathUtil.SmoothStepInv(-1.5, 0.16666666666666666, rly) * 0.65);
                        }
                        break;
                    case 3:
                    {
                        double p1 = Math.Sin(rlx * 0.16 + 0.8) * Math.Cos(rlz * 0.14 - 0.5);
                        if (p1 > 0.32) col = MathUtil.BlendArgb(col, sctx.AccentCol, MathUtil.SmoothStepInv(0.32, 4.3478260869565215, p1));
                        else
                        {
                            double p2 = Math.Sin(rlx * 0.15 - 1.6) * Math.Sin(rlz * 0.16 + 0.9);
                            if (p2 > 0.38) col = MathUtil.BlendArgb(col, sctx.InkCol, MathUtil.SmoothStepInv(0.38, 4.545454545454546, p2) * 0.78);
                        }
                        break;
                    }
                    case 4:
                        if (rly > -11.0)
                        {
                            // 两条蜂纹的渐变范围不相交，只需算离当前像素较近的那条。
                            double distance = Math.Abs(rlz > -3.6 ? rlz - 2.0 : rlz + 9.2);
                            if (distance >= 4.6) break;
                            double bandT = MathUtil.SmoothStepInv(4.6, -0.4166666666666667, distance) *
                                MathUtil.SmoothStepInv(-11.0, 0.14285714285714285, rly);
                            if (bandT > 0.02) col = MathUtil.BlendArgb(col, sctx.PawCol, bandT * 0.92);
                        }
                        break;
                }
            }

            return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
        }

        int ShadeHeadPixel(double wx, float z, float ndl)
        {
            double dx = wx - worldHead.X, dz = z - worldHead.Z;
            double hlz = dx * headFrame.Forward.X + sctx.HdyZ + dz * headFrame.Forward.Z;
            // 无头部花纹时，后脑不可能出现五官或腮红。
            if (hlz <= 3.5 && sctx.HeadPatMode == 0)
                return ApplyCelShade(sctx.BodyBase, ndl, sctx.BodyHi, sctx.BodyLo);
            double hlx = dx * headFrame.Right.X + sctx.HdyX + dz * headFrame.Right.Z;
            double hly = dx * headFrame.Up.X + sctx.HdyY + dz * headFrame.Up.Z;
            double ahlx = Math.Abs(hlx);
            int col = sctx.BodyBase;
            bool inCaramelGlaze = false;

            if (sctx.HeadPatMode != 0)
            {
                switch (sctx.HeadPatMode)
                {
                    case 1:
                        if (hlz > 3.5 && ahlx < 15.2 && hly < 9.2)
                        {
                            double maskTop = 4.6 + Math.Sin(Math.Min(Math.PI, ahlx * 0.28)) * 3.4;
                            double maskT = MathUtil.SmoothStepInv(maskTop + 1.2, -0.4166666666666667, hly)
                                         * MathUtil.SmoothStepInv(3.5, 0.2127659574468085, hlz)
                                         * MathUtil.SmoothStepInv(15.2, -0.29411764705882354, ahlx);
                            if (maskT > 0.01) col = MathUtil.BlendArgb(col, sctx.BodyBelly, maskT);
                        }
                        break;
                    case 2:
                        if (hlz > 3.5)
                        {
                            double maskLine = sctx.Species == PetSpecies.RedPanda ? -0.4 : (sctx.Species == PetSpecies.Corgi ? 0.6 : 1.0);
                            double maskT;
                            if (hly <= maskLine - 1.4) maskT = MathUtil.SmoothStepInv(3.5, 0.2127659574468085, hlz);
                            else if (hly >= maskLine + 4.4) maskT = 0.0;
                            else
                            {
                                double adx = ahlx - 9.0;
                                double cheekLift = Math.Exp(-(adx * adx) * (1.0 / 32.0)) * 3.0;
                                maskT = MathUtil.SmoothStepInv(maskLine + cheekLift + 1.4, -0.35714285714285715, hly)
                                      * MathUtil.SmoothStepInv(3.5, 0.2127659574468085, hlz);
                            }
                            if (sctx.Species == PetSpecies.Corgi && hlz > 8.0 && ahlx < 3.2)
                            {
                                double blaze = MathUtil.SmoothStepInv(3.2, -0.5555555555555556, ahlx) * MathUtil.SmoothStepInv(11.5, -0.30303030303030304, hly);
                                if (blaze > maskT) maskT = blaze;
                            }
                            if ((sctx.Species == PetSpecies.Shiba || sctx.Species == PetSpecies.RedPanda) && hlz > 8.5)
                            {
                                double bx = ahlx - 6.8, by = hly - 6.6;
                                double browRSq = bx * bx * (1.0 / 5.2) + by * by * (1.0 / 2.9);
                                if (browRSq < 1.3225)
                                {
                                    double browT = MathUtil.SmoothStepInv(1.15, -1.8867924528301887, Math.Sqrt(browRSq));
                                    if (browT > maskT) maskT = browT;
                                }
                            }
                            if (maskT > 0.01) col = MathUtil.BlendArgb(col, sctx.BodyBelly, maskT * 0.94);
                        }
                        break;
                    case 3:
                        if (hlz > 9.0)
                        {
                            double mDist = (hlx * hlx) * (1.0 / 56.0) + ((hly + 2.8) * (hly + 2.8)) * (1.0 / 34.0);
                            if (mDist < 1.15) col = MathUtil.BlendArgb(col, sctx.BodyBelly, MathUtil.SmoothStepInv(1.06, -2.9411764705882355, mDist) * 0.95);
                        }
                        break;
                    case 4:
                        if (hly > 3.9)
                        {
                            double headDrip = 6.6 + Math.Sin(hlx * 0.42) * 1.6;
                            if (hly > headDrip - 1.1)
                            {
                                double capT = MathUtil.SmoothStepInv(headDrip - 1.1, 0.45454545454545453, hly);
                                col = ShadeCaramelGlaze(col, ndl, capT);
                                if (capT > 0.72) inCaramelGlaze = true;
                            }
                        }
                        break;
                    case 5:
                        if (hlz > 7.0 && hly > 5.2 && hly < 12.6)
                        {
                            double m1 = MathUtil.SmoothStepInv(1.1, -1.4285714285714286, ahlx);
                            double m2 = MathUtil.SmoothStepInv(1.0, -1.5384615384615385, Math.Abs(ahlx - 3.6));
                            double mt = (m1 > m2 ? m1 : m2) * MathUtil.SmoothStepInv(5.2, 0.625, hly) * MathUtil.SmoothStepInv(12.6, -0.5, hly);
                            if (mt > 0.02) col = MathUtil.BlendArgb(col, sctx.StripeCol, mt * 0.78);
                        }
                        break;
                    case 6:
                        if (hlx > 4.0 && hly > 2.0)
                        {
                            double spot = MathUtil.SmoothStepInv(4.0, 0.25, hlx) * MathUtil.SmoothStepInv(2.0, 0.25, hly);
                            if (spot > 0.02) col = MathUtil.BlendArgb(col, sctx.AccentCol, spot);
                        }
                        break;
                }
            }

            if (sctx.HasSnoutPad && hlz > 11.4)
            {
                double spD = (hlx * hlx) * (1.0 / 46.0) + ((hly + 2.2) * (hly + 2.2)) * (1.0 / 29.0);
                if (spD < 1.1) col = MathUtil.BlendArgb(col, sctx.SnoutPad, MathUtil.SmoothStepInv(1.05, -2.3255813953488373, spD) * 0.52);
            }

            bool inPandaPatch = false;
            if (sctx.Species == PetSpecies.Panda && hlz > 5.0 && hly > -4.5 && hly < 9.0)
            {
                double px = ahlx - 8.6, py = hly - 1.3;
                double pu = px * 0.90 + py * 0.42, pv = -px * 0.42 + py * 0.90;
                double patchRSq = pu * pu * (1.0 / 22.0) + pv * pv * (1.0 / 29.0);
                if (patchRSq < 1.1664)
                {
                    double patchCov = MathUtil.SmoothStepInv(1.08, -4.545454545454546, Math.Sqrt(patchRSq));
                    if (patchCov > 0.02)
                    {
                        col = MathUtil.BlendArgb(col, sctx.PandaDark, patchCov);
                        if (patchCov > 0.5) inPandaPatch = true;
                    }
                }
            }

            if (sctx.Blush > 0.02 && hlz > 3.5)
            {
                double bx = ahlx - 10.7, by = hly + 2.6, bz = hlz - 9.8;
                double bDist = bx * bx * (1.0 / 21.0) + by * by * (1.0 / 11.5) + bz * bz * (1.0 / 30.0);
                if (bDist < 1.0)
                {
                    col = MathUtil.BlendArgb(col, sctx.BlushCol, MathUtil.SmoothStepInv(1.0, -1.25, bDist) * sctx.BlushScale);
                    if (bDist < 0.46 && sctx.Blush > 0.55)
                    {
                        double phase = MathUtil.Frac((bx * 0.72 + by * 0.55) * 0.72);
                        double tickCov = MathUtil.SmoothStepInv(0.32, -6.25, Math.Abs(phase - 0.14))
                                       * MathUtil.SmoothStepInv(1.6, -1.6666666666666667, Math.Abs(by));
                        if (tickCov > 0.02) col = MathUtil.BlendArgb(col, sctx.BlushTickCol, tickCov * 0.62);
                    }
                }
            }

            if (!inCaramelGlaze) col = ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);

            // 期待时轻抬眉头，眉毛和眼睛同处头部局部坐标，转头时不会漂浮。
            if (sctx.Eager > 0.01 && hlz > 5 && hly > 5.5 && hly < 10.5)
            {
                double bx = ahlx - sctx.EyeOffX + 0.85;
                if (Math.Abs(bx) < 2.65)
                {
                    double by = hly - (7.9 - 0.43 * bx - 0.082 * bx * bx + 0.65 * sctx.GazeY);
                    double brow = MathUtil.SmoothStep(0.61 + sctx.Aa, 0.22, Math.Abs(by))
                        * MathUtil.SmoothStep(2.38, 1.43, Math.Abs(bx));
                    col = MathUtil.BlendArgb(col, sctx.InkCol, brow * sctx.Eager * 0.74);
                }
            }

            // Sparkling anti-aliased kawaii eyes
            if (hlz > 4.2 && hly > -3.5 && hly < 8.0)
            {
                double exAbs = ahlx - sctx.EyeOffX, ey = hly - 1.7, ez = hlz - 12.0;
                if (exAbs * exAbs * (1.0 / 18.0) + ey * ey * (1.0 / 16.0) + ez * ez * (1.0 / 30.0) < sctx.EyeArea)
                {
                    double sign = hlx >= 0.0 ? 1.0 : -1.0;
                    double eu = (hlx - sign * sctx.EyeOffX) * 0.88 - sign * ez * 0.42 - sctx.GazeX * 0.6;
                    double ev = ey - sctx.GazeY * 0.5;
                    int lineCol = inPandaPatch ? sctx.PandaLineCol : sctx.InkCol;

                    if (sctx.Happy > 0.48)
                    {
                        double cov = MathUtil.SmoothStepInv(0.72 + sctx.Aa, sctx.HappyArcInv, Math.Abs(ev - (0.95 - 0.21 * eu * eu)))
                                   * MathUtil.SmoothStepInv(3.15, -1.6666666666666667, Math.Abs(eu));
                        if (cov > 0.02) col = MathUtil.BlendArgb(col, lineCol, cov);
                    }
                    else if (sctx.EyeOpen < 0.14)
                    {
                        double cov = MathUtil.SmoothStepInv(0.68 + sctx.Aa, sctx.ClosedArcInv, Math.Abs(ev - (-0.60 + 0.17 * eu * eu)))
                                   * MathUtil.SmoothStepInv(3.05, -1.6666666666666667, Math.Abs(eu));
                        if (cov > 0.02) col = MathUtil.BlendArgb(col, lineCol, cov);
                    }
                    else
                    {
                        double rNormSq = eu * eu * sctx.InvEyeRx2 + ev * ev * sctx.InvEyeRy2;
                        if (rNormSq < sctx.EyeMaxNormSq)
                        {
                            double eyeCov = MathUtil.SmoothStepInv(sctx.Aa, sctx.EyeCovInv, (Math.Sqrt(rNormSq) - 1.0) * sctx.EyeMinR);
                            if (eyeCov > 0.02)
                            {
                                int eCol = sctx.EyeCol;
                                if (sctx.EyeOpen > 0.42)
                                {
                                    if (sctx.Eager > 0.01 && ev < 0)
                                    {
                                        // 瞳孔下缘的一小弯暖色反光，保留深色轮廓和上方的白色光点。
                                        double shine = MathUtil.SmoothStep(0.24, 0.72, -ev / sctx.EyeRy)
                                            * MathUtil.SmoothStep(1.0, 0.66, rNormSq);
                                        eCol = MathUtil.BlendArgb(eCol, MathUtil.Rgb(0xF4B47E), shine * sctx.Eager * 0.84);
                                    }
                                    double g1dx = eu + sctx.GlintOffset, g1dy = ev - sctx.EyeRy * 0.34;
                                    double g1Sq = g1dx * g1dx + g1dy * g1dy;
                                    if (g1Sq < sctx.G1MaxSq)
                                    {
                                        double g1Cov = MathUtil.SmoothStepInv(sctx.G1Max, sctx.G1Inv, Math.Sqrt(g1Sq));
                                        if (g1Cov > 0.02) eCol = MathUtil.BlendArgb(eCol, sctx.GlintCol, g1Cov);
                                    }
                                    double g2dx = eu - 0.86 - 0.40 * sctx.Eager, g2dy = ev + sctx.EyeRy * 0.36;
                                    double g2Sq = g2dx * g2dx + g2dy * g2dy;
                                    if (g2Sq < sctx.G2MaxSq)
                                    {
                                        double g2Cov = MathUtil.SmoothStepInv(sctx.G2Max, sctx.G2Inv, Math.Sqrt(g2Sq));
                                        if (g2Cov > 0.02) eCol = MathUtil.BlendArgb(eCol, sctx.Glint2Col, g2Cov * 0.88);
                                    }
                                    if (sctx.StarEye > 0.02)
                                    {
                                        // Crisp 4-point sparkling star catchlight inside starry nuzzle eyes (0-alloc)!
                                        double sx = Math.Abs(eu + 0.12), sy = Math.Abs(ev - 0.12);
                                        if (sx + sy < 2.25)
                                        {
                                            double sd1 = sx + sy * 3.0, sd2 = sy + sx * 3.0;
                                            double starD = sd1 < sd2 ? sd1 : sd2;
                                            if (starD < 1.95)
                                            {
                                                double starCov = MathUtil.SmoothStepInv(1.95, -1.0 / (0.65 + sctx.Aa), starD) * sctx.StarEye;
                                                int starCol = starD < 0.95 ? unchecked((int)0xFFFFFFFF) : MathUtil.Rgb(0xFFF1A8);
                                                if (starCov > 0.02) eCol = MathUtil.BlendArgb(eCol, starCol, starCov);
                                            }
                                        }
                                    }
                                }
                                col = MathUtil.BlendArgb(col, eCol, eyeCov);
                            }
                        }
                    }
                }
            }

            if (sctx.Species == PetSpecies.Cat && hlz > 5.0 && ahlx > 9.5 && ahlx < 16.8 && hly > -6.8 && hly < -0.5)
            {
                double ax = ahlx - 10.0;
                double d1 = Math.Abs((hly + 1.8) - ax * 0.16), d2 = Math.Abs((hly + 3.6) + ax * 0.03), d3 = Math.Abs((hly + 5.3) + ax * 0.20);
                double dMin = d1 < d2 ? (d1 < d3 ? d1 : d3) : (d2 < d3 ? d2 : d3);
                if (dMin < sctx.WhiskEdge0)
                {
                    double wCov = MathUtil.SmoothStepInv(sctx.WhiskEdge0, sctx.WhiskInv, dMin)
                                * MathUtil.SmoothStepInv(0.0, 1.0, ax) * MathUtil.SmoothStepInv(6.4, -0.8333333333333334, ax);
                    if (wCov > 0.02) col = MathUtil.BlendArgb(col, sctx.InkCol, wCov * 0.82);
                }
            }

            if (sctx.Species != PetSpecies.Penguin && hlz > 12.2)
            {
                double frontMask = MathUtil.SmoothStepInv(12.4, 0.5555555555555556, hlz);
                if (sctx.MouthOpen > 0.08 && hly < -3.6 + 1.4 * sctx.Eager)
                {
                    double my = hly - sctx.MouthCenterY;
                    double mdSq = hlx * hlx * sctx.InvMrx2 + my * my * sctx.InvMry2;
                    if (mdSq < sctx.MouthMaxSq)
                    {
                        double md = Math.Sqrt(mdSq);
                        double mCov = MathUtil.SmoothStepInv(sctx.MouthEdge0, sctx.MouthInv, md)
                                    * MathUtil.SmoothStepInv(-3.6 + 1.4 * sctx.Eager, -2.0, hly) * frontMask;
                        if (mCov > 0.02) col = MathUtil.BlendArgb(col, md < 0.62 ? sctx.MouthInnerCol : sctx.MouthRimCol, mCov);
                    }
                }

                double nyNose = hly + sctx.NoseOffY;
                double noseRSq = hlx * hlx * sctx.InvNoseRx + nyNose * nyNose * sctx.InvNoseRy;
                if (noseRSq < sctx.NoseMaxSq)
                {
                    double noseCov = MathUtil.SmoothStepInv(sctx.NoseEdge0, sctx.NoseInv, Math.Sqrt(noseRSq)) * frontMask;
                    if (noseCov > 0.02) col = MathUtil.BlendArgb(col, sctx.NoseCol, noseCov);
                }

                if (ahlx < sctx.StemEdge0 && hly < -0.3 && hly > -3.9)
                {
                    double stemCov = MathUtil.SmoothStepInv(sctx.StemEdge0, sctx.StemInv, ahlx)
                                   * MathUtil.SmoothStepInv(-0.3, -2.0, hly) * MathUtil.SmoothStepInv(-3.9, 2.0, hly) * frontMask;
                    if (stemCov > 0.02) col = MathUtil.BlendArgb(col, sctx.InkCol, stemCov * (1 - sctx.Eager));
                }

                if (ahlx < 4.95 && sctx.CarryLevel < 1)
                {
                    double mx = ahlx - 2.25;
                    double dSmile = Math.Abs(hly - (-3.95 + 0.27 * mx * mx));
                    if (dSmile < sctx.SmileEdge0)
                    {
                        double smileCov = MathUtil.SmoothStepInv(sctx.SmileEdge0, sctx.SmileInv, dSmile)
                                        * MathUtil.SmoothStepInv(4.95, -1.6666666666666667, ahlx) * frontMask;
                        if (smileCov > 0.02) col = MathUtil.BlendArgb(col, sctx.InkCol, smileCov * (1 - sctx.CarryLevel) * (1 - sctx.Eager));
                    }
                }
            }
            return col;
        }

        int ShadeOtherPixel(byte part, double wx, float z, float ndl)
        {
            double wy = sctx.Wy;
            int col = sctx.BodyBase;

            if (part == PartEarL || part == PartEarR)
            {
                if (sctx.Species == PetSpecies.Panda) col = sctx.PandaDark;
                else
                {
                    Vec3 ec = part == PartEarL ? worldEarL : worldEarR;
                    double edx = wx - ec.X, edy = wy - ec.Y, edz = z - ec.Z;
                    double elx = edx * headFrame.Right.X + edy * headFrame.Right.Y + edz * headFrame.Right.Z;
                    double ely = edx * headFrame.Up.X + edy * headFrame.Up.Y + edz * headFrame.Up.Z;
                    double elz = edx * headFrame.Forward.X + edy * headFrame.Forward.Y + edz * headFrame.Forward.Z;

                    if (sctx.Species == PetSpecies.RedPanda)
                    {
                        double rimT = MathUtil.SmoothStepInv(0.8, 0.4166666666666667, ely) * MathUtil.SmoothStepInv(1.8, 0.4166666666666667, Math.Abs(elx));
                        col = MathUtil.BlendArgb(col, sctx.BodyBelly, MathUtil.Clamp01(rimT + MathUtil.SmoothStepInv(5.2, 0.35714285714285715, ely)));
                    }
                    else if (sctx.Species == PetSpecies.Fox)
                    {
                        col = MathUtil.BlendArgb(col, sctx.AccentCol, MathUtil.SmoothStepInv(5.8, 0.25, ely) * 0.85);
                        if (elz > 0.4)
                        {
                            double inT = MathUtil.SmoothStepInv(3.4, -0.625, Math.Abs(elx)) * MathUtil.SmoothStepInv(0.4, 0.8333333333333334, elz) * MathUtil.SmoothStepInv(8.0, -0.2, ely);
                            if (inT > 0.01) col = MathUtil.BlendArgb(col, sctx.EarInner, inT * 0.82);
                        }
                    }
                    else if (sctx.Species == PetSpecies.Bunny)
                    {
                        if (elz > 0.0 && ely < -1.0)
                            col = MathUtil.BlendArgb(col, sctx.EarInner, MathUtil.SmoothStepInv(0.0, 0.5555555555555556, elz) * MathUtil.SmoothStepInv(-1.0, -0.3333333333333333, ely) * 0.65);
                    }
                    else if (elz > 0.1)
                    {
                        double dEy = ely - 1.5;
                        double inRSq = elx * elx + dEy * dEy * 0.45;
                        if (inRSq < 12.96)
                        {
                            double innerCov = MathUtil.SmoothStepInv(3.6, -0.7142857142857143, Math.Sqrt(inRSq)) * MathUtil.SmoothStepInv(0.1, 1.0, elz);
                            if (innerCov > 0.01) col = MathUtil.BlendArgb(col, sctx.EarInner, innerCov);
                        }
                    }
                }
                return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
            }

            if (part == PartTail)
            {
                if (sctx.Species == PetSpecies.Bunny || sctx.Species == PetSpecies.Panda || sctx.Species == PetSpecies.Corgi)
                    col = sctx.BodyBelly;
                else
                {
                    double tailU = MathUtil.Clamp01(((wx - worldTailBase.X) * worldTailDir.X + (wy - worldTailBase.Y) * worldTailDir.Y + (z - worldTailBase.Z) * worldTailDir.Z) * sctx.InvTailLen);
                    if (sctx.Species == PetSpecies.RedPanda)
                        col = MathUtil.BlendArgb(col, sctx.PawCol, MathUtil.SmoothStepInv(-0.15, 2.2222222222222223, Math.Sin(tailU * Math.PI * 7.2)) * 0.92);
                    else if (sctx.Species == PetSpecies.Fox)
                        col = MathUtil.BlendArgb(col, sctx.BodyBelly, MathUtil.SmoothStepInv(0.55, 4.3478260869565215, tailU));
                    else if (sctx.TorsoPatMode == 2)
                        col = MathUtil.BlendArgb(col, sctx.StripeCol, MathUtil.SmoothStepInv(0.1, 2.5, Math.Sin(tailU * Math.PI * 6.0)) * 0.75);
                    else
                        col = MathUtil.BlendArgb(col, sctx.BodyBelly, MathUtil.SmoothStepInv(0.60, 2.857142857142857, tailU) * 0.75);
                }
                return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
            }

            if (part == PartBeak)
            {
                col = MathUtil.Rgb(0xFFA228);
                if (ndl > 0.72f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0xFFE08C), 0.55);
                if (ndl < 0.20f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0xD26E12), 0.45);
                return col;
            }

            if (part >= PartLegFL && part <= PartLegBR)
            {
                if (sctx.Species == PetSpecies.Panda || sctx.Species == PetSpecies.RedPanda) col = sctx.PawCol;
                else
                {
                    Vec3 pw = paws[part - PartLegFL];
                    double ddx = wx - pw.X, ddy = wy - pw.Y, ddz = z - pw.Z;
                    double dFootSq = ddx * ddx + ddy * ddy + ddz * ddz;
                    if (dFootSq < 33.64)
                        col = MathUtil.BlendArgb(col, sctx.PawCol, MathUtil.SmoothStepInv(5.8, -0.2631578947368421, Math.Sqrt(dFootSq)) * 0.72);
                }
                return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
            }

            if (part >= PartPawFL && part <= PartPawBR)
            {
                col = sctx.PawCol;
                if (sctx.Species != PetSpecies.Penguin)
                {
                    Vec3 pw = paws[part - PartPawFL];
                    double pdx = wx - pw.X, pdy = wy - pw.Y, pdz = z - pw.Z;
                    if (pdx * bodyFrame.Up.X + pdy * bodyFrame.Up.Y + pdz * bodyFrame.Up.Z < -0.9)
                    {
                        double plx = pdx * bodyFrame.Right.X + pdy * bodyFrame.Right.Y + pdz * bodyFrame.Right.Z;
                        double plz = pdx * bodyFrame.Forward.X + pdy * bodyFrame.Forward.Y + pdz * bodyFrame.Forward.Z;
                        if (plx * plx + plz * plz < 6.8) return sctx.PadCol;
                    }
                }
                return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
            }

            if (part == PartTopper)
            {
                col = sctx.TopMain;
                if (sctx.Topper == TopperKind.Strawberry)
                {
                    Vec3 tloc = topperFrame.ToLocal(new Vec3(wx - worldTopper.X, wy - worldTopper.Y, z - worldTopper.Z));
                    if (Math.Sin(tloc.X * 1.35) * Math.Cos(tloc.Y * 1.35 + tloc.Z * 0.85) > 0.84) return MathUtil.Rgb(0xFFF0B2);
                }
                else if (sctx.Topper == TopperKind.RubberDuck)
                {
                    Vec3 tloc = topperFrame.ToLocal(new Vec3(wx - worldTopper.X, wy - worldTopper.Y, z - worldTopper.Z));
                    if (tloc.Z > 4.6)
                    {
                        double dex = Math.Abs(tloc.X) - 2.6, dey = tloc.Y - 11.2;
                        if (dex * dex + dey * dey < 1.0) return MathUtil.Rgb(0x2B1B14);
                    }
                }
                if (ndl > 0.76f) return MathUtil.BlendArgb(col, sctx.TopHi, MathUtil.SmoothStepInv(0.76, 7.142857142857143, ndl) * 0.68);
                if (ndl < 0.16f) return MathUtil.BlendArgb(col, sctx.TopLo, MathUtil.SmoothStepInv(0.16, -4.166666666666667, ndl) * 0.48);
                return col;
            }

            if (part == PartTopperSub)
            {
                col = sctx.TopSub;
                if (sctx.Topper == TopperKind.OnsenTowel)
                {
                    Vec3 tloc = topperFrame.ToLocal(new Vec3(wx - worldTopper.X, wy - worldTopper.Y, z - worldTopper.Z));
                    col = MathUtil.BlendArgb(col, MathUtil.Rgb(0xE2D6C8), MathUtil.SmoothStepInv(0.9, -1.3333333333333333, Math.Abs(tloc.Y - 2.5)) * 0.35);
                }
                if (ndl < 0.18f) col = MathUtil.BlendArgb(col, MathUtil.Rgb(0xD8C6B4), MathUtil.SmoothStepInv(0.18, -4.166666666666667, ndl) * 0.36);
                return col;
            }

            if (part == PartTopperLeaf)
            {
                col = sctx.TopLeaf;
                if (ndl > 0.65f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0xC2F282), 0.42);
                if (ndl < 0.14f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0x326E30), 0.42);
                return col;
            }

            if (part == PartMelon)
            {
                double mdx = wx - worldMelon.X, mdy = wy - worldMelon.Y, mdz = z - worldMelon.Z;
                double mlx = mdx * bodyFrame.Right.X + mdy * bodyFrame.Right.Y + mdz * bodyFrame.Right.Z;
                double mly = mdx * bodyFrame.Up.X + mdy * bodyFrame.Up.Y + mdz * bodyFrame.Up.Z;
                double mlz = mdx * bodyFrame.Forward.X + mdy * bodyFrame.Forward.Y + mdz * bodyFrame.Forward.Z;
                double stripe = Math.Sin((Math.Atan2(mlx, mlz) + sctx.MelonSpin) * 5.0 + Math.Sin(mly * 0.7) * 0.7);
                col = MathUtil.BlendArgb(MathUtil.Rgb(0x7AC967), MathUtil.Rgb(0x2C7A3E), MathUtil.SmoothStepInv(-0.05, 3.3333333333333335, stripe));
                if (ndl > 0.78f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0xE2FAD5), 0.45);
                if (ndl < 0.16f) return MathUtil.BlendArgb(col, MathUtil.Rgb(0x1D5029), 0.42);
                return col;
            }

            return ApplyCelShade(col, ndl, sctx.BodyHi, sctx.BodyLo);
        }

        static void GetTopperColors(TopperKind kind, out int main, out int sub, out int leaf, out int hi, out int lo)
        {
            switch (kind)
            {
                case TopperKind.OnsenTowel: main = MathUtil.Rgb(0xFCD246); sub = MathUtil.Rgb(0xFFFDF8); leaf = MathUtil.Rgb(0x55B24C); hi = MathUtil.Rgb(0xFFF7BE); lo = MathUtil.Rgb(0xD8A31E); break;
                case TopperKind.RubberDuck: main = MathUtil.Rgb(0xFFDC45); sub = MathUtil.Rgb(0xFA8228); leaf = MathUtil.Rgb(0x55B24C); hi = MathUtil.Rgb(0xFFF8BE); lo = MathUtil.Rgb(0xDBA51C); break;
                case TopperKind.Strawberry: main = MathUtil.Rgb(0xF2475B); sub = MathUtil.Rgb(0xFFF0B4); leaf = MathUtil.Rgb(0x52B054); hi = MathUtil.Rgb(0xFFA8B4); lo = MathUtil.Rgb(0xB82438); break;
                case TopperKind.MatchaDango: main = MathUtil.Rgb(0xFFBAC8); sub = MathUtil.Rgb(0xFFFBF2); leaf = MathUtil.Rgb(0x88C464); hi = MathUtil.Rgb(0xFFEAF0); lo = MathUtil.Rgb(0xD68295); break;
                case TopperKind.PuddingCherry: main = MathUtil.Rgb(0xEC354B); sub = MathUtil.Rgb(0xFFF2C8); leaf = MathUtil.Rgb(0x54AB4A); hi = MathUtil.Rgb(0xFFB4BE); lo = MathUtil.Rgb(0xA61C2E); break;
                case TopperKind.GoldTangerine: case TopperKind.Crown: case TopperKind.Halo: case TopperKind.Star:
                    main = MathUtil.Rgb(0xFFD248); sub = kind == TopperKind.Crown ? MathUtil.Rgb(0xEE3C56) : MathUtil.Rgb(0x784C28);
                    leaf = MathUtil.Rgb(0x5AC25C); hi = MathUtil.Rgb(0xFFF9D0); lo = MathUtil.Rgb(0xD29216); break;
                case TopperKind.SakuraFlower: main = MathUtil.Rgb(0xFFBCD0); sub = MathUtil.Rgb(0xFFE062); leaf = MathUtil.Rgb(0x6AB862); hi = MathUtil.Rgb(0xFFEDF2); lo = MathUtil.Rgb(0xDF859F); break;
                case TopperKind.Bow: main = MathUtil.Rgb(0xFF7B9C); sub = MathUtil.Rgb(0xFFD4E0); leaf = MathUtil.Rgb(0x54B34C); hi = MathUtil.Rgb(0xFFD0DE); lo = MathUtil.Rgb(0xCE4A6E); break;
                case TopperKind.LeafSprout: main = MathUtil.Rgb(0x78CE5C); sub = MathUtil.Rgb(0xFFF3C4); leaf = MathUtil.Rgb(0x64C250); hi = MathUtil.Rgb(0xD2FAAC); lo = MathUtil.Rgb(0x3B8834); break;
                case TopperKind.BeeAntenna: main = MathUtil.Rgb(0xF6C244); sub = MathUtil.Rgb(0xFFFDF6); leaf = MathUtil.Rgb(0x54B34C); hi = MathUtil.Rgb(0xFFF6C6); lo = MathUtil.Rgb(0xD09018); break;
                default: main = MathUtil.Rgb(0xFA8D28); sub = MathUtil.Rgb(0x754A2A); leaf = MathUtil.Rgb(0x54B34C); hi = MathUtil.Rgb(0xFFD998); lo = MathUtil.Rgb(0xCA5E14); break;
            }
        }

        static int PremultiplyArgb(int r, int g, int b, int a)
        {
            return (a << 24) | (((r * a) / 255) << 16) | (((g * a) / 255) << 8) | ((b * a) / 255);
        }

        unsafe void DrawSmoothHandDrawnInkRaw(int* pPix, PetSpec spec)
        {
            if (curMaxX < curMinX || curMaxY < curMinY) return;

            int r = (spec.Outline >> 16) & 255, g = (spec.Outline >> 8) & 255, b = spec.Outline & 255;
            bool thickMode = unitScale >= 1.12f;
            int inkCard = PremultiplyArgb(r, g, b, 248);
            int inkDiag2 = PremultiplyArgb(r, g, b, thickMode ? 235 : 195);
            int inkDiag1 = PremultiplyArgb(r, g, b, thickMode ? 185 : 135);
            int inkFar = PremultiplyArgb(r, g, b, 92);

            int wStride = width, wStride2 = width * 2;
            int oy0 = curMinY - 2; if (oy0 < 2) oy0 = 2;
            int oy1 = curMaxY + 2; if (oy1 > height - 3) oy1 = height - 3;
            int ox0 = curMinX - 2; if (ox0 < 2) ox0 = 2;
            int ox1 = curMaxX + 2; if (ox1 > width - 3) ox1 = width - 3;

            fixed (byte* pPart = partBuf)
            fixed (short* pOutMin = prevRowMinX)
            fixed (short* pOutMax = prevRowMaxX)
            {
                for (int y = oy0; y <= oy1; y++)
                {
                    int rx0 = pOutMin[y], rx1 = pOutMax[y];
                    if (rx0 > rx1) continue;
                    int off = y * wStride + rx0;
                    byte* bp = pPart + off;
                    int* ip = pPix + off;

                    for (int x = rx0; x <= rx1; x++, bp++, ip++)
                    {
                        if (*bp != 0) continue;
                        if ((byte)(bp[-1] - 1) < 249 || (byte)(bp[1] - 1) < 249 ||
                            (byte)(bp[-wStride] - 1) < 249 || (byte)(bp[wStride] - 1) < 249)
                        {
                            *bp = PartOutline; *ip = inkCard; continue;
                        }
                        int diag = 0;
                        if ((byte)(bp[-wStride - 1] - 1) < 249) diag++;
                        if ((byte)(bp[-wStride + 1] - 1) < 249) diag++;
                        if ((byte)(bp[wStride - 1] - 1) < 249) diag++;
                        if ((byte)(bp[wStride + 1] - 1) < 249) diag++;
                        if (diag > 0) { *bp = PartOutline; *ip = diag >= 2 ? inkDiag2 : inkDiag1; }
                        else if (thickMode &&
                            ((byte)(bp[-2] - 1) < 249 || (byte)(bp[2] - 1) < 249 ||
                             (byte)(bp[-wStride2] - 1) < 249 || (byte)(bp[wStride2] - 1) < 249))
                        {
                            *bp = PartOutline; *ip = inkFar;
                        }
                    }
                }
                curMinX = ox0; curMaxX = ox1; curMinY = oy0; curMaxY = oy1;
            }
        }

        static bool IsInkBoundaryPair(byte a, byte b)
        {
            bool aTop = a >= PartTopper && a <= PartTopperLeaf;
            bool bTop = b >= PartTopper && b <= PartTopperLeaf;
            if (aTop != bTop || (aTop && a != b)) return true;
            if ((a == PartMelon) != (b == PartMelon) || (a == PartBeak) != (b == PartBeak) || (a == PartTail) != (b == PartTail)) return true;
            if ((a == PartFlipperL || a == PartFlipperR) != (b == PartFlipperL || b == PartFlipperR)) return true;
            return (a == PartEarL || a == PartEarR) != (b == PartEarL || b == PartEarR);
        }

        unsafe void DrawGroundAndOnsenRippleRaw(int* pPix, CapyPose pose)
        {
            double edgeSideFade = pose.EdgePeekMode
                ? (1.0 - MathUtil.SmoothStep(0.15, 0.75, Math.Abs(pose.EdgePeekTiltRad)))
                : 1.0;
            double hopFactor = MathUtil.Clamp01(1.0 - pose.Offset.Y / 44.0) * edgeSideFade;
            bool showRipple = pose.SteamLevel > 0.45 && hopFactor > 0.85;
            if (hopFactor < 0.08 && !showRipple)
            {
                prevMinX = curMinX; prevMaxX = curMaxX; prevMinY = curMinY; prevMaxY = curMaxY;
                return;
            }

            float maxRx = (float)((showRipple ? 42.0 : 32.0) * unitScale);
            float maxRy = (float)((showRipple ? 14.5 : 10.0) * unitScale);
            float shRx = (float)(31.0 * unitScale * (0.72 + 0.28 * hopFactor));
            float shRy = (float)(9.6 * unitScale * (0.72 + 0.28 * hopFactor));
            float cx = (float)(OriginXUnits * unitScale);
            float cy = (float)((OriginYUnits + 1.5) * unitScale);

            int sx0 = Math.Max(1, (int)(cx - maxRx - 2));
            int sx1 = Math.Min(width - 2, (int)(cx + maxRx + 2));
            int sy0 = Math.Max(1, (int)(cy - maxRy - 2));
            int sy1 = Math.Min(height - 2, (int)(cy + maxRy + 2));

            float invShRx = 1f / Math.Max(1f, shRx);
            float invShRy = 1f / Math.Max(1f, shRy);
            float maxAlpha = (float)(52.0 * hopFactor);

            double ripPhase = MathUtil.Frac(pose.FxTime * 0.48);
            double ripPhase2 = MathUtil.Frac(ripPhase + 0.5);
            float ripR1 = (float)(29.0 + ripPhase * 11.0) * unitScale;
            float ripR2 = (float)(29.0 + ripPhase2 * 11.0) * unitScale;
            float ripBand = 2.2f * unitScale, invRipBand = 1f / ripBand;
            float ripSin1 = (float)Math.Sin(ripPhase * Math.PI) * (float)pose.SteamLevel * 125f;
            float ripSin2 = (float)Math.Sin(ripPhase2 * Math.PI) * (float)pose.SteamLevel * 125f;

            fixed (byte* pPart = partBuf)
            fixed (short* pOutMin = prevRowMinX)
            fixed (short* pOutMax = prevRowMaxX)
            {
                if (!showRipple)
                {
                    for (int y = sy0; y <= sy1; y++)
                    {
                        float dySh = (y - cy) * invShRy, dySh2 = dySh * dySh;
                        if (dySh2 >= 1f) continue;
                        float halfX = shRx * (float)Math.Sqrt(1f - dySh2);
                        int rx0 = ScanStart(cx - halfX); if (rx0 < sx0) rx0 = sx0;
                        int rx1 = (int)(cx + halfX); if (rx1 > sx1) rx1 = sx1;
                        if (rx0 > rx1) continue;
                        if (rx0 < pOutMin[y]) pOutMin[y] = (short)rx0;
                        if (rx1 > pOutMax[y]) pOutMax[y] = (short)rx1;

                        int off = y * width + rx0;
                        byte* bp = pPart + off;
                        int* ip = pPix + off;
                        float dxSh = (rx0 - cx) * invShRx;
                        for (int x = rx0; x <= rx1; x++, dxSh += invShRx, bp++, ip++)
                        {
                            if (*bp != 0) continue;
                            float d2 = dxSh * dxSh + dySh2;
                            if (d2 >= 1f) continue;
                            float fade = 1f - d2;
                            int a = (int)(fade * fade * maxAlpha);
                            if (a > 1)
                                *ip = (a << 24) | ((((62 * a + 1) * 257) >> 16) << 16) | ((((42 * a + 1) * 257) >> 16) << 8) | (((26 * a + 1) * 257) >> 16);
                        }
                    }
                }
                else
                {
                    for (int y = sy0; y <= sy1; y++)
                    {
                        float dySh = (y - cy) * invShRy, dySh2 = dySh * dySh;
                        float dyRip = (y - cy) * 2.9f, dyRip2 = dyRip * dyRip;
                        if (sx0 < pOutMin[y]) pOutMin[y] = (short)sx0;
                        if (sx1 > pOutMax[y]) pOutMax[y] = (short)sx1;
                        int off = y * width + sx0;
                        byte* bp = pPart + off;
                        int* ip = pPix + off;

                        for (int x = sx0; x <= sx1; x++, bp++, ip++)
                        {
                            if (*bp != 0) continue;
                            int outA = 0, outR = 0, outG = 0, outB = 0;
                            if (dySh2 < 1f)
                            {
                                float dxSh = (x - cx) * invShRx, d2 = dxSh * dxSh + dySh2;
                                if (d2 < 1f) { float fade = 1f - d2; outA = (int)(fade * fade * maxAlpha); outR = 62; outG = 42; outB = 26; }
                            }
                            float dxRip = x - cx;
                            float rr = (float)Math.Sqrt(dxRip * dxRip + dyRip2);
                            float d1 = Math.Abs(rr - ripR1), d2r = Math.Abs(rr - ripR2);
                            float a1 = d1 < ripBand ? (1f - d1 * invRipBand) * ripSin1 : 0f;
                            float a2 = d2r < ripBand ? (1f - d2r * invRipBand) * ripSin2 : 0f;
                            float ripA = a1 > a2 ? a1 : a2;
                            if (ripA > outA) { outA = (int)ripA; outR = 165; outG = 212; outB = 232; }
                            if (outA > 1)
                                *ip = (outA << 24) | ((((outR * outA + 1) * 257) >> 16) << 16) | ((((outG * outA + 1) * 257) >> 16) << 8) | (((outB * outA + 1) * 257) >> 16);
                        }
                    }
                }
            }

            if (sx0 < curMinX) curMinX = sx0; if (sx1 > curMaxX) curMaxX = sx1;
            if (sy0 < curMinY) curMinY = sy0; if (sy1 > curMaxY) curMaxY = sy1;
            prevMinX = curMinX; prevMaxX = curMaxX; prevMinY = curMinY; prevMaxY = curMaxY;
        }

        internal bool SeparateSpeech { get; set; }
        int spriteTop;

        // 模型的范围已含描边和地面。贴图与额外特效可能超出它，保守使用整幅尺寸。
        internal Rectangle PaintedBounds(CapyPose pose)
        {
            if (lastRenderedSprite || HasActiveOverlays(pose) || prevMinX > prevMaxX || prevMinY > prevMaxY)
                return new Rectangle(0, 0, width, height);
            return Rectangle.FromLTRB(prevMinX, prevMinY, prevMaxX + 1, prevMaxY + 1);
        }

        // 画布上方有动作留白。优先贴近头顶，只在宠物跳起或举起道具时向上让位。
        internal Rectangle SpeechBounds(Point position)
        {
            int top = lastRenderedSprite ? spriteTop : Math.Min(height * 3 / 8, curMinY);
            int bottom = Math.Max(height * 4 / 5, lastRenderedSprite ? 0 : curMaxY);
            return new Rectangle(position.X, position.Y + top, width, bottom - top);
        }

        bool HasActiveOverlays(CapyPose pose)
        {
            return pose.CarryLevel > 0.04 || pose.TopperOffset.Y > 8.0 || pose.SteamLevel > 0.05 || pose.HeartLevel > 0.05 ||
                   pose.DizzyLevel > 0.05 || pose.SleepLevel > 0.05 ||
                   pose.TurboLevel > 0.25 || pose.ThinkLevel > 0.05 ||
                   (!SeparateSpeech && (pose.SqueakLevel > 0.08 || !string.IsNullOrEmpty(pose.BubbleText))) ||
                   pose.MusicLevel > 0.05 || pose.SnackLevel > 0.05 || pose.NodJoltLevel > 0.05 || pose.SparkleLevel > 0.05 ||
                   (pose.ImpactAlpha > 0.05 && pose.ImpactPaw != 0) ||
                   pose.WorkState != PetWorkState.None || pose.SwarmHelperCount > 0 || pose.FeedLevel > 0.08;
        }

        static float ClampF(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        void SetPen(Color col, float w) { reusablePen.Color = col; reusablePen.Width = w; }

        void SetQuadPath(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        {
            reusablePath.Reset();
            reusablePath.AddLine(x0, y0, x1, y1);
            reusablePath.AddLine(x1, y1, x2, y2);
            reusablePath.AddLine(x2, y2, x3, y3);
            reusablePath.CloseFigure();
        }

        void DrawCarryMarks(Graphics g, PointF head, double time, float amount)
        {
            float u = unitScale;
            float pulse = (float)Math.Sin(time * 12.0);
            float x = head.X + 23f * u, y = head.Y - (12f + 3f * pulse) * u;
            float radius = 3.0f * u;
            reusablePath.Reset();
            reusablePath.AddBezier(x - radius * 0.4f, y - radius * 2.1f, x + radius * 2.5f, y + radius, x - radius * 1.8f, y + 2.1f * radius, x - radius * 0.4f, y - radius * 2.1f);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb((int)(240 * amount), 111, 197, 232);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb((int)(230 * amount), 250, 253, 255), Math.Max(0.85f, 0.95f * u));
            g.DrawPath(reusablePen, reusablePath);
            x = head.X - (23f + 1.4f * pulse) * u;
            y = head.Y - 10f * u;
            SetPen(Color.FromArgb((int)(240 * amount), 244, 158, 64), 2.3f * u);
            g.DrawLine(reusablePen, x, y, x - 4.3f * u, y - 4.8f * u);
            g.DrawLine(reusablePen, x - 1.8f * u, y + 5f * u, x - 7.3f * u, y + 4f * u);
        }

        bool DrawOverlays(Graphics g, CapyPose pose)
        {
            if (g == null || !HasActiveOverlays(pose)) return false;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            PointF headPx = ProjectPointToPixel(worldHead);
            PointF topPx = ProjectPointToPixel(worldTopper);
            PointF crownPx = ProjectPointToPixel(worldCrown);
            PointF centerPx = ProjectPointToPixel(worldCenter);
            double t = pose.FxTime;
            bool sidewaysPeek = pose.EdgePeekMode && Math.Abs(pose.EdgePeekTiltRad) > 0.25;
            float faceDir = pose.EdgePeekMode
                ? (pose.EdgeDockOnLeft ? 1f : -1f)
                : (Math.Sin(pose.Yaw) < -0.10 ? -1f : 1f);

            if (pose.CarryLevel > 0.04) DrawCarryMarks(g, headPx, t, (float)pose.CarryLevel);
            if (pose.FeedLevel > 0.08) DrawFeedHaloOverlay(g, pose, headPx, centerPx, faceDir, t);
            if (pose.SwarmHelperCount > 0)
            {
                PointF orbAnchor = sidewaysPeek
                    ? new PointF(headPx.X + faceDir * 5.0f * unitScale, headPx.Y - 12.0f * unitScale)
                    : crownPx;
                DrawSwarmHelperOrbs(g, pose.SwarmHelperCount, orbAnchor, t);
            }
            if (pose.SnackLevel > 0.05) DrawSnackBiscuitOverlay(g, pose.SnackLevel, t);
            if (pose.MusicLevel > 0.05) DrawMusicNotesOverlay(g, headPx, topPx, pose.MusicLevel, t);
            if (pose.NodJoltLevel > 0.05) DrawNodJoltOverlay(g, headPx, topPx, pose.NodJoltLevel, t);
            if (pose.SparkleLevel > 0.05 && pose.WorkState != PetWorkState.PeerPing && pose.WorkState != PetWorkState.PeerSend)
                DrawCuriousSparkleOverlay(g, headPx, topPx, pose.SparkleLevel, t);

            if (pose.TopperOffset.Y > 8.0)
            {
                int alpha = (int)(MathUtil.Clamp01((pose.TopperOffset.Y - 8.0) / 14.0) * 180);
                SetPen(Color.FromArgb(alpha, 128, 92, 66), Math.Max(1.3f, 1.5f * unitScale));
                float midY = (topPx.Y + crownPx.Y) * 0.5f;
                g.DrawLine(reusablePen, topPx.X - 6f * unitScale, midY - 4f * unitScale, topPx.X - 4.5f * unitScale, midY + 4f * unitScale);
                g.DrawLine(reusablePen, topPx.X + 6f * unitScale, midY - 4f * unitScale, topPx.X + 4.5f * unitScale, midY + 4f * unitScale);
            }

            if (pose.SteamLevel > 0.05)
            {
                for (int i = 0; i < 3; i++)
                {
                    double phase = MathUtil.Frac(t * 0.52 + i * 0.33);
                    float alpha = (float)(Math.Sin(phase * Math.PI) * pose.SteamLevel * 195.0);
                    if (alpha < 8f) continue;
                    float bx = topPx.X + (i - 1) * 15f * unitScale;
                    float by = topPx.Y - 12f * unitScale - (float)(phase * 20.0 * unitScale);
                    float sw = (float)(Math.Sin(phase * 6.0 + i * 2.1) * 3.8 * unitScale);
                    SetPen(Color.FromArgb((int)(alpha * 0.55f), 166, 186, 206), Math.Max(2.8f, 3.8f * unitScale));
                    g.DrawBezier(reusablePen, bx, by + 9f * unitScale, bx + sw, by + 4.5f * unitScale, bx - sw, by, bx + sw * 0.5f, by - 5.5f * unitScale);
                    SetPen(Color.FromArgb((int)alpha, 255, 253, 248), Math.Max(1.4f, 1.9f * unitScale));
                    g.DrawBezier(reusablePen, bx, by + 9f * unitScale, bx + sw, by + 4.5f * unitScale, bx - sw, by, bx + sw * 0.5f, by - 5.5f * unitScale);
                }
            }

            if (pose.HeartLevel > 0.05)
            {
                for (int i = 0; i < 3; i++)
                {
                    double phase = MathUtil.Frac(t * 0.72 + i * 0.37);
                    float alpha = (float)(Math.Sin(phase * Math.PI) * pose.HeartLevel * 235.0);
                    if (alpha < 10f) continue;
                    float hx = headPx.X + (float)((i - 1) * 21.0 + Math.Sin(phase * 5.0 + i) * 5.0) * unitScale;
                    float hy = topPx.Y - 10f * unitScale - (float)(phase * 26.0 * unitScale);
                    DrawMiniHeart(g, hx, hy, (float)((4.5 + (i & 1) * 1.3) * unitScale), Color.FromArgb((int)alpha, 255, 110, 128));
                }
            }

            if (pose.DizzyLevel > 0.05)
            {
                int alpha = (int)(pose.DizzyLevel * 245);
                for (int i = 0; i < 3; i++)
                {
                    double ang = t * 4.8 + i * (MathUtil.TwoPi / 3.0);
                    DrawMiniStar(g, headPx.X + (float)(Math.Cos(ang) * 22.0 * unitScale),
                        headPx.Y - 19f * unitScale + (float)(Math.Sin(ang) * 7.5 * unitScale),
                        4.9f * unitScale, Color.FromArgb(alpha, 248, 188, 38));
                }
            }

            if (pose.SleepLevel > 0.05)
            {
                for (int i = 0; i < 2; i++)
                {
                    double phase = MathUtil.Frac(t * 0.42 + i * 0.5);
                    int alpha = (int)(Math.Sin(phase * Math.PI) * pose.SleepLevel * 220);
                    if (alpha < 10) continue;
                    reusableBrush.Color = Color.FromArgb(alpha, 95, 128, 188);
                    g.DrawString(i == 0 ? "z" : "Z", zzzFont, reusableBrush,
                        headPx.X + (15f + (float)(phase * 14.0)) * unitScale,
                        headPx.Y - (14f + (float)(phase * 22.0)) * unitScale, centerFormat);
                }
            }

            if (pose.TurboLevel > 0.25)
            {
                double str = MathUtil.SmoothStep(0.25, 0.90, pose.TurboLevel);
                int alpha = (int)(str * 210);
                if (alpha > 12)
                {
                    PointF rumpPx = ProjectPointToPixel(worldHips - bodyFrame.Forward * 14.0);
                    float dirX = (float)(-bodyFrame.Forward.X), dirY = (float)(-bodyFrame.Forward.Y);
                    float len = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
                    if (len < 0.15f) { dirX = -1f; dirY = 0f; } else { dirX /= len; dirY /= len; }
                    float perpX = -dirY, perpY = dirX;
                    SetPen(Color.FromArgb(alpha, 244, 152, 54), Math.Max(1.6f, 2.1f * unitScale));
                    for (int k = -1; k <= 1; k++)
                    {
                        float off = (6f + (float)MathUtil.Frac(t * 5.5 + (k + 1) * 0.31) * 14f) * unitScale;
                        float spread = k * 8.5f * unitScale;
                        float x0 = rumpPx.X + dirX * off + perpX * spread, y0 = rumpPx.Y + dirY * off + perpY * spread;
                        float seg = (9f + (float)str * 9f) * unitScale;
                        g.DrawLine(reusablePen, x0, y0, x0 + dirX * seg, y0 + dirY * seg);
                    }
                }
            }

            bool showCustomBubble = !string.IsNullOrEmpty(pose.BubbleText);
            if (!SeparateSpeech && (showCustomBubble || pose.SqueakLevel > 0.08))
            {
                string txt = showCustomBubble ? pose.BubbleText : I18n.T("咕噜!", "Purr!");
                if (txt.Length > 14) txt = txt.Substring(0, 13) + "…";
                int alpha = showCustomBubble ? 245 : (int)(MathUtil.Clamp01(pose.SqueakLevel * 1.4) * 245);
                // 桌宠缩小时字仍需可读。按实测文字宽度留白，避免每帧重新测量。
                if (measuredBubble != txt)
                {
                    measuredBubble = txt;
                    bubbleTextWidth = (float)Math.Ceiling(g.MeasureString(txt, bubbleFont).Width);
                }
                float bw = Math.Min(width - 4f, Math.Max(44f * unitScale, bubbleTextWidth + 12f));
                float bh = Math.Max(bubbleFont.Height + 4f, 21f * unitScale);
                float bx = ClampF(headPx.X - bw * 0.35f, 2f, width - bw - 2f);
                float by = Math.Max(2f, topPx.Y - bh - 14f * unitScale);
                SetRoundedRectPath(bx, by, bw, bh, Math.Max(7f, 9f * unitScale));
                reusableBrush.Color = Color.FromArgb(alpha, 255, 250, 238);
                g.FillPath(reusableBrush, reusablePath);
                SetPen(Color.FromArgb(alpha, showCustomBubble ? 216 : 122, showCustomBubble ? 118 : 80, 48), Math.Max(1.3f, 1.55f * unitScale));
                g.DrawPath(reusablePen, reusablePath);
                reusableBrush.Color = Color.FromArgb(alpha, 78, 48, 30);
                g.DrawString(txt, bubbleFont, reusableBrush, new RectangleF(bx + 3f, by, bw - 6f, bh), centerFormat);
            }

            if (pose.ImpactAlpha > 0.05 && pose.ImpactPaw != 0)
            {
                SetPen(Color.FromArgb((int)(MathUtil.Clamp01(pose.ImpactAlpha) * 225), 240, 138, 46), Math.Max(1.5f, 1.8f * unitScale));
                for (int p = 0; p < 2; p++)
                {
                    if ((pose.ImpactPaw & (1 << p)) == 0) continue;
                    PointF pp = ProjectPointToPixel(paws[p]);
                    double baseAng = p == 0 ? 0.35 : (Math.PI - 0.35), step = p == 0 ? 0.50 : -0.50;
                    for (int k = -1; k <= 1; k++)
                    {
                        double ang = baseAng + k * step;
                        float ca = (float)Math.Cos(ang), sa = (float)Math.Sin(ang);
                        g.DrawLine(reusablePen, pp.X + ca * 7.8f * unitScale, pp.Y + sa * 7.8f * unitScale, pp.X + ca * 12.2f * unitScale, pp.Y + sa * 12.2f * unitScale);
                    }
                }
            }

            switch (pose.WorkState)
            {
                case PetWorkState.Typing: DrawTypingOverlay(g, headPx, faceDir, sidewaysPeek, t); break;
                case PetWorkState.Searching: DrawSearchingOverlay(g, headPx, faceDir, t); break;
                case PetWorkState.Waiting: DrawWaitingOverlay(g, headPx, faceDir, sidewaysPeek, t); break;
                case PetWorkState.Done: DrawDoneOverlay(g, headPx, topPx, faceDir, sidewaysPeek, t); break;
                case PetWorkState.PeerPing: DrawPeerPingOverlay(g, headPx, faceDir, sidewaysPeek, t); break;
                case PetWorkState.PeerSend: DrawPeerSendOverlay(g, headPx, faceDir, sidewaysPeek, t); break;
            }
            return true;
        }

        // 0-alloc warm terracotta/honey floating musical notes for Dance action
        void DrawMusicNotesOverlay(Graphics g, PointF headPx, PointF topPx, double level, double t)
        {
            float s = unitScale;
            for (int i = 0; i < 3; i++)
            {
                double phase = MathUtil.Frac(t * 0.68 + i * 0.34);
                int alpha = (int)(Math.Sin(phase * Math.PI) * MathUtil.Clamp01(level) * 238.0);
                if (alpha < 14) continue;

                float side = (i == 0) ? -1f : (i == 1 ? 1f : -0.35f);
                float nx = ClampF(headPx.X + side * 24.0f * s + (float)(Math.Sin(phase * 5.2 + i * 1.9) * 5.0 * s), 8f * s, width - 10f * s);
                float ny = ClampF(topPx.Y - 4.0f * s - (float)(phase * 25.0 * s), 10f * s, height - 10f * s);

                Color col = i == 0 ? Color.FromArgb(alpha, 224, 120, 66)
                          : (i == 1 ? Color.FromArgb(alpha, 232, 168, 56) : Color.FromArgb(alpha, 240, 128, 128));
                float rx = 2.9f * s, ry = 2.2f * s, stemH = 9.2f * s;
                reusableBrush.Color = col;
                g.FillEllipse(reusableBrush, nx - rx, ny - ry, rx * 2f, ry * 2f);
                SetPen(col, Math.Max(1.3f, 1.6f * s));
                g.DrawLine(reusablePen, nx + rx * 0.72f, ny - 0.5f * s, nx + rx * 0.72f, ny - stemH);
                reusablePath.Reset();
                reusablePath.AddBezier(
                    nx + rx * 0.72f, ny - stemH,
                    nx + rx * 0.72f + 4.4f * s, ny - stemH + 1.4f * s,
                    nx + rx * 0.72f + 4.8f * s, ny - stemH + 4.2f * s,
                    nx + rx * 0.72f + 1.8f * s, ny - stemH + 5.2f * s);
                g.DrawPath(reusablePen, reusablePath);
            }
        }

        // 0-alloc warm golden honey-biscuit held between paws + tiny falling crumbs for Snack action
        void DrawSnackBiscuitOverlay(Graphics g, double level, double t)
        {
            double lv = MathUtil.Clamp01(level);
            int alpha = (int)(lv * 250.0);
            if (alpha < 14) return;

            float s = unitScale;
            PointF anchor = ProjectPointToPixel((paws[0] + paws[1]) * 0.5 + bodyFrame.Forward * 3.4 + bodyFrame.Up * 2.2);
            float cx = ClampF(anchor.X, 12f * s, width - 12f * s);
            float cy = ClampF(anchor.Y, 12f * s, height - 12f * s);
            float rx = 6.8f * s * (float)(0.75 + 0.25 * lv);
            float ry = 5.6f * s * (float)(0.75 + 0.25 * lv);

            // Warm toasted honey-biscuit body & crisp hand-drawn crust
            reusableBrush.Color = Color.FromArgb(alpha, 244, 192, 102);
            g.FillEllipse(reusableBrush, cx - rx, cy - ry, rx * 2f, ry * 2f);
            reusableBrush.Color = Color.FromArgb((int)(alpha * 0.75), 255, 228, 168);
            g.FillEllipse(reusableBrush, cx - rx * 0.62f, cy - ry * 0.66f, rx * 0.95f, ry * 0.62f);
            SetPen(Color.FromArgb(alpha, 164, 102, 46), Math.Max(1.2f, 1.45f * s));
            g.DrawEllipse(reusablePen, cx - rx, cy - ry, rx * 2f, ry * 2f);

            // Tiny toasted sesame/choc chips on cookie
            reusableBrush.Color = Color.FromArgb(alpha, 122, 72, 36);
            float dot = 1.15f * s;
            g.FillEllipse(reusableBrush, cx - 2.6f * s - dot, cy - 0.8f * s - dot, dot * 2f, dot * 2f);
            g.FillEllipse(reusableBrush, cx + 1.8f * s - dot, cy - 1.5f * s - dot, dot * 2f, dot * 2f);
            g.FillEllipse(reusableBrush, cx + 0.4f * s - dot, cy + 1.8f * s - dot, dot * 2f, dot * 2f);

            // Tiny happy crumbs falling gently below the biscuit
            for (int i = 0; i < 3; i++)
            {
                double ph = MathUtil.Frac(t * 1.45 + i * 0.33);
                int ca = (int)(Math.Sin(ph * Math.PI) * lv * 225.0);
                if (ca < 12) continue;
                float crx = ClampF(cx + (i - 1) * 4.4f * s + (float)(Math.Sin(ph * 4.0 + i) * 1.6 * s), 4f * s, width - 4f * s);
                float cry = ClampF(cy + ry + (float)(ph * 12.0 * s), 4f * s, height - 4f * s);
                float cr = (1.1f + (i & 1) * 0.45f) * s;
                reusableBrush.Color = Color.FromArgb(ca, 232, 168, 76);
                g.FillEllipse(reusableBrush, crx - cr, cry - cr, cr * 2f, cr * 2f);
            }
        }

        // 0-alloc tiny warm startled '!' wake spark for NodOff jolt
        void DrawNodJoltOverlay(Graphics g, PointF headPx, PointF topPx, double level, double t)
        {
            double lv = MathUtil.Clamp01(level);
            int alpha = (int)(lv * 248.0);
            if (alpha < 14) return;

            float s = unitScale;
            float pop = (float)(0.85 + 0.20 * Math.Sin(t * 18.0));
            float jx = ClampF(headPx.X + 20.0f * s, 10f * s, width - 10f * s);
            float jy = ClampF(topPx.Y - 4.0f * s, 12f * s, height - 14f * s);

            // Soft cream halo behind '!' so it stays crisp on any wallpaper
            float hr = 8.4f * s * pop;
            reusableBrush.Color = Color.FromArgb((int)(alpha * 0.85), 255, 250, 238);
            g.FillEllipse(reusableBrush, jx - hr, jy - hr, hr * 2f, hr * 2f);
            SetPen(Color.FromArgb(alpha, 232, 114, 62), Math.Max(1.2f, 1.4f * s));
            g.DrawEllipse(reusablePen, jx - hr, jy - hr, hr * 2f, hr * 2f);

            // Warm terracotta '!' stroke & dot
            SetPen(Color.FromArgb(alpha, 224, 92, 48), Math.Max(2.0f, 2.5f * s));
            g.DrawLine(reusablePen, jx, jy - 4.4f * s, jx, jy + 0.8f * s);
            float dr = 1.45f * s;
            reusableBrush.Color = Color.FromArgb(alpha, 224, 92, 48);
            g.FillEllipse(reusableBrush, jx - dr, jy + 3.8f * s - dr, dr * 2f, dr * 2f);
        }

        // 0-alloc subtle warm honey-gold 4-point curious sparkles for HeadTilt action
        void DrawCuriousSparkleOverlay(Graphics g, PointF headPx, PointF topPx, double level, double t)
        {
            double lv = MathUtil.Clamp01(level);
            float s = unitScale;
            for (int i = 0; i < 2; i++)
            {
                double twinkle = 0.55 + 0.45 * Math.Sin(t * 6.5 + i * 2.4);
                int alpha = (int)(lv * twinkle * 235.0);
                if (alpha < 14) continue;
                float sx = ClampF(headPx.X + (i == 0 ? 22.0f : -21.0f) * s, 8f * s, width - 8f * s);
                float sy = ClampF(topPx.Y + (i == 0 ? -4.0f : 4.0f) * s, 8f * s, height - 8f * s);
                float r = (i == 0 ? 5.2f : 3.6f) * s * (float)(0.85 + 0.25 * twinkle);
                float rIn = r * 0.28f;

                reusablePath.Reset();
                reusablePath.AddLine(sx, sy - r, sx + rIn, sy - rIn);
                reusablePath.AddLine(sx + rIn, sy - rIn, sx + r, sy);
                reusablePath.AddLine(sx + r, sy, sx + rIn, sy + rIn);
                reusablePath.AddLine(sx + rIn, sy + rIn, sx, sy + r);
                reusablePath.AddLine(sx, sy + r, sx - rIn, sy + rIn);
                reusablePath.AddLine(sx - rIn, sy + rIn, sx - r, sy);
                reusablePath.AddLine(sx - r, sy, sx - rIn, sy - rIn);
                reusablePath.CloseFigure();

                reusableBrush.Color = Color.FromArgb(alpha, 248, 192, 62);
                g.FillPath(reusableBrush, reusablePath);
            }
        }

        // Daylight-crisp warm tangerine catch-ring halo inviting file drop
        void DrawFeedHaloOverlay(Graphics g, CapyPose pose, PointF headPx, PointF centerPx, float faceDir, double t)
        {
            double str = MathUtil.SmoothStep(0.08, 0.95, pose.FeedLevel);
            if (str <= 0.02) return;
            float s = unitScale, pulse = (float)(Math.Sin(t * 5.8) * 0.5 + 0.5);
            float rx = (28.0f + pulse * 3.8f) * s, ry = (26.0f + pulse * 3.4f) * s;
            float cx = ClampF(headPx.X + faceDir * 4.5f * s, rx + 5f, width - rx - 5f);
            float cy = ClampF(headPx.Y * 0.55f + centerPx.Y * 0.45f, ry + 5f, height - ry - 5f);

            SetPen(Color.FromArgb((int)(str * 74.0), 248, 152, 52), Math.Max(4.0f, 6.0f * s));
            g.DrawEllipse(reusablePen, cx - rx, cy - ry, rx * 2f, ry * 2f);

            float baseDeg = (float)((t * 48.0) % 360.0);
            SetPen(Color.FromArgb((int)(str * 238.0), 236, 122, 34), Math.Max(1.8f, 2.5f * s));
            for (int i = 0; i < 4; i++) g.DrawArc(reusablePen, cx - rx, cy - ry, rx * 2f, ry * 2f, baseDeg + i * 90f, 54f);

            reusableBrush.Color = Color.FromArgb((int)(str * 244.0), 252, 194, 58);
            float sr = (2.1f + pulse * 1.1f) * s;
            for (int i = 0; i < 4; i++)
            {
                double ang = (baseDeg + i * 90.0 + 72.0) * (Math.PI / 180.0);
                float sx = cx + (float)(Math.Cos(ang) * (rx + 1.5f * s));
                float sy = cy + (float)(Math.Sin(ang) * (ry + 1.5f * s));
                g.FillEllipse(reusableBrush, sx - sr, sy - sr, sr * 2f, sr * 2f);
            }
        }

        // Daylight-crisp honey-gold mini bee-orbs orbiting smoothly around the crown
        void DrawSwarmHelperOrbs(Graphics g, int helperCount, PointF crownPx, double t)
        {
            int count = helperCount > 3 ? 3 : helperCount;
            if (count <= 0) return;
            float s = unitScale, orbitRx = 23.5f * s, orbitRy = 8.4f * s;
            float cx = ClampF(crownPx.X, orbitRx + 9f * s, width - orbitRx - 9f * s);
            float cy = ClampF(crownPx.Y - 11.0f * s, orbitRy + 9f * s, height - orbitRy - 9f * s);

            for (int i = 0; i < count; i++)
            {
                double ang = t * 2.9 + i * (MathUtil.TwoPi / count);
                float bx = cx + (float)(Math.Cos(ang) * orbitRx);
                float by = cy + (float)(Math.Sin(ang) * orbitRy) + (float)(Math.Sin(t * 6.2 + i * 1.8) * 1.6 * s);
                float ds = 0.85f + 0.22f * (float)(Math.Sin(ang) * 0.5 + 0.5);
                float rGlow = 7.4f * s * ds, rOrb = 4.1f * s * ds;

                reusableBrush.Color = Color.FromArgb(100, 248, 188, 56);
                g.FillEllipse(reusableBrush, bx - rGlow, by - rGlow, rGlow * 2f, rGlow * 2f);

                float wingF = (float)(Math.Sin(t * 24.0 + i * 2.1) * 1.1 * s);
                float wW = 3.6f * s * ds, wH = 2.4f * s * ds;
                float wLx = bx - 4.2f * s * ds, wLy = by - 5.4f * s * ds - wingF;
                float wRx = bx + 0.6f * s * ds, wRy = by - 5.4f * s * ds + wingF;
                reusableBrush.Color = Color.FromArgb(228, 255, 253, 246);
                g.FillEllipse(reusableBrush, wLx, wLy, wW, wH);
                g.FillEllipse(reusableBrush, wRx, wRy, wW, wH);
                SetPen(Color.FromArgb(145, 152, 168, 186), Math.Max(0.75f, 0.85f * s));
                g.DrawEllipse(reusablePen, wLx, wLy, wW, wH);
                g.DrawEllipse(reusablePen, wRx, wRy, wW, wH);

                reusableBrush.Color = Color.FromArgb(252, 252, 200, 58);
                g.FillEllipse(reusableBrush, bx - rOrb, by - rOrb, rOrb * 2f, rOrb * 2f);

                SetPen(Color.FromArgb(225, 118, 72, 34), Math.Max(1.0f, 1.25f * s * ds));
                g.DrawLine(reusablePen, bx - rOrb * 0.65f, by + 0.3f * s, bx + rOrb * 0.65f, by + 0.3f * s);
                reusablePen.Width = Math.Max(0.9f, 1.1f * s);
                g.DrawEllipse(reusablePen, bx - rOrb, by - rOrb, rOrb * 2f, rOrb * 2f);

                float hiR = 1.25f * s * ds;
                reusableBrush.Color = Color.FromArgb(245, 255, 252, 234);
                g.FillEllipse(reusableBrush, bx - rOrb * 0.45f - hiR * 0.4f, by - rOrb * 0.55f - hiR * 0.3f, hiR * 2f, hiR * 2f);
            }
        }

        // Daylight-crisp warm-tea mini laptop + sparks + parchment floating notes (0 managed allocs via reusablePath)
        void DrawTypingOverlay(Graphics g, PointF headPx, float faceDir, bool sidewaysPeek, double t)
        {
            float s = unitScale;
            PointF pawMid = ProjectPointToPixel((paws[0] + paws[1]) * 0.5 + bodyFrame.Forward * 5.0);
            float rawLx = sidewaysPeek ? (headPx.X + faceDir * 21.0f * s) : (pawMid.X + faceDir * 7.5f * s);
            float rawLy = sidewaysPeek ? (headPx.Y + 14.0f * s) : (pawMid.Y + 2.5f * s);
            float lx = ClampF(rawLx, 20f * s, width - 20f * s);
            float ly = ClampF(rawLy, 32f * s, height - 13f * s);

            float lidW = 20.5f * s, lidH = 13.5f * s, tilt = faceDir * 3.0f * s;
            float x0 = lx - lidW * 0.5f + tilt, y0 = ly - lidH - 1.5f * s;
            float x1 = lx + lidW * 0.5f + tilt, x2 = lx + lidW * 0.5f, y2 = ly - 1.5f * s, x3 = lx - lidW * 0.5f;
            SetQuadPath(x0, y0, x1, y0, x2, y2, x3, y2);
            reusableBrush.Color = Color.FromArgb(250, 242, 226, 202);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb(238, 118, 76, 46), Math.Max(1.2f, 1.45f * s));
            g.DrawPath(reusablePen, reusablePath);

            float pad = 2.4f * s;
            float sx0 = x0 + pad, sy0 = y0 + pad * 0.85f;
            SetQuadPath(sx0, sy0, x1 - pad, sy0, x2 - pad, y2 - pad * 0.7f, x3 + pad, y2 - pad * 0.7f);
            reusableBrush.Color = Color.FromArgb(252, 255, 252, 245);
            g.FillPath(reusableBrush, reusablePath);

            double linePulse = MathUtil.Frac(t * 2.6);
            reusablePen.Width = Math.Max(1.0f, 1.3f * s);
            for (int r = 0; r < 3; r++)
            {
                float frac = r == 2 ? (float)(0.25 + 0.65 * linePulse) : (r == 0 ? 0.82f : 0.68f);
                float py = sy0 + (2.2f + r * 2.7f) * s;
                float xStart = sx0 + 1.5f * s - r * tilt * 0.16f;
                reusablePen.Color = r == 2 ? Color.FromArgb(242, 232, 130, 42) : Color.FromArgb(215, 172, 128, 90);
                g.DrawLine(reusablePen, xStart, py, xStart + (lidW - pad * 2f - 3.0f * s) * frac, py);
            }

            float deckW = 24.5f * s, deckH = 6.8f * s;
            SetRoundedRectPath(lx - deckW * 0.5f, ly - 1.5f * s, deckW, deckH, 2.6f * s);
            reusableBrush.Color = Color.FromArgb(250, 230, 206, 176);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb(238, 118, 76, 46), Math.Max(1.2f, 1.4f * s));
            g.DrawPath(reusablePen, reusablePath);

            int activeKey = ((int)(t * 10.0)) % 5;
            for (int k = 0; k < 5; k++)
            {
                reusableBrush.Color = k == activeKey ? Color.FromArgb(252, 248, 172, 46) : Color.FromArgb(220, 152, 112, 78);
                g.FillEllipse(reusableBrush, lx - 8.4f * s + k * 4.2f * s - 1.25f * s, ly + 0.7f * s, 2.5f * s, 1.8f * s);
            }

            double tapPhase = MathUtil.Frac(t * 4.8);
            float spAlpha = (float)(Math.Sin(tapPhase * Math.PI) * 240.0);
            if (spAlpha > 12f)
            {
                float spSide = (((int)(t * 4.8)) & 1) == 0 ? -1f : 1f;
                float sx = lx + spSide * (5.5f + (float)tapPhase * 3.5f) * s;
                float sy = ly - (3.0f + (float)tapPhase * 7.5f) * s;
                SetPen(Color.FromArgb((int)spAlpha, 242, 142, 38), Math.Max(1.2f, 1.5f * s));
                g.DrawLine(reusablePen, sx - 2.0f * s, sy - 1.5f * s, sx - 3.8f * s, sy - 3.6f * s);
                g.DrawLine(reusablePen, sx + 0.5f * s, sy - 2.2f * s, sx + 1.4f * s, sy - 4.8f * s);
            }

            for (int i = 0; i < 2; i++)
            {
                double phase = MathUtil.Frac(t * 0.62 + i * 0.5);
                int alpha = (int)(Math.Sin(phase * Math.PI) * 235.0);
                if (alpha < 14) continue;
                float nx = ClampF(lx + (i == 0 ? -9.0f : 10.5f) * s + (float)(Math.Sin(phase * 5.2 + i) * 3.2 * s), 8f * s, width - 16f * s);
                float ny = ClampF(ly - 18.0f * s - (float)(phase * 24.0 * s), 6f * s, height - 16f * s);
                float nw = 8.8f * s, nh = 10.2f * s;

                SetRoundedRectPath(nx, ny, nw, nh, 1.8f * s);
                reusableBrush.Color = Color.FromArgb(alpha, 255, 245, 224);
                g.FillPath(reusableBrush, reusablePath);
                SetPen(Color.FromArgb(alpha, 134, 88, 52), Math.Max(1.0f, 1.2f * s));
                g.DrawPath(reusablePen, reusablePath);
                SetPen(Color.FromArgb((int)(alpha * 0.85), 218, 138, 66), Math.Max(0.9f, 1.05f * s));
                g.DrawLine(reusablePen, nx + 2.0f * s, ny + 3.6f * s, nx + nw - 2.0f * s, ny + 3.6f * s);
                g.DrawLine(reusablePen, nx + 2.0f * s, ny + 6.4f * s, nx + nw - 3.2f * s, ny + 6.4f * s);
            }
        }

        // Daylight-crisp golden magnifying glass with warm-bronze trim & sky-tinted lens
        void DrawSearchingOverlay(Graphics g, PointF headPx, float faceDir, double t)
        {
            float s = unitScale, r = 9.4f * s;
            float mx = ClampF(headPx.X + faceDir * 22.0f * s + (float)(Math.Sin(t * 3.0) * 4.4 * s), r + 8f * s, width - r - 8f * s);
            float my = ClampF(headPx.Y + 2.5f * s + (float)(Math.Cos(t * 2.4) * 3.2 * s), r + 6f * s, height - r - 12f * s);

            float hx0 = mx + faceDir * r * 0.68f, hy0 = my + r * 0.68f;
            float hx1 = mx + faceDir * (r + 9.2f * s) * 0.78f, hy1 = my + (r + 9.2f * s) * 0.78f;
            SetPen(Color.FromArgb(240, 146, 88, 38), Math.Max(3.4f, 4.6f * s));
            g.DrawLine(reusablePen, hx0, hy0, hx1, hy1);
            SetPen(Color.FromArgb(250, 224, 152, 68), Math.Max(1.8f, 2.6f * s));
            g.DrawLine(reusablePen, hx0, hy0, hx1, hy1);

            reusableBrush.Color = Color.FromArgb(165, 204, 238, 252);
            g.FillEllipse(reusableBrush, mx - r, my - r, r * 2f, r * 2f);

            float glintPulse = (float)(Math.Sin(t * 4.2) * 0.5 + 0.5), gr = r * 0.66f;
            SetPen(Color.FromArgb(190 + (int)(glintPulse * 60f), 255, 255, 255), Math.Max(1.4f, 1.9f * s));
            g.DrawArc(reusablePen, mx - gr, my - gr, gr * 2f, gr * 2f, 205f, 65f);

            float dotR = (1.4f + glintPulse * 0.5f) * s;
            reusableBrush.Color = Color.FromArgb(240, 255, 255, 255);
            g.FillEllipse(reusableBrush, mx + r * 0.24f - dotR, my + r * 0.22f - dotR, dotR * 2f, dotR * 2f);

            SetPen(Color.FromArgb(250, 240, 174, 44), Math.Max(2.2f, 2.9f * s));
            g.DrawEllipse(reusablePen, mx - r, my - r, r * 2f, r * 2f);
            SetPen(Color.FromArgb(228, 162, 98, 34), Math.Max(0.95f, 1.15f * s));
            float rOuter = r + 0.85f * s;
            g.DrawEllipse(reusablePen, mx - rOuter, my - rOuter, rOuter * 2f, rOuter * 2f);
        }

        // Daylight-crisp warm terracotta-coral '?' alert badge
        void DrawWaitingOverlay(Graphics g, PointF headPx, float faceDir, bool sidewaysPeek, double t)
        {
            float s = unitScale, bounce = (float)(Math.Abs(Math.Sin(t * 5.2)) * 4.5 * s);
            float pulse = (float)(Math.Sin(t * 5.2) * 0.08 + 1.0), r = 10.2f * s;
            float qx = ClampF(headPx.X + faceDir * (sidewaysPeek ? 25.0f : 23.5f) * s, r + 5f * s, width - r - 5f * s);
            float qy = ClampF(headPx.Y - (sidewaysPeek ? 19.0f : 12.0f) * s - bounce, r + 5f * s, height - r - 6f * s);

            float auraR = r * 1.32f * pulse;
            reusableBrush.Color = Color.FromArgb(80, 246, 134, 72);
            g.FillEllipse(reusableBrush, qx - auraR, qy - auraR, auraR * 2f, auraR * 2f);
            reusableBrush.Color = Color.FromArgb(250, 236, 108, 62);
            g.FillEllipse(reusableBrush, qx - r, qy - r, r * 2f, r * 2f);

            SetPen(Color.FromArgb(238, 255, 248, 236), Math.Max(1.0f, 1.25f * s));
            g.DrawEllipse(reusablePen, qx - r + 1.6f * s, qy - r + 1.6f * s, (r - 1.6f * s) * 2f, (r - 1.6f * s) * 2f);
            SetPen(Color.FromArgb(232, 174, 68, 38), Math.Max(1.1f, 1.3f * s));
            g.DrawEllipse(reusablePen, qx - r, qy - r, r * 2f, r * 2f);

            reusablePath.Reset();
            float hr = 2.85f * s;
            reusablePath.AddArc(qx - hr, qy - 5.2f * s, hr * 2f, hr * 1.9f, 192f, 226f);
            reusablePath.AddLine(qx + 0.2f * s, qy - 0.1f * s, qx, qy + 1.6f * s);
            SetPen(Color.FromArgb(254, 255, 253, 248), Math.Max(1.9f, 2.4f * s));
            g.DrawPath(reusablePen, reusablePath);

            float dotR = 1.45f * s;
            reusableBrush.Color = Color.FromArgb(254, 255, 253, 248);
            g.FillEllipse(reusableBrush, qx - dotR, qy + 4.6f * s - dotR, dotR * 2f, dotR * 2f);
        }

        // Daylight-crisp golden celebration stars + warm-parchment emerald-seal document badge
        void DrawDoneOverlay(Graphics g, PointF headPx, PointF topPx, float faceDir, bool sidewaysPeek, double t)
        {
            float s = unitScale;
            for (int i = 0; i < 4; i++)
            {
                double phase = MathUtil.Frac(t * 0.85 + i * 0.25);
                int alpha = (int)(Math.Sin(phase * Math.PI) * 245.0);
                if (alpha < 14) continue;
                float sx = ClampF(headPx.X + (i - 1.5f) * 14.5f * s + (float)(Math.Sin(phase * 4.5 + i) * 3.0 * s), 6f * s, width - 6f * s);
                float sy = ClampF(topPx.Y - 6.0f * s - (float)(phase * 18.0 * s) - (i & 1) * 5.0f * s, 6f * s, height - 6f * s);
                DrawMiniStar(g, sx, sy, (4.2f + (i & 1) * 1.2f) * s,
                    (i & 1) == 0 ? Color.FromArgb(alpha, 246, 178, 32) : Color.FromArgb(alpha, 252, 200, 52));
            }

            float bob = (float)(Math.Sin(t * 4.2) * 2.5 * s), dw = 16.5f * s, dh = 19.5f * s;
            float dx = ClampF(headPx.X + faceDir * (sidewaysPeek ? 26.5f : 23.0f) * s, dw * 0.5f + 6f * s, width - dw * 0.5f - 6f * s);
            float dy = ClampF(headPx.Y - (sidewaysPeek ? 12.0f : 4.0f) * s + bob, dh * 0.5f + 6f * s, height - dh * 0.5f - 6f * s);

            SetRoundedRectPath(dx - dw * 0.5f, dy - dh * 0.5f, dw, dh, 3.0f * s);
            reusableBrush.Color = Color.FromArgb(252, 255, 250, 238);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb(236, 128, 86, 54), Math.Max(1.2f, 1.35f * s));
            g.DrawPath(reusablePen, reusablePath);

            SetPen(Color.FromArgb(205, 196, 172, 146), Math.Max(1.0f, 1.25f * s));
            g.DrawLine(reusablePen, dx - dw * 0.30f, dy - dh * 0.22f, dx + dw * 0.28f, dy - dh * 0.22f);
            g.DrawLine(reusablePen, dx - dw * 0.30f, dy - dh * 0.04f, dx + dw * 0.14f, dy - dh * 0.04f);

            float srBadge = 6.6f * s, scx = dx + 2.4f * s, scy = dy + 4.4f * s;
            reusableBrush.Color = Color.FromArgb(252, 68, 174, 112);
            g.FillEllipse(reusableBrush, scx - srBadge, scy - srBadge, srBadge * 2f, srBadge * 2f);
            SetPen(Color.FromArgb(248, 255, 253, 246), Math.Max(1.1f, 1.3f * s));
            g.DrawEllipse(reusablePen, scx - srBadge, scy - srBadge, srBadge * 2f, srBadge * 2f);

            reusablePath.Reset();
            reusablePath.AddLine(scx - 3.1f * s, scy + 0.2f * s, scx - 0.7f * s, scy + 2.7f * s);
            reusablePath.AddLine(scx - 0.7f * s, scy + 2.7f * s, scx + 3.4f * s, scy - 2.3f * s);
            SetPen(Color.FromArgb(254, 255, 254, 248), Math.Max(1.7f, 2.1f * s));
            g.DrawPath(reusablePen, reusablePath);
        }

        // Daylight-crisp bobbing warm cream-and-coral mini envelope sealed with terracotta heart,
        // two expanding warm honey-terracotta signal ripple arcs & subtle golden sparkles (0 alloc).
        void DrawPeerPingOverlay(Graphics g, PointF headPx, float faceDir, bool sidewaysPeek, double t)
        {
            float s = unitScale;
            float bob = (float)(Math.Sin(t * 5.2) * 2.8 * s);
            float ew = 20.5f * s, eh = 14.5f * s;
            float padX = ew * 0.5f + 10.5f * s;
            float padY = eh * 0.5f + 10.5f * s;
            float ex = ClampF(headPx.X + faceDir * (sidewaysPeek ? 31.0f : 29.0f) * s, padX, width - padX);
            float ey = ClampF(headPx.Y - (sidewaysPeek ? 25.0f : 22.0f) * s + bob, padY, height - padY);

            // Soft warm honey-coral halo so envelope pops crisply on both bright & dark desktops
            float haloPulse = (float)(0.94 + 0.08 * Math.Sin(t * 5.2));
            float haloRx = ew * 0.74f * haloPulse, haloRy = eh * 0.84f * haloPulse;
            reusableBrush.Color = Color.FromArgb(66, 248, 152, 86);
            g.FillEllipse(reusableBrush, ex - haloRx, ey - haloRy, haloRx * 2f, haloRy * 2f);

            // Two gently expanding warm honey-terracotta signal ripple arcs radiating outward & upward
            float arcStart = faceDir > 0f ? 262f : 163f;
            const float arcSweep = 115f;
            for (int i = 0; i < 2; i++)
            {
                double ph = MathUtil.Frac(t * 0.82 + i * 0.50);
                double sinA = Math.Sin(ph * Math.PI);
                int alpha = (int)(Math.Pow(sinA > 0.0 ? sinA : 0.0, 0.65) * 238.0);
                if (alpha < 14) continue;

                float rx = (12.4f + (float)ph * 7.8f) * s;
                float ry = (9.8f + (float)ph * 6.8f) * s;
                int cr = (int)MathUtil.Lerp(246.0, 224.0, ph);
                int cg = (int)MathUtil.Lerp(158.0, 96.0, ph);
                int cb = (int)MathUtil.Lerp(62.0, 56.0, ph);
                float pw = Math.Max(1.35f, (2.3f - (float)ph * 0.72f) * s);

                // Soft cream back-stroke for daylight clarity, then crisp honey-terracotta ripple
                SetPen(Color.FromArgb((int)(alpha * 0.48), 255, 250, 238), pw + 1.1f * s);
                g.DrawArc(reusablePen, ex - rx, ey - ry, rx * 2f, ry * 2f, arcStart, arcSweep);
                SetPen(Color.FromArgb(alpha, cr, cg, cb), pw);
                g.DrawArc(reusablePen, ex - rx, ey - ry, rx * 2f, ry * 2f, arcStart, arcSweep);
            }

            // Warm cream envelope body
            float left = ex - ew * 0.5f, top = ey - eh * 0.5f;
            float right = left + ew, bot = top + eh;
            SetRoundedRectPath(left, top, ew, eh, 2.8f * s);
            reusableBrush.Color = Color.FromArgb(254, 255, 250, 238);
            g.FillPath(reusableBrush, reusablePath);

            // Subtle blush-cream lower fold depth inside envelope
            reusablePath.Reset();
            reusablePath.AddLine(left + 1.2f * s, bot - 1.1f * s, ex, ey - 0.3f * s);
            reusablePath.AddLine(ex, ey - 0.3f * s, right - 1.2f * s, bot - 1.1f * s);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb(212, 252, 230, 212);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb(148, 214, 138, 104), Math.Max(0.85f, 1.0f * s));
            g.DrawLine(reusablePen, left + 1.6f * s, bot - 1.4f * s, ex - 2.6f * s, ey + 0.2f * s);
            g.DrawLine(reusablePen, right - 1.6f * s, bot - 1.4f * s, ex + 2.6f * s, ey + 0.2f * s);

            // Warm coral-peach triangular top flap
            float flapTipY = ey + eh * 0.11f;
            reusablePath.Reset();
            reusablePath.AddLine(left + 1.1f * s, top + 1.0f * s, right - 1.1f * s, top + 1.0f * s);
            reusablePath.AddLine(right - 1.1f * s, top + 1.0f * s, ex, flapTipY);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb(248, 255, 220, 198);
            g.FillPath(reusableBrush, reusablePath);
            SetPen(Color.FromArgb(230, 184, 92, 62), Math.Max(1.05f, 1.22f * s));
            g.DrawLine(reusablePen, left + 1.3f * s, top + 1.3f * s, ex, flapTipY);
            g.DrawLine(reusablePen, right - 1.3f * s, top + 1.3f * s, ex, flapTipY);

            // Crisp warm hand-drawn espresso-terracotta outer envelope outline
            SetRoundedRectPath(left, top, ew, eh, 2.8f * s);
            SetPen(Color.FromArgb(246, 134, 76, 46), Math.Max(1.25f, 1.48f * s));
            g.DrawPath(reusablePen, reusablePath);

            // Tiny terracotta heart wax seal on the flap tip (with soft cream rim)
            float sealY = flapTipY - 0.2f * s;
            float rimR = 3.25f * s;
            reusableBrush.Color = Color.FromArgb(242, 255, 250, 240);
            g.FillEllipse(reusableBrush, ex - rimR, sealY - rimR, rimR * 2f, rimR * 2f);
            DrawMiniHeart(g, ex, sealY, 2.75f * s, Color.FromArgb(252, 226, 84, 64));

            // Subtle golden 4-point sparkles twinkling around the envelope
            for (int i = 0; i < 2; i++)
            {
                double tw = 0.52 + 0.48 * Math.Sin(t * 6.8 + i * 2.5);
                int sa = (int)(tw * 238.0);
                if (sa < 18) continue;
                float sx = ClampF(ex + (i == 0 ? -faceDir * (ew * 0.62f) : faceDir * (ew * 0.72f)), 5f * s, width - 5f * s);
                float sy = ClampF(ey + (i == 0 ? -eh * 0.72f : eh * 0.44f), 5f * s, height - 5f * s);
                DrawMiniSparkle4(g, sx, sy, (i == 0 ? 4.2f : 3.2f) * s * (float)(0.84 + 0.24 * tw), sa);
            }
        }

        // Daylight-crisp porcelain-white folded paper airplane gliding outward on a smooth periodic arc
        // with a tapering dotted trail and warm golden sparkles (0 alloc, always upright).
        void DrawPeerSendOverlay(Graphics g, PointF headPx, float faceDir, bool sidewaysPeek, double t)
        {
            float s = unitScale;
            double ph = MathUtil.Frac(t * 0.78 + 0.38);
            double vis = MathUtil.SmoothStep(0.0, 0.12, ph) * (1.0 - MathUtil.SmoothStep(0.86, 1.0, ph));
            int baseAlpha = (int)(vis * 252.0);
            if (baseAlpha < 14) return;

            // Smooth lofting quadratic Bezier launch arc from near sending paw outward & upward into open space
            float x0 = ClampF(headPx.X + faceDir * (sidewaysPeek ? 15.0f : 14.5f) * s, 9f * s, width - 9f * s);
            float y0 = ClampF(headPx.Y + (sidewaysPeek ? -3.0f : 2.5f) * s, 14f * s, height - 10f * s);
            float x2 = ClampF(headPx.X + faceDir * (sidewaysPeek ? 46.0f : 44.5f) * s, 13f * s, width - 13f * s);
            float y2 = ClampF(headPx.Y - (sidewaysPeek ? 33.5f : 31.5f) * s, 13f * s, height - 14f * s);
            float x1 = (x0 + x2) * 0.5f + faceDir * 2.0f * s;
            float y1 = Math.Max(9f * s, Math.Min(y0, y2) - 9.5f * s);

            double u = 0.28 + 0.68 * MathUtil.SmoothStep(0.0, 0.94, ph);

            // Soft tapering dotted trail behind the gliding paper airplane (0 alloc via FillEllipse)
            for (int k = 1; k <= 5; k++)
            {
                double tu = u - 0.18 - (k - 1) * 0.115;
                if (tu < 0.02) continue;
                double omt = 1.0 - tu;
                float dx = (float)(omt * omt * x0 + 2.0 * omt * tu * x1 + tu * tu * x2);
                float dy = (float)(omt * omt * y0 + 2.0 * omt * tu * y1 + tu * tu * y2);
                double fade = (1.0 - (k - 1) * 0.16) * vis;
                int da = (int)(fade * 238.0);
                if (da < 14) continue;
                float dr = (2.25f - (k - 1) * 0.22f) * s;

                reusableBrush.Color = Color.FromArgb((int)(da * 0.62), 255, 250, 238);
                g.FillEllipse(reusableBrush, dx - dr * 1.48f, dy - dr * 1.48f, dr * 2.96f, dr * 2.96f);
                reusableBrush.Color = (k & 1) == 1
                    ? Color.FromArgb(da, 238, 128, 62)
                    : Color.FromArgb(da, 248, 184, 62);
                g.FillEllipse(reusableBrush, dx - dr, dy - dr, dr * 2f, dr * 2f);
            }

            // Current paper airplane position & normalized forward/upright-up frame along Bezier tangent
            double om = 1.0 - u;
            float px = (float)(om * om * x0 + 2.0 * om * u * x1 + u * u * x2);
            float py = (float)(om * om * y0 + 2.0 * om * u * y1 + u * u * y2);
            float tx = (float)(2.0 * om * (x1 - x0) + 2.0 * u * (x2 - x1));
            float ty = (float)(2.0 * om * (y1 - y0) + 2.0 * u * (y2 - y1));
            float tLen = (float)Math.Sqrt(tx * tx + ty * ty);
            float fx = tLen > 1e-4f ? (tx / tLen) : faceDir;
            float fy = tLen > 1e-4f ? (ty / tLen) : -0.35f;
            // Choose perpendicular whose Y < 0 (screen UP) so the paper airplane always flies right-side-up!
            float ux = fx >= 0f ? fy : -fy;
            float uy = fx >= 0f ? -fx : fx;

            float pl = 10.6f * s;
            // Nose tip (N), upper wingtip (W), center fold (C), lower keel (K), back tail (T)
            float nx = px + fx * (1.06f * pl) + ux * (0.04f * pl);
            float ny = py + fy * (1.06f * pl) + uy * (0.04f * pl);
            float wx = px + fx * (-0.78f * pl) + ux * (0.56f * pl);
            float wy = py + fy * (-0.78f * pl) + uy * (0.56f * pl);
            float cx = px + fx * (-0.54f * pl) + ux * (0.03f * pl);
            float cy = py + fy * (-0.54f * pl) + uy * (0.03f * pl);
            float kx = px + fx * (-0.34f * pl) + ux * (-0.42f * pl);
            float ky = py + fy * (-0.34f * pl) + uy * (-0.42f * pl);
            float btx = px + fx * (-0.68f * pl) + ux * (-0.16f * pl);
            float bty = py + fy * (-0.68f * pl) + uy * (-0.16f * pl);

            // Soft warm aura behind plane for crisp contrast on bright wallpapers
            float auraR = 11.5f * s;
            reusableBrush.Color = Color.FromArgb((int)(vis * 64.0), 248, 178, 84);
            g.FillEllipse(reusableBrush, px - auraR, py - auraR, auraR * 2f, auraR * 2f);

            // 1. Lower tucked under-keel facet (warm coral-apricot accent paper lining)
            reusablePath.Reset();
            reusablePath.AddLine(nx, ny, kx, ky);
            reusablePath.AddLine(kx, ky, btx, bty);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb(baseAlpha, 246, 174, 128);
            g.FillPath(reusableBrush, reusablePath);

            // 2. Inner shadowed origami fold facet (warm dove-cream)
            reusablePath.Reset();
            reusablePath.AddLine(nx, ny, cx, cy);
            reusablePath.AddLine(cx, cy, kx, ky);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb(baseAlpha, 232, 218, 200);
            g.FillPath(reusableBrush, reusablePath);

            // 3. Bright porcelain-white upper sunlit wing
            reusablePath.Reset();
            reusablePath.AddLine(nx, ny, wx, wy);
            reusablePath.AddLine(wx, wy, cx, cy);
            reusablePath.CloseFigure();
            reusableBrush.Color = Color.FromArgb(baseAlpha, 255, 253, 248);
            g.FillPath(reusableBrush, reusablePath);

            // Crisp hand-drawn espresso-terracotta origami ink outlines & fold crease
            SetPen(Color.FromArgb(baseAlpha, 124, 78, 48), Math.Max(1.15f, 1.38f * s));
            reusablePath.Reset();
            reusablePath.AddLine(nx, ny, wx, wy);
            reusablePath.AddLine(wx, wy, cx, cy);
            reusablePath.AddLine(cx, cy, kx, ky);
            reusablePath.AddLine(kx, ky, btx, bty);
            reusablePath.AddLine(btx, bty, nx, ny);
            g.DrawPath(reusablePen, reusablePath);
            SetPen(Color.FromArgb((int)(baseAlpha * 0.85), 162, 108, 72), Math.Max(0.95f, 1.15f * s));
            g.DrawLine(reusablePen, nx, ny, cx, cy);
            g.DrawLine(reusablePen, nx, ny, kx, ky);

            // Warm golden 4-point sparkles accompanying the launch
            for (int i = 0; i < 2; i++)
            {
                double tw = 0.55 + 0.45 * Math.Sin(t * 7.4 + i * 2.2);
                int sa = (int)(tw * vis * 240.0);
                if (sa < 16) continue;
                float sx = ClampF(i == 0 ? (px + ux * 9.5f * s - fx * 3.0f * s) : (x0 + (px - x0) * 0.42f - ux * 6.5f * s), 5f * s, width - 5f * s);
                float sy = ClampF(i == 0 ? (py + uy * 9.5f * s - fy * 3.0f * s) : (y0 + (py - y0) * 0.42f - uy * 6.5f * s), 5f * s, height - 5f * s);
                DrawMiniSparkle4(g, sx, sy, (i == 0 ? 4.3f : 3.2f) * s * (float)(0.85 + 0.22 * tw), sa);
            }
        }

        // Zero-allocation warm honey-gold 4-point sparkle with crisp bright core
        void DrawMiniSparkle4(Graphics g, float cx, float cy, float r, int alpha)
        {
            float rIn = r * 0.28f;
            reusablePath.Reset();
            reusablePath.AddLine(cx, cy - r, cx + rIn, cy - rIn);
            reusablePath.AddLine(cx + rIn, cy - rIn, cx + r, cy);
            reusablePath.AddLine(cx + r, cy, cx + rIn, cy + rIn);
            reusablePath.AddLine(cx + rIn, cy + rIn, cx, cy + r);
            reusablePath.AddLine(cx, cy + r, cx - rIn, cy + rIn);
            reusablePath.AddLine(cx - rIn, cy + rIn, cx - r, cy);
            reusablePath.AddLine(cx - r, cy, cx - rIn, cy - rIn);
            reusablePath.CloseFigure();

            reusableBrush.Color = Color.FromArgb(alpha, 248, 192, 58);
            g.FillPath(reusableBrush, reusablePath);
            float coreR = r * 0.22f;
            reusableBrush.Color = Color.FromArgb(alpha, 255, 253, 242);
            g.FillEllipse(reusableBrush, cx - coreR, cy - coreR, coreR * 2f, coreR * 2f);
        }

        void DrawMiniHeart(Graphics g, float cx, float cy, float r, Color color)
        {
            reusablePath.Reset();
            reusablePath.AddBezier(cx, cy + r, cx - r * 1.4f, cy + r * 0.1f, cx - r * 1.1f, cy - r * 1.0f, cx, cy - r * 0.3f);
            reusablePath.AddBezier(cx, cy - r * 0.3f, cx + r * 1.1f, cy - r * 1.0f, cx + r * 1.4f, cy + r * 0.1f, cx, cy + r);
            reusableBrush.Color = color;
            g.FillPath(reusableBrush, reusablePath);
        }

        void DrawMiniStar(Graphics g, float cx, float cy, float r, Color color)
        {
            reusablePath.Reset();
            float px = cx, py = cy - r;
            for (int i = 1; i < 10; i++)
            {
                double ang = -Math.PI * 0.5 + i * (Math.PI * 0.2);
                float rad = (i & 1) == 0 ? r : r * 0.45f;
                float nx = cx + (float)Math.Cos(ang) * rad, ny = cy + (float)Math.Sin(ang) * rad;
                reusablePath.AddLine(px, py, nx, ny);
                px = nx; py = ny;
            }
            reusablePath.CloseFigure();
            reusableBrush.Color = color;
            g.FillPath(reusableBrush, reusablePath);
        }

        void SetRoundedRectPath(float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            reusablePath.Reset();
            reusablePath.AddArc(x, y, d, d, 180, 90);
            reusablePath.AddArc(x + w - d, y, d, d, 270, 90);
            reusablePath.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            reusablePath.AddArc(x, y + h - d, d, d, 90, 90);
            reusablePath.CloseFigure();
        }

        public void Dispose()
        {
            lastBitmapTarget = null;
            if (outputBmp != null) { outputBmp.Dispose(); outputBmp = null; }
            ReleaseSprite();
            reusableBrush.Dispose();
            reusablePen.Dispose();
            reusablePath.Dispose();
            centerFormat.Dispose();
        }
    }
}
