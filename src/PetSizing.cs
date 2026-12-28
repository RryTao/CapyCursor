using System;

namespace CapyCursor
{
    // 0% 是新标准。只缩放桌面上的宠物，界面、文字和拖动阈值保持系统缩放。
    internal static class PetSizing
    {
        public static int Clamp(int percent) { return Math.Max(-50, Math.Min(50, percent)); }
        // 独立于桌宠默认放大系数。气泡的 0% 沿用现有字号和留白。
        public static float BubbleFactor(int percent) { return (100 + Clamp(percent)) / 100f; }
        public static string MenuTitle { get { return I18n.T("桌宠与气泡大小", "Pet & bubble size"); } }
        public static double Factor(int percent) { return 1.2 * (100 + Clamp(percent)) / 100; }
        public static string Label(int percent) { return (percent > 0 ? "+" : "") + percent + "%"; }

        // 头像、拖出位置和大小预览都对准宠物可见部分的中心，空白画布不计入。
        public static int IdleCenterY(int pixels, PetSpec pet)
        {
            return (int)Math.Round(pixels * (pet != null && pet.IsSpritePet ? 0.51 : 0.61));
        }

        public static int Adjust(double original, int percent)
        {
            return CapyRenderer.ClampPixelSize((int)Math.Round(original * Factor(percent)));
        }

        // 从实际提起尺寸反推未缩放的逻辑大小。换屏或调整比例时只应用一次缩放。
        public static int PlacedSizeFor(int pixels, float dpi, int percent)
        {
            return dpi > 0 ? (int)Math.Round(100.0 * CapyRenderer.ClampPixelSize(pixels) / (dpi * Factor(percent))) : 0;
        }
    }
}
