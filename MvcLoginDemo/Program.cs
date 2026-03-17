using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MvcLoginDemo.Models;
using MvcLoginDemo.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IPasswordHasher<User>, BcryptPasswordHasher>();

var app = builder.Build();

ApplyMigrations(app);

if (args.Any(arg => string.Equals(arg, "--apply-migrations", StringComparison.OrdinalIgnoreCase)))
{
    Console.WriteLine("Entity Framework migrations applied successfully.");
    return;
}

if (args.Any(arg => string.Equals(arg, "--rehash-passwords", StringComparison.OrdinalIgnoreCase)))
{
    await RehashPasswordsAsync(app);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();

static void ApplyMigrations(IHost app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

static async Task RehashPasswordsAsync(IHost app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

    var users = await db.Users.ToListAsync();
    var updated = 0;
    var skippedLegacy = 0;

    foreach (var user in users)
    {
        var storedPassword = user.Password ?? string.Empty;
        if (storedPassword.StartsWith("$2", StringComparison.Ordinal))
        {
            continue; // already bcrypt
        }

        if (storedPassword.StartsWith("AQAAAA", StringComparison.Ordinal))
        {
            skippedLegacy++;
            continue; // PBKDF2 hashes need user login to convert
        }

        if (string.IsNullOrWhiteSpace(storedPassword))
        {
            continue;
        }

        user.Password = passwordHasher.HashPassword(user, storedPassword);
        updated++;
    }

    if (updated > 0)
    {
        await db.SaveChangesAsync();
    }

    Console.WriteLine($"Rehashed {updated} plaintext password(s). {skippedLegacy} PBKDF2 hash(es) will convert at next successful login.");
}
