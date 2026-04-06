namespace ClaimService.Application.DTOs
{
	public class ClaimDocumentDTO
	{
		public Guid DocumentId { get; set; }
		public string FileName { get; set; }
		public string ContentType { get; set; }
		public long FileSizeBytes { get; set; }
		public DateTime UploadedAt { get; set; }
	}
}
