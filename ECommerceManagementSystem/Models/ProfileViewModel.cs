using System.ComponentModel.DataAnnotations;

namespace ECommerceManagementSystem.Models
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Please enter your full name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter mobile number")]
        [RegularExpression(@"^[6-9]\d{9}$",
            ErrorMessage = "Enter a valid 10-digit mobile number")]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}