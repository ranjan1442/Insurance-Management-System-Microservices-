namespace AdminService.Application.DTOs
{
	public class ClaimStatsDTO
	{
		public int TotalClaims { get; set; }
		public int DraftClaims { get; set; }
		public int SubmittedClaims { get; set; }
		public int UnderReviewClaims { get; set; }
		public int ApprovedClaims { get; set; }
		public int RejectedClaims { get; set; }
		public int ClosedClaims { get; set; }
		public decimal TotalClaimAmount { get; set; }
		public decimal ApprovedClaimAmount { get; set; }
	}

	public class DashboardDTO
	{
		public int TotalUsers { get; set; }
		public PolicyStatsDTO PolicyStats { get; set; }
		public ClaimStatsDTO ClaimStats { get; set; }
	}
}
