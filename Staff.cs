// Models/Staff.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HostelProject.Models
{
    public class Staff
    {
        public int StaffId { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [Display(Name = "Full Name")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Role is required")]
        [Display(Name = "Position")]
        [StringLength(50, ErrorMessage = "Role cannot exceed 50 characters")]
        public string Role { get; set; } // Admin, Warden, Accountant

        [Required(ErrorMessage = "Contact is required")]
        [Display(Name = "Contact Number")]
        [Phone(ErrorMessage = "Invalid phone number")]
        [StringLength(15, ErrorMessage = "Contact cannot exceed 15 characters")]
        public string Contact { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters")]
        public string Email { get; set; }

        // Which hostel they work in
        [Display(Name = "Assigned Hostel")]
        public int? HostelId { get; set; }

        [ForeignKey("HostelId")]
        public Hostel? Hostel { get; set; } // Make nullable with ?
    }
}