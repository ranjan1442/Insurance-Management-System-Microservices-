using AdminService.Application.DTOs;

namespace AdminService.Application.IServices
{
	public interface IAdminClaimService
	{
		// List all claims with filters
		Task<PagedResultDTO<AdminClaimListDTO>> GetAllClaimsAsync(AdminClaimFilterDTO filter);

		// Full claim detail with documents
		Task<AdminClaimDetailDTO> GetClaimByIdAsync(Guid claimId);

		// Documents list for a claim
		Task<List<AdminClaimDocumentDTO>> GetDocumentsByClaimIdAsync(Guid claimId);

		// Download all documents as file or ZIP — proxied from ClaimService
		Task<(Stream Stream, string FileName, string ContentType)> DownloadDocumentsAsync(Guid claimId);
		Task<(Stream Stream, string FileName, string ContentType)> ViewDocumentAsync(Guid claimId, Guid documentId);

		// Submitted → UnderReview
		Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId);

		// UnderReview → Approved
		Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId);

		// UnderReview → Rejected
		Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason);

		// Approved/Rejected → Closed
		Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId);
	}
}
