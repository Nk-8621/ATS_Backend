using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>Dashboard and reports.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class ReportsController : ControllerBase
    {
        private readonly ILogger<ReportsController> _log;
        private readonly IReportService _reportService;

        public ReportsController(ILogger<ReportsController> logger, IReportService reportService)
        {
            _log = logger;
            _reportService = reportService;
        }

        [HttpGet("api/dashboard")]
        [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDashboard([FromQuery] int? recruiterUserId, CancellationToken ct)
        {
            try { return Ok(await _reportService.GetDashboardAsync(recruiterUserId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetDashboard API", ex); }
        }

        /// <summary>Counts for the left menu.</summary>
        [HttpGet("api/nav-counts")]
        [ProducesResponseType(typeof(NavCountsDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetNavCounts(CancellationToken ct)
        {
            try { return Ok(await _reportService.GetNavCountsAsync(ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetNavCounts API", ex); }
        }

        /// <summary>Profiles added from..to (default the last 30 days) and how far they got.</summary>
        [HttpGet("api/reports")]
        [ProducesResponseType(typeof(ReportDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetReport([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? recruiterUserId, CancellationToken ct)
        {
            try
            {
                // A date that cannot be read (e.g. "notadate") is refused instead of silently using the default period.
                var badDates = new[] { "from", "to" }
                    .Where(k => ModelState.TryGetValue(k, out var entry) && entry.Errors.Count > 0)
                    .ToDictionary(k => k, k => new[] { "Enter a valid date (yyyy-mm-dd)." });
                if (badDates.Count > 0) throw new ValidationFailedException(badDates);
                return Ok(await _reportService.GetReportAsync(from, to, recruiterUserId, ct));
            }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetReport API", ex); }
        }
    }
}
