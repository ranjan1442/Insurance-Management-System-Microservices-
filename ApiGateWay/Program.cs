using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MMLib.SwaggerForOcelot.DependencyInjection;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text;
using Serilog;

namespace ApiGateWay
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
					.Enrich.WithProperty("Service", "ApiGateway")
					.WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}")
					.WriteTo.File(
						path: logPath,
						rollingInterval: RollingInterval.Day,
						retainedFileCountLimit: 7,
						outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {Message:lj}{NewLine}{Exception}"
					);
			});

			// Load ocelot.json alongside appsettings.json
			builder.Configuration
				.SetBasePath(builder.Environment.ContentRootPath)
				.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
				.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
				.AddEnvironmentVariables();

			// CORS — allow Angular dev server on any localhost port
			builder.Services.AddCors(options =>
			{
				options.AddPolicy("AllowAngular", policy =>
				{
					policy
						.SetIsOriginAllowed(origin =>
						{
							var uri = new Uri(origin);
							return uri.Host == "localhost" || uri.Host == "127.0.0.1";
						})
						.AllowAnyHeader()
						.AllowAnyMethod()
						.AllowCredentials();
				});
			});

			// JWT validation at gateway level
			var jwtKey = builder.Configuration["Jwt:Key"]!;
			builder.Services
				.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
				.AddJwtBearer("Bearer", opt =>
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

			builder.Services.AddEndpointsApiExplorer();

			// SwaggerForOcelot — aggregates all downstream Swagger docs
			builder.Services.AddSwaggerForOcelot(builder.Configuration);

			builder.Services.AddOcelot(builder.Configuration);

			var app = builder.Build();

			// CORS must be before authentication and Ocelot
			app.UseCors("AllowAngular");

			app.UseAuthentication();
			app.UseAuthorization();
			app.UseSerilogRequestLogging();

			// Serves the aggregated Swagger UI at /swagger
			app.UseSwaggerForOcelotUI(options =>
			{
				options.PathToSwaggerGenerator = "/swagger/docs";
			});

			app.UseOcelot().Wait();
			app.Run();
		}
	}
}
