using btapweb2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace btapweb2.Data.Configurations
{
    public class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
    {
        public void Configure(EntityTypeBuilder<BlogPost> builder)
        {
            builder.ToTable("BlogPosts");

            builder.Property(x => x.Title).IsRequired().HasMaxLength(300);
            builder.Property(x => x.Slug).IsRequired().HasMaxLength(320);
            builder.Property(x => x.Summary).HasMaxLength(600);
            builder.Property(x => x.Status).HasConversion<string>();

            builder.HasIndex(x => x.Slug).IsUnique();
            builder.HasQueryFilter(x => !x.IsDeleted);

            builder.HasOne(x => x.Category)
                   .WithMany(x => x.BlogPosts)
                   .HasForeignKey(x => x.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(x => x.Product)
                   .WithMany(x => x.BlogPosts)
                   .HasForeignKey(x => x.ProductId)
                   .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(x => x.Author)
                   .WithMany(x => x.BlogPosts)
                   .HasForeignKey(x => x.AuthorId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}