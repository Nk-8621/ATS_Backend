using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace Ats.Api.Controllers
{
    /// <summary>Job descriptions: list with JD status, view, create/update, attach the JD file.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class JobDescriptionsController : ControllerBase
    {
        private readonly ILogger<JobDescriptionsController> _log;
        private readonly IJobDescriptionService _jobDescriptionService;

        public JobDescriptionsController(ILogger<JobDescriptionsController> logger, IJobDescriptionService jobDescriptionService)
        {
            _log = logger;
            _jobDescriptionService = jobDescriptionService;
        }

        /// <summary>Requisitions the user can see, with whether a JD and a JD file exist.</summary>
        [HttpGet("api/job-descriptions")]
        [ProducesResponseType(typeof(List<JdListItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetJobDescriptionList(CancellationToken ct)
        {
            try
            {
                return Ok(await _jobDescriptionService.GetJobDescriptionListAsync(ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetJobDescriptionList API", ex);
            }
        }

        /// <summary>"Add new": creates the requisition (REQ-10x with the role name) and its JD in one save.</summary>
        [HttpPost("api/job-descriptions")]
        [ProducesResponseType(typeof(JobDescriptionDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> CreateRequisitionWithJobDescription([FromBody] CreateJobDescriptionRequest? request, CancellationToken ct)
        {
            try
            {
                var created = await _jobDescriptionService.CreateRequisitionWithJobDescriptionAsync(request, ct);
                return StatusCode(StatusCodes.Status201Created, created);
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in CreateRequisitionWithJobDescription API", ex);
            }
        }

        /// <summary>The JD of one requisition. JD fields are null when no JD exists yet.</summary>
        [HttpGet("api/requisitions/{requisitionId:int}/job-description")]
        [ProducesResponseType(typeof(JobDescriptionDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetJobDescription(int requisitionId, CancellationToken ct)
        {
            try
            {
                return Ok(await _jobDescriptionService.GetJobDescriptionAsync(requisitionId, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetJobDescription API", ex);
            }
        }

        /// <summary>Creates or updates the JD (and the requisition's hire type / client name).</summary>
        [HttpPut("api/requisitions/{requisitionId:int}/job-description")]
        [ProducesResponseType(typeof(JobDescriptionDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SaveJobDescription(int requisitionId, [FromBody] SaveJobDescriptionRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _jobDescriptionService.SaveJobDescriptionAsync(requisitionId, request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in SaveJobDescription API", ex);
            }
        }

        /// <summary>Attaches the JD file (PDF, DOC or DOCX, up to 500 KB; form field "file"). Replaces any earlier file.</summary>
        [HttpPost("api/requisitions/{requisitionId:int}/job-description/file")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(1_048_576)]
        [RequestFormLimits(MultipartBodyLengthLimit = 1_048_576)]
        [ProducesResponseType(typeof(JdFileDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadJdFile(int requisitionId, IFormFile? file, CancellationToken ct)
        {
            try
            {
                return Ok(await _jobDescriptionService.UploadJdFileAsync(requisitionId, file, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UploadJdFile API", ex);
            }
        }

        /// <summary>The requisition's JD file (opens in the browser; keeps the original file name).</summary>
        [HttpGet("api/requisitions/{requisitionId:int}/job-description/file")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetJdFile(int requisitionId, CancellationToken ct)
        {
            try
            {
                var file = await _jobDescriptionService.GetJdFileAsync(requisitionId, ct);
                var disposition = new ContentDispositionHeaderValue("inline");
                disposition.SetHttpFileName(file.FileName);
                Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
                return PhysicalFile(file.FullPath, file.ContentType);
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetJdFile API", ex);
            }
        }

        /// <summary>JD file (PDF or DOCX, up to 500 KB; form field "file") → Key skills and Roles &amp; responsibilities. Nothing is saved.</summary>
        [HttpPost("api/job-descriptions/extract")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(1_048_576)]
        [RequestFormLimits(MultipartBodyLengthLimit = 1_048_576)]
        [ProducesResponseType(typeof(JdExtractDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Extract(IFormFile? file, CancellationToken ct)
        {
            try
            {
                return Ok(await _jobDescriptionService.ExtractAsync(file, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in ExtractJd API", ex);
            }
        }
    }
}
