using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Options;
using Ats.Api.Logic.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ats.Api.Logic.Extensions
{
    public static class RegistrationExtensions
    {
        public static IServiceCollection AddAtsApiLogic(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IRequisitionService, RequisitionService>();
            services.AddScoped<IJobDescriptionService, JobDescriptionService>();
            services.AddScoped<IProfileService, ProfileService>();
            services.AddScoped<IPipelineService, PipelineService>();

            services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
            services.AddSingleton<IFileStorageService, LocalFileStorageService>();
            services.AddScoped<IScreeningCallingService, ScreeningCallingService>();
            services.AddScoped<IAtsScoreService, AtsScoreService>();
            services.AddScoped<IInterviewService, InterviewService>();
            services.AddScoped<ICandidateService, CandidateService>();
            services.AddScoped<IKpiService, KpiService>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IResumeExtractService, ResumeExtractService>();
            services.Configure<AtsScoringOptions>(configuration.GetSection(AtsScoringOptions.SectionName));
            services.Configure<DsScoringOptions>(configuration.GetSection(DsScoringOptions.SectionName));
            services.AddHttpClient<IDsScoringClient, DsScoringClient>((sp, http) =>
            {
                var ds = configuration.GetSection(DsScoringOptions.SectionName).Get<DsScoringOptions>() ?? new DsScoringOptions();
                http.Timeout = TimeSpan.FromSeconds(Math.Clamp(ds.TimeoutSeconds, 3, 120));
            });

            return services;
        }
    }
}
