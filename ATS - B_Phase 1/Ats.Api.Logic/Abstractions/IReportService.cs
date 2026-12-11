using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IReportService
    {
        Task<DashboardDto> GetDashboardAsync(int? recruiterUserId, CancellationToken ct);
        Task<NavCountsDto> GetNavCountsAsync(CancellationToken ct);
        Task<ReportDto> GetReportAsync(DateOnly? from, DateOnly? to, int? recruiterUserId, CancellationToken ct);
    }
}
