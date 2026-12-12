using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CodexUsageOverlay
{
    // Uses the documented Windows 11 Desktop Acrylic backdrop. DWM owns the
    // background composition; the widget never samples or blurs screen pixels.
    public sealed class WindowBackdrop : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct VersionInfo
        {
            public int Size, Major, Minor, Build, Platform;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string ServicePack;
        }
        [StructLayout(LayoutKind.Sequential)] struct Margins
        { public int Left, Right, Top, Bottom; }
        [DllImport("ntdll.dll", CharSet = CharSet.Unicode)] static extern int RtlGetVersion(ref VersionInfo version);
        [DllImport("dwmapi.dll")] static extern int DwmIsCompositionEnabled([MarshalAs(UnmanagedType.Bool)] out bool enabled);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
        readonly Window window;
        readonly Action<bool> activeChanged;
        readonly bool tintOnly;
        readonly Version os;
        HwndSource source;
        IntPtr handle;
        bool disposed, requested, dark, transparency, composition, nativeAttempted, nativeFailed, preferenceRefreshPending;
        Brush fallback = Brushes.White;
        string appliedKey;
        public bool IsActive { get; private set; }
        public static WindowBackdrop Attach(Window window, Action<bool> activeChanged, bool tintOnly = false)
        {
            if (window == null) throw new ArgumentNullException("window");
            return new WindowBackdrop(window, activeChanged, tintOnly);
        }
        WindowBackdrop(Window target, Action<bool> changed, bool tintOnly)
        {
            window = target; activeChanged = changed; this.tintOnly = tintOnly;
            if (!tintOnly) os = ReadVersion();
            ReadPreferences();
            // AllowsTransparency is immutable once the native HWND is created.
            // Keep the original layered fallback on systems without this API.
            if (!tintOnly && IsSupported(os) && composition && new WindowInteropHelper(window).Handle == IntPtr.Zero)
                window.AllowsTransparency = false;
            window.SourceInitialized += OnSourceInitialized;
            window.Closed += OnClosed;
            SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero) InitializeSource();
        }
        internal static bool AllowsNative(Version version, bool composition, bool highContrast, bool transparency, bool enabled, bool layered)
        { return IsSupported(version) && composition && !highContrast && transparency && enabled && !layered; }
        static bool IsSupported(Version version)
        { return version != null && (version.Major > 10 || version.Major == 10 && version.Build >= 22621); }
        static Version ReadVersion()
        {
            try
            {
                var version = new VersionInfo(); version.Size = Marshal.SizeOf(typeof(VersionInfo));
                if (RtlGetVersion(ref version) == 0) return new Version(version.Major, version.Minor, version.Build);
            }
            catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
            return new Version(0, 0);
        }
        void ReadPreferences()
        {
            try { transparency = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1)) == 1; }
            catch { transparency = false; }
            try { bool value; composition = DwmIsCompositionEnabled(out value) >= 0 && value; }
            catch (DllNotFoundException) { composition = false; } catch (EntryPointNotFoundException) { composition = false; }
        }
        static Brush Opaque(Brush brush, bool dark)
        {
            var solid = brush as SolidColorBrush;
            if (solid == null) return dark ? Brushes.Black : Brushes.White;
            Color color = solid.Color; color.A = 255;
            var result = new SolidColorBrush(color); result.Freeze(); return result;
        }
        public void Apply(bool dark, Brush fallback, bool enabled = true)
        {
            if (disposed) return;
            this.dark = dark; this.fallback = Opaque(fallback, dark); requested = enabled;
            Refresh();
        }
        void OnSourceInitialized(object sender, EventArgs e) { InitializeSource(); Refresh(); }
        void InitializeSource()
        {
            handle = new WindowInteropHelper(window).Handle; source = HwndSource.FromHwnd(handle);
            if (source != null) source.AddHook(WindowMessage);
        }
        void OnClosed(object sender, EventArgs e) { Dispose(); }
        void OnSystemParametersChanged(object sender, PropertyChangedEventArgs e) { ScheduleRefresh(); }
        void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) { ScheduleRefresh(); }
        void ScheduleRefresh()
        {
            if (disposed || preferenceRefreshPending || window.Dispatcher.HasShutdownStarted) return;
            preferenceRefreshPending = true;
            // WM_SETTINGCHANGE can arrive inside a native call. Defer and coalesce
            // preference work instead of re-entering DWM from its message hook.
            window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(PreferencesChanged));
        }
        void PreferencesChanged()
        {
            preferenceRefreshPending = false;
            if (disposed) return;
            ReadPreferences(); appliedKey = null; nativeFailed = false; Refresh();
        }
        IntPtr WindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Settings and DWM composition changes are event-driven, never polled.
            if (message == 0x001A || message == 0x031E || message == 0x031A) ScheduleRefresh();
            return IntPtr.Zero;
        }
        void Refresh()
        {
            if (disposed) return;
            bool highContrast = SystemParameters.HighContrast;
            // A native acrylic frame adds its own corners and drop shadow. For
            // the widget, paint only the WPF pill, even when its fill is solid.
            if (tintOnly)
            {
                IsActive = requested && composition && transparency && !highContrast;
                if (activeChanged != null) activeChanged(IsActive);
                return;
            }
            Brush effectiveFallback = highContrast ? Opaque(SystemColors.WindowBrush, dark) : fallback;
            bool useNative = AllowsNative(os, composition, highContrast, transparency, requested, window.AllowsTransparency) && !nativeFailed;
            string key = useNative + "|" + dark + "|" + highContrast + "|" + effectiveFallback.ToString() + "|" + handle;
            if (key == appliedKey) { PaintWindow(IsActive, effectiveFallback); return; }
            appliedKey = key;
            bool active = false;
            if (handle != IntPtr.Zero && IsSupported(os) && !window.AllowsTransparency)
            {
                try
                {
                    int theme = dark ? 1 : 0, corner = 2;
                    DwmSetWindowAttribute(handle, 20, ref theme, sizeof(int));
                    DwmSetWindowAttribute(handle, 33, ref corner, sizeof(int));
                    int material = useNative ? 3 : 1;
                    int result = DwmSetWindowAttribute(handle, 38, ref material, sizeof(int));
                    nativeAttempted = true;
                    var margins = useNative ? new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 } : new Margins();
                    active = useNative && result >= 0 && DwmExtendFrameIntoClientArea(handle, ref margins) >= 0;
                    if (!active && useNative)
                    {
                        nativeFailed = true;
                        material = 1; DwmSetWindowAttribute(handle, 38, ref material, sizeof(int));
                        margins = new Margins(); DwmExtendFrameIntoClientArea(handle, ref margins);
                    }
                    else if (!useNative) DwmExtendFrameIntoClientArea(handle, ref margins);
                }
                catch (DllNotFoundException) { nativeFailed = true; }
                catch (EntryPointNotFoundException) { nativeFailed = true; }
            }
            PaintWindow(active, effectiveFallback);
            IsActive = active;
            // Repaint on a real theme/preference/material-key change as well as
            // native on/off transitions. The stored key prevents callback loops.
            if (activeChanged != null) activeChanged(active);
        }
        void PaintWindow(bool active, Brush effectiveFallback)
        {
            var desired = (SolidColorBrush)(active ? Brushes.Transparent : effectiveFallback);
            var current = window.Background as SolidColorBrush;
            if (current == null || current.Color != desired.Color) window.Background = desired;
            Color compositionColor = active ? Colors.Transparent : desired.Color;
            if (source != null && source.CompositionTarget != null && source.CompositionTarget.BackgroundColor != compositionColor)
                source.CompositionTarget.BackgroundColor = compositionColor;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true;
            window.SourceInitialized -= OnSourceInitialized; window.Closed -= OnClosed;
            SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged; SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            if (source != null && !source.IsDisposed) source.RemoveHook(WindowMessage);
            if (nativeAttempted && handle != IntPtr.Zero)
            {
                try { int material = 1; DwmSetWindowAttribute(handle, 38, ref material, sizeof(int)); }
                catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { }
            }
            IsActive = false; source = null; handle = IntPtr.Zero;
        }
    }
}
