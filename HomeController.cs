using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class HomeController : Controller
    {
        private readonly HostelContext _context;

        public HomeController(HostelContext context)
        {
            _context = context;
        }

        // Main entry point - redirects based on role
        public IActionResult Index()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userRole))
            {
                return RedirectToAction("Login", "Account");
            }

            return RedirectToAction("Dashboard");
        }

        // Protected: Dashboard router
        public IActionResult Dashboard()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userRole))
            {
                return RedirectToAction("Login", "Account");
            }

            if (userRole == "Admin")
            {
                return RedirectToAction("AdminDashboard");
            }
            else if (userRole == "Student")
            {
                return RedirectToAction("StudentDashboard");
            }

            return RedirectToAction("Login", "Account");
        }

        // Admin Dashboard
        public IActionResult AdminDashboard()
        {
            // Check if user is admin
            if (HttpContext.Session.GetString("UserRole") != "Admin")
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                ViewBag.TotalBookings = _context.Bookings.Count();
                ViewBag.PendingBookings = _context.Bookings.Count(b => b.Status == "Pending");
                ViewBag.ConfirmedBookings = _context.Bookings.Count(b => b.Status == "Confirmed");
                ViewBag.TotalStudents = _context.Students.Count();
                ViewBag.TotalRooms = _context.Rooms.Count();
                ViewBag.AvailableRooms = _context.Rooms.Count(r => r.Status == "Available");
                ViewBag.TotalPayments = _context.Payments.Sum(p => p.Amount);
                ViewBag.TodaysVisitors = _context.Visitors.Count(v => v.VisitDate.Date == DateTime.Today);
                ViewBag.RecentBookings = _context.Bookings
                    .Include(b => b.Student)
                    .Include(b => b.Room)
                    .OrderByDescending(b => b.BookingId)
                    .Take(5)
                    .ToList();
                ViewBag.RecentStudents = _context.Students
                    .Include(s => s.Room)
                    .OrderByDescending(s => s.StudentId)
                    .Take(5)
                    .ToList();
                ViewBag.RecentPayments = _context.Payments
                    .Include(p => p.Student)
                    .OrderByDescending(p => p.PaymentId)
                    .Take(5)
                    .ToList();
                ViewBag.RecentVisitors = _context.Visitors
                    .Include(v => v.Student)
                    .OrderByDescending(v => v.VisitDate)
                    .Take(5)
                    .ToList();
            }
            catch (Exception)
            {
                ViewBag.TotalStudents = 0;
                ViewBag.AvailableRooms = 0;
                ViewBag.TotalPayments = 0;
                ViewBag.TodaysVisitors = 0;
            }

            return View("~/Views/Home/AdminDashboard.cshtml");
        }

        // Student Dashboard - NOW ASYNC TO LOAD FRESH DATA
        public async Task<IActionResult> StudentDashboard()
        {
            // Check if user is student
            if (HttpContext.Session.GetString("UserRole") != "Student")
            {
                return RedirectToAction("Login", "Account");
            }

            var studentIdStr = HttpContext.Session.GetString("StudentId");
            if (!int.TryParse(studentIdStr, out int studentId))
            {
                return RedirectToAction("Login", "Account");
            }

            var student = await _context.Students
                .Include(s => s.Room)
                .Include(s => s.Payments)
                .Include(s => s.Visitors)
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View("~/Views/Home/StudentDashboard.cshtml", student);
        }

        // Test methods
        public IActionResult Test()
        {
            return View();
        }

        public IActionResult AddTestData()
        {
            return Content("Test data added! Now go to /Students/Create");
        }
    }
}
