using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CodexUsageOverlay.Tests
{
    public static class WindowBackdropTests
    {
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
        [Case("Backdrop")] public static void BackdropPolicyHonoursPlatformAndAccessibilityRestrictions()
        {
            Assert.True(WindowBackdrop.AllowsNative(new Version(10, 0, 22621), true, false, true, true, false), "Supported desktop acrylic was disabled");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 22000), true, false, true, true, false), "Older Windows was sent an unsupported backdrop attribute");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 26200), false, false, true, true, false), "Composition-disabled desktop still requests acrylic");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 26200), true, true, true, true, false), "High contrast still requests acrylic");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 26200), true, false, false, true, false), "Windows transparency preference was ignored");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 26200), true, false, true, false, false), "Explicitly disabled backdrop was enabled");
            Assert.True(!WindowBackdrop.AllowsNative(new Version(10, 0, 26200), true, false, true, true, true), "Layered window was sent an incompatible backdrop");
        }
        [Case("Backdrop")] public static void TitleBarHasOnePillWithTransparentCornersAndNoWindowFrame()
        {
            var card = new OverlayWindow(AppDomain.CurrentDomain.BaseDirectory);
            var target = new TargetState { Verified = true, Visible = true, MainWindow = true, Foreground = true };
            var settings = new OverlaySettings { ImageMode = "None" };
            var view = new QuotaView { State = DisplayState.Loading, Status = "Checking usage" };
            try
            {
                foreach (string theme in new[] { "Light", "Dark" })
                foreach (int width in new[] { 1200, 600 })
                {
                    settings.Theme = theme;
                    settings.BackgroundColor = width == 600 ? "#303030" : "Auto";
                    target.ClientPixels = new Rect(-10000, -10000, width, 700);
                    var placement = PlacementPolicy.Calculate(target, settings, false);
                    card.Apply(view, settings, placement); card.UpdateLayout();
                    var handle = new WindowInteropHelper(card).Handle;
                    Assert.True(card.AllowsTransparency && (GetWindowLongPtr(handle, -20).ToInt64() & 0x80000) != 0,
                        "The widget must retain per-pixel transparency instead of a framed acrylic window");
                    Assert.Equal((byte)0, ((SolidColorBrush)card.Background).Color.A);
                    Assert.Equal((byte)0, HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor.A);
                    var pill = (Border)card.Content;
                    Assert.True(pill.Effect == null && card.Effect == null, "The widget should not cast a shadow");
                    Assert.Equal(placement.HeightDip / 2, pill.CornerRadius.TopLeft);
                    int w = (int)placement.WidthDip, h = (int)placement.HeightDip;
                    var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(pill);
                    byte[] pixels = new byte[w * h * 4];
                    bitmap.CopyPixels(pixels, w * 4, 0);
                    Func<int, int, byte> alpha = (x, y) => pixels[(y * w + x) * 4 + 3];
                    foreach (int x in new[] { 2, w - 3 })
                    foreach (int y in new[] { 2, h - 3 })
                        Assert.Equal((byte)0, alpha(x, y));
                    Assert.True(alpha(w / 2, h / 2) > 190, "Missing pill fill");
                }
            }
            finally { card.Close(); }
        }
        [Case("Backdrop")] public static void DisabledBackdropPaintsOpaqueFallbackAndPreservesWindowBehaviour()
        {
            var window = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, ShowInTaskbar = false, ShowActivated = false, Width = 44, Height = 152 };
            var original = new SolidColorBrush(Color.FromArgb(80, 36, 40, 44)); original.Freeze();
            using (var backdrop = WindowBackdrop.Attach(window, null))
            {
                try
                {
                    backdrop.Apply(true, original, false);
                    new WindowInteropHelper(window).EnsureHandle();
                    Assert.True(!backdrop.IsActive, "Disabled backdrop was marked active");
                    var background = window.Background as SolidColorBrush;
                    Assert.True(background != null && background.Color.A == 255, "Fallback retained transparent pixels without a compositor backdrop");
                    Assert.Equal((byte)36, background.Color.R); Assert.Equal((byte)40, background.Color.G); Assert.Equal((byte)44, background.Color.B);
                    Assert.Equal((byte)80, original.Color.A);
                    Assert.True(!window.ShowActivated && !window.ShowInTaskbar && window.WindowStyle == WindowStyle.None, "Backdrop changed activation or taskbar behaviour");
                    Assert.Equal(44.0, window.Width); Assert.Equal(152.0, window.Height);
                }
                finally { window.Close(); }
            }
        }
        [Case("Backdrop")] public static void DisposedBackdropCannotReactivateOrRewriteTheWindow()
        {
            var window = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true };
            var backdrop = WindowBackdrop.Attach(window, null);
            try
            {
                backdrop.Apply(false, Brushes.White, false); new WindowInteropHelper(window).EnsureHandle();
                backdrop.Dispose();
                window.Background = Brushes.Magenta;
                backdrop.Apply(true, Brushes.Black, true);
                Assert.True(!backdrop.IsActive, "Disposed controller retained an active backdrop");
                Assert.True(object.ReferenceEquals(window.Background, Brushes.Magenta), "Disposed controller still rewrites its window");
            }
            finally { backdrop.Dispose(); window.Close(); }
        }
        [Case("Backdrop")] public static void NativeBackdropUsesTransparentNonLayeredCompositionAndDisablesCleanly()
        {
            var window = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, ShowActivated = false };
            bool callbackActive = false;
            using (var backdrop = WindowBackdrop.Attach(window, value => callbackActive = value))
            {
                try
                {
                    bool transparency = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1)) == 1;
                    if (window.AllowsTransparency || SystemParameters.HighContrast || !transparency)
                    { Console.WriteLine("SKIP native acrylic read-back: desktop backdrop is not eligible on this system"); return; }
                    backdrop.Apply(true, Brushes.Black);
                    IntPtr handle = new WindowInteropHelper(window).EnsureHandle();
                    Assert.True(backdrop.IsActive && callbackActive, "Eligible native backdrop did not activate its material callback");
                    Assert.True((GetWindowLongPtr(handle, -20).ToInt64() & 0x00080000) == 0, "Acrylic window retained per-pixel layering");
                    int material;
                    Assert.Equal(0, DwmGetWindowAttribute(handle, 38, out material, sizeof(int))); Assert.Equal(3, material);
                    Assert.Equal((byte)0, HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor.A);
                    window.Background = Brushes.Red;
                    backdrop.Apply(true, Brushes.Black);
                    Assert.Equal((byte)0, ((SolidColorBrush)window.Background).Color.A);
                    backdrop.Apply(false, Brushes.White, false);
                    Assert.True(!backdrop.IsActive && !callbackActive, "Disabling native backdrop left the material callback active");
                    Assert.Equal(0, DwmGetWindowAttribute(handle, 38, out material, sizeof(int))); Assert.Equal(1, material);
                    Assert.Equal((byte)255, HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor.A);
                }
                finally { window.Close(); }
            }
        }
        [Case("Backdrop")] public static void MaterialCallbackRepaintsFallbackWhenItsThemeChanges()
        {
            var surface = new Border { Background = Brushes.Magenta };
            var window = new Window { Content = surface, WindowStyle = WindowStyle.None, AllowsTransparency = true };
            using (var backdrop = WindowBackdrop.Attach(window, active => surface.Background = window.Background))
            {
                try
                {
                    backdrop.Apply(false, Brushes.White, false);
                    Assert.Equal(Colors.White, ((SolidColorBrush)surface.Background).Color);
                    backdrop.Apply(true, Brushes.Black, false);
                    Assert.Equal(Colors.Black, ((SolidColorBrush)surface.Background).Color);
                }
                finally { window.Close(); }
            }
        }
    }
}
