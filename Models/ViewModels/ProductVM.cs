using System.ComponentModel.DataAnnotations;

namespace btapweb2.Models.ViewModels
{
    public class ProductVM
    {
        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
        [MaxLength(250)]
        public string Name { get; set; } = "";

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Range(0, 999999999)]
        public decimal Price { get; set; }

        [Range(0, 999999999)]
        public decimal? SalePrice { get; set; }

        [Range(0, 999999)]
        public int Stock { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }

        public bool IsActive { get; set; } = true;
        public bool IsFeatured { get; set; } = false;
    }
}