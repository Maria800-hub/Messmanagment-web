using MessManagement.Data;
using MessManagement.Models;
using MessManagement.Services;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MessManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;
        private readonly IJwtService _jwtService;

        public AccountController(
            ApplicationDbContext context,
            ILogger<AccountController> logger,
            IJwtService jwtService)
        {
            _context = context;
            _logger = logger;
            _jwtService = jwtService;
        }

        // ----------------------------- LOGIN (GET) -----------------------------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            // Debug current authentication status
            _logger.LogInformation($"Login GET - IsAuthenticated: {User.Identity.IsAuthenticated}");

            if (User.Identity.IsAuthenticated)
            {
                _logger.LogInformation("User already authenticated, redirecting to Home/Index");
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // ----------------------------- LOGIN (POST) - MVC VIEWS -----------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login(Models.LoginModel model, string role = "User")
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == model.Username && u.IsActive);

                if (user == null)
                {
                    ModelState.AddModelError("", "❌ User not found. Please register first.");
                    return View(model);
                }

                // FIXED: Simple password comparison
                if (model.Password != user.PasswordHash)
                {
                    ModelState.AddModelError("", "❌ Invalid password.");
                    return View(model);
                }

                if (user.Role != role)
                {
                    ModelState.AddModelError("", $"❌ Invalid role selection. This account is registered as {user.Role}.");
                    return View(model);
                }

                // Create Claims - ADD THIS DEBUG CLAIM
                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("FullName", user.FullName),
            new Claim("UserId", user.UserId.ToString()),
            new Claim("Role", user.Role), // ADD THIS DUPLICATE FOR EASIER ACCESS
            new Claim(ClaimTypes.Email, user.Email ?? ""),
            new Claim("LoginTime", DateTime.Now.ToString()) // ADD FOR DEBUG
        };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2),
                    AllowRefresh = true
                };

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                TempData["SuccessMessage"] = user.Role == "Admin"
                    ? $"🚀 Welcome Admin {user.FullName}!"
                    : $"👋 Welcome {user.FullName}!";

                // FIXED: Redirect to Home/Index - REMOVE userId parameter for both
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Error during login for user '{model.Username}'.");
                ModelState.AddModelError("", "❌ An error occurred during login. Please try again.");
                return View(model);
            }
        }

        // ----------------------------- API LOGIN (POST) - JWT TOKEN -----------------------------
        [HttpPost("api/account/login")]
        [AllowAnonymous]
        public async Task<IActionResult> ApiLogin([FromBody] ApiLoginModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Username == model.Username && u.IsActive);

                if (user == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Invalid credentials"
                    });
                }

                // Simple password check
                if (model.Password != user.PasswordHash)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Invalid credentials"
                    });
                }

                // Generate JWT Token
                var token = _jwtService.GenerateToken(user);

                return Ok(new
                {
                    success = true,
                    message = "Login successful",
                    token = token,
                    user = new
                    {
                        user.UserId,
                        user.Username,
                        user.FullName,
                        user.Email,
                        user.Role,
                        user.IsActive
                    },
                    expires = DateTime.UtcNow.AddMinutes(120).ToString("yyyy-MM-ddTHH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API Login error for user: {Username}", model.Username);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error"
                });
            }
        }

        // ----------------------------- REGISTER (GET) -----------------------------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // ----------------------------- REGISTER (POST) -----------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Register(Models.RegisterModel model)
        {
            try
            {
                _logger.LogInformation($"=== REGISTRATION PROCESS STARTED ===");

                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                {
                    ModelState.AddModelError("Username", "❌ Username already exists. Please choose another.");
                    return View(model);
                }

                var user = new User
                {
                    Username = model.Username.Trim(),
                    FullName = model.FullName.Trim(),
                    Email = string.IsNullOrEmpty(model.Email) ? null : model.Email.Trim(),
                    Role = "User",
                    PasswordHash = model.Password,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"✅ New user registered: {user.Username} with ID: {user.UserId}");

                // Auto Login
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Role, user.Role),
                    new Claim("FullName", user.FullName),
                    new Claim("UserId", user.UserId.ToString()),
                    new Claim(ClaimTypes.Email, user.Email ?? "")
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2),
                    AllowRefresh = true
                };

                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                TempData["SuccessMessage"] = "🎉 Registration successful! Welcome to the Mess Management System.";

                // FIXED: Redirect to Home/Index instead of UserDashboard
                _logger.LogInformation($"🎯 REDIRECTING NEW USER TO: Home/Index with userId: {user.UserId}");
                return RedirectToAction("Index", "Home", new { userId = user.UserId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"❌ Error during registration for user '{model.Username}'.");
                ModelState.AddModelError("", "❌ An error occurred during registration. Please try again.");
                return View(model);
            }
        }

        // ----------------------------- API REGISTER (POST) - JWT TOKEN -----------------------------
        [HttpPost("api/account/register")]
        [AllowAnonymous]
        public async Task<IActionResult> ApiRegister([FromBody] ApiRegisterModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        errors = ModelState.Values
                            .SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Username already exists. Please choose another."
                    });
                }

                var user = new User
                {
                    Username = model.Username.Trim(),
                    FullName = model.FullName.Trim(),
                    Email = string.IsNullOrEmpty(model.Email) ? null : model.Email.Trim(),
                    Role = "User",
                    PasswordHash = model.Password,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Generate JWT Token for immediate login
                var token = _jwtService.GenerateToken(user);

                return Ok(new
                {
                    success = true,
                    message = "Registration successful",
                    token = token,
                    user = new
                    {
                        user.UserId,
                        user.Username,
                        user.FullName,
                        user.Email,
                        user.Role,
                        user.IsActive
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "API Registration error for user: {Username}", model.Username);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Internal server error during registration"
                });
            }
        }

        // ----------------------------- LOGOUT -----------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "👋 You have been logged out successfully.";
            return RedirectToAction("Login", "Account");
        }

        // ----------------------------- API LOGOUT -----------------------------
        [HttpPost("api/account/logout")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public IActionResult ApiLogout()
        {
            // For JWT, logout is client-side (just discard the token)
            return Ok(new
            {
                success = true,
                message = "Logout successful. Please discard your token."
            });
        }

        // ----------------------------- VALIDATE TOKEN -----------------------------
        [HttpGet("api/account/validate-token")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public IActionResult ValidateToken()
        {
            var userClaims = new
            {
                UserId = User.FindFirst("UserId")?.Value,
                Username = User.Identity?.Name,
                FullName = User.FindFirst("FullName")?.Value,
                Role = User.FindFirst(ClaimTypes.Role)?.Value,
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                IsActive = User.FindFirst("IsActive")?.Value
            };

            return Ok(new
            {
                success = true,
                message = "Token is valid",
                user = userClaims
            });
        }

        // ----------------------------- REFRESH TOKEN -----------------------------
        [HttpPost("api/account/refresh-token")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> RefreshToken()
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId) || !int.TryParse(userId, out int id))
                {
                    return Unauthorized(new { success = false, message = "Invalid token" });
                }

                var user = await _context.Users.FindAsync(id);
                if (user == null || !user.IsActive)
                {
                    return Unauthorized(new { success = false, message = "User not found or inactive" });
                }

                // Generate new token
                var newToken = _jwtService.GenerateToken(user);

                return Ok(new
                {
                    success = true,
                    token = newToken,
                    expires = DateTime.UtcNow.AddMinutes(120).ToString("yyyy-MM-ddTHH:mm:ss")
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing token");
                return StatusCode(500, new { success = false, message = "Error refreshing token" });
            }
        }

        // ----------------------------- GET USER PROFILE -----------------------------
        [HttpGet("api/account/profile")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme + "," + CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId) || !int.TryParse(userId, out int id))
                {
                    return Unauthorized(new { success = false, message = "Invalid user" });
                }

                var user = await _context.Users
                    .Select(u => new
                    {
                        u.UserId,
                        u.Username,
                        u.FullName,
                        u.Email,
                        u.Role,
                        u.IsActive,
                        u.CreatedAt
                    })
                    .FirstOrDefaultAsync(u => u.UserId == id);

                if (user == null)
                {
                    return NotFound(new { success = false, message = "User not found" });
                }

                return Ok(new
                {
                    success = true,
                    user = user
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user profile");
                return StatusCode(500, new { success = false, message = "Error getting profile" });
            }
        }

        // ----------------------------- UPDATE PROFILE -----------------------------
        [HttpPost("api/account/update-profile")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme + "," + CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId) || !int.TryParse(userId, out int id))
                {
                    return Unauthorized(new { success = false, message = "Invalid user" });
                }

                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return NotFound(new { success = false, message = "User not found" });
                }

                // Check if new username already exists (if changed)
                if (!string.IsNullOrEmpty(model.Username) && model.Username != user.Username)
                {
                    if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                    {
                        return BadRequest(new { success = false, message = "Username already exists" });
                    }
                    user.Username = model.Username;
                }

                if (!string.IsNullOrEmpty(model.FullName))
                {
                    user.FullName = model.FullName;
                }

                if (!string.IsNullOrEmpty(model.Email))
                {
                    user.Email = model.Email;
                }

                await _context.SaveChangesAsync();

                // If username changed, update token if using JWT
                var updatedToken = Request.Headers["Authorization"].Any() ? _jwtService.GenerateToken(user) : null;

                return Ok(new
                {
                    success = true,
                    message = "Profile updated successfully",
                    token = updatedToken,
                    user = new
                    {
                        user.UserId,
                        user.Username,
                        user.FullName,
                        user.Email,
                        user.Role
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                return StatusCode(500, new { success = false, message = "Error updating profile" });
            }
        }

        // ----------------------------- CHANGE PASSWORD -----------------------------
        [HttpPost("api/account/change-password")]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme + "," + CookieAuthenticationDefaults.AuthenticationScheme)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId) || !int.TryParse(userId, out int id))
                {
                    return Unauthorized(new { success = false, message = "Invalid user" });
                }

                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    return NotFound(new { success = false, message = "User not found" });
                }

                // Verify current password
                if (model.CurrentPassword != user.PasswordHash)
                {
                    return BadRequest(new { success = false, message = "Current password is incorrect" });
                }

                // Update to new password
                user.PasswordHash = model.NewPassword;
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Password changed successfully"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                return StatusCode(500, new { success = false, message = "Error changing password" });
            }
        }

        // ----------------------------- Debug action to check authentication -----------------------------
        [AllowAnonymous]
        public IActionResult DebugAuth()
        {
            var info = new
            {
                IsAuthenticated = User.Identity.IsAuthenticated,
                UserName = User.Identity.Name,
                Role = User.FindFirst(ClaimTypes.Role)?.Value,
                UserId = User.FindFirst("UserId")?.Value,
                Claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList()
            };

            return Json(info);
        }

        // ----------------------------- ACCESS DENIED -----------------------------
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }

    // ----------------------------- API MODEL CLASSES -----------------------------
    // These are separate from the Models used by Views

    public class ApiLoginModel
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class ApiRegisterModel
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
    }

    public class UpdateProfileModel
    {
        public string? Username { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
    }

    public class ChangePasswordModel
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}