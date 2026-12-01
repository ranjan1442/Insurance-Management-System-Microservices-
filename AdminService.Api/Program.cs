using AdminService.Application.IClients;
using AdminService.Application.IServices;
using AdminService.Application.Services;
using AdminService.Infrastructure.Clients;
using AdminService.Api.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Serilog;

namespace AdminService.Api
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
					.Enrich.WithProperty("Service", "AdminService")
					.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
					.WriteTo.File(
						path: logPath,
						rollingInterval: RollingInterval.Day,
						retainedFileCountLimit: 7,
						outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
					);
			});

			// HttpClient for ClaimService
			builder.Services.AddHttpClient<IClaimServiceClient, ClaimServiceClient>(client =>
			{
				client.BaseAddress = new Uri(builder.Configuration["Services:ClaimService"]!);
			});

			// HttpClient for PolicyService
			builder.Services.AddHttpClient<IPolicyServiceClient, PolicyServiceClient>(client =>
			{
				client.BaseAddress = new Uri(builder.Configuration["Services:PolicyService"]!);
			});

			// HttpClient for AuthService
			builder.Services.AddHttpClient<IAuthServiceClient, AuthServiceClient>(client =>
			{
				client.BaseAddress = new Uri(builder.Configuration["Services:AuthService"]!);
			});

			// Required to access the incoming HTTP request inside clients
			builder.Services.AddHttpContextAccessor();

			// Application services
			builder.Services.AddScoped<IAdminClaimService, AdminClaimService>();
			builder.Services.AddScoped<IAdminPolicyService, AdminPolicyService>();
			builder.Services.AddScoped<IAdminUserService, AdminUserService>();
			builder.Services.AddScoped<IAdminReportService, AdminReportService>();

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
				c.SwaggerDoc("v1", new() { Title = "Admin Service API", Version = "v1" });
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

			builder.Services.AddCors(opt =>
				opt.AddDefaultPolicy(policy =>
					policy.AllowAnyOrigin()
					      .AllowAnyMethod()
					      .AllowAnyHeader()
					      .WithExposedHeaders("Content-Disposition", "Content-Type")
				)
			);

			var app = builder.Build();

			if (app.Environment.IsDevelopment())
			{
				app.UseSwagger();
				app.UseSwaggerUI();
			}

			app.UseCors();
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
