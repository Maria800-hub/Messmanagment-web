using System;

namespace MessManagement.Models
{
    public class PendingAttendanceViewModel
    {
        public int AttendanceId { get; set; }
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string RollNo { get; set; } = string.Empty;
        public string MealType { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public TimeSpan? MealTime { get; set; }
        public DateTime MarkedAt { get; set; }
        public string Status { get; set; } = "Pending";

        // Extras
        public bool MorningTea { get; set; }
        public bool EveningTea { get; set; }
        public bool SoftDrink { get; set; }

        // Helper properties for UI
        public string StatusBadgeClass => Status switch
        {
            "Approved" => "badge bg-success",
            "Rejected" => "badge bg-danger",
            _ => "badge bg-warning"
        };

        public string MealIcon => MealType switch
        {
            "Breakfast" => "fa-sun",
            "Lunch" => "fa-sun",
            "Dinner" => "fa-moon",
            _ => "fa-utensils"
        };
    }
}