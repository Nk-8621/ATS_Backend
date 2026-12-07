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

            // Job Descriptions (JD fields are null when the requisition has no JD yet)
            CreateMap<Requisition, JdListItemDto>()
                .ForMember(d => d.RecruiterName, o => o.MapFrom(s => s.Recruiter != null ? s.Recruiter.FullName : string.Empty))
                .ForMember(d => d.HasJd, o => o.MapFrom(s => s.JobDescription != null))
                .ForMember(d => d.JdFileName, o => o.MapFrom(s =>
                    s.JobDescription != null && s.JobDescription.JdDocument != null ? s.JobDescription.JdDocument.OriginalFileName : null));

            CreateMap<Requisition, JobDescriptionDto>()
                .ForMember(d => d.ExperienceRequired, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.ExperienceRequired : null))
                .ForMember(d => d.Qualification, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.Qualification : null))
                .ForMember(d => d.BudgetRange, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.BudgetRange : null))
                .ForMember(d => d.NoticePeriod, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.NoticePeriod : null))
                .ForMember(d => d.KeySkills, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.KeySkills : null))
                .ForMember(d => d.Responsibilities, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.Responsibilities : null))
                .ForMember(d => d.JdFile, o => o.MapFrom(s => s.JobDescription != null ? s.JobDescription.JdDocument : null));

            CreateMap<Document, JdFileDto>()
                .ForMember(d => d.FileName, o => o.MapFrom(s => s.OriginalFileName));

            // Users
            CreateMap<User, UserSummaryDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => RoleCodes.ToDisplayName(s.Role.RoleCode)));
            CreateMap<User, UserDetail>()
                .ForMember(d => d.RoleCode, o => o.MapFrom(s => s.Role.RoleCode));
        }
    }
}
