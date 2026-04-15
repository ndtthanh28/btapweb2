using System.ComponentModel.DataAnnotations;

namespace btapweb2.Models.ViewModels
{
    public class BlogPostVM
    {
        [Required(ErrorMessage = "Vui lòng nhập tiêu đề")]
        [MaxLength(300)]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập tóm tắt")]
        [MaxLength(600)]
        public string Summary { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập nội dung")]
        public string Content { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn danh mục")]
        public int CategoryId { get; set; }

        public int? ProductId { get; set; }

        public bool Publish { get; set; }
    }
}