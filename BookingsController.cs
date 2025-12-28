// Controllers/BookingsController.cs
using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class BookingsController : Controller
    {
        private readonly HostelContext _context;

        public BookingsController(HostelContext context)
        {
            _context = context;
        }

        // GET: Bookings
        public async Task<IActionResult> Index()
        {
            var bookings = await _context.Bookings
                .Include(b => b.Student)
                .Include(b => b.Room)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            return View(bookings);
        }

        // GET: Bookings/Create
        public IActionResult Create()
        {
            ViewBag.Students = _context.Students.ToList();
            ViewBag.Rooms = _context.Rooms
                .Where(r => r.Status == "Available")
                .ToList();

            return View();
        }

        // POST: Bookings/Create
        [HttpPost]
        public async Task<IActionResult> Create(Booking booking)
        {
            // Set booking date to today
            booking.BookingDate = DateTime.Now;

            // Set default status
            if (string.IsNullOrEmpty(booking.Status))
            {
                booking.Status = "Pending";
            }

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Bookings/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Student)
                .Include(b => b.Room)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            return View(booking);
        }

        // GET: Bookings/Confirm/5
        public async Task<IActionResult> Confirm(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings
                .Include(b => b.Room)
                .FirstOrDefaultAsync(m => m.BookingId == id);

            if (booking == null) return NotFound();

            // Update booking status
            booking.Status = "Confirmed";

            // Update room status
            var room = await _context.Rooms.FindAsync(booking.RoomId);
            if (room != null)
            {
                room.Status = "Occupied";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Bookings/Cancel/5
        public async Task<IActionResult> Cancel(int? id)
        {
            if (id == null) return NotFound();

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            // Update booking status
            booking.Status = "Cancelled";

            // If room was occupied by this booking, make it available
            var room = await _context.Rooms.FindAsync(booking.RoomId);
            if (room != null && room.Status == "Occupied")
            {
                room.Status = "Available";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}