// Update MonthlyBills.cs to include calculation methods
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System;

namespace MessManagement.Models
{
    public class MonthlyBills
    {
        [Key]
        public int BillId { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Required]
        [StringLength(7)] // Format: YYYY-MM
        public string BillingMonth { get; set; } = string.Empty;

        public int BreakfastCount { get; set; }
        public int LunchCount { get; set; }
        public int DinnerCount { get; set; }
        public int MorningTeaCount { get; set; }
        public int EveningTeaCount { get; set; }
        public int SoftDrinkCount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal BreakfastRate { get; set; } = 30.00m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal LunchRate { get; set; } = 80.00m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal DinnerRate { get; set; } = 50.00m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TeaRate { get; set; } = 10.00m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SoftDrinkRate { get; set; } = 20.00m;

        // Calculated properties
        public int TotalMeals => BreakfastCount + LunchCount + DinnerCount;
        public decimal BreakfastAmount => BreakfastCount * BreakfastRate;
        public decimal LunchAmount => LunchCount * LunchRate;
        public decimal DinnerAmount => DinnerCount * DinnerRate;
        public decimal TeaAmount => (MorningTeaCount + EveningTeaCount) * TeaRate;
        public decimal SoftDrinkAmount => SoftDrinkCount * SoftDrinkRate;

        [DataType(DataType.Date)]
        public DateTime? DueDate { get; set; }

        public bool IsPaid { get; set; } = false;
        public DateTime GeneratedAt { get; set; } = DateTime.Now;
        public DateTime? PaidAt { get; set; }

        // Navigation properties
        [ForeignKey("MemberId")]
        public virtual Member? Member { get; set; }
    }
}