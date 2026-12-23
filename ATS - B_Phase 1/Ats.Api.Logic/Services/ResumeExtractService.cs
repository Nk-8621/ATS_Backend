using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Add candidate → "Extract details": reads the chosen resume (PDF or DOCX, same checks as a resume upload)
    /// and returns the details it can find. Nothing is saved; the resume is uploaded with the profile as before.
    /// </summary>
    public sealed class ResumeExtractService : IResumeExtractService
    {
        private readonly ILogger<ResumeExtractService> _log;

        public ResumeExtractService(ILogger<ResumeExtractService> log)
        {
            _log = log;
        }

        public async Task<ResumeExtractDto> ExtractAsync(IFormFile? file, CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            var valid = await UploadedFileValidator.ValidateAsync(file, FileRules.ResumeContentTypes, "file", ct);
            if (valid.Extension == ".doc")
            {
                throw UploadedFileValidator.Error("file", "Details can be read from PDF or DOCX resumes. Save this .doc as PDF or DOCX, or fill the details by hand.");
            }

            string text;
            try
            {
                await using var input = file!.OpenReadStream();
                using var copy = new MemoryStream();
                await input.CopyToAsync(copy, ct);
                copy.Position = 0;
                text = ResumeTextReader.Read(copy, valid.Extension);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogWarning(ex, "Resume text could not be read ({File})", valid.OriginalFileName);
                throw UploadedFileValidator.Error("file", "The resume could not be read (it may be password-protected or damaged). Fill the details by hand.");
            }

            return ResumeParser.Parse(text);
        }
    }
}
