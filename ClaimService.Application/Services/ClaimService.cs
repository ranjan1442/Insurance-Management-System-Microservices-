using ClaimService.Application.DTOs;
using ClaimService.Application.IServices;
using ClaimService.Domain.Entities;
using ClaimService.Domain.Enums;
using ClaimService.Domain.IRepositories;
using Microsoft.AspNetCore.Http;

namespace ClaimService.Application.Services
{
	public class ClaimAppService : IClaimService
	{
		private readonly IClaimRepository _claimRepository;

		private static readonly string[] AllowedContentTypes = { "application/pdf", "image/jpeg", "image/png", "image/jpg" };
		private const long MaxFileSizeBytes = 5 * 1024 * 1024;

		public ClaimAppService(IClaimRepository claimRepository)
		{
			_claimRepository = claimRepository;
		}

		public async Task<InitiateClaimResponseDTO> InitiateClaimAsync(InitiateClaimDTO dto, Guid userId)
		{
			if (dto == null)
				throw new ArgumentNullException(nameof(dto), "Claim data cannot be null");

			if (dto.PolicyId == Guid.Empty)
				throw new ArgumentException("PolicyId is required", nameof(dto.PolicyId));

			if (dto.ClaimAmount <= 0)
				throw new ArgumentException("Claim amount must be greater than zero", nameof(dto.ClaimAmount));

			if (string.IsNullOrWhiteSpace(dto.Reason))
				throw new ArgumentException("Reason is required", nameof(dto.Reason));

			var hasActiveClaim = await _claimRepository.HasActiveClaimForPolicyAsync(dto.PolicyId, userId);
			if (hasActiveClaim)
				throw new InvalidOperationException("A claim already exists for this policy. You cannot file another claim until the existing one is resolved (Rejected or Closed).");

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

		public async Task<ClaimDetailDTO> GetClaimByIdAsync(Guid claimId, Guid userId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to view this claim");

			return MapToClaimDetailDTO(claim);
		}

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

		public async Task<UploadDocumentResponseDTO> UploadDocumentAsync(Guid claimId, IFormFile file, Guid userId)
		{
			var claim = await _claimRepository.GetClaimByIdAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to upload documents for this claim");

			if (claim.Status != ClaimStatus.Draft)
				throw new InvalidOperationException("Documents can only be uploaded while the claim is in Draft status");

			if (file == null || file.Length == 0)
				throw new ArgumentException("File is empty or not provided");

			if (file.Length > MaxFileSizeBytes)
				throw new ArgumentException("File size exceeds the 5 MB limit");

			if (!AllowedContentTypes.Contains(file.ContentType.ToLower()))
				throw new ArgumentException("Only PDF, JPG, and PNG files are allowed");

			var uploadFolder = Path.Combine("uploads", "claims", claimId.ToString());
			Directory.CreateDirectory(uploadFolder);

			var storedFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
			var filePath = Path.Combine(uploadFolder, storedFileName);

			using (var stream = new FileStream(filePath, FileMode.Create))
			{
				await file.CopyToAsync(stream);
			}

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

			if (File.Exists(document.FilePath))
			{
				try { File.Delete(document.FilePath); }
				catch { }
			}

			await _claimRepository.DeleteDocumentAsync(document);
			await _claimRepository.SaveChangesAsync();
		}

		public async Task<SubmitClaimResponseDTO> SubmitClaimAsync(Guid claimId, Guid userId)
		{
			var claim = await _claimRepository.GetClaimWithDocumentsAsync(claimId)
				?? throw new KeyNotFoundException("Claim not found");

			if (claim.UserId != userId)
				throw new UnauthorizedAccessException("You are not authorized to submit this claim");

			if (claim.Status != ClaimStatus.Draft)
				throw new InvalidOperationException($"Claim cannot be submitted. Current status is '{claim.Status}'. Only Draft claims can be submitted.");

			if (!claim.Documents.Any())
				throw new InvalidOperationException("At least one supporting document must be uploaded before submitting the claim");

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

		public async Task<(Stream FileStream, string FileName, string ContentType)> ViewSingleDocumentAsync(Guid documentId, Guid claimId)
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

			if (!filter.IsEmpty && filter.PageSize == int.MaxValue)
				filter.PageSize = 10;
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
