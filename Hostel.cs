using HostelProject.Models;

namespace HostelProject.Models
{
    public class Hostel
    {
        public int HostelId { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public string Contact { get; set; }

        // Rooms in this hostel
        public List<Room> Rooms { get; set; }
    }
}