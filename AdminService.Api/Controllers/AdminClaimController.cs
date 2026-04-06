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

		/// <summary>
		/// GET /api/admin/claims?status=Submitted&page=1&pageSize=10
		/// List all claims with optional filters
		/// </summary>
		[HttpGet]
		public async Task<IActionResult> GetAllClaims([FromQuery] AdminClaimFilterDTO filter)
		{
			try
			{
				var result = await _adminClaimService.GetAllClaimsAsync(filter);
				return Ok(new { success = true, data = result });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving claims" });
			}
		}


		/// <summary>
		/// GET /api/admin/claims/{id}
		/// Full claim detail with documents
		/// </summary>
		[HttpGet("{id}")]
		public async Task<IActionResult> GetClaimById(Guid id)
		{
			try
			{
				var result = await _adminClaimService.GetClaimByIdAsync(id);
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving the claim" });
			}
		}

		/// <summary>
		/// GET /api/admin/claims/{id}/documents
		/// List all documents for a claim
		/// </summary>
		[HttpGet("{id}/documents")]
		public async Task<IActionResult> GetDocuments(Guid id)
		{
			try
			{
				var result = await _adminClaimService.GetDocumentsByClaimIdAsync(id);
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving documents" });
			}
		}

		/// <summary>
		/// GET /api/admin/claims/{id}/documents/download
		/// Download all documents — single file or ZIP, proxied from ClaimService
		/// </summary>
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			try
			{
				var (stream, fileName, contentType) = await _adminClaimService.DownloadDocumentsAsync(id);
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
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while downloading documents" });
			}
		}



		/// <summary>
		/// POST /api/admin/claims/{id}/review
		/// Submitted → UnderReview
		/// </summary>
		[HttpPost("{id}/review")]
		public async Task<IActionResult> StartReview(Guid id)
		{
			try
			{
				var result = await _adminClaimService.StartReviewAsync(id, GetAdminId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred" });
			}
		}

		/// <summary>
		/// POST /api/admin/claims/{id}/approve
		/// UnderReview → Approved
		/// </summary>
		[HttpPost("{id}/approve")]
		public async Task<IActionResult> ApproveClaim(Guid id)
		{
			try
			{
				var result = await _adminClaimService.ApproveClaimAsync(id, GetAdminId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred" });
			}
		}

		/// <summary>
		/// POST /api/admin/claims/{id}/reject
		/// UnderReview → Rejected
		/// </summary>
		[HttpPost("{id}/reject")]
		public async Task<IActionResult> RejectClaim(Guid id, [FromBody] RejectClaimRequestDTO dto)
		{
			try
			{
				var result = await _adminClaimService.RejectClaimAsync(id, GetAdminId(), dto.RejectionReason);
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (ArgumentException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred" });
			}
		}

		/// <summary>
		/// POST /api/admin/claims/{id}/close
		/// Approved/Rejected → Closed
		/// </summary>
		[HttpPost("{id}/close")]
		public async Task<IActionResult> CloseClaim(Guid id)
		{
			try
			{
				var result = await _adminClaimService.CloseClaimAsync(id, GetAdminId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred" });
			}
		}
	}

	// Inline DTO for reject body
	public class RejectClaimRequestDTO
	{
		public string RejectionReason { get; set; }
	}
}
