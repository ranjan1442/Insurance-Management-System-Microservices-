namespace ClaimService.Application.DTOs
{
	// Used by admin to list all claims with filters
	// All fields are optional — if none provided, returns ALL claims unpaginated
	public class AdminClaimFilterDTO
	{
		public string? Status { get; set; }       // null = all statuses
		public Guid? UserId { get; set; }          // null = all users
		public DateTime? FromDate { get; set; }    // null = no lower date bound
		public DateTime? ToDate { get; set; }      // null = no upper date bound
		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = int.MaxValue; // default = return all

		// True when admin has not applied any filter at all
		public bool IsEmpty =>
			string.IsNullOrWhiteSpace(Status) &&
			UserId == null &&
			FromDate == null &&
			ToDate == null;
	}

	// Admin list item — no documents
	public class AdminClaimListDTO
	{
		public Guid ClaimId { get; set; }
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Reason { get; set; }
		public string Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? SubmittedAt { get; set; }
		public DateTime? UpdatedAt { get; set; }
	}

	// Admin full detail — includes documents
	public class AdminClaimDetailDTO
	{
		public Guid ClaimId { get; set; }
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }
		public decimal ClaimAmount { get; set; }
		public string Reason { get; set; }
		public string? Description { get; set; }
		public string Status { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? SubmittedAt { get; set; }
		public DateTime? UpdatedAt { get; set; }
		public DateTime? ApprovedAt { get; set; }
		public DateTime? RejectedAt { get; set; }
		public string? ApprovedBy { get; set; }
		public string? RejectionReason { get; set; }
		public List<ClaimDocumentDTO> Documents { get; set; } = new();
	}

	// Generic response for status-change actions
	public class ClaimActionResponseDTO
	{
		public Guid ClaimId { get; set; }
		public string Status { get; set; }
		public string Message { get; set; }
	}

	// Body for reject action
	public class RejectClaimDTO
	{
		public string RejectionReason { get; set; }
	}
}
