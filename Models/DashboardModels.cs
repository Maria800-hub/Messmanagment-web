// Create a new file: Models/DashboardStats.cs
using System;

namespace MessManagement.Models
{
    public class AdminDashboardStats
    {
        public int TotalMembers { get; set; }
        public int PendingApprovals { get; set; }
        public int TodaysBreakfast { get; set; }
        public int TodaysLunch { get; set; }
        public int TodaysDinner { get; set; }
        public int TodaysTotalMeals { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public int ActiveToday { get; set; }
        public int PendingPayments { get; set; } // This will be 0 now
        public int VerificationRequests { get; set; }
    }

    public class UserDashboardStats
    {
        public int UserId { get; set; }
        public int MemberId { get; set; }
        public bool TodaysBreakfast { get; set; }
        public bool TodaysLunch { get; set; }
        public bool TodaysDinner { get; set; }
        public int TodaysMealsCount { get; set; }
        public int MonthlyAttendance { get; set; }
        public decimal CurrentBillAmount { get; set; }
        public int AttendanceRate { get; set; }
        public int TotalMonthlyMeals { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserRole { get; set; } = "User";
        // REMOVED: PaymentStatus, IsBillPaid
    }
}