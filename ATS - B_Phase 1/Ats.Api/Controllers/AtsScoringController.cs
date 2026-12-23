using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>
    /// For the Data Science scoring app only (X-Api-Key header, no user sign-in).
    /// Every ~2 minutes: GET pending → score each resume against the JD → POST result (or failed) per RequestId.
    /// </summary>
    [ApiController]
    [ScoringApiKey]
    public sealed class AtsScoringController : ControllerBase
    {
        private readonly ILogger<AtsScoringController> _log;
        private readonly IAtsScoreService _atsScoreService;

        public AtsScoringController(ILogger<AtsScoringController> logger, IAtsScoreService atsScoreService)
        {
            _log = logger;
            _atsScoreService = atsScoreService;
        }

        /// <summary>Takes up to "take" (default 20, max 50) waiting requests and marks them Processing. Empty list = nothing to do.</summary>
        [HttpGet("api/ats-scoring/pending")]
        [ProducesResponseType(typeof(List<AtsScoringWorkItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetPending([FromQuery] int? take, CancellationToken ct)
        {
            try
            {
                return Ok(await _atsScoreService.ClaimPendingAsync(take, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetPendingAtsScores API", ex);
            }
        }

        /// <summary>Saves the result: { "score": 82.5, "matchedSkills": ["SAP HCM", "Payroll"] }.</summary>
        [HttpPost("api/ats-scoring/{requestId:int}/result")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SaveResult(int requestId, [FromBody] AtsScoreResultRequest? request, CancellationToken ct)
        {
            try
            {
                await _atsScoreService.SaveResultAsync(requestId, request, ct);
                return NoContent();
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in SaveAtsScoreResult API", ex);
            }
        }

        /// <summary>Marks the request as failed: { "reason": "Resume file could not be read" }.</summary>
        [HttpPost("api/ats-scoring/{requestId:int}/failed")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SaveFailure(int requestId, [FromBody] AtsScoreFailedRequest? request, CancellationToken ct)
        {
            try
            {
                await _atsScoreService.SaveFailureAsync(requestId, request, ct);
                return NoContent();
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in SaveAtsScoreFailure API", ex);
            }
        }
    }
}
