using Microsoft.EntityFrameworkCore;
using PolicyService.Application.Services;
using PolicyService.Domain.IRepositories;
using PolicyService.Infrastructure.BackgroundServices;
using PolicyService.Infrastructure.Persistence;
using PolicyService.Infrastructure.Repositories;
using PolicyService.Application.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using PolicyService.Api.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, config) =>
{
	config
		.ReadFrom.Configuration(ctx.Configuration)
		.Enrich.FromLogContext()
		.Enrich.WithProperty("Service", "PolicyService")
		.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
		.WriteTo.File(
			path: "logs/log-.txt",
			rollingInterval: RollingInterval.Day,
			retainedFileCountLimit: 7,
			outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
		);
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Accept enum strings case-insensitively e.g. "petrol", "PETROL", "Petrol"
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase, allowIntegerValues: true));
    });
builder.Services.AddEndpointsApiExplorer();


builder.Services.AddSwaggerGen(c =>
{
	c.SwaggerDoc("v1", new()
	{
		Title = "Policy Service API",
		Version = "v1"
	});

	// JWT support inside Swagger
	c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
	{
		Name = "Authorization",
		Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
		Scheme = "Bearer",
		BearerFormat = "JWT",
		In = Microsoft.OpenApi.Models.ParameterLocation.Header
	});

	c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
	{
		{
			new Microsoft.OpenApi.Models.OpenApiSecurityScheme
			{
				Reference = new Microsoft.OpenApi.Models.OpenApiReference
				{
					Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
					Id = "Bearer"
				}
			},
			Array.Empty<string>()
		}
	});
});

// DB
builder.Services.AddDbContext<PolicyDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("PolicyDbConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)
    ));

// DI
builder.Services.AddScoped<IPolicyRepository, PolicyRepository>();
builder.Services.AddScoped<IPolicyService, PolicyService.Application.Services.PolicyService>();
builder.Services.AddScoped<IPremiumCalculationService, PremiumCalculationService>();
builder.Services.AddScoped<IRazorpayService, PolicyService.Application.Services.RazorpayService>();

// Background service — auto-expires policies hourly
builder.Services.AddHostedService<PolicyExpiryService>();
// Background service — flips Active → PendingPayment when installment is due
builder.Services.AddHostedService<InstallmentDueService>();


//JWT-BEARER
var jwtKey = builder.Configuration["Jwt:Key"]!;

builder.Services.AddAuthentication(opt =>
{
	opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
	opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(opt =>
{
	opt.TokenValidationParameters = new TokenValidationParameters
	{
		ValidateIssuerSigningKey = true,
		IssuerSigningKey = new SymmetricSecurityKey(
			Encoding.UTF8.GetBytes(jwtKey)
		),

		ValidateIssuer = true,
		ValidIssuer = builder.Configuration["Jwt:Issuer"],

		ValidateAudience = true,
		ValidAudience = builder.Configuration["Jwt:Audience"],

		ValidateLifetime = true
	};
});

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseSerilogRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
