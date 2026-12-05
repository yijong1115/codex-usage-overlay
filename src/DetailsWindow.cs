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
        readonly TextBlock remaining, status, warning, reset, resetDate, checkedAt, creditsCount, expiryCaption;
        readonly Border border, resetCard, statusBadge, countBadge, creditsCard;
        readonly StackPanel creditsRows;
        readonly WindowBackdrop backdrop;
        Palette appliedPalette;
        string expiryKey;
        public readonly bool FiveHour;
        public DetailsWindow(bool fiveHour)
        {
            FiveHour = fiveHour; Title = "Codex usage details";
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = true;
            SizeToContent = SizeToContent.Height; Width = 310; MaxHeight = 480;
            FontFamily = WidgetAppearance.Font; FontSize = 12; UseLayoutRounding = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            var body = new StackPanel();
            var heading = Columns();
            var title = Label(fiveHour ? "Five-hour allowance" : "Weekly allowance", 13, FontWeights.SemiBold);
            title.VerticalAlignment = VerticalAlignment.Center; heading.Children.Add(title);
            status = Label("Checking", 10.5, FontWeights.Medium, "DetailsStatus");
            statusBadge = Badge(status); Grid.SetColumn(statusBadge, 1); heading.Children.Add(statusBadge); body.Children.Add(heading);

            var usage = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 12, 0, 16) };
            remaining = Label("—", 38, FontWeights.SemiBold, "DetailsRemaining");
            Typography.SetNumeralAlignment(remaining, FontNumeralAlignment.Tabular); usage.Children.Add(remaining);
            var suffix = Muted("remaining", 12); suffix.VerticalAlignment = VerticalAlignment.Bottom; suffix.Margin = new Thickness(8, 0, 0, 8); usage.Children.Add(suffix); body.Children.Add(usage);
            warning = Muted("", 11); warning.Visibility = Visibility.Collapsed; warning.Margin = new Thickness(0, 0, 0, 12);
            System.Windows.Automation.AutomationProperties.SetAutomationId(warning, "DetailsStatusMessage"); body.Children.Add(warning);

            var resetBody = new StackPanel(); resetBody.Children.Add(Muted("Next allowance reset", 11));
            reset = Label("Checking…", 16, FontWeights.SemiBold, "DetailsReset"); reset.Margin = new Thickness(0, 4, 0, 5); resetBody.Children.Add(reset);
            resetDate = Muted("", 11); resetBody.Children.Add(resetDate);
            resetCard = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(13, 11, 13, 11), BorderThickness = new Thickness(.65), Child = resetBody }; body.Children.Add(resetCard);

            var creditsHeading = Columns(); creditsHeading.Margin = new Thickness(0, 18, 0, 7);
            var creditsTitle = Label("Usage resets", 12, FontWeights.SemiBold); creditsTitle.VerticalAlignment = VerticalAlignment.Center; creditsHeading.Children.Add(creditsTitle);
            creditsCount = Label("Unavailable", 11, FontWeights.SemiBold, "DetailsResetCreditsCount");
            countBadge = Badge(creditsCount); Grid.SetColumn(countBadge, 1); creditsHeading.Children.Add(countBadge); body.Children.Add(creditsHeading);
            expiryCaption = Muted("Expiry dates · Local time", 10.5); expiryCaption.Margin = new Thickness(0, 0, 0, 7); body.Children.Add(expiryCaption);
            creditsRows = new StackPanel(); System.Windows.Automation.AutomationProperties.SetAutomationId(creditsRows, "DetailsResetCreditsExpiry");
            creditsCard = new Border { CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(.65), Padding = new Thickness(12, 1, 12, 1), Child = creditsRows }; body.Children.Add(creditsCard);

            var divider = new Border { Height = .65, Margin = new Thickness(0, 15, 0, 10) }; divider.SetResourceReference(Border.BackgroundProperty, "Line"); body.Children.Add(divider);
            checkedAt = Muted("", 10.5); body.Children.Add(checkedAt);
            var footer = Muted("Click outside or press Esc to close", 10.5); footer.Margin = new Thickness(0, 4, 0, 0); body.Children.Add(footer);
            border = new Border { BorderThickness = new Thickness(.8), CornerRadius = new CornerRadius(20), Padding = new Thickness(18), Child = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
            Content = border; Background = Brushes.Transparent; AllowsTransparency = true;
            KeyDown += delegate(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
            SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                NativeMethods.SetWindowLongPtr(h, -20, new IntPtr(NativeMethods.GetWindowLongPtr(h, -20).ToInt64() | 0x80));
            };
            backdrop = WindowBackdrop.Attach(this, delegate { if (appliedPalette != null) PaintSurface(appliedPalette); });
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
            resetCard.Background = colors.Inset; resetCard.BorderBrush = colors.ControlOutline;
            statusBadge.Background = countBadge.Background = creditsCard.Background = colors.Surface;
            statusBadge.BorderBrush = countBadge.BorderBrush = creditsCard.BorderBrush = colors.ControlOutline;
        }
        public void AnimateFrom(Point origin) { WidgetMotion.Enter(border, origin); }
        public void Apply(QuotaView view, OverlaySettings settings, DateTimeOffset now)
        {
            var colors = Palette.Resolve(settings);
            if (colors != appliedPalette)
            {
                appliedPalette = colors; Resources["Ink"] = colors.Text; Resources["Muted"] = colors.Muted; Resources["Line"] = colors.ControlOutline;
                backdrop.Apply(colors.Dark, colors.Background, !colors.CustomBackground); PaintSurface(colors);
            }
            remaining.Text = PresentationText.Percent(view, FiveHour);
            status.Text = view == null || view.State == DisplayState.Loading ? "Checking" : view.State == DisplayState.Retry ? "Retrying" : view.State == DisplayState.SignInNeeded ? "Sign in" : view.State == DisplayState.SourceUnknown ? "Unavailable" : view.State.ToString();
            var snapshot = view == null ? null : view.Current ?? view.LastKnown;
            warning.Text = view != null && view.State != DisplayState.Current ? view.Status ?? QuotaPolicy.Label(view.State) : "";
            if (snapshot == null)
            {
                reset.Text = "Reset time unavailable"; resetDate.Text = "Waiting for a successful check"; checkedAt.Text = "Waiting for usage data";
            }
            else
            {
                var window = FiveHour ? snapshot.FiveHour : snapshot.Weekly;
                if (window.ResetsAt.HasValue)
                {
                    TimeSpan wait = window.ResetsAt.Value - now;
                    reset.Text = wait.TotalSeconds > 0 ? "In " + (int)wait.TotalHours + "h " + wait.Minutes + "m" : "Awaiting confirmation";
                    resetDate.Text = window.ResetsAt.Value.ToLocalTime().ToString("ddd d MMM yyyy, h:mm tt", CultureInfo.CurrentCulture) + " · Local time";
                }
                else { reset.Text = "Reset time unavailable"; resetDate.Text = "No reset time was provided"; }
                int age = Math.Max(0, (int)(now - snapshot.CheckedAt).TotalSeconds);
                checkedAt.Text = "Updated " + (age < 60 ? age + "s" : age / 60 + "m") + " ago";
                if (view.Current == null && window.RemainingPercent.HasValue) warning.Text += " · Last known " + Math.Round(window.RemainingPercent.Value) + "% remaining";
            }
            warning.Visibility = warning.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            creditsCount.Text = PresentationText.ResetCreditsCount(view, now);
            ApplyCredits(view, now);
            System.Windows.Automation.AutomationProperties.SetName(border, PresentationText.Details(view, FiveHour, now));
        }
        void ApplyCredits(QuotaView view, DateTimeOffset now)
        {
            string description = PresentationText.ResetCreditsExpiry(view, now);
            string key = creditsCount.Text + "|" + description;
            if (key == expiryKey) return; expiryKey = key; creditsRows.Children.Clear();
            var entries = PresentationText.ResetCreditEntries(view, now);
            bool hasDates = entries != null && entries.Length > 0;
            expiryCaption.Visibility = hasDates ? Visibility.Visible : Visibility.Collapsed;
            if (!hasDates)
            {
                var empty = Muted(description, 11); empty.Margin = new Thickness(0, 10, 0, 10); creditsRows.Children.Add(empty);
            }
            else
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    var credit = entries[i];
                    if (i > 0) { var separator = new Border { Height = .65 }; separator.SetResourceReference(Border.BackgroundProperty, "Line"); creditsRows.Children.Add(separator); }
                    var row = Columns(); row.Margin = new Thickness(0, 9, 0, 9);
                    bool dated = credit.ExpiryKnown && credit.ExpiresAt.HasValue;
                    var date = Label(dated ? credit.ExpiresAt.Value.ToLocalTime().ToString("d MMM yyyy", CultureInfo.CurrentCulture) : credit.ExpiryKnown ? "No expiry" : "Expiry unavailable", 12, FontWeights.Medium);
                    row.Children.Add(date);
                    if (dated)
                    {
                        var time = Muted(credit.ExpiresAt.Value.ToLocalTime().ToString("h:mm tt", CultureInfo.CurrentCulture), 12); time.Margin = new Thickness(10, 0, 0, 0); Grid.SetColumn(time, 1); row.Children.Add(time);
                    }
                    creditsRows.Children.Add(row);
                }
                if (description.Contains("More reset details in Codex.")) { var note = Muted("More reset details in Codex", 10.5); note.Margin = new Thickness(0, 3, 0, 9); creditsRows.Children.Add(note); }
            }
            System.Windows.Automation.AutomationProperties.SetName(creditsRows, description);
        }
    }
}