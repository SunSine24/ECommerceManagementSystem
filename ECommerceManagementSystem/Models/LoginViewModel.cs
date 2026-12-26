
using System.ComponentModel.DataAnnotations;

namespace ECommerceManagementSystem.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email or Mobile Number is required")]
        public string EmailOrPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}
