namespace Ats.Api.Logic.DTO
{
    /// <summary>POST /api/interview-panel: a new interview panel member (interviewer).</summary>
    public class AddPanelMemberDto
    {
        public string? FullName { get; set; }
        public string? Title { get; set; }
        public string? Department { get; set; }
        public string? Email { get; set; }
    }
}
