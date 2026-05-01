using AdminService.Application.DTOs;
using AdminService.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AdminService.Api.Controllers
{
	[Route("api/admin/claims")]
	[ApiController]
	[Authorize(Roles = "Admin")]
	public class AdminClaimController : ControllerBase
	{
		private readonly IAdminClaimService _adminClaimService;

		public AdminClaimController(IAdminClaimService adminClaimService)
		{
			_adminClaimService = adminClaimService;
		}

		private string GetAdminId() =>
			User.FindFirstValue(ClaimTypes.NameIdentifier)
				?? throw new UnauthorizedAccessException("Invalid admin token");

		// GET /api/admin/claims
		[HttpGet]
		public async Task<IActionResult> GetAllClaims([FromQuery] AdminClaimFilterDTO filter)
		{
			var result = await _adminClaimService.GetAllClaimsAsync(filter);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/claims/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetClaimById(Guid id)
		{
			var result = await _adminClaimService.GetClaimByIdAsync(id);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/claims/{id}/documents
		[HttpGet("{id}/documents")]
		public async Task<IActionResult> GetDocuments(Guid id)
		{
			var result = await _adminClaimService.GetDocumentsByClaimIdAsync(id);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/claims/{id}/documents/download
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			var (stream, fileName, contentType) = await _adminClaimService.DownloadDocumentsAsync(id);
			return File(stream, contentType, fileName);
		}

		// GET /api/admin/claims/{id}/documents/{documentId}/view
		[HttpGet("{id}/documents/{documentId}/view")]
		public async Task<IActionResult> ViewDocument(Guid id, Guid documentId)
		{
			var (stream, fileName, contentType) = await _adminClaimService.ViewDocumentAsync(id, documentId);
			Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
			return File(stream, contentType);
		}

		// POST /api/admin/claims/{id}/review
		[HttpPost("{id}/review")]
		public async Task<IActionResult> StartReview(Guid id)
		{
			var result = await _adminClaimService.StartReviewAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/approve
		[HttpPost("{id}/approve")]
		public async Task<IActionResult> ApproveClaim(Guid id)
		{
			var result = await _adminClaimService.ApproveClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/reject
		[HttpPost("{id}/reject")]
		public async Task<IActionResult> RejectClaim(Guid id, [FromBody] RejectClaimRequestDTO dto)
		{
			var result = await _adminClaimService.RejectClaimAsync(id, GetAdminId(), dto.RejectionReason);
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/close
		[HttpPost("{id}/close")]
		public async Task<IActionResult> CloseClaim(Guid id)
		{
			var result = await _adminClaimService.CloseClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}
	}

	public class RejectClaimRequestDTO
	{
		public string RejectionReason { get; set; }
	}
}
