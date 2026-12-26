
using System.ComponentModel.DataAnnotations;

namespace ECommerceManagementSystem.Models
{
    public class VerifyRegistrationOtpViewModel
    {
        [Required(ErrorMessage = "Please enter OTP")]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "OTP must be exactly 6 digits")]
        public string Otp { get; set; } = string.Empty;

        public Guid VerificationToken { get; set; }
    }
}
