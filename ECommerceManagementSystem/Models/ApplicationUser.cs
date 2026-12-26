using Microsoft.AspNetCore.Identity;

namespace ECommerceManagementSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public string? CustomerCode { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? DeactivatedUntil { get; set; }
       
    }
}