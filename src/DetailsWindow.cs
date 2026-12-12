using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace CodexUsageOverlay
{
    public sealed class DetailsWindow : Window
    {
        readonly TextBlock status, warning, checkedAt, creditsCount;
        readonly Border border, allowances, countBadge;
        readonly AllowanceRow five, weekly;
        readonly StackPanel creditsRows;
        readonly WindowBackdrop backdrop;
        Palette appliedPalette;
        string expiryKey;
        public readonly bool FiveHour;
        public event Action SettingsRequested;
        public DetailsWindow(bool fiveHour, bool overview = false)
        {
            FiveHour = fiveHour; Title = "Codex usage details";
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = true;
            SizeToContent = SizeToContent.Height; Width = 332; MaxHeight = 520;
            FontFamily = WidgetAppearance.Font; FontSize = 12; UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            var body = new StackPanel();
            var heading = Columns();
            var title = Label("Usage remaining", 16, FontWeights.SemiBold);
            title.VerticalAlignment = VerticalAlignment.Center; heading.Children.Add(title);
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            actions.Children.Add(IconButton("\uE713", "DetailsSettings", "Image settings", delegate { if (SettingsRequested != null) SettingsRequested(); }));
            actions.Children.Add(IconButton("\uE711", "DetailsClose", "Close usage details", Close));
            Grid.SetColumn(actions, 1); heading.Children.Add(actions);
            heading.Margin = new Thickness(4, 0, 0, 9); body.Children.Add(heading);
            status = Label("Checking", 12, FontWeights.SemiBold, "DetailsStatus");
            body.Children.Add(status);
            warning = Muted("", 12); warning.Visibility = Visibility.Collapsed; warning.Margin = new Thickness(0, 2, 0, 10);
            System.Windows.Automation.AutomationProperties.SetAutomationId(warning, "DetailsStatusMessage"); body.Children.Add(warning);

            var rows = new StackPanel();
            five = new AllowanceRow(true, !overview && fiveHour);
            weekly = new AllowanceRow(false, !overview && !fiveHour);
            rows.Children.Add(five.Surface);
            var separator = new Border { Height = 1 }; separator.SetResourceReference(Border.BackgroundProperty, "Line");
            rows.Children.Add(separator); rows.Children.Add(weekly.Surface);
            allowances = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Child = rows };
            body.Children.Add(allowances);

            var creditsHeading = Columns(); creditsHeading.Margin = new Thickness(4, 12, 4, 3);
            var creditsTitle = Label("Usage resets", 14, FontWeights.SemiBold); creditsTitle.VerticalAlignment = VerticalAlignment.Center; creditsHeading.Children.Add(creditsTitle);
            creditsCount = Label("Unavailable", 11, FontWeights.SemiBold, "DetailsResetCreditsCount");
            countBadge = Badge(creditsCount); Grid.SetColumn(countBadge, 1); creditsHeading.Children.Add(countBadge); body.Children.Add(creditsHeading);
            creditsRows = new StackPanel(); System.Windows.Automation.AutomationProperties.SetAutomationId(creditsRows, "DetailsResetCreditsExpiry");
            creditsRows.Margin = new Thickness(4, 0, 4, 0); body.Children.Add(creditsRows);

            var divider = new Border { Height = 1, Margin = new Thickness(4, 9, 4, 9) }; divider.SetResourceReference(Border.BackgroundProperty, "Line"); body.Children.Add(divider);
            var footer = Columns(); footer.Margin = new Thickness(4, 0, 4, 0);
            checkedAt = Muted("", 12); footer.Children.Add(checkedAt);
            var zone = Muted("Local time", 12); Grid.SetColumn(zone, 1); footer.Children.Add(zone); body.Children.Add(footer);
            border = new Border { BorderThickness = new Thickness(.8), CornerRadius = new CornerRadius(20), Padding = new Thickness(14, 12, 14, 13), Child = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
            Content = border; Background = Brushes.Transparent; AllowsTransparency = true;
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
            SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                NativeMethods.SetWindowLongPtr(h, -20, new IntPtr(NativeMethods.GetWindowLongPtr(h, -20).ToInt64() | 0x80));
            };
            backdrop = WindowBackdrop.Attach(this, delegate { if (appliedPalette != null) PaintSurface(appliedPalette); });
        }
        static Button IconButton(string glyph, string id, string label, Action click)
        {
            var icon = Muted(glyph, 15);
            icon.FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            var button = OverlayWindow.SurfaceButton(icon, id, label);
            button.Height = 32; button.Width = 34;
            button.Click += delegate { click(); };
            return button;
        }
        sealed class AllowanceRow
        {
            public readonly Border Surface;
            readonly QuotaRing ring;
            readonly TextBlock remaining, reset, date;
            readonly bool primary, selected;
            Brush lastStroke;
            public AllowanceRow(bool fiveHour, bool highlight)
            {
                primary = fiveHour; selected = highlight;
                string prefix = primary ? "Details" : "DetailsWeekly";
                var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); grid.ColumnDefinitions.Add(new ColumnDefinition());
                ring = new QuotaRing { Width = 39, Height = 39, DrawValue = false, Margin = new Thickness(0, 0, 12, 0) };
                grid.Children.Add(ring);
                var info = new StackPanel(); Grid.SetColumn(info, 1); grid.Children.Add(info);
                var heading = Columns();
                var name = Label(primary ? "Five-hour" : "Weekly", 14, FontWeights.SemiBold);
                name.VerticalAlignment = VerticalAlignment.Center; heading.Children.Add(name);
                remaining = Label("—", 23, FontWeights.SemiBold, prefix + "Remaining");
                Typography.SetNumeralAlignment(remaining, FontNumeralAlignment.Tabular);
                Grid.SetColumn(remaining, 1); heading.Children.Add(remaining); info.Children.Add(heading);
                reset = Label("", 13, FontWeights.Normal, prefix + "Reset"); info.Children.Add(reset);
                date = Muted("", 12); date.Margin = new Thickness(0, 1, 0, 0); info.Children.Add(date);
                Surface = new Border { Child = grid, Padding = new Thickness(12, 9, 12, 10),
                    CornerRadius = primary ? new CornerRadius(13, 13, 0, 0) : new CornerRadius(0, 0, 13, 13) };
            }
            public void Apply(QuotaView view, OverlaySettings settings, Palette colors, DateTimeOffset now)
            {
                ring.Update(view, settings, colors, primary);
                if (selected && lastStroke != ring.Stroke)
                {
                    lastStroke = ring.Stroke;
                    Surface.Background = SystemParameters.HighContrast ? Brushes.Transparent :
                        new SolidColorBrush(((SolidColorBrush)ring.Stroke).Color) { Opacity = .06 };
                }
                remaining.Text = PresentationText.Percent(view, primary);
                var snapshot = view == null ? null : view.Current;
                var window = snapshot == null ? null : primary ? snapshot.FiveHour : snapshot.Weekly;
                if (window == null || !window.ResetsAt.HasValue)
                {
                    reset.Text = "Reset time unavailable"; date.Text = "";
                    if (view != null && view.LastKnown != null)
                    {
                        var previous = primary ? view.LastKnown.FiveHour : view.LastKnown.Weekly;
                        if (previous.RemainingPercent.HasValue) date.Text = "Last known " + Math.Round(previous.RemainingPercent.Value, MidpointRounding.AwayFromZero) + "% remaining";
                    }
                    return;
                }
                DateTimeOffset instant = window.ResetsAt.Value;
                reset.Text = instant > now ? "Resets in " + PresentationText.Countdown(instant - now) : "Awaiting confirmation";
                date.Text = instant.ToLocalTime().ToString("ddd d MMM yyyy, h:mm tt", CultureInfo.CurrentCulture);
            }
        }
        static Grid Columns()
        {
            var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); return grid;
        }
        static Border Badge(TextBlock label)
        { return new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 4, 8, 4), BorderThickness = new Thickness(.65), Child = label, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }; }
        static TextBlock Label(string value, double size, FontWeight weight, string id = null)
        {
            var label = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, FontSize = size, FontWeight = weight, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
            label.SetResourceReference(TextBlock.ForegroundProperty, "Ink");
            if (id != null) System.Windows.Automation.AutomationProperties.SetAutomationId(label, id); return label;
        }
        static TextBlock Muted(string value, double size) { var label = Label(value, size, FontWeights.Normal); label.SetResourceReference(TextBlock.ForegroundProperty, "Muted"); return label; }
        void PaintSurface(Palette colors)
        {
            border.Background = colors.WindowSurface(backdrop != null && backdrop.IsActive); border.BorderBrush = colors.Outline;
            border.CornerRadius = new CornerRadius(AllowsTransparency ? 20 : 8);
            allowances.Background = colors.Inset; allowances.BorderBrush = colors.ControlOutline;
            countBadge.Background = colors.Hover; countBadge.BorderBrush = colors.ControlOutline;
        }
        public void AnimateFrom(Point origin) { WidgetMotion.Enter(border, origin); }
        public void Apply(QuotaView view, OverlaySettings settings, DateTimeOffset now)
        {
            var colors = Palette.Resolve(settings);
            if (colors != appliedPalette)
            {
                appliedPalette = colors; Resources["Ink"] = colors.Text; Resources["Muted"] = colors.Muted; Resources["Line"] = colors.ControlOutline; Resources["Hover"] = colors.Hover;
                backdrop.Apply(colors.Dark, colors.Background, !colors.CustomBackground); PaintSurface(colors);
            }
            five.Apply(view, settings, colors, now); weekly.Apply(view, settings, colors, now);
            status.Text = view == null || view.State == DisplayState.Loading ? "Checking" : view.State == DisplayState.Retry ? "Retrying" : view.State == DisplayState.SignInNeeded ? "Sign in" : view.State == DisplayState.SourceUnknown ? "Unavailable" : view.State.ToString();
            status.Visibility = view != null && view.State == DisplayState.Current ? Visibility.Collapsed : Visibility.Visible;
            var snapshot = view == null ? null : view.Current ?? view.LastKnown;
            warning.Text = view != null && view.State != DisplayState.Current ? view.Status ?? QuotaPolicy.Label(view.State) : "";
            if (snapshot == null)
            {
                checkedAt.Text = "Waiting for usage data";
            }
            else
            {
                int age = Math.Max(0, (int)(now - snapshot.CheckedAt).TotalSeconds);
                checkedAt.Text = "Updated " + (age < 60 ? age + "s" : age / 60 + "m") + " ago";
            }
            warning.Visibility = warning.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            creditsCount.Text = PresentationText.ResetCreditsCount(view, now);
            ApplyCredits(view, now);
            System.Windows.Automation.AutomationProperties.SetName(border, PresentationText.CombinedDetails(view, now));
        }
        void ApplyCredits(QuotaView view, DateTimeOffset now)
        {
            string description = PresentationText.ResetCreditsExpiry(view, now);
            string key = creditsCount.Text + "|" + description;
            if (key == expiryKey) return; expiryKey = key; creditsRows.Children.Clear();
            var entries = PresentationText.ResetCreditEntries(view, now);
            bool hasDates = entries != null && entries.Length > 0;
            if (!hasDates)
            {
                var empty = Muted(description, 11); empty.Margin = new Thickness(0, 10, 0, 10); creditsRows.Children.Add(empty);
            }
            else
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    var credit = entries[i];
                    var row = Columns(); row.Margin = new Thickness(0, 4, 0, 4);
                    bool dated = credit.ExpiryKnown && credit.ExpiresAt.HasValue;
                    var date = Muted(dated ? "Expires " + credit.ExpiresAt.Value.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture) : credit.ExpiryKnown ? "No expiry" : "Expiry unavailable", 13);
                    row.Children.Add(date);
                    if (dated)
                    {
                        var time = Muted(credit.ExpiresAt.Value.ToLocalTime().ToString("h:mm tt", CultureInfo.CurrentCulture), 13); time.Margin = new Thickness(10, 0, 0, 0); Grid.SetColumn(time, 1); row.Children.Add(time);
                    }
                    creditsRows.Children.Add(row);
                }
                if (description.Contains("More reset details in Codex.")) { var note = Muted("More reset details in Codex", 10.5); note.Margin = new Thickness(0, 3, 0, 9); creditsRows.Children.Add(note); }
            }
            System.Windows.Automation.AutomationProperties.SetName(creditsRows, description);
        }
    }
}
