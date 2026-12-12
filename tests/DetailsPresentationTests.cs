using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Collections.Generic;

namespace CodexUsageOverlay.Tests
{
    public static class DetailsPresentationTests
    {
        static DependencyObject FindElement(DependencyObject parent, string id)
        {
            if (AutomationProperties.GetAutomationId(parent) == id) return parent;
            foreach (object child in LogicalTreeHelper.GetChildren(parent))
            {
                var dependency = child as DependencyObject; if (dependency == null) continue;
                var found = FindElement(dependency, id); if (found != null) return found;
            }
            return null;
        }
        static void VisibleText(DependencyObject parent, List<string> text)
        {
            var element = parent as UIElement; if (element != null && element.Visibility == Visibility.Collapsed) return;
            var label = parent as TextBlock; if (label != null) text.Add(label.Text);
            foreach (object child in LogicalTreeHelper.GetChildren(parent)) { var dependency = child as DependencyObject; if (dependency != null) VisibleText(dependency, text); }
        }
        static string ExpiryText(DetailsWindow popup)
        {
            var container = FindElement(popup, "DetailsResetCreditsExpiry");
            Assert.True(container != null, "Expiry list is missing"); var text = new List<string>(); VisibleText(container, text); return string.Join(" ", text);
        }
        static TextBlock Find(DependencyObject parent, string id)
        {
            if (AutomationProperties.GetAutomationId(parent) == id) return parent as TextBlock;
            foreach (object child in LogicalTreeHelper.GetChildren(parent))
            {
                var dependency = child as DependencyObject; if (dependency == null) continue;
                var found = Find(dependency, id); if (found != null) return found;
            }
            return null;
        }
        [Case("Presentation")] public static void BothAllowancesShareOnePanelAndSettingsShortcut()
        {
            var now = DateTimeOffset.UtcNow;
            var snapshot = new QuotaSnapshot { CheckedAt = now };
            snapshot.FiveHour.RemainingPercent = 100; snapshot.Weekly.RemainingPercent = 27;
            snapshot.FiveHour.ResetsAt = now.AddSeconds(30); snapshot.Weekly.ResetsAt = now.AddHours(72);
            foreach (bool five in new[] { true, false })
            {
                var popup = new DetailsWindow(five);
                try
                {
                    popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now), new OverlaySettings(), now);
                    Assert.Equal("100%", Find(popup, "DetailsRemaining").Text);
                    Assert.Equal("27%", Find(popup, "DetailsWeeklyRemaining").Text);
                    Assert.True(Find(popup, "DetailsWeeklyReset").Text.Contains("3d"), "Weekly reset missing");
                    Assert.True(Find(popup, "DetailsReset").Text.Contains("1m"), "Sub-minute countdown missing");
                    string accessible = AutomationProperties.GetName((DependencyObject)popup.Content);
                    Assert.True(accessible.Contains("Weekly") && accessible.Contains("Five-hour") && accessible.Contains("27%"), "Missing accessible allowance");
                    bool requested = false; popup.SettingsRequested += delegate { requested = true; };
                    ((Button)FindElement(popup, "DetailsSettings")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Assert.True(requested, "Settings button is disconnected");
                    popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.SourceUnknown, now), new OverlaySettings(), now);
                    Assert.Equal("—", Find(popup, "DetailsWeeklyRemaining").Text);
                }
                finally { popup.Close(); }
            }
        }
        [Case("Presentation")] public static void DetailsReplaceAccountLabelsWithResetAvailability()
        {
            DateTimeOffset now = new DateTimeOffset(2026, 11, 2, 0, 0, 0, TimeSpan.Zero);
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "sample@example.test"), CheckedAt = now };
            snapshot.FiveHour.RemainingPercent = 83; snapshot.FiveHour.ResetsAt = now.AddHours(2);
            var popup = new DetailsWindow(true);
            try
            {
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now), new OverlaySettings(), now);
                var remaining = Find(popup, "DetailsRemaining");
                Assert.True(remaining != null, "Usage details have no independently readable percentage");
                Assert.Equal("83%", remaining.Text);
                Assert.True(Find(popup, "DetailsReset").Text.Contains("2h"), "Reset countdown was lost");
                Assert.True(Find(popup, "DetailsAccount") == null, "The removed account label is still visible");
                Assert.True(Find(popup, "DetailsDisclosure") == null, "The removed account disclosure is still visible");
                var credits = Find(popup, "DetailsResetCreditsCount");
                Assert.True(credits != null && credits.Text.Contains("Unavailable"), "Missing credit data must not appear as zero resets");
                string accessible = AutomationProperties.GetName((DependencyObject)popup.Content);
                Assert.True(!accessible.Contains("sample@example.test") && !accessible.Contains("Local Codex account"), "Accessible details still expose the removed account section");
            }
            finally { popup.Close(); }
        }
        [Case("Presentation")] public static void DetailsClearUsageWhenSourceBecomesUnknown()
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "sample@example.test"), CheckedAt = now };
            snapshot.FiveHour.RemainingPercent = 83;
            var popup = new DetailsWindow(true);
            try
            {
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now), new OverlaySettings(), now);
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now.AddSeconds(150)), new OverlaySettings(), now.AddSeconds(150));
                var remaining = Find(popup, "DetailsRemaining");
                Assert.True(remaining != null, "Missing accessible percentage"); Assert.Equal("—", remaining.Text);
                Assert.True(Find(popup, "DetailsStatus").Text.Contains("Stale"), "Stale state is not visible");
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.SourceUnknown, now), new OverlaySettings(), now);
                Assert.Equal("—", remaining.Text);
                Assert.True(Find(popup, "DetailsResetCreditsCount").Text.Contains("Unavailable"), "Unknown source must not show an available credit count");
            }
            finally { popup.Close(); }
        }
        [Case("Presentation")] public static void DetailsShowResetCountAndEveryProvidedExpiry()
        {
            DateTimeOffset now = new DateTimeOffset(new DateTime(2026, 11, 5, 12, 0, 0, DateTimeKind.Local));
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "sample@example.test"), CheckedAt = now,
                ResetCredits = new ResetCreditsSummary { AvailableCount = 3, Credits = new[] {
                    new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(27) },
                    new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(2) },
                    new ResetCredit { ExpiryKnown = true, ExpiresAt = now.AddDays(26) }
                } } };
            var popup = new DetailsWindow(false);
            try
            {
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now), new OverlaySettings(), now);
                Assert.Equal("3 available", Find(popup, "DetailsResetCreditsCount").Text);
                string dates = ExpiryText(popup);
                Assert.True(dates.Contains("7 Nov 2026") && dates.Contains("1 Dec 2026") && dates.Contains("2 Dec 2026"), "One or more reset expiry dates were lost");
                Assert.True(dates.IndexOf("7 Nov 2026") < dates.IndexOf("1 Dec 2026"), "Expiries are not ordered soonest first");
                var visible = new List<string>(); VisibleText((DependencyObject)popup.Content, visible);
                Assert.True(string.Join(" ", visible).Contains("Local time"), "Expiry timezone is unclear");
                popup.Apply(QuotaPolicy.Project(snapshot, DisplayState.Current, now.AddSeconds(150)), new OverlaySettings(), now.AddSeconds(150));
                Assert.Equal("Unavailable", Find(popup, "DetailsResetCreditsCount").Text);
                Assert.True(!ExpiryText(popup).Contains("7 Nov 2026"), "Stale reset credits still look current");
            }
            finally { popup.Close(); }
        }
        [Case("Presentation")] public static void ResetCreditsDistinguishZeroUnknownExpiryAndNoExpiry()
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;
            var snapshot = new QuotaSnapshot { Source = new SourceIdentity("sample", "sample@example.test"), CheckedAt = now,
                ResetCredits = new ResetCreditsSummary { AvailableCount = 0, Credits = new ResetCredit[0] } };
            var popup = new DetailsWindow(true);
            try
            {
                var view = QuotaPolicy.Project(snapshot, DisplayState.Current, now);
                popup.Apply(view, new OverlaySettings(), now);
                Assert.Equal("0 available", Find(popup, "DetailsResetCreditsCount").Text);
                snapshot.ResetCredits.AvailableCount = 2;
                snapshot.ResetCredits.Credits = new[] { new ResetCredit { ExpiryKnown = true }, new ResetCredit { ExpiryKnown = false } };
                popup.Apply(view, new OverlaySettings(), now);
                string dates = ExpiryText(popup);
                Assert.True(dates.Contains("No expiry") && dates.Contains("Expiry unavailable"), "Missing expiry was confused with an explicit non-expiring credit");
                snapshot.ResetCredits.Credits = null;
                popup.Apply(view, new OverlaySettings(), now);
                Assert.Equal("2 available", Find(popup, "DetailsResetCreditsCount").Text);
                Assert.True(ExpiryText(popup).Contains("unavailable"), "Count-only metadata fabricated an expiry");
            }
            finally { popup.Close(); }
        }
    }
}
