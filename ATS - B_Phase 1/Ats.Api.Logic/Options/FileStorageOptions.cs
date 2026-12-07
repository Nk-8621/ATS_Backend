namespace Ats.Api.Logic.Options
{
    public class FileStorageOptions
    {
        public const string SectionName = "FileStorage";

        /// <summary>Folder for uploaded files. Relative paths are under the API's folder. Default: App_Data/Uploads.</summary>
        public string RootPath { get; set; } = Path.Combine("App_Data", "Uploads");
    }
}
