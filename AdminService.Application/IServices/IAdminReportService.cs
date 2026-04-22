using AdminService.Application.DTOs;

namespace AdminService.Application.IServices
{
	public interface IAdminReportService
	{
		// Combined dashboard — total users, policy stats, claim stats
		Task<DashboardDTO> GetDashboardAsync();

		// Claim stats only
		Task<ClaimStatsDTO> GetClaimStatsAsync();

		// Policy stats only
		Task<PolicyStatsDTO> GetPolicyStatsAsync();
	}
}
