using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace KeyboardMess
{
    // Keep the original clipboard formats, including HTML, images and file lists.
    internal sealed class Paste : IDisposable
    {
        [DllImport("user32.dll")] private static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] private static extern bool CloseClipboard();
        [DllImport("user32.dll")] private static extern bool EmptyClipboard();
        [DllImport("user32.dll")] private static extern uint EnumClipboardFormats(uint format);
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardData(uint format);
        [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr handle);
        [DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();
        [DllImport("user32.dll")] private static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterClipboardFormat(string name);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, UIntPtr size);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr memory);
        [DllImport("ole32.dll")] private static extern IntPtr OleDuplicateData(IntPtr data, uint format, uint flags);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr data);
        [DllImport("gdi32.dll")] private static extern bool DeleteEnhMetaFile(IntPtr data);
        [DllImport("gdi32.dll")] private static extern bool DeleteMetaFile(IntPtr data);

        private readonly IntPtr owner;
        private readonly List<KeyValuePair<uint, IntPtr>> saved = new List<KeyValuePair<uint, IntPtr>>();
        private static readonly uint Ignored = RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
        private static readonly uint History = RegisterClipboardFormat("CanIncludeInClipboardHistory");
        private static readonly uint Cloud = RegisterClipboardFormat("CanUploadToCloudClipboard");
        private const string Failure = "الحافظة مشغولة أو فيها محتوى بيتعذّر حفظه. جرّب مرة تانية.";
        private uint temporary;
        private bool changed;

        internal Paste(IntPtr hwnd) { owner = hwnd; }

        private void Open()
        {
            for (int i = 0; i < 30; i++)
            {
                if (OpenClipboard(owner)) return;
                Thread.Sleep(12);
            }
            throw new InvalidOperationException(Failure);
        }

        private static void Put(uint format, byte[] bytes)
        {
            IntPtr data = GlobalAlloc(2, (UIntPtr)bytes.Length);
            IntPtr address = GlobalLock(data);
            if (address != IntPtr.Zero)
            {
                Marshal.Copy(bytes, 0, address, bytes.Length);
                GlobalUnlock(data);
                if (SetClipboardData(format, data) != IntPtr.Zero) return;
            }
            GlobalFree(data);
            throw new InvalidOperationException(Failure);
        }

        internal void Insert(string text, Action checkTarget)
        {
            Open();
            try
            {
                for (uint id = EnumClipboardFormats(0); id != 0; id = EnumClipboardFormats(id))
                {
                    // Owner-display and app-private handles cannot be reliably cloned.
                    if (id == 0x80 || (id >= 0x200 && id < 0x400))
                        throw new InvalidOperationException(Failure);
                    IntPtr data = GetClipboardData(id);
                    IntPtr copy = data == IntPtr.Zero ? IntPtr.Zero : OleDuplicateData(data, id, 2);
                    if (copy == IntPtr.Zero) throw new InvalidOperationException(Failure);
                    saved.Add(new KeyValuePair<uint, IntPtr>(id, copy));
                }
                if (!EmptyClipboard()) throw new InvalidOperationException(Failure);
                changed = true;
                Put(Ignored, new byte[4]);
                Put(History, new byte[4]);
                Put(Cloud, new byte[4]);
                Put(13, Encoding.Unicode.GetBytes(text + "\0"));
            }
            finally
            {
                CloseClipboard();
                // Windows creates additional text formats when the clipboard closes.
                temporary = GetClipboardSequenceNumber();
            }
            checkTarget();
            if (GetClipboardOwner() != owner || GetClipboardSequenceNumber() != temporary)
                throw new InvalidOperationException(Failure);
            Native.Ctrl(Keys.V);
            Thread.Sleep(280);
        }

        public void Dispose()
        {
            try
            {
                if (!changed) return;
                Open();
                try
                {
                    // A new copy by the user always wins.
                    if (GetClipboardOwner() != owner || !EmptyClipboard()) return;
                    for (int i = 0; i < saved.Count; i++)
                    {
                        var entry = saved[i];
                        if (SetClipboardData(entry.Key, entry.Value) != IntPtr.Zero)
                            saved[i] = new KeyValuePair<uint, IntPtr>(entry.Key, IntPtr.Zero);
                    }
                }
                finally { CloseClipboard(); }
            }
            finally
            {
                foreach (var item in saved)
                {
                    if (item.Value == IntPtr.Zero) continue;
                    switch (item.Key)
                    {
                        case 2: case 9: case 0x82: DeleteObject(item.Value); break;
                        case 14: case 0x8e: DeleteEnhMetaFile(item.Value); break;
                        case 3: case 0x83:
                            IntPtr ptr = GlobalLock(item.Value);
                            if (ptr != IntPtr.Zero)
                            {
                                DeleteMetaFile(Marshal.ReadIntPtr(ptr, IntPtr.Size == 8 ? 16 : 12));
                                GlobalUnlock(item.Value);
                            }
                            GlobalFree(item.Value);
                            break;
                        default: GlobalFree(item.Value); break;
                    }
                }
            }
        }
    }
}
