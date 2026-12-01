using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ClaimService.Application.DTOs;
using ClaimService.Application.IServices;
using System.Security.Claims;

namespace ClaimService.Api.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	[Authorize]
	public class ClaimsController : ControllerBase
	{
		private readonly IClaimService _claimService;

		public ClaimsController(IClaimService claimService)
		{
			_claimService = claimService;
		}

		private Guid GetUserId()
		{
			var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
				throw new UnauthorizedAccessException("Invalid user ID in token");
			return userId;
		}

		// POST /api/claims
		[HttpPost]
		public async Task<IActionResult> InitiateClaim([FromBody] InitiateClaimDTO dto)
		{
			var result = await _claimService.InitiateClaimAsync(dto, GetUserId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// GET /api/claims
		[HttpGet]
		public async Task<IActionResult> GetUserClaims([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
		{
			var result = await _claimService.GetUserClaimsAsync(GetUserId(), page, pageSize);
			return Ok(new { success = true, data = result });
		}

		// GET /api/claims/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetClaimById(Guid id)
		{
			var result = await _claimService.GetClaimByIdAsync(id, GetUserId());
			return Ok(new { success = true, data = result });
		}

		// POST /api/claims/{id}/submit
		[HttpPost("{id}/submit")]
		public async Task<IActionResult> SubmitClaim(Guid id)
		{
			var result = await _claimService.SubmitClaimAsync(id, GetUserId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/claims/{id}/documents
		[HttpPost("{id}/documents")]
		public async Task<IActionResult> UploadDocument(Guid id, IFormFile file)
		{
			var result = await _claimService.UploadDocumentAsync(id, file, GetUserId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// DELETE /api/claims/{id}/documents/{documentId}
		[HttpDelete("{id}/documents/{documentId}")]
		public async Task<IActionResult> DeleteDocument(Guid id, Guid documentId)
		{
			await _claimService.DeleteDocumentAsync(id, documentId, GetUserId());
			return Ok(new { success = true, message = "Document removed successfully" });
		}

		// GET /api/claims/{id}/documents
		[HttpGet("{id}/documents")]
		public async Task<IActionResult> GetClaimDocuments(Guid id)
		{
			var result = await _claimService.GetClaimDocumentsAsync(id, GetUserId());
			return Ok(new { success = true, data = result });
		}

		// GET /api/claims/{id}/documents/{documentId} — view inline
		[HttpGet("{id}/documents/{documentId}")]
		public async Task<IActionResult> ViewDocument(Guid id, Guid documentId)
		{
			var (stream, fileName, contentType) = await _claimService.ViewSingleDocumentAsync(documentId, id);
			Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
			return File(stream, contentType);
		}
	}
}
