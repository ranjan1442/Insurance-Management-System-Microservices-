using ClaimService.Domain.Entities;

namespace ClaimService.Domain.IRepositories
{
	public interface IClaimRepository
	{
		Task AddClaimAsync(Claim claim);
		Task<Claim?> GetClaimByIdAsync(Guid claimId);
		Task<Claim?> GetClaimWithDocumentsAsync(Guid claimId);
		Task<List<Claim>> GetUserClaimsAsync(Guid userId, int page, int pageSize);
		Task<int> GetUserClaimsCountAsync(Guid userId);
		Task UpdateClaimAsync(Claim claim);
		Task<bool> HasActiveClaimForPolicyAsync(Guid policyId, Guid userId);

		Task AddDocumentAsync(ClaimDocument document);
		Task<List<ClaimDocument>> GetDocumentsByClaimIdAsync(Guid claimId);
		Task<ClaimDocument?> GetDocumentByIdAsync(Guid documentId);
		Task DeleteDocumentAsync(ClaimDocument document);

		// Admin queries
		Task<(List<Claim> Items, int TotalCount)> GetAllClaimsFilteredAsync(
			string? status, Guid? userId, DateTime? fromDate, DateTime? toDate,
			int page, int pageSize);

		Task<(int Total, int Draft, int Submitted, int UnderReview, int Approved, int Rejected, int Closed, decimal TotalAmount, decimal ApprovedAmount)> GetClaimStatsAsync();

		Task SaveChangesAsync();
	}
}
