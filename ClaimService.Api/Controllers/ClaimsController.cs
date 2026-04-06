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

		/// <summary>
		/// Extract UserId from JWT token
		/// </summary>
		private Guid GetUserId()
		{
			var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
			if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
				throw new UnauthorizedAccessException("Invalid user ID in token");
			return userId;
		}

		/// <summary>
		/// POST /api/claims
		/// Initiate a new claim (Draft status)
		/// </summary>
		[HttpPost("Initiate_Claim")]
		public async Task<IActionResult> InitiateClaim([FromBody] InitiateClaimDTO dto)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.InitiateClaimAsync(dto, userId);
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (ArgumentException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException ex)
			{
				return Unauthorized(new { success = false, message = ex.Message });
			}
			catch (Exception ex)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while initiating the claim" });
			}
		}

		/// <summary>
		/// GET /api/claims/{id}
		/// Get claim details
		/// </summary>
		[HttpGet("{id}/GetClaimStatus")]
		public async Task<IActionResult> GetClaimStatusById(Guid id)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.GetClaimByIdAsync(id, userId);
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException ex)
			{
				return Forbid();
			}
			catch (Exception ex)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving the claim" });
			}
		}

		/// <summary>
		/// GET /api/claims
		/// Get all claims of the user with pagination
		/// </summary>
		[HttpGet("Get_All_Claims")]
		public async Task<IActionResult> GetUserClaims([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.GetUserClaimsAsync(userId, page, pageSize);
				return Ok(new { success = true, data = result });
			}
			catch (Exception ex)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving claims" });
			}
		}

		/// <summary>
		/// POST /api/claims/{id}/documents
		/// Upload a document for a Draft claim (Wizard Step 2)
		/// </summary>
		[HttpPost("{id}/Upload_Documents")]
		public async Task<IActionResult> UploadDocument(Guid id, IFormFile file)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.UploadDocumentAsync(id, file, userId);
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException)
			{
				return Forbid();
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (ArgumentException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while uploading the document" });
			}
		}

		/// <summary>
		/// GET /api/claims/{id}/documents
		/// Get all documents uploaded for a claim
		/// </summary>
		[HttpGet("{id}/Get_Documents")]
		public async Task<IActionResult> GetClaimDocuments(Guid id)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.GetClaimDocumentsAsync(id, userId);
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException)
			{
				return Forbid();
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while retrieving documents" });
			}
		}

		/// <summary>
		/// GET /api/claims/{id}/documents/download
		/// Download all documents for a claim.
		/// Single doc → raw file. Multiple docs → ZIP archive.
		/// </summary>
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			try
			{
				var userId = GetUserId();
				var (stream, fileName) = await _claimService.DownloadClaimDocumentsAsync(id, userId, isAdmin: false);

				var contentType = fileName.EndsWith(".zip")
					? "application/zip"
					: GetContentType(fileName);

				return File(stream, contentType, fileName);
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException)
			{
				return Forbid();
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
		[HttpPost("{id}/Submit_Claim")]
		public async Task<IActionResult> SubmitClaim(Guid id)
		{
			try
			{
				var userId = GetUserId();
				var result = await _claimService.SubmitClaimAsync(id, userId);
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)
			{
				return NotFound(new { success = false, message = ex.Message });
			}
			catch (UnauthorizedAccessException)
			{
				return Forbid();
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(new { success = false, message = ex.Message });
			}
			catch (Exception)
			{
				return StatusCode(500, new { success = false, message = "An error occurred while submitting the claim" });
			}
		}
	}
}
