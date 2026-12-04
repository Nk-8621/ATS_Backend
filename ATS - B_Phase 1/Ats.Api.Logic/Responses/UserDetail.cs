using Ats.Api.Logic.Common.Constants;

namespace Ats.Api.Logic.Responses
{
    /// <summary>The signed-in user for the current request (set by the sign-in middleware).</summary>
    public class UserDetail
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string RoleCode { get; set; } = string.Empty;

        public bool IsHrManager => RoleCode == RoleCodes.HrManager;
        public bool IsRecruiter => RoleCode == RoleCodes.Recruiter;
    }
}
