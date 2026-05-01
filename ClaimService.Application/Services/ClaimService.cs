using ClaimService.Application.DTOs;
using ClaimService.Application.IServices;
using ClaimService.Domain.Entities;
using ClaimService.Domain.Enums;
using ClaimService.Domain.IRepositories;
using Microsoft.AspNetCore.Http;
using System.IO.Compression;

namespace ClaimService.Application.Services
{
	public class ClaimAppService : IClaimService
	{
		private readonly IClaimRepository _claimRepository;

		// Allowed file types and max size (5 MB)
		private static readonly string[] AllowedContentTypes = { "application/pdf", "image/jpeg", "image/png", "image/jpg" };
		private const long MaxFileSizeBytes = 5 * 1024 * 1024;

		public ClaimAppService(IClaimRepository claimRepository)
		{
			_claimRepository = claimRepository;
		}

		/// <summary>
		/// Initiates a new claim (Draft → Submitted)
		/// Customer creates a claim for an active policy
		/// </summary>
		public async Task<InitiateClaimResponseDTO> InitiateClaimAsync(InitiateClaimDTO dto, Guid userId)
		{
			// Validate input
			if (dto == null)
				throw new ArgumentNullException(nameof(dto), "Claim data cannot be null");

			if (dto.PolicyId == Guid.Empty)
				throw new ArgumentException("PolicyId is required", nameof(dto.PolicyId));

			if (dto.ClaimAmount <= 0)
				throw new ArgumentException("Claim amount must be greater than zero", nameof(dto.ClaimAmount));

			if (string.IsNullOrWhiteSpace(dto.Reason))
				throw new ArgumentException("Reason is required", nameof(dto.Reason));

			// TODO: Validate policy exists and is Active (call PolicyService via HTTP or message queue)
			// For now, we'll assume policy validation happens at gateway level

			// Create new claim in Draft status
			var claim = new Claim
			{
				Id = Guid.NewGuid(),
				PolicyId = dto.PolicyId,
				UserId = userId,
				ClaimAmount = dto.ClaimAmount,
				Reason = dto.Reason,
				Description = dto.Description,
				Status = ClaimStatus.Draft,
				CreatedAt = DateTime.UtcNow
			};

			// Save to database
			await _claimRepository.AddClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new InitiateClaimResponseDTO
			{
				ClaimId = claim.Id,
				PolicyId = claim.PolicyId,
				ClaimAmount = claim.ClaimAmount,
				Status = claim.Status.ToString(),
				CreatedAt = claim.CreatedAt,
				Message = "Claim initiated successfully. You can now upload supporting documents."
			};
		}

		/// <summary>
		/// Get claim details (customer can only view their own claims)
		/// </summary>
		public async Task<ClaimDetailDTO> GetClaimByIdAsync(Guid claimId, Guid userId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			// Verify ownership
			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to view this claim");

			return MapToClaimDetailDTO(claim);
		}

		/// <summary>
		/// Get all claims of a user with pagination
		/// </summary>
		/// <summary>
		/// Get all claims of a user — returns flat list, no pagination wrapper
		/// </summary>
		public async Task<List<ClaimListDTO>> GetUserClaimsAsync(Guid userId, int page = 1, int pageSize = 10)
		{
			if (page < 1) page = 1;
			if (pageSize < 1) pageSize = 10;
			if (pageSize > 100) pageSize = 100;

			var claims = await _claimRepository.GetUserClaimsAsync(userId, page, pageSize);

			return claims.Select(c => new ClaimListDTO
			{
				ClaimId = c.Id,
				PolicyId = c.PolicyId,
				ClaimAmount = c.ClaimAmount,
				Status = c.Status.ToString(),
				CreatedAt = c.CreatedAt,
				SubmittedAt = c.SubmittedAt
			}).ToList();
		}

		/// <summary>
		/// Get claim status (track claim progress)
		/// </summary>
		//public async Task<ClaimDetailDTO> GetClaimStatusAsync(Guid claimId, Guid userId)
		//{
		//	return await GetClaimByIdAsync(claimId, userId);
		//}

