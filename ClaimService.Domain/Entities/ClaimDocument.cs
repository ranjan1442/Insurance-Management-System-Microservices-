namespace ClaimService.Domain.Entities
{
	public class ClaimDocument
	{
		public Guid Id { get; set; }
		public Guid ClaimId { get; set; }

		public string FileName { get; set; }        // original file name e.g. "invoice.pdf"
		public string StoredFileName { get; set; }  // unique name on disk e.g. "guid_invoice.pdf"
		public string FilePath { get; set; }        // relative path e.g. "uploads/claims/{claimId}/..."
		public string ContentType { get; set; }     // e.g. "application/pdf", "image/jpeg"
		public long FileSizeBytes { get; set; }

		public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

		// Navigation
		public Claim Claim { get; set; }
	}
}
