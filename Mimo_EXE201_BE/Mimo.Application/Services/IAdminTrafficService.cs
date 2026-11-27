using System.Threading;
using System.Threading.Tasks;
using Mimo.Application.DTOs.Admin;

namespace Mimo.Application.Services
{
    /// <summary>Số liệu lưu lượng truy cập từ Google Analytics 4 cho trang Admin.</summary>
    public interface IAdminTrafficService
    {
        Task<AdminTrafficOverviewDto> GetOverviewAsync(int days, CancellationToken cancellationToken = default);
    }
}
