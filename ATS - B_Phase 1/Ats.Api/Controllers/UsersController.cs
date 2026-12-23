using Ats.Api.AttributeFilters;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers
{
    [ApiController]
    public sealed class UsersController : ControllerBase
    {
        private readonly ILogger<UsersController> _log;
        private readonly IUserService _userService;
        private readonly IWebHostEnvironment _env;

        public UsersController(ILogger<UsersController> logger, IUserService userService, IWebHostEnvironment env)
        {
            _log = logger;
            _userService = userService;
            _env = env;
        }

        /// <summary>The signed-in user (name and role) for the page header and role-based tabs.</summary>
        [HttpGet("api/auth/me")]
        [AuthorizeUser]
        [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
        public IActionResult GetCurrentUser()
        {
            try
            {
                return Ok(_userService.GetCurrentUser());
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetCurrentUser API", ex);
            }
        }

        /// <summary>Active recruiters, for the HR Manager's recruiter dropdowns.</summary>
        [HttpGet("api/users/recruiters")]
        [AuthorizeUser]
        [ProducesResponseType(typeof(List<UserSummaryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetRecruiters(CancellationToken ct)
        {
            try
            {
                return Ok(await _userService.GetRecruitersAsync(ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetRecruiters API", ex);
            }
        }

        /// <summary>DEVELOPMENT ONLY: users for the "Sign in as" picker. Returns 404 in other environments.</summary>
        [HttpGet("api/dev/users")]
        [ProducesResponseType(typeof(List<UserSummaryDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetDevUsers(CancellationToken ct)
        {
            if (!_env.IsDevelopment())
            {
                return NotFound();
            }

            try
            {
                return Ok(await _userService.GetAllActiveUsersAsync(ct));
            }
            catch (Exception ex)
            {
                return _log.CreateHttpException("Error in GetDevUsers API", ex);
            }
        }
    }
}
