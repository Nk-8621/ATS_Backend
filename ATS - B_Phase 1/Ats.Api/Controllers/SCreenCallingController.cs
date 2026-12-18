using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AuthorizeUser]
    public class SCreenCallingController : ControllerBase
    {
        private readonly IScrenningCalling _screnning;
        private readonly ILogger<SCreenCallingController> _log;

        public SCreenCallingController(IScrenningCalling screnning, ILogger<SCreenCallingController> log)
        {
            _screnning = screnning;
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
                var result = await _screnning.GetScrenningDetailsAsync(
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
                result = await _screnning.UpdateScrenningAsync(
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
