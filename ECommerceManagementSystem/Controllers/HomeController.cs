
using System.Diagnostics;
using ECommerceManagementSystem.Models;
using ECommerceManagementSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;

namespace ECommerceManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(
            ILogger<HomeController> logger,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }


        public async Task<IActionResult> Index()
        {
            ViewBag.TotalProducts = _context.Products.Count();

            var websiteCustomers =
                await _userManager.GetUsersInRoleAsync("Customer");

            var manualCustomers = _context.Customers.Count();

            ViewBag.TotalCustomers =
                websiteCustomers.Count + manualCustomers;

            ViewBag.TotalCategories = _context.Categories.Count();

            // Total Orders
            ViewBag.TotalOrders = _context.Orders.Count();

            // Total Revenue (Delivered Orders Only)
            ViewBag.TotalRevenue = _context.Orders
                .Where(o => o.OrderStatus == "Delivered")
                .Sum(o => (decimal?)o.TotalAmount) ?? 0;

            // Pending Orders
            ViewBag.PendingOrders = _context.Orders
                .Count(o => o.OrderStatus == "Pending");

            return View();
        }


        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
