using ClaimService.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace ClaimService.Application.IServices
{
	public interface IClaimService
	{
		// Wizard Step 1: Initiate Claim → Status = Draft
		Task<InitiateClaimResponseDTO> InitiateClaimAsync(InitiateClaimDTO dto, Guid userId);

		// Wizard Step 2: Upload Documents (claim stays in Draft)
		Task<UploadDocumentResponseDTO> UploadDocumentAsync(Guid claimId, IFormFile file, Guid userId);
		Task<List<ClaimDocumentDTO>> GetClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false);
		Task DeleteDocumentAsync(Guid claimId, Guid documentId, Guid userId);

		// Download all documents for a claim as a ZIP
		Task<(Stream ZipStream, string FileName)> DownloadClaimDocumentsAsync(Guid claimId, Guid userId, bool isAdmin = false);

		// Download a single document by ID for viewing
		Task<(Stream FileStream, string FileName, string ContentType)> DownloadSingleDocumentAsync(Guid documentId, Guid claimId);

		// Wizard Step 3: Submit Claim → Status = Submitted
		Task<SubmitClaimResponseDTO> SubmitClaimAsync(Guid claimId, Guid userId);

		// Get Claim Details
		Task<ClaimDetailDTO> GetClaimByIdAsync(Guid claimId, Guid userId);

		// Get All Claims of User — flat list, no pagination wrapper
		Task<List<ClaimListDTO>> GetUserClaimsAsync(Guid userId, int page = 1, int pageSize = 10);

		// ── Admin operations ──────────────────────────────────────────────────
		Task<PagedResultDTO<AdminClaimListDTO>> AdminGetAllClaimsAsync(AdminClaimFilterDTO filter);
		Task<AdminClaimDetailDTO> AdminGetClaimByIdAsync(Guid claimId);
		Task<ClaimStatsDTO> GetClaimStatsAsync();
		Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId);
		Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId);
		Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason);
		Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId);
	}
}
