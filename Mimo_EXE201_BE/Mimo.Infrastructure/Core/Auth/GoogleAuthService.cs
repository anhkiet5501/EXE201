using System.Threading.Tasks;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Mimo.Application.Services;
using Mimo.DomainLayer.Exceptions;

namespace Mimo.Infrastructure.Core.Auth
{
    public class GoogleAuthService : IGoogleAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<GoogleAuthService> _logger;

        public GoogleAuthService(IConfiguration configuration, ILogger<GoogleAuthService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<GoogleUserInfo> ValidateTokenAsync(string idToken)
        {
            if (string.IsNullOrWhiteSpace(idToken))
            {
                throw new BadRequestException("Google ID Token không được để trống.");
            }

            // Bắt buộc có Client ID: nếu không kiểm tra audience thì token Google của BẤT KỲ ứng dụng nào cũng được chấp nhận
            var clientId = _configuration["GoogleAuth:ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
            {
                _logger.LogError("Thiếu cấu hình GoogleAuth:ClientId (biến môi trường GoogleAuth__ClientId).");
                throw new ServiceUnavailableException("Đăng nhập bằng Google chưa được cấu hình trên hệ thống.");
            }

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    idToken,
                    new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { clientId } });
            }
            catch (InvalidJwtException ex)
            {
                _logger.LogWarning(ex, "Xác thực Google ID Token thất bại: {Message}", ex.Message);
                throw new UnauthorizedException("Google ID Token không hợp lệ hoặc đã hết hạn.");
            }

            if (!payload.EmailVerified || string.IsNullOrWhiteSpace(payload.Email))
            {
                throw new UnauthorizedException("Email của tài khoản Google chưa được xác minh.");
            }

            return new GoogleUserInfo
            {
                Email = payload.Email,
                Name = payload.Name ?? payload.Email.Split('@')[0],
                Picture = payload.Picture,
                Subject = payload.Subject
            };
        }
    }
}
