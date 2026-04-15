using btapweb2.Models;
using Microsoft.AspNetCore.Http;

namespace btapweb2.Services
{
    public interface IVnpayService
    {
        string CreatePaymentUrl(HttpContext context, Order order);
        bool ValidateSignature(IQueryCollection queryCollection);
    }
}