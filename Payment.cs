using HostelProject.Models;
using System;

namespace HostelProject.Models
{
    public class Payment
    {
        public int PaymentId { get; set; }
        public int StudentId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } // Paid, Pending
        public string Month { get; set; } // Which month's payment
        public string EntryType { get; set; } // Credit or Debit
        public string Description { get; set; } // Optional description

        // Navigation to student
        public Student Student { get; set; }
    }
}