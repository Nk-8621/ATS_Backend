namespace Ats.Api.Logic.DTO
{
    /// <summary>A stored file ready to send back (resume or PAN copy to view).</summary>
    public class StoredFileDto
    {
        public string FullPath { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
        public string FileName { get; set; } = string.Empty;
    }
}
