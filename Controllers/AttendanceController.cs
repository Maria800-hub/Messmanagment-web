using DocumentFormat.OpenXml.Bibliography;
using MessManagement.Data;
using MessManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MessManagement.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AttendanceController(ApplicationDbContext context)
        {
            _context = context;
        }

        // MARK ATTENDANCE - For Members
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> MarkAttendance(string? mealType)
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return RedirectToAction("Login", "Account");

            // Check if user is a member
            var member = await _context.Members
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.UserId == user.UserId && m.IsActive);

            if (member == null)
            {
                TempData["ErrorMessage"] = "You are not registered as a member. Please contact admin.";
                return RedirectToAction("Index", "Home");
            }

            var model = new AttendanceViewModel
            {
                MemberId = member.MemberId,
                MemberName = member.User?.FullName ?? "N/A",
                RollNo = member.RollNo,
                Date = DateTime.Now.Date,
                MealTime = DateTime.Now.TimeOfDay,
                MealType = mealType ?? "Breakfast"
            };

            // Check which meals are already marked today
            var today = DateTime.Now.Date;
            var todayAttendance = await _context.Attendance
                .Where(a => a.MemberId == member.MemberId && a.Date == today)
                .ToListAsync();

            ViewBag.BreakfastMarked = todayAttendance.Any(a => a.Breakfast);
            ViewBag.LunchMarked = todayAttendance.Any(a => a.Lunch);
            ViewBag.DinnerMarked = todayAttendance.Any(a => a.Dinner);

            return View("~/Views/Users/MarkAttendance.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> MarkAttendance(AttendanceViewModel model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Users/MarkAttendance.cshtml", model);

            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.UserId == user.UserId && m.IsActive);

            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found";
                return RedirectToAction("Index", "Home");
            }

            // Check if already marked for same meal today
            var existingAttendance = await _context.Attendance
                .FirstOrDefaultAsync(a => a.MemberId == member.MemberId &&
                                         a.Date == model.Date &&
                                         a.MealType == model.MealType);

            if (existingAttendance != null)
            {
                ModelState.AddModelError("", $"You have already marked attendance for {model.MealType} today.");
                return View("~/Views/Users/MarkAttendance.cshtml", model);
            }

            // Create new attendance
            var attendance = new Attendance
            {
                MemberId = member.MemberId,
                Date = model.Date,
                MealType = model.MealType,
                MealTime = model.MealTime,
                Status = "Pending",
                MorningTea = model.MorningTea,
                EveningTea = model.EveningTea,
                SoftDrink = model.SoftDrink,
                MarkedByUserId = user.UserId,
                MarkedAt = DateTime.Now
            };

            // Set meal type flags
            if (model.MealType == "Breakfast") attendance.Breakfast = true;
            if (model.MealType == "Lunch") attendance.Lunch = true;
            if (model.MealType == "Dinner") attendance.Dinner = true;

            _context.Attendance.Add(attendance);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Attendance marked successfully for {model.MealType}! Waiting for admin approval.";
            return RedirectToAction("MyAttendance");
        }

        // VIEW MY ATTENDANCE - For Members
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> MyAttendance()
        {
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            if (user == null)
                return RedirectToAction("Login", "Account");

            var member = await _context.Members
                .FirstOrDefaultAsync(m => m.UserId == user.UserId);

            if (member == null)
            {
                TempData["ErrorMessage"] = "Member not found";
                return RedirectToAction("Index", "Home");
            }

            var attendances = await _context.Attendance
                .Include(a => a.Member)
                .ThenInclude(m => m.User)
                .Where(a => a.MemberId == member.MemberId)
                .OrderByDescending(a => a.Date)
                .ThenByDescending(a => a.MarkedAt)
                .Select(a => new AttendanceViewModel
                {
                    AttendanceId = a.AttendanceId,
                    MemberId = a.MemberId,
                    MemberName = a.Member != null && a.Member.User != null ? a.Member.User.FullName : "N/A",
                    RollNo = a.Member != null ? a.Member.RollNo : "N/A",
                    MealType = a.MealType,
                    Date = a.Date,
                    MealTime = a.MealTime,
                    Status = a.Status,
                    RejectionReason = a.RejectionReason,
                    MorningTea = a.MorningTea,
                    EveningTea = a.EveningTea,
                    SoftDrink = a.SoftDrink
                })
                .ToListAsync();

            return View("~/Views/Users/MyAttendance.cshtml", attendances);
        }

        // PENDING ATTENDANCES - For Admin
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PendingAttendances()
        {
            var pendingAttendances = await _context.Attendance
                .Include(a => a.Member)
                .ThenInclude(m => m.User)
                .Include(a => a.MarkedByUser)
                .Where(a => a.Status == "Pending")
                .OrderBy(a => a.Date)
                .ThenBy(a => a.MarkedAt)
                .Select(a => new PendingAttendanceViewModel
                {
                    AttendanceId = a.AttendanceId,
                    MemberId = a.MemberId,
                    MemberName = a.Member != null && a.Member.User != null ? a.Member.User.FullName : "N/A",
                    RollNo = a.Member != null ? a.Member.RollNo : "N/A",
                    MealType = a.MealType,
                    Date = a.Date,
                    MealTime = a.MealTime,
                    MarkedAt = a.MarkedAt,
                    Status = a.Status,
                    MorningTea = a.MorningTea,
                    EveningTea = a.EveningTea,
                    SoftDrink = a.SoftDrink
                })
                .ToListAsync();

            return View("~/Views/Users/PendingAttendances.cshtml", pendingAttendances);
        }

        // APPROVE ATTENDANCE - For Admin
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ApproveAttendance(int id)
        {
            try
            {
                var attendance = await _context.Attendance.FindAsync(id);

                if (attendance == null)
                    return Json(new { success = false, message = "Attendance not found" });

                var username = User.Identity?.Name;
                var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

                attendance.Status = "Approved";
                attendance.VerifiedAt = DateTime.Now;
                attendance.VerifiedByUserId = adminUser?.UserId;

                _context.Update(attendance);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Attendance approved successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // REJECT ATTENDANCE - For Admin
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RejectAttendance(int id, string reason)
        {
            try
            {
                var attendance = await _context.Attendance.FindAsync(id);

                if (attendance == null)
                    return Json(new { success = false, message = "Attendance not found" });

                var username = User.Identity?.Name;
                var adminUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

                attendance.Status = "Rejected";
                attendance.RejectionReason = reason;
                attendance.VerifiedAt = DateTime.Now;
                attendance.VerifiedByUserId = adminUser?.UserId;

                _context.Update(attendance);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Attendance rejected successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // ALL ATTENDANCES - For Admin
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AllAttendances()
        {
            var attendances = await _context.Attendance
                .Include(a => a.Member)
                .ThenInclude(m => m.User)
                .OrderByDescending(a => a.Date)
                .ThenByDescending(a => a.MarkedAt)
                .Select(a => new AttendanceViewModel
                {
                    AttendanceId = a.AttendanceId,
                    MemberId = a.MemberId,
                    MemberName = a.Member != null && a.Member.User != null ? a.Member.User.FullName : "N/A",
                    RollNo = a.Member != null ? a.Member.RollNo : "N/A",
                    MealType = a.MealType,
                    Date = a.Date,
                    MealTime = a.MealTime,
                    Status = a.Status,
                    RejectionReason = a.RejectionReason,
                    MorningTea = a.MorningTea,
                    EveningTea = a.EveningTea,
                    SoftDrink = a.SoftDrink
                })
                .ToListAsync();

            return View("~/Views/Users/AllAttendances.cshtml", attendances);
        }
    }
}
