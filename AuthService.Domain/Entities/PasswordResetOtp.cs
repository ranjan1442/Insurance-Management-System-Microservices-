namespace AuthService.Domain.Entities
{
    public class PasswordResetOtp
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public string Otp { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; } = false;
        public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
        public bool IsValid => !IsUsed && !IsExpired;
    }
}
