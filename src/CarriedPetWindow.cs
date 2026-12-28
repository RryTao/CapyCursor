using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    // 抓出边缘时跟着光标的小画布。保留原窗口捕获鼠标，松手即释放临时资源。
    internal sealed class CarriedPetWindow : Form
    {
        readonly LayeredDibSurface surface = new LayeredDibSurface();
        readonly CapyRenderer renderer;
        readonly int size;

        public CarriedPetWindow(int pixels, bool stealth)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            size = CapyRenderer.ClampPixelSize(pixels);
            Size = new Size(size, size);
            renderer = new CapyRenderer(size);
            surface.EnsureSize(size, size);
            Win32Ui.ApplyStealthAffinity(Handle, stealth);
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TOOLWINDOW |
                    Win32Ui.WS_EX_NOACTIVATE | Win32Ui.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void PaintAt(Point cursor, double now, PetSpec pet, PetGrip grip)
        {
            if (!surface.IsReady) return;
            CapyPose pose = CapyMoves.Idle(now);
            grip.Apply(ref pose, now);
            int x = cursor.X - size / 2;
            int y = cursor.Y - (int)Math.Round(size * (0.52 - 0.12 * grip.Lift));
            renderer.RenderDirect(surface.Bits, surface.Graphics, pose, pet ?? PetSpec.BuiltIn[0]);
            surface.Present(Handle, x, y, 255);
            if (!Visible) Show();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { renderer.Dispose(); surface.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
