namespace Mimo.Application.Helper.Analytics
{
    /// <summary>
    /// Cấu hình đọc số liệu truy cập từ Google Analytics 4 (Data API) cho trang Admin.
    /// Giá trị nhạy cảm đặt qua biến môi trường GoogleAnalytics__*, KHÔNG commit vào git.
    /// </summary>
    public class GoogleAnalyticsOptions
    {
        public const string SectionName = "GoogleAnalytics";

        /// <summary>Mã tài sản (Property ID) GA4: một dãy số trong Quản trị > Chi tiết tài sản. Không phải mã G-... hay mã luồng.</summary>
        public string PropertyId { get; set; } = string.Empty;

        /// <summary>Nội dung file khóa JSON của service account (đã được thêm quyền "Người xem" vào tài sản GA4).</summary>
        public string ServiceAccountJson { get; set; } = string.Empty;

        /// <summary>Cách thay thế: nội dung file JSON mã hóa Base64 (tiện khi biến môi trường khó dán nhiều dòng).</summary>
        public string ServiceAccountJsonBase64 { get; set; } = string.Empty;

        /// <summary>Thời gian lưu tạm kết quả (phút) để tránh gọi Google liên tục.</summary>
        public int CacheMinutes { get; set; } = 5;
    }
}
