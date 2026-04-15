using System.Security.Claims;
using btapweb2.Data;
using btapweb2.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Controllers
{
    public class BlogController : Controller
    {
        private readonly AppDbContext _context;

        public BlogController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? categoryId, string? search, int page = 1)
        {
            const int pageSize = 6;

            var query = _context.BlogPosts
                .Include(x => x.Category)
                .Include(x => x.Author)
                .Include(x => x.Product)
                .Where(x => x.Status == PostStatus.Published)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                query = query.Where(x => x.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    x.Title.Contains(search) ||
                    x.Summary.Contains(search));
            }

            var totalItems = await query.CountAsync();

            var posts = await query
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .AsNoTracking()
                .ToListAsync();

            var categories = await _context.Categories
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.CategoryId = categoryId;
            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            return View(posts);
        }

        public async Task<IActionResult> Detail(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return NotFound();

            var post = await _context.BlogPosts
                .Include(x => x.Category)
                .Include(x => x.Author)
                .Include(x => x.Product)
                .Include(x => x.Comments)
                    .ThenInclude(x => x.Author)
                .FirstOrDefaultAsync(x => x.Slug == slug && x.Status == PostStatus.Published);

            if (post == null)
                return NotFound();

            post.ViewCount += 1;
            await _context.SaveChangesAsync();

            var relatedPosts = await _context.BlogPosts
                .Where(x => x.CategoryId == post.CategoryId && x.Id != post.Id && x.Status == PostStatus.Published)
                .OrderByDescending(x => x.Id)
                .Take(3)
                .AsNoTracking()
                .ToListAsync();

            ViewBag.RelatedPosts = relatedPosts;

            return View(post);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int postId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return RedirectToAction(nameof(Index));

            var post = await _context.BlogPosts.FirstOrDefaultAsync(x => x.Id == postId && x.Status == PostStatus.Published);

            if (post == null)
                return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Account");

            var comment = new BlogComment
            {
                PostId = postId,
                Content = content.Trim(),
                AuthorId = userId
            };

            _context.BlogComments.Add(comment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Detail), new { slug = post.Slug });
        }
    }
}