using Infrastructure.Configuration;
using Infrastructure.Identity;
using Application.Authorization;
using Api.Middleware;
using Application.Audit;
using Infrastructure.Audit;
using Api.ProblemDetails;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<DatabaseOptions>()
	.Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.AddOptions<SecurityOptions>()
	.Bind(builder.Configuration.GetSection(SecurityOptions.SectionName));
builder.Services.AddDbContext<AppDbContext>(options =>
	options.UseNpgsql(builder.Configuration.GetConnectionString("Default")
		?? builder.Configuration["Database:ConnectionString"]));
	builder.Services.AddScoped<TenantScopeContext>();
	builder.Services.AddScoped<TenantScopeInterceptor>();
	builder.Services.AddScoped<IdentityContext>(serviceProvider =>
		IdentityContext.FromClaims(serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new System.Security.Claims.ClaimsPrincipal()));
	builder.Services.AddScoped<IMfaCapabilityAdapter, ClaimsMfaCapabilityAdapter>();
	builder.Services.AddScoped<AuthorizationEvaluator>();
	builder.Services.AddScoped<AuditOutboxRepository>();
	builder.Services.AddScoped<AuditWriter>();
	builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.UseMiddleware<ProblemDetailsMiddleware>();
app.UseMiddleware<AuthorizationMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();
