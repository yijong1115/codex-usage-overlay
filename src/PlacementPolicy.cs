using System;
using System.Windows;

namespace CodexUsageOverlay
{
    public sealed class TargetState
    {
        public IntPtr Hwnd;
        public int ProcessId;
        public bool Verified, Visible, Minimized, Cloaked, Foreground, MainWindow, BlockedByDialog, DesktopTransition;
        public Rect ClientPixels;
        public double DpiScale = 1;
        public Rect? ProfilePixels;
    }
    public sealed class TargetStateEventArgs : EventArgs
    {
        public TargetState State;
        public TargetStateEventArgs(TargetState state) { State = state; }
    }
    public interface IWindowTracker : IDisposable
    {
        event EventHandler<TargetStateEventArgs> Changed;
        TargetState Current { get; }
        void Reconcile();
    }
    public sealed class PlacementResult
    {
        public bool Show, TitleBar, Compact;
        public double WidthDip, HeightDip;
        public Rect BoundsPixels;
        public string Status;
    }
    public static class PlacementPolicy
    {
        // Logical units in the current desktop layout. Leave the menu and
        // caption buttons clickable, even when expanded mode is preferred.
        const double Menu = 292, Caption = 140, DragSpace = 32;
        public const double BarHeight = 34, CompactWidth = 48, TextWidth = 206, ImageWidth = 40;
        public static Point DetailsOrigin(PlacementResult card, double scale, Rect available, Size popup)
        {
            Rect b = card.BoundsPixels;
            double x = b.Right / scale + 8;
            if (card.TitleBar) x = (b.Left + b.Width / 2) / scale - popup.Width / 2;
            else if (x + popup.Width > available.Right) x = b.Left / scale - popup.Width - 8;
            double y = card.TitleBar ? b.Bottom / scale + 8 : b.Top / scale;
            return new Point(Math.Max(available.Left, Math.Min(available.Right - popup.Width, x)),
                             Math.Max(available.Top, Math.Min(available.Bottom - popup.Height, y)));
        }
        public static PlacementResult Calculate(TargetState target, OverlaySettings settings, bool ownInteraction)
        {
            var result = new PlacementResult { Status = "Waiting for an active Codex window" };
            if (target == null || !target.Verified || !target.MainWindow || !target.Visible || target.Minimized || target.Cloaked || target.BlockedByDialog || target.DesktopTransition || (!target.Foreground && !ownInteraction)) return result;
            double s = target.DpiScale;
            if (double.IsNaN(s) || double.IsInfinity(s) || s < 0.5 || s > 8) return result;
            if (target.ClientPixels.IsEmpty) return result;
            result.TitleBar = settings.Position == "Title bar";
            double x = settings.OffsetXDip, y = target.ClientPixels.Height / s - settings.OffsetBottomDip - settings.HeightDip;
            result.WidthDip = settings.WidthDip; result.HeightDip = settings.HeightDip;
            if (result.TitleBar)
            {
                double client = target.ClientPixels.Width / s;
                double room = client - Menu - Caption;
                double full = TextWidth + (settings.ImageMode == "None" ? 0 : ImageWidth);
                if (room < CompactWidth) { result.Status = "Waiting for space in the title bar"; return result; }
                result.Compact = settings.DisplayMode == "Always compact" || room < full + DragSpace ||
                    (settings.DisplayMode == "Automatic" && (client - full) / 2 < Menu + DragSpace);
                result.WidthDip = result.Compact ? CompactWidth : full; result.HeightDip = BarHeight;
                x = Math.Max(Menu, Math.Min((client - result.WidthDip) / 2, client - Caption - result.WidthDip));
                y = 3;
            }
            double width = result.WidthDip * s, height = result.HeightDip * s;
            if (width <= 0 || height <= 0 || double.IsNaN(width) || double.IsNaN(height) || double.IsInfinity(width) || double.IsInfinity(height)) return result;
            var rect = new Rect(target.ClientPixels.Left + x * s, target.ClientPixels.Top + y * s, width, height);
            if (!target.ClientPixels.Contains(rect)) { result.Status = "Placement needs adjusting — card is outside the app"; return result; }
            if (target.ProfilePixels.HasValue)
            {
                Rect protectedArea = target.ProfilePixels.Value; protectedArea.Inflate(8 * s, 8 * s);
                if (rect.IntersectsWith(protectedArea)) { result.Status = "Placement needs adjusting — profile clearance"; return result; }
            }
            result.Show = true; result.BoundsPixels = rect;
            result.Status = !result.TitleBar ? "Floating card" : result.Compact ? "Title bar · Compact" : "Title bar · Expanded";
            return result;
        }
    }
}
