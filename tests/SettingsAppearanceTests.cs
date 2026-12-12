using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace CodexUsageOverlay.Tests
{
    public static class SettingsAppearanceTests
    {
        static IEnumerable<DependencyObject> All(DependencyObject root)
        {
            yield return root;
            foreach (object child in LogicalTreeHelper.GetChildren(root))
            {
                var item = child as DependencyObject; if (item == null) continue;
                foreach (var descendant in All(item)) yield return descendant;
            }
        }
        static double Linear(byte value) { double n = value / 255.0; return n <= .04045 ? n / 12.92 : Math.Pow((n + .055) / 1.055, 2.4); }
        static double Light(Color c) { return .2126 * Linear(c.R) + .7152 * Linear(c.G) + .0722 * Linear(c.B); }
        static double Contrast(Brush foreground, Brush background)
        {
            double a = Light(((SolidColorBrush)foreground).Color), b = Light(((SolidColorBrush)background).Color);
            return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
        }
        static T Named<T>(DependencyObject window, string name) where T : DependencyObject
        {
            return All(window).OfType<T>().First(c => AutomationProperties.GetName(c) == name);
        }
        [Case("Settings")] public static void SampleFollowsImageAndLayoutWithoutApplyingOrSaving()
        {
            var root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-data", Guid.NewGuid().ToString("N"));
            var original = new OverlaySettings { Theme = "Light" };
            var window = new SettingsWindow(root, original, "Image");
            int applied = 0;
            window.PreviewRequested += delegate { applied++; };
            try
            {
                var sample = All(window).OfType<OverlaySurface>().Single();
                Assert.True(!sample.IsHitTestVisible && All(sample).OfType<Button>().All(b => !b.IsTabStop && !b.Focusable), "Sample intercepts input");
                Assert.Equal(PlacementPolicy.TextWidth + PlacementPolicy.ImageWidth, sample.Width);
                Named<ComboBox>(window, "Widget image").SelectedItem = "None";
                Assert.Equal(PlacementPolicy.TextWidth, sample.Width);
                Named<ComboBox>(window, "Title bar display").SelectedItem = "Always compact";
                Assert.True(sample.Compact && sample.Width == PlacementPolicy.CompactWidth, "Compact preview was not updated");
                Named<ComboBox>(window, "Position").SelectedItem = "Floating card";
                Named<ComboBox>(window, "Floating card size").SelectedItem = "Readable";
                Assert.Equal(176.0, sample.Height); Assert.Equal(52.0, sample.Width);
                Assert.Equal(0, applied); Assert.Equal("Title bar", original.Position);
                Assert.True(!File.Exists(Path.Combine(root, "data", "settings.json")), "A sample wrote settings");
            }
            finally { window.Close(); }
        }
        [Case("Settings")] public static void ColourEditsUpdateTheSampleAndRejectIncompleteValues()
        {
            var window = new SettingsWindow(AppDomain.CurrentDomain.BaseDirectory, new OverlaySettings { Theme = "Light" });
            OverlaySettings preview = null;
            window.PreviewRequested += s => preview = s;
            try
            {
                var auto = All(window).OfType<CheckBox>().First(c => object.Equals(c.Content, "Automatic ring colours"));
                auto.IsChecked = false;
                var field = Named<TextBox>(window, "Five-hour ring");
                var button = All(window).OfType<Button>().First(b => object.Equals(b.Content, "Preview on card"));
                field.Text = "#55"; button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.True(preview == null, "Preview accepted an unfinished colour");
                field.Text = "#5533AB";
                var ring = All(window).OfType<QuotaRing>().First(r => r.Remaining == 83);
                if (!SystemParameters.HighContrast) Assert.Equal(Color.FromRgb(0x55, 0x33, 0xAB), ((SolidColorBrush)ring.Stroke).Color);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal("#5533AB", preview.FiveHourColor);
            }
            finally { window.Close(); }
        }
        [Case("Settings")] public static void SmallSettingsWindowKeepsActionsAndRelevantFieldsReachable()
        {
            var window = new SettingsWindow(AppDomain.CurrentDomain.BaseDirectory, new OverlaySettings(), "Position");
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -10000; window.Width = window.MinWidth; window.Height = window.MinHeight;
            window.ShowInTaskbar = window.ShowActivated = false;
            try
            {
                window.Show(); window.UpdateLayout();
                var tabs = All(window).OfType<TabControl>().Single();
                var size = Named<ComboBox>(window, "Floating card size");
                var mode = Named<ComboBox>(window, "Title bar display");
                Assert.True(mode.IsVisible && !size.IsVisible, "Floating controls in title bar mode");
                Named<ComboBox>(window, "Position").SelectedItem = "Floating card";
                size.SelectedItem = "Custom"; window.UpdateLayout();
                Assert.True(size.IsVisible && !mode.IsVisible, "Title controls in floating mode");
                foreach (string page in new[] { "Position", "Appearance", "Image" })
                {
                    window.SelectSection(page); window.UpdateLayout();
                    var scroll = (ScrollViewer)((TabItem)tabs.SelectedItem).Content;
                    foreach (var expander in All(scroll).OfType<Expander>()) expander.IsExpanded = true;
                    window.UpdateLayout();
                    Assert.True(scroll.ViewportHeight > 40 && scroll.ScrollableWidth == 0, page + " unusable at minimum size");
                    var save = All(window).OfType<Button>().First(b => b.IsDefault);
                    var point = save.TranslatePoint(new Point(save.ActualWidth, save.ActualHeight), (FrameworkElement)window.Content);
                    Assert.True(save.IsVisible && point.Y <= ((FrameworkElement)window.Content).ActualHeight && point.X <= ((FrameworkElement)window.Content).ActualWidth, "Save was clipped");
                    if (page != "Image")
                    {
                        Assert.True(scroll.ScrollableHeight > 0, "Expanded settings cannot scroll");
                        scroll.PageDown(); window.UpdateLayout();
                        Assert.True(scroll.VerticalOffset > 0, "Page Down did not scroll the form");
                        scroll.ScrollToEnd(); window.UpdateLayout();
                        Assert.True(Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) < 1, "End of page unreachable");
                    }
                }
            }
            finally { window.Close(); }
        }
        [Case("Interaction")] public static void ValidationErrorsStayReadableWhenSettingsThemeChanges()
        {
            string root = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
            var window = new SettingsWindow(root, new OverlaySettings { Theme = "Dark", Position = "Floating card", SizePreset = "Custom" }, "Position");
            try
            {
                All(window).OfType<TextBox>().First(t => AutomationProperties.GetName(t) == "Width").Text = "-1";
                All(window).OfType<Button>().First(b => object.Equals(b.Content, "Preview on card")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var error = All(window).OfType<TextBlock>().First(t => AutomationProperties.GetAutomationId(t) == "SettingsStatus");
                Assert.True(error.Visibility == Visibility.Visible && error.Text.Contains("Width") && error.Text.Contains("120"), "Missing width range");
                Assert.True(Contrast(error.Foreground, window.Background) >= 4.5, "Dark-mode validation error is too faint to read");
                All(window).OfType<ComboBox>().First(c => AutomationProperties.GetName(c) == "Card theme").SelectedItem = "Light";
                Assert.True(Contrast(error.Foreground, window.Background) >= 4.5, "Error colour did not follow the settings theme");
            }
            finally { window.Close(); }
        }
    }
}
