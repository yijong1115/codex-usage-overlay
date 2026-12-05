using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CodexUsageOverlay
{
    // A popup owns this listener only while it is open. Mouse movement is ignored,
    // coordinates are never retained, and every event continues to its destination.
    public sealed class OutsideClickMonitor : IDisposable
    {
        delegate IntPtr MouseHook(int code, IntPtr message, IntPtr data);
        [StructLayout(LayoutKind.Sequential)] struct MouseInput
        { public int X, Y; public uint MouseData, Flags, Time; public UIntPtr ExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] struct WindowRect
        { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int kind, MouseHook callback, IntPtr module, uint thread);
        [DllImport("user32.dll", SetLastError = true)] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out WindowRect rect);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        readonly Window popup;
        readonly Func<Point, bool> usageTrigger;
        readonly Action outside;
        readonly MouseHook callback;
        IntPtr hook;
        bool disposed, pending;
        public OutsideClickMonitor(Window details, Func<Point, bool> isUsageTrigger, Action clickedOutside)
        {
            popup = details; usageTrigger = isUsageTrigger; outside = clickedOutside; callback = OnMouse;
            hook = SetWindowsHookEx(14, callback, GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
        }
        internal static bool ShouldDismiss(MouseButton button, bool insidePopup, bool usageTrigger)
        { return !insidePopup && !(button == MouseButton.Left && usageTrigger); }
        bool InsidePopup(Point point)
        {
            WindowRect rect; IntPtr handle = new WindowInteropHelper(popup).Handle;
            return handle != IntPtr.Zero && GetWindowRect(handle, out rect) && point.X >= rect.Left && point.X < rect.Right && point.Y >= rect.Top && point.Y < rect.Bottom;
        }
        internal void ObserveMouseDown(MouseButton button, Point point)
        {
            if (disposed || pending) return;
            if (!ShouldDismiss(button, InsidePopup(point), button == MouseButton.Left && usageTrigger != null && usageTrigger(point))) return;
            pending = true;
            // Leave the hook immediately; never do layout or close a window inside it.
            popup.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
            {
                if (disposed) return; pending = false; outside();
            }));
        }
        IntPtr OnMouse(int code, IntPtr message, IntPtr data)
        {
            try
            {
                if (code >= 0 && !disposed && !pending)
                {
                    int kind = message.ToInt32(); MouseButton button;
                    if (kind == 0x0201) button = MouseButton.Left;
                    else if (kind == 0x0204) button = MouseButton.Right;
                    else if (kind == 0x0207) button = MouseButton.Middle;
                    else if (kind == 0x020B) button = MouseButton.XButton1;
                    else return CallNextHookEx(IntPtr.Zero, code, message, data);
                    var input = (MouseInput)Marshal.PtrToStructure(data, typeof(MouseInput));
                    ObserveMouseDown(button, new Point(input.X, input.Y));
                }
            }
            catch { /* A failed hit test must never interfere with another application's input. */ }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            GC.KeepAlive(callback);
        }
    }
}
