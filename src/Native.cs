using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace KeyboardMess
{
    internal static class Native
    {
        [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] internal static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref ThreadInfo info);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Point point);
        [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref InputTime info);
        [StructLayout(LayoutKind.Sequential)]
        private struct InputTime { public uint size, tick; }

        internal static uint Idle()
        {
            var info = new InputTime { size = 8 };
            return GetLastInputInfo(ref info) ? unchecked((uint)Environment.TickCount - info.tick) : uint.MaxValue;
        }

        internal static Point CaretPoint()
        {
            var info = new ThreadInfo { size = Marshal.SizeOf(typeof(ThreadInfo)) };
            if (GetGUIThreadInfo(0, ref info) && info.caret != IntPtr.Zero)
            {
                var point = new Point(info.left, info.bottom);
                if (ClientToScreen(info.caret, ref point)) return point;
            }
            return Cursor.Position;
        }
        [DllImport("user32.dll")] internal static extern short GetKeyState(int key);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder text, int size);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] internal static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessageTimeout(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);

        [StructLayout(LayoutKind.Sequential)]
        private struct ThreadInfo
        {
            public int size, flags;
            public IntPtr active, focus, capture, menuOwner, moveSize, caret;
            public int left, top, right, bottom;
        }

        // Win64 INPUT is a tagged union. KEYBDINPUT.dwFlags starts at byte 12.
        [StructLayout(LayoutKind.Explicit, Size = 40)]
        private struct Input
        {
            [FieldOffset(0)] public uint type;
            [FieldOffset(8)] public ushort key;
            [FieldOffset(12)] public uint flags;
        }

        internal static IntPtr Focus()
        {
            var info = new ThreadInfo { size = Marshal.SizeOf(typeof(ThreadInfo)) };
            return GetGUIThreadInfo(0, ref info) ? info.focus : IntPtr.Zero;
        }

        internal static string ClassName(IntPtr handle)
        {
            var name = new StringBuilder(256);
            GetClassName(handle, name, name.Capacity);
            return name.ToString();
        }

        internal static int Send(IntPtr hwnd, uint message, IntPtr w, IntPtr l)
        {
            IntPtr result;
            if (SendMessageTimeout(hwnd, message, w, l, 2, 750, out result) == IntPtr.Zero)
                throw new InvalidOperationException("تعذّر الوصول لخانة الكتابة.");
            return unchecked((int)result.ToInt64());
        }

        internal static bool ModifiersUp()
        {
            foreach (int key in new[] { 16, 17, 18, 91, 92 })
                if (GetAsyncKeyState(key) < 0) return false;
            return true;
        }

        internal static void Ctrl(Keys key)
        {
            var events = new[] {
                new Input { type = 1, key = 17 },
                new Input { type = 1, key = (ushort)key },
                new Input { type = 1, key = (ushort)key, flags = 2 },
                new Input { type = 1, key = 17, flags = 2 }
            };
            if (SendInput(4, events, Marshal.SizeOf(typeof(Input))) != 4)
                throw new InvalidOperationException("التطبيق ما سمح باستخدام الاختصار.");
        }
    }
}
