using System.ComponentModel.DataAnnotations;

namespace MessManagement.Models
{
    public class MenuItem
    {
        [Key]
        public int MenuItemId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [DataType(DataType.Currency)]
        public decimal Price { get; set; }

        [StringLength(20)]
        public string Type { get; set; } // Breakfast, Lunch, Dinner

        [StringLength(20)]
        public string DayOfWeek { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}