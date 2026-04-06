namespace AdminService.Application.DTOs
{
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
		public List<AdminClaimDocumentDTO> Documents { get; set; } = new();
	}

	public class AdminClaimDocumentDTO
	{
		public Guid DocumentId { get; set; }
		public string FileName { get; set; }
		public string ContentType { get; set; }
		public long FileSizeBytes { get; set; }
		public DateTime UploadedAt { get; set; }
	}

	public class ClaimActionResponseDTO
	{
		public Guid ClaimId { get; set; }
		public string Status { get; set; }
		public string Message { get; set; }
	}

	public class PagedResultDTO<T>
	{
		public List<T> Items { get; set; } = new();
		public int TotalCount { get; set; }
		public int Page { get; set; }
		public int PageSize { get; set; }
		public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
	}
}
