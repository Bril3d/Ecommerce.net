using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers;

public class CartController : Controller
{
    private readonly EcommerceDbContext _context;

    public CartController(EcommerceDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var cartItems = await _context.CartItems
            .Include(c => c.Product)
            .Where(c => c.SessionId == HttpContext.Session.Id)
            .ToListAsync();
        
        return View(cartItems);
    }

    [HttpPost]
    public async Task<IActionResult> AddToCart(int productId)
    {
        // Ensure session creation
        HttpContext.Session.SetString("Init", "true");

        var cartItem = await _context.CartItems
            .FirstOrDefaultAsync(c => c.SessionId == HttpContext.Session.Id && c.ProductId == productId);

        if (cartItem != null)
        {
            cartItem.Quantity++;
            _context.Update(cartItem);
        }
        else
        {
            cartItem = new CartItem
            {
                ProductId = productId,
                SessionId = HttpContext.Session.Id,
                Quantity = 1
            };
            _context.Add(cartItem);
        }
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RemoveFromCart(int id)
    {
        var cartItem = await _context.CartItems.FindAsync(id);
        if (cartItem != null)
        {
            _context.CartItems.Remove(cartItem);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
