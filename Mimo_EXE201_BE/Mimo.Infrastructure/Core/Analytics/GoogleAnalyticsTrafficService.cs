using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Mimo.Application.DTOs.Admin;
using Mimo.Application.Helper.Analytics;
using Mimo.Application.Services;
using Mimo.DomainLayer.Exceptions;

namespace Mimo.Infrastructure.Core.Analytics
{
    /// <summary>
    /// Đọc số liệu tổng hợp từ Google Analytics 4 qua Data API (REST) bằng service account.
    /// Chỉ trả số liệu tổng hợp, không có thông tin nhận dạng cá nhân.
    /// </summary>
    public class GoogleAnalyticsTrafficService : IAdminTrafficService
    {
        private const string Scope = "https://www.googleapis.com/auth/analytics.readonly";
        private const string BaseUrl = "https://analyticsdata.googleapis.com/v1beta";
        private static readonly string[] TrackedEvents = { "login", "logout", "sign_up", "purchase", "lesson_complete" };

        private readonly HttpClient _http;
        private readonly GoogleAnalyticsOptions _options;
        private readonly IMemoryCache _cache;
        private readonly ILogger<GoogleAnalyticsTrafficService> _logger;

        public GoogleAnalyticsTrafficService(
            HttpClient http,
            IOptions<GoogleAnalyticsOptions> options,
            IMemoryCache cache,
            ILogger<GoogleAnalyticsTrafficService> logger)
        {
            _http = http;
            _options = options.Value;
            _cache = cache;
            _logger = logger;
        }

        private string? ResolveServiceAccountJson()
        {
            if (!string.IsNullOrWhiteSpace(_options.ServiceAccountJson))
            {
                return _options.ServiceAccountJson;
            }

            if (!string.IsNullOrWhiteSpace(_options.ServiceAccountJsonBase64))
            {
                try
                {
                    return Encoding.UTF8.GetString(Convert.FromBase64String(_options.ServiceAccountJsonBase64.Trim()));
                }
                catch (FormatException)
                {
                    _logger.LogError("GoogleAnalytics__ServiceAccountJsonBase64 không phải Base64 hợp lệ.");
                }
            }

            return null;
        }

        public async Task<AdminTrafficOverviewDto> GetOverviewAsync(int days, CancellationToken cancellationToken = default)
        {
            days = Math.Clamp(days, 1, 90);

            var json = ResolveServiceAccountJson();
            if (string.IsNullOrWhiteSpace(_options.PropertyId) || string.IsNullOrWhiteSpace(json))
            {
                return new AdminTrafficOverviewDto
                {
                    Configured = false,
                    Days = days,
                    GeneratedAt = DateTime.UtcNow,
                    Message = "Backend chưa được cấu hình đọc Google Analytics (thiếu GoogleAnalytics__PropertyId hoặc GoogleAnalytics__ServiceAccountJson)."
                };
            }

            var cacheKey = $"ga:traffic:{_options.PropertyId}:{days}";
            if (_cache.TryGetValue(cacheKey, out AdminTrafficOverviewDto? cached) && cached != null)
            {
                return cached;
            }

            var result = await BuildOverviewAsync(days, json, cancellationToken);
            _cache.Set(cacheKey, result, TimeSpan.FromMinutes(Math.Max(1, _options.CacheMinutes)));
            return result;
        }

