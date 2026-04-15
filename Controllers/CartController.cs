using btapweb2.Data;
using btapweb2.Models;
using btapweb2.Services;
using Microsoft.AspNetCore.Mvc;

namespace btapweb2.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly AppDbContext _context;

        public CartController(ICartService cartService, AppDbContext context)
        {
            _cartService = cartService;
            _context = context;
        }

        public IActionResult Index()
        {
            var cart = _cartService.GetCart(HttpContext.Session);
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int qty = 1)
        {
            var product = await _context.Products.FindAsync(productId);

            if (product == null || !product.IsActive)
                return NotFound();

            if (product.Stock < qty)
            {
                TempData["Error"] = "Sản phẩm không đủ số lượng trong kho.";
                return RedirectToAction("Index", "Shop");
            }

            _cartService.AddItem(HttpContext.Session, new CartItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.SalePrice ?? product.Price,
                Qty = qty
            });

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Update(int productId, int qty)
        {
            _cartService.UpdateQty(HttpContext.Session, productId, qty);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            _cartService.RemoveItem(HttpContext.Session, productId);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            _cartService.Clear(HttpContext.Session);
            return RedirectToAction("Index");
        }
    }
}