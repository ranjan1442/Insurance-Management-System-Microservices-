namespace ClaimService.Application.DTOs
{
	public class ClaimDetailDTO
	{
		public Guid ClaimId { get; set; }
		public Guid PolicyId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Reason { get; set; }
		public string? Description { get; set; }
		public string Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? SubmittedAt { get; set; }
		public DateTime? UpdatedAt { get; set; }
		public DateTime? ApprovedAt { get; set; }
		public DateTime? RejectedAt { get; set; }
		public string? RejectionReason { get; set; }
	}
}
