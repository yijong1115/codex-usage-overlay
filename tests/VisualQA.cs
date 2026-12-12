using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexUsageOverlay.Tests
{
    public static class VisualQA
    {
        public static int RenderSettings(string section, string theme = "Light")
        {
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            var settings = new OverlaySettings { Theme = theme };
            if (section == "Floating") settings.Position = "Floating card";
            if (section == "Compact") settings.DisplayMode = "Always compact";
            var window = new SettingsWindow(root, settings, section == "Floating" || section == "Compact" ? "Position" : section);
            var surface = (FrameworkElement)window.Content;
            var size = new Size(window.Width - 16, window.Height - 39);
            surface.Measure(size); surface.Arrange(new Rect(size)); surface.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * 1.25), (int)Math.Ceiling(size.Height * 1.25), 120, 120, PixelFormats.Pbgra32);
            bitmap.Render(surface);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string file = Path.Combine(root, "out", "settings-" + section + (theme == "Light" ? "" : "-" + theme) + ".png"); using (var stream = File.Create(file)) encoder.Save(stream);
            window.Close(); Console.WriteLine(file); return 0;
        }
        public static int RenderCard(string theme = "Light", string mode = "Expanded")
        {
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "Preview sample"), CheckedAt = DateTimeOffset.UtcNow };
            snapshot.FiveHour.RemainingPercent = 83; snapshot.Weekly.RemainingPercent = 40;
            var view = QuotaPolicy.Project(snapshot, DisplayState.Current, snapshot.CheckedAt);
            var options = new OverlaySettings { Theme = theme };
            if (mode == "Compact") options.DisplayMode = "Always compact";
            if (mode == "Floating") options.Position = "Floating card";
            var placement = PlacementPolicy.Calculate(new TargetState { Verified = true, MainWindow = true, Foreground = true, Visible = true, ClientPixels = new Rect(0, 0, 1200, 700) }, options, false);
            var size = placement.BoundsPixels.Size; placement.Show = false;
            var window = new OverlayWindow(root); window.Apply(view, options, placement);
            var surface = (FrameworkElement)window.Content; surface.Measure(size); surface.Arrange(new Rect(size)); surface.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)size.Width * 4, (int)size.Height * 4, 384, 384, PixelFormats.Pbgra32); bitmap.Render(surface);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string file = Path.Combine(root, "out", "native-card-preview" + (mode == "Expanded" ? "" : "-" + mode) + (theme == "Light" ? "" : "-" + theme) + ".png"); using (var stream = File.Create(file)) encoder.Save(stream);
            window.Close(); Console.WriteLine(file); return 0;
        }
        public static int RenderDetails(string theme = "Light")
        {
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            // Synthetic local dates keep public examples independent of the run time.
            DateTimeOffset now = new DateTimeOffset(new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Local));
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "you@example.com"), CheckedAt = now.AddSeconds(-28) };
            snapshot.FiveHour.RemainingPercent = 83; snapshot.FiveHour.ResetsAt = now.AddMinutes(144);
            snapshot.Weekly.RemainingPercent = 40; snapshot.Weekly.ResetsAt = now.AddDays(3).AddHours(6);
            snapshot.ResetCredits = new ResetCreditsSummary { AvailableCount = 3, Credits = new[] {
                new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(2) },
                new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(26) },
                new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(27) }
            } };
            var window = new DetailsWindow(true); window.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now), new OverlaySettings { Theme = theme }, now);
            var surface = (FrameworkElement)window.Content; surface.Measure(new Size(window.Width, window.MaxHeight));
            double height = Math.Ceiling(surface.DesiredSize.Height); surface.Arrange(new Rect(0, 0, window.Width, height)); surface.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)(window.Width * 1.5), (int)Math.Ceiling(height * 1.5), 144, 144, PixelFormats.Pbgra32); bitmap.Render(surface);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            string file = Path.Combine(root, "out", "details-" + theme + ".png"); using (var stream = File.Create(file)) encoder.Save(stream);
            window.Close(); Console.WriteLine(file); return 0;
        }
    }
}
