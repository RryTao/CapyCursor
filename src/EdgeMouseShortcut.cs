using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace CapyCursor
{
    // 只拦截 Alt + 中键。边缘注视复用左键按下通知，原应用仍能正常收到拖动。
    internal sealed class EdgeMouseShortcut : IDisposable
    {
        internal const int ToggleMessage = 0x8000 + 142;
        internal const int AltMessage = ToggleMessage + 1;
        internal const int DragMessage = ToggleMessage + 2;
        internal volatile bool Sampling, WatchAlt, WatchDockDrag;
        internal static bool LeftDown { get { return GetAsyncKeyState(1) < 0; } }
        const int LeftButtonDown = 0x201, MiddleDown = 0x207, MiddleUp = 0x208, Quit = 0x12, MouseHook = 14;
        const int InputFlagsOffset = 12; // MSLLHOOKSTRUCT 中 POINT 和 mouseData 后的 flags。
        readonly IntPtr owner;
        readonly MouseProc callback;
        readonly Thread worker;
        volatile uint threadId;
        volatile bool stopping;
        volatile bool captured;
        internal bool Captured { get { return captured; } }
        public volatile bool Enabled;
        public volatile bool Ready;
        public volatile bool Failed;

        delegate IntPtr MouseProc(int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")] static extern IntPtr Install(int kind, MouseProc fn, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr window, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool PostThreadMessage(uint thread, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMessage(out NativeMessage msg, IntPtr window, uint first, uint last);
        [StructLayout(LayoutKind.Sequential)]
        struct NativeMessage
        {
            public IntPtr Window;
            public uint Id;
            public UIntPtr W;
            public IntPtr L;
            public uint Time;
            public int X, Y;
            public uint Reserved;
        }

        internal static bool AltOnly()
        {
            return GetAsyncKeyState(0x12) < 0 && GetAsyncKeyState(0x11) >= 0 && GetAsyncKeyState(0x10) >= 0
                && GetAsyncKeyState(0x5B) >= 0 && GetAsyncKeyState(0x5C) >= 0;
        }

        internal EdgeMouseShortcut(IntPtr window)
        {
            owner = window;
            callback = OnMouse;
            worker = new Thread(Listen) { IsBackground = true, Name = "CapyCursor.MouseShortcut" };
            worker.Start();
        }

        // 独立消息循环。切页或加载历史记录时也不让其它程序的鼠标等待工作台。
        [DllImport("user32.dll")] static extern UIntPtr SetTimer(IntPtr owner, UIntPtr id, uint ms, IntPtr callback);
        [DllImport("user32.dll")] static extern bool KillTimer(IntPtr owner, UIntPtr id);

        void Listen()
        {
            IntPtr hook = IntPtr.Zero;
            UIntPtr timer = UIntPtr.Zero;
            try
            {
                hook = Install(MouseHook, callback, GetModuleHandle(null), 0);
                if (hook == IntPtr.Zero) { Failed = true; return; }
                threadId = GetCurrentThreadId();
                // 空闲时少唤醒。刚发现按下时加快一次确认，松开时也尽快撤去反馈。
                const uint rest = 45, confirm = 15, held = 28;
                uint interval = rest;
                timer = SetTimer(IntPtr.Zero, UIntPtr.Zero, interval, IntPtr.Zero);
                Sampling = timer != UIntPtr.Zero;
                Ready = true;
                bool previous = false, sent = false;
                NativeMessage m;
                while (!stopping && GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
                {
                    if (m.Id != 0x113) continue;
                    bool down = WatchAlt && AltOnly();
                    if (down != sent && (!down || previous))
                    {
                        sent = down;
                        PostMessage(owner, AltMessage, new IntPtr(down ? 1 : 0), IntPtr.Zero);
                    }
                    uint next = !down ? rest : (sent ? held : confirm);
                    if (next != interval)
                    {
                        UIntPtr updated = SetTimer(IntPtr.Zero, timer, next, IntPtr.Zero);
                        if (updated != UIntPtr.Zero) { timer = updated; interval = next; }
                    }
                    previous = down;
                }
            }
            catch { Failed = true; }
            finally
            {
                Sampling = false;
                if (timer != UIntPtr.Zero) KillTimer(IntPtr.Zero, timer);
                Ready = false;
                threadId = 0;
                if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
                GC.KeepAlive(callback);
            }
        }

        IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            int msg = unchecked((int)message.ToInt64());
            // 仅在主宠停靠时转发左键起点。事件继续交给原来的应用。
            if (code == 0 && msg == LeftButtonDown && WatchDockDrag && !stopping &&
                (Marshal.ReadInt32(data, InputFlagsOffset) & 1) == 0)
                PostMessage(owner, DragMessage, new IntPtr(Marshal.ReadInt32(data)), new IntPtr(Marshal.ReadInt32(data, 4)));
            if (code == 0 && (msg == MiddleDown || msg == MiddleUp) &&
                (Marshal.ReadInt32(data, InputFlagsOffset) & 1) == 0)
            {
                bool start = msg == MiddleDown && Enabled && !stopping && AltOnly() &&
                    GetAsyncKeyState(1) >= 0 && GetAsyncKeyState(2) >= 0;
                if (HandleMiddle(msg == MiddleDown, start)) return new IntPtr(1);
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }

        internal bool HandleMiddle(bool down, bool accept)
        {
            // 按下与抬起必须成对处理，即便中途先松了 Alt。
            if (!down) { bool handled = captured; captured = false; return handled; }
            if (captured) return true;
            if (accept) captured = PostMessage(owner, ToggleMessage, IntPtr.Zero, IntPtr.Zero);
            return captured;
        }

        public void Dispose()
        {
            Enabled = false;
            stopping = true;
            uint id = threadId;
            if (id != 0) PostThreadMessage(id, Quit, IntPtr.Zero, IntPtr.Zero);
            if (worker.IsAlive && Thread.CurrentThread != worker) worker.Join(180);
        }
    }
}
