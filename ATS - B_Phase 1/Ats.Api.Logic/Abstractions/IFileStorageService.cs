namespace Ats.Api.Logic.Abstractions
{
    /// <summary>Saves uploaded files on disk under FileStorage:RootPath/{folder}/{storedFileName}.</summary>
    public interface IFileStorageService
    {
        Task SaveAsync(string folder, string storedFileName, Stream content, CancellationToken ct);
        void Delete(string folder, string storedFileName);

        /// <summary>Full path of a stored file on the server (for the scoring app, which runs on the same server).</summary>
        string GetFullPath(string folder, string storedFileName);
    }
}
