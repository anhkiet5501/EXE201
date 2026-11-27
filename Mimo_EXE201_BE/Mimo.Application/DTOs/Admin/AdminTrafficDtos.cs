using System;
using System.Collections.Generic;

namespace Mimo.Application.DTOs.Admin
{
    public class TrafficSummaryDto
    {
        public int ActiveUsers { get; set; }
        public int Sessions { get; set; }
        public int PageViews { get; set; }
        public int NewUsers { get; set; }
        public int Logins { get; set; }
        public int Logouts { get; set; }
        public int SignUps { get; set; }
        public int LessonsCompleted { get; set; }
        public int Purchases { get; set; }
        public decimal PurchaseRevenue { get; set; }
    }

    public class TrafficDailyDto
    {
        /// <summary>Ngày theo múi giờ của tài sản GA (yyyy-MM-dd).</summary>
        public string Date { get; set; } = string.Empty;
        public int ActiveUsers { get; set; }
        public int Sessions { get; set; }
        public int Logins { get; set; }
        public int Logouts { get; set; }
    }

    public class TrafficBreakdownItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    public class TrafficPageDto
    {
        public string Path { get; set; } = string.Empty;
        public int Views { get; set; }
    }

    /// <summary>Tổng quan lưu lượng truy cập từ Google Analytics 4 (dữ liệu tổng hợp, không có thông tin cá nhân).</summary>
    public class AdminTrafficOverviewDto
    {
        /// <summary>false nếu Backend chưa được cấu hình đọc GA (thiếu PropertyId hoặc khóa service account).</summary>
        public bool Configured { get; set; }
        public string? Message { get; set; }
        public int Days { get; set; }
        public DateTime GeneratedAt { get; set; }

        /// <summary>Số người đang hoạt động (khoảng 30 phút gần nhất).</summary>
        public int? ActiveNow { get; set; }

        public TrafficSummaryDto Summary { get; set; } = new();
        public List<TrafficDailyDto> Daily { get; set; } = new();
        public List<TrafficBreakdownItemDto> LogoutReasons { get; set; } = new();
        public List<TrafficBreakdownItemDto> ByRole { get; set; } = new();
        public List<TrafficBreakdownItemDto> ByPlan { get; set; } = new();
        public List<TrafficPageDto> TopPages { get; set; } = new();

        /// <summary>true nếu chưa đăng ký định nghĩa tùy chỉnh (role, plan, reason) trong GA nên các biểu đồ đó trống.</summary>
        public bool CustomDimensionsMissing { get; set; }
    }
}
