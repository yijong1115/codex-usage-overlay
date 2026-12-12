using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace CodexUsageOverlay
{
    public static class PresentationText
    {
        public static string Percent(QuotaView view, bool fiveHour)
        {
            QuotaSnapshot s = view == null ? null : view.Current;
            double? remaining = s == null ? null : (fiveHour ? s.FiveHour : s.Weekly).RemainingPercent;
            return remaining.HasValue ? Math.Round(remaining.Value, MidpointRounding.AwayFromZero).ToString(CultureInfo.CurrentCulture) + "%" : "—";
        }
        public static string Details(QuotaView view, bool fiveHour, DateTimeOffset now)
        { return Details(view, fiveHour, now, true); }
        public static string CombinedDetails(QuotaView view, DateTimeOffset now)
        { return Details(view, true, now, false) + "\n" + Details(view, false, now, true); }
        static string Details(QuotaView view, bool fiveHour, DateTimeOffset now, bool includeCredits)
        {
            string title = fiveHour ? "Five-hour allowance" : "Weekly allowance";
            if (view == null) return title + "\nChecking usage…";
            var text = new StringBuilder(title).Append("\n");
            var snapshot = view.Current ?? view.LastKnown;
            if (view.Current != null) text.Append(Percent(view, fiveHour)).Append(" remaining\n");
            text.Append(view.Status ?? QuotaPolicy.Label(view.State)).Append("\n");
            if (snapshot != null)
            {
                QuotaWindow window = fiveHour ? snapshot.FiveHour : snapshot.Weekly;
                if (view.Current == null && window.RemainingPercent.HasValue) text.Append("Last known: ").Append(Math.Round(window.RemainingPercent.Value)).Append("% remaining\n");
                if (window.ResetsAt.HasValue)
                {
                    text.Append("Resets ").Append(window.ResetsAt.Value.ToLocalTime().ToString("ddd d MMM, h:mm tt", CultureInfo.CurrentCulture)).Append(" (local)\n");
                    TimeSpan wait = window.ResetsAt.Value - now;
                    text.Append(wait.TotalSeconds > 0 ? "In " + Countdown(wait) : "Awaiting confirmation of reset").Append("\n");
                }
                else text.Append("Reset time unavailable\n");
                text.Append("Last check: ").Append(snapshot.CheckedAt.ToLocalTime().ToString("h:mm:ss tt", CultureInfo.CurrentCulture));
                text.Append(" · ").Append(Math.Max(0, (int)(now - snapshot.CheckedAt).TotalSeconds)).Append("s ago\n\n");
            }
            else text.Append("Open Codex or use Refresh now.\n");
            if (includeCredits) text.Append("Usage limit resets\n").Append(ResetCreditsCount(view, now)).Append("\n").Append(ResetCreditsExpiry(view, now));
            return text.ToString();
        }
        internal static string Countdown(TimeSpan wait)
        {
            long minutes = Math.Max(1L, (long)Math.Ceiling(wait.TotalMinutes));
            long days = minutes / 1440, hours = (minutes / 60) % 24;
            string result = days > 0 ? days + "d " : "";
            if (hours > 0) result += hours + "h ";
            if (minutes % 60 != 0) result += minutes % 60 + "m";
            return result.TrimEnd();
        }
        static ResetCreditsSummary CurrentCredits(QuotaView view, DateTimeOffset now)
        {
            var snapshot = view == null ? null : view.Current;
            return snapshot == null || (now - snapshot.CheckedAt).TotalSeconds >= 150 ? null : snapshot.ResetCredits;
        }
        public static string ResetCreditsCount(QuotaView view, DateTimeOffset now)
        {
            var credits = CurrentCredits(view, now);
            long? count = credits == null ? null : credits.AvailableCountAt(now);
            return count.HasValue ? count.Value.ToString(CultureInfo.CurrentCulture) + " available" : "Unavailable";
        }
        internal static ResetCredit[] ResetCreditEntries(QuotaView view, DateTimeOffset now)
        {
            var credits = CurrentCredits(view, now);
            long? count = credits == null ? null : credits.AvailableCountAt(now);
            if (!count.HasValue || count.Value <= 0) return null;
            var rows = credits.AvailableCreditsAt(now);
            return rows == null ? null : rows.OrderBy(c => c.ExpiryKnown && c.ExpiresAt.HasValue ? c.ExpiresAt.Value : DateTimeOffset.MaxValue).Take(5).ToArray();
        }
        public static string ResetCreditsExpiry(QuotaView view, DateTimeOffset now)
        {
            var credits = CurrentCredits(view, now);
            if (credits == null || !credits.AvailableCount.HasValue) return "Refresh to check available resets.";
            long? count = credits.AvailableCountAt(now);
            if (!count.HasValue) return "A reset expiry has passed. Refresh to check availability.";
            if (count.Value == 0) return "No usage resets available.";
            var rows = credits.AvailableCreditsAt(now);
            if (rows == null || rows.Length == 0) return "Expiry dates unavailable.";
            var text = new StringBuilder();
            var ordered = ResetCreditEntries(view, now);
            foreach (var credit in ordered)
            {
                if (text.Length > 0) text.Append("\n");
                if (!credit.ExpiryKnown) text.Append("Expiry unavailable");
                else if (!credit.ExpiresAt.HasValue) text.Append("No expiry");
                else text.Append("Expires ").Append(credit.ExpiresAt.Value.ToLocalTime().ToString("d MMM yyyy, h:mm tt", CultureInfo.CurrentCulture)).Append(" (local)");
            }
            if (count.Value > ordered.Length) text.Append("\nMore reset details in Codex.");
            return text.ToString();
        }
    }
}
