using Microsoft.EntityFrameworkCore;
using MessManagement.Data;
using MessManagement.Models;

namespace MessManagement.Services
{
    public class DashboardService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(ApplicationDbContext context, ILogger<DashboardService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<(int totalMeals, decimal totalAmount)> GetMemberStatistics(int memberId, string monthYear)
        {
            try
            {
                if (string.IsNullOrEmpty(monthYear) || !DateTime.TryParseExact(monthYear + "-01", "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out DateTime date))
                {
                    date = DateTime.Today;
                }

                var meals = await _context.Attendance
                    .CountAsync(a => a.MemberId == memberId &&
                                   a.Date.Year == date.Year &&
                                   a.Date.Month == date.Month &&
                                   a.Status == "Approved");

                decimal amount = meals * 150;
                return (meals, amount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting statistics for member {memberId}");
                return (0, 0);
            }
        }

        public async Task<UserDashboardStats> GetUserDashboardStats(int userId)
        {
            try
            {
                var today = DateTime.Today;
                var currentMonth = today.ToString("yyyy-MM");

                var user = await _context.Users
                    //  .Include(u => u.Members)
                    .FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null)
                    return new UserDashboardStats
                    {
                        UserId = userId,
                        UserName = "User",
                        UserRole = "User",
                        //PaymentStatus = "Error"
                    };

                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.UserId == userId && m.IsActive);

                if (member == null)
                {
                    return new UserDashboardStats
                    {
                        UserId = userId,
                        MemberId = 0,
                        UserName = !string.IsNullOrEmpty(user.FullName) ? user.FullName : user.Username,
                        UserRole = user.Role,
                        TodaysBreakfast = false,
                        TodaysLunch = false,
                        TodaysDinner = false,
                        TodaysMealsCount = 0,
                        MonthlyAttendance = 0,
                        CurrentBillAmount = 0,
                        //  PaymentStatus = "No Member",
                        AttendanceRate = 0,
                        TotalMonthlyMeals = 0,
                        // IsBillPaid = false
                    };
                }

                // TODAY'S ATTENDANCE
                var todaysAttendance = await _context.Attendance
                    .Where(a => a.MemberId == member.MemberId && a.Date.Date == today)
                    .ToListAsync();

                bool todaysBreakfast = todaysAttendance.Any(a => a.MealType == "Breakfast" && a.Status == "Approved");
                bool todaysLunch = todaysAttendance.Any(a => a.MealType == "Lunch" && a.Status == "Approved");
                bool todaysDinner = todaysAttendance.Any(a => a.MealType == "Dinner" && a.Status == "Approved");
                var todaysMealsCount = (todaysBreakfast ? 1 : 0) + (todaysLunch ? 1 : 0) + (todaysDinner ? 1 : 0);

                // MONTHLY ATTENDANCE
                var monthlyAttendance = await _context.Attendance
                    .Where(a => a.MemberId == member.MemberId &&
                               a.Date.Year == today.Year &&
                               a.Date.Month == today.Month &&
                               a.Status == "Approved")
                    .Select(a => a.Date.Date)
                    .Distinct()
                    .CountAsync();

                // TOTAL MONTHLY MEALS
                var totalMonthlyMeals = await _context.Attendance
                    .CountAsync(a => a.MemberId == member.MemberId &&
                                    a.Date.Year == today.Year &&
                                    a.Date.Month == today.Month &&
                                    a.Status == "Approved");

                // CURRENT BILL
                var currentBill = await _context.MonthlyBills
                    .FirstOrDefaultAsync(b => b.MemberId == member.MemberId &&
                                             b.BillingMonth == currentMonth);

                var currentBillAmount = currentBill?.TotalAmount ?? 0m;
                var isBillPaid = currentBill?.IsPaid ?? false;
                var paymentStatus = isBillPaid ? "Paid" : "Pending";

                // ATTENDANCE RATE
                var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
                var daysPassed = Math.Min(today.Day, daysInMonth);
                var attendanceRate = daysPassed > 0 ? (monthlyAttendance * 100) / daysPassed : 0;

                return new UserDashboardStats
                {
                    UserId = userId,
                    MemberId = member.MemberId,
                    UserName = !string.IsNullOrEmpty(user.FullName) ? user.FullName : user.Username,
                    UserRole = user.Role,
                    TodaysBreakfast = todaysBreakfast,
                    TodaysLunch = todaysLunch,
                    TodaysDinner = todaysDinner,
                    TodaysMealsCount = todaysMealsCount,
                    MonthlyAttendance = monthlyAttendance,
                    CurrentBillAmount = currentBillAmount,
                    //PaymentStatus = paymentStatus,
                    AttendanceRate = attendanceRate,
                    TotalMonthlyMeals = totalMonthlyMeals,
                    // IsBillPaid = isBillPaid
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting user stats for user {userId}");

                return new UserDashboardStats
                {
                    UserId = userId,
                    UserName = "User",
                    UserRole = "User",
                    MemberId = 0,
                    //PaymentStatus = "Error"
                };
            }
        }

        public async Task<AdminDashboardStats> GetAdminDashboardStats()
        {
            try
            {
                var today = DateTime.Today;
                var currentMonth = today.ToString("yyyy-MM");

                // Total Active Members
                var totalMembers = await _context.Members.CountAsync(m => m.IsActive);

                // Pending Approvals (Members without User)
                var pendingApprovals = await _context.Members.CountAsync(m => m.IsActive && m.UserId == null);

                // Today's Attendance Stats
                var todaysAttendance = await _context.Attendance
                    .Where(a => a.Date == today)
                    .ToListAsync();

                var todaysBreakfast = todaysAttendance.Count(a => a.MealType == "Breakfast" && a.Status == "Approved");
                var todaysLunch = todaysAttendance.Count(a => a.MealType == "Lunch" && a.Status == "Approved");
                var todaysDinner = todaysAttendance.Count(a => a.MealType == "Dinner" && a.Status == "Approved");
                var todaysTotalMeals = todaysBreakfast + todaysLunch + todaysDinner;

                // Pending Attendance Count
                var pendingAttendanceCount = await _context.Attendance.CountAsync(a => a.Status == "Pending");

                // Active Today (Members who marked any attendance today)
                var activeToday = await _context.Attendance
                    .Where(a => a.Date == today)
                    .Select(a => a.MemberId)
                    .Distinct()
                    .CountAsync();

                // Monthly Revenue (Approved attendance * average price)
                var monthlyApprovedAttendance = await _context.Attendance
                    .CountAsync(a => a.Status == "Approved" &&
                                    a.Date.Year == today.Year &&
                                    a.Date.Month == today.Month);

                var monthlyRevenue = monthlyApprovedAttendance * 150;

                // Pending Payments (Unpaid Monthly Bills)
                var pendingPayments = await _context.MonthlyBills.CountAsync(b => !b.IsPaid);

                // Verification Requests
                var verificationRequests = await _context.Members.CountAsync(m => m.IsActive && string.IsNullOrEmpty(m.Phone));

                return new AdminDashboardStats
                {
                    TotalMembers = totalMembers,
                    PendingApprovals = pendingApprovals,
                    TodaysBreakfast = todaysBreakfast,
                    TodaysLunch = todaysLunch,
                    TodaysDinner = todaysDinner,
                    TodaysTotalMeals = todaysTotalMeals,
                    MonthlyRevenue = monthlyRevenue,
                    ActiveToday = activeToday,
                    PendingPayments = pendingPayments,
                    VerificationRequests = verificationRequests
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting admin dashboard stats");
                return new AdminDashboardStats();
            }
        }
    }
}