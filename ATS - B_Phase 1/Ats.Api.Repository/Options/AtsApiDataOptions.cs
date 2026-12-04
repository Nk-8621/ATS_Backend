namespace Ats.Api.Repository.Options
{
    public class AtsApiDataOptions
    {
        public const string SectionName = "AtsApiDataOptions";

        /// <summary>Optional. When empty, ConnectionStrings:Ats is used.</summary>
        public string? ConnectionString { get; set; }
    }
}
