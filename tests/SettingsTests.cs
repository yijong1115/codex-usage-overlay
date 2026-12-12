using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace CodexUsageOverlay.Tests
{
    public static class SettingsTests
    {
        static string Root() { string p = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-data", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(p); return p; }
        static Button FindButton(DependencyObject parent, string label)
        {
            var button = parent as Button; if (button != null && object.Equals(button.Content, label)) return button;
            foreach (object child in LogicalTreeHelper.GetChildren(parent)) { var item = child as DependencyObject; if (item == null) continue; var found = FindButton(item, label); if (found != null) return found; }
            return null;
        }
        static ComboBox Choice(DependencyObject element, string name)
        {
            var combo = element as ComboBox;
            if (combo != null && AutomationProperties.GetName(combo) == name) return combo;
            foreach (object item in LogicalTreeHelper.GetChildren(element))
            {
                var child = item as DependencyObject;
                if (child == null) continue;
                var match = Choice(child, name); if (match != null) return match;
            }
            return null;
        }
        [Case("Settings")] public static void PositionSettingsPreviewCancelAndSaveModes()
        {
            string root = Root();
            var original = new OverlaySettings { Theme = "Dark", OffsetXDip = 100 };
            SettingsStore.Save(root, original);
            var panel = new SettingsWindow(root, original, "Position");
            OverlaySettings preview = null;
            panel.PreviewRequested += value => preview = value;
            Choice(panel, "Title bar display").SelectedItem = "Always compact";
            FindButton(panel, "Preview on card").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("Always compact", preview.DisplayMode);
            panel.Close();
            Assert.Equal("Automatic", preview.DisplayMode);
            Assert.Equal("Automatic", SettingsStore.Load(root).DisplayMode);
            panel = new SettingsWindow(root, original, "Position");
            Choice(panel, "Title bar display").SelectedItem = "Always expanded";
            FindButton(panel, "Save").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var saved = SettingsStore.Load(root);
            Assert.Equal("Always expanded", saved.DisplayMode);
            Assert.Equal("Dark", saved.Theme);
            Assert.Equal(100.0, saved.OffsetXDip);
        }
        [Case("Settings")] public static void FreshInstallCentresGlassRingsInTitleBar()
        {
            var settings = SettingsStore.Load(Root());
            var target = new TargetState { Hwnd = new IntPtr(1), Verified = true, MainWindow = true, Foreground = true, Visible = true, DpiScale = 1.25, ClientPixels = new Rect(100, 200, 1250, 875) };
            var placement = PlacementPolicy.Calculate(target, settings, false);
            Assert.True(placement.Show, placement.Status);
            Assert.Equal(725.0, placement.BoundsPixels.Left + placement.BoundsPixels.Width / 2);
            Assert.Equal(203.75, placement.BoundsPixels.Top);
            Assert.Equal("Automatic", settings.DisplayMode);
        }
        [Case("Settings")] public static void ResetPositionPreviewsNewDefaultsWithoutChangingAppearanceOrSavedPosition()
        {
            string root = Root();
            var original = new OverlaySettings { Theme = "Dark", ImageMode = "Built-in", SizePreset = "Custom", WidthDip = 52, HeightDip = 176, OffsetXDip = 34.75, OffsetBottomDip = 209.5 };
            original.Position = "Floating card"; original.DisplayMode = "Always compact";
            SettingsStore.Save(root, original); string saved = File.ReadAllText(Path.Combine(root, "data", "settings.json"));
            var window = new SettingsWindow(root, original, "Position"); OverlaySettings preview = null;
            try
            {
                window.PreviewRequested += value => preview = value;
                var reset = FindButton(window, "Reset position"); Assert.True(reset != null, "Position reset is not reachable");
                reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.True(preview != null, "Position reset did not preview its result");
                Assert.Equal("Title bar", preview.Position); Assert.Equal("Always compact", preview.DisplayMode);
                Assert.Equal(34.75, preview.OffsetXDip); Assert.Equal(209.5, preview.OffsetBottomDip);
                Assert.Equal("Dark", preview.Theme); Assert.Equal("Built-in", preview.ImageMode); Assert.Equal(52.0, preview.WidthDip); Assert.Equal(176.0, preview.HeightDip);
                Assert.Equal(saved, File.ReadAllText(Path.Combine(root, "data", "settings.json")));
                var loaded = SettingsStore.Load(root); Assert.Equal(34.75, loaded.OffsetXDip); Assert.Equal(209.5, loaded.OffsetBottomDip);
                Assert.Equal("Floating card", loaded.Position); Assert.Equal("Always compact", loaded.DisplayMode);
            }
            finally { window.Close(); }
        }
        [Case("Settings")] public static void PriorSettingsOpenInAutomaticModeWithoutRewritingSavedOffsets()
        {
            string root = Root(); Directory.CreateDirectory(Path.Combine(root, "data"));
            string path = Path.Combine(root, "data", "settings.json");
            string legacy = "{\"OffsetXDip\":327,\"OffsetBottomDip\":50,\"ImageMode\":\"None\",\"Theme\":\"Dark\",\"AutomaticRingColours\":false}";
            File.WriteAllText(path, legacy);
            var s = SettingsStore.Load(root);
            Assert.Equal("Title bar", s.Position); Assert.Equal("Automatic", s.DisplayMode);
            Assert.Equal(327.0, s.OffsetXDip); Assert.Equal(50.0, s.OffsetBottomDip);
            Assert.Equal("Dark", s.Theme); Assert.Equal("None", s.ImageMode); Assert.True(!s.AutomaticRingColours, "Manual colours lost");
            Assert.Equal(legacy, File.ReadAllText(path));
        }
        [Case("Settings")] public static void ExistingSettingsGainAutomaticColoursWithoutLosingAppearance()
        {
            string root = Root(); Directory.CreateDirectory(Path.Combine(root, "data"));
            File.WriteAllText(Path.Combine(root, "data", "settings.json"), "{\"Theme\":\"Dark\",\"FiveHourColor\":\"#112233\"}");
            var s = SettingsStore.Load(root); Assert.True(s.AutomaticRingColours, "Existing settings did not gain automatic colours"); Assert.Equal("Dark", s.Theme); Assert.Equal("#112233", s.FiveHourColor);
        }
        [Case("Settings")] public static void CorruptSettingsFallBackSafely()
        {
            string root = Root(); Directory.CreateDirectory(Path.Combine(root, "data")); File.WriteAllText(Path.Combine(root, "data", "settings.json"), "{broken");
            var s = SettingsStore.Load(root); Assert.Equal(44.0, s.WidthDip); Assert.Equal("Cat", s.ImageMode);
        }
        [Case("Settings")] public static void InvalidSizesColoursAndPathsAreRejected()
        {
            Assert.True(!SettingsStore.Validate(new OverlaySettings { Position = "Other" }), "Invalid position accepted");
            Assert.True(!SettingsStore.Validate(new OverlaySettings { DisplayMode = null }), "Missing display mode accepted");
            var s = new OverlaySettings { WidthDip = double.NaN }; Assert.True(!SettingsStore.Validate(s), "NaN size accepted");
            s = new OverlaySettings { FiveHourColor = "Red; anything" }; Assert.True(!SettingsStore.Validate(s), "Invalid color accepted");
            s = new OverlaySettings { ImageMode = "Custom", ImagePath = "../../outside.png" }; Assert.True(!SettingsStore.Validate(s), "Traversal accepted");
            Assert.Equal("", SettingsStore.ImageFullPath(Root(), "../outside.png"));
        }
        [Case("Settings")] public static void AtomicSettingsRoundTripContainsNoQuotaOrIdentity()
        {
            string root = Root(); var s = new OverlaySettings { Theme = "Dark", OffsetXDip = 8 };
            SettingsStore.Save(root, s); s.OffsetXDip = 12; SettingsStore.Save(root, s);
            Assert.Equal(12.0, SettingsStore.Load(root).OffsetXDip);
            string json = File.ReadAllText(Path.Combine(root, "data", "settings.json"));
            Assert.True(!json.Contains("Source") && !json.Contains("account") && !json.Contains("Quota") && !json.Contains("Percent"), "Private quota/account persisted");
            Assert.Equal(1, Directory.GetFiles(Path.Combine(root, "data")).Length);
        }
        [Case("Settings")] public static void UninstallClearsOnlyOwnedSettingsAndCopiedImages()
        {
            string root = Root(); string images = Path.Combine(root, "data", "images"); Directory.CreateDirectory(images);
            string owned = Path.Combine(images, "e92cc7722e154bc2a3925ae0fbe87f43.png"), other = Path.Combine(images, "my-original.png");
            File.WriteAllText(owned, "copied image"); File.WriteAllText(other, "unrecognized user file");
            SettingsStore.Save(root, new OverlaySettings()); Directory.CreateDirectory(Path.Combine(root, "assets")); File.WriteAllText(Path.Combine(root, "assets", "sleeping-cat.png"), "source asset");
            SettingsStore.ClearOwnedPreferences(root);
            Assert.True(!File.Exists(Path.Combine(root, "data", "settings.json")) && !File.Exists(owned), "Owned data remained");
            Assert.True(File.Exists(other) && File.Exists(Path.Combine(root, "assets", "sleeping-cat.png")), "Unrelated or source file deleted");
        }
    }
}
