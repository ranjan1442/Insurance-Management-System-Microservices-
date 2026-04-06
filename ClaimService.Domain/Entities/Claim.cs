using System;
using ClaimService.Domain.Enums;

namespace ClaimService.Domain.Entities
{
	public class Claim
	{
		public Guid Id { get; set; }
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }

		public decimal ClaimAmount { get; set; }
		public string Reason { get; set; }
		public string? Description { get; set; }

		public ClaimStatus Status { get; set; } = ClaimStatus.Draft;

		public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
		public DateTime? SubmittedAt { get; set; }
		public DateTime? UpdatedAt { get; set; }
		public DateTime? ApprovedAt { get; set; }
		public DateTime? RejectedAt { get; set; }

		public string? ApprovedBy { get; set; }
		public string? RejectionReason { get; set; }

		// Navigation
		public ICollection<ClaimDocument> Documents { get; set; } = new List<ClaimDocument>();
	}
}
