using MessManagement.Data;
using MessManagement.Models;
using MessManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MessManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MembersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MembersController> _logger;
        private readonly DashboardService _dashboardService;

        public MembersController(ApplicationDbContext context, ILogger<MembersController> logger, DashboardService dashboardService)
        {
            _context = context;
            _logger = logger;
            _dashboardService = dashboardService;
        }

        // GET: /Members - View All Members with User details
        public async Task<IActionResult> Index()
        {
            try
            {
                var members = await _context.Members
                    .Include(m => m.User)
                    .Where(m => m.IsActive)
                    .OrderBy(m => m.MemberId)
                    .Select(m => new MemberViewModel
                    {
                        MemberId = m.MemberId,
                        UserId = m.UserId,
                        RollNo = m.RollNo,
                        FullName = m.User.FullName,
                        Email = m.User.Email,
                        Phone = m.Phone,
                        Address = m.Address,
                        JoinDate = m.JoinDate,
                        IsActive = m.IsActive
                    })
                    .ToListAsync();

                return View("~/Views/Admin/Members/Index.cshtml", members);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving members list");
                TempData["ErrorMessage"] = "Error retrieving members data";
                return View("~/Views/Admin/Members/Index.cshtml", new List<MemberViewModel>());
            }
        }

        // GET: /Members/Create - Show create form
        public IActionResult Create()
        {
            try
            {
                var availableUsers = _context.Users
                    .Where(u => u.Role == "User" && u.IsActive &&
                               !_context.Members.Any(m => m.UserId == u.UserId && m.IsActive))
                    .Select(u => new { u.UserId, u.FullName, u.Email })
                    .ToList();

                ViewBag.AvailableUsers = availableUsers;
                return View("~/Views/Admin/Members/Create.cshtml", new MemberViewModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create member form");
                TempData["ErrorMessage"] = "Error loading form. Please try again.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(MemberViewModel memberViewModel)
        {
            try
            {
                // TEMPORARY FIX: Clear ModelState to bypass ALL validation
                ModelState.Clear();

                _logger.LogInformation("=== TEMPORARY BYPASS VALIDATION ===");

                // Reload available users
                var availableUsers = _context.Users
                    .Where(u => u.Role == "User" && u.IsActive &&
                               !_context.Members.Any(m => m.UserId == u.UserId && m.IsActive))
                    .Select(u => new { u.UserId, u.FullName, u.Email })
                    .ToList();

                ViewBag.AvailableUsers = availableUsers;

                // MANUAL VALIDATION
                if (memberViewModel.UserId <= 0)
                {
                    TempData["ErrorMessage"] = "❌ Please select a user";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                if (string.IsNullOrWhiteSpace(memberViewModel.RollNo))
                {
                    TempData["ErrorMessage"] = "❌ Roll number is required";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                if (string.IsNullOrWhiteSpace(memberViewModel.Phone))
                {
                    TempData["ErrorMessage"] = "❌ Phone number is required";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                // Check if RollNo already exists
                if (await _context.Members.AnyAsync(m => m.RollNo == memberViewModel.RollNo))
                {
                    TempData["ErrorMessage"] = "❌ Roll Number already exists!";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                // Check if User already has a member account
                if (await _context.Members.AnyAsync(m => m.UserId == memberViewModel.UserId && m.IsActive))
                {
                    TempData["ErrorMessage"] = "❌ This user already has a member account!";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                // Get user details
                var user = await _context.Users.FindAsync(memberViewModel.UserId);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "❌ Selected user not found!";
                    return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
                }

                // Create new Member
                var member = new Member
                {
                    UserId = memberViewModel.UserId,
                    RollNo = memberViewModel.RollNo.Trim(),
                    Phone = memberViewModel.Phone?.Trim(),
                    Address = memberViewModel.Address?.Trim(),
                    JoinDate = DateTime.Now,
                    IsActive = true
                };

                _context.Members.Add(member);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"✅ Member added SUCCESSFULLY: ID={member.MemberId}, User={user.FullName}");

                TempData["SuccessMessage"] = $"✅ Member '{user.FullName}' added successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error creating new member");

                // Reload available users on error
                var availableUsers = _context.Users
                    .Where(u => u.Role == "User" && u.IsActive &&
                               !_context.Members.Any(m => m.UserId == u.UserId && m.IsActive))
                    .Select(u => new { u.UserId, u.FullName, u.Email })
                    .ToList();

                ViewBag.AvailableUsers = availableUsers;
                TempData["ErrorMessage"] = $"❌ Error creating member: {ex.Message}";
                return View("~/Views/Admin/Members/Create.cshtml", memberViewModel);
            }
        }

        // GET: /Members/Edit/5 - Edit Member Form
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var member = await _context.Members
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.MemberId == id);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("Index");
                }

                var memberViewModel = new MemberViewModel
                {
                    MemberId = member.MemberId,
                    UserId = member.UserId,
                    RollNo = member.RollNo,
                    FullName = member.User.FullName,
                    Email = member.User.Email,
                    Phone = member.Phone,
                    Address = member.Address,
                    JoinDate = member.JoinDate,
                    IsActive = member.IsActive
                };

                return View("~/Views/Admin/Members/Edit.cshtml", memberViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving member with ID {id}");
                TempData["ErrorMessage"] = "Error retrieving member data";
                return RedirectToAction("Index");
            }
        }

        // POST: /Members/Edit/5 - Update Member
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MemberViewModel updatedMember)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View("~/Views/Admin/Members/Edit.cshtml", updatedMember);
                }

                var existingMember = await _context.Members
                    .FirstOrDefaultAsync(m => m.MemberId == updatedMember.MemberId);

                if (existingMember == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("Index");
                }

                // Check if RollNo already exists (excluding current member)
                if (await _context.Members.AnyAsync(m => m.RollNo == updatedMember.RollNo && m.MemberId != updatedMember.MemberId))
                {
                    TempData["ErrorMessage"] = "Roll Number already exists!";
                    return RedirectToAction("Index");
                }

                // Update properties
                existingMember.RollNo = updatedMember.RollNo;
                existingMember.Phone = updatedMember.Phone;
                existingMember.Address = updatedMember.Address;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Member '{updatedMember.FullName}' updated successfully!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating member with ID {updatedMember.MemberId}");
                TempData["ErrorMessage"] = "Error updating member. Please try again.";
                return RedirectToAction("Index");
            }
        }

        // POST: /Members/Delete/5 - Delete Member (Soft Delete)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var member = await _context.Members
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.MemberId == id);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("Index");
                }

                // Soft delete
                member.IsActive = false;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Member '{member.User.FullName}' deleted successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting member with ID {id}");
                TempData["ErrorMessage"] = "Error deleting member. Please try again.";
            }

            return RedirectToAction("Index");
        }

        // GET: /Members/MemberDetails/5 - View Member Details
        public async Task<IActionResult> MemberDetails(int id)
        {
            try
            {
                var member = await _context.Members
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.MemberId == id);

                if (member == null)
                {
                    TempData["ErrorMessage"] = "Member not found.";
                    return RedirectToAction("Index");
                }

                var memberViewModel = new MemberViewModel
                {
                    MemberId = member.MemberId,
                    UserId = member.UserId,
                    RollNo = member.RollNo,
                    FullName = member.User.FullName,
                    Email = member.User.Email,
                    Phone = member.Phone,
                    Address = member.Address,
                    JoinDate = member.JoinDate,
                    IsActive = member.IsActive
                };

                // Get member statistics using DashboardService
                var stats = await _dashboardService.GetUserDashboardStats(member.UserId);
                ViewBag.MemberStats = stats;

                return View("~/Views/Admin/Members/MemberDetails.cshtml", memberViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error retrieving member details for ID {id}");
                TempData["ErrorMessage"] = "Error retrieving member details";
                return RedirectToAction("Index");
            }
        }
    }
}