        private async Task<AdminTrafficOverviewDto> BuildOverviewAsync(int days, string serviceAccountJson, CancellationToken ct)
        {
            string token;
            try
            {
                var credential = CredentialFactory.FromJson<ServiceAccountCredential>(serviceAccountJson)
                    .ToGoogleCredential()
                    .CreateScoped(Scope);
                token = await ((ITokenAccess)credential).GetAccessTokenForRequestAsync(cancellationToken: ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Không lấy được token Google Analytics từ service account.");
                throw new ServiceUnavailableException("Khóa service account Google Analytics không hợp lệ. Hãy kiểm tra GoogleAnalytics__ServiceAccountJson.");
            }

            var range = new[] { new { startDate = $"{days}daysAgo", endDate = "today" } };

            // ---- 4 báo cáo cốt lõi trong một lần gọi ----
            var batchBody = new
            {
                requests = new object[]
                {
                    new { dateRanges = range, metrics = Metrics("activeUsers", "sessions", "screenPageViews", "newUsers") },
                    new
                    {
                        dateRanges = range,
                        dimensions = Dimensions("date"),
                        metrics = Metrics("activeUsers", "sessions"),
                        orderBys = new[] { new { dimension = new { dimensionName = "date" } } },
                        limit = 200
                    },
                    new
                    {
                        dateRanges = range,
                        dimensions = Dimensions("date", "eventName"),
                        metrics = Metrics("eventCount"),
                        dimensionFilter = new
                        {
                            filter = new
                            {
                                fieldName = "eventName",
                                inListFilter = new { values = TrackedEvents }
                            }
                        },
                        limit = 1000
                    },
                    new
                    {
                        dateRanges = range,
                        dimensions = Dimensions("pagePath"),
                        metrics = Metrics("screenPageViews"),
                        orderBys = new[] { new { metric = new { metricName = "screenPageViews" }, desc = true } },
                        limit = 10
                    }
                }
            };

            using var batchDoc = await PostAsync("batchRunReports", batchBody, token, ct);
            var reports = batchDoc.RootElement.GetProperty("reports");
            var summaryRows = Rows(reports[0]);
            var dailyUserRows = Rows(reports[1]);
            var dailyEventRows = Rows(reports[2]);
            var pageRows = Rows(reports[3]);

            // ---- Báo cáo tùy chọn: lỗi (ví dụ chưa đăng ký định nghĩa tùy chỉnh) không làm hỏng cả trang ----
            var roleTask = TryReportAsync(new { dateRanges = range, dimensions = Dimensions("customUser:role"), metrics = Metrics("activeUsers"), limit = 10 }, token, ct);
            var planTask = TryReportAsync(new { dateRanges = range, dimensions = Dimensions("customUser:plan"), metrics = Metrics("activeUsers"), limit = 10 }, token, ct);
            var reasonTask = TryReportAsync(new
            {
                dateRanges = range,
                dimensions = Dimensions("customEvent:reason"),
                metrics = Metrics("eventCount"),
                dimensionFilter = new { filter = new { fieldName = "eventName", stringFilter = new { matchType = "EXACT", value = "logout" } } },
                limit = 10
            }, token, ct);
            var revenueTask = TryReportAsync(new { dateRanges = range, metrics = Metrics("ecommercePurchases", "purchaseRevenue") }, token, ct);
            var realtimeTask = TryRealtimeAsync(token, ct);

            await Task.WhenAll(roleTask, planTask, reasonTask, revenueTask, realtimeTask);

            var roleRows = roleTask.Result;
            var planRows = planTask.Result;
            var reasonRows = reasonTask.Result;
            var revenueRows = revenueTask.Result;

            // ---- Ghép dữ liệu theo ngày (điền 0 cho ngày không có dữ liệu) ----
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
            var daily = new Dictionary<string, TrafficDailyDto>();
            for (int i = days; i >= 0; i--)
            {
                var d = today.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                daily[d] = new TrafficDailyDto { Date = d };
            }

            foreach (var row in dailyUserRows)
            {
                var d = FormatDate(row.Dims[0]);
                if (daily.TryGetValue(d, out var item))
                {
                    item.ActiveUsers = ToInt(row.Metrics[0]);
                    item.Sessions = ToInt(row.Metrics[1]);
                }
            }

            var totals = new Dictionary<string, int>();
            foreach (var row in dailyEventRows)
            {
                var d = FormatDate(row.Dims[0]);
                var name = row.Dims[1];
                var count = ToInt(row.Metrics[0]);
                totals[name] = totals.GetValueOrDefault(name) + count;
                if (daily.TryGetValue(d, out var item))
                {
                    if (name == "login") item.Logins += count;
                    else if (name == "logout") item.Logouts += count;
                }
            }

            var summary = new TrafficSummaryDto
            {
                Logins = totals.GetValueOrDefault("login"),
                Logouts = totals.GetValueOrDefault("logout"),
                SignUps = totals.GetValueOrDefault("sign_up"),
                LessonsCompleted = totals.GetValueOrDefault("lesson_complete"),
                Purchases = totals.GetValueOrDefault("purchase")
            };

            if (summaryRows.Count > 0)
            {
                var m = summaryRows[0].Metrics;
                summary.ActiveUsers = ToInt(m[0]);
                summary.Sessions = ToInt(m[1]);
                summary.PageViews = ToInt(m[2]);
                summary.NewUsers = ToInt(m[3]);
            }

            if (revenueRows != null && revenueRows.Count > 0)
            {
                summary.Purchases = Math.Max(summary.Purchases, ToInt(revenueRows[0].Metrics[0]));
                summary.PurchaseRevenue = ToDecimal(revenueRows[0].Metrics[1]);
            }

            var dto = new AdminTrafficOverviewDto
            {
                Configured = true,
                Days = days,
                GeneratedAt = DateTime.UtcNow,
                ActiveNow = realtimeTask.Result,
                Summary = summary,
                Daily = daily.Values.OrderBy(x => x.Date).ToList(),
                TopPages = pageRows.Select(r => new TrafficPageDto { Path = r.Dims[0], Views = ToInt(r.Metrics[0]) }).ToList(),
                ByRole = ToBreakdown(roleRows),
                ByPlan = ToBreakdown(planRows),
                LogoutReasons = ToBreakdown(reasonRows),
                CustomDimensionsMissing = roleRows == null || planRows == null || reasonRows == null
            };

            return dto;
        }

        // =====================================================================
        // Tiện ích gọi API và đọc kết quả
        // =====================================================================

        private sealed record Row(List<string> Dims, List<string> Metrics);

        private static object[] Dimensions(params string[] names) => names.Select(n => (object)new { name = n }).ToArray();

        private static object[] Metrics(params string[] names) => names.Select(n => (object)new { name = n }).ToArray();

        private async Task<JsonDocument> PostAsync(string method, object body, string token, CancellationToken ct)
        {
            var url = $"{BaseUrl}/properties/{Uri.EscapeDataString(_options.PropertyId)}:{method}";
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await _http.SendAsync(request, ct);
            var text = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Google Analytics Data API {Method} lỗi {Status}: {Body}", method, (int)response.StatusCode, text);
                throw response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Forbidden or System.Net.HttpStatusCode.Unauthorized =>
                        new ServiceUnavailableException("Service account chưa có quyền xem tài sản Google Analytics, hoặc chưa bật Google Analytics Data API. Hãy thêm email service account vào GA với quyền Người xem."),
                    System.Net.HttpStatusCode.NotFound =>
                        new ServiceUnavailableException("Không tìm thấy tài sản Google Analytics. Hãy kiểm tra GoogleAnalytics__PropertyId (là dãy số trong Chi tiết tài sản, không phải mã G-...)."),
                    _ => new ServiceUnavailableException("Không lấy được số liệu từ Google Analytics lúc này. Vui lòng thử lại sau.")
                };
            }

