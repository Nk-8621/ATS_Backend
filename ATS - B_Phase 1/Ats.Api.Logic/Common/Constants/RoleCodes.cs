namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>Role codes as stored in dbo.Roles.</summary>
    public static class RoleCodes
    {
        public const string Recruiter = "RECRUITER";
        public const string HrManager = "HR_MANAGER";

        public static string ToDisplayName(string roleCode) => roleCode == HrManager ? "HR Manager" : "Recruiter";
    }
}
