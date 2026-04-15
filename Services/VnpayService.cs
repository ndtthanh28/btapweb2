using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using btapweb2.Models;
using Microsoft.AspNetCore.Http;

namespace btapweb2.Services
{
    public class VnpayService : IVnpayService
    {
        private readonly IConfiguration _configuration;

        public VnpayService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string CreatePaymentUrl(HttpContext context, Order order)
        {
            var tmnCode = (_configuration["Vnpay:TmnCode"] ?? "").Trim();
            var hashSecret = (_configuration["Vnpay:HashSecret"] ?? "").Trim();
            var baseUrl = (_configuration["Vnpay:BaseUrl"] ?? "").Trim();
            var returnUrl = (_configuration["Vnpay:ReturnUrl"] ?? "").Trim();

            if (string.IsNullOrWhiteSpace(tmnCode) ||
                string.IsNullOrWhiteSpace(hashSecret) ||
                string.IsNullOrWhiteSpace(baseUrl) ||
                string.IsNullOrWhiteSpace(returnUrl))
            {
                throw new Exception("Cấu hình VNPAY chưa đầy đủ.");
            }

            var vnTime = GetVietnamTimeNow();
            var expireTime = vnTime.AddMinutes(15);
            var ipAddr = GetIpAddress(context);

            var vnpParams = new SortedDictionary<string, string>
            {
                ["vnp_Version"] = "2.1.0",
                ["vnp_Command"] = "pay",
                ["vnp_TmnCode"] = tmnCode,
                ["vnp_Amount"] = ((long)(order.TotalAmount * 100)).ToString(CultureInfo.InvariantCulture),
                ["vnp_CreateDate"] = vnTime.ToString("yyyyMMddHHmmss"),
                ["vnp_ExpireDate"] = expireTime.ToString("yyyyMMddHHmmss"),
                ["vnp_CurrCode"] = "VND",
                ["vnp_IpAddr"] = ipAddr,
                ["vnp_Locale"] = "vn",
                ["vnp_OrderInfo"] = $"Thanh toan don hang {order.Code}",
                ["vnp_OrderType"] = "other",
                ["vnp_ReturnUrl"] = returnUrl,
                ["vnp_TxnRef"] = order.Code
            };

            var hashData = BuildHashData(vnpParams);
            var secureHash = HmacSha512(hashSecret, hashData);
            var query = BuildQuery(vnpParams);

            return $"{baseUrl}?{query}&vnp_SecureHash={secureHash}";
        }

        public bool ValidateSignature(IQueryCollection queryCollection)
        {
            var hashSecret = (_configuration["Vnpay:HashSecret"] ?? "").Trim();
            var receivedHash = queryCollection["vnp_SecureHash"].ToString();

            if (string.IsNullOrWhiteSpace(hashSecret) || string.IsNullOrWhiteSpace(receivedHash))
                return false;

            var vnpParams = new SortedDictionary<string, string>();

            foreach (var key in queryCollection.Keys)
            {
                if (!string.IsNullOrWhiteSpace(key)
                    && key.StartsWith("vnp_")
                    && key != "vnp_SecureHash"
                    && key != "vnp_SecureHashType")
                {
                    vnpParams[key] = queryCollection[key].ToString();
                }
            }

            var hashData = BuildHashData(vnpParams);
            var calculatedHash = HmacSha512(hashSecret, hashData);

            return string.Equals(receivedHash, calculatedHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string BuildQuery(SortedDictionary<string, string> data)
        {
            return string.Join("&", data.Select(x =>
                $"{WebUtility.UrlEncode(x.Key)}={WebUtility.UrlEncode(x.Value)}"));
        }

        private static string BuildHashData(SortedDictionary<string, string> data)
        {
            return string.Join("&", data.Select(x =>
                $"{WebUtility.UrlEncode(x.Key)}={WebUtility.UrlEncode(x.Value)}"));
        }

        private static string HmacSha512(string key, string inputData)
        {
            var keyBytes = Encoding.UTF8.GetBytes(key);
            var inputBytes = Encoding.UTF8.GetBytes(inputData);

            using var hmac = new HMACSHA512(keyBytes);
            var hashBytes = hmac.ComputeHash(inputBytes);

            return BitConverter.ToString(hashBytes)
                .Replace("-", "")
                .ToLowerInvariant();
        }

        private static string GetIpAddress(HttpContext context)
        {
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwardedFor))
            {
                var firstIp = forwardedFor.Split(',').FirstOrDefault()?.Trim();
                if (!string.IsNullOrWhiteSpace(firstIp))
                    return firstIp;
            }

            var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(realIp))
                return realIp.Trim();

            var ip = context.Connection.RemoteIpAddress?.ToString();
            return string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip;
        }

        private static DateTime GetVietnamTimeNow()
        {
            try
            {
                // Linux / Docker
                var tz = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                try
                {
                    // Windows
                    var tz = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                    return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
                }
                catch
                {
                    return DateTime.UtcNow.AddHours(7);
                }
            }
        }
    }
}