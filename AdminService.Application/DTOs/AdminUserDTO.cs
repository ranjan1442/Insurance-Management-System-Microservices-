namespace AdminService.Application.DTOs
{
	// Used in the list view
	public class AdminUserDTO
	{
		public Guid UserId { get; set; }
		public string Name { get; set; }
		public string Email { get; set; }
		public string PhoneNo { get; set; }
		public bool IsActive { get; set; }
		public DateTime CreatedAt { get; set; }
	}

	// Used in the detail/profile view
	public class AdminUserDetailDTO
	{
		public Guid UserId { get; set; }
		public string Name { get; set; }
		public string Email { get; set; }
		public string PhoneNo { get; set; }
		public bool IsActive { get; set; }
		public DateTime CreatedAt { get; set; }
	}
}