		/// <summary>
		/// Wizard Step 2: Upload a document for a Draft claim
		/// </summary>
		public async Task<UploadDocumentResponseDTO> UploadDocumentAsync(Guid claimId, IFormFile file, Guid userId)
		{
			// Validate claim exists and belongs to user
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to upload documents for this claim");

			// Only allow uploads while claim is in Draft
			if (claim.Status != ClaimStatus.Draft)
				throw new InvalidOperationException("Documents can only be uploaded while the claim is in Draft status");

			// Validate file
			if (file == null || file.Length == 0)
				throw new ArgumentException("File is empty or not provided");

			if (file.Length > MaxFileSizeBytes)
				throw new ArgumentException("File size exceeds the 5 MB limit");

			if (!AllowedContentTypes.Contains(file.ContentType.ToLower()))
				throw new ArgumentException("Only PDF, JPG, and PNG files are allowed");

			// Build storage path: uploads/claims/{claimId}/
			var uploadFolder = Path.Combine("uploads", "claims", claimId.ToString());
			Directory.CreateDirectory(uploadFolder);

			// Unique stored file name to avoid collisions
			var storedFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
			var filePath = Path.Combine(uploadFolder, storedFileName);

			// Save file to disk
			using (var stream = new FileStream(filePath, FileMode.Create))
			{
				await file.CopyToAsync(stream);
			}

			// Save document record to DB
			var document = new ClaimDocument
			{
				Id = Guid.NewGuid(),
				ClaimId = claimId,
				FileName = file.FileName,
				StoredFileName = storedFileName,
				FilePath = filePath,
				ContentType = file.ContentType,
				FileSizeBytes = file.Length,
				UploadedAt = DateTime.UtcNow
			};

			await _claimRepository.AddDocumentAsync(document);

			// Update claim's UpdatedAt
			claim.UpdatedAt = DateTime.UtcNow;
			await _claimRepository.UpdateClaimAsync(claim);

			await _claimRepository.SaveChangesAsync();

			return new UploadDocumentResponseDTO
			{
				DocumentId = document.Id,
				ClaimId = claimId,
				FileName = document.FileName,
				ContentType = document.ContentType,
				FileSizeBytes = document.FileSizeBytes,
				UploadedAt = document.UploadedAt,
				Message = "Document uploaded successfully"
			};
		}

		/// <summary>
		/// Get all documents uploaded for a claim
		/// </summary>
		public async Task<List<ClaimDocumentDTO>> GetClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (!isAdmin && claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to view documents for this claim");

			var documents = await _claimRepository.GetDocumentsByClaimIdAsync(claimId);

			return documents.Select(d => new ClaimDocumentDTO
			{
				DocumentId = d.Id,
				FileName = d.FileName,
				ContentType = d.ContentType,
				FileSizeBytes = d.FileSizeBytes,
				UploadedAt = d.UploadedAt
			}).ToList();
		}

		/// <summary>
		/// Delete a document from a Draft claim (customer can only delete from their own claims)
		/// </summary>
		public async Task DeleteDocumentAsync(Guid claimId, Guid documentId, Guid userId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to delete documents from this claim");

			if (claim.Status != ClaimStatus.Draft)
				throw new InvalidOperationException("Documents can only be deleted while the claim is in Draft status");

			var document = await _claimRepository.GetDocumentByIdAsync(documentId)
				?? throw new KeyNotFoundException("Document not found");

			if (document.ClaimId != claimId)
				throw new InvalidOperationException("Document does not belong to this claim");

			// Delete the physical file from disk
			if (File.Exists(document.FilePath))
			{
				try { File.Delete(document.FilePath); }
				catch { /* Log but don't fail — DB record removal is more important */ }
			}

			// Remove from database
			await _claimRepository.DeleteDocumentAsync(document);
			await _claimRepository.SaveChangesAsync();
		}

		/// <summary>
		/// Wizard Step 3: Submit the claim (Draft → Submitted)
		/// Customer confirms and sends the claim for admin review.
		/// Requires at least one document to be uploaded.
		/// </summary>
		public async Task<SubmitClaimResponseDTO> SubmitClaimAsync(Guid claimId, Guid userId)
		{
			// Fetch claim with documents in one query
			var claim = await _claimRepository.GetClaimWithDocumentsAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to submit this claim");

			// Can only submit a Draft claim
			if (claim.Status != ClaimStatus.Draft)
				throw new InvalidOperationException($"Claim cannot be submitted. Current status is '{claim.Status}'. Only Draft claims can be submitted.");

			// Must have at least one document
			if (!claim.Documents.Any())
				throw new InvalidOperationException("At least one supporting document must be uploaded before submitting the claim");

			// Transition: Draft → Submitted
			claim.Status = ClaimStatus.Submitted;
			claim.SubmittedAt = DateTime.UtcNow;
			claim.UpdatedAt = DateTime.UtcNow;

			await _claimRepository.UpdateClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new SubmitClaimResponseDTO
			{
				ClaimId = claim.Id,
				Status = claim.Status.ToString(),
				SubmittedAt = claim.SubmittedAt!.Value,
				DocumentCount = claim.Documents.Count,
				Message = "Claim submitted successfully. It is now under review."
			};
		}

