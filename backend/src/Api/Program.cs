using Infrastructure.Configuration;
using Infrastructure.Identity;
using Application.Authorization;
using Api.Middleware;
using Application.Audit;
using Infrastructure.Audit;
using Api.ProblemDetails;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Application.Common;
using Application.Users;
using Api.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
	.AddOpenIdConnect(options =>
	{
		options.Authority = builder.Configuration["Identity:Authority"] ?? "https://idp.example";
		options.ClientId = builder.Configuration["Identity:ClientId"] ?? "user-access-management";
		options.ResponseType = "code";
		options.SaveTokens = false;
	});
builder.Services.AddAuthorization();

builder.Services.AddOptions<DatabaseOptions>()
	.Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName));
builder.Services.AddOptions<SecurityOptions>()
	.Bind(builder.Configuration.GetSection(SecurityOptions.SectionName));
builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
	options.UseNpgsql(builder.Configuration.GetConnectionString("Default")
		?? builder.Configuration["Database:ConnectionString"])
		.AddInterceptors(serviceProvider.GetRequiredService<TenantScopeInterceptor>()));
	builder.Services.AddScoped<TenantScopeContext>();
	builder.Services.AddScoped<TenantScopeInterceptor>();
	builder.Services.AddScoped<IdentityContext>(serviceProvider =>
		IdentityContext.FromClaims(serviceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new System.Security.Claims.ClaimsPrincipal()));
	builder.Services.AddScoped<IMfaCapabilityAdapter, ClaimsMfaCapabilityAdapter>();
	builder.Services.AddScoped<AuthorizationEvaluator>();
	builder.Services.AddScoped<CommandTransaction>();
	builder.Services.AddScoped<IdempotencyService>();
	builder.Services.AddScoped<ConcurrencyService>();
	builder.Services.AddScoped<AuditOutboxRepository>();
	builder.Services.AddScoped<AuditWriter>();
	builder.Services.AddScoped<UserLifecycleService>();
	builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantScopeMiddleware>();
app.UseMiddleware<ProblemDetailsMiddleware>();
app.UseMiddleware<AuthorizationMiddleware>();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapUserEndpoints();

app.Run();
