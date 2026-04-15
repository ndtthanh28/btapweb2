namespace btapweb2.Models
{
    public class Order : BaseEntity
    {
        public string Code { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? Note { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
        public bool IsPaid { get; set; } = false;
        public string? PaymentTransactionNo { get; set; }
        public string? BankCode { get; set; }
        public DateTime? PaidAt { get; set; }
    }

    public enum OrderStatus
    {
        Pending,
        Confirmed,
        Shipping,
        Delivered,
        Cancelled
    }

    public enum PaymentMethod
    {
        COD,
        VNPAY
    }
}