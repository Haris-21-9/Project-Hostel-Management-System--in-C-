using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class AdminController : Controller
    {
        private readonly HostelContext _context;

        public AdminController(HostelContext context)
        {
            _context = context;
        }

        // Helper method to check if user is admin/staff
        private bool IsAdminUser()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            return userRole == "Admin" || userRole == "Staff" || userRole == "Warden";
        }

        // ==================== STUDENT MANAGEMENT ====================

        // GET: Admin/Students (List all students)
        public async Task<IActionResult> Students()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index", "Home");
            }

            var students = await _context.Students
                .Include(s => s.Room)
                .ThenInclude(r => r.Hostel)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View("Students/Index", students);
        }

        // GET: Admin/AddStudent
        public IActionResult AddStudent()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            ViewBag.Rooms = _context.Rooms
                .Where(r => r.Status == "Available" || r.Status == "Partially Occupied")
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View("Students/Create");
        }

        // POST: Admin/AddStudent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(Student student)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            if (ModelState.IsValid)
            {
                // Set defaults
                if (string.IsNullOrEmpty(student.Status))
                    student.Status = "Active";

                if (!student.CheckInDate.HasValue)
                    student.CheckInDate = DateTime.Now;

                // Check if student code already exists
                var existingStudent = await _context.Students
                    .FirstOrDefaultAsync(s => s.StudentCode == student.StudentCode);

                if (existingStudent != null)
                {
                    ModelState.AddModelError("StudentCode", "Student code already exists.");
                    ViewBag.Rooms = _context.Rooms.ToList();
                    return View("Students/Create", student);
                }

                _context.Add(student);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Student '{student.Name}' added successfully!";
                return RedirectToAction("Students");
            }

            ViewBag.Rooms = _context.Rooms
                .Where(r => r.Status == "Available" || r.Status == "Partially Occupied")
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View("Students/Create", student);
        }

        // GET: Admin/StudentDetails/5
        public async Task<IActionResult> StudentDetails(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            if (id == null)
            {
                return NotFound();
            }

            var student = await _context.Students
                .Include(s => s.Room)
                .ThenInclude(r => r.Hostel)
                .Include(s => s.Payments)
                .Include(s => s.Visitors)
                .FirstOrDefaultAsync(m => m.StudentId == id);

            if (student == null)
            {
                return NotFound();
            }

            return View("Students/Details", student);
        }

        // GET: Admin/EditStudent/5
        public async Task<IActionResult> EditStudent(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            if (id == null)
            {
                return NotFound();
            }

            var student = await _context.Students.FindAsync(id);
            if (student == null)
            {
                return NotFound();
            }

            ViewBag.Rooms = _context.Rooms
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View("Students/Edit", student);
        }

        // POST: Admin/EditStudent/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStudent(int id, Student student)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            if (id != student.StudentId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(student);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Student '{student.Name}' updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StudentExists(student.StudentId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction("Students");
            }

            ViewBag.Rooms = _context.Rooms
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View("Students/Edit", student);
        }

        // GET: Admin/DeleteStudent/5
        public async Task<IActionResult> DeleteStudent(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            if (id == null)
            {
                return NotFound();
            }

            var student = await _context.Students
                .Include(s => s.Room)
                .FirstOrDefaultAsync(m => m.StudentId == id);

            if (student == null)
            {
                return NotFound();
            }

            return View("Students/Delete", student);
        }

        // POST: Admin/DeleteStudent/5
        [HttpPost, ActionName("DeleteStudent")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStudentConfirmed(int id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Students");
            }

            var student = await _context.Students.FindAsync(id);
            if (student != null)
            {
                _context.Students.Remove(student);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Student '{student.Name}' deleted successfully!";
            }

            return RedirectToAction("Students");
        }

        private bool StudentExists(int id)
        {
            return _context.Students.Any(e => e.StudentId == id);
        }

        // ==================== ROOM MANAGEMENT ====================
        // You can add Room CRUD methods here later

        // ==================== PAYMENT MANAGEMENT ====================
        // You can add Payment CRUD methods here later

        // ==================== VISITOR MANAGEMENT ====================
        // You can add Visitor CRUD methods here later
    }
}