		// ── Admin operations ─────────────────────────────────────────────────

		/// <summary>
		/// Download all documents for a claim as a ZIP stream.
		/// - Customer: can only download their own claim's documents
		/// - Admin: isAdmin=true skips ownership check
		/// - Single document: returns the file directly (no ZIP)
		/// - Multiple documents: returns a ZIP archive
		/// </summary>
		public async Task<(Stream ZipStream, string FileName)> DownloadClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false)
		{
			var claim = await _claimRepository.GetClaimWithDocumentsAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			// Ownership check — skip for admin
			if (!isAdmin && claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to download documents for this claim");

			if (!claim.Documents.Any())
				throw new InvalidOperationException("No documents found for this claim");

			// Single document — return the file directly
			if (claim.Documents.Count == 1)
			{
				var doc = claim.Documents.First();

				if (!File.Exists(doc.FilePath))
					throw new FileNotFoundException($"File '{doc.FileName}' not found on server");

				var fileStream = new FileStream(doc.FilePath, FileMode.Open, FileAccess.Read);
				return (fileStream, doc.FileName);
			}

			// Multiple documents — bundle into a ZIP in memory
			var memoryStream = new MemoryStream();

			using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
			{
				foreach (var doc in claim.Documents)
				{
					if (!File.Exists(doc.FilePath))
						continue; // skip missing files, don't fail the whole download

					var entry = archive.CreateEntry(doc.FileName, CompressionLevel.Fastest);
					using var entryStream = entry.Open();
					using var fileStream = new FileStream(doc.FilePath, FileMode.Open, FileAccess.Read);
					await fileStream.CopyToAsync(entryStream);
				}
			}

			memoryStream.Position = 0;
			var zipFileName = $"claim_{claimId}_documents.zip";
			return (memoryStream, zipFileName);
		}





		public async Task<(Stream FileStream, string FileName, string ContentType)> DownloadSingleDocumentAsync(Guid documentId, Guid claimId)
		{
			var doc = await _claimRepository.GetDocumentByIdAsync(documentId)
				?? throw new KeyNotFoundException("Document not found");

			if (doc.ClaimId != claimId)
				throw new UnauthorizedAccessException("Document does not belong to this claim");

			if (!File.Exists(doc.FilePath))
				throw new FileNotFoundException($"File '{doc.FileName}' not found on server");

			var fileStream = new FileStream(doc.FilePath, FileMode.Open, FileAccess.Read);
			return (fileStream, doc.FileName, doc.ContentType);
		}

		public async Task<PagedResultDTO<AdminClaimListDTO>> AdminGetAllClaimsAsync(AdminClaimFilterDTO filter)
		{
			if (filter.Page < 1) filter.Page = 1;

			// If admin provided no filters, return everything (no pagination cap)
			// If filters are applied, enforce a reasonable page size cap
			if (!filter.IsEmpty && filter.PageSize == int.MaxValue)
				filter.PageSize = 10; // sensible default when filtering
			else if (filter.PageSize < 1)
				filter.PageSize = 10;

			var (items, totalCount) = await _claimRepository.GetAllClaimsFilteredAsync(
				filter.Status, filter.UserId, filter.FromDate, filter.ToDate,
				filter.Page, filter.PageSize);

			return new PagedResultDTO<AdminClaimListDTO>
			{
				Items = items.Select(c => new AdminClaimListDTO
				{
					ClaimId = c.Id,
					PolicyId = c.PolicyId,
					UserId = c.UserId,
					ClaimAmount = c.ClaimAmount,
					Reason = c.Reason,
					Status = c.Status.ToString(),
					CreatedAt = c.CreatedAt,
					SubmittedAt = c.SubmittedAt,
					UpdatedAt = c.UpdatedAt
				}).ToList(),
				TotalCount = totalCount,
				Page = filter.Page,
				PageSize = filter.PageSize
			};
		}

		public async Task<AdminClaimDetailDTO> AdminGetClaimByIdAsync(Guid claimId)
		{
			var claim = await _claimRepository.GetClaimWithDocumentsAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			return new AdminClaimDetailDTO
			{
				ClaimId = claim.Id,
				PolicyId = claim.PolicyId,
				UserId = claim.UserId,
				ClaimAmount = claim.ClaimAmount,
				Reason = claim.Reason,
				Description = claim.Description,
				Status = claim.Status.ToString(),
				CreatedAt = claim.CreatedAt,
				SubmittedAt = claim.SubmittedAt,
				UpdatedAt = claim.UpdatedAt,
				ApprovedAt = claim.ApprovedAt,
				RejectedAt = claim.RejectedAt,
				ApprovedBy = claim.ApprovedBy,
				RejectionReason = claim.RejectionReason,
				Documents = claim.Documents.Select(d => new ClaimDocumentDTO
				{
					DocumentId = d.Id,
					FileName = d.FileName,
					ContentType = d.ContentType,
					FileSizeBytes = d.FileSizeBytes,
					UploadedAt = d.UploadedAt
				}).ToList()
			};
		}

		public async Task<ClaimStatsDTO> GetClaimStatsAsync()
		{
			var (total, draft, submitted, underReview, approved, rejected, closed, totalAmount, approvedAmount)
				= await _claimRepository.GetClaimStatsAsync();

			return new ClaimStatsDTO
			{
				TotalClaims = total,
				DraftClaims = draft,
				SubmittedClaims = submitted,
				UnderReviewClaims = underReview,
				ApprovedClaims = approved,
				RejectedClaims = rejected,
				ClosedClaims = closed,
				TotalClaimAmount = totalAmount,
				ApprovedClaimAmount = approvedAmount
			};
		}

		public async Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.Status != ClaimStatus.Submitted)
				throw new InvalidOperationException($"Only Submitted claims can be moved to Under Review. Current status: '{claim.Status}'");

