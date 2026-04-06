using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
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

			// JWT validation — gateway validates the token before forwarding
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
			builder.Services.AddOcelot(builder.Configuration);

			var app = builder.Build();

			app.UseAuthentication();
			app.UseAuthorization();
			app.UseOcelot().Wait();
			app.Run();
		}
	}
}
