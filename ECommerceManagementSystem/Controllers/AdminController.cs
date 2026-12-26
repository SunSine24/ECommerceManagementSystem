
using ECommerceManagementSystem.Data;
using ECommerceManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace ECommerceManagementSystem.Controllers
{


    [Authorize(Roles = "Admin")]

    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }







        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");

            ViewBag.AdminUserIds = adminUsers
                .Select(u => u.Id)
                .ToList();

            return View(orders);
        }






        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }





        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string status)
        {
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            var allowedStatuses = new[]
            {
        "Pending",
        "Confirmed",
        "Shipped",
        "Delivered",
        "Cancelled"
    };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest("Invalid order status.");
            }

            order.OrderStatus = status;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Order status updated successfully!";

            return RedirectToAction("OrderDetails", new { id = id });
        }








        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
            {
                return NotFound();
            }

            // Only cancelled orders can be permanently deleted
            if (order.OrderStatus != "Cancelled")
            {
                TempData["ErrorMessage"] =
                    "Please cancel the order before deleting it.";

                return RedirectToAction("OrderDetails", new { id });
            }

            // Delete order items first
            _context.OrderItems.RemoveRange(order.OrderItems);

            // Delete order
            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Order deleted successfully!";

            return RedirectToAction("Orders");
        }







        [HttpGet]
        public async Task<IActionResult> Customers()
        {
            var customers = new List<AdminCustomerViewModel>();

            // 1. Website Registered Customers
            var customerUsers = await _userManager.GetUsersInRoleAsync("Customer");

            foreach (var user in customerUsers)
            {
                if (!user.IsActive &&
                    user.DeactivatedUntil.HasValue &&
                    user.DeactivatedUntil.Value <= DateTime.Now)
                {
                    user.IsActive = true;
                    user.DeactivatedUntil = null;
                    await _userManager.UpdateAsync(user);
                }

                var totalOrders = await _context.Orders
                    .CountAsync(o => o.UserId == user.Id);

                customers.Add(new AdminCustomerViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    TotalOrders = totalOrders,
                    IsActive = user.IsActive,
                    DeactivatedUntil = user.DeactivatedUntil,
                    CustomerType = "Website Customer"
                });
            }

            // 2. Manually Added Customers
            var manualCustomers = await _context.Customers
                .ToListAsync();

            foreach (var customer in manualCustomers)
            {
                customers.Add(new AdminCustomerViewModel
                {
                    Id = string.Empty,
                    ManualCustomerId = customer.CustomerId,
                    FullName = customer.CustomerName,
                    Email = customer.Email,
                    PhoneNumber = customer.PhoneNumber,
                    TotalOrders = 0,
                    IsActive = true,
                    CustomerType = "Manual Customer"
                });
            }

            ViewBag.TotalCustomers = customers.Count;

            return View(customers);
        }











        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCustomer(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            // Admin account protection
            if (await _userManager.IsInRoleAsync(customer, "Admin"))
            {
                TempData["ErrorMessage"] = "Admin account cannot be deleted.";
                return RedirectToAction("Customers");
            }

            // Only Customer role accounts can be managed here
            if (!await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return Forbid();
            }

            var totalOrders = await _context.Orders
                .CountAsync(o => o.UserId == customer.Id);

            if (totalOrders > 0)
            {
                customer.IsActive = false;

                var updateResult = await _userManager.UpdateAsync(customer);

                if (!updateResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Customer could not be deactivated.";
                    return RedirectToAction("Customers");
                }

                TempData["SuccessMessage"] =
                    "Customer has orders, so the account was deactivated to protect order history.";
            }
            else
            {
                var deleteResult = await _userManager.DeleteAsync(customer);

                if (!deleteResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Customer could not be deleted.";
                    return RedirectToAction("Customers");
                }

                TempData["SuccessMessage"] = "Customer deleted successfully!";
            }

            return RedirectToAction("Customers");
        }










        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateCustomer(
            string id, string duration)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null)
                return NotFound();

            if (!await _userManager.IsInRoleAsync(customer, "Customer"))
                return Forbid();

            DateTime? deactivatedUntil = duration switch
            {
                "7Days" => DateTime.Now.AddDays(7),
                "15Days" => DateTime.Now.AddDays(15),
                "1Month" => DateTime.Now.AddMonths(1),
                "3Months" => DateTime.Now.AddMonths(3),
                "Permanent" => null,
                _ => DateTime.MinValue
            };

            if (deactivatedUntil == DateTime.MinValue)
            {
                TempData["ErrorMessage"] = "Invalid deactivation duration.";
                return RedirectToAction("Customers");
            }

            customer.IsActive = false;
            customer.DeactivatedUntil = deactivatedUntil;

            var result = await _userManager.UpdateAsync(customer);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                ? "Customer deactivated successfully!"
                : "Customer deactivation failed.";

            return RedirectToAction("Customers");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateCustomer(string id)
        {
            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null)
                return NotFound();

            if (!await _userManager.IsInRoleAsync(customer, "Customer"))
                return Forbid();

            customer.IsActive = true;
            customer.DeactivatedUntil = null;

            var result = await _userManager.UpdateAsync(customer);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                ? "Customer activated successfully!"
                : "Customer activation failed.";

            return RedirectToAction("Customers");
        }







        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteManualCustomer(int id)
        {
            if (id <= 0)
                return BadRequest();

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerId == id);

            if (customer == null)
                return NotFound();

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Manual customer deleted successfully!";

            return RedirectToAction("Customers");
        }






        [HttpGet]
        public async Task<IActionResult> Reports()
        {
            var orders = await _context.Orders
                .ToListAsync();

            ViewBag.TotalOrders = orders.Count;

            ViewBag.PendingOrders = orders.Count(o =>
                o.OrderStatus == "Pending");

            ViewBag.ConfirmedOrders = orders.Count(o =>
                o.OrderStatus == "Confirmed");

            ViewBag.ShippedOrders = orders.Count(o =>
                o.OrderStatus == "Shipped");

            ViewBag.DeliveredOrders = orders.Count(o =>
                o.OrderStatus == "Delivered");

            ViewBag.CancelledOrders = orders.Count(o =>
                o.OrderStatus == "Cancelled");

            ViewBag.TotalRevenue = orders
                .Where(o => o.OrderStatus == "Delivered")
                .Sum(o => o.TotalAmount);

            return View();
        }



    }
}
