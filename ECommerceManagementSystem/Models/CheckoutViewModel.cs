using System.ComponentModel.DataAnnotations;

namespace ECommerceManagementSystem.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Shipping address is required")]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select payment method")]
        public string PaymentMethod { get; set; } = "Cash on Delivery";
    }
}