using Ats.Api;
using Ats.Api.Logic.Extensions;
using Ats.Api.Middleware;
using Ats.Api.Repository;
using Ats.Api.Repository.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;

const string MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{ 
    Log.Information("Starting ATS API");

    builder.Host.UseSerilog((context, services, loggerConfig) =>
    {
        loggerConfig
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console();
    });

    var corsOrigins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(name: MyAllowSpecificOrigins, policy =>
        {
            policy.WithOrigins(corsOrigins);
            policy.AllowAnyHeader();
            policy.AllowAnyMethod();
        });
    });

    // Validation is done in Logic so every error uses the same { code, message, details, errors } body.
    builder.Services.AddControllers()
        .ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true);

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo { Title = "ATS API", Version = "v1" });

        options.AddSecurityDefinition("DevUser", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = DevHeaderAuthMiddleware.HeaderName,
            Description = "Development sign-in. User id: 1 = HR Manager, 2 = Anil, 3 = Priya, 4 = Kiran."
        });
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "DevUser"
                    }
                },
                new string[] { }
            }
        });
    });

    //Register Services
    builder.Services.AddAutoMapper(typeof(MappingProfile));
    builder.Services.AddAtsApiRepository(configuration);
    builder.Services.AddAtsApiLogic(configuration);

    var app = builder.Build();

    // Open the database connection and build the EF model at start-up, so the first screen doesn't wait for it.
    using (var scope = app.Services.CreateScope())
    {
        try
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.AnyAsync();
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Database warm-up failed; the first request will try again");
        }
    }

    app.UseSerilogRequestLogging(options =>
    {
        options.EnrichDiagnosticContext = (diag, httpContext) =>
        {
            diag.Set("TraceId", httpContext.TraceIdentifier);
            diag.Set("Path", httpContext.Request.Path.Value);
        };
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseRouting();
    app.UseCors(MyAllowSpecificOrigins);

    //Register in middleware
    if (app.Configuration.GetValue<bool>("DevAuth:Enabled"))
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("DevAuth (X-User-Id sign-in) must never be enabled outside Development.");
        }
        app.UseMiddleware<DevHeaderAuthMiddleware>();
    }
    app.UseAuthorization();
    app.MapControllers();

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
