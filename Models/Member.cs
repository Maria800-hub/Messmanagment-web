// Member.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MessManagement.Models
{
    public class Member
    {
        [Key]
        public int MemberId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(20)]
        public string RollNo { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [Required]
        public DateTime JoinDate { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        // Navigation properties - SIMPLIFY
        public virtual User User { get; set; }

        // REMOVE these if causing issues
        // public virtual ICollection<Attendance>? AttendanceRecords { get; set; }
        // public virtual ICollection<MonthlyBills>? Bills { get; set; }
    }
}