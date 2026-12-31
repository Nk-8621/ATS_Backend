using System.Text.RegularExpressions;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Business rules for candidate profiles (Requisitions → Profiles):
    /// - Profiles belong to a requisition. Recruiters see and change only their own requisitions' profiles; the HR Manager all.
    /// - Name, mobile, email and experience are required; CTC is required when experience is more than 0.
    /// - Mobile and email are unique across all candidates (one candidate record per person).
    /// - One candidate can be on many requisitions, but only once on the same requisition (29 Dec): adding a person whose
    ///   mobile or email is already saved adds that existing profile to this requisition (saved details kept), or is blocked
    ///   with who added them when they are already on it.
    /// - Resume (PDF/DOC/DOCX) and PAN copy (PDF/JPG/PNG), up to 500 KB each, are attached after the profile is saved.
    ///   A new file replaces the old one (the old one is marked deleted).
    /// - A new profile starts as Not called / Pending screening.
    /// - Every add/edit/file change writes an AuditLog row.
    /// </summary>
    public sealed partial class ProfileService : IProfileService
    {
        private readonly IApplicationDbContext _context;
        private readonly IFileStorageService _fileStorage;
        private readonly IAtsScoreService _atsScoreService;
        private readonly ILogger<ProfileService> _log;
        private readonly IMapper _mapper;

        public ProfileService(
            IApplicationDbContext context,
            IFileStorageService fileStorage,
            IAtsScoreService atsScoreService,
            ILogger<ProfileService> log,
            IMapper mapper)
        {
            _context = context;
            _fileStorage = fileStorage;
            _atsScoreService = atsScoreService;
            _log = log;
            _mapper = mapper;
        }

        public async Task<List<ProfileDto>> GetProfilesAsync(int requisitionId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            await GetVisibleRequisitionAsync(me, requisitionId, ct);

            var applications = await _context.CandidateApplications
                .Include(a => a.Candidate)
                    .ThenInclude(c => c.Source)
                .Where(a => a.RequisitionId == requisitionId && a.IsActive)
                .OrderByDescending(a => a.ApplicationId)
                .ToListAsync(ct);

            var profiles = _mapper.Map<List<ProfileDto>>(applications);
            await AddFilesAsync(profiles, ct);
            return profiles;
        }

        public async Task<List<CandidateSourceDto>> GetSourcesAsync(CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            var sources = await _context.CandidateSources.OrderBy(s => s.SortOrder).ToListAsync(ct);
            return _mapper.Map<List<CandidateSourceDto>>(sources);
        }

        public async Task<ProfileDto> AddProfileAsync(int requisitionId, SaveProfileRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var requisition = await GetVisibleRequisitionAsync(me, requisitionId, ct);
            // Same rule as the screens: a closed requisition takes no new candidates.
            if (requisition.Status == RequisitionStatus.Closed)
            {
                var closed = new ValidationErrors();
                closed.Add("requisitionId", "This requisition is closed. Reopen it to add candidates.");
                closed.ThrowIfAny();
            }
            // Same person already saved (same mobile or email)? Then this adds that profile to the requisition.
            var existing = await FindSavedCandidateAsync(request, ct);
            var values = await ValidateAsync(request, existing?.CandidateId, ct);
            if (existing is not null)
            {
                return await AddExistingCandidateAsync(requisition, existing, me, ct);
            }

            var candidate = new Candidate { CreatedBy = me.UserId };
            values.ApplyTo(candidate);

            var application = new CandidateApplication
            {
                RequisitionId = requisitionId,
                CallStatusId = ApplicationDefaults.CallStatusNotCalled,
                ScreeningStatusId = ApplicationDefaults.ScreeningPending,
                StageId = null,
                IsActive = true,
                CreatedBy = me.UserId,
                Candidate = candidate
            };

            await using (var transaction = await _context.Database.BeginTransactionAsync(ct))
            {
                _context.Candidates.Add(candidate);
                _context.CandidateApplications.Add(application);
                await SaveChangesCheckingDuplicatesAsync(ct); // CandidateId and ApplicationId come back here

                AddAudit(candidate.CandidateId, AuditActions.Create,
                    $"Profile added to {requisition.ReqCode}: {candidate.FullName}", me.UserId);
                await _context.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);
            }

            _log.LogInformation("Candidate {CandidateId} added to {ReqCode} by user {UserId}",
                candidate.CandidateId, requisition.ReqCode, me.UserId);
            return await GetProfileAsync(requisitionId, candidate.CandidateId, ct);
        }

        /// <summary>
        /// The saved candidate with this mobile or email, or null. Mobile of one person and email of another is a mistake: blocked.
        /// </summary>
        private async Task<Candidate?> FindSavedCandidateAsync(SaveProfileRequest? request, CancellationToken ct)
        {
            var mobile = NormalizeMobile(request?.Mobile);
            var email = Clean(request?.Email)?.ToLowerInvariant();
            if (mobile is null && email is null) return null;
            var matches = await _context.Candidates.AsNoTracking()
                .Where(c => (mobile != null && c.Mobile == mobile) || (email != null && c.Email == email))
                .ToListAsync(ct);
            if (matches.Count > 1)
            {
                var byMobile = matches.First(c => c.Mobile == mobile);
                var byEmail = matches.First(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase));
                throw new ValidationFailedException(new Dictionary<string, string[]>
                {
                    ["mobile"] = [$"This mobile number is saved for {byMobile.FullName}."],
                    ["email"] = [$"This email is saved for {byEmail.FullName}."]
                }, "The mobile number and the email belong to two different saved candidates. Check the details.");
            }
            return matches.FirstOrDefault();
        }

        /// <summary>Adds an already saved candidate to this requisition (their saved details are kept), unless they are on it already.</summary>
        private async Task<ProfileDto> AddExistingCandidateAsync(Requisition requisition, Candidate existing, UserDetail me, CancellationToken ct)
        {
            var onThis = await _context.CandidateApplications.AsTracking()
                .FirstOrDefaultAsync(a => a.CandidateId == existing.CandidateId && a.RequisitionId == requisition.RequisitionId, ct);
            if (onThis is { IsActive: true })
            {
                var addedBy = await _context.Users.AsNoTracking().Where(u => u.UserId == onThis.CreatedBy).Select(u => u.FullName).FirstOrDefaultAsync(ct);
                var message = $"{existing.FullName} is already on {requisition.ReqCode} (added by {addedBy ?? "another user"} on {onThis.CreatedOn:dd MMM yyyy}).";
                throw new ValidationFailedException(new Dictionary<string, string[]>
                {
                    ["mobile"] = [message],
                    ["email"] = [message]
                }, message);
            }

            if (onThis is not null)
            {
                // Deleted from this requisition earlier (application inactive): bring it back from the start.
                onThis.IsActive = true;
                onThis.CallStatusId = ApplicationDefaults.CallStatusNotCalled;
                onThis.ScreeningStatusId = ApplicationDefaults.ScreeningPending;
                onThis.StageId = null;
                onThis.ModifiedBy = me.UserId;
                onThis.ModifiedOn = DateTime.UtcNow;
                AddAudit(existing.CandidateId, AuditActions.Update, $"Deleted profile added back to {requisition.ReqCode}: {existing.FullName}", me.UserId);
            }
            else
            {
                _context.CandidateApplications.Add(new CandidateApplication
                {
                    RequisitionId = requisition.RequisitionId,
                    CandidateId = existing.CandidateId,
                    CallStatusId = ApplicationDefaults.CallStatusNotCalled,
                    ScreeningStatusId = ApplicationDefaults.ScreeningPending,
                    StageId = null,
                    IsActive = true,
                    CreatedBy = me.UserId
                });
                AddAudit(existing.CandidateId, AuditActions.Update, $"Existing profile added to {requisition.ReqCode}: {existing.FullName}", me.UserId);
            }
            await SaveChangesCheckingDuplicatesAsync(ct);

            _log.LogInformation("Existing candidate {CandidateId} added to {ReqCode} by user {UserId}", existing.CandidateId, requisition.ReqCode, me.UserId);
            var profile = await GetProfileAsync(requisition.RequisitionId, existing.CandidateId, ct);
            profile.OtherRequisitions = await _context.CandidateApplications.AsNoTracking()
                .Where(a => a.CandidateId == existing.CandidateId && a.RequisitionId != requisition.RequisitionId && a.IsActive && !a.Requisition.IsDeleted)
                .Select(a => a.Requisition.ReqCode)
                .ToListAsync(ct);
            profile.ExistingProfile = true;
            return profile;
        }

        public async Task<ProfileDto> UpdateProfileAsync(int requisitionId, int candidateId, SaveProfileRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var requisition = await GetVisibleRequisitionAsync(me, requisitionId, ct);
            await EnsureProfileOnRequisitionAsync(requisitionId, candidateId, ct);
            var values = await ValidateAsync(request, candidateId, ct);

            var candidate = await _context.Candidates.AsTracking().FirstAsync(c => c.CandidateId == candidateId, ct);
            values.ApplyTo(candidate);
            candidate.ModifiedBy = me.UserId;
            candidate.ModifiedOn = DateTime.UtcNow;

            AddAudit(candidateId, AuditActions.Update, $"Profile updated on {requisition.ReqCode}: {candidate.FullName}", me.UserId);
            await SaveChangesCheckingDuplicatesAsync(ct); // one SaveChanges = one transaction

            _log.LogInformation("Candidate {CandidateId} updated on {ReqCode} by user {UserId}", candidateId, requisition.ReqCode, me.UserId);
            return await GetProfileAsync(requisitionId, candidateId, ct);
        }

        public Task<DocumentDto> UploadResumeAsync(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct) =>
            UploadCandidateFileAsync(requisitionId, candidateId, file, DocumentTypes.Resume, FileRules.ResumeContentTypes, "resume", ct);

        public Task<DocumentDto> UploadPanAsync(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct) =>
            UploadCandidateFileAsync(requisitionId, candidateId, file, DocumentTypes.Pan, FileRules.PanContentTypes, "pan", ct);

        public Task<StoredFileDto> GetResumeFileAsync(int requisitionId, int candidateId, CancellationToken ct) =>
            GetCandidateFileAsync(requisitionId, candidateId, DocumentTypes.Resume, "resume", ct);

        public Task<StoredFileDto> GetPanFileAsync(int requisitionId, int candidateId, CancellationToken ct) =>
            GetCandidateFileAsync(requisitionId, candidateId, DocumentTypes.Pan, "PAN copy", ct);

        // ------------------------------------------------------------------ helpers

        /// <summary>Current (not replaced) file of a candidate on a requisition the user can see.</summary>
        private async Task<StoredFileDto> GetCandidateFileAsync(int requisitionId, int candidateId, string docType, string what, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            await GetVisibleRequisitionAsync(me, requisitionId, ct);
            var applicationId = await EnsureProfileOnRequisitionAsync(requisitionId, candidateId, ct);

            // Resume: this requisition's own (or the older one); PAN: the candidate's.
            var document = (docType == DocumentTypes.Resume
                    ? await CurrentResumes.ForApplicationAsync(_context, applicationId, candidateId, ct)
                    : await _context.Documents
                        .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.OwnerId == candidateId
                                 && d.DocType == docType && !d.IsDeleted)
                        .OrderByDescending(d => d.DocumentId)
                        .FirstOrDefaultAsync(ct))
                ?? throw new DataNotFoundException($"No {what} is attached to this profile.");

            var path = _fileStorage.GetFullPath(docType, document.StoredFileName);
            if (!File.Exists(path))
            {
                _log.LogWarning("{DocType} file {StoredFileName} for candidate {CandidateId} is missing from storage", docType, document.StoredFileName, candidateId);
                throw new DataNotFoundException($"The {what} file could not be found on the server.");
            }

            return new StoredFileDto { FullPath = path, ContentType = document.ContentType, FileName = document.OriginalFileName };
        }


        private async Task<DocumentDto> UploadCandidateFileAsync(
            int requisitionId, int candidateId, IFormFile? file, string docType,
            IReadOnlyDictionary<string, string> allowedTypes, string field, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var requisition = await GetVisibleRequisitionAsync(me, requisitionId, ct);
            var applicationId = await EnsureProfileOnRequisitionAsync(requisitionId, candidateId, ct);
            var valid = await UploadedFileValidator.ValidateAsync(file, allowedTypes, field, ct);
            var isResume = docType == DocumentTypes.Resume;

            // Save the file first; remove it again if the database save fails.
            var storedFileName = $"{Guid.NewGuid():N}{valid.Extension}";
            await using (var stream = file!.OpenReadStream())
            {
                await _fileStorage.SaveAsync(docType, storedFileName, stream, ct);
            }

            var document = new Document
            {
                OwnerType = DocumentOwnerTypes.Candidate,
                OwnerId = candidateId,
                ApplicationId = isResume ? applicationId : null, // one resume per requisition; PAN stays per candidate
                DocType = docType,
                OriginalFileName = valid.OriginalFileName,
                StoredFileName = storedFileName,
                ContentType = valid.ContentType,
                SizeBytes = valid.SizeBytes,
                IsDeleted = false,
                UploadedBy = me.UserId
            };

            try
            {
                // Replaces this requisition's resume only (the candidate's other requisitions keep theirs, and the older
                // shared resume stays for them); a PAN copy replaces the candidate's PAN.
                var previous = await _context.Documents
                    .AsTracking()
                    .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.OwnerId == candidateId
                             && d.DocType == docType && !d.IsDeleted
                             && (!isResume || d.ApplicationId == applicationId))
                    .ToListAsync(ct);
                previous.ForEach(d => d.IsDeleted = true); // keep old rows and files for history

                _context.Documents.Add(document);
                AddAudit(candidateId, AuditActions.Update,
                    $"{(docType == DocumentTypes.Pan ? "PAN copy" : "Resume")} {(previous.Count == 0 ? "attached" : "replaced")} on {requisition.ReqCode}: {valid.OriginalFileName}",
                    me.UserId);
                await _context.SaveChangesAsync(ct); // one SaveChanges = one transaction
            }
            catch
            {
                _fileStorage.Delete(docType, storedFileName);
                throw;
            }

            _log.LogInformation("{DocType} {StoredFileName} ({Size} bytes) attached to candidate {CandidateId} by user {UserId}",
                docType, storedFileName, valid.SizeBytes, candidateId, me.UserId);
            return new DocumentDto { DocumentId = document.DocumentId, FileName = document.OriginalFileName };
        }

        private async Task<Requisition> GetVisibleRequisitionAsync(UserDetail me, int requisitionId, CancellationToken ct) =>
            await _context.Requisitions
                .VisibleTo(me)
                .FirstOrDefaultAsync(r => r.RequisitionId == requisitionId, ct)
            ?? throw new DataNotFoundException("The requisition was not found.");

        /// <summary>Checks the candidate is on the requisition and returns the ApplicationId.</summary>
        private async Task<int> EnsureProfileOnRequisitionAsync(int requisitionId, int candidateId, CancellationToken ct)
        {
            var applicationId = await _context.CandidateApplications
                .Where(a => a.RequisitionId == requisitionId && a.CandidateId == candidateId && a.IsActive)
                .Select(a => (int?)a.ApplicationId)
                .FirstOrDefaultAsync(ct);
            return applicationId ?? throw new DataNotFoundException("The profile was not found on this requisition.");
        }

        private async Task<ProfileDto> GetProfileAsync(int requisitionId, int candidateId, CancellationToken ct)
        {
            var application = await _context.CandidateApplications
                .Include(a => a.Candidate)
                    .ThenInclude(c => c.Source)
                .FirstAsync(a => a.RequisitionId == requisitionId && a.CandidateId == candidateId, ct);

            var profile = _mapper.Map<ProfileDto>(application);
            await AddFilesAsync([profile], ct);
            return profile;
        }

        /// <summary>Adds the current resume and PAN file names and the latest ATS score to each profile.</summary>
        private async Task AddFilesAsync(List<ProfileDto> profiles, CancellationToken ct)
        {
            if (profiles.Count == 0) return;
            var candidateIds = profiles.Select(p => p.CandidateId).Distinct().ToList();

            var pans = await _context.Documents
                .Where(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.DocType == DocumentTypes.Pan
                         && candidateIds.Contains(d.OwnerId) && !d.IsDeleted)
                .OrderByDescending(d => d.DocumentId)
                .ToListAsync(ct);
            var resumes = await CurrentResumes.ForApplicationsAsync(_context, profiles.Select(p => (p.ApplicationId, p.CandidateId)).ToList(), ct);

            var scores = await _atsScoreService.GetLatestAsync(profiles.Select(p => p.ApplicationId).ToList(), ct);

            foreach (var profile in profiles)
            {
                profile.Resume = ToDto(resumes.GetValueOrDefault(profile.ApplicationId));
                profile.Pan = ToDto(pans.FirstOrDefault(d => d.OwnerId == profile.CandidateId));
                profile.AtsScore = scores.GetValueOrDefault(profile.ApplicationId);
            }

            static DocumentDto? ToDto(Document? d) =>
                d is null ? null : new DocumentDto { DocumentId = d.DocumentId, FileName = d.OriginalFileName };
        }

        /// <summary>Checks every field (same rules as the frontend) and the duplicate mobile/email rule.</summary>
        private async Task<ProfileValues> ValidateAsync(SaveProfileRequest? request, int? existingCandidateId, CancellationToken ct)
        {
            if (request is null)
            {
                throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
            }

            var errors = new ValidationErrors();

            var fullName = Clean(request.FullName);
            if (fullName is null) errors.Add("fullName", "Enter the candidate's name.");
            else if (fullName.Length > ProfileLimits.FullName) errors.Add("fullName", $"Keep the name under {ProfileLimits.FullName} characters.");
            else if (!PersonNamePattern().IsMatch(fullName)) errors.Add("fullName", "Use letters only (spaces, dots and hyphens are allowed).");
            else if (fullName.Count(char.IsLetter) < 2) errors.Add("fullName", "Enter at least 2 letters.");

            var mobile = NormalizeMobile(request.Mobile);
            if (Clean(request.Mobile) is null) errors.Add("mobile", "Enter the mobile number.");
            else if (mobile is null) errors.Add("mobile", "Enter a valid 10-digit mobile number starting with 6, 7, 8 or 9.");

            var email = Clean(request.Email)?.ToLowerInvariant();
            if (email is null) errors.Add("email", "Enter the email address.");
            else if (email.Length > ProfileLimits.Email || !EmailPattern().IsMatch(email)) errors.Add("email", "Enter a valid email address.");

            decimal? experience = request.ExperienceYrs is null ? null : Math.Round(request.ExperienceYrs.Value, 1, MidpointRounding.AwayFromZero);
            if (experience is null) errors.Add("experienceYrs", "Enter the experience in years (0 for a fresher).");
            else if (experience < 0 || experience > ProfileLimits.ExperienceMax) errors.Add("experienceYrs", $"Experience must be between 0 and {ProfileLimits.ExperienceMax} years.");

            decimal? ctc = request.CtcLpa is null ? null : Math.Round(request.CtcLpa.Value, 2, MidpointRounding.AwayFromZero);
            // Freshers (experience 0) may send 0 or nothing for the current CTC; 0 is stored as "no CTC".
            if (ctc == 0 && experience == 0) ctc = null;
            if (ctc is null && experience > 0) errors.Add("ctcLpa", "Enter the current CTC (required when experience is more than 0).");
            else if (ctc is not null && (ctc <= 0 || ctc > ProfileLimits.CtcMax)) errors.Add("ctcLpa", $"CTC must be more than 0 and up to {ProfileLimits.CtcMax} LPA.");

            var location = Clean(request.Location);
            if (location?.Length > ProfileLimits.Location) errors.Add("location", $"Keep the location under {ProfileLimits.Location} characters.");
            else if (TextRules.Problem(location, TextKind.Location) is { } locationProblem) errors.Add("location", locationProblem);

            var qualification = Clean(request.Qualification);
            if (qualification?.Length > ProfileLimits.Qualification) errors.Add("qualification", $"Keep the qualification under {ProfileLimits.Qualification} characters.");
            else if (TextRules.Problem(qualification, TextKind.Text) is { } qualificationProblem) errors.Add("qualification", qualificationProblem);

            var company = Clean(request.CurrentCompany);
            if (company?.Length > ProfileLimits.Company) errors.Add("currentCompany", $"Keep the company under {ProfileLimits.Company} characters.");
            else if (TextRules.Problem(company, TextKind.Text) is { } companyProblem) errors.Add("currentCompany", companyProblem);

            decimal? expectedCtc = request.ExpectedCtcLpa is null ? null : Math.Round(request.ExpectedCtcLpa.Value, 2, MidpointRounding.AwayFromZero);
            if (expectedCtc is not null && (expectedCtc <= 0 || expectedCtc > ProfileLimits.CtcMax)) errors.Add("expectedCtcLpa", $"Expected CTC must be more than 0 and up to {ProfileLimits.CtcMax} LPA.");

            var notice = Clean(request.NoticePeriod);
            if (notice?.Length > ProfileLimits.NoticePeriod) errors.Add("noticePeriod", $"Keep the notice period under {ProfileLimits.NoticePeriod} characters.");
            else if (TextRules.Problem(notice, TextKind.Notice) is { } noticeProblem) errors.Add("noticePeriod", noticeProblem);

            // In notice period: the last working day is required, from today up to 6 months ahead; otherwise it is not kept.
            DateOnly? lastWorkingDay = null;
            if (string.Equals(notice, ProfileLimits.InNoticePeriod, StringComparison.OrdinalIgnoreCase))
            {
                lastWorkingDay = request.LastWorkingDay;
                var today = AppClock.Today;
                if (lastWorkingDay is null) errors.Add("lastWorkingDay", "Enter the last working day.");
                else if (lastWorkingDay < today) errors.Add("lastWorkingDay", "The last working day has passed. Choose Immediate as the notice period, or a new date.");
                else if (lastWorkingDay > today.AddDays(ProfileLimits.LastWorkingDayMaxDays)) errors.Add("lastWorkingDay", "Keep the last working day within 6 months from today.");
            }

            decimal? relevant = request.RelevantExperienceYrs is null ? null : Math.Round(request.RelevantExperienceYrs.Value, 1, MidpointRounding.AwayFromZero);
            if (relevant is not null && (relevant < 0 || relevant > ProfileLimits.ExperienceMax)) errors.Add("relevantExperienceYrs", $"Relevant experience must be between 0 and {ProfileLimits.ExperienceMax} years.");
            else if (relevant is not null && experience is not null && relevant > experience) errors.Add("relevantExperienceYrs", "Relevant experience cannot be more than total experience.");

            var primarySkills = Clean(request.PrimarySkills);
            if (primarySkills?.Length > ProfileLimits.Skills) errors.Add("primarySkills", $"Keep the primary skills under {ProfileLimits.Skills} characters.");
            else if (TextRules.Problem(primarySkills, TextKind.Text) is { } primarySkillsProblem) errors.Add("primarySkills", primarySkillsProblem);

            var secondarySkills = Clean(request.SecondarySkills);
            if (secondarySkills?.Length > ProfileLimits.Skills) errors.Add("secondarySkills", $"Keep the secondary skills under {ProfileLimits.Skills} characters.");
            else if (TextRules.Problem(secondarySkills, TextKind.Text) is { } secondarySkillsProblem) errors.Add("secondarySkills", secondarySkillsProblem);

            var preferredLocation = Clean(request.PreferredLocation);
            if (preferredLocation?.Length > ProfileLimits.Location) errors.Add("preferredLocation", $"Keep the preferred location under {ProfileLimits.Location} characters.");
            else if (TextRules.Problem(preferredLocation, TextKind.Location) is { } preferredLocationProblem) errors.Add("preferredLocation", preferredLocationProblem);

            string? alternateMobile = null;
            if (Clean(request.AlternateMobile) is not null)
            {
                alternateMobile = NormalizeMobile(request.AlternateMobile);
                if (alternateMobile is null) errors.Add("alternateMobile", "Enter a valid 10-digit mobile number starting with 6, 7, 8 or 9.");
                else if (alternateMobile == mobile) errors.Add("alternateMobile", "The alternate number must be different from the mobile number.");
            }

            var maxYear = AppClock.Today.Year + 1; // final-year students may be added before they pass
            if (request.YearOfPassing is not null && (request.YearOfPassing < ProfileLimits.YearOfPassingMin || request.YearOfPassing > maxYear))
            {
                errors.Add("yearOfPassing", $"Enter a year between {ProfileLimits.YearOfPassingMin} and {maxYear}.");
            }

            var sourceId = request.SourceId ?? ApplicationDefaults.SourceManualUpload;
            if (sourceId is < 1 or > byte.MaxValue || !await _context.CandidateSources.AnyAsync(s => s.SourceId == (byte)sourceId, ct))
            {
                errors.Add("sourceId", "Choose where the profile came from.");
            }

            errors.ThrowIfAny();

            // Duplicate check: mobile and email are unique across all candidates.
            var duplicates = await _context.Candidates
                .Where(c => (c.Mobile == mobile || c.Email == email) && c.CandidateId != (existingCandidateId ?? 0))
                .Select(c => new { c.Mobile, c.Email })
                .ToListAsync(ct);
            if (duplicates.Count > 0)
            {
                const string message = "A profile with this mobile or email already exists.";
                var fieldErrors = new Dictionary<string, string[]>();
                if (duplicates.Any(d => d.Mobile == mobile)) fieldErrors["mobile"] = ["A profile with this mobile number already exists."];
                if (duplicates.Any(d => string.Equals(d.Email, email, StringComparison.OrdinalIgnoreCase))) fieldErrors["email"] = ["A profile with this email already exists."];
                if (fieldErrors.Count == 0) fieldErrors["mobile"] = [message];
                throw new ValidationFailedException(fieldErrors, message);
            }

            return new ProfileValues(fullName!, mobile!, email!, experience!.Value, location, qualification, ctc, (byte)sourceId, company, expectedCtc, notice, lastWorkingDay,
                relevant, primarySkills, secondarySkills, preferredLocation, alternateMobile, (short?)request.YearOfPassing);
        }

        /// <summary>Saves, turning a unique-key clash (two people saving the same mobile at once) into the duplicate message.</summary>
        private async Task SaveChangesCheckingDuplicatesAsync(CancellationToken ct)
        {
            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("UQ_Candidates_", StringComparison.OrdinalIgnoreCase) == true
                                            || ex.InnerException?.Message.Contains("UQ_Applications_", StringComparison.OrdinalIgnoreCase) == true)
            {
                throw new ValidationFailedException(
                    new Dictionary<string, string[]> { ["mobile"] = ["A profile with this mobile or email already exists."] },
                    "A profile with this mobile or email already exists.");
            }
        }

        private void AddAudit(int candidateId, string action, string summary, int changedBy)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                EntityName = AuditActions.EntityCandidate,
                EntityId = candidateId,
                Action = action,
                Summary = summary.Length > 1000 ? summary[..1000] : summary,
                ChangedBy = changedBy
            });
        }

        private static string? Clean(string? value)
        {
            var trimmed = value?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        /// <summary>"+91 98480 12345", "098480-12345" and "9848012345" all become "9848012345". Returns null if not valid.</summary>
        internal static string? NormalizeMobile(string? value)
        {
            if (value is null) return null;
            var digits = new string(value.Where(char.IsDigit).ToArray());
            if (digits.Length == 12 && digits.StartsWith("91")) digits = digits[2..];
            else if (digits.Length == 11 && digits.StartsWith('0')) digits = digits[1..];
            return MobilePattern().IsMatch(digits) ? digits : null;
        }

        [GeneratedRegex(@"^[6-9][0-9]{9}$")]
        private static partial Regex MobilePattern();

        [GeneratedRegex(@"^[A-Za-z0-9_%+'-]+(\.[A-Za-z0-9_%+'-]+)*@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}$")]
        private static partial Regex EmailPattern();

        /// <summary>Person names: letters (any language), spaces, dots and hyphens only; must start with a letter.</summary>
        [GeneratedRegex(@"^\p{L}[\p{L}\p{M} .-]*$")]
        private static partial Regex PersonNamePattern();

        private sealed record ProfileValues(
            string FullName, string Mobile, string Email, decimal ExperienceYrs,
            string? Location, string? Qualification, decimal? CtcLpa, byte SourceId,
            string? CurrentCompany, decimal? ExpectedCtcLpa, string? NoticePeriod, DateOnly? LastWorkingDay,
            decimal? RelevantExperienceYrs, string? PrimarySkills, string? SecondarySkills, string? PreferredLocation,
            string? AlternateMobile, short? YearOfPassing)
        {
            public void ApplyTo(Candidate c)
            {
                c.FullName = FullName;
                c.Mobile = Mobile;
                c.Email = Email;
                c.ExperienceYrs = ExperienceYrs;
                c.Location = Location;
                c.Qualification = Qualification;
                c.CtcLpa = CtcLpa;
                c.SourceId = SourceId;
                c.CurrentCompany = CurrentCompany;
                c.ExpectedCtcLpa = ExpectedCtcLpa;
                c.NoticePeriod = NoticePeriod;
                c.LastWorkingDay = LastWorkingDay;
                c.RelevantExperienceYrs = RelevantExperienceYrs;
                c.PrimarySkills = PrimarySkills;
                c.SecondarySkills = SecondarySkills;
                c.PreferredLocation = PreferredLocation;
                c.AlternateMobile = AlternateMobile;
                c.YearOfPassing = YearOfPassing;
            }
        }
    }
}
