using System.ComponentModel.DataAnnotations;

namespace AuthService.Application.DTOs
{
    public class VerifyEmailDTO
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        public string Otp { get; set; } = null!;
    }
}
