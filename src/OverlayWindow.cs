using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Data;
using Microsoft.Win32;

namespace CodexUsageOverlay
{
    public sealed class Palette
    {
        public Brush Background, Text, Muted, Track, Five, Week, Surface, Outline, Hover, Accent, Glass, SolidGlass, Inset, ControlOutline;
        public bool Dark, CustomBackground;
        static string previousKey;
        static Palette previous;
        public static Palette Resolve(OverlaySettings settings)
        {
            bool dark = settings.Theme == "Dark";
            if (settings.Theme == "System")
            {
                try { dark = Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1)) == 0; } catch { }
            }
            string key = dark + "|" + settings.BackgroundColor + "|" + settings.TextColor + "|" + settings.FiveHourColor + "|" + settings.WeeklyColor + "|" + SystemParameters.HighContrast + "|" + SystemColors.WindowColor + "|" + SystemColors.WindowTextColor;
            if (key == previousKey) return previous;
            var palette = new Palette { Dark = dark, CustomBackground = settings.BackgroundColor != "Auto",
                Background = Color(settings.BackgroundColor == "Auto" ? dark ? "#20242B" : "#F8FAFF" : settings.BackgroundColor),
                Text = Color(settings.TextColor == "Auto" ? dark ? "#F5F7FA" : "#1D2230" : settings.TextColor),
                Muted = Color(dark ? "#C5CCD8" : "#3E495C"), Track = Color(dark ? "#28FFFFFF" : "#1A27344B"),
                Surface = Color(dark ? "#F0323741" : "#F0FFFFFF"), ControlOutline = Color(dark ? "#28FFFFFF" : "#182B3A54"),
                Outline = Gradient(dark ? "#65FFFFFF" : "#E6FFFFFF", dark ? "#18FFFFFF" : "#403A4960"),
                Hover = Color(dark ? "#10FFFFFF" : "#162B4D78"), Accent = Color("#0066CC"),
                Inset = Color(dark ? "#80313742" : "#A8FFFFFF"),
                Glass = Gradient(dark ? "#E0262B34" : "#DBFFFFFF", dark ? "#E020242B" : "#D1F8FAFF"),
                SolidGlass = Gradient(dark ? "#2A2F39" : "#FFFFFF", dark ? "#20242B" : "#F0F4FB"),
                Five = Color(settings.FiveHourColor), Week = Color(settings.WeeklyColor) };
            if (SystemParameters.HighContrast)
            {
                palette.Background = palette.Surface = SystemColors.WindowBrush; palette.Text = palette.Muted = SystemColors.WindowTextBrush;
                palette.Track = palette.Outline = palette.ControlOutline = SystemColors.WindowTextBrush; palette.Accent = SystemColors.HighlightBrush; palette.Hover = palette.Inset = SystemColors.ControlBrush;
                palette.Glass = palette.SolidGlass = SystemColors.WindowBrush;
            }
            previousKey = key; previous = palette; return palette;
        }
        public static Brush Color(string value) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); b.Freeze(); return b; }
        static Brush Gradient(string top, string bottom)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top), (Color)ColorConverter.ConvertFromString(bottom), new Point(0, 0), new Point(.35, 1)); brush.Freeze(); return brush;
        }
        public Brush WindowSurface(bool translucent) { return CustomBackground ? Background : translucent ? Glass : SolidGlass; }
    }
    public sealed class QuotaRing : FrameworkElement
    {
        public double? Remaining;
        public Brush Track, Stroke, Ink;
        public bool DrawValue = true;
        string strokeKey;
        public QuotaRing() { Width = 34; Height = 34; }
        public void Update(QuotaView view, OverlaySettings settings, Palette palette, bool primary)
        {
            var snapshot = view == null ? null : view.Current;
            double? value = snapshot == null ? null : (primary ? snapshot.FiveHour : snapshot.Weekly).RemainingPercent;
            string color = RingColourPolicy.Choose(value, settings, primary);
            if (Remaining == value && strokeKey == color && Track == palette.Track && Ink == palette.Text) return;
            Remaining = value; Track = palette.Track; Ink = palette.Text;
            strokeKey = color; Stroke = SystemParameters.HighContrast ? palette.Text : Palette.Color(color);
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double size = Math.Min(ActualHeight, ActualWidth), thickness = size >= 37 ? 4 : 2.7;
            double radius = (size - thickness) / 2 - .65;
            if (radius <= 0) return;
            var center = new Point(ActualWidth / 2, ActualHeight / 2);
            dc.DrawEllipse(null, new Pen(Track ?? Brushes.LightGray, thickness), center, radius, radius);
            if (Remaining.HasValue && Remaining.Value > 0)
            {
                var pen = new Pen(Stroke ?? Brushes.SeaGreen, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                if (Remaining.Value >= 100) dc.DrawEllipse(null, pen, center, radius, radius);
                else
                {
                    double radians = Remaining.Value / 100 * 2 * Math.PI - Math.PI / 2;
                    var geometry = new StreamGeometry();
                    using (var g = geometry.Open()) { g.BeginFigure(new Point(center.X, center.Y - radius), false, false); g.ArcTo(new Point(center.X + radius * Math.Cos(radians), center.Y + radius * Math.Sin(radians)), new Size(radius, radius), 0, Remaining.Value > 50, SweepDirection.Clockwise, true, false); }
                    geometry.Freeze(); dc.DrawGeometry(null, pen, geometry);
                }
            }
            if (!DrawValue) return;
            string label = Remaining.HasValue ? Math.Round(Remaining.Value, MidpointRounding.AwayFromZero).ToString(CultureInfo.CurrentCulture) + "%" : "—";
            var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(WidgetAppearance.Font, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), 10.5, Ink ?? Brushes.Black, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(center.X - text.Width / 2, center.Y - text.Height / 2));
        }
    }
    // Settings and the desktop window share the same layout and ring rendering.
    // A sample is a passive visual, with no native window, hooks or usage reader.
    internal sealed class OverlaySurface : Border
    {
        readonly bool interactive;
        readonly Image image;
        readonly TextBlock symbol;
        readonly StackPanel stack;
        readonly Button imageButton;
        readonly UsageButton five, week;
        readonly string project;
        string imageKey, layoutKey;
        Palette appliedPalette;
        public bool Compact { get; private set; }
        bool title;
        public event Action<bool> DetailsRequested;
        public event Action ImageSettingsRequested;

        public OverlaySurface(string projectRoot, bool interactive)
        {
            project = projectRoot; this.interactive = interactive;
            IsHitTestVisible = interactive;
            stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            image = new Image { Width = 44, Height = 30, Stretch = Stretch.Uniform, IsHitTestVisible = false };
            symbol = new TextBlock { Text = "✦", FontSize = 19, HorizontalAlignment = HorizontalAlignment.Center, Height = 28, Visibility = Visibility.Collapsed };
            var imageContent = new Grid(); imageContent.Children.Add(image); imageContent.Children.Add(symbol);
            imageButton = OverlayWindow.SurfaceButton(imageContent, "ImageSettingsButton", "Change image and appearance", 15);
            imageButton.Click += delegate
            {
                if (Compact) RequestDetails(true);
                else if (ImageSettingsRequested != null) ImageSettingsRequested();
            };
            stack.Children.Add(imageButton);
            five = new UsageButton(stack, true, RequestDetails);
            week = new UsageButton(stack, false, RequestDetails);
            if (!interactive)
            {
                foreach (Button button in stack.Children) button.Focusable = button.IsTabStop = false;
            }
            BorderThickness = new Thickness(.8);
            Child = new Viewbox { Stretch = Stretch.Uniform, Child = stack };
        }
        public void PaintSurface(bool translucent)
        {
            if (appliedPalette == null) return;
            Background = appliedPalette.WindowSurface(translucent);
            BorderBrush = title ? appliedPalette.ControlOutline : appliedPalette.Outline;
            CornerRadius = new CornerRadius(title ? PlacementPolicy.BarHeight / 2 : 18);
        }
        internal bool IsUsageTrigger(Point local)
        {
            DependencyObject element = InputHitTest(local) as DependencyObject;
            while (element != null)
            {
                if (element == imageButton) return Compact;
                string id = AutomationProperties.GetAutomationId(element);
                if (id == "FiveHourUsageButton" || id == "WeeklyUsageButton") return true;
                element = element is Visual ? VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
            }
            return false;
        }
        void RequestDetails(bool primary)
        {
            if (DetailsRequested != null) DetailsRequested(primary);
        }
        sealed class UsageButton
        {
            readonly bool primary;
            readonly StackPanel panel = new StackPanel { Background = Brushes.Transparent };
            readonly QuotaRing ring = new QuotaRing();
            readonly TextBlock label, percent;
            readonly Button button;
            public UsageButton(Panel parent, bool fiveHour, Action<bool> request)
            {
                primary = fiveHour;
                label = new TextBlock { Text = primary ? "5h" : "Week", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                label.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
                percent = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 34, TextAlignment = TextAlignment.Center };
                percent.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
                Typography.SetNumeralAlignment(percent, FontNumeralAlignment.Tabular);
                panel.Children.Add(ring); panel.Children.Add(label); panel.Children.Add(percent);
                button = OverlayWindow.SurfaceButton(panel, primary ? "FiveHourUsageButton" : "WeeklyUsageButton", "Usage details", 15);
                button.Click += delegate { request(primary); };
                parent.Children.Add(button);
            }
            public void Layout(bool horizontal, bool compact)
            {
                button.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                panel.Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
                button.Width = horizontal ? (primary ? 90 : 106) : 44;
                button.Height = horizontal ? 30 : 54;
                label.FontSize = horizontal ? 12 : 10.5;
                label.Margin = horizontal ? new Thickness(5, 0, 4, 0) : new Thickness(0, 1, 0, 0);
                percent.Visibility = horizontal ? Visibility.Visible : Visibility.Collapsed;
                ring.DrawValue = !horizontal; ring.Width = ring.Height = horizontal ? 19 : 34;
                ring.InvalidateVisual();
            }
            public void Apply(QuotaView view, OverlaySettings settings, Palette palette)
            {
                ring.Update(view, settings, palette, primary);
                string value = PresentationText.Percent(view, primary);
                if (percent.Text == value) return;
                percent.Text = value;
                AutomationProperties.SetName(button, (primary ? "Five-hour" : "Weekly") + " remaining " + value + ". Show usage details");
            }
        }
        void Layout(OverlaySettings settings, PlacementResult placement)
        {
            title = settings.Position == "Title bar";
            Compact = title && placement.Compact;
            string key = (title ? Compact ? "compact" : "title" : "floating") + settings.ImageMode;
            if (layoutKey == key) return;
            bool animate = interactive && layoutKey != null && IsVisible && title;
            layoutKey = key;
            stack.Orientation = title ? Orientation.Horizontal : Orientation.Vertical;
            ((Viewbox)Child).StretchDirection = title ? StretchDirection.DownOnly : StretchDirection.Both;
            stack.Width = title ? double.NaN : 44; stack.Height = title ? 30 : settings.ImageMode == "None" ? 108 : 142;
            imageButton.Visibility = Compact || settings.ImageMode != "None" ? Visibility.Visible : Visibility.Collapsed;
            imageButton.Width = Compact ? 44 : title ? PlacementPolicy.ImageWidth : 44;
            imageButton.Height = 30;
            image.Width = title ? 37 : 42; image.Height = title ? 26 : 28;
            AutomationProperties.SetName(imageButton, Compact ? "Show usage remaining and reset times" : "Change image and appearance");
            five.Layout(title, Compact); week.Layout(title, Compact);
            if (animate) WidgetMotion.Enter(stack, new Point(.5, .5));
        }
        public void Update(QuotaView view, OverlaySettings settings, PlacementResult placement, Palette colors, bool translucent)
        {
            string previousLayout = layoutKey;
            if (placement != null) Layout(settings, placement);
            if (appliedPalette != colors || layoutKey != previousLayout)
            {
                appliedPalette = colors;
                PaintSurface(translucent);
                Resources["Ink"] = colors.Text; Resources["Muted"] = symbol.Foreground = colors.Muted;
                Resources["Hover"] = colors.Hover; Resources["Accent"] = colors.Accent;
            }
            five.Apply(view, settings, colors); week.Apply(view, settings, colors);
            string path = settings.ImageMode == "Cat" ? Path.Combine(project, "assets", "sleeping-cat.png") : settings.ImageMode == "Custom" ? SettingsStore.ImageFullPath(project, settings.ImagePath) : "";
            string key = settings.ImageMode + path;
            if (key != imageKey)
            {
                imageKey = key; image.Source = null; image.Visibility = Visibility.Collapsed;
                if (path.Length > 0 && File.Exists(path))
                {
                    try { var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.DecodePixelWidth = 256; bitmap.UriSource = new Uri(path); bitmap.EndInit(); bitmap.Freeze(); image.Source = bitmap; image.Visibility = Visibility.Visible; } catch { /* Fall back to the built-in icon. */ }
                }
                symbol.Visibility = image.Source == null ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    public sealed class OverlayWindow : Window
    {
        readonly OverlaySurface surface;
        readonly WindowBackdrop backdrop;
        Palette appliedPalette;
        public bool Compact { get { return surface.Compact; } }
        IntPtr handle;
        bool dragging;
        double grabX, grabY;
        public bool Repositioning;
        public event Action<bool> DetailsRequested;
        public event Action ImageSettingsRequested;
        public event Action SettingsRequested, RefreshRequested, RepositionRequested, PauseRequested, QuitRequested;
        public event Action<Point> Repositioned;
        public event Action RepositionFinished;
        public bool MenuOpen { get { return ContextMenu != null && ContextMenu.IsOpen; } }
        public OverlayWindow(string projectRoot)
        {
            Title = "Codex Usage Overlay"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false;
            Width = 44; Height = 152; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = WidgetAppearance.Font;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            surface = new OverlaySurface(projectRoot, true);
            surface.DetailsRequested += delegate(bool primary) { if (!Repositioning && DetailsRequested != null) DetailsRequested(primary); };
            surface.ImageSettingsRequested += delegate { if (!Repositioning && ImageSettingsRequested != null) ImageSettingsRequested(); };
            Content = surface;
            ContextMenu = new ContextMenu();
            AddMenu("Settings…", delegate { if (SettingsRequested != null) SettingsRequested(); });
            AddMenu("Refresh now", delegate { if (RefreshRequested != null) RefreshRequested(); });
            AddMenu("Reposition card", delegate { if (RepositionRequested != null) RepositionRequested(); });
            AddMenu("Pause / resume", delegate { if (PauseRequested != null) PauseRequested(); });
            ContextMenu.Items.Add(new Separator()); AddMenu("Quit", delegate { if (QuitRequested != null) QuitRequested(); });
            SourceInitialized += delegate
            {
                handle = new WindowInteropHelper(this).Handle;
                NativeMethods.SetWindowLongPtr(handle, -20, new IntPtr(NativeMethods.GetWindowLongPtr(handle, -20).ToInt64() | 0x80 | 0x08000000));
            };
            PreviewMouseLeftButtonDown += OnDown; PreviewMouseMove += OnMove; PreviewMouseLeftButtonUp += OnUp;
            backdrop = WindowBackdrop.Attach(this, surface.PaintSurface, tintOnly: true);
        }
        internal bool IsUsageTrigger(Point local) { return surface.IsUsageTrigger(local); }
        internal static Button SurfaceButton(object content, string id, string label, double radius = 9)
        {
            var button = new Button { Content = content, Style = null, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Cursor = Cursors.Hand };
            var borderFactory = new FrameworkElementFactory(typeof(Border)); borderFactory.Name = "Surface"; borderFactory.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius)); borderFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1)); borderFactory.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetBinding(ContentPresenter.ContentProperty, new Binding("Content") { RelativeSource = RelativeSource.TemplatedParent });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(presenter); var template = new ControlTemplate(typeof(Button)) { VisualTree = borderFactory };
            var hover = new Trigger { Property = Button.IsMouseOverProperty, Value = true }; hover.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension("Hover"), "Surface")); template.Triggers.Add(hover);
            // WPF's focus adorner follows keyboard navigation only. An IsKeyboardFocused
            // trigger also fires after mouse clicks and leaves a false selection outline.
            var focusBorder = new FrameworkElementFactory(typeof(Border));
            focusBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius - 1));
            focusBorder.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            focusBorder.SetValue(FrameworkElement.MarginProperty, new Thickness(1));
            focusBorder.SetResourceReference(Border.BorderBrushProperty, SystemColors.HighlightBrushKey);
            var focusStyle = new Style(typeof(Control));
            focusStyle.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Control)) { VisualTree = focusBorder }));
            button.FocusVisualStyle = focusStyle;
            button.Template = template; WidgetMotion.PressFeedback(button);
            System.Windows.Automation.AutomationProperties.SetAutomationId(button, id);
            System.Windows.Automation.AutomationProperties.SetName(button, label); return button;
        }
        void AddMenu(string title, Action action) { var item = new MenuItem { Header = title }; item.Click += delegate { action(); }; ContextMenu.Items.Add(item); }
        void OnDown(object sender, MouseButtonEventArgs e)
        {
            if (!Repositioning) return;
            NativeMethods.Point p; NativeMethods.GetCursorPos(out p); Rect r = NativeMethods.ClientBounds(handle);
            grabX = p.X - r.X; grabY = p.Y - r.Y; dragging = true; CaptureMouse(); e.Handled = true;
        }
        void OnMove(object sender, MouseEventArgs e)
        {
            Cursor = Repositioning ? Cursors.SizeAll : Cursors.Arrow;
            if (!dragging) return; NativeMethods.Point p; NativeMethods.GetCursorPos(out p);
            if (Repositioned != null) Repositioned(new Point(p.X - grabX, p.Y - grabY));
        }
        void OnUp(object sender, MouseButtonEventArgs e) { if (!dragging) return; dragging = false; ReleaseMouseCapture(); Repositioning = false; Cursor = Cursors.Arrow; e.Handled = true; if (RepositionFinished != null) RepositionFinished(); }
        public void Apply(QuotaView view, OverlaySettings settings, PlacementResult placement)
        {
            var colors = Palette.Resolve(settings);
            if (appliedPalette != colors)
            {
                appliedPalette = colors;
                backdrop.Apply(colors.Dark, colors.Background, !colors.CustomBackground);
            }
            surface.Update(view, settings, placement.Show || handle == IntPtr.Zero ? placement : null, colors, backdrop.IsActive);
            if (!placement.Show)
            {
                if (!IsVisible) return;
                Hide();
                // Keep the above-window status scoped to an eligible foreground app.
                if (handle != IntPtr.Zero) NativeMethods.SetWindowPos(handle, new IntPtr(-2), 0, 0, 0, 0, 0x0010 | 0x0001 | 0x0002);
                return;
            }
            Width = placement.WidthDip; Height = placement.HeightDip;
            Rect b = placement.BoundsPixels;
            int w = (int)Math.Round(b.Width), h = (int)Math.Round(b.Height);
            int x = (int)Math.Round(b.X), y = (int)Math.Round(b.Y);
            bool opening = !IsVisible;
            if (opening) Show();
            if (opening || NativeMethods.ClientBounds(handle) != new Rect(x, y, w, h))
                NativeMethods.SetWindowPos(handle, new IntPtr(-1), x, y, w, h, 0x0010 | 0x0040);
        }
    }
}
