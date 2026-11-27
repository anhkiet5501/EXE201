namespace Mimo.Application.Helper.Auth
{
    /// <summary>Cấu hình luồng "Quên mật khẩu".</summary>
    public class PasswordResetOptions
    {
        public const string SectionName = "PasswordReset";

        /// <summary>Địa chỉ web (không có dấu / ở cuối) dùng để tạo liên kết đặt lại mật khẩu trong email.</summary>
        public string FrontendBaseUrl { get; set; } = string.Empty;

        /// <summary>Khóa ký mã đặt lại. Để trống thì dùng khóa dẫn xuất từ Jwt:Secret.</summary>
        public string TokenSecret { get; set; } = string.Empty;

        public int LifetimeMinutes { get; set; } = 30;
    }
}
