using ECommerceManagementSystem.Data;
using ECommerceManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceManagementSystem.Extensions;

namespace ECommerceManagementSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }






        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }

            var cart = HttpContext.Session.GetObject<List<CartItem>>("Cart");

            if (cart == null || !cart.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            var model = new CheckoutViewModel();

            return View(model);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }




            if (model.PaymentMethod != "Cash on Delivery")
            {
                ModelState.AddModelError(
                    nameof(model.PaymentMethod),
                    "This payment method is not available yet."
                );

                return View(model);
            }





            var userId = _userManager.GetUserId(User);

            var cart = HttpContext.Session.GetObject<List<CartItem>>("Cart");

            if (cart == null || !cart.Any())
            {
                TempData["ErrorMessage"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var order = new Order
                {
                    UserId = userId!,
                    ShippingAddress = model.ShippingAddress,
                    PaymentMethod = model.PaymentMethod,
                    OrderDate = DateTime.Now,
                    OrderStatus = "Pending",
                    PaymentStatus = "Pending"
                   
                };

                foreach (var item in cart)
                {
                    var product = await _context.Products
                        .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                    if (product == null || item.Quantity <= 0 ||
                        product.Stock < item.Quantity)
                    {
                        await transaction.RollbackAsync();

                        ModelState.AddModelError("",
                            $"Insufficient stock for {item.ProductName}.");

                        return View(model);
                    }

                    var itemTotal = product.Price * item.Quantity;

                    order.TotalAmount += itemTotal;

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = product.ProductId,
                        ProductName = product.ProductName,
                        Price = product.Price,
                        Quantity = item.Quantity,
                        TotalPrice = itemTotal
                    });

                    product.Stock -= item.Quantity;
                }

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                HttpContext.Session.Remove("Cart");

                return RedirectToAction("OrderSuccess",
                    new { id = order.OrderId });
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError("",
                    "Unable to place your order. Please try again.");

                return View(model);
            }

        }



        [HttpGet]
        public async Task<IActionResult> OrderSuccess(int id)
        {
            var userId = _userManager.GetUserId(User);

            var order = await _context.Orders
                .FirstOrDefaultAsync(o =>
                    o.OrderId == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }






        [HttpGet]
        public async Task<IActionResult> MyOrders()
        {
            if (!User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = _userManager.GetUserId(User);

            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }







        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o =>
                    o.OrderId == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }







    }
}