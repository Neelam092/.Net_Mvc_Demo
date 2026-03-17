using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcLoginDemo.Models;
using MvcLoginDemo.ViewModels;
using System.Linq;

namespace MvcLoginDemo.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IPasswordHasher<User> _passwordHasher;

        public AccountController(ApplicationDbContext dbContext, IPasswordHasher<User> passwordHasher)
        {
            _dbContext = dbContext;
            _passwordHasher = passwordHasher;
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (IsLoggedIn())
            {
                return RedirectToAction(nameof(Dashboard));
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var normalizedUsername = model.Username.Trim();
            var normalizedEmail = model.Email.Trim();

            var exists = await _dbContext.Users
                .AnyAsync(u => u.Username == normalizedUsername || u.Email == normalizedEmail);

            if (exists)
            {
                ModelState.AddModelError(string.Empty, "Username or email already exists.");
                return View(model);
            }

            var user = new User
            {
                Username = normalizedUsername,
                Email = normalizedEmail
            };

            user.Password = _passwordHasher.HashPassword(user, model.Password);

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            TempData["RegisterSuccess"] = "Registration successful. Please log in.";
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (IsLoggedIn())
            {
                return RedirectToAction(nameof(Dashboard));
            }

            ViewBag.RegisterSuccess = TempData["RegisterSuccess"];
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == model.Username.Trim());

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            var storedPassword = user.Password ?? string.Empty;
            var verificationResult = _passwordHasher.VerifyHashedPassword(user, storedPassword, model.Password);

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.Password = _passwordHasher.HashPassword(user, model.Password);
                await _dbContext.SaveChangesAsync();
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Email", user.Email);

            return RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _dbContext.Users.FindAsync(userId.Value);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction(nameof(Login));
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public async Task<IActionResult> UserList()
        {
            if (!IsAdmin())
            {
                return RedirectToAction(nameof(Dashboard));
            }

            var users = await _dbContext.Users
                .OrderBy(u => u.Username)
                .ToListAsync();

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> UserRegistrationTrend()
        {
            if (!IsLoggedIn())
            {
                return Unauthorized();
            }

            var data = await _dbContext.Users
                .GroupBy(u => u.CreatedAtUtc.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Date = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            var payload = data.Select(d => new
            {
                date = d.Date.ToString("yyyy-MM-dd"),
                count = d.Count
            });

            return Json(payload);
        }

        private bool IsLoggedIn() => HttpContext.Session.GetInt32("UserId") != null;

        private bool IsAdmin()
        {
            if (!IsLoggedIn())
            {
                return false;
            }

            var username = HttpContext.Session.GetString("Username");
            return !string.IsNullOrWhiteSpace(username) && username.Equals("admin", StringComparison.OrdinalIgnoreCase);
        }
    }
}
