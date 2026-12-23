using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    // The URL stays /api/SCreenCalling so the frontend and test scripts keep working after the class rename.
    [Route("api/SCreenCalling")]
    [ApiController]
    [AuthorizeUser]
    public sealed class ScreeningCallingController : ControllerBase
    {
        private readonly IScreeningCallingService _screeningService;
        private readonly ILogger<ScreeningCallingController> _log;

        public ScreeningCallingController(IScreeningCallingService screeningService, ILogger<ScreeningCallingController> log)
        {
            _screeningService = screeningService;
            _log = log;
        }

        [HttpGet]
        public async Task<IActionResult> GetScreeningDetails(
            [FromQuery] int? requisitionId,
            [FromQuery] int? recruiterUserId,
            CancellationToken ct)
        {
            try
            {
                var result = await _screeningService.GetScreeningDetailsAsync(
                    requisitionId,
                    recruiterUserId,
                    ct);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetScreeningDetails API", ex);
            }
        }

      
        [HttpPut]
        public async Task<IActionResult> UpdateScreening(
            [FromBody] UpdateScreeningRequestDto request,
            CancellationToken ct)
        {
            bool result;
            try
            {
                result = await _screeningService.UpdateScreeningAsync(
                    request,
                    ct);
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in UpdateScreening API", ex);
            }

            if (!result)
            {
                return BadRequest(new
                {
                    message = "Unable to update screening details."
                });
            }

            _log.LogInformation(
                "Screening details updated successfully for ApplicationId {ApplicationId}",
                request.ApplicationId);

            return Ok(new
            {
                message = "Screening details updated successfully."
            });
        }
    }
}
