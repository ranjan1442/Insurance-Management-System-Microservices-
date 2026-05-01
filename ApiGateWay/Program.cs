using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MMLib.SwaggerForOcelot.DependencyInjection;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text;

namespace ApiGateWay
{
	public class Program
	{
		public static void Main(string[] args)
		{
			var builder = WebApplication.CreateBuilder(args);

			// Load ocelot.json alongside appsettings.json
			builder.Configuration
				.SetBasePath(builder.Environment.ContentRootPath)
				.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
				.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true)
				.AddEnvironmentVariables();

			// CORS — allow Angular dev server
			builder.Services.AddCors(options =>
			{
				options.AddPolicy("AllowAngular", policy =>
				{
					policy
						.WithOrigins("http://localhost:4200")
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

			// SwaggerForOcelot — aggregates all downstream Swagger docs
			builder.Services.AddSwaggerForOcelot(builder.Configuration);

			builder.Services.AddOcelot(builder.Configuration);

			var app = builder.Build();

			// CORS must be before authentication and Ocelot
			app.UseCors("AllowAngular");

			app.UseAuthentication();
			app.UseAuthorization();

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
