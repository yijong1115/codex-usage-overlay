using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace CodexUsageOverlay.Tests
{
    public static class GlassContrastTests
    {
        static IEnumerable<Color> Samples(Brush brush)
        {
            var solid = brush as SolidColorBrush;
            if (solid != null) { yield return solid.Color; yield break; }
            var gradient = brush as GradientBrush;
            Assert.True(gradient != null && gradient.GradientStops.Count > 0, "The glass surface cannot be checked for legibility");
            foreach (var stop in gradient.GradientStops) yield return stop.Color;
        }
        static Color Composite(Color foreground, Color background, double opacity)
        {
            double alpha = foreground.A / 255.0 * opacity;
            return Color.FromRgb((byte)Math.Round(foreground.R * alpha + background.R * (1 - alpha)),
                (byte)Math.Round(foreground.G * alpha + background.G * (1 - alpha)),
                (byte)Math.Round(foreground.B * alpha + background.B * (1 - alpha)));
        }
        static double Linear(byte channel)
        {
            double value = channel / 255.0;
            return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
        }
        static double Luminance(Color color)
        { return .2126 * Linear(color.R) + .7152 * Linear(color.G) + .0722 * Linear(color.B); }
        static void Readable(Color foreground, Color background, string context)
        {
            double a = Luminance(foreground), b = Luminance(background);
            double ratio = (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
            Assert.True(ratio >= 4.5, context + " has only " + ratio.ToString("0.00", CultureInfo.InvariantCulture) + ":1 text contrast");
        }
        static IEnumerable<Color> GlassUnderlays(Palette palette, bool native)
        {
            var surface = palette.WindowSurface(native);
            foreach (var behind in new[] { Colors.Black, Colors.White })
            foreach (var tint in Samples(surface)) yield return Composite(tint, behind, surface.Opacity);
        }
        static void ReadableBrush(Brush foreground, Color background, string context)
        {
            foreach (var color in Samples(foreground)) Readable(Composite(color, background, foreground.Opacity), background, context);
        }
        [Case("Glass")] public static void GlassTextStaysReadableOverBrightAndDarkDesktopContent()
        {
            foreach (string theme in new[] { "Light", "Dark" })
            {
                var palette = Palette.Resolve(new OverlaySettings { Theme = theme });
                foreach (bool native in new[] { true, false })
                foreach (var painted in GlassUnderlays(palette, native))
                {
                    ReadableBrush(palette.Text, painted, theme + " usage text");
                    ReadableBrush(palette.Muted, painted, theme + " expiry and supporting text");
                }
            }
        }
        [Case("Glass")] public static void NestedSettingsSurfacesKeepLabelsAndInputsReadable()
        {
            foreach (string theme in new[] { "Light", "Dark" })
            {
                var palette = Palette.Resolve(new OverlaySettings { Theme = theme });
                foreach (var glass in GlassUnderlays(palette, true))
                {
                    foreach (var inset in Samples(palette.Inset))
                    {
                        var insetPaint = Composite(inset, glass, palette.Inset.Opacity);
                        ReadableBrush(palette.Text, insetPaint, theme + " inset text");
                        ReadableBrush(palette.Muted, insetPaint, theme + " tab labels");
                        foreach (var surface in Samples(palette.Surface))
                        {
                            var inputPaint = Composite(surface, insetPaint, palette.Surface.Opacity);
                            ReadableBrush(palette.Text, inputPaint, theme + " control text");
                            ReadableBrush(palette.Muted, inputPaint, theme + " control supporting text");
                        }
                    }
                    foreach (var surface in Samples(palette.Surface))
                    {
                        var panel = Composite(surface, glass, palette.Surface.Opacity);
                        ReadableBrush(palette.Text, panel, theme + " settings body text");
                        ReadableBrush(palette.Muted, panel, theme + " settings body hint");
                    }
                }
            }
        }
        [Case("Glass")] public static void HoveredUsageLabelsRemainReadableOverTheGlassCard()
        {
            foreach (string theme in new[] { "Light", "Dark" })
            {
                var palette = Palette.Resolve(new OverlaySettings { Theme = theme });
                foreach (var glass in GlassUnderlays(palette, true))
                foreach (var hover in Samples(palette.Hover))
                {
                    var hovered = Composite(hover, glass, palette.Hover.Opacity);
                    ReadableBrush(palette.Text, hovered, theme + " hovered usage percentage");
                    ReadableBrush(palette.Muted, hovered, theme + " hovered 5h/Week label");
                }
            }
        }
        [Case("Glass")] public static void CustomBackgroundAndTextRemainExactInsteadOfReceivingGlassTint()
        {
            if (SystemParameters.HighContrast) return; // Windows accessibility colours intentionally take precedence.
            var settings = new OverlaySettings { Theme = "Dark", BackgroundColor = "#123456", TextColor = "#FEDCBA" };
            var palette = Palette.Resolve(settings);
            foreach (bool active in new[] { true, false })
            {
                var surface = palette.WindowSurface(active) as SolidColorBrush;
                Assert.True(surface != null, "A custom background was replaced with the decorative gradient");
                Assert.Equal(Color.FromRgb(0x12, 0x34, 0x56), surface.Color);
            }
            Assert.Equal(Color.FromRgb(0xFE, 0xDC, 0xBA), ((SolidColorBrush)palette.Text).Color);
        }
        [Case("Glass")] public static void PrimaryButtonTextRemainsReadableDuringItsActiveVisualStates()
        {
            foreach (string theme in new[] { "Light", "Dark" })
            {
                var palette = Palette.Resolve(new OverlaySettings { Theme = theme });
                var window = new Window();
                try
                {
                    WidgetAppearance.Install(window, palette);
                    var button = new Button { Content = "Save", Style = (Style)window.FindResource("PrimaryButton") };
                    window.Content = button; button.ApplyTemplate();
                    var opacities = new List<double> { 1 };
                    foreach (TriggerBase item in button.Template.Triggers)
                    {
                        var trigger = item as Trigger;
                        if (trigger == null || (trigger.Property != ButtonBase.IsPressedProperty && trigger.Property != UIElement.IsMouseOverProperty)) continue;
                        foreach (SetterBase candidate in trigger.Setters)
                        {
                            var setter = candidate as Setter;
                            if (setter != null && setter.TargetName == "Chrome" && setter.Property == UIElement.OpacityProperty) opacities.Add((double)setter.Value);
                        }
                    }
                    foreach (var underlay in GlassUnderlays(palette, true))
                    foreach (var opacity in opacities)
                    foreach (var fill in Samples(button.Background))
                    foreach (var ink in Samples(button.Foreground))
                    {
                        var fillPaint = Composite(fill, underlay, opacity * button.Background.Opacity);
                        var inkPaint = Composite(ink, underlay, opacity * button.Foreground.Opacity);
                        Readable(inkPaint, fillPaint, theme + " Save button active state");
                    }
                }
                finally { window.Close(); }
            }
        }
    }
}
