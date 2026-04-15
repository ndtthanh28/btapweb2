using btapweb2.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<AppDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles = { "Admin", "Customer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            var admin = await userManager.FindByEmailAsync("admin@shop.vn");
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = "admin@shop.vn",
                    Email = "admin@shop.vn",
                    FullName = "Administrator",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, "Admin@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(admin, "Admin");
            }
            else
            {
                if (!await userManager.IsInRoleAsync(admin, "Admin"))
                    await userManager.AddToRoleAsync(admin, "Admin");
            }

            if (!await context.Categories.AnyAsync())
            {
                context.Categories.AddRange(
                    new Category { Name = "Điện thoại", Slug = "dien-thoai", IsActive = true, SortOrder = 1 },
                    new Category { Name = "Laptop", Slug = "laptop", IsActive = true, SortOrder = 2 },
                    new Category { Name = "Phụ kiện", Slug = "phu-kien", IsActive = true, SortOrder = 3 }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.Products.AnyAsync())
            {
                var dienThoaiId = await context.Categories.Where(x => x.Slug == "dien-thoai").Select(x => x.Id).FirstAsync();
                var laptopId = await context.Categories.Where(x => x.Slug == "laptop").Select(x => x.Id).FirstAsync();
                var phuKienId = await context.Categories.Where(x => x.Slug == "phu-kien").Select(x => x.Id).FirstAsync();

                context.Products.AddRange(
                    new Product
                    {
                        Name = "iPhone 15",
                        Slug = "iphone-15",
                        Price = 22990000,
                        Stock = 50,
                        IsActive = true,
                        IsFeatured = true,
                        CategoryId = dienThoaiId,
                        Description = "Smartphone cao cấp từ Apple"
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy S24",
                        Slug = "samsung-galaxy-s24",
                        Price = 19990000,
                        Stock = 35,
                        IsActive = true,
                        CategoryId = dienThoaiId,
                        Description = "Flagship mới nhất từ Samsung"
                    },
                    new Product
                    {
                        Name = "MacBook Air M3",
                        Slug = "macbook-air-m3",
                        Price = 28990000,
                        Stock = 20,
                        IsActive = true,
                        IsFeatured = true,
                        CategoryId = laptopId,
                        Description = "Laptop mỏng nhẹ cho học tập và làm việc"
                    },
                    new Product
                    {
                        Name = "Dell Inspiron 15",
                        Slug = "dell-inspiron-15",
                        Price = 16990000,
                        Stock = 18,
                        IsActive = true,
                        CategoryId = laptopId,
                        Description = "Laptop phổ thông cấu hình ổn định"
                    },
                    new Product
                    {
                        Name = "Tai nghe Bluetooth Sony",
                        Slug = "tai-nghe-bluetooth-sony",
                        Price = 2490000,
                        Stock = 60,
                        IsActive = true,
                        CategoryId = phuKienId,
                        Description = "Tai nghe không dây chất lượng cao"
                    }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.BlogPosts.AnyAsync())
            {
                admin = await userManager.FindByEmailAsync("admin@shop.vn");

                var dienThoaiId = await context.Categories.Where(x => x.Slug == "dien-thoai").Select(x => x.Id).FirstAsync();
                var laptopId = await context.Categories.Where(x => x.Slug == "laptop").Select(x => x.Id).FirstAsync();
                var phuKienId = await context.Categories.Where(x => x.Slug == "phu-kien").Select(x => x.Id).FirstAsync();

                var iphoneId = await context.Products.Where(x => x.Slug == "iphone-15").Select(x => x.Id).FirstAsync();
                var macbookId = await context.Products.Where(x => x.Slug == "macbook-air-m3").Select(x => x.Id).FirstAsync();
                var taiNgheId = await context.Products.Where(x => x.Slug == "tai-nghe-bluetooth-sony").Select(x => x.Id).FirstAsync();

                context.BlogPosts.AddRange(
                    new BlogPost
                    {
                        Title = "Đánh giá nhanh iPhone 15",
                        Slug = "danh-gia-nhanh-iphone-15",
                        Summary = "Tổng quan thiết kế, hiệu năng và camera của iPhone 15.",
                        Content = "<p>iPhone 15 là mẫu điện thoại nổi bật với thiết kế hiện đại, hiệu năng mạnh và camera tốt.</p>",
                        CategoryId = dienThoaiId,
                        ProductId = iphoneId,
                        AuthorId = admin!.Id,
                        Status = PostStatus.Published,
                        PublishedAt = DateTime.UtcNow
                    },
                    new BlogPost
                    {
                        Title = "MacBook Air M3 có phù hợp cho sinh viên không",
                        Slug = "macbook-air-m3-co-phu-hop-cho-sinh-vien-khong",
                        Summary = "Phân tích ưu và nhược điểm của MacBook Air M3 cho nhu cầu học tập.",
                        Content = "<p>MacBook Air M3 phù hợp với sinh viên cần một chiếc máy mỏng nhẹ, pin lâu và hiệu năng ổn định.</p>",
                        CategoryId = laptopId,
                        ProductId = macbookId,
                        AuthorId = admin!.Id,
                        Status = PostStatus.Published,
                        PublishedAt = DateTime.UtcNow
                    },
                    new BlogPost
                    {
                        Title = "Cách chọn tai nghe Bluetooth phù hợp",
                        Slug = "cach-chon-tai-nghe-bluetooth-phu-hop",
                        Summary = "Một số tiêu chí quan trọng khi chọn mua tai nghe Bluetooth.",
                        Content = "<p>Khi chọn tai nghe Bluetooth, bạn nên quan tâm đến chất lượng âm thanh, thời lượng pin và độ thoải mái khi đeo.</p>",
                        CategoryId = phuKienId,
                        ProductId = taiNgheId,
                        AuthorId = admin!.Id,
                        Status = PostStatus.Published,
                        PublishedAt = DateTime.UtcNow
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}