namespace ClaimService.Application.DTOs
{
	public class InitiateClaimResponseDTO
	{
		public Guid ClaimId { get; set; }
		public Guid PolicyId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public string Message { get; set; }
	}
}
