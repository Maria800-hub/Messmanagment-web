using MessManagement.Data;
using MessManagement.Models;
using MessManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MessManagement.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly DashboardService _dashboardService;

        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger, DashboardService dashboardService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _dashboardService = dashboardService ?? throw new ArgumentNullException(nameof(dashboardService));
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                _logger.LogInformation($"=== HOME INDEX STARTED ===");
                _logger.LogInformation($"User.Identity.Name: {User.Identity?.Name}");
                _logger.LogInformation($"IsAuthenticated: {User.Identity?.IsAuthenticated}");
                _logger.LogInformation($"Claims: {string.Join(", ", User.Claims.Select(c => $"{c.Type}:{c.Value}"))}");

                // Check if user is authenticated
                if (!User.Identity.IsAuthenticated)
                {
                    _logger.LogWarning("User not authenticated, redirecting to login");
                    return RedirectToAction("Login", "Account");
                }

                // Get user ID from claims
                var userIdClaim = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userIdClaim))
                {
                    _logger.LogError("UserId claim not found in user claims");
                    return RedirectToAction("Login", "Account");
                }

                if (!int.TryParse(userIdClaim, out int userId))
                {
                    _logger.LogError($"Invalid UserId claim value: {userIdClaim}");
                    return RedirectToAction("Login", "Account");
                }

                // Get user from database
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserId == userId && u.IsActive);

                if (user == null)
                {
                    _logger.LogError($"User not found in database for ID: {userId}");
                    return RedirectToAction("Login", "Account");
                }

                _logger.LogInformation($"User found: {user.Username}, Role: {user.Role}");

                // Check role from CLAIMS (not from database query - more reliable)
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? user.Role;

                if (string.IsNullOrEmpty(userRole))
                {
                    _logger.LogError("User role not found");
                    return RedirectToAction("Login", "Account");
                }

                // Role-based routing
                if (userRole == "Admin")
                {
                    _logger.LogInformation("Redirecting to Admin Dashboard");

                    // Load admin dashboard stats
                    var stats = await _dashboardService.GetAdminDashboardStats();
                    stats.PendingPayments = 0;

                    ViewData["UserRole"] = "Admin";
                    ViewData["UserName"] = user.FullName;
                    ViewData["UserId"] = user.UserId.ToString();

                    // Return AdminDashboard view directly
                    return View("AdminDashboard", stats);
                }
                else // User role
                {
                    _logger.LogInformation("Redirecting to User Dashboard for user: " + user.FullName);

                    // Load user dashboard stats
                    var stats = await _dashboardService.GetUserDashboardStats(user.UserId);

                    var member = await _context.Members
                        .FirstOrDefaultAsync(m => m.UserId == user.UserId && m.IsActive);

                    var model = new
                    {
                        TodaysBreakfast = stats.TodaysBreakfast,
                        TodaysLunch = stats.TodaysLunch,
                        TodaysDinner = stats.TodaysDinner,
                        TodaysMealsCount = stats.TodaysMealsCount,
                        MonthlyAttendance = stats.MonthlyAttendance,
                        CurrentBillAmount = stats.CurrentBillAmount,
                        AttendanceRate = stats.AttendanceRate,
                        TotalMonthlyMeals = stats.TotalMonthlyMeals,
                        MemberId = member?.MemberId ?? 0,
                        UserName = stats.UserName
                    };

                    ViewData["UserRole"] = "User";
                    ViewData["UserName"] = user.FullName;
                    ViewData["UserId"] = user.UserId.ToString();
                    ViewData["MemberId"] = model.MemberId;

                    // Return UserDashboard view directly
                    return View("UserDashboard", model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Home/Index");
                TempData["ErrorMessage"] = "Error loading dashboard";
                return RedirectToAction("Login", "Account");
            }
        }
        // UPDATE PROFILE ACTION (unchanged)
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(int UserId, int MemberId, string FullName, string Username, string Email, string Phone, string RollNo = "", string Address = "")
        {
            try
            {
                var currentUserIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(currentUserIdClaim, out int currentUserId) || currentUserId != UserId)
                {
                    return Json(new { success = false, message = "Unauthorized access" });
                }

                // Update User
                var user = await _context.Users.FindAsync(UserId);
                if (user != null)
                {
                    user.FullName = FullName;
                    user.Username = Username;
                    user.Email = Email;
                }

                // Update Member
                var member = await _context.Members.FindAsync(MemberId);
                if (member != null && member.UserId == UserId)
                {
                    member.Phone = Phone;
                    member.RollNo = RollNo;
                    member.Address = Address;
                }

                await _context.SaveChangesAsync();

                // Update claims if needed
                var claimsIdentity = User.Identity as ClaimsIdentity;
                if (claimsIdentity != null)
                {
                    var fullNameClaim = claimsIdentity.FindFirst("FullName");
                    if (fullNameClaim != null)
                        claimsIdentity.RemoveClaim(fullNameClaim);

                    claimsIdentity.AddClaim(new Claim("FullName", FullName));
                }

                return Json(new { success = true, message = "Profile updated successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating profile");
                return Json(new { success = false, message = "Error updating profile" });
            }
        }

        // CHANGE PASSWORD ACTION (unchanged)
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string CurrentPassword, string NewPassword)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                {
                    return Json(new { success = false, message = "Unauthorized" });
                }

                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Verify current password
                if (user.PasswordHash != CurrentPassword) // In real app, use hashed passwords
                {
                    return Json(new { success = false, message = "Current password is incorrect" });
                }

                // Update password
                user.PasswordHash = NewPassword; // In real app, hash the password
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Password changed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error changing password");
                return Json(new { success = false, message = "Error changing password" });
            }
        }

        // DELETE ACCOUNT ACTION (unchanged)
        [HttpPost]
        public async Task<IActionResult> DeleteAccount(string Password)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                {
                    return Json(new { success = false, message = "Unauthorized" });
                }

                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                // Verify password
                if (user.PasswordHash != Password) // In real app, use hashed passwords
                {
                    return Json(new { success = false, message = "Incorrect password" });
                }

                // Soft delete - mark as inactive
                var member = await _context.Members.FirstOrDefaultAsync(m => m.UserId == userId);
                if (member != null)
                {
                    member.IsActive = false;
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Account deleted successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting account");
                return Json(new { success = false, message = "Error deleting account" });
            }
        }

        // API FOR CURRENT BILL STATUS - SIMPLIFIED (No payment status)
        [HttpGet("api/bills/current-bill")]
        public async Task<IActionResult> GetCurrentBillStatus(int memberId, string month = null)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                // Verify member belongs to user
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == memberId && m.UserId == userId);

                if (member == null)
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                var currentMonth = !string.IsNullOrEmpty(month) ? month : DateTime.Now.ToString("yyyy-MM");

                // Always calculate from attendance to get accurate counts
                var billDetails = await CalculateBillDetails(memberId, currentMonth);

                // SIMPLIFIED: No payment status, just bill details
                return Ok(new
                {
                    success = true,
                    totalAmount = billDetails.TotalAmount,
                    totalMeals = billDetails.TotalMeals,
                    breakfastCount = billDetails.BreakfastCount,
                    lunchCount = billDetails.LunchCount,
                    dinnerCount = billDetails.DinnerCount,
                    morningTeaCount = billDetails.MorningTeaCount,
                    eveningTeaCount = billDetails.EveningTeaCount,
                    softDrinkCount = billDetails.SoftDrinkCount,
                    billingMonth = currentMonth,
                    monthName = GetMonthName(currentMonth)
                    // REMOVED: isPaid, dueDate
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current bill status");
                return StatusCode(500, new { success = false, message = "Error loading bill" });
            }
        }

        // VIEW MY BILLS - SIMPLIFIED
        public async Task<IActionResult> ViewMyBills()
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return RedirectToAction("Login", "Account");

                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.UserId == userId && m.IsActive);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found.";
                    return RedirectToAction("Index");
                }

                // Instead of getting from MonthlyBills table, calculate from attendance
                var currentMonth = DateTime.Now.ToString("yyyy-MM");
                var billDetails = await CalculateBillDetails(member.MemberId, currentMonth);

                // Create a simple bill object
                var bill = new
                {
                    MemberId = member.MemberId,
                    BillingMonth = currentMonth,
                    MonthName = GetMonthName(currentMonth),
                    TotalAmount = billDetails.TotalAmount,
                    BreakfastCount = billDetails.BreakfastCount,
                    LunchCount = billDetails.LunchCount,
                    DinnerCount = billDetails.DinnerCount,
                    TotalMeals = billDetails.TotalMeals,
                    // No payment status
                };

                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["MemberId"] = member.MemberId;

                return View("~/Views/Users/ViewMyBills.cshtml", new List<object> { bill });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading bills");
                TempData["ErrorMessage"] = "Error loading bills.";
                return RedirectToAction("Index");
            }
        }

        // DOWNLOAD BILL VIEW - SIMPLIFIED (No payment status)
        public async Task<IActionResult> DownloadBill(int? memberId, string month)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return RedirectToAction("Login", "Account");

                // If memberId is not provided or is 0, get it from logged-in user
                int actualMemberId = memberId ?? 0;
                if (actualMemberId == 0)
                {
                    var memberFromUser = await _context.Members
                        .FirstOrDefaultAsync(m => m.UserId == userId);
                    if (memberFromUser != null)
                        actualMemberId = memberFromUser.MemberId;
                }

                // Verify the member belongs to the logged-in user
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == actualMemberId && m.UserId == userId);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Unauthorized access to bill.";
                    return RedirectToAction("Index");
                }

                // Get bill details - Always calculate from attendance
                var currentMonth = !string.IsNullOrEmpty(month) ? month : DateTime.Now.ToString("yyyy-MM");
                var billDetails = await CalculateBillDetails(actualMemberId, currentMonth);

                // Get user's full name
                var user = await _context.Users.FindAsync(userId);
                string memberName = user?.FullName ?? user?.Username ?? "Member";

                // Create ViewModel - SIMPLIFIED (No payment status)
                var model = new MessManagement.Models.BillDownloadViewModel
                {
                    BillId = "BILL-" + DateTime.Now.ToString("yyyyMMddHHmmss"),
                    Month = GetMonthName(currentMonth),
                    Amount = billDetails.TotalAmount,
                    UserName = User.FindFirst("FullName")?.Value ?? User.Identity?.Name,
                    MemberName = memberName,
                    MemberId = actualMemberId,
                    BreakfastCount = billDetails.BreakfastCount,
                    LunchCount = billDetails.LunchCount,
                    DinnerCount = billDetails.DinnerCount,
                    MorningTeaCount = billDetails.MorningTeaCount,
                    EveningTeaCount = billDetails.EveningTeaCount,
                    SoftDrinkCount = billDetails.SoftDrinkCount,
                    TotalMeals = billDetails.TotalMeals,
                    Status = "Calculated" // Not "Generated" or "Paid"
                    // REMOVED: DueDate
                };

                ViewData["UserName"] = model.UserName;
                return View("~/Views/Users/BillDownload.cshtml", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading bill");
                TempData["ErrorMessage"] = "Error downloading bill.";
                return RedirectToAction("Index");
            }
        }

        // API FOR PDF DOWNLOAD - SIMPLIFIED
        [HttpGet("api/bills/download/pdf")]
        public async Task<IActionResult> DownloadBillPdf(int memberId, string month)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized();

                // Verify the member belongs to the logged-in user
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == memberId && m.UserId == userId);

                if (member == null)
                    return Unauthorized();

                // Get bill details
                var currentMonth = !string.IsNullOrEmpty(month) ? month : DateTime.Now.ToString("yyyy-MM");
                var billDetails = await CalculateBillDetails(memberId, currentMonth);

                // Get user's name
                var userObj = await _context.Users.FindAsync(userId);
                string memberName = userObj?.FullName ?? userObj?.Username ?? "Member";

                // Create a simple bill object
                var tempBill = new
                {
                    MemberId = memberId,
                    TotalAmount = billDetails.TotalAmount,
                    BillingMonth = currentMonth,
                    BreakfastCount = billDetails.BreakfastCount,
                    LunchCount = billDetails.LunchCount,
                    DinnerCount = billDetails.DinnerCount,
                    MorningTeaCount = billDetails.MorningTeaCount,
                    EveningTeaCount = billDetails.EveningTeaCount,
                    SoftDrinkCount = billDetails.SoftDrinkCount
                };

                // Generate PDF content
                string pdfContent = GeneratePdfContent(tempBill, memberName, billDetails);
                byte[] pdfBytes = System.Text.Encoding.UTF8.GetBytes(pdfContent);

                string fileName = $"MessBill_{GetMonthName(currentMonth).Replace(" ", "_")}_{memberId}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating PDF");
                return StatusCode(500, "Error generating PDF");
            }
        }

        // API FOR EXCEL DOWNLOAD - SIMPLIFIED
        [HttpGet("api/bills/download/excel")]
        public async Task<IActionResult> DownloadBillExcel(int memberId, string month)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized();

                // Verify the member belongs to the logged-in user
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == memberId && m.UserId == userId);

                if (member == null)
                    return Unauthorized();

                // Get or calculate bill details
                var currentMonth = !string.IsNullOrEmpty(month) ? month : DateTime.Now.ToString("yyyy-MM");
                var billDetails = await CalculateBillDetails(memberId, currentMonth);

                // Generate CSV WITHOUT payment status
                string csvContent = $"Mess Bill - {GetMonthName(currentMonth)}\n";
                csvContent += $"Bill ID,Month,Member ID,Member Name,Total Amount,Total Meals\n";
                csvContent += $"BILL-{DateTime.Now:yyyyMMddHHmmss},{currentMonth},{memberId},{member.User?.FullName},{billDetails.TotalAmount},{billDetails.TotalMeals}\n\n";
                csvContent += $"Meal Breakdown\n";
                csvContent += $"Meal Type,Count,Rate,Amount\n";
                csvContent += $"Breakfast,{billDetails.BreakfastCount},30,{billDetails.BreakfastCount * 30}\n";
                csvContent += $"Lunch,{billDetails.LunchCount},80,{billDetails.LunchCount * 80}\n";
                csvContent += $"Dinner,{billDetails.DinnerCount},50,{billDetails.DinnerCount * 50}\n";
                csvContent += $"Morning Tea,{billDetails.MorningTeaCount},10,{billDetails.MorningTeaCount * 10}\n";
                csvContent += $"Evening Tea,{billDetails.EveningTeaCount},10,{billDetails.EveningTeaCount * 10}\n";
                csvContent += $"Soft Drinks,{billDetails.SoftDrinkCount},20,{billDetails.SoftDrinkCount * 20}\n";
                csvContent += $"\n";
                csvContent += $"TOTAL,,,{billDetails.TotalAmount}\n";

                byte[] csvBytes = System.Text.Encoding.UTF8.GetBytes(csvContent);

                string fileName = $"MessBill_{GetMonthName(currentMonth).Replace(" ", "_")}_{memberId}.csv";
                return File(csvBytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating Excel");
                return StatusCode(500, "Error generating Excel file");
            }
        }

        // MEAL HISTORY (unchanged)
        public async Task<IActionResult> MealHistory(int days = 30)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return RedirectToAction("Login", "Account");

                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.UserId == userId && m.IsActive);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member profile not found.";
                    return RedirectToAction("Index");
                }

                var startDate = DateTime.Today.AddDays(-days);
                var meals = await _context.Attendance
                    .Where(a => a.MemberId == member.MemberId && a.Date >= startDate)
                    .OrderByDescending(a => a.Date)
                    .ToListAsync();

                ViewData["UserName"] = User.FindFirst("FullName")?.Value;
                ViewData["Days"] = days;
                ViewData["MemberId"] = member.MemberId;

                return View("~/Views/Users/MealHistory.cshtml", meals);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading meal history");
                TempData["ErrorMessage"] = "Error loading meal history.";
                return RedirectToAction("Index");
            }
        }

        // GET HELP/SUPPORT (unchanged)
        public IActionResult GetHelp()
        {
            ViewData["UserName"] = User.FindFirst("FullName")?.Value;
            return View("~/Views/Users/GetHelp.cshtml");
        }

        // SETTINGS (unchanged)
        public async Task<IActionResult> Settings()
        {
            var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
            if (!int.TryParse(userIdClaim, out int userId))
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(userId);
            var member = await _context.Members.FirstOrDefaultAsync(m => m.UserId == userId);

            var model = new { User = user, Member = member };
            return View("~/Views/Users/Settings.cshtml", model);
        }

        // API FOR GETTING BILL BY MONTH - SIMPLIFIED
        [HttpGet("api/bills/get-by-month")]
        public async Task<IActionResult> GetBillByMonth(int memberId, string month)
        {
            try
            {
                var userIdClaim = User.FindFirst("UserId")?.Value ?? "0";
                if (!int.TryParse(userIdClaim, out int userId))
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                // Verify member belongs to user
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == memberId && m.UserId == userId);

                if (member == null)
                    return Unauthorized(new { success = false, message = "Unauthorized" });

                // Calculate bill from attendance
                var billDetails = await CalculateBillDetails(memberId, month);

                return Ok(new
                {
                    success = true,
                    totalAmount = billDetails.TotalAmount,
                    totalMeals = billDetails.TotalMeals,
                    breakfastCount = billDetails.BreakfastCount,
                    lunchCount = billDetails.LunchCount,
                    dinnerCount = billDetails.DinnerCount,
                    morningTeaCount = billDetails.MorningTeaCount,
                    eveningTeaCount = billDetails.EveningTeaCount,
                    softDrinkCount = billDetails.SoftDrinkCount,
                    billingMonth = month,
                    monthName = GetMonthName(month)
                    // REMOVED: isPaid, dueDate
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting bill by month");
                return StatusCode(500, new { success = false, message = "Error loading bill" });
            }
        }

        // Calculate bill details from attendance - SIMPLIFIED
        private async Task<BillDetails> CalculateBillDetails(int memberId, string month)
        {
            try
            {
                // Parse month
                DateTime.TryParseExact(month + "-01", "yyyy-MM-dd",
                    null, System.Globalization.DateTimeStyles.None, out DateTime monthDate);

                var firstDayOfMonth = new DateTime(monthDate.Year, monthDate.Month, 1);
                var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);

                // Get ALL attendance for the month (both approved and pending)
                var monthlyAttendance = await _context.Attendance
                    .Where(a => a.MemberId == memberId &&
                               a.Date >= firstDayOfMonth &&
                               a.Date <= lastDayOfMonth)
                    .ToListAsync();

                // Calculate counts - Include both approved and pending for bill calculation
                int breakfastCount = monthlyAttendance.Count(a => a.Breakfast);
                int lunchCount = monthlyAttendance.Count(a => a.Lunch);
                int dinnerCount = monthlyAttendance.Count(a => a.Dinner);
                int morningTeaCount = monthlyAttendance.Count(a => a.MorningTea);
                int eveningTeaCount = monthlyAttendance.Count(a => a.EveningTea);
                int softDrinkCount = monthlyAttendance.Count(a => a.SoftDrink);
                int totalMeals = breakfastCount + lunchCount + dinnerCount;

                // Calculate amounts (using fixed rates)
                decimal breakfastAmount = breakfastCount * 30;
                decimal lunchAmount = lunchCount * 80;
                decimal dinnerAmount = dinnerCount * 50;
                decimal teaAmount = (morningTeaCount + eveningTeaCount) * 10;
                decimal drinkAmount = softDrinkCount * 20;
                decimal totalAmount = breakfastAmount + lunchAmount + dinnerAmount + teaAmount + drinkAmount;

                return new BillDetails
                {
                    BreakfastCount = breakfastCount,
                    LunchCount = lunchCount,
                    DinnerCount = dinnerCount,
                    MorningTeaCount = morningTeaCount,
                    EveningTeaCount = eveningTeaCount,
                    SoftDrinkCount = softDrinkCount,
                    TotalMeals = totalMeals,
                    TotalAmount = totalAmount
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating bill details for member {MemberId}, month {Month}", memberId, month);
                return new BillDetails(); // Return empty details
            }
        }

        // BillDetails class
        private class BillDetails
        {
            public int BreakfastCount { get; set; }
            public int LunchCount { get; set; }
            public int DinnerCount { get; set; }
            public int MorningTeaCount { get; set; }
            public int EveningTeaCount { get; set; }
            public int SoftDrinkCount { get; set; }
            public int TotalMeals { get; set; }
            public decimal TotalAmount { get; set; }
        }

        // Generate PDF Content - SIMPLIFIED (No payment status)
        private string GeneratePdfContent(object bill, string memberName, BillDetails billDetails = null)
        {
            string billingMonth = GetMonthName((bill as dynamic)?.BillingMonth ?? DateTime.Now.ToString("yyyy-MM"));
            string generatedDate = DateTime.Now.ToString("dd-MMM-yyyy HH:mm");

            int totalMeals = billDetails?.TotalMeals ?? 0;
            decimal breakfastAmount = billDetails?.BreakfastCount * 30 ?? 0;
            decimal lunchAmount = billDetails?.LunchCount * 80 ?? 0;
            decimal dinnerAmount = billDetails?.DinnerCount * 50 ?? 0;

            // Calculate extras if billDetails is provided
            decimal teaAmount = 0;
            decimal drinkAmount = 0;
            if (billDetails != null)
            {
                teaAmount = (billDetails.MorningTeaCount + billDetails.EveningTeaCount) * 10;
                drinkAmount = billDetails.SoftDrinkCount * 20;
            }

            string htmlContent = $@"
            <html>
            <head>
                <title>Mess Bill - {billingMonth}</title>
                <style>
                    body {{ font-family: Arial, sans-serif; margin: 40px; }}
                    .header {{ text-align: center; margin-bottom: 30px; border-bottom: 2px solid #333; padding-bottom: 20px; }}
                    .bill-info {{ margin-bottom: 20px; padding: 15px; background-color: #f9f9f9; border-radius: 5px; }}
                    .bill-info p {{ margin: 5px 0; }}
                    table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
                    th, td {{ border: 1px solid #ddd; padding: 12px; text-align: left; }}
                    th {{ background-color: #f2f2f2; font-weight: bold; }}
                    .total {{ font-weight: bold; font-size: 18px; background-color: #e8f4f8; }}
                    .footer {{ margin-top: 50px; text-align: center; font-size: 12px; color: #666; border-top: 1px solid #ddd; padding-top: 20px; }}
                    .amount {{ text-align: right; }}
                </style>
            </head>
            <body>
                <div class='header'>
                    <h1>MESS MANAGEMENT PRO</h1>
                    <h2>Bill Calculation - {billingMonth}</h2>
                </div>
                
                <div class='bill-info'>
                    <p><strong>Bill ID:</strong> BILL-{DateTime.Now:yyyyMMddHHmmss}</p>
                    <p><strong>Month:</strong> {billingMonth}</p>
                    <p><strong>Member:</strong> {memberName}</p>
                    <p><strong>Total Meals:</strong> {totalMeals}</p>
                </div>
                
                <table>
                    <thead>
                        <tr>
                            <th>Description</th>
                            <th>Quantity</th>
                            <th>Rate (Rs)</th>
                            <th>Amount (Rs)</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td>Breakfast</td>
                            <td>{billDetails?.BreakfastCount ?? 0} meals</td>
                            <td>30.00</td>
                            <td class='amount'>{breakfastAmount.ToString("N2")}</td>
                        </tr>
                        <tr>
                            <td>Lunch</td>
                            <td>{billDetails?.LunchCount ?? 0} meals</td>
                            <td>80.00</td>
                            <td class='amount'>{lunchAmount.ToString("N2")}</td>
                        </tr>
                        <tr>
                            <td>Dinner</td>
                            <td>{billDetails?.DinnerCount ?? 0} meals</td>
                            <td>50.00</td>
                            <td class='amount'>{dinnerAmount.ToString("N2")}</td>
                        </tr>";

            // Add extras if available
            if (billDetails != null)
            {
                if (billDetails.MorningTeaCount > 0)
                {
                    htmlContent += $@"
                        <tr>
                            <td>Morning Tea</td>
                            <td>{billDetails.MorningTeaCount} cups</td>
                            <td>10.00</td>
                            <td class='amount'>{(billDetails.MorningTeaCount * 10).ToString("N2")}</td>
                        </tr>";
                }
                if (billDetails.EveningTeaCount > 0)
                {
                    htmlContent += $@"
                        <tr>
                            <td>Evening Tea</td>
                            <td>{billDetails.EveningTeaCount} cups</td>
                            <td>10.00</td>
                            <td class='amount'>{(billDetails.EveningTeaCount * 10).ToString("N2")}</td>
                        </tr>";
                }
                if (billDetails.SoftDrinkCount > 0)
                {
                    htmlContent += $@"
                        <tr>
                            <td>Soft Drinks</td>
                            <td>{billDetails.SoftDrinkCount} drinks</td>
                            <td>20.00</td>
                            <td class='amount'>{(billDetails.SoftDrinkCount * 20).ToString("N2")}</td>
                        </tr>";
                }
            }

            htmlContent += $@"
                        <tr class='total'>
                            <td colspan='3'><strong>TOTAL CALCULATED AMOUNT</strong></td>
                            <td class='amount'><strong>Rs. {billDetails?.TotalAmount.ToString("N2") ?? "0.00"}</strong></td>
                        </tr>
                    </tbody>
                </table>
                
                <div class='footer'>
                    <p>Calculated on: {generatedDate}</p>
                    <p>This is a calculated bill based on attendance records.</p>
                    <p>Mess Management Pro</p>
                </div>
            </body>
            </html>";

            return htmlContent;
        }

        [HttpGet("api/admin/monthly-bills-summary")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetMonthlyBillsSummary()
        {
            try
            {
                var currentMonth = DateTime.Now.ToString("yyyy-MM");

                // Get all active members
                var activeMembers = await _context.Members
                    .Include(m => m.User)
                    .Where(m => m.IsActive)
                    .ToListAsync();

                var billsData = new List<object>();
                decimal totalRevenue = 0;
                int totalMeals = 0;
                int totalBreakfast = 0;
                int totalLunch = 0;
                int totalDinner = 0;

                foreach (var member in activeMembers)
                {
                    try
                    {
                        // Calculate bill for each member
                        var billDetails = await CalculateBillDetails(member.MemberId, currentMonth);

                        if (billDetails.TotalMeals > 0) // Only include members with meals
                        {
                            billsData.Add(new
                            {
                                memberId = member.MemberId,
                                memberName = member.User?.FullName ?? member.User?.Username ?? "Unknown",
                                totalAmount = billDetails.TotalAmount,
                                breakfastCount = billDetails.BreakfastCount,
                                lunchCount = billDetails.LunchCount,
                                dinnerCount = billDetails.DinnerCount,
                                totalMeals = billDetails.TotalMeals,
                                billingMonth = currentMonth
                            });

                            totalRevenue += billDetails.TotalAmount;
                            totalMeals += billDetails.TotalMeals;
                            totalBreakfast += billDetails.BreakfastCount;
                            totalLunch += billDetails.LunchCount;
                            totalDinner += billDetails.DinnerCount;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error calculating bill for member {MemberId}", member.MemberId);
                    }
                }

                var summary = new
                {
                    bills = billsData,
                    totalBills = billsData.Count,
                    totalRevenue = totalRevenue,
                    totalMeals = totalMeals,
                    totalBreakfast = totalBreakfast,
                    totalLunch = totalLunch,
                    totalDinner = totalDinner,
                    currentMonth = currentMonth,
                    monthName = GetMonthName(currentMonth)
                    // REMOVED: pendingBills, paidBills, overdueBills, collectedAmount
                };

                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading monthly bills summary");
                return StatusCode(500, new { success = false, message = "Error loading bills summary" });
            }
        }

        // REMOVED: MarkBillAsPaid method

        // REMOVED: GenerateAllBills method (no need to store bills)

        // REMOVED: GetPendingBills method (no pending bills)

        [HttpGet("api/admin/bill-statistics")]
        public async Task<IActionResult> GetBillStatistics()
        {
            try
            {
                var today = DateTime.Today;
                var currentMonth = today.ToString("yyyy-MM");

                // Get all active members
                var activeMembers = await _context.Members
                    .Where(m => m.IsActive)
                    .ToListAsync();

                decimal totalCalculatedAmount = 0;
                int totalCalculatedMembers = 0;

                foreach (var member in activeMembers)
                {
                    var billDetails = await CalculateBillDetails(member.MemberId, currentMonth);
                    if (billDetails.TotalAmount > 0)
                    {
                        totalCalculatedAmount += billDetails.TotalAmount;
                        totalCalculatedMembers++;
                    }
                }

                var statistics = new
                {
                    calculatedMembers = totalCalculatedMembers,
                    totalCalculatedAmount = totalCalculatedAmount,
                    currentMonth = currentMonth,
                    monthName = GetMonthName(currentMonth)
                    // REMOVED: All payment-related statistics
                };

                return Ok(statistics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading bill statistics");
                return StatusCode(500, "Error loading bill statistics");
            }
        }

        [HttpGet("api/admin/calculate-member-bill")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CalculateMemberBill(int memberId, string month = null)
        {
            try
            {
                var currentMonth = !string.IsNullOrEmpty(month) ? month : DateTime.Now.ToString("yyyy-MM");
                var member = await _context.Members
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.MemberId == memberId);

                if (member == null)
                {
                    return NotFound(new { success = false, message = "Member not found" });
                }

                // Calculate bill from attendance
                var billDetails = await CalculateBillDetails(memberId, currentMonth);

                return Ok(new
                {
                    success = true,
                    memberId = memberId,
                    memberName = member.User?.FullName ?? member.User?.Username ?? "Unknown",
                    billingMonth = currentMonth,
                    monthName = GetMonthName(currentMonth),
                    totalAmount = billDetails.TotalAmount,
                    breakfastCount = billDetails.BreakfastCount,
                    lunchCount = billDetails.LunchCount,
                    dinnerCount = billDetails.DinnerCount,
                    morningTeaCount = billDetails.MorningTeaCount,
                    eveningTeaCount = billDetails.EveningTeaCount,
                    softDrinkCount = billDetails.SoftDrinkCount,
                    totalMeals = billDetails.TotalMeals,
                    breakfastAmount = billDetails.BreakfastCount * 30,
                    lunchAmount = billDetails.LunchCount * 80,
                    dinnerAmount = billDetails.DinnerCount * 50,
                    teaAmount = (billDetails.MorningTeaCount + billDetails.EveningTeaCount) * 10,
                    softDrinkAmount = billDetails.SoftDrinkCount * 20
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating bill for member {MemberId}", memberId);
                return StatusCode(500, new { success = false, message = "Error calculating bill" });
            }
        }

        private string GetMonthName(string monthString)
        {
            try
            {
                if (DateTime.TryParseExact(monthString + "-01", "yyyy-MM-dd",
                    null, System.Globalization.DateTimeStyles.None, out DateTime date))
                {
                    return date.ToString("MMMM yyyy");
                }
                return DateTime.Now.ToString("MMMM yyyy");
            }
            catch
            {
                return DateTime.Now.ToString("MMMM yyyy");
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View();
        }
    }
}