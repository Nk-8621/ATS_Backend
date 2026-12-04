using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository.Models;
using AutoMapper;

namespace Ats.Api
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Requisitions
            CreateMap<Requisition, RequisitionDto>()
                .ForMember(d => d.RecruiterName, o => o.MapFrom(s => s.Recruiter != null ? s.Recruiter.FullName : string.Empty))
                // Stored in UTC; marking it UTC makes the JSON end with 'Z' so the browser shows local time.
                .ForMember(d => d.CreatedOn, o => o.MapFrom(s => DateTime.SpecifyKind(s.CreatedOn, DateTimeKind.Utc)));

            // Users
            CreateMap<User, UserSummaryDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => RoleCodes.ToDisplayName(s.Role.RoleCode)));
            CreateMap<User, UserDetail>()
                .ForMember(d => d.RoleCode, o => o.MapFrom(s => s.Role.RoleCode));
        }
    }
}
