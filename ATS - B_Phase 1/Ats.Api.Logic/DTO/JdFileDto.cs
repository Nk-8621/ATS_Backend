namespace Ats.Api.Logic.DTO
{
    /// <summary>The JD file attached to a requisition.</summary>
    public class JdFileDto
    {
        public int DocumentId { get; set; }
        public string FileName { get; set; } = string.Empty;
    }
}
