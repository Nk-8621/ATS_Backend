using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>"Generate ATS score" for recruiters and the HR Manager. Scores are shown with each profile.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class AtsScoresController : ControllerBase
    {
        private readonly ILogger<AtsScoresController> _log;
        private readonly IAtsScoreService _atsScoreService;

        public AtsScoresController(ILogger<AtsScoresController> logger, IAtsScoreService atsScoreService)
        {
            _log = logger;
            _atsScoreService = atsScoreService;
        }

        /// <summary>
        /// Queues one or more candidates for scoring: { "applicationIds": [12, 15] }.
        /// Candidates already being scored, without a resume, or on a requisition without a JD are skipped with the reason.
        /// </summary>
        [HttpPost("api/ats-scores/generate")]
        [ProducesResponseType(typeof(GenerateAtsScoresResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Generate([FromBody] GenerateAtsScoresRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _atsScoreService.GenerateAsync(request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GenerateAtsScores API", ex);
            }
        }
    }
}
