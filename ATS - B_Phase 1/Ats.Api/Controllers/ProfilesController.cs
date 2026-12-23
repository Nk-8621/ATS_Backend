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
    /// <summary>Candidate profiles on a requisition: list, add, edit, attach resume and PAN copy.</summary>
    [ApiController]
    [AuthorizeUser]
    public sealed class ProfilesController : ControllerBase
    {
        private const long MaxUploadRequestBytes = 1_048_576; // the file itself is limited to 500 KB in Logic

        private readonly ILogger<ProfilesController> _log;
        private readonly IProfileService _profileService;

        public ProfilesController(ILogger<ProfilesController> logger, IProfileService profileService)
        {
            _log = logger;
            _profileService = profileService;
        }

        /// <summary>Profiles on a requisition, newest first, with their resume and PAN file names.</summary>
        [HttpGet("api/requisitions/{requisitionId:int}/profiles")]
        [ProducesResponseType(typeof(List<ProfileDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetProfiles(int requisitionId, CancellationToken ct)
        {
            try
            {
                return Ok(await _profileService.GetProfilesAsync(requisitionId, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetProfiles API", ex);
            }
        }

        /// <summary>Sources for the "Source" dropdown (Manual upload, Naukri, LinkedIn...).</summary>
        [HttpGet("api/candidate-sources")]
        [ProducesResponseType(typeof(List<CandidateSourceDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCandidateSources(CancellationToken ct)
        {
            try
            {
                return Ok(await _profileService.GetSourcesAsync(ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetCandidateSources API", ex);
            }
        }

        /// <summary>Adds a new candidate profile to the requisition. A mobile or email that already exists is blocked.</summary>
        [HttpPost("api/requisitions/{requisitionId:int}/profiles")]
        [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddProfile(int requisitionId, [FromBody] SaveProfileRequest? request, CancellationToken ct)
        {
            try
            {
                var created = await _profileService.AddProfileAsync(requisitionId, request, ct);
                return StatusCode(StatusCodes.Status201Created, created);
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in AddProfile API", ex);
            }
        }

        /// <summary>Updates a candidate's details.</summary>
        [HttpPut("api/requisitions/{requisitionId:int}/profiles/{candidateId:int}")]
        [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateProfile(int requisitionId, int candidateId, [FromBody] SaveProfileRequest? request, CancellationToken ct)
        {
            try
            {
                return Ok(await _profileService.UpdateProfileAsync(requisitionId, candidateId, request, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UpdateProfile API", ex);
            }
        }

        /// <summary>The attached resume, sent inline so the browser can show it.</summary>
        [HttpGet("api/requisitions/{requisitionId:int}/profiles/{candidateId:int}/resume")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetResume(int requisitionId, int candidateId, CancellationToken ct)
        {
            try
            {
                return Inline(await _profileService.GetResumeFileAsync(requisitionId, candidateId, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetResume API", ex);
            }
        }

        /// <summary>The attached PAN copy, sent inline so the browser can show it.</summary>
        [HttpGet("api/requisitions/{requisitionId:int}/profiles/{candidateId:int}/pan")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPan(int requisitionId, int candidateId, CancellationToken ct)
        {
            try
            {
                return Inline(await _profileService.GetPanFileAsync(requisitionId, candidateId, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetPan API", ex);
            }
        }

        /// <summary>Attaches the resume (PDF, DOC or DOCX, up to 500 KB; form field "file"). Replaces any earlier resume.</summary>
        [HttpPost("api/requisitions/{requisitionId:int}/profiles/{candidateId:int}/resume")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
        [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadResume(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct)
        {
            try
            {
                return Ok(await _profileService.UploadResumeAsync(requisitionId, candidateId, file, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UploadResume API", ex);
            }
        }

        /// <summary>Attaches the PAN copy (PDF, JPG or PNG, up to 500 KB; form field "file"). Replaces any earlier copy.</summary>
        [HttpPost("api/requisitions/{requisitionId:int}/profiles/{candidateId:int}/pan")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadRequestBytes)]
        [ProducesResponseType(typeof(DocumentDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UploadPan(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct)
        {
            try
            {
                return Ok(await _profileService.UploadPanAsync(requisitionId, candidateId, file, ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UploadPan API", ex);
            }
        }

        /// <summary>Sends a stored file with "inline" so PDFs and images open in the browser; keeps the original file name.</summary>
        private IActionResult Inline(StoredFileDto file)
        {
            var disposition = new ContentDispositionHeaderValue("inline");
            disposition.SetHttpFileName(file.FileName);
            Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
            Response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
            return PhysicalFile(file.FullPath, file.ContentType);
        }
    }
}
