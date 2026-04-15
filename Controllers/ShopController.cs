using btapweb2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Controllers
{
    public class ShopController : Controller
    {
        private readonly AppDbContext _context;

        public ShopController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, string sort = "newest", int page = 1)
        {
            const int pageSize = 6;

            var query = _context.Products
                .Include(x => x.Category)
                .Where(x => x.IsActive)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(x => x.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Name.Contains(search) ||
                    (x.Description != null && x.Description.Contains(search)));
            }

            query = sort switch
            {
                "price_asc" => query.OrderBy(x => x.SalePrice ?? x.Price),
                "price_desc" => query.OrderByDescending(x => x.SalePrice ?? x.Price),
                _ => query.OrderByDescending(x => x.Id)
            };

            var totalItems = await query.CountAsync();

            var products = await query
                .AsNoTracking()
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.CategoryId = categoryId;
            ViewBag.Search = search;
            ViewBag.Sort = sort;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(products);
        }

        public async Task<IActionResult> Detail(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return NotFound();

            var product = await _context.Products
                .Include(x => x.Category)
                .FirstOrDefaultAsync(x => x.Slug == slug && x.IsActive);

            if (product == null)
                return NotFound();

            var relatedProducts = await _context.Products
                .Where(x => x.CategoryId == product.CategoryId && x.Id != product.Id && x.IsActive)
                .OrderByDescending(x => x.Id)
                .Take(4)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            return View(product);
        }
    }
}