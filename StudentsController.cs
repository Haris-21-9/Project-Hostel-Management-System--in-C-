using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class StudentsController : Controller
    {
        private readonly HostelContext _context;

        public StudentsController(HostelContext context)
        {
            _context = context;
        }

        // Helper method to check if user is admin/staff
        private bool IsAdminUser()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            return userRole == "Admin" || userRole == "Staff" || userRole == "Warden";
        }

        // GET: Students (List all students - Admin only)
        public async Task<IActionResult> Index()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index", "Home");
            }

            var students = await _context.Students
                .Include(s => s.Room)
                .ThenInclude(r => r.Hostel)
                .Include(s => s.Payments)
                .Include(s => s.Visitors)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(students);
        }

        // GET: Students/Create (Admin only - Show add student form)
        public IActionResult Create()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            ViewBag.Rooms = _context.Rooms
                .Where(r => r.Status == "Available" || r.Status == "Partially Occupied")
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View();
        }

        // POST: Students/Create (Admin only - Save new student with auto user account)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Student student)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            // Clear ModelState errors for navigation properties
            ModelState.Remove("Bookings");
            ModelState.Remove("Payments");
            ModelState.Remove("Visitors");
            ModelState.Remove("Room");

            // Validate required fields manually
            if (string.IsNullOrEmpty(student.Name))
            {
                ModelState.AddModelError("Name", "Name is required");
            }

            if (string.IsNullOrEmpty(student.StudentCode))
            {
                ModelState.AddModelError("StudentCode", "Student Code is required");
            }

            if (string.IsNullOrEmpty(student.Email))
            {
                ModelState.AddModelError("Email", "Email is required");
            }

            if (string.IsNullOrEmpty(student.Contact))
            {
                ModelState.AddModelError("Contact", "Contact is required");
            }

            // Check if student code already exists
            var existingStudent = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentCode == student.StudentCode);

            if (existingStudent != null)
            {
                ModelState.AddModelError("StudentCode", "Student code already exists.");
            }

            // Check if username (student code) already exists in Users table
            var existingUsername = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == student.StudentCode.ToLower());

            if (existingUsername != null)
            {
                ModelState.AddModelError("StudentCode", "Student code is already used as a username. Please choose a different student code.");
            }

            // Set defaults for optional/nullable fields
            if (string.IsNullOrEmpty(student.Status))
            {
                student.Status = "Active";
            }

            if (!student.CheckInDate.HasValue)
            {
                student.CheckInDate = DateTime.Now;
            }

            // Check if RoomId is 0 (default for int) and set to null
            if (student.RoomId == 0)
            {
                student.RoomId = null;
            }

            // Initialize navigation properties to avoid null reference
            student.Bookings = new List<Booking>();
            student.Payments = new List<Payment>();
            student.Visitors = new List<Visitor>();

            // If ModelState is valid (after our manual validation)
            if (ModelState.ErrorCount == 0)
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 1. Save the student first
                    _context.Add(student);
                    await _context.SaveChangesAsync();

                    // 2. Create user account for the student
                    var user = new User
                    {
                        Username = student.StudentCode.ToLower(),
                        Password = "student123", // Default password
                        Email = student.Email,
                        Role = "Student",
                        StudentId = student.StudentId,
                        IsActive = true,
                        CreatedAt = DateTime.Now
                    };

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    // 3. Update room status if room is assigned
                    if (student.RoomId.HasValue)
                    {
                        var room = await _context.Rooms.FindAsync(student.RoomId.Value);
                        if (room != null)
                        {
                            // Count how many students are in this room
                            var studentCount = await _context.Students
                                .CountAsync(s => s.RoomId == student.RoomId.Value && s.Status == "Active");

                            if (studentCount >= room.Capacity)
                            {
                                room.Status = "Occupied";
                            }
                            else if (studentCount > 0)
                            {
                                room.Status = "Partially Occupied";
                            }

                            _context.Rooms.Update(room);
                            await _context.SaveChangesAsync();
                        }
                    }

                    await transaction.CommitAsync();

                    TempData["SuccessMessage"] = $"Student '{student.Name}' added successfully!<br>" +
                                                $"Login Credentials: <strong>{user.Username}</strong> / <strong>student123</strong><br>" +
                                                $"Please change password after first login.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();

                    // Handle specific errors
                    if (ex.InnerException?.Message.Contains("IX_Users_Username") == true)
                    {
                        ModelState.AddModelError("StudentCode", "This student code is already used as a username. Please choose a different student code.");
                    }
                    else if (ex.InnerException?.Message.Contains("IX_Users_StudentId") == true)
                    {
                        ModelState.AddModelError("", "This student already has a user account. Please check existing students.");
                    }
                    else
                    {
                        TempData["Error"] = $"Error saving student: {ex.InnerException?.Message ?? ex.Message}";
                    }
                }
            }

            // If we get here, something failed - reload rooms and return to view
            ViewBag.Rooms = _context.Rooms
                .Where(r => r.Status == "Available" || r.Status == "Partially Occupied")
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View(student);
        }

        // GET: Students/Details/5 (Admin only)
        public async Task<IActionResult> Details(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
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
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(m => m.StudentId == id);

            if (student == null)
            {
                return NotFound();
            }

            // Get user account for this student
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.StudentId == student.StudentId);
            ViewBag.UserAccount = user;

            return View(student);
        }

        // GET: Students/Edit/5 (Admin only)
        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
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

            return View(student);
        }

        // POST: Students/Edit/5 (Admin only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Student student)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            if (id != student.StudentId)
            {
                return NotFound();
            }

            // Clear ModelState errors for navigation properties
            ModelState.Remove("Bookings");
            ModelState.Remove("Payments");
            ModelState.Remove("Visitors");
            ModelState.Remove("Room");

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
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Rooms = _context.Rooms
                .OrderBy(r => r.RoomNumber)
                .ToList();

            return View(student);
        }

        // GET: Students/Delete/5 (Admin only)
        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var student = await _context.Students
                .Include(s => s.Room)
                .Include(s => s.Payments)
                .Include(s => s.Visitors)
                .Include(s => s.Bookings)
                .FirstOrDefaultAsync(m => m.StudentId == id);

            if (student == null)
            {
                return NotFound();
            }

            return View(student);
        }

        // POST: Students/Delete/5 (Admin only)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Delete user account first (if exists)
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.StudentId == id);

                if (user != null)
                {
                    _context.Users.Remove(user);
                    await _context.SaveChangesAsync();
                }

                // 2. Delete the student
                var student = await _context.Students
                    .Include(s => s.Payments)
                    .Include(s => s.Visitors)
                    .Include(s => s.Bookings)
                    .FirstOrDefaultAsync(m => m.StudentId == id);

                if (student != null)
                {
                    // 3. Update room status if student was in a room
                    if (student.RoomId.HasValue)
                    {
                        var room = await _context.Rooms.FindAsync(student.RoomId.Value);
                        if (room != null)
                        {
                            // Count remaining active students in this room
                            var remainingStudents = await _context.Students
                                .CountAsync(s => s.RoomId == student.RoomId.Value &&
                                               s.StudentId != id &&
                                               s.Status == "Active");

                            if (remainingStudents == 0)
                            {
                                room.Status = "Available";
                            }
                            else if (remainingStudents < room.Capacity)
                            {
                                room.Status = "Partially Occupied";
                            }

                            _context.Rooms.Update(room);
                            await _context.SaveChangesAsync();
                        }
                    }

                    // 4. Delete the student (cascading delete will handle Payments, Visitors, Bookings)
                    _context.Students.Remove(student);
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Student '{student?.Name}' and associated data deleted successfully!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = $"Error deleting student: {ex.Message}";
                return RedirectToAction("Delete", new { id });
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Students/ResetPassword/5 (Admin only - Reset student password)
        public async Task<IActionResult> ResetPassword(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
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

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.StudentId == id);

            if (user == null)
            {
                TempData["Error"] = "No user account found for this student.";
                return RedirectToAction("Details", new { id });
            }

            ViewBag.Student = student;
            ViewBag.User = user;

            return View();
        }

        // POST: Students/ResetPassword/5 (Admin only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.StudentId == id);

            if (user == null)
            {
                TempData["Error"] = "No user account found for this student.";
                return RedirectToAction("Details", new { id });
            }

            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            {
                TempData["Error"] = "Password must be at least 6 characters long.";
                return RedirectToAction("ResetPassword", new { id });
            }

            user.Password = newPassword;
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Password for student '{user.Username}' has been reset successfully!";
            return RedirectToAction("Details", new { id });
        }

        // GET: Students/CreateUserAccount/5 (Admin only - Create user account if missing)
        public async Task<IActionResult> CreateUserAccount(int? id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var student = await _context.Students.FindAsync(id);
            if (student == null)
            {
                TempData["Error"] = "Student not found.";
                return RedirectToAction("Index");
            }

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.StudentId == id);

            if (existingUser != null)
            {
                TempData["Error"] = "Student already has a user account.";
                return RedirectToAction("Details", new { id });
            }

            // Create user account
            var user = new User
            {
                Username = student.StudentCode.ToLower(),
                Password = "student123",
                Email = student.Email,
                Role = "Student",
                StudentId = student.StudentId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"User account created for student '{student.Name}'!<br>" +
                                        $"Login: <strong>{user.Username}</strong> / <strong>student123</strong>";

            return RedirectToAction("Details", new { id });
        }

        // GET: Students/Export (Admin only - Export students list)
        public async Task<IActionResult> Export()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            var students = await _context.Students
                .Include(s => s.Room)
                .OrderBy(s => s.Name)
                .ToListAsync();

            // In a real implementation, you would generate CSV or Excel
            // For now, just return a view with export options
            return View(students);
        }

        // POST: Students/BulkCreate (Admin only - Bulk create students)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkCreate(string studentData)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrEmpty(studentData))
            {
                TempData["Error"] = "No student data provided.";
                return RedirectToAction("Create");
            }

            // Parse student data (comma-separated or line-separated)
            // Implementation depends on your format
            // This is a placeholder for bulk creation logic

            TempData["SuccessMessage"] = "Bulk creation feature coming soon!";
            return RedirectToAction("Index");
        }

        // Helper method to check if student exists
        private bool StudentExists(int id)
        {
            return _context.Students.Any(e => e.StudentId == id);
        }

        // GET: Students/Search (Admin only - Search students)
        public async Task<IActionResult> Search(string searchTerm)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin/Staff only.";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrEmpty(searchTerm))
            {
                return RedirectToAction("Index");
            }

            var students = await _context.Students
                .Include(s => s.Room)
                .Where(s => s.Name.Contains(searchTerm) ||
                           s.StudentCode.Contains(searchTerm) ||
                           s.Email.Contains(searchTerm) ||
                           s.Contact.Contains(searchTerm))
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.SearchTerm = searchTerm;
            return View("Index", students);
        }

        // GET: Students/Statistics (Admin only - View statistics)
        public async Task<IActionResult> Statistics()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            var stats = new
            {
                TotalStudents = await _context.Students.CountAsync(),
                ActiveStudents = await _context.Students.CountAsync(s => s.Status == "Active"),
                InactiveStudents = await _context.Students.CountAsync(s => s.Status == "Inactive"),
                StudentsWithRooms = await _context.Students.CountAsync(s => s.RoomId.HasValue),
                StudentsWithoutRooms = await _context.Students.CountAsync(s => !s.RoomId.HasValue),
                RecentStudents = await _context.Students
                    .Where(s => s.CheckInDate.HasValue &&
                               s.CheckInDate.Value >= DateTime.Now.AddDays(-30))
                    .CountAsync(),
                AverageRoomOccupancy = await _context.Rooms
                    .Where(r => r.Status != "Available")
                    .Select(r => _context.Students.Count(s => s.RoomId == r.RoomId) / (double)r.Capacity * 100)
                    .AverageAsync()
            };

            return View(stats);
        }
    }
}