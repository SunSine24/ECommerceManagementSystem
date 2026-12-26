
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerceManagementSystem.Models
{
    public class Product
    {
        [Key]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        [StringLength(100)]
        public string ProductName { get; set; } = string.Empty;


        [Column(TypeName = "decimal(18,2)")]
        [Required]
        [Range(1, 1000000, ErrorMessage = "Enter a valid price")]
        public decimal Price { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Range(0, 10000)]
        public int Stock { get; set; }

        public int CategoryId { get; set; }

        [ValidateNever]
        public Category Category { get; set; } = null!;
    }
}