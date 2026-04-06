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

		// GET /api/admin/claims?status=Submitted&page=1&pageSize=10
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

		// POST /api/admin/claims/{id}/review  →  Submitted → UnderReview
		[HttpPost("{id}/review")]
		public async Task<IActionResult> StartReview(Guid id)
		{
			var result = await _claimService.StartReviewAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/approve  →  UnderReview → Approved
		[HttpPost("{id}/approve")]
		public async Task<IActionResult> ApproveClaim(Guid id)
		{
			var result = await _claimService.ApproveClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/reject  →  UnderReview → Rejected
		[HttpPost("{id}/reject")]
		public async Task<IActionResult> RejectClaim(Guid id, [FromBody] RejectClaimDTO dto)
		{
			var result = await _claimService.RejectClaimAsync(id, GetAdminId(), dto.RejectionReason);
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// POST /api/admin/claims/{id}/close  →  Approved/Rejected → Closed
		[HttpPost("{id}/close")]
		public async Task<IActionResult> CloseClaim(Guid id)
		{
			var result = await _claimService.CloseClaimAsync(id, GetAdminId());
			return Ok(new { success = true, data = result, message = result.Message });
		}

		// GET /api/admin/claims/{id}/documents/download
		// Download all documents for a claim — single file or ZIP
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			try
			{
				// isAdmin: true — skip ownership check
				var (stream, fileName) = await _claimService.DownloadClaimDocumentsAsync(id, Guid.Empty, isAdmin: true);

				var contentType = fileName.EndsWith(".zip")
					? "application/zip"
					: GetContentType(fileName);

				return File(stream, contentType, fileName);
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (FileNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while downloading documents" });
			}
		}

		private static string GetContentType(string fileName)
		{
			var ext = Path.GetExtension(fileName).ToLower();
			return ext switch
			{
				".pdf" => "application/pdf",
				".jpg" or ".jpeg" => "image/jpeg",
				".png" => "image/png",
				_ => "application/octet-stream"
			};
		}
	}
}
