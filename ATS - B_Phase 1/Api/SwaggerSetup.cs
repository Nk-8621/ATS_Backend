using Microsoft.OpenApi.Models;

namespace Ats.Api;

/// <summary>Swagger UI at /swagger (Development only), with the development sign-in header.</summary>
public static class SwaggerSetup
{
    public static IServiceCollection AddAtsSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "ATS API", Version = "v1" });

            var xml = Path.Combine(AppContext.BaseDirectory, "Ats.Api.xml");
            if (File.Exists(xml))
            {
                c.IncludeXmlComments(xml);
            }

            c.AddSecurityDefinition("DevUser", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                In = ParameterLocation.Header,
                Name = "X-User-Id",
                Description = "Development sign-in. User id: 1 = HR Manager, 2 = Anil, 3 = Priya, 4 = Kiran.",
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "DevUser" },
                    },
                    Array.Empty<string>()
                },
            });
        });
        return services;
    }

    public static WebApplication UseAtsSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        return app;
    }
}
