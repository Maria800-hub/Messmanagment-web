
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MessManagement.Models
{
    public class MenuViewModel
    {
        public int MenuItemId { get; set; }

        [Required(ErrorMessage = "Menu item name is required")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        [Display(Name = "Menu Item Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required")]
        [Range(0.01, 1000.00, ErrorMessage = "Price must be between 0.01 and 1000")]
        [DataType(DataType.Currency)]
        [Display(Name = "Price (Rs)")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Meal type is required")]
        [Display(Name = "Meal Type")]
        public string Type { get; set; } = "Breakfast"; // Breakfast, Lunch, Dinner, Snack

        [Required(ErrorMessage = "Day of week is required")]
        [Display(Name = "Day")]
        public string DayOfWeek { get; set; } = "Monday";

        [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Display(Name = "Is Special Item?")]
        public bool IsSpecial { get; set; } = false;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Helper properties for UI
        public string StatusBadge => IsActive ? "Active" : "Inactive";
        public string StatusClass => IsActive ? "badge bg-success" : "badge bg-secondary";
        public string SpecialBadgeClass => IsSpecial ? "badge bg-warning" : "badge bg-info";
        public string SpecialText => IsSpecial ? "Special" : "Regular";

        // For display purposes
        public string FormattedPrice => Price.ToString("C0").Replace("$", "Rs ");
        public string ShortDescription => Description?.Length > 50 ? Description.Substring(0, 47) + "..." : Description ?? "No description";
    }
}
