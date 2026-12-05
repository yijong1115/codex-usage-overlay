using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CodexUsageOverlay
{
    public static class ResetCreditPolicy
    {
        public static ResetCreditsSummary Normalize(object value)
        {
            var raw = JsonValue.Dict(value);
            if (raw == null) return null;
            var summary = new ResetCreditsSummary { AvailableCount = Count(JsonValue.Get(raw, "availableCount")) };
            if (summary.AvailableCount == 0) { summary.Credits = new ResetCredit[0]; return summary; }
            var rows = JsonValue.Get(raw, "credits") as IList;
            if (rows == null) return summary;
            var credits = new List<ResetCredit>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (object row in rows)
            {
                var item = JsonValue.Dict(row);
                string id = JsonValue.Text(JsonValue.Get(item, "id"));
                if (string.IsNullOrWhiteSpace(id) || JsonValue.Text(JsonValue.Get(item, "status")) != "available" ||
                    JsonValue.Text(JsonValue.Get(item, "resetType")) != "codexRateLimits" || !seen.Add(id)) continue;
                object expiry;
                bool hasExpiry = item.TryGetValue("expiresAt", out expiry);
                DateTimeOffset? expiresAt = Timestamp(expiry);
                credits.Add(new ResetCredit
                {
                    GrantedAt = Timestamp(JsonValue.Get(item, "grantedAt")),
                    ExpiresAt = expiresAt,
                    ExpiryKnown = hasExpiry && (expiry == null || expiresAt.HasValue),
                    Title = Title(JsonValue.Text(JsonValue.Get(item, "title")))
                });
            }
            // A capped list may be shorter than the count, but a longer list is inconsistent.
            summary.Credits = summary.AvailableCount.HasValue && credits.Count > summary.AvailableCount.Value ? null : credits.ToArray();
            return summary;
        }
        static long? Count(object value)
        {
            if (!(value is int || value is long || value is double || value is float || value is decimal)) return null;
            if (value is double || value is float)
            {
                double floating = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (double.IsNaN(floating) || double.IsInfinity(floating) || floating < 0 || Math.Truncate(floating) != floating) return null;
            }
            try
            {
                decimal number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                return number >= 0 && number <= long.MaxValue && decimal.Truncate(number) == number ? (long?)number : null;
            }
            catch (OverflowException) { return null; }
        }
        static DateTimeOffset? Timestamp(object value)
        {
            double? number = JsonValue.Number(value);
            return number.HasValue ? TimeExtensions.FromUnix(number.Value) : null;
        }
        static string Title(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Usage reset";
            var text = new StringBuilder();
            foreach (char character in value)
            {
                if (text.Length >= 160) break;
                text.Append(char.IsControl(character) ? ' ' : character);
            }
            return text.ToString().Trim();
        }
    }
}
