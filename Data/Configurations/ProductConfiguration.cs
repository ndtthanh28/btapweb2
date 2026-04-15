using btapweb2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace btapweb2.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");

            builder.Property(x => x.Name).IsRequired().HasMaxLength(250);
            builder.Property(x => x.Slug).IsRequired().HasMaxLength(270);
            builder.Property(x => x.Price).HasColumnType("decimal(18,2)");
            builder.Property(x => x.SalePrice).HasColumnType("decimal(18,2)");

            builder.HasIndex(x => x.Slug).IsUnique();
            builder.HasIndex(x => new { x.CategoryId, x.IsActive });
            builder.HasQueryFilter(x => !x.IsDeleted);

            builder.HasOne(x => x.Category)
                   .WithMany(x => x.Products)
                   .HasForeignKey(x => x.CategoryId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}