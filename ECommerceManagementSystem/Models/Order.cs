using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace ECommerceManagementSystem.Models
{
    public class Order
    {
        [Key]
        public int OrderId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = string.Empty;

        [Range(0, 10000000)]

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
        

        public string OrderStatus { get; set; } = "Pending";

        public string PaymentStatus { get; set; } = "Pending";

        public string PaymentMethod { get; set; } = "Cash on Delivery";

        public ICollection<OrderItem> OrderItems { get; set; }
            = new List<OrderItem>();

        public ApplicationUser? User { get; set; }
    }
}