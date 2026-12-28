using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CapyCursor
{
    // 全屏只临时让出被占用的显示器，不改用户的跟随方式、隐藏开关或边缘名单。
    internal sealed partial class DesktopPet
    {
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hwnd, StringBuilder buffer, int size);

        bool mainCovered, dockCovered;
        IntPtr knownWindow;
        bool ignoreDesktop;
        Rectangle coveringBounds;
        double nextScreenCheck;

        internal static bool CoversMonitor(Rectangle window, Rectangle screen, long style)
        {
            const int WS_CAPTION = 0x00C00000;
            // 带标题栏的普通最大化窗口（包括自动隐藏任务栏时）仍保留桌宠。
            return screen.Width > 0 && screen.Height > 0 && (style & WS_CAPTION) != WS_CAPTION &&
                window.Left <= screen.Left + 1 && window.Top <= screen.Top + 1 &&
                window.Right >= screen.Right - 1 && window.Bottom >= screen.Bottom - 1;
        }

        Rectangle ForegroundCoverage()
        {
            IntPtr hwnd = Win32Ui.GetForegroundWindowHandle();
            if (hwnd == IntPtr.Zero || IsIconic(hwnd) || !IsWindowVisible(hwnd)) return Rectangle.Empty;
            if (knownWindow != hwnd)
            {
                knownWindow = hwnd;
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                ignoreDesktop = pid == GetCurrentProcessId() || hwnd == GetShellWindow() || hwnd == GetDesktopWindow();
                if (!ignoreDesktop)
                {
                    var name = new StringBuilder(64);
                    GetClassName(hwnd, name, name.Capacity);
                    string cls = name.ToString();
                    ignoreDesktop = cls == "WorkerW" || cls == "Progman" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd";
                }
            }
            RECT r;
            if (ignoreDesktop || !GetWindowRect(hwnd, out r)) return Rectangle.Empty;
            Rectangle area = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            Rectangle bounds = Screen.FromHandle(hwnd).Bounds;
            return CoversMonitor(area, bounds, GetWindowLongPtrSafe(hwnd, -16).ToInt64()) ? area : Rectangle.Empty;
        }

        void CheckCoveredScreens(double now)
        {
            if (now < nextScreenCheck) return;
            nextScreenCheck = now + 0.23;
            Rectangle area = settings.HideFullscreen && !bossHidden && !settings.Paused
                ? ForegroundCoverage() : Rectangle.Empty;
            if (area.IsEmpty && coveringBounds.IsEmpty) return;
            ApplyCoverage(area, Cursor.Position);
        }

        void ApplyCoverage(Rectangle area, Point pointer)
        {
            coveringBounds = area;
            PicturePin.Cover(bossHidden, area);
            if (!area.IsEmpty && clipWindow != null && clipWindow.Strip != null &&
                !clipWindow.Strip.IsDisposed && area.IntersectsWith(clipWindow.Strip.Bounds)) clipWindow.CloseStrip();
            if (!area.IsEmpty && dictation != null && !dictation.IsDisposed && area.IntersectsWith(dictation.Bounds))
                CloseDictation();
            if (!area.IsEmpty && activeTaskToast != null) DeferTaskToast();
            bool follows = settings.FollowMode == (int)PetFollowMode.FollowMouse;
            Point here = new Point((int)Math.Round(lastPetWorldX), (int)Math.Round(lastPetWorldY));
            bool hideDock = !area.IsEmpty && edgeDock != null && area.Contains(edgeDock.AnchorPoint);
            bool hideMain = !area.IsEmpty && (scurryActive
                ? (area.Contains(here) || hideDock)
                : area.Contains(follows && !stayPutMouseDown && !pointerDrag.Dragging ? pointer : here));
            bool dockChanged = hideDock != dockCovered;
            dockCovered = hideDock;
            if (hideMain != mainCovered)
            {
                mainCovered = hideMain;
                pendingClickMask = pendingWheelDelta = 0;
                pointerDrag = new PointerDrag();
                if (!mainCovered && follows && !scurryActive && !area.IsEmpty)
                {
                    // 从全屏显示器移到另一屏后，直接在可用屏幕恢复。
                    brain.Reset(pointer.X, pointer.Y, clock.Elapsed.TotalSeconds);
                    lastPetWorldX = pointer.X; lastPetWorldY = pointer.Y;
                }
                SyncMainPetVisibility();
            }
            if (dockChanged)
            {
                SyncEdgeDockVisibility();
                SyncPetInput();
            }
        }
    }
}
