using System.ComponentModel.DataAnnotations;
using btapweb2.Models;

namespace btapweb2.Models.ViewModels
{
    public class CheckoutVM
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [MaxLength(100)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [MaxLength(20)]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        [MaxLength(250)]
        public string Address { get; set; } = "";

        [MaxLength(500)]
        public string? Note { get; set; }

        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
    }
}