namespace ClaimService.Application.DTOs
{
	public class SubmitClaimResponseDTO
	{
		public Guid ClaimId { get; set; }
		public string Status { get; set; }
		public DateTime SubmittedAt { get; set; }
		public int DocumentCount { get; set; }
		public string Message { get; set; }
	}
}
