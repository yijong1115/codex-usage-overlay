using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace CodexUsageOverlay.Tests
{
    public static class ResetCreditDataTests
    {
        static readonly DateTimeOffset Now = new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero);
        const string Credits = "{\"availableCount\":3,\"credits\":[{\"id\":\"sample-credit-1\",\"resetType\":\"codexRateLimits\",\"status\":\"available\",\"grantedAt\":1793750400,\"expiresAt\":1794096000,\"title\":\"Full reset (Weekly + 5 hr)\",\"description\":null}]}";
        static ResetCreditsSummary Parse(string raw) { return QuotaPolicy.Normalize(Assert.Json("{\"rateLimitResetCredits\":" + raw + "}"), new SourceIdentity("sample", "sample"), 1, Now).ResetCredits; }
        static string Row(string id, string status, string type, string expiry)
        {
            return "{\"id\":\"" + id + "\",\"resetType\":\"" + type + "\",\"status\":\"" + status + "\",\"grantedAt\":1793750400,\"expiresAt\":" + expiry + ",\"title\":null,\"description\":null}";
        }
        [Case("ResetCredits")] public static void NormalizesResetCountWithoutReplacingItWithCappedDetailLength()
        {
            var snapshot = QuotaPolicy.Normalize(Assert.Json("{\"rateLimitResetCredits\":" + Credits + "}"), new SourceIdentity("sample", "sample"), 1, Now);
            var summary = snapshot.ResetCredits;
            Assert.True(summary != null, "Available reset metadata was discarded");
            Assert.Equal<long?>(3, summary.AvailableCountAt(Now)); Assert.Equal(1, summary.Credits.Length);
            Assert.Equal(1794096000L, summary.NextExpiry(Now).Value.ToUnixSeconds());
            Assert.Equal(1793750400L, summary.Credits[0].GrantedAt.Value.ToUnixSeconds());
        }
        [Case("ResetCredits")] public static void UnknownResetSummaryIsDistinctFromNoAvailableResets()
        {
            Assert.True(Parse("null") == null, "Unavailable summary became zero");
            Assert.True(QuotaPolicy.Normalize(Assert.Json("{}"), new SourceIdentity("sample", "sample"), 1, Now).ResetCredits == null, "Missing summary became zero");
            var zero = Parse("{\"availableCount\":0,\"credits\":[]}");
            Assert.True(zero != null, "Known zero disappeared"); Assert.Equal<long?>(0, zero.AvailableCountAt(Now));
            Assert.Equal(0, zero.AvailableCreditsAt(Now).Length);
            var countOnly = Parse("{\"availableCount\":3,\"credits\":null}");
            Assert.True(countOnly != null, "Count-only summary unavailable"); Assert.Equal<long?>(3, countOnly.AvailableCountAt(Now));
            Assert.True(countOnly.AvailableCreditsAt(Now) == null && !countOnly.NextExpiry(Now).HasValue, "Unknown expiry details invented");
        }
        [Case("ResetCredits")] public static void InvalidResetCountsAreNotRoundedOrClamped()
        {
            foreach (string raw in new[] { "null", "\"3\"", "true", "-1", "1.5", "1e-100", "9223372036854775808" })
            {
                var summary = Parse("{\"availableCount\":" + raw + ",\"credits\":[]}");
                Assert.True(summary == null || !summary.AvailableCountAt(Now).HasValue, "Invalid reset count became a number: " + raw);
            }
            Assert.Equal<long?>(9007199254740993L, Parse("{\"availableCount\":9007199254740993,\"credits\":[]}").AvailableCountAt(Now));
        }
        [Case("ResetCredits")] public static void OnlyAvailableCodexCreditDetailsAreExposed()
        {
            string rows = Row("active", "available", "codexRateLimits", "1794096000") + "," + Row("used", "redeemed", "codexRateLimits", "1794096000") + "," + Row("pending", "redeeming", "codexRateLimits", "1794096000") + "," + Row("other", "available", "unknown", "1794096000") + "," + Row("active", "available", "codexRateLimits", "1794096000");
            var summary = Parse("{\"availableCount\":4,\"credits\":[" + rows + "]}");
            Assert.True(summary != null, "Reset summary absent"); Assert.Equal(1, summary.AvailableCreditsAt(Now).Length);
            Assert.Equal<long?>(4, summary.AvailableCountAt(Now));
        }
        [Case("ResetCredits")] public static void NoExpiryIsDistinctFromMissingOrInvalidExpiry()
        {
            var summary = Parse("{\"availableCount\":3,\"credits\":[" + Row("never", "available", "codexRateLimits", "null") + "," + Row("invalid", "available", "codexRateLimits", "\"bad\"") + "," + Row("missing", "available", "codexRateLimits", "null").Replace(",\"expiresAt\":null", "") + "]}");
            Assert.True(summary != null, "Reset summary absent");
            Assert.True(summary.Credits[0].ExpiryKnown && !summary.Credits[0].ExpiresAt.HasValue, "Explicit non-expiry lost");
            Assert.True(!summary.Credits[1].ExpiryKnown && !summary.Credits[2].ExpiryKnown, "Missing/invalid expiry labelled never expires");
            Assert.True(!summary.NextExpiry(Now).HasValue, "Unknown expiry became a date");
        }
        [Case("ResetCredits")] public static void ExpiredKnownCreditRequiresFreshCountRatherThanSubtractingPartialRows()
        {
            var summary = Parse("{\"availableCount\":3,\"credits\":[" + Row("later", "available", "codexRateLimits", "1794182400") + "," + Row("first", "available", "codexRateLimits", "1794096000") + "]}");
            Assert.True(summary != null, "Reset summary absent");
            var expiry = TimeExtensions.FromUnix(1794096000).Value;
            Assert.Equal<long?>(3, summary.AvailableCountAt(expiry.AddSeconds(-1)));
            Assert.True(!summary.AvailableCountAt(expiry).HasValue, "An expired detail row left a misleading exact count");
            Assert.Equal(1, summary.AvailableCreditsAt(expiry).Length);
            Assert.Equal(1794182400L, summary.NextExpiry(expiry).Value.ToUnixSeconds());
        }
        [Case("ResetCredits")] public static void AuthoritativeZeroSuppressesInconsistentAvailableDetailRows()
        {
            var summary = Parse("{\"availableCount\":0,\"credits\":[" + Row("wrong", "available", "codexRateLimits", "1794096000") + "]}");
            Assert.Equal<long?>(0, summary.AvailableCountAt(Now));
            Assert.Equal(0, summary.AvailableCreditsAt(Now).Length);
            Assert.True(!summary.NextExpiry(Now).HasValue, "No available resets still show a next expiry");
        }
        [Case("ResetCredits")] public static void ContradictoryDetailCountIsUnknownRatherThanAnInventedExpiryList()
        {
            var summary = Parse("{\"availableCount\":1,\"credits\":[" + Row("one", "available", "codexRateLimits", "1794096000") + "," + Row("two", "available", "codexRateLimits", "1794182400") + "]}");
            Assert.Equal<long?>(1, summary.AvailableCountAt(Now));
            Assert.True(summary.AvailableCreditsAt(Now) == null && !summary.NextExpiry(Now).HasValue, "Contradictory details were shown as reliable");
        }
        [Case("ResetCredits")] public static void ExpiryHelpersIgnoreMalformedNullRows()
        {
            var summary = new ResetCreditsSummary { AvailableCount = 3, Credits = new ResetCredit[] { null, new ResetCredit { ExpiryKnown = true, ExpiresAt = TimeExtensions.FromUnix(1794096000) } } };
            Assert.Equal<long?>(3, summary.AvailableCountAt(Now));
            Assert.Equal(1, summary.AvailableCreditsAt(Now).Length);
            Assert.Equal(1794096000L, summary.NextExpiry(Now).Value.ToUnixSeconds());
        }
        [Case("ResetCredits")] public static void ReaderRequestsResetExpiryDetails()
        {
            using (var connection = new DetailConnection())
            using (var reader = new UsageReader(() => connection, 10000, 5000, 30, 10))
            {
                reader.SetActive(true);
                Assert.True(SpinWait.SpinUntil(() => reader.CurrentView.Current != null, 2000), "Reader never requested a detailed usage response");
                Assert.Equal<long?>(3, reader.CurrentView.Current.ResetCredits.AvailableCount);
            }
        }
        sealed class DetailConnection : IRpcConnection
        {
            public event EventHandler<ProtocolNotification> Notification { add { } remove { } }
            public Task InitializeNotification(CancellationToken token) { return Task.FromResult(true); }
            public Task<IDictionary<string, object>> RequestAsync(string method, object parameters, CancellationToken token)
            {
                if (method == "initialize") return Task.FromResult(Assert.Json("{}"));
                if (method == "account/read") return Task.FromResult(Assert.Json("{\"account\":{\"type\":\"chatgpt\",\"email\":\"sample@example.test\"},\"workspaceRouting\":{\"chatgptAccountId\":\"sample-account\"}}"));
                if (method != "account/rateLimits/read") throw new Exception("Unexpected metadata request");
                var request = Assert.Json(new JavaScriptSerializer().Serialize(parameters));
                if (object.Equals(JsonValue.Get(request, "excludeResetCreditDetails"), true)) throw new Exception("Reset credit expiry details excluded");
                return Task.FromResult(Assert.Json("{\"accountId\":\"sample-account\",\"rateLimits\":{\"limitId\":\"codex\",\"primary\":{\"usedPercent\":17,\"windowDurationMins\":300}},\"rateLimitResetCredits\":" + Credits + "}"));
            }
            public void Dispose() { }
        }
    }
}
