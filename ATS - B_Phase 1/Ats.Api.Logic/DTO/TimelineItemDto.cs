namespace Ats.Api.Logic.DTO
{
    /// <summary>One line of a requisition's activity timeline (requisition and JD changes, profiles added).</summary>
    public class TimelineItemDto
    {
        public string Area { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string ChangedByName { get; set; } = string.Empty;
        public DateTime ChangedOn { get; set; }
    }
}
