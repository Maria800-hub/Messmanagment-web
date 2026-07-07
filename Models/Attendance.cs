// Attendance.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MessManagement.Models
{
    public class Attendance
    {
        [Key]
        public int AttendanceId { get; set; }  // Change from AttendanceId to Id

        [Required]
        public int MemberId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime Date { get; set; } = DateTime.Now.Date;

        public bool Breakfast { get; set; } = false;
        public bool Lunch { get; set; } = false;
        public bool Dinner { get; set; } = false;

        public bool MorningTea { get; set; } = false;
        public bool EveningTea { get; set; } = false;
        public bool SoftDrink { get; set; } = false;

        [Required]
        [StringLength(20)]
        public string MealType { get; set; } = "Breakfast";

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [DataType(DataType.Time)]
        public TimeSpan? MealTime { get; set; }

        [StringLength(500)]
        public string? RejectionReason { get; set; }

        public int? MarkedByUserId { get; set; }

        [Required]
        public DateTime MarkedAt { get; set; } = DateTime.Now;

        public DateTime? VerifiedAt { get; set; }
        public int? VerifiedByUserId { get; set; }

        // Navigation
        public virtual Member? Member { get; set; }
        public virtual User? MarkedByUser { get; set; }
        public virtual User? VerifiedByUser { get; set; }
    }
}