
using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    [ApiController]
    [AuthorizeUser]
    public sealed class CandidatesController : ControllerBase
    {
        private readonly ILogger<CandidatesController> _log;
        private readonly ICandidateService _candidateService;

        public CandidatesController(ILogger<CandidatesController> logger, ICandidateService candidateService)
        {
            _log = logger;
            _candidateService = candidateService;
        }

        [HttpGet("api/candidates")]
        [ProducesResponseType(typeof(List<CandidateListItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCandidates([FromQuery] int? requisitionId, [FromQuery] int? recruiterUserId, CancellationToken ct)
        {
            try { return Ok(await _candidateService.GetCandidatesAsync(requisitionId, recruiterUserId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetCandidates API", ex); }
        }

        [HttpGet("api/candidates/{applicationId:int}")]
        [ProducesResponseType(typeof(CandidateDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetCandidate(int applicationId, CancellationToken ct)
        {
            try { return Ok(await _candidateService.GetCandidateAsync(applicationId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetCandidate API", ex); }
        }

        [HttpGet("api/candidates/{applicationId:int}/track")]
        [ProducesResponseType(typeof(List<TrackEventDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTrack(int applicationId, CancellationToken ct)
        {
            try { return Ok(await _candidateService.GetTrackAsync(applicationId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetCandidateTrack API", ex); }
        }

        [HttpPost("api/applications/{applicationId:int}/keka-pushed")]
        [ProducesResponseType(typeof(CandidateListItemDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MarkKekaPushed(int applicationId, CancellationToken ct)
        {
            try { return Ok(await _candidateService.MarkKekaPushedAsync(applicationId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in MarkKekaPushed API", ex); }
        }

        [HttpDelete("api/candidates/{applicationId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteCandidate(int applicationId, CancellationToken ct)
        {
            try
            {
                await _candidateService.DeleteCandidateAsync(applicationId, ct);
                return NoContent();
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in DeleteCandidate API", ex);
            }
        }
    }
}
