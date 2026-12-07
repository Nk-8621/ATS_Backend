namespace Ats.Api.Logic.Abstractions
{
    /// <summary>Saves uploaded files on disk under FileStorage:RootPath/{folder}/{storedFileName}.</summary>
    public interface IFileStorageService
    {
        Task SaveAsync(string folder, string storedFileName, Stream content, CancellationToken ct);
        void Delete(string folder, string storedFileName);
    }
}
