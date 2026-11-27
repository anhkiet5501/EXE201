using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Mimo.Application.DTOs.Admin;
using Mimo.Application.Middlewares;
using Mimo.Application.ResponseCode;
using Mimo.Application.Services;
using static Mimo.DomainLayer.Enum.GeneralEnum;

namespace Mimo.API.Controllers
{
    /// <summary>
    /// Thống kê lưu lượng truy cập từ Google Analytics 4 (chỉ Admin). Dữ liệu tổng hợp, không có thông tin cá nhân.
    /// </summary>
    [ApiController]
    [RequireRoles(UserRoleEnum.Admin)]
    [Produces("application/json")]
    public class AdminTrafficController : ControllerBase
    {
        private readonly IAdminTrafficService _trafficService;

        public AdminTrafficController(IAdminTrafficService trafficService)
        {
            _trafficService = trafficService;
        }

        /// <summary>Tổng quan truy cập: người dùng, phiên, lượt xem trang, đăng nhập/đăng xuất theo ngày, trang xem nhiều, thanh toán.</summary>
        [HttpGet("api/v1/admin/traffic/overview")]
        [ProducesResponseType(typeof(AdminTrafficOverviewDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> GetOverview([FromQuery] int days = 7, CancellationToken cancellationToken = default)
        {
            var result = await _trafficService.GetOverviewAsync(days, cancellationToken);
            return SuccessResp.Ok(result);
        }
    }
}
