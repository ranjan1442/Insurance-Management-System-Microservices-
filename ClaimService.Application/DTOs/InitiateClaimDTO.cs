namespace ClaimService.Application.DTOs
{
	public class InitiateClaimDTO
	{
		public Guid PolicyId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Reason { get; set; }
		public string? Description { get; set; }
	}
}
