using System.Text;
using AuthService.Api.DTOs;
using AuthService.Api.Middleware;
using AuthService.Application.IServices;
using AuthService.Application.Services;
using AuthService.Domain.IRepositories;
using AuthService.Infrastructure.Identity;
using AuthService.Infrastructure.Persistance;
using AuthService.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace AuthService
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
					.Enrich.WithProperty("Service", "AuthService")
					.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
					.WriteTo.File(
						path: logPath,
						rollingInterval: RollingInterval.Day,
						retainedFileCountLimit: 7,
						outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
					);
			});

			builder.Services.AddControllers()
				.AddJsonOptions(options =>
				{
					options.JsonSerializerOptions.PropertyNamingPolicy = null;
				});

			builder.Services.AddEndpointsApiExplorer();

			builder.Services.AddSwaggerGen(c =>
			{
				c.SwaggerDoc("v1", new() { Title = "Auth Service API", Version = "v1" });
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

			builder.Services.AddDbContext<UserDbContext>(options =>
				options.UseSqlServer(builder.Configuration.GetConnectionString("UserDbConnection")));

			builder.Services.AddIdentity<ApplicationUser, ApplicationRole>()
				.AddEntityFrameworkStores<UserDbContext>()
				.AddDefaultTokenProviders();

			// DI
			builder.Services.AddScoped<IUserRepository, UserRepository>();
			builder.Services.AddScoped<IUserService, UserService>();
			builder.Services.AddScoped<IEmailService, EmailService>();

			// JWT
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
				opt.Events = new JwtBearerEvents
				{
					OnForbidden = async context =>
					{
						context.Response.ContentType = "application/json";
						context.Response.StatusCode = 403;
						await context.Response.WriteAsJsonAsync(
							ApiResponse<string>.FailResponse("You do not have permission to access this resource.")
						);
					},
					OnChallenge = async context =>
					{
						context.HandleResponse();
						context.Response.ContentType = "application/json";
						context.Response.StatusCode = 401;
						await context.Response.WriteAsJsonAsync(
							ApiResponse<string>.FailResponse("You are not authenticated. Please login.")
						);
					}
				};
			});

			builder.Services.AddAuthorization();

			builder.Services.AddCors(opt =>
				opt.AddDefaultPolicy(policy =>
					policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()
				)
			);

			var app = builder.Build();

			if (app.Environment.IsDevelopment())
			{
				app.UseSwagger();
				app.UseSwaggerUI();
			}

			app.UseMiddleware<GlobalExceptionMiddleware>();
			app.UseCors();
			app.UseHttpsRedirection();
			app.UseSerilogRequestLogging();
			app.UseAuthentication();
			app.UseAuthorization();
			app.MapControllers();
			app.Run();
		}
	}
}