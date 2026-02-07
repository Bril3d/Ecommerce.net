using Ecommerce.Models;

namespace Ecommerce.Data;

public static class DbInitializer
{
    public static void Initialize(EcommerceDbContext context)
    {
        // For development, ensure we have a fresh schema if the tables are missing.
        // EnsureCreated will only create tables if the DB exists but is empty of EF metadata.
        // However, with Postgres, it's safer to just EnsureCreated once we are connected.
        context.Database.EnsureCreated();

        // Look for any products.
        if (context.Products.Any())
        {
            return;   // DB has been seeded
        }

        var products = new Product[]
        {
            new Product{Name="Smartphone X", Description="Latest and greatest smartphone", Price=999.99m, ImageUrl="https://placehold.co/400x300?text=Phone"},
            new Product{Name="Laptop Pro", Description="Powerful laptop for pro users", Price=1999.99m, ImageUrl="https://placehold.co/400x300?text=Laptop"},
            new Product{Name="Wireless Headphones", Description="Noise cancelling headphones", Price=299.99m, ImageUrl="https://placehold.co/400x300?text=Headphones"},
            new Product{Name="Smart Watch", Description="Track your fitness", Price=199.99m, ImageUrl="https://placehold.co/400x300?text=Watch"},
            new Product{Name="4K Monitor", Description="Crystal clear display", Price=499.99m, ImageUrl="https://placehold.co/400x300?text=Monitor"},
            new Product{Name="Mechanical Keyboard", Description="Clicky and tactile", Price=129.99m, ImageUrl="https://placehold.co/400x300?text=Keyboard"},
            new Product{Name="Gaming Mouse", Description="High precision mouse", Price=79.99m, ImageUrl="https://placehold.co/400x300?text=Mouse"},
            new Product{Name="Tablet Air", Description="Lightweight and powerful", Price=599.99m, ImageUrl="https://placehold.co/400x300?text=Tablet"}
        };

        foreach (var p in products)
        {
            context.Products.Add(p);
        }
        context.SaveChanges();

        // Seed Users
        if (!context.Users.Any())
        {
            var adminUser = new User
            {
                Email = "admin@ecommerce.com",
                Password = "admin", // Simple password for demo
                FullName = "Store Administrator",
                IsAdmin = true
            };
            context.Users.Add(adminUser);
            context.SaveChanges();
        }
    }
}
