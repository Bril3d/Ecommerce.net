using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers;

public class CheckoutController : Controller
{
    private readonly EcommerceDbContext _context;

    public CheckoutController(EcommerceDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var cartItems = await _context.CartItems
            .Include(c => c.Product)
            .Where(c => c.SessionId == HttpContext.Session.Id)
            .ToListAsync();
        
        if (!cartItems.Any())
        {
            return RedirectToAction("Index", "Home");
        }

        return View(cartItems);
    }

    [HttpPost]
    public async Task<IActionResult> ProcessCheckout(Order order)
    {
        if (ModelState.IsValid)
        {
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.SessionId == HttpContext.Session.Id)
                .ToListAsync();

            if (!cartItems.Any()) return RedirectToAction("Index", "Home");

            order.TotalAmount = cartItems.Sum(c => c.Quantity * (c.Product?.Price ?? 0));
            order.OrderDate = DateTime.Now;
            order.Status = "Pending";

            _context.Add(order);
            await _context.SaveChangesAsync(); // Save to get Order ID

            // Clear cart
            _context.CartItems.RemoveRange(cartItems);
            await _context.SaveChangesAsync();
            
            // Pass the saved Order object to the confirmation view
            return View("OrderConfirmation", order);
        }
        
        // If validation fails, re-display checkout with cart items
        var items = await _context.CartItems
            .Include(c => c.Product)
            .Where(c => c.SessionId == HttpContext.Session.Id)
            .ToListAsync();
            
        return View("Index", items);
    }

    public IActionResult OrderConfirmation()
    {
        return View();
    }
}
