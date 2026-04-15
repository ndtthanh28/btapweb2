using btapweb2.Data;
using btapweb2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.TotalProducts = await _context.Products.CountAsync();
            ViewBag.TotalOrders = await _context.Orders.CountAsync();
            ViewBag.TotalPosts = await _context.BlogPosts.CountAsync();

            var deliveredOrders = await _context.Orders
                .Where(x => x.Status == OrderStatus.Delivered)
                .Select(x => x.TotalAmount)
                .ToListAsync();

            ViewBag.TotalRevenue = deliveredOrders.Sum();

            var recentOrders = await _context.Orders
                .Include(x => x.User)
                .OrderByDescending(x => x.Id)
                .Take(5)
                .AsNoTracking()
                .ToListAsync();

            return View(recentOrders);
        }
    }
}