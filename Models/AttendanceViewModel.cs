using System;
using System.ComponentModel.DataAnnotations;

namespace MessManagement.Models
{
    public class AttendanceViewModel
    {
        public int AttendanceId { get; set; }

        [Required(ErrorMessage = "Please select a meal type")]
        [Display(Name = "Meal Type")]
        public string MealType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select date")]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; } = DateTime.Now.Date;

        [Display(Name = "Meal Time")]
        [DataType(DataType.Time)]
        public TimeSpan? MealTime { get; set; } = DateTime.Now.TimeOfDay;

        // Optional extras
        [Display(Name = "Morning Tea")]
        public bool MorningTea { get; set; } = false;

        [Display(Name = "Evening Tea")]
        public bool EveningTea { get; set; } = false;

        [Display(Name = "Soft Drink")]
        public bool SoftDrink { get; set; } = false;

        // Member info
        public int MemberId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string RollNo { get; set; } = string.Empty;

        // Status info
        public string Status { get; set; } = "Pending";
        public string? RejectionReason { get; set; }
        public string StatusBadgeClass => Status switch
        {
            "Approved" => "badge bg-success",
            "Rejected" => "badge bg-danger",
            _ => "badge bg-warning"
        };
    }
}