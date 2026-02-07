using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Ecommerce.Data;

// Fix for Npgsql UTC/Local timestamp issue
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<EcommerceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<EcommerceDbContext>();
        
        // Wait for Postgres to be ready (up to 30 seconds)
        int maxRetries = 15;
        int delayMs = 2000;
        bool isReady = false;

        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                if (context.Database.CanConnect())
                {
                    isReady = true;
                    break;
                }
            }
            catch
            {
                // Ignore and retry
            }
            logger.LogWarning($"Database not ready yet. Retrying in {delayMs/1000}s... (Attempt {i+1}/{maxRetries})");
            Thread.Sleep(delayMs);
        }

        if (isReady)
        {
            logger.LogInformation("Database connected. Initializing...");
            DbInitializer.Initialize(context);
            logger.LogInformation("Database initialization complete.");
        }
        else
        {
            logger.LogCritical("Could not connect to database after multiple retries.");
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred during DB initialization.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
