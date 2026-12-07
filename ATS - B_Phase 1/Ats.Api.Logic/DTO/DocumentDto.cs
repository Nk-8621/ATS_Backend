namespace Ats.Api.Logic.DTO
{
    /// <summary>An attached file (resume, PAN copy).</summary>
    public class DocumentDto
    {
        public int DocumentId { get; set; }
        public string FileName { get; set; } = string.Empty;
    }
}
