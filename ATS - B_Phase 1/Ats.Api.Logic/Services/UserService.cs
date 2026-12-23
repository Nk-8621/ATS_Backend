using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Logic.Services
{
    public sealed class UserService : IUserService
    {
        private readonly IApplicationDbContext _context;
        private readonly IMapper _mapper;

        public UserService(IApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        /// <summary>The signed-in user (name and role) for the page header and role-based tabs.</summary>
        public UserSummaryDto GetCurrentUser()
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            return new UserSummaryDto
            {
                UserId = me.UserId,
                FullName = me.FullName,
                Role = RoleCodes.ToDisplayName(me.RoleCode)
            };
        }

        /// <summary>Active recruiters, for the HR Manager's recruiter dropdowns.</summary>
        public async Task<List<UserSummaryDto>> GetRecruitersAsync(CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            var users = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive && u.Role.RoleCode == RoleCodes.Recruiter)
                .OrderBy(u => u.FullName)
                .ToListAsync(ct);
            return _mapper.Map<List<UserSummaryDto>>(users);
        }

        /// <summary>All active users (development sign-in picker only; no sign-in needed).</summary>
        public async Task<List<UserSummaryDto>> GetAllActiveUsersAsync(CancellationToken ct)
        {
            var users = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync(ct);
            return _mapper.Map<List<UserSummaryDto>>(users);
        }

        /// <summary>Looks up an active user to sign in (used by the sign-in middleware).</summary>
        public async Task<UserDetail?> FindActiveUserAsync(int userId, CancellationToken ct)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive, ct);
            return user is null ? null : _mapper.Map<UserDetail>(user);
        }
    }
}
