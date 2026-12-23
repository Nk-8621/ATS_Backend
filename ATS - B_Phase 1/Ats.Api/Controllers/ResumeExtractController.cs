using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    /// <summary>Reads candidate details from a resume for the Add candidate form (nothing is saved).</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class ResumeExtractController : ControllerBase
    {
        private const long MaxUploadRequestBytes = 1_048_576; // the file itself is limited to 500 KB in Logic
        private readonly ILogger<ResumeExtractController> _log;
        private readonly IResumeExtractService _service;

        public ResumeExtractController(ILogger<ResumeExtractController> logger, IResumeExtractService service)
        {
            _log = logger;
            _service = service;
        }

        /// <summary>Resume (PDF or DOCX, up to 500 KB; form field "file") → name, mobile, email, experience, CTC, notice, company, location, qualification.</summary>
        [HttpPost("api/resume-extract")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
        [ProducesResponseType(typeof(ResumeExtractDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Extract(IFormFile? file, CancellationToken ct)
        {
            try { return Ok(await _service.ExtractAsync(file, ct)); }
            catch (Exception ex) { return _log.CreateHttpException("Error in ResumeExtract API", ex); }
        }
    }
}
