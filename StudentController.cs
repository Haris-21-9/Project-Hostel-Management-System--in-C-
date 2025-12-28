using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class StudentController : Controller
    {
        private readonly HostelContext _context;

        public StudentController(HostelContext context)
        {
            _context = context;
        }

        // Helper method to get current student ID from session
        private int? GetCurrentStudentId()
        {
            var studentIdStr = HttpContext.Session.GetString("StudentId");
            if (!string.IsNullOrEmpty(studentIdStr) && int.TryParse(studentIdStr, out int studentId))
            {
                return studentId;
            }
            return null;
        }

        // ============================================
        // ACTION 1: MyProfile - View student's own profile
        // ============================================
        public async Task<IActionResult> MyProfile()
        {
            try
            {
                var studentId = GetCurrentStudentId();
                if (studentId == null)
                {
                    TempData["Error"] = "Please login as a student";
                    return RedirectToAction("Login", "Account");
                }

                var student = await _context.Students
                    .Include(s => s.Room)
                    .ThenInclude(r => r.Hostel)
                    .Include(s => s.Payments)
                    .Include(s => s.Visitors)
                    .FirstOrDefaultAsync(s => s.StudentId == studentId);

                if (student == null)
                {
                    TempData["Error"] = "Student profile not found";
                    return RedirectToAction("StudentDashboard", "Home");
                }

                // Update session with latest data
                HttpContext.Session.SetString("StudentName", student.Name);
                HttpContext.Session.SetString("StudentCode", student.StudentCode);

                return View(student);
            }
            catch (System.Exception)
            {
                TempData["Error"] = "An error occurred";
                return RedirectToAction("StudentDashboard", "Home");
            }
        }

        // ============================================
        // ACTION 2: MyPayments - View student's own payments
        // ============================================
        public async Task<IActionResult> MyPayments()
        {
            try
            {
                var studentId = GetCurrentStudentId();
                if (studentId == null)
                {
                    TempData["Error"] = "Please login as a student";
                    return RedirectToAction("Login", "Account");
                }

                // Get payments for this student
                var payments = await _context.Payments
                    .Where(p => p.StudentId == studentId)
                    .OrderByDescending(p => p.PaymentDate)
                    .ToListAsync();

                // Clear any conflicting ViewBag data
                ViewBag.Clear();

                // Get student info for display
                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.StudentId == studentId);

                ViewBag.StudentName = student?.Name;
                ViewBag.StudentCode = student?.StudentCode;
                ViewBag.TotalPaid = payments.Where(p => p.Status == "Paid").Sum(p => p.Amount);

                return View(payments);
            }
            catch (System.Exception)
            {
                TempData["Error"] = "An error occurred";
                return RedirectToAction("StudentDashboard", "Home");
            }
        }

        // ============================================
        // ACTION 3: MyVisitors - View student's own visitors
        // ============================================
        public async Task<IActionResult> MyVisitors()
        {
            try
            {
                var studentId = GetCurrentStudentId();
                if (studentId == null)
                {
                    TempData["Error"] = "Please login as a student";
                    return RedirectToAction("Login", "Account");
                }

                // Get visitors for this student
                var visitors = await _context.Visitors
                    .Where(v => v.StudentId == studentId)
                    .OrderByDescending(v => v.VisitDate)
                    .ToListAsync();

                // Get student info for display
                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.StudentId == studentId);

                ViewBag.StudentName = student?.Name;
                ViewBag.StudentCode = student?.StudentCode;

                return View(visitors);
            }
            catch (System.Exception)
            {
                TempData["Error"] = "An error occurred";
                return RedirectToAction("StudentDashboard", "Home");
            }
        }

        // ============================================
        // ACTION 4: EditProfile - Edit student's own profile
        // ============================================
        public async Task<IActionResult> EditProfile()
        {
            try
            {
                var studentId = GetCurrentStudentId();
                if (studentId == null)
                {
                    TempData["Error"] = "Please login as a student";
                    return RedirectToAction("Login", "Account");
                }

                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.StudentId == studentId);

                if (student == null)
                {
                    TempData["Error"] = "Student profile not found";
                    return RedirectToAction("MyProfile");
                }

                return View(student);
            }
            catch (System.Exception)
            {
                TempData["Error"] = "An error occurred";
                return RedirectToAction("MyProfile");
            }
        }

        [HttpPost]
        public async Task<IActionResult> EditProfile(Student student)
        {
            try
            {
                var studentId = GetCurrentStudentId();
                if (studentId == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Debug: Check if we get the data
                Console.WriteLine($"DEBUG: StudentId={studentId}, Name={student.Name}, Email={student.Email}, Contact={student.Contact}");

                if (!ModelState.IsValid)
                {
                    Console.WriteLine("DEBUG: ModelState is invalid");
                    return View(student);
                }

                var existingStudent = await _context.Students.FindAsync(studentId);
                if (existingStudent != null)
                {
                    // Update only allowed fields
                    if (!string.IsNullOrEmpty(student.Name))
                        existingStudent.Name = student.Name;
                    if (!string.IsNullOrEmpty(student.Email))
                        existingStudent.Email = student.Email;
                    if (!string.IsNullOrEmpty(student.Contact))
                        existingStudent.Contact = student.Contact;
                    
                    _context.Update(existingStudent);
                    var result = await _context.SaveChangesAsync();
                    Console.WriteLine($"DEBUG: Save result={result}");

                    // Update session data with new name
                    HttpContext.Session.SetString("StudentName", existingStudent.Name);
                    
                    return RedirectToAction("MyProfile");
                }

                Console.WriteLine("DEBUG: Student not found");
                return RedirectToAction("MyProfile");
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"DEBUG: Exception={ex.Message}");
                return RedirectToAction("MyProfile");
            }
        }
    }
}