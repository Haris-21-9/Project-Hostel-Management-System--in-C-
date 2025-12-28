using System;

namespace HostelProject.Models
{
    public class Visitor
    {
        public int VisitorId { get; set; }
        public string Name { get; set; }
        public int StudentId { get; set; }
        public DateTime VisitDate { get; set; }
        public string Purpose { get; set; }
        public string Contact { get; set; }

        // Navigation to student
        public Student Student { get; set; }
    }
}