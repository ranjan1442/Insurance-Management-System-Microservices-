namespace ClaimService.Application.DTOs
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
}
