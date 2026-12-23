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
    public sealed class JobDescriptionService : IJobDescriptionService
    {
        private readonly IApplicationDbContext _context;
        private readonly IFileStorageService _fileStorage;
        private readonly ILogger<JobDescriptionService> _log;
        private readonly IMapper _mapper;
        private readonly IRequisitionService _requisitionService;

        public JobDescriptionService(
            IApplicationDbContext context,
            IRequisitionService requisitionService,
            IFileStorageService fileStorage,
            ILogger<JobDescriptionService> log,
            IMapper mapper)
        {
            _context = context;
            _requisitionService = requisitionService;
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

        public async Task<JobDescriptionDto> CreateRequisitionWithJobDescriptionAsync(CreateJobDescriptionRequest? request, CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            ValidateJd(request); // check the JD part before anything is created

            int requisitionId;
            await using (var transaction = await _context.Database.BeginTransactionIfNoneAsync(ct))
            {
                // Same rules as creating a requisition (role name, location, openings, recruiter, REQ code, start date, audit).
                var requisition = await _requisitionService.CreateRequisitionAsync(new CreateRequisitionRequest
                {
                    Title = request.Title,
                    Location = request.Location,
                    Openings = request.Openings,
                    RecruiterUserId = request.RecruiterUserId
                }, ct);
                requisitionId = requisition.RequisitionId;

                await SaveJobDescriptionAsync(requisitionId, request, ct);

                if (transaction is not null) await transaction.CommitAsync(ct);
            }

            return await GetJobDescriptionAsync(requisitionId, ct);
        }

        public async Task<JobDescriptionDto> SaveJobDescriptionAsync(int requisitionId, SaveJobDescriptionRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            var (hireType, clientName, experience, qualification, budget, notice, keySkills, responsibilities) = ValidateJd(request);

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

            await using (var transaction = await _context.Database.BeginTransactionIfNoneAsync(ct))
            {
                if (requisition.HireType != hireType || requisition.ClientName != clientName)
                {
                    requisition.HireType = hireType;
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

                if (transaction is not null) await transaction.CommitAsync(ct);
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
                throw UploadedFileValidator.Error("file", "Save the job description before attaching a file.");
            }

            // ---- Validate the file (type, size, real file signature) ----
            var valid = await UploadedFileValidator.ValidateAsync(file, FileRules.JdContentTypes, "file", ct);
            var originalName = valid.OriginalFileName;
            var extension = valid.Extension;
            var contentType = valid.ContentType;

            // ---- Save the file, then the database rows; remove the file again if the database save fails ----
            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            await using (var stream = file!.OpenReadStream())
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
                SizeBytes = valid.SizeBytes,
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
                storedFileName, valid.SizeBytes, requisition.ReqCode, me.UserId);
            return new JdFileDto { DocumentId = document.DocumentId, FileName = document.OriginalFileName };
        }

        /// <summary>JD rules (same as the frontend). Throws a 400 with field errors; returns the cleaned values.</summary>
        private static JdValues ValidateJd(SaveJobDescriptionRequest request)
        {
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

            CheckText(errors, "clientName", clientName, JdLimits.ClientName, TextKind.Text);
            CheckText(errors, "experienceRequired", experience, JdLimits.ExperienceRequired, TextKind.Experience);
            CheckText(errors, "qualification", qualification, JdLimits.Qualification, TextKind.Text);
            CheckText(errors, "budgetRange", budget, JdLimits.BudgetRange, TextKind.Budget);
            CheckText(errors, "noticePeriod", notice, JdLimits.NoticePeriod, TextKind.Notice);
            CheckText(errors, "keySkills", keySkills, JdLimits.KeySkills, TextKind.Text);
            CheckText(errors, "responsibilities", responsibilities, JdLimits.Responsibilities, TextKind.Text);
            errors.ThrowIfAny();

            return new JdValues(hireType!, clientName, experience, qualification, budget, notice, keySkills, responsibilities);
        }

        private sealed record JdValues(
            string HireType, string? ClientName, string? Experience, string? Qualification,
            string? Budget, string? Notice, string? KeySkills, string? Responsibilities);

        private static string? Clean(string? value)
        {
            var trimmed = value?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        private static void CheckText(ValidationErrors errors, string field, string? value, int max, TextKind kind)
        {
            if (value is not null && value.Length > max)
            {
                errors.Add(field, $"Keep this under {max} characters.");
            }
            else if (TextRules.Problem(value, kind) is { } problem)
            {
                errors.Add(field, problem);
            }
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
