using HostelProject.Models;
using System;

namespace HostelProject.Models
{
    public class Booking
    {
        public int BookingId { get; set; }
        public int StudentId { get; set; }
        public int RoomId { get; set; }
        public DateTime BookingDate { get; set; }
        public string Status { get; set; } // Pending, Confirmed

        // Navigation to student and room
        public Student Student { get; set; }
        public Room Room { get; set; }
    }
}