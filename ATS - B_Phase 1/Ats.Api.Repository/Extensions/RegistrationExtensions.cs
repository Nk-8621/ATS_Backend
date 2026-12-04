using Ats.Api.Repository.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ats.Api.Repository.Extensions
{
    public static class RegistrationExtensions
    {
        public static IServiceCollection AddAtsApiRepository(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<AtsApiDataOptions>(configuration.GetSection(AtsApiDataOptions.SectionName));
            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
            {
                var opt = serviceProvider.GetRequiredService<IOptions<AtsApiDataOptions>>().Value;
                var connectionString = string.IsNullOrWhiteSpace(opt.ConnectionString)
                    ? configuration.GetConnectionString("Ats")
                    : opt.ConnectionString;

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("Connection string 'Ats' is missing. Set ConnectionStrings:Ats in appsettings.Development.json.");
                }

                options.UseSqlServer(connectionString, op => op.CommandTimeout(90));
                options.EnableDetailedErrors();
                options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
            });
            services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
            return services;
        }
    }
}
