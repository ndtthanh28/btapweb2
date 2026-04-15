using System.Security.Claims;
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
    public class BlogController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public BlogController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var posts = await _context.BlogPosts
                .IgnoreQueryFilters()
                .Include(x => x.Category)
                .Include(x => x.Product)
                .Include(x => x.Author)
                .OrderByDescending(x => x.Id)
                .AsNoTracking()
                .ToListAsync();

            return View(posts);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            ViewBag.Products = await _context.Products
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            return View(new BlogPostVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BlogPostVM vm, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToListAsync();

                ViewBag.Products = await _context.Products
                    .Where(x => x.IsActive)
                    .OrderByDescending(x => x.Id)
                    .ToListAsync();

                return View(vm);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Account", new { area = "" });

            var post = new BlogPost
            {
                Title = vm.Title,
                Slug = SlugHelper.Generate(vm.Title),
                Summary = vm.Summary,
                Content = vm.Content,
                CategoryId = vm.CategoryId,
                ProductId = vm.ProductId,
                AuthorId = userId,
                Status = vm.Publish ? PostStatus.Published : PostStatus.Draft,
                PublishedAt = vm.Publish ? DateTime.UtcNow : null
            };

            if (imageFile != null && imageFile.Length > 0)
            {
                post.ImageUrl = await SaveImageAsync(imageFile);
            }

            _context.BlogPosts.Add(post);
            await _context.SaveChangesAsync();

            TempData["Ok"] = "Tạo bài viết thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.BlogPosts
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
                return NotFound();

            ViewBag.Categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ToListAsync();

            ViewBag.Products = await _context.Products
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.Id)
                .ToListAsync();

            ViewBag.PostId = post.Id;
            ViewBag.ImageUrl = post.ImageUrl;

            var vm = new BlogPostVM
            {
                Title = post.Title,
                Summary = post.Summary,
                Content = post.Content,
                CategoryId = post.CategoryId,
                ProductId = post.ProductId,
                Publish = post.Status == PostStatus.Published
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, BlogPostVM vm, IFormFile? imageFile)
        {
            var post = await _context.BlogPosts
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Categories = await _context.Categories
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToListAsync();

                ViewBag.Products = await _context.Products
                    .Where(x => x.IsActive)
                    .OrderByDescending(x => x.Id)
                    .ToListAsync();

                ViewBag.PostId = post.Id;
                ViewBag.ImageUrl = post.ImageUrl;

                return View(vm);
            }

            var wasPublished = post.Status == PostStatus.Published;

            post.Title = vm.Title;
            post.Slug = SlugHelper.Generate(vm.Title);
            post.Summary = vm.Summary;
            post.Content = vm.Content;
            post.CategoryId = vm.CategoryId;
            post.ProductId = vm.ProductId;
            post.Status = vm.Publish ? PostStatus.Published : PostStatus.Draft;

            if (!wasPublished && vm.Publish)
            {
                post.PublishedAt = DateTime.UtcNow;
            }

            if (!vm.Publish)
            {
                post.PublishedAt = null;
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                post.ImageUrl = await SaveImageAsync(imageFile);
            }

            await _context.SaveChangesAsync();

            TempData["Ok"] = "Cập nhật bài viết thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.BlogPosts
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
                return NotFound();

            post.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["Ok"] = "Đã xóa mềm bài viết.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> SaveImageAsync(IFormFile file)
        {
            var directory = Path.Combine(_environment.WebRootPath, "uploads", "blogs");
            Directory.CreateDirectory(directory);

            var fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            var path = Path.Combine(directory, fileName);

            await using var stream = System.IO.File.Create(path);
            await file.CopyToAsync(stream);

            return $"/uploads/blogs/{fileName}";
        }
    }
}