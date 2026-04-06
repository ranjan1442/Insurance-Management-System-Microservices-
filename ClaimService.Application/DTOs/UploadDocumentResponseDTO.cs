namespace ClaimService.Application.DTOs
{
	public class UploadDocumentResponseDTO
	{
		public Guid DocumentId { get; set; }
		public Guid ClaimId { get; set; }
		public string FileName { get; set; }
		public string ContentType { get; set; }
		public long FileSizeBytes { get; set; }
		public DateTime UploadedAt { get; set; }
		public string Message { get; set; }
	}
}
