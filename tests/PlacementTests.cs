using System;
using System.Windows;

namespace CodexUsageOverlay.Tests
{
    public static class PlacementTests
    {
        static TargetState Target(double scale)
        {
            return new TargetState { Hwnd = new IntPtr(1), Verified = true, MainWindow = true, Foreground = true, Visible = true, DpiScale = scale, ClientPixels = new Rect(-1000, 100, 800 * scale, 600 * scale) };
        }
        [Case("Placement")] public static void NegativeOriginPreservesAnchor()
        {
            var p = PlacementPolicy.Calculate(Target(1), new OverlaySettings { Position = "Floating card", OffsetXDip = 6, OffsetBottomDip = 54 }, false);
            Assert.True(p.Show, p.Status); Assert.Equal(-994.0, p.BoundsPixels.X); Assert.Equal(494.0, p.BoundsPixels.Y);
        }
        [Case("Placement")] public static void DpiRoundTrip125And200()
        {
            foreach (double scale in new[] { 1.25, 1.5, 2.0 })
            {
                var p = PlacementPolicy.Calculate(Target(scale), new OverlaySettings { Position = "Floating card", OffsetXDip = 6, OffsetBottomDip = 54 }, false);
                Assert.Equal(44 * scale, p.BoundsPixels.Width); Assert.Equal(152 * scale, p.BoundsPixels.Height);
                Assert.Equal(-1000 + 6 * scale, p.BoundsPixels.Left); Assert.Equal(100 + (600 - 54 - 152) * scale, p.BoundsPixels.Top);
            }
        }
        [Case("Placement")] public static void ResizeKeepsBottomGap()
        {
            var settings = new OverlaySettings { Position = "Floating card" };
            var t = Target(1); var a = PlacementPolicy.Calculate(t, settings, false); t.ClientPixels = new Rect(-1000, 100, 1200, 900);
            var b = PlacementPolicy.Calculate(t, settings, false); Assert.Equal(300.0, b.BoundsPixels.Y - a.BoundsPixels.Y);
        }
        [Case("Placement")] public static void TitleBarFollowsResizeAndDpiIncludingUpperMonitor()
        {
            var settings = new OverlaySettings { OffsetXDip = 327, OffsetBottomDip = 50 };
            foreach (double scale in new[] { 1.0, 1.25, 1.5, 2.0 })
            foreach (int width in new[] { 1920, 960, 520, 480, 1000 })
            {
                var t = Target(scale);
                t.ClientPixels = new Rect(-300, -1080, width * scale, 700 * scale);
                var p = PlacementPolicy.Calculate(t, settings, false);
                Assert.True(p.Show && p.TitleBar, p.Status);
                Assert.Equal(width < 900, p.Compact);
                Assert.True(p.BoundsPixels.Left >= -300 + 292 * scale && p.BoundsPixels.Right <= t.ClientPixels.Right - 140 * scale, "Menu or caption buttons covered");
                Assert.Equal(-1080 + 3 * scale, p.BoundsPixels.Top);
                Assert.Equal(34 * scale, p.BoundsPixels.Height);
                if (!p.Compact) Assert.Equal(-300 + width * scale / 2, p.BoundsPixels.X + p.BoundsPixels.Width / 2);
            }
            Assert.Equal(327.0, settings.OffsetXDip); Assert.Equal("Automatic", settings.DisplayMode);
        }
        [Case("Placement")] public static void ModesKeepControlsClearAndUseActualAvailableSpace()
        {
            var t = Target(1); var s = new OverlaySettings();
            Assert.True(PlacementPolicy.Calculate(t, s, false).Compact, "Auto should avoid crowding the menu");
            s.DisplayMode = "Always expanded";
            Assert.True(!PlacementPolicy.Calculate(t, s, false).Compact, "Expanded mode ignored usable space");
            t.ClientPixels = new Rect(0, 0, 600, 400);
            Assert.True(PlacementPolicy.Calculate(t, s, false).Compact, "Expanded mode overlapped controls");
            t.ClientPixels = new Rect(0, 0, 1200, 800);
            s.DisplayMode = "Always compact";
            Assert.True(PlacementPolicy.Calculate(t, s, false).Compact, "Compact preference ignored");
            s.ImageMode = "None"; s.DisplayMode = "Automatic";
            Assert.Equal(206.0, PlacementPolicy.Calculate(t, s, false).BoundsPixels.Width);
            t.ClientPixels = new Rect(0, 0, 430, 400);
            Assert.True(!PlacementPolicy.Calculate(t, s, false).Show, "Unsafe title bar should hide");
        }
        [Case("Placement")] public static void PanelStaysBelowTitleAndWithinWorkArea()
        {
            var t = Target(1.25);
            var bar = PlacementPolicy.Calculate(t, new OverlaySettings(), false);
            var pos = PlacementPolicy.DetailsOrigin(bar, 1.25, new Rect(-800, 80, 800, 600), new Size(332, 390));
            Assert.Equal(-566.0, pos.X); Assert.Equal(125.0, pos.Y);
            t.ClientPixels = new Rect(-1900, -1080, 1000, 720);
            bar = PlacementPolicy.Calculate(t, new OverlaySettings(), false);
            pos = PlacementPolicy.DetailsOrigin(bar, 1.25, new Rect(-1500, -864, 500, 576), new Size(332, 390));
            Assert.Equal(-1332.0, pos.X); Assert.Equal(-819.0, pos.Y);
        }
        [Case("Placement")] public static void OversizedCardHides()
        {
            var t = Target(1); t.ClientPixels = new Rect(0, 0, 40, 100); Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), false).Show, "Card leaves client area");
        }
        [Case("Placement")] public static void ProfileCollisionHides()
        {
            var t = Target(1); t.ProfilePixels = new Rect(-994, 500, 28, 28); Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings { Position = "Floating card", OffsetXDip = 6, OffsetBottomDip = 54 }, false).Show, "Profile covered");
        }
        [Case("Placement")] public static void ForeignForegroundHides()
        {
            var t = Target(1); t.Foreground = false; Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), false).Show, "Card remains over another app");
        }
        [Case("Placement")] public static void OwnedPopupKeepsEligibleTarget()
        {
            var t = Target(1); t.Foreground = false; Assert.True(PlacementPolicy.Calculate(t, new OverlaySettings(), true).Show, "Own popup hides eligible target");
            t.Minimized = true; Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), true).Show, "Own popup overrides minimization");
        }
        [Case("Placement")] public static void MinimizedCloakedOrUnknownHides()
        {
            var t = Target(1); t.Cloaked = true; Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), false).Show, "Cloaked window shown");
            t.Cloaked = false; t.Verified = false; Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), false).Show, "Unverified window shown");
            t.Verified = true; t.BlockedByDialog = true; Assert.True(!PlacementPolicy.Calculate(t, new OverlaySettings(), true).Show, "Dialog ignored");
        }
    }
}
