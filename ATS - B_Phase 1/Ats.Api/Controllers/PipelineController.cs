using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>Interview Pipeline: shortlisted candidates, stage changes (single or bulk), interview rounds.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class PipelineController : ControllerBase
    {
        private readonly ILogger<PipelineController> _log;
        private readonly IPipelineService _pipelineService;

        public PipelineController(ILogger<PipelineController> logger, IPipelineService pipelineService)
        {
            _log = logger;
            _pipelineService = pipelineService;
        }

        /// <summary>Shortlisted candidates. Optional filters: requisitionId; recruiterUserId (HR Manager only).</summary>
        [HttpGet("api/pipeline")]
        [ProducesResponseType(typeof(List<PipelineItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPipeline([FromQuery] int? requisitionId, [FromQuery] int? recruiterUserId, CancellationToken ct)
        {
            try
            {
                return Ok(await _pipelineService.GetPipelineAsync(requisitionId, recruiterUserId, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetPipeline API", ex);
            }
        }

        /// <summary>Stages for the dropdown, in order.</summary>
        [HttpGet("api/pipeline-stages")]
        [ProducesResponseType(typeof(List<PipelineStageDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetStages(CancellationToken ct)
        {
            try
            {
                return Ok(await _pipelineService.GetStagesAsync(ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetStages API", ex);
            }
        }

        /// <summary>Sets the stage of one or more candidates: { applicationIds: [..], stageId }. Returns the updated rows.</summary>
        [HttpPatch("api/pipeline/stage")]
        [ProducesResponseType(typeof(List<PipelineItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStage([FromBody] UpdatePipelineStageRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _pipelineService.UpdateStageAsync(request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UpdateStage API", ex);
            }
        }

        /// <summary>Sends the profile to the client after internal Round 1 or Round 2: { clientName }. Returns the updated row.</summary>
        [HttpPost("api/pipeline/{applicationId:int}/submit-to-client")]
        [ProducesResponseType(typeof(PipelineItemDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SubmitToClient(int applicationId, [FromBody] SubmitToClientRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _pipelineService.SubmitToClientAsync(applicationId, request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in SubmitToClient API", ex);
            }
        }

        /// <summary>Saves the date/time and feedback of an interview round (stageId 4 = Round 1, 5 = Round 2, 6 = HR Round).</summary>
        [HttpPut("api/pipeline/{applicationId:int}/interviews/{stageId:int}")]
        [ProducesResponseType(typeof(PipelineItemDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SaveInterview(int applicationId, int stageId, [FromBody] SaveInterviewRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _pipelineService.SaveInterviewAsync(applicationId, stageId, request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in SaveInterview API", ex);
            }
        }
    }
}
