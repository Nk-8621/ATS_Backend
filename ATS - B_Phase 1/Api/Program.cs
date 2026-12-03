using Ats.Api;
using Ats.Api.Auth;
using Ats.Api.Middleware;
using Ats.Logic.Auth;
using Ats.Logic.Requisitions;
using Ats.Logic.Users;
using Ats.Repository.Data;
using Ats.Repository.InMemory;
using Ats.Repository.Requisitions;
using Ats.Repository.Users;

var builder = WebApplication.CreateBuilder(args);

// ---------- Api ----------
// Validation is done in Logic so every error uses the same { message, errors } body.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true);
builder.Services.AddAtsSwagger();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserAccessor, HttpCurrentUserAccessor>();

// ---------- Logic ----------
builder.Services.AddScoped<RequisitionService>();
builder.Services.AddScoped<UserService>();

// ---------- Repository ----------
// Storage: "SqlServer" (default) or "InMemory" (development without a database).
var storage = builder.Configuration["Storage"] ?? "SqlServer";
if (storage.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<InMemoryStore>();
    builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
    builder.Services.AddSingleton<IRequisitionRepository, InMemoryRequisitionRepository>();
}
else
{
    var connectionString = builder.Configuration.GetConnectionString("Ats") ?? string.Empty;
    builder.Services.AddSingleton<IDbConnectionFactory>(_ => new SqlConnectionFactory(connectionString));
    builder.Services.AddScoped<IUserRepository, SqlUserRepository>();
    builder.Services.AddScoped<IRequisitionRepository, SqlRequisitionRepository>();
}

var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseAtsSwagger();
}

app.UseCors();

if (app.Configuration.GetValue<bool>("DevAuth:Enabled"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("DevAuth (X-User-Id sign-in) must never be enabled outside Development.");
    }
    app.UseMiddleware<DevHeaderAuthMiddleware>();
}

app.MapControllers();

app.Logger.LogInformation("ATS API started. Storage: {Storage}", storage);
app.Run();
