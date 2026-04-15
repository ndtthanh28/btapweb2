using btapweb2.Data;
using btapweb2.Models;
using btapweb2.Models.ViewModels;
using btapweb2.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace btapweb2.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ICartService _cartService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IVnpayService _vnpayService;

        public OrderController(
            AppDbContext context,
            ICartService cartService,
            UserManager<ApplicationUser> userManager,
            IVnpayService vnpayService)
        {
            _context = context;
            _cartService = cartService;
            _userManager = userManager;
            _vnpayService = vnpayService;
        }

        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = _cartService.GetCart(HttpContext.Session);

            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            var user = await _userManager.GetUserAsync(User);

            var vm = new CheckoutVM
            {
                FullName = user?.FullName ?? "",
                Phone = user?.PhoneNumber ?? "",
                Address = user?.Address ?? "",
                PaymentMethod = PaymentMethod.COD
            };

            ViewBag.CartItems = cart;
            ViewBag.CartTotal = _cartService.GetTotal(HttpContext.Session);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutVM vm)
        {
            var cart = _cartService.GetCart(HttpContext.Session);

            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            if (!ModelState.IsValid)
            {
                ViewBag.CartItems = cart;
                ViewBag.CartTotal = _cartService.GetTotal(HttpContext.Session);
                return View(vm);
            }

            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return RedirectToAction("Login", "Account");

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                foreach (var item in cart)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);

                    if (product == null || !product.IsActive)
                        throw new Exception($"Sản phẩm {item.ProductName} không tồn tại.");

                    if (product.Stock < item.Qty)
                        throw new Exception($"Sản phẩm {item.ProductName} không đủ số lượng trong kho.");
                }

                var order = new Order
                {
                    Code = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    FullName = vm.FullName,
                    Phone = vm.Phone,
                    Address = vm.Address,
                    Note = vm.Note,
                    TotalAmount = cart.Sum(x => x.Subtotal),
                    UserId = userId,
                    Status = OrderStatus.Pending,
                    PaymentMethod = vm.PaymentMethod,
                    IsPaid = false
                };

                foreach (var item in cart)
                {
                    order.Items.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        Qty = item.Qty,
                        UnitPrice = item.UnitPrice
                    });
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // COD: trừ kho ngay
                if (vm.PaymentMethod == PaymentMethod.COD)
                {
                    foreach (var item in cart)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);
                        if (product != null)
                        {
                            product.Stock -= item.Qty;
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    _cartService.Clear(HttpContext.Session);
                    TempData["OrderCode"] = order.Code;
                    return RedirectToAction(nameof(Success));
                }

                // VNPAY: chỉ tạo đơn pending, chưa trừ kho ở đây
                await transaction.CommitAsync();

                var paymentUrl = _vnpayService.CreatePaymentUrl(HttpContext, order);
                return Redirect(paymentUrl);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", ex.Message);

                ViewBag.CartItems = cart;
                ViewBag.CartTotal = _cartService.GetTotal(HttpContext.Session);
                return View(vm);
            }
        }

        [HttpGet]
        public async Task<IActionResult> VnpayReturn()
        {
            if (!_vnpayService.ValidateSignature(Request.Query))
            {
                TempData["Error"] = "Chữ ký VNPAY không hợp lệ.";
                return RedirectToAction("Index", "Cart");
            }

            var responseCode = Request.Query["vnp_ResponseCode"].ToString();
            var transactionStatus = Request.Query["vnp_TransactionStatus"].ToString();
            var orderCode = Request.Query["vnp_TxnRef"].ToString();
            var txnNo = Request.Query["vnp_TransactionNo"].ToString();
            var bankCode = Request.Query["vnp_BankCode"].ToString();

            var order = await _context.Orders
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Code == orderCode);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("Index", "Cart");
            }

            if (responseCode == "00" && transactionStatus == "00")
            {
                if (!order.IsPaid)
                {
                    foreach (var item in order.Items)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);
                        if (product != null && product.Stock >= item.Qty)
                        {
                            product.Stock -= item.Qty;
                        }
                    }

                    order.IsPaid = true;
                    order.PaidAt = DateTime.Now;
                    order.PaymentTransactionNo = txnNo;
                    order.BankCode = bankCode;
                    order.Status = OrderStatus.Confirmed;

                    await _context.SaveChangesAsync();
                }

                _cartService.Clear(HttpContext.Session);
                TempData["OrderCode"] = orderCode;
                return RedirectToAction(nameof(Success));
            }

            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();

            TempData["Error"] = $"Thanh toán VNPAY chưa thành công. Mã lỗi: {responseCode}";
            return RedirectToAction("Index", "Cart");
        }

        [HttpGet]
        public async Task<IActionResult> VnpayIpn()
        {
            if (!_vnpayService.ValidateSignature(Request.Query))
            {
                return Json(new { RspCode = "97", Message = "Invalid signature" });
            }

            var orderCode = Request.Query["vnp_TxnRef"].ToString();
            var responseCode = Request.Query["vnp_ResponseCode"].ToString();
            var transactionStatus = Request.Query["vnp_TransactionStatus"].ToString();
            var txnNo = Request.Query["vnp_TransactionNo"].ToString();
            var bankCode = Request.Query["vnp_BankCode"].ToString();
            var amountRaw = Request.Query["vnp_Amount"].ToString();

            var order = await _context.Orders
                .Include(x => x.Items)
                .FirstOrDefaultAsync(x => x.Code == orderCode);

            if (order == null)
                return Json(new { RspCode = "01", Message = "Order not found" });

            if (!long.TryParse(amountRaw, out var vnpAmount))
                return Json(new { RspCode = "04", Message = "Invalid amount" });

            var orderAmount = (long)(order.TotalAmount * 100);
            if (orderAmount != vnpAmount)
                return Json(new { RspCode = "04", Message = "Invalid amount" });

            if (order.IsPaid)
                return Json(new { RspCode = "02", Message = "Order already confirmed" });

            if (responseCode == "00" && transactionStatus == "00")
            {
                foreach (var item in order.Items)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);

                    if (product == null)
                        return Json(new { RspCode = "01", Message = "Product not found" });

                    if (product.Stock < item.Qty)
                        return Json(new { RspCode = "99", Message = "Out of stock" });

                    product.Stock -= item.Qty;
                }

                order.IsPaid = true;
                order.PaidAt = DateTime.Now;
                order.PaymentTransactionNo = txnNo;
                order.BankCode = bankCode;
                order.Status = OrderStatus.Confirmed;

                await _context.SaveChangesAsync();

                return Json(new { RspCode = "00", Message = "Confirm Success" });
            }

            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();

            return Json(new { RspCode = "00", Message = "Confirm Success" });
        }

        [HttpGet]
        public IActionResult Success()
        {
            return View(model: TempData["OrderCode"]?.ToString());
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userId = _userManager.GetUserId(User);

            var orders = await _context.Orders
                .Include(x => x.Items)
                .ThenInclude(x => x.Product)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.Id)
                .AsNoTracking()
                .ToListAsync();

            return View(orders);
        }
    }
}