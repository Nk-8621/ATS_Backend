using Ats.Api.Logic.Abstractions;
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
            services.AddScoped<IScrenningCalling, ScreeningCallingService>();

            return services;
        }
    }
}
