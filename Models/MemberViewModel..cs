using System.ComponentModel.DataAnnotations;

namespace MessManagement.Models
{
    public class MemberViewModel
    {
        public int MemberId { get; set; }

        [Required(ErrorMessage = "User selection is required")]
        [Display(Name = "User")]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Roll number is required")]
        [StringLength(20, ErrorMessage = "Roll number cannot exceed 20 characters")]
        [Display(Name = "Roll Number")]
        public string RollNo { get; set; }

        public string FullName { get; set; }
        public string Email { get; set; }

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(15, ErrorMessage = "Phone number cannot exceed 15 characters")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; }

        [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
        public string Address { get; set; }

        public DateTime JoinDate { get; set; }
        public bool IsActive { get; set; }
        public string? Status { get; set; } = null;

        // Optional: Add these properties if you need them in the form
        [Display(Name = "Full Name")]
        public string DisplayFullName => !string.IsNullOrEmpty(FullName) ? FullName : "N/A";

        [Display(Name = "Join Date")]
        [DataType(DataType.Date)]
        public DateTime DisplayJoinDate => JoinDate;
    }
}