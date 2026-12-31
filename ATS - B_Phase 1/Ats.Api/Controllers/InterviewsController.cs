using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>Interview Management: list, details, scheduling with a panel, reschedule, cancel / no-show, scorecards.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class InterviewsController : ControllerBase
    {
        private readonly ILogger<InterviewsController> _log;
        private readonly IInterviewService _interviewService;

        public InterviewsController(ILogger<InterviewsController> logger, IInterviewService interviewService)
        {
            _log = logger;
            _interviewService = interviewService;
        }

        /// <summary>Interviews of the user's candidates (also cancelled / no-show). Optional from / to (India time); recruiterUserId (HR Manager); applicationId (one candidate).</summary>
        [HttpGet("api/interviews")]
        [ProducesResponseType(typeof(List<InterviewListItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetInterviews([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? recruiterUserId, [FromQuery] int? applicationId, CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetInterviewsAsync(from, to, recruiterUserId, applicationId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetInterviews API", ex); }
        }

        [HttpGet("api/interviews/{interviewId:int}")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetInterview(int interviewId, CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetInterviewAsync(interviewId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetInterview API", ex); }
        }

        /// <summary>Candidates who can be scheduled for their next round.</summary>
        [HttpGet("api/interviews/schedulable")]
        [ProducesResponseType(typeof(List<SchedulableCandidateDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetSchedulable(CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetSchedulableAsync(ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetSchedulable API", ex); }
        }

        /// <summary>Interview panel members with their load and pending feedback.</summary>
        [HttpGet("api/interview-panel")]
        [ProducesResponseType(typeof(List<InterviewerDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPanel(CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetPanelAsync(ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetPanel API", ex); }
        }

        /// <summary>Adds an interview panel member (name required; title, department, email optional; email unique).</summary>
        [HttpPost("api/interview-panel")]
        [ProducesResponseType(typeof(InterviewerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AddPanelMember([FromBody] AddPanelMemberDto? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.AddPanelMemberAsync(request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in AddPanelMember API", ex); }
        }

        /// <summary>Removes a panel member from the panel (soft delete: kept on their past and booked interviews).</summary>
        [HttpDelete("api/interview-panel/{interviewerId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeletePanelMember(int interviewerId, CancellationToken ct)
        {
            try
            {
                await _interviewService.DeletePanelMemberAsync(interviewerId, ct);
                return NoContent();
            }
            catch (Exception ex) { return _log.CreateHttpException("Error in DeletePanelMember API", ex); }
        }

        /// <summary>Active interviews on a day (yyyy-MM-dd), for clash checks while scheduling.</summary>
        [HttpGet("api/interviews/busy")]
        [ProducesResponseType(typeof(List<BusySlotDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBusy([FromQuery] DateOnly date, CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetBusySlotsAsync(date, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetBusy API", ex); }
        }

        /// <summary>What the scorecard rates for a round type and candidate (JD skills for technical rounds).</summary>
        [HttpGet("api/interviews/criteria")]
        [ProducesResponseType(typeof(List<CriterionDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCriteria([FromQuery] string roundType, [FromQuery] int applicationId, CancellationToken ct)
        {
            try { return Ok(await _interviewService.GetCriteriaAsync(roundType, applicationId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in GetCriteria API", ex); }
        }

        [HttpPost("api/interviews")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Schedule([FromBody] SaveInterviewDetailsRequest? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.ScheduleAsync(request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in ScheduleInterview API", ex); }
        }

        [HttpPut("api/interviews/{interviewId:int}")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(int interviewId, [FromBody] SaveInterviewDetailsRequest? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.UpdateAsync(interviewId, request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in UpdateInterview API", ex); }
        }

        [HttpPost("api/interviews/{interviewId:int}/reschedule")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Reschedule(int interviewId, [FromBody] RescheduleInterviewRequest? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.RescheduleAsync(interviewId, request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in RescheduleInterview API", ex); }
        }

        /// <summary>Cancel, or mark as no-show (noShow = true, only after the start time).</summary>
        [HttpPost("api/interviews/{interviewId:int}/cancel")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Cancel(int interviewId, [FromBody] CancelInterviewRequest? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.CancelAsync(interviewId, request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in CancelInterview API", ex); }
        }

        /// <summary>Record that the interview took place (after its start time); feedback can then be added.</summary>
        [HttpPost("api/interviews/{interviewId:int}/held")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> MarkHeld(int interviewId, CancellationToken ct)
        {
            try { return Ok(await _interviewService.MarkHeldAsync(interviewId, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in MarkInterviewHeld API", ex); }
        }

        /// <summary>Save one panel member's scorecard (Phase 1: recorded by the recruiter).</summary>
        [HttpPut("api/interviews/{interviewId:int}/scorecards/{interviewerId:int}")]
        [ProducesResponseType(typeof(InterviewDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> SaveScorecard(int interviewId, int interviewerId, [FromBody] SaveScorecardRequest? request, CancellationToken ct)
        {
            try { return Ok(await _interviewService.SaveScorecardAsync(interviewId, interviewerId, request, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in SaveScorecard API", ex); }
        }
    }
}
