using HostelProject.Models;

namespace HostelProject.Models
{
    public class Room
    {
        public int RoomId { get; set; }
        public string RoomNumber { get; set; }
        public string Type { get; set; } // Single, Double
        public int Capacity { get; set; }
        public string Status { get; set; } // Available, Occupied
        public decimal Rent { get; set; }

        // Hostel relationship
        public int HostelId { get; set; }
        public Hostel Hostel { get; set; }

        // Students in this room
        public List<Student> Students { get; set; }
        public List<Booking> Bookings { get; set; }
    }
}