namespace ClaimService.Application.DTOs
{
	public class ClaimListDTO
	{
		public Guid ClaimId { get; set; }
		public Guid PolicyId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? SubmittedAt { get; set; }
	}
}
