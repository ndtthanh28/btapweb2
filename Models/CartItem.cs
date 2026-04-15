namespace btapweb2.Models
{
    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int Qty { get; set; }
        public decimal Subtotal => UnitPrice * Qty;
    }
}