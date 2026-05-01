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
			try
			{
				var result = await _claimService.InitiateClaimAsync(dto, GetUserId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (ArgumentException ex)         { return BadRequest(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
		}

		// GET /api/claims
		[HttpGet]
		public async Task<IActionResult> GetUserClaims([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
		{
			try
			{
				var result = await _claimService.GetUserClaimsAsync(GetUserId(), page, pageSize);
				return Ok(new { success = true, data = result });
			}
			catch (Exception ex) { return StatusCode(500, new { message = ex.Message }); }
		}

		// GET /api/claims/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetClaimById(Guid id)
		{
			try
			{
				var result = await _claimService.GetClaimByIdAsync(id, GetUserId());
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)      { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
		}

		// POST /api/claims/{id}/submit
		[HttpPost("{id}/submit")]
		public async Task<IActionResult> SubmitClaim(Guid id)
		{
			try
			{
				var result = await _claimService.SubmitClaimAsync(id, GetUserId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)      { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
		}

		// POST /api/claims/{id}/documents
		[HttpPost("{id}/documents")]
		public async Task<IActionResult> UploadDocument(Guid id, IFormFile file)
		{
			try
			{
				var result = await _claimService.UploadDocumentAsync(id, file, GetUserId());
				return Ok(new { success = true, data = result, message = result.Message });
			}
			catch (KeyNotFoundException ex)      { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (ArgumentException ex)         { return BadRequest(new { message = ex.Message }); }
			catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
		}

		// DELETE /api/claims/{id}/documents/{documentId}
		[HttpDelete("{id}/documents/{documentId}")]
		public async Task<IActionResult> DeleteDocument(Guid id, Guid documentId)
		{
			try
			{
				await _claimService.DeleteDocumentAsync(id, documentId, GetUserId());
				return Ok(new { success = true, message = "Document removed successfully" });
			}
			catch (KeyNotFoundException ex)       { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)   { return Forbid(); }
			catch (InvalidOperationException ex)  { return BadRequest(new { message = ex.Message }); }
		}

		// GET /api/claims/{id}/documents
		[HttpGet("{id}/documents")]
		public async Task<IActionResult> GetClaimDocuments(Guid id)
		{
			try
			{
				var result = await _claimService.GetClaimDocumentsAsync(id, GetUserId());
				return Ok(new { success = true, data = result });
			}
			catch (KeyNotFoundException ex)     { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException) { return Forbid(); }
			catch (Exception ex)                { return StatusCode(500, new { message = ex.Message }); }
		}

		// GET /api/claims/{id}/documents/{documentId}
		[HttpGet("{id}/documents/{documentId}")]
		public async Task<IActionResult> ViewDocument(Guid id, Guid documentId)
		{
			try
			{
				var (stream, fileName, contentType) = await _claimService.DownloadSingleDocumentAsync(documentId, id);
				// inline disposition so browser opens it instead of downloading
				Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
				return File(stream, contentType);
			}
			catch (KeyNotFoundException ex)      { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (FileNotFoundException ex)     { return NotFound(new { message = ex.Message }); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
		}

		// GET /api/claims/{id}/documents/download
		[HttpGet("{id}/documents/download")]
		public async Task<IActionResult> DownloadDocuments(Guid id)
		{
			try
			{
				var (stream, fileName) = await _claimService.DownloadClaimDocumentsAsync(id, GetUserId(), isAdmin: false);
				var contentType = fileName.EndsWith(".zip") ? "application/zip" : GetContentType(fileName);
				return File(stream, contentType, fileName);
			}
			catch (KeyNotFoundException ex)      { return NotFound(new { message = ex.Message }); }
			catch (UnauthorizedAccessException)  { return Forbid(); }
			catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
			catch (Exception ex)                 { return StatusCode(500, new { message = ex.Message }); }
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