			claim.Status = ClaimStatus.UnderReview;
			claim.UpdatedAt = DateTime.UtcNow;

			await _claimRepository.UpdateClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new ClaimActionResponseDTO { ClaimId = claim.Id, Status = claim.Status.ToString(), Message = "Claim is now under review" };
		}

		public async Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.Status != ClaimStatus.UnderReview)
				throw new InvalidOperationException($"Only claims Under Review can be approved. Current status: '{claim.Status}'");

			claim.Status = ClaimStatus.Approved;
			claim.ApprovedAt = DateTime.UtcNow;
			claim.ApprovedBy = adminId;
			claim.UpdatedAt = DateTime.UtcNow;

			await _claimRepository.UpdateClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new ClaimActionResponseDTO { ClaimId = claim.Id, Status = claim.Status.ToString(), Message = "Claim approved successfully" };
		}

		public async Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason)
		{
			if (string.IsNullOrWhiteSpace(rejectionReason))
				throw new ArgumentException("Rejection reason is required");

			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.Status != ClaimStatus.UnderReview)
				throw new InvalidOperationException($"Only claims Under Review can be rejected. Current status: '{claim.Status}'");

			claim.Status = ClaimStatus.Rejected;
			claim.RejectedAt = DateTime.UtcNow;
			claim.RejectionReason = rejectionReason;
			claim.ApprovedBy = adminId;
			claim.UpdatedAt = DateTime.UtcNow;

			await _claimRepository.UpdateClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new ClaimActionResponseDTO { ClaimId = claim.Id, Status = claim.Status.ToString(), Message = "Claim rejected" };
		}

		public async Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.Status != ClaimStatus.Approved && claim.Status != ClaimStatus.Rejected)
				throw new InvalidOperationException($"Only Approved or Rejected claims can be closed. Current status: '{claim.Status}'");

			claim.Status = ClaimStatus.Closed;
			claim.UpdatedAt = DateTime.UtcNow;

			await _claimRepository.UpdateClaimAsync(claim);
			await _claimRepository.SaveChangesAsync();

			return new ClaimActionResponseDTO { ClaimId = claim.Id, Status = claim.Status.ToString(), Message = "Claim closed successfully" };
		}

		// Helper method to map Claim entity to ClaimDetailDTO
		private ClaimDetailDTO MapToClaimDetailDTO(Claim claim)
		{
			return new ClaimDetailDTO
			{
				ClaimId = claim.Id,
				PolicyId = claim.PolicyId,
				ClaimAmount = claim.ClaimAmount,
				Reason = claim.Reason,
				Description = claim.Description,
				Status = claim.Status.ToString(),
				CreatedAt = claim.CreatedAt,
				SubmittedAt = claim.SubmittedAt,
				UpdatedAt = claim.UpdatedAt,
				ApprovedAt = claim.ApprovedAt,
				RejectedAt = claim.RejectedAt,
				RejectionReason = claim.RejectionReason
			};
		}
	}
}
