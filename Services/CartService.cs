using btapweb2.Helpers;
using btapweb2.Models;

namespace btapweb2.Services
{
    public class CartService : ICartService
    {
        private const string CartKey = "cart";

        public List<CartItem> GetCart(ISession session)
        {
            return session.GetObject<List<CartItem>>(CartKey) ?? new List<CartItem>();
        }

        public void AddItem(ISession session, CartItem item)
        {
            var cart = GetCart(session);
            var existing = cart.FirstOrDefault(x => x.ProductId == item.ProductId);

            if (existing != null)
            {
                existing.Qty += item.Qty;
            }
            else
            {
                cart.Add(item);
            }

            session.SetObject(CartKey, cart);
        }

        public void UpdateQty(ISession session, int productId, int qty)
        {
            var cart = GetCart(session);
            var item = cart.FirstOrDefault(x => x.ProductId == productId);

            if (item != null)
            {
                item.Qty = qty;
                if (item.Qty <= 0)
                {
                    cart.Remove(item);
                }
            }

            session.SetObject(CartKey, cart);
        }

        public void RemoveItem(ISession session, int productId)
        {
            var cart = GetCart(session);
            cart.RemoveAll(x => x.ProductId == productId);
            session.SetObject(CartKey, cart);
        }

        public void Clear(ISession session)
        {
            session.Remove(CartKey);
        }

        public int GetCount(ISession session)
        {
            return GetCart(session).Sum(x => x.Qty);
        }

        public decimal GetTotal(ISession session)
        {
            return GetCart(session).Sum(x => x.Subtotal);
        }
    }
}