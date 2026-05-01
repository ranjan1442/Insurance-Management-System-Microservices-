using AdminService.Application.DTOs;

namespace AdminService.Application.IClients
{
	/// <summary>
	/// HTTP client contract for communicating with ClaimService.
	/// AdminService calls these — ClaimService owns the data and business logic.
	/// </summary>
	public interface IClaimServiceClient
	{
		Task<PagedResultDTO<AdminClaimListDTO>> GetAllClaimsAsync(AdminClaimFilterDTO filter);
		Task<AdminClaimDetailDTO> GetClaimByIdAsync(Guid claimId);
		Task<List<AdminClaimDocumentDTO>> GetDocumentsByClaimIdAsync(Guid claimId);
		Task<(Stream Stream, string FileName, string ContentType)> DownloadDocumentsAsync(Guid claimId);
		Task<(Stream Stream, string FileName, string ContentType)> ViewDocumentAsync(Guid claimId, Guid documentId);
		Task<ClaimStatsDTO> GetClaimStatsAsync();
		Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId);
		Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId);
		Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason);
		Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId);
	}
}
