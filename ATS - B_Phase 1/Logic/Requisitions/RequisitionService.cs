using Ats.Logic.Auth;
using Ats.Logic.Common;
using Ats.Repository.Requisitions;
using Ats.Repository.Users;
using Microsoft.Extensions.Logging;

namespace Ats.Logic.Requisitions;

/// <summary>
/// Business rules for requisitions:
/// - Recruiters see and change only their own requisitions; HR Managers see all.
/// - A recruiter's new requisition is assigned to themselves; an HR Manager must choose an active recruiter.
/// - Only HR Managers can reassign a requisition.
/// - Another recruiter's requisition answers 404, so IDs of other people's work are not revealed.
/// </summary>
public sealed class RequisitionService(
    IRequisitionRepository repository,
    IUserRepository users,
    ICurrentUserAccessor currentUser,
    ILogger<RequisitionService> logger)
{
    public async Task<IReadOnlyList<RequisitionDto>> ListAsync(int? recruiterUserId, CancellationToken ct)
    {
        var me = currentUser.User;
        var rows = await repository.ListAsync(me.IsHrManager ? recruiterUserId : me.UserId, ct);
        return rows.Select(RequisitionDto.From).ToList();
    }

    public async Task<RequisitionDto> GetAsync(int requisitionId, CancellationToken ct) =>
        RequisitionDto.From(await GetVisibleAsync(requisitionId, ct));

    public async Task<RequisitionDto> CreateAsync(CreateRequisitionRequest? request, CancellationToken ct)
    {
        var me = currentUser.User;
        if (request is null)
        {
            throw new ValidationFailedException(new Dictionary<string, string[]>(), "The request body is missing or not valid JSON.");
        }

        var errors = new ValidationErrors();
        var title = request.Title?.Trim() ?? string.Empty;
        var location = request.Location?.Trim() ?? string.Empty;

        if (title.Length == 0) errors.Add("title", "Enter the job title.");
        else if (title.Length > RequisitionLimits.TitleMax) errors.Add("title", $"Keep the job title under {RequisitionLimits.TitleMax} characters.");

        if (location.Length == 0) errors.Add("location", "Enter the location.");
        else if (location.Length > RequisitionLimits.LocationMax) errors.Add("location", $"Keep the location under {RequisitionLimits.LocationMax} characters.");

        if (request.Openings is null) errors.Add("openings", "Enter the number of openings.");
        else if (request.Openings < RequisitionLimits.OpeningsMin || request.Openings > RequisitionLimits.OpeningsMax)
            errors.Add("openings", $"Openings must be between {RequisitionLimits.OpeningsMin} and {RequisitionLimits.OpeningsMax}.");

        int recruiterUserId;
        if (me.IsHrManager)
        {
            if (request.RecruiterUserId is null)
            {
                errors.Add("recruiterUserId", "Choose the recruiter for this requisition.");
                recruiterUserId = 0;
            }
            else
            {
                recruiterUserId = request.RecruiterUserId.Value;
                if (!await IsActiveRecruiterAsync(recruiterUserId, ct))
                {
                    errors.Add("recruiterUserId", "Choose an active recruiter.");
                }
            }
        }
        else
        {
            if (request.RecruiterUserId is not null && request.RecruiterUserId != me.UserId)
            {
                throw new ForbiddenException("Recruiters can only create requisitions for themselves.");
            }
            recruiterUserId = me.UserId;
        }

        errors.ThrowIfAny();

        var created = await repository.CreateAsync(
            new NewRequisition(title, location, request.Openings!.Value, recruiterUserId), me.UserId, ct);
        logger.LogInformation("Requisition {ReqCode} created by user {UserId} for recruiter {RecruiterUserId}",
            created.ReqCode, me.UserId, recruiterUserId);
        return RequisitionDto.From(created);
    }

    public async Task<RequisitionDto> UpdateStatusAsync(int requisitionId, UpdateRequisitionStatusRequest? request, CancellationToken ct)
    {
        var me = currentUser.User;
        var status = request?.Status?.Trim();
        var match = RequisitionStatus.All.FirstOrDefault(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            var errors = new ValidationErrors();
            errors.Add("status", $"Status must be one of: {string.Join(", ", RequisitionStatus.All)}.");
            errors.ThrowIfAny();
        }

        var existing = await GetVisibleAsync(requisitionId, ct);
        if (existing.Status == match)
        {
            return RequisitionDto.From(existing);
        }

        if (!await repository.UpdateStatusAsync(requisitionId, match!, me.UserId, ct))
        {
            throw new NotFoundException("The requisition was not found.");
        }
        logger.LogInformation("Requisition {ReqCode} status {Old} -> {New} by user {UserId}", existing.ReqCode, existing.Status, match, me.UserId);
        return RequisitionDto.From(await GetVisibleAsync(requisitionId, ct));
    }

    public async Task<RequisitionDto> AssignRecruiterAsync(int requisitionId, AssignRecruiterRequest? request, CancellationToken ct)
    {
        var me = currentUser.User;
        if (!me.IsHrManager)
        {
            throw new ForbiddenException("Only the HR Manager can reassign a requisition.");
        }

        var errors = new ValidationErrors();
        if (request?.RecruiterUserId is null)
        {
            errors.Add("recruiterUserId", "Choose the recruiter.");
        }
        else if (!await IsActiveRecruiterAsync(request.RecruiterUserId.Value, ct))
        {
            errors.Add("recruiterUserId", "Choose an active recruiter.");
        }
        errors.ThrowIfAny();

        var newRecruiterId = request!.RecruiterUserId!.Value;
        var existing = await GetVisibleAsync(requisitionId, ct);
        if (existing.RecruiterUserId == newRecruiterId)
        {
            return RequisitionDto.From(existing);
        }

        if (!await repository.AssignRecruiterAsync(requisitionId, newRecruiterId, me.UserId, ct))
        {
            throw new NotFoundException("The requisition was not found.");
        }
        logger.LogInformation("Requisition {ReqCode} reassigned {Old} -> {New} by user {UserId}",
            existing.ReqCode, existing.RecruiterUserId, newRecruiterId, me.UserId);
        return RequisitionDto.From(await GetVisibleAsync(requisitionId, ct));
    }

    private async Task<RequisitionRecord> GetVisibleAsync(int requisitionId, CancellationToken ct)
    {
        var me = currentUser.User;
        var requisition = await repository.GetAsync(requisitionId, ct);
        if (requisition is null || (me.IsRecruiter && requisition.RecruiterUserId != me.UserId))
        {
            throw new NotFoundException("The requisition was not found.");
        }
        return requisition;
    }

    private async Task<bool> IsActiveRecruiterAsync(int userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is { IsActive: true, RoleCode: RoleCodes.Recruiter };
    }
}
