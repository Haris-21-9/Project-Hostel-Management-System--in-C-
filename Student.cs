using HostelProject.Models;
using System;
using System.Collections.Generic;

namespace HostelProject.Models
{
    public class Student
    {
        public int StudentId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Contact { get; set; }
        public string StudentCode { get; set; } // University ID

        // Room relationship
        public int? RoomId { get; set; }
        public Room Room { get; set; }

        // Dates
        public DateTime? CheckInDate { get; set; }
        public DateTime? CheckOutDate { get; set; }
        public string Status { get; set; }

        // Lists (collections) 
        public List<Booking> Bookings { get; set; }
        public List<Payment> Payments { get; set; }
        public List<Visitor> Visitors { get; set; }
    }
}