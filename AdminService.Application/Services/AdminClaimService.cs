using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using AdminService.Application.IServices;

namespace AdminService.Application.Services
{
	/// <summary>
	/// AdminClaimService is a pure orchestrator.
	/// It delegates all data access and business logic to ClaimService via HTTP.
	/// No database. No EF Core. No entities.
	/// </summary>
	public class AdminClaimService : IAdminClaimService
	{
		private readonly IClaimServiceClient _claimClient;

		public AdminClaimService(IClaimServiceClient claimClient)
		{
			_claimClient = claimClient;
		}

		public Task<PagedResultDTO<AdminClaimListDTO>> GetAllClaimsAsync(AdminClaimFilterDTO filter)
			=> _claimClient.GetAllClaimsAsync(filter);

		public Task<AdminClaimDetailDTO> GetClaimByIdAsync(Guid claimId)
			=> _claimClient.GetClaimByIdAsync(claimId);

		public Task<List<AdminClaimDocumentDTO>> GetDocumentsByClaimIdAsync(Guid claimId)
			=> _claimClient.GetDocumentsByClaimIdAsync(claimId);

		public Task<(Stream Stream, string FileName, string ContentType)> DownloadDocumentsAsync(Guid claimId)
			=> _claimClient.DownloadDocumentsAsync(claimId);

		public Task<(Stream Stream, string FileName, string ContentType)> ViewDocumentAsync(Guid claimId, Guid documentId)
			=> _claimClient.ViewDocumentAsync(claimId, documentId);

		public Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId)
			=> _claimClient.StartReviewAsync(claimId, adminId);

		public Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId)
			=> _claimClient.ApproveClaimAsync(claimId, adminId);

		public Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason)
			=> _claimClient.RejectClaimAsync(claimId, adminId, rejectionReason);

		public Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId)
			=> _claimClient.CloseClaimAsync(claimId, adminId);
	}
}
