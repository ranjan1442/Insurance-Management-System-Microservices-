using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ClaimService.Api.Swagger
{
	/// <summary>
	/// Hides any controller route starting with /api/admin from ClaimService Swagger UI.
	/// These are internal service-to-service endpoints called only by AdminService via HTTP.
	/// They still function — just not visible to developers browsing ClaimService Swagger.
	/// </summary>
	public class InternalEndpointsFilter : IDocumentFilter
	{
		public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
		{
			var internalRoutes = swaggerDoc.Paths
				.Where(p => p.Key.StartsWith("/api/admin", StringComparison.OrdinalIgnoreCase))
				.Select(p => p.Key)
				.ToList();

			foreach (var route in internalRoutes)
				swaggerDoc.Paths.Remove(route);
		}
	}
}
