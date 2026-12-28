using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace CapyCursor
{
    internal static partial class WorkflowChecks
    {
        static void CheckPetDesign()
        {
            int oldLang = I18n.English ? 1 : 0;
            try
            {
                for (int lang = 0; lang <= 1; lang++)
                {
                    I18n.Use(lang);
                    string p = PetDesign.SculptPrompt();
                    foreach (string key in lang == 1 ? new[] { "track", "paws", "peeks", "squirms", "runs" } :
                        new[] { "眼睛先追", "前爪", "探头", "蹬腿", "跑动" })
                        if (!p.Contains(key)) throw new Exception("造型提示缺少 " + key);
                    if (p == PetDesign.SculptPrompt(1)) throw new Exception("捏宠没有保留语气设置");
                    if (!p.Contains("[[PET_SPEC:") || p.Contains("[[ALARM:") || AiClient.BuildSystemPrompt(0, null).Contains("[[PET_SPEC:"))
                        throw new Exception("捏宠提示不应混入普通聊天");
                }
            }
            finally { I18n.Use(oldLang); }
            if (!PetDesign.IsRequest("帮我捏个桌宠，薄荷色") || !PetDesign.IsRequest("给我捏个造型") ||
                !PetDesign.IsRequest("Please create a desktop pet with a cherry") ||
                !PetDesign.IsRequest("帮我设计一只粉色猫咪桌宠") || !PetDesign.IsRequest("抹茶色的小猫", true) ||
                PetDesign.IsRequest("翻译：捏一只小猫") || PetDesign.IsRequest("请翻译这句话", true) ||
                PetDesign.IsRequest("捏造型的提示词") || PetDesign.IsRequest("How do I create a desktop pet?"))
                throw new Exception("捏宠请求和普通提问没有区分开");
            string sample = "{\"name\":\"芽芽\",\"sub\":\"抹茶草莓兔\",\"species\":\"bunny\",\"pattern\":\"solid\",\"topper\":\"strawberry\",\"body\":\"ADD185\",\"belly\":\"FFF4D8\",\"blush\":\"FF9286\",\"accent\":\"68A361\",\"persona\":\"总是耐心听完，再轻轻鼓励。\"}";
            PetSpec pet;
            string caption = AiClient.ExtractAiPetSpec("芽芽来了。[[PET_SPEC:" + sample + "]]", out pet);
            if (caption != "芽芽来了。" || pet == null || pet.Species != PetSpecies.Bunny || pet.IsSpritePet ||
                pet.Topper != TopperKind.Strawberry || pet.BodyBase != 0xADD185) throw new Exception("新捏的 3D 造型解析错误");
            using (var renderer = new CapyRenderer(212))
            {
                CapyPose ask = CapyMoves.WatchDrag(.42, .52, .61, 0);
                CapyPose plain = ask;
                plain.Eager = 0;
                using (var before = (Bitmap)renderer.Render(plain, pet).Clone())
                {
                    Bitmap after = renderer.Render(ask, pet);
                    int changed = 0;
                    for (int y = 50; y < 150; y++)
                        for (int x = 50; x < 162; x++)
                            if (before.GetPixel(x, y) != after.GetPixel(x, y)) changed++;
                    if (changed < 40) throw new Exception("新造型没有期待表情");
                }
            }
            AiClient.ExtractAiPetSpec(sample, out pet);
            if (pet == null || pet.Species != PetSpecies.Bunny) throw new Exception("未接住本地模型的纯 JSON 造型");
            foreach (string invalid in new[] { "{}", "[[PET_SPEC:{}]]", "[[PET_SPEC:" + sample, sample.Replace("bunny", "wrong"),
                sample.Replace("ADD185", "RRGGBB"), "[[PET_SPEC:" + sample + "]][[PET_SPEC:" + sample + "]]" })
            {
                AiClient.ExtractAiPetSpec(invalid, out pet);
                if (pet != null) throw new Exception("不完整或多份造型不应被换上");
            }
            CheckSpriteActions();
            CheckEagerDemo();
            Console.WriteLine("[PASS] 中英文捏宠提示、配方校验、新造型眼神、动作图切分与单图兼容");
        }

        static byte[] ExamplePetSheet(int columns, int rows, int count, bool transparent, int grid = 0)
        {
            using (var image = new Bitmap(1024, 1024))
            using (var g = Graphics.FromImage(image))
            using (var stream = new MemoryStream())
            {
                g.Clear(transparent ? Color.Transparent : Color.White);
                float w = 1024f / columns, h = 1024f / rows;
                for (int i = 0; i < count; i++)
                using (var b = new SolidBrush(Color.FromArgb(50 + 18 * i, 80, 60)))
                    g.FillEllipse(b, (i % columns + .11f) * w + i % 4, (i / columns + .13f) * h, w * .76f, h * .75f);
                if (grid > 0)
                {
                    using (var pen = new Pen(Color.SlateGray, grid))
                    {
                        for (int x = 0; x <= columns; x++) g.DrawLine(pen, x * w, 0, x * w, 1023);
                        for (int y = 0; y <= rows; y++) g.DrawLine(pen, 0, y * h, 1023, y * h);
                    }
                }
                image.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }

        static void CheckEagerDemo()
        {
            if (PetActionCatalog.IndexOf(PetActionCatalog.Filter(1), "eager") < 0)
                throw new Exception("新动作里缺少眼巴巴预览");
            var brain = new CapyBrain();
            brain.Reset(470, 340, 0);
            var input = new BrainInput { FollowMode = PetFollowMode.StayPut, UnitPixels = 1.6, ScreenScale = 1,
                Dt = 1.0 / 60.0, BoundsWidth = 1600, BoundsHeight = 900, MouseX = 960, MouseY = 300 };
            double low = 1, high = -1;
            BrainOutput result = new BrainOutput();
            for (int n = 0; n < 198; n++)
            {
                input.DemoAction = n == 0 ? "eager" : null;
                input.Time += input.Dt;
                result = brain.Step(input);
                if (n < 23 || n > 126) continue;
                if (result.Pose.Eager < .8 || result.Pose.FootFL.Y < 12 || result.PosX != 470 || result.PosY != 340)
                    throw new Exception("眼巴巴预览中途打断或偏离原地");
                low = Math.Min(low, result.Pose.GazeX);
                high = Math.Max(high, result.Pose.GazeX);
            }
            if (low > -.48 || high < .48 || result.Pose.Eager > 0) throw new Exception("眼巴巴预览没有折返或没有结束");
        }

        static void CheckSpriteSwitch(byte[] strip)
        {
            const int side = 212;
            string path = Path.Combine(VerificationSession.Root, "换装测试.png");
            File.WriteAllBytes(path, strip);
            var sprite = PetSpec.FromSpriteImage("装扮预览", "", path, "");
            var pose = CapyMoves.WatchDrag(.8, .6, .3, 0);
            using (var surface = new LayeredDibSurface())
            using (var renderer = new CapyRenderer(side))
            {
                if (!surface.EnsureSize(side, side)) throw new Exception("无法创建换装画布");
                renderer.RenderDirect(surface.Bits, surface.Graphics, pose, PetSpec.BuiltIn[0]);
                renderer.RenderDirect(surface.Bits, surface.Graphics, pose, sprite);
                if (!SpriteActions.IsStrip(Field<Bitmap>(renderer, "cachedSpriteBmp")))
                    throw new Exception("换装时未读到动作贴图");
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                bool keptModel = Field<float[]>(renderer, "depthBuf") != null || Field<byte[]>(renderer, "partBuf") != null;
                renderer.RenderDirect(surface.Bits, surface.Graphics, pose, PetSpec.BuiltIn[1]);
                if (keptModel || Field<Bitmap>(renderer, "cachedSpriteBmp") != null)
                    throw new Exception("切换造型后仍然保留上一个造型的绘图缓冲");
                File.Delete(path);
                renderer.RenderDirect(surface.Bits, surface.Graphics, pose, sprite);
                if (Field<Bitmap>(renderer, "cachedSpriteBmp") != null)
                    throw new Exception("贴图不存在时仍在使用过期图像");
            }
        }

        static void CheckSpriteActions()
        {
            var frames = new[] {
                CapyMoves.Idle(.4), CapyMoves.Locomotion(1, .15, 40), CapyMoves.Locomotion(1, .65, 40),
                CapyMoves.WatchDrag(.5, .6, .9, 0), CapyMoves.WatchDrag(.5, .6, 0, 0), CapyMoves.WatchDrag(.5, .6, -.9, 0),
                new CapyPose { CarryLevel = 1 }, CapyMoves.EdgePeek(.5, 0, 0, 0, 0, true), CapyMoves.Sleep(.5, 0)
            };
            string prompt = PetDesign.DrawingPrompt("mint");
            if (!prompt.Contains("3x3") || !prompt.Contains("mint") || !prompt.Contains("down-right")) throw new Exception("动作图缺少布局与视线约定");
            bool multi;
            foreach (int grid in new[] { 0, 1, 7, -1 })
            {
                byte[] png = SpriteActions.Prepare(ExamplePetSheet(3, 3, 9, grid < 0, grid), out multi);
                if (png == null || !multi) throw new Exception("完整九宫格未识别 " + grid);
                if (grid == 0) CheckSpriteSwitch(png);
                using (var ms = new MemoryStream(png))
                using (var image = new Bitmap(ms))
                {
                    if (!SpriteActions.IsStrip(image)) throw new Exception("造型打包格式错误");
                    for (int i = 0; i < 9; i++)
                    {
                        Color c = image.GetPixel(i * image.Height + image.Height / 2, image.Height / 2);
                        if (c.A < 244 || image.GetPixel(i * image.Height + 28, 28).A > 8 ||
                            Math.Abs(c.R - (50 + 18 * i)) > 2 || SpriteActions.Frame(frames[i]) != i)
                            throw new Exception("动作切片顺序或姿态映射错误 " + i + " 分隔线 " + grid);
                    }
                }
            }
            foreach (int count in new[] { 1, 4, 8 })
            {
                int cells = count == 1 ? 1 : count == 4 ? 2 : 3;
                byte[] png = SpriteActions.Prepare(ExamplePetSheet(cells, cells, count, false), out multi);
                if (multi || png == null) throw new Exception("单图或不完整动作应保留一只");
                using (var ms = new MemoryStream(png))
                using (var image = new Bitmap(ms))
                    if (image.Width != 220 || image.Height != 220 || image.GetPixel(110, 110).R != 50 ||
                        image.GetPixel(110, 110).A < 250 || image.GetPixel(0, 0).A != 0)
                        throw new Exception("单图退化成整张拼图");
            }
            if (SpriteActions.Prepare(ExamplePetSheet(3, 3, 0, false), out multi) != null)
                throw new Exception("没有角色的图不应保存");
        }
    }
}
