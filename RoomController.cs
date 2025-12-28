// Controllers/RoomsController.cs
using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class RoomsController : Controller
    {
        private readonly HostelContext _context;

        public RoomsController(HostelContext context)
        {
            _context = context;
        }

        // GET: Rooms
        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .Include(r => r.Hostel)
                .Include(r => r.Students)
                .ToListAsync();

            return View(rooms);
        }

        // GET: Rooms/Create
        public IActionResult Create()
        {
            ViewBag.Hostels = _context.Hostels.ToList();
            return View();
        }

        // POST: Rooms/Create
        [HttpPost]
        public async Task<IActionResult> Create(Room room)
        {
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Rooms/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms
                .Include(r => r.Hostel)
                .Include(r => r.Students)
                .FirstOrDefaultAsync(m => m.RoomId == id);

            if (room == null) return NotFound();

            return View(room);
        }
    }
}