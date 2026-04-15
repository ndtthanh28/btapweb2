using btapweb2.Data;
using btapweb2.Helpers;
using btapweb2.Models;
using btapweb2.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Products
                .IgnoreQueryFilters()
                .Include(x => x.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x => x.Name.Contains(search));
            }

            var products = await query
                .OrderByDescending(x => x.Id)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Search = search;
            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            return View(new ProductVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductVM vm, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToListAsync();

                return View(vm);
            }

            var product = new Product
            {
                Name = vm.Name,
                Description = vm.Description,
                Slug = SlugHelper.Generate(vm.Name),
                Price = vm.Price,
                SalePrice = vm.SalePrice,
                Stock = vm.Stock,
                CategoryId = vm.CategoryId,
                IsActive = vm.IsActive,
                IsFeatured = vm.IsFeatured
            };

            if (imageFile != null && imageFile.Length > 0)
            {
                product.ImageUrl = await SaveImageAsync(imageFile, "products");
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Ok"] = "Thêm sản phẩm thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (product == null) return NotFound();

            ViewBag.Categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            var vm = new ProductVM
            {
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                SalePrice = product.SalePrice,
                Stock = product.Stock,
                CategoryId = product.CategoryId,
                IsActive = product.IsActive,
                IsFeatured = product.IsFeatured
            };

            ViewBag.ImageUrl = product.ImageUrl;
            ViewBag.ProductId = product.Id;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductVM vm, IFormFile? imageFile)
        {
            var product = await _context.Products.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (product == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToListAsync();

                ViewBag.ImageUrl = product.ImageUrl;
                ViewBag.ProductId = product.Id;

                return View(vm);
            }

            product.Name = vm.Name;
            product.Description = vm.Description;
            product.Slug = SlugHelper.Generate(vm.Name);
            product.Price = vm.Price;
            product.SalePrice = vm.SalePrice;
            product.Stock = vm.Stock;
            product.CategoryId = vm.CategoryId;
            product.IsActive = vm.IsActive;
            product.IsFeatured = vm.IsFeatured;

            if (imageFile != null && imageFile.Length > 0)
            {
                product.ImageUrl = await SaveImageAsync(imageFile, "products");
            }

            await _context.SaveChangesAsync();

            TempData["Ok"] = "Cập nhật sản phẩm thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (product == null) return NotFound();

            product.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["Ok"] = "Đã xóa mềm sản phẩm.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> SaveImageAsync(IFormFile file, string folder)
        {
            var directory = Path.Combine(_environment.WebRootPath, "uploads", folder);
            Directory.CreateDirectory(directory);

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var path = Path.Combine(directory, fileName);

            await using var stream = System.IO.File.Create(path);
            await file.CopyToAsync(stream);

            return $"/uploads/{folder}/{fileName}";
        }
    }
}