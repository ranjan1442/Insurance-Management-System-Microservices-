using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using ClaimService.Infrastructure.Persistance;
using ClaimService.Infrastructure.Repositories;
using ClaimService.Domain.IRepositories;
using ClaimService.Application.IServices;
using ClaimService.Application.Services;
using ClaimService.Api.Swagger;
using ClaimService.Api.Middleware;
using Serilog;

namespace ClaimService.Api
{
	public class Program
	{
		public static void Main(string[] args)
		{
			var builder = WebApplication.CreateBuilder(args);

			builder.Host.UseSerilog((ctx, config) =>
			{
				var logPath = Path.Combine(
					Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\")),
					"logs", "log-.txt");
				config
					.ReadFrom.Configuration(ctx.Configuration)
					.Enrich.FromLogContext()
					.Enrich.WithProperty("Service", "ClaimService")
					.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
					.WriteTo.File(
						path: logPath,
						rollingInterval: RollingInterval.Day,
						retainedFileCountLimit: 7,
						outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
					);
			});

			// Add DbContext
			builder.Services.AddDbContext<ClaimDbContext>(options =>
				options.UseSqlServer(
					builder.Configuration.GetConnectionString("ClaimDbConnection"),
					sqlOptions => sqlOptions.EnableRetryOnFailure(
						maxRetryCount: 5,
						maxRetryDelay: TimeSpan.FromSeconds(10),
						errorNumbersToAdd: null)
				));

			// Add Repository
			builder.Services.AddScoped<IClaimRepository, ClaimRepository>();

			// Add Services
			builder.Services.AddScoped<IClaimService, ClaimAppService>();

			// Add controllers
			builder.Services.AddControllers()
				.AddJsonOptions(options =>
				{
					options.JsonSerializerOptions.Converters.Add(
						new System.Text.Json.Serialization.JsonStringEnumConverter(
							System.Text.Json.JsonNamingPolicy.CamelCase, 
							allowIntegerValues: true));
				});

			builder.Services.AddEndpointsApiExplorer();

			builder.Services.AddSwaggerGen(c =>
			{
				c.SwaggerDoc("v1", new() { Title = "Claim Service API", Version = "v1" });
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

				// Hide internal /api/admin/* endpoints from ClaimService Swagger
				// These are called only by AdminService via HTTP — not public-facing
				c.DocumentFilter<InternalEndpointsFilter>();
			});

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
					IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
					ValidateIssuer = true,
					ValidIssuer = builder.Configuration["Jwt:Issuer"],
					ValidateAudience = true,
					ValidAudience = builder.Configuration["Jwt:Audience"],
					ValidateLifetime = true
				};
			});

			builder.Services.AddAuthorization();

			// Build app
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
		}
	}
}