            return JsonDocument.Parse(text);
        }

        private async Task<List<Row>?> TryReportAsync(object body, string token, CancellationToken ct)
        {
            try
            {
                using var doc = await PostAsync("runReport", body, token, ct);
                return Rows(doc.RootElement);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogInformation("Báo cáo GA tùy chọn bị bỏ qua: {Message}", ex.Message);
                return null;
            }
        }

        private async Task<int?> TryRealtimeAsync(string token, CancellationToken ct)
        {
            try
            {
                using var doc = await PostAsync("runRealtimeReport", new { metrics = Metrics("activeUsers") }, token, ct);
                var rows = Rows(doc.RootElement);
                return rows.Count > 0 ? ToInt(rows[0].Metrics[0]) : 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogInformation("Báo cáo GA thời gian thực bị bỏ qua: {Message}", ex.Message);
                return null;
            }
        }

        private static List<Row> Rows(JsonElement report)
        {
            var result = new List<Row>();
            if (!report.TryGetProperty("rows", out var rows)) return result;

            foreach (var row in rows.EnumerateArray())
            {
                var dims = new List<string>();
                if (row.TryGetProperty("dimensionValues", out var dv))
                {
                    foreach (var d in dv.EnumerateArray()) dims.Add(d.GetProperty("value").GetString() ?? string.Empty);
                }

                var metrics = new List<string>();
                if (row.TryGetProperty("metricValues", out var mv))
                {
                    foreach (var m in mv.EnumerateArray()) metrics.Add(m.GetProperty("value").GetString() ?? "0");
                }

                result.Add(new Row(dims, metrics));
            }

            return result;
        }

        private static List<TrafficBreakdownItemDto> ToBreakdown(List<Row>? rows) =>
            (rows ?? new List<Row>())
                .Where(r => r.Dims.Count > 0 && !string.IsNullOrWhiteSpace(r.Dims[0]) && r.Dims[0] != "(not set)")
                .Select(r => new TrafficBreakdownItemDto { Label = r.Dims[0], Value = ToInt(r.Metrics[0]) })
                .OrderByDescending(x => x.Value)
                .ToList();

        private static string FormatDate(string yyyymmdd) =>
            yyyymmdd.Length == 8 ? $"{yyyymmdd[..4]}-{yyyymmdd.Substring(4, 2)}-{yyyymmdd.Substring(6, 2)}" : yyyymmdd;

        private static int ToInt(string value) =>
            double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? (int)Math.Round(d) : 0;

        private static decimal ToDecimal(string value) =>
            decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }
}
