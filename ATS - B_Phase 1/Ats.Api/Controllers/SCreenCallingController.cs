using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
 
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
            var result = await _screnning.GetScrenningDetailsAsync(
                requisitionId,
                recruiterUserId,
                ct);

            return Ok(result);
        }

      
        [HttpPut]
        public async Task<IActionResult> UpdateScreening(
            [FromBody] UpdateScreeningRequestDto request,
            CancellationToken ct)
        {
            var result = await _screnning.UpdateScrenningAsync(
                request,
                ct);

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
