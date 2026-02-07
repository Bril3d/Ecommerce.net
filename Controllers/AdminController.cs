using System.Security.Claims;
using Ecommerce.Data;
using Ecommerce.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Controllers;

[Authorize]
public class AdminController : Controller
{
    private readonly EcommerceDbContext _context;

    public AdminController(EcommerceDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var totalSales = await _context.Orders.SumAsync(o => o.TotalAmount);
        var orderCount = await _context.Orders.CountAsync();
        var userCount = await _context.Users.CountAsync();
        var productCount = await _context.Products.CountAsync();

        var model = new AdminDashboardViewModel
        {
            TotalSales = totalSales,
            OrderCount = orderCount,
            UserCount = userCount,
            ProductCount = productCount,
            RecentOrders = await _context.Orders.OrderByDescending(o => o.OrderDate).Take(5).ToListAsync()
        };

        return View(model);
    }

    // Product Management
    public async Task<IActionResult> Products(string searchString, decimal? minPrice, decimal? maxPrice)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var products = _context.Products.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            products = products.Where(p => p.Name.Contains(searchString) || p.Description.Contains(searchString));
        }

        if (minPrice.HasValue)
        {
            products = products.Where(p => p.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            products = products.Where(p => p.Price <= maxPrice.Value);
        }

        ViewData["CurrentFilter"] = searchString;
        ViewData["MinPrice"] = minPrice;
        ViewData["MaxPrice"] = maxPrice;

        return View(await products.ToListAsync());
    }

    [HttpGet]
    public IActionResult CreateProduct()
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct(Product product)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        if (ModelState.IsValid)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Products));
        }
        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var product = await _context.Products.FindAsync(id);
        if (product == null) return NotFound();

        return View(product);
    }

    [HttpPost]
    public async Task<IActionResult> EditProduct(Product product)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        if (ModelState.IsValid)
        {
            _context.Update(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Products));
        }
        return View(product);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var product = await _context.Products.FindAsync(id);
        if (product != null)
        {
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Products));
    }

    // Order Management
    public async Task<IActionResult> Orders(string searchString, string status, DateTime? startDate, DateTime? endDate)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var orders = _context.Orders.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            // Search by Customer Name or ID (if ID is handled as string search, otherwise check if int)
            orders = orders.Where(o => o.CustomerName.Contains(searchString) || o.Id.ToString().Contains(searchString));
        }

        if (!string.IsNullOrEmpty(status) && status != "All")
        {
             orders = orders.Where(o => o.Status == status);
        }

        if (startDate.HasValue)
        {
            orders = orders.Where(o => o.OrderDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            // Include the whole end date
            orders = orders.Where(o => o.OrderDate < endDate.Value.AddDays(1));
        }

        ViewData["CurrentFilter"] = searchString;
        ViewData["StatusFilter"] = status;
        ViewData["StartDate"] = startDate?.ToString("yyyy-MM-dd");
        ViewData["EndDate"] = endDate?.ToString("yyyy-MM-dd");

        return View(await orders.OrderByDescending(o => o.OrderDate).ToListAsync());
    }

    public async Task<IActionResult> OrderDetails(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) return NotFound();

        return View(order);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateOrderStatus(int id, string status)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var order = await _context.Orders.FindAsync(id);
        if (order != null)
        {
            order.Status = status;
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteOrder(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var order = await _context.Orders.FindAsync(id);
        if (order != null)
        {
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Orders));
    }

    // User Management
    public async Task<IActionResult> Users(string searchString, string role)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var users = _context.Users.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            users = users.Where(u => u.FullName.Contains(searchString) || u.Email.Contains(searchString));
        }

        if (!string.IsNullOrEmpty(role))
        {
            if (role == "Admin")
            {
                users = users.Where(u => u.IsAdmin);
            }
            else if (role == "User")
            {
                users = users.Where(u => !u.IsAdmin);
            }
        }

        ViewData["CurrentFilter"] = searchString;
        ViewData["RoleFilter"] = role;

        return View(await users.ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> EditUser(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var user = await _context.Users.FindAsync(id);
        if (user == null) return NotFound();

        return View(user);
    }

    [HttpPost]
    public async Task<IActionResult> EditUser(User updatedUser)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        if (ModelState.IsValid)
        {
            var user = await _context.Users.FindAsync(updatedUser.Id);
            if (user == null) return NotFound();

            user.FullName = updatedUser.FullName;
            user.Email = updatedUser.Email;
            user.IsAdmin = updatedUser.IsAdmin;
            
            // Note: Password update is omitted here for security/standard practice 
            // but can be added if needed with proper hashing.

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Users));
        }
        return View(updatedUser);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var user = await _context.Users.FindAsync(id);
        if (user != null)
        {
            // Prevent admin from deleting themselves
            if (user.Email == User.Identity?.Name)
            {
                return RedirectToAction(nameof(Users));
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleAdmin(int id)
    {
        if (!IsUserAdmin()) return RedirectToAction("Index", "Home");

        var user = await _context.Users.FindAsync(id);
        if (user != null && user.Email != User.Identity?.Name)
        {
            user.IsAdmin = !user.IsAdmin;
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Users));
    }

    private bool IsUserAdmin()
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email)) return false;
        
        var user = _context.Users.FirstOrDefault(u => u.Email == email);
        return user?.IsAdmin ?? false;
    }
}

public class AdminDashboardViewModel
{
    public decimal TotalSales { get; set; }
    public int OrderCount { get; set; }
    public int UserCount { get; set; }
    public int ProductCount { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
}
