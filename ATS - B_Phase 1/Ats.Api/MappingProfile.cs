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
                .ForMember(d => d.CreatedOn, o => o.MapFrom(s => DateTime.SpecifyKind(s.CreatedOn, DateTimeKind.Utc)))
                // Worked out by RequisitionService from the applications and the JD
                .ForMember(d => d.HasJd, o => o.Ignore())
                .ForMember(d => d.Profiles, o => o.Ignore())
                .ForMember(d => d.InInterview, o => o.Ignore())
                .ForMember(d => d.Offers, o => o.Ignore())
                .ForMember(d => d.Filled, o => o.Ignore());

            // Job Descriptions (JD fields are null when the requisition has no JD yet)
            CreateMap<Requisition, JdListItemDto>()
                .ForMember(d => d.RecruiterName, o => o.MapFrom(s => s.Recruiter != null ? s.Recruiter.FullName : string.Empty))
                .ForMember(d => d.HasJd, o => o.MapFrom(s => s.JobDescription != null))
                .ForMember(d => d.JdFileName, o => o.MapFrom(s =>
                    s.JobDescription != null && s.JobDescription.JdDocument != null ? s.JobDescription.JdDocument.OriginalFileName : null))
                .ForMember(d => d.FilledFields, o => o.MapFrom(s => s.JobDescription == null ? 0 :
                    (string.IsNullOrWhiteSpace(s.JobDescription.ExperienceRequired) ? 0 : 1) +
                    (string.IsNullOrWhiteSpace(s.JobDescription.Qualification) ? 0 : 1) +
                    (string.IsNullOrWhiteSpace(s.JobDescription.BudgetRange) ? 0 : 1) +
                    (string.IsNullOrWhiteSpace(s.JobDescription.NoticePeriod) ? 0 : 1) +
                    (string.IsNullOrWhiteSpace(s.JobDescription.KeySkills) ? 0 : 1) +
                    (string.IsNullOrWhiteSpace(s.JobDescription.Responsibilities) ? 0 : 1)));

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

            // Profiles (resume and PAN are added by ProfileService from the Documents table)
            CreateMap<CandidateApplication, ProfileDto>()
                .ForMember(d => d.ExistingProfile, o => o.Ignore())
                .ForMember(d => d.OtherRequisitions, o => o.Ignore())
                .ForMember(d => d.FullName, o => o.MapFrom(s => s.Candidate.FullName))
                .ForMember(d => d.Mobile, o => o.MapFrom(s => s.Candidate.Mobile))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Candidate.Email))
                .ForMember(d => d.ExperienceYrs, o => o.MapFrom(s => s.Candidate.ExperienceYrs))
                .ForMember(d => d.Location, o => o.MapFrom(s => s.Candidate.Location))
                .ForMember(d => d.Qualification, o => o.MapFrom(s => s.Candidate.Qualification))
                .ForMember(d => d.CtcLpa, o => o.MapFrom(s => s.Candidate.CtcLpa))
                .ForMember(d => d.CurrentCompany, o => o.MapFrom(s => s.Candidate.CurrentCompany))
                .ForMember(d => d.ExpectedCtcLpa, o => o.MapFrom(s => s.Candidate.ExpectedCtcLpa))
                .ForMember(d => d.NoticePeriod, o => o.MapFrom(s => s.Candidate.NoticePeriod))
                .ForMember(d => d.LastWorkingDay, o => o.MapFrom(s => s.Candidate.LastWorkingDay))
                .ForMember(d => d.RelevantExperienceYrs, o => o.MapFrom(s => s.Candidate.RelevantExperienceYrs))
                .ForMember(d => d.PrimarySkills, o => o.MapFrom(s => s.Candidate.PrimarySkills))
                .ForMember(d => d.SecondarySkills, o => o.MapFrom(s => s.Candidate.SecondarySkills))
                .ForMember(d => d.PreferredLocation, o => o.MapFrom(s => s.Candidate.PreferredLocation))
                .ForMember(d => d.AlternateMobile, o => o.MapFrom(s => s.Candidate.AlternateMobile))
                .ForMember(d => d.YearOfPassing, o => o.MapFrom(s => (int?)s.Candidate.YearOfPassing))
                .ForMember(d => d.SourceId, o => o.MapFrom(s => (int)s.Candidate.SourceId))
                .ForMember(d => d.SourceName, o => o.MapFrom(s => s.Candidate.Source != null ? s.Candidate.Source.Name : string.Empty))
                .ForMember(d => d.Resume, o => o.Ignore())
                .ForMember(d => d.Pan, o => o.Ignore())
                .ForMember(d => d.AtsScore, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.MapFrom(s => DateTime.SpecifyKind(s.CreatedOn, DateTimeKind.Utc)));

            CreateMap<CandidateSource, CandidateSourceDto>();

            // Interview Pipeline
            CreateMap<CandidateApplication, PipelineItemDto>()
                .ForMember(d => d.CandidateName, o => o.MapFrom(s => s.Candidate.FullName))
                .ForMember(d => d.Mobile, o => o.MapFrom(s => s.Candidate.Mobile))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Candidate.Email))
                .ForMember(d => d.ReqCode, o => o.MapFrom(s => s.Requisition.ReqCode))
                .ForMember(d => d.Title, o => o.MapFrom(s => s.Requisition.Title))
                .ForMember(d => d.RecruiterUserId, o => o.MapFrom(s => s.Requisition.RecruiterUserId))
                .ForMember(d => d.RecruiterName, o => o.MapFrom(s => s.Requisition.Recruiter != null ? s.Requisition.Recruiter.FullName : string.Empty))
                .ForMember(d => d.RequisitionClientName, o => o.MapFrom(s => s.Requisition.ClientName))
                .ForMember(d => d.IsClientHire, o => o.MapFrom(s => s.Requisition.HireType == HireTypes.Client))
                .ForMember(d => d.StageId, o => o.MapFrom(s => s.StageId != null ? (int)s.StageId : 1))
                .ForMember(d => d.StageName, o => o.MapFrom(s => s.PipelineStage != null ? s.PipelineStage.Name : "Shortlisted"))
                .ForMember(d => d.Interviews, o => o.MapFrom(s => s.Interviews.OrderBy(i => i.Stage != null ? i.Stage.SortOrder : i.StageId).ThenBy(i => i.StageId)));

            CreateMap<Interview, InterviewDto>()
                .ForMember(d => d.RoundName, o => o.MapFrom(s => s.Stage != null ? s.Stage.Name : string.Empty));

            CreateMap<PipelineStage, PipelineStageDto>();

            // Users
            CreateMap<User, UserSummaryDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => RoleCodes.ToDisplayName(s.Role.RoleCode)));
            CreateMap<User, UserDetail>()
                .ForMember(d => d.RoleCode, o => o.MapFrom(s => s.Role.RoleCode));
        }
    }
}
