
using System.ComponentModel.DataAnnotations;

namespace ECommerceManagementSystem.Models
{
    public class PendingRegistration
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public string ProtectedPassword { get; set; } = string.Empty;

        [Required]
        public string VerificationMethod { get; set; } = string.Empty;

        [Required]
        public string OtpHash { get; set; } = string.Empty;

        public DateTime OtpExpiry { get; set; }

        public DateTime LastOtpSentAt { get; set; }

        public int FailedAttempts { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Guid VerificationToken { get; set; } = Guid.NewGuid();
    }
}
