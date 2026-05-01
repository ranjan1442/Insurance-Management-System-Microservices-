using ClaimService.Application.DTOs;
using ClaimService.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ClaimService.Api.Controllers
{
	[Route("api/admin/claims")]
	[ApiController]
	[Authorize(Roles = "Admin")]
	public class AdminClaimsController : ControllerBase
	{
		private readonly IClaimService _claimService;

		public AdminClaimsController(IClaimService claimService)
		{
			_claimService = claimService;
		}

		private string GetAdminId() =>
			User.FindFirstValue(ClaimTypes.NameIdentifier)
				?? throw new UnauthorizedAccessException("Invalid admin token");

		// GET /api/admin/claims
		[HttpGet]
		public async Task<IActionResult> GetAllClaims([FromQuery] AdminClaimFilterDTO filter)
		{
			var result = await _claimService.AdminGetAllClaimsAsync(filter);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/claims/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetClaimById(Guid id)
		{
			var result = await _claimService.AdminGetClaimByIdAsync(id);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/claims/{id}/documents
		[HttpGet("{id}/documents")]
		public async Task<IActionResult> GetDocuments(Guid id)
		{
			var documents = await _claimService.GetClaimDocumentsAsync(id, Guid.Empty, isAdmin: true);
			return Ok(new { success = true, data = documents });
		}

		// GET /api/admin/claims/stats
		[HttpGet("stats")]
		public async Task<IActionResult> GetClaimStats()
		{
			var result = await _claimService.GetClaimStatsAsync();
			return Ok(new { success = true, data = result });
		}

		// POST /api/admin/claims/{id}/review
		[HttpPost("{id}/review")]
		public async Task<IActionResult> StartReview(Guid id)
		{
			var result = await _claimService.StartReviewAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/approve
		[HttpPost("{id}/approve")]
		public async Task<IActionResult> ApproveClaim(Guid id)
		{
			var result = await _claimService.ApproveClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/reject
		[HttpPost("{id}/reject")]
		public async Task<IActionResult> RejectClaim(Guid id, [FromBody] RejectClaimDTO dto)
		{
			var result = await _claimService.RejectClaimAsync(id, GetAdminId(), dto.RejectionReason);
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/close
		[HttpPost("{id}/close")]
		public async Task<IActionResult> CloseClaim(Guid id)
		{
			var result = await _claimService.CloseClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// GET /api/admin/claims/{id}/documents/download
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			var (stream, fileName) = await _claimService.DownloadClaimDocumentsAsync(id, Guid.Empty, isAdmin: true);
			var contentType = fileName.EndsWith(".zip") ? "application/zip" : GetContentType(fileName);
			return File(stream, contentType, fileName);
		}

		// GET /api/admin/claims/{id}/documents/{documentId}/view
		[HttpGet("{id}/documents/{documentId}/view")]
		public async Task<IActionResult> ViewDocument(Guid id, Guid documentId)
		{
			var (stream, fileName, contentType) = await _claimService.DownloadSingleDocumentAsync(documentId, id);
			Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
			return File(stream, contentType);
		}

		private static string GetContentType(string fileName) =>
			Path.GetExtension(fileName).ToLower() switch
			{
				".pdf" => "application/pdf",
				".jpg" or ".jpeg" => "image/jpeg",
				".png" => "image/png",
				_ => "application/octet-stream"
			};
	}
}
