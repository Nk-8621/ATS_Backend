namespace Ats.Api.Logic.DTO
{
    /// <summary>User shape returned to the frontend.</summary>
    public class UserSummaryDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }
}
