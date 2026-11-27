using System;
using System.Buffers.Binary;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Mimo.Application.Helper.Auth
{
    /// <summary>
    /// Mã đặt lại mật khẩu có chữ ký, không cần lưu trữ: base64url(userId + hạn) . base64url(HMAC).
    /// Chữ ký bao gồm hash mật khẩu hiện tại nên mã TỰ HẾT HIỆU LỰC ngay khi mật khẩu đổi (dùng một lần),
    /// và vẫn dùng được khi server khởi động lại.
    /// </summary>
    public static class PasswordResetToken
    {
        private const string Purpose = "mimo-password-reset-v1";
        private const int PayloadLength = 16 + 8;

        public static string Create(Guid userId, string passwordHash, DateTime expiresUtc, string secret)
        {
            var payload = new byte[PayloadLength];
            userId.ToByteArray().CopyTo(payload, 0);
            BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(16), new DateTimeOffset(expiresUtc, TimeSpan.Zero).ToUnixTimeSeconds());

            return $"{Encode(payload)}.{Encode(Sign(payload, passwordHash, secret))}";
        }

        /// <summary>Đọc userId và hạn từ mã (CHƯA xác thực chữ ký: phải gọi tiếp IsSignatureValid).</summary>
        public static bool TryReadPayload(string? token, out Guid userId, out DateTime expiresUtc)
        {
            userId = Guid.Empty;
            expiresUtc = DateTime.MinValue;

            if (!TrySplit(token, out var payload, out _)) return false;

            var seconds = BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(16));
            if (seconds < 0 || seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds()) return false;

            userId = new Guid(payload.Take(16).ToArray());
            expiresUtc = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
            return true;
        }

        public static bool IsSignatureValid(string? token, string passwordHash, string secret) =>
            TrySplit(token, out var payload, out var signature) &&
            CryptographicOperations.FixedTimeEquals(signature, Sign(payload, passwordHash, secret));

        private static byte[] Sign(byte[] payload, string passwordHash, string secret)
        {
            var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(Purpose));
            var data = payload.Concat(Encoding.UTF8.GetBytes(passwordHash ?? string.Empty)).ToArray();
            return HMACSHA256.HashData(key, data);
        }

        private static bool TrySplit(string? token, out byte[] payload, out byte[] signature)
        {
            payload = Array.Empty<byte>();
            signature = Array.Empty<byte>();

            var parts = (token ?? string.Empty).Trim().Split('.');
            if (parts.Length != 2 || parts[0].Length > 64 || parts[1].Length > 64) return false;

            try
            {
                payload = Decode(parts[0]);
                signature = Decode(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            return payload.Length == PayloadLength;
        }

        private static string Encode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Decode(string value)
        {
            var s = value.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }
    }
}
