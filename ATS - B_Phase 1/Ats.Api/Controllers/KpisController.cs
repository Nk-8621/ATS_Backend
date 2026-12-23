using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>Recruiter KPIs: monthly targets (HR Manager) against actuals.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class KpisController : ControllerBase
    {
        private readonly ILogger<KpisController> _log;
        private readonly IKpiService _kpiService;

        public KpisController(ILogger<KpisController> logger, IKpiService kpiService)
        {
            _log = logger;
            _kpiService = kpiService;
        }

        /// <summary>Targets and actuals for a month (yyyy-MM; default this month).</summary>
        [HttpGet("api/kpis")]
        [ProducesResponseType(typeof(List<RecruiterKpiDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetKpis([FromQuery] string? month, CancellationToken ct)
        {
            try { return Ok(await _kpiService.GetKpisAsync(month, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetKpis API", ex); }
        }

        /// <summary>Sets targets (HR Manager). A blank target removes it.</summary>
        [HttpPut("api/kpis/targets")]
        [ProducesResponseType(typeof(List<RecruiterKpiDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> SaveTargets([FromBody] SaveKpiTargetsRequest? request, CancellationToken ct)
        {
            try { return Ok(await _kpiService.SaveTargetsAsync(request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in SaveKpiTargets API", ex); }
        }
    }
}
