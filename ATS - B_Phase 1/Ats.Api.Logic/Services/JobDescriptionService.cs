using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Business rules for job descriptions (screen S7):
    /// - One JD per requisition. Recruiters see and edit only their own requisitions' JDs; the HR Manager all.
    /// - Key skills or responsibilities is required. Client name is required for a Client hire and cleared for Internal.
    /// - Hire type and client name are stored on the requisition.
    /// - The JD file (PDF, DOC, DOCX, up to 500 KB) can be attached after the JD is saved. A new file replaces the old one.
    /// - Every create/update writes an AuditLog row.
    /// </summary>
    public class JobDescriptionService : IJobDescriptionService
    {
        private readonly IApplicationDbContext _context;
        private readonly IFileStorageService _fileStorage;
        private readonly ILogger<JobDescriptionService> _log;
        private readonly IMapper _mapper;

        public JobDescriptionService(
            IApplicationDbContext context,
            IFileStorageService fileStorage,
            ILogger<JobDescriptionService> log,
            IMapper mapper)
        {
            _context = context;
            _fileStorage = fileStorage;
            _log = log;
            _mapper = mapper;
        }

        public async Task<List<JdListItemDto>> GetJobDescriptionListAsync(CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var requisitions = await _context.Requisitions
                .VisibleTo(me)
                .Include(r => r.Recruiter)
                .Include(r => r.JobDescription!)
                    .ThenInclude(j => j.JdDocument)
                .OrderByDescending(r => r.RequisitionId)
                .ToListAsync(ct);

            return _mapper.Map<List<JdListItemDto>>(requisitions);
        }

        public async Task<JobDescriptionDto> GetJobDescriptionAsync(int requisitionId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var requisition = await _context.Requisitions
                .VisibleTo(me)
                .Include(r => r.JobDescription!)
                    .ThenInclude(j => j.JdDocument)
                .FirstOrDefaultAsync(r => r.RequisitionId == requisitionId, ct)
                ?? throw new DataNotFoundException("The requisition was not found.");

            return _mapper.Map<JobDescriptionDto>(requisition);
        }

        public async Task<JobDescriptionDto> SaveJobDescriptionAsync(int requisitionId, SaveJobDescriptionRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            // ---- Validate (same rules as the frontend) ----
            var errors = new ValidationErrors();
            var hireType = HireTypes.All.FirstOrDefault(h => string.Equals(h, request.HireType?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (hireType is null)
            {
                errors.Add("hireType", "Choose Internal or Client.");
            }

            var clientName = Clean(request.ClientName);
            if (hireType == HireTypes.Client && clientName is null)
            {
                errors.Add("clientName", "Enter the client name for a client hire.");
            }
            if (hireType != HireTypes.Client)
            {
                clientName = null;
            }

            var experience = Clean(request.ExperienceRequired);
            var qualification = Clean(request.Qualification);
            var budget = Clean(request.BudgetRange);
            var notice = Clean(request.NoticePeriod);
            var keySkills = Clean(request.KeySkills);
            var responsibilities = Clean(request.Responsibilities);

            if (keySkills is null && responsibilities is null)
            {
                errors.Add("keySkills", "Add key skills or responsibilities.");
                errors.Add("responsibilities", "Add key skills or responsibilities.");
            }

            CheckLength(errors, "clientName", clientName, JdLimits.ClientName);
            CheckLength(errors, "experienceRequired", experience, JdLimits.ExperienceRequired);
            CheckLength(errors, "qualification", qualification, JdLimits.Qualification);
            CheckLength(errors, "budgetRange", budget, JdLimits.BudgetRange);
            CheckLength(errors, "noticePeriod", notice, JdLimits.NoticePeriod);
            CheckLength(errors, "keySkills", keySkills, JdLimits.KeySkills);
            CheckLength(errors, "responsibilities", responsibilities, JdLimits.Responsibilities);
            errors.ThrowIfAny();

            // ---- Load (tracked, for update) ----
            var requisition = await _context.Requisitions
                .VisibleTo(me)
                .AsTracking()
                .FirstOrDefaultAsync(r => r.RequisitionId == requisitionId, ct)
                ?? throw new DataNotFoundException("The requisition was not found.");

            var jd = await _context.JobDescriptions
                .AsTracking()
                .FirstOrDefaultAsync(j => j.RequisitionId == requisitionId, ct);

            var now = DateTime.UtcNow;
            var isNew = jd is null;

            await using (var transaction = await _context.Database.BeginTransactionAsync(ct))
            {
                if (requisition.HireType != hireType || requisition.ClientName != clientName)
                {
                    requisition.HireType = hireType!;
                    requisition.ClientName = clientName;
                    requisition.ModifiedBy = me.UserId;
                    requisition.ModifiedOn = now;
                }

                if (jd is null)
                {
                    jd = new JobDescription
                    {
                        RequisitionId = requisitionId,
                        CreatedBy = me.UserId
                    };
                    _context.JobDescriptions.Add(jd);
                }
                else
                {
                    jd.ModifiedBy = me.UserId;
                    jd.ModifiedOn = now;
                }

                jd.ExperienceRequired = experience;
                jd.Qualification = qualification;
                jd.BudgetRange = budget;
                jd.NoticePeriod = notice;
                jd.KeySkills = keySkills;
                jd.Responsibilities = responsibilities;

                await _context.SaveChangesAsync(ct); // a new JD gets its JobDescriptionId here

                AddAudit(jd.JobDescriptionId, isNew ? AuditActions.Create : AuditActions.Update,
                    $"JD {(isNew ? "added" : "updated")} for {requisition.ReqCode} ({hireType}{(clientName is null ? "" : $": {clientName}")})",
                    me.UserId);
                await _context.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);
            }

            _log.LogInformation("JD {Action} for requisition {ReqCode} by user {UserId}",
                isNew ? "created" : "updated", requisition.ReqCode, me.UserId);
            return await GetJobDescriptionAsync(requisitionId, ct);
        }

        public async Task<JdFileDto> UploadJdFileAsync(int requisitionId, IFormFile? file, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();

            var requisition = await _context.Requisitions
                .VisibleTo(me)
                .FirstOrDefaultAsync(r => r.RequisitionId == requisitionId, ct)
                ?? throw new DataNotFoundException("The requisition was not found.");

            var jd = await _context.JobDescriptions
                .AsTracking()
                .Include(j => j.JdDocument)
                .FirstOrDefaultAsync(j => j.RequisitionId == requisitionId, ct);
            if (jd is null)
            {
                throw FileError("Save the job description before attaching a file.");
            }

            // ---- Validate the file ----
            if (file is null || file.Length == 0)
            {
                throw FileError("Choose a file to upload.");
            }

            var originalName = Path.GetFileName(file.FileName ?? string.Empty).Trim();
            var extension = Path.GetExtension(originalName).ToLowerInvariant();
            if (!FileRules.JdContentTypes.TryGetValue(extension, out var contentType))
            {
                throw FileError($"Only {string.Join(", ", FileRules.JdContentTypes.Keys)} files are allowed.");
            }
            if (file.Length > FileRules.MaxFileBytes)
            {
                throw FileError($"The file is {Math.Ceiling(file.Length / 1024d)} KB. The limit is {FileRules.MaxFileBytes / 1024} KB.");
            }
            if (!await HasExpectedSignatureAsync(file, extension, ct))
            {
                throw FileError("The file does not look like a real PDF or Word document.");
            }
            if (originalName.Length > JdLimits.FileName)
            {
                originalName = originalName[..(JdLimits.FileName - extension.Length)] + extension;
            }

            // ---- Save the file, then the database rows; remove the file again if the database save fails ----
            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            await using (var stream = file.OpenReadStream())
            {
                await _fileStorage.SaveAsync(DocumentTypes.Jd, storedFileName, stream, ct);
            }

            var document = new Document
            {
                OwnerType = DocumentOwnerTypes.Requisition,
                OwnerId = requisitionId,
                DocType = DocumentTypes.Jd,
                OriginalFileName = originalName,
                StoredFileName = storedFileName,
                ContentType = contentType,
                SizeBytes = (int)file.Length,
                IsDeleted = false,
                UploadedBy = me.UserId
            };

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(ct);

                _context.Documents.Add(document);
                await _context.SaveChangesAsync(ct); // DocumentId comes back here

                var replaced = jd.JdDocument;
                if (replaced is not null)
                {
                    replaced.IsDeleted = true; // keep the old row and file for history
                }
                jd.JdDocumentId = document.DocumentId;
                jd.ModifiedBy = me.UserId;
                jd.ModifiedOn = DateTime.UtcNow;

                AddAudit(jd.JobDescriptionId, AuditActions.Update,
                    $"JD file {(replaced is null ? "attached" : "replaced")} for {requisition.ReqCode}: {originalName}",
                    me.UserId);
                await _context.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);
            }
            catch
            {
                _fileStorage.Delete(DocumentTypes.Jd, storedFileName);
                throw;
            }

            _log.LogInformation("JD file {StoredFileName} ({Size} bytes) attached to {ReqCode} by user {UserId}",
                storedFileName, file.Length, requisition.ReqCode, me.UserId);
            return new JdFileDto { DocumentId = document.DocumentId, FileName = document.OriginalFileName };
        }

        private static string? Clean(string? value)
        {
            var trimmed = value?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static void CheckLength(ValidationErrors errors, string field, string? value, int max)
        {
            if (value is not null && value.Length > max)
            {
                errors.Add(field, $"Keep this under {max} characters.");
            }
        }

        private static ValidationFailedException FileError(string message) =>
            new(new Dictionary<string, string[]> { ["file"] = [message] }, message);

        /// <summary>Checks the first bytes, so a renamed .exe is not accepted as a .pdf.</summary>
        private static async Task<bool> HasExpectedSignatureAsync(IFormFile file, string extension, CancellationToken ct)
        {
            var header = new byte[8];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);

            return extension switch
            {
                ".pdf" => read >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF
                ".docx" => read >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04, // ZIP (PK..)
                ".doc" => read >= 8 && header[0] == 0xD0 && header[1] == 0xCF && header[2] == 0x11 && header[3] == 0xE0
                                    && header[4] == 0xA1 && header[5] == 0xB1 && header[6] == 0x1A && header[7] == 0xE1, // OLE2
                _ => false
            };
        }

        private void AddAudit(int jobDescriptionId, string action, string summary, int changedBy)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                EntityName = AuditActions.EntityJobDescription,
                EntityId = jobDescriptionId,
                Action = action,
                Summary = summary.Length > 1000 ? summary[..1000] : summary,
                ChangedBy = changedBy
            });
        }
    }
}
