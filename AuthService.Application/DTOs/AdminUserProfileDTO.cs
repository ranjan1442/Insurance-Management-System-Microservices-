namespace AuthService.Application.DTOs
{
	public class AdminUserProfileDTO
	{
		public Guid UserId { get; set; }
		public string Name { get; set; }
		public string Email { get; set; }
		public string PhoneNo { get; set; }
		public bool IsActive { get; set; }
		public DateTime CreatedAt { get; set; }
	}
}
