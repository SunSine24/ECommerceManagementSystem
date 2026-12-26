
namespace ECommerceManagementSystem.Models
{
    public class AdminCustomerViewModel
    {
        // Identity Customer ID
        public string Id { get; set; } = string.Empty;

        // Manual Customer ID
        public int? ManualCustomerId { get; set; }

        // Customer Type
        public string CustomerType { get; set; } = string.Empty;

        public string? FullName { get; set; }

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public int TotalOrders { get; set; }

        public bool IsActive { get; set; }

        public DateTime? RegisteredDate { get; set; }

        public DateTime? DeactivatedUntil { get; set; }
    }
}
