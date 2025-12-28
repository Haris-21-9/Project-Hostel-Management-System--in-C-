// Models/User.cs - Updated
using System.ComponentModel.DataAnnotations;

namespace HostelProject.Models
{
    public class User
    {
        public int UserId { get; set; }

        [Required]
        [StringLength(50)]
        public string Username { get; set; }

        [Required]
        [StringLength(100)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } // "Admin" or "Student"

        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; }

        // Link to Student
        public int? StudentId { get; set; }
        public Student Student { get; set; }

        // Account Status
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? LastLogin { get; set; }
    }
}