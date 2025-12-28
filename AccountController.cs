// Controllers/AccountController.cs - Updated with Student Registration
using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.RegularExpressions;

namespace HostelProject.Controllers
{
    public class AccountController : Controller
    {
        private readonly HostelContext _context;

        public AccountController(HostelContext context)
        {
            _context = context;
        }

        // GET: Login Page
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            var user = _context.Users
                .Include(u => u.Student)
                .AsNoTracking()
                .FirstOrDefault(u => u.Username == username && u.Password == password && u.IsActive);

            if (user != null)
            {
                // Set session variables
                HttpContext.Session.SetString("UserId", user.UserId.ToString());
                HttpContext.Session.SetString("Username", user.Username);
                HttpContext.Session.SetString("UserRole", user.Role);
                HttpContext.Session.SetString("UserEmail", user.Email ?? "");

                // ✅ Set StudentId if user has Student linked
                if (user.StudentId.HasValue)
                {
                    HttpContext.Session.SetString("StudentId", user.StudentId.Value.ToString());

                    // Also get student info
                    var student = _context.Students.Find(user.StudentId.Value);
                    if (student != null)
                    {
                        HttpContext.Session.SetString("StudentName", student.Name);
                        HttpContext.Session.SetString("StudentCode", student.StudentCode);
                    }
                }

                // Update last login
                user.LastLogin = DateTime.Now;
                _context.SaveChanges();

                // Redirect based on role
                if (user.Role == "Admin")
                {
                    return RedirectToAction("AdminDashboard", "Home");
                }
                else if (user.Role == "Student")
                {
                    return RedirectToAction("StudentDashboard", "Home");
                }
            }

            ViewBag.Error = "Invalid username or password";
            return View();
        }

        // Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        // NEW: Student Registration Page
        public IActionResult StudentRegister()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> StudentRegister(string studentCode, string email, string phone, string password, CancellationToken cancellationToken = default)
        {
            // Validate all inputs
            var errors = new List<string>();

            if (string.IsNullOrEmpty(studentCode) || !Regex.IsMatch(studentCode, @"^[a-zA-Z0-9]+$"))
            {
                errors.Add("Invalid student code format");
            }

            // Validate email format
            if (string.IsNullOrEmpty(email) || !email.Contains("@") || !email.Contains("."))
            {
                errors.Add("Valid email address required");
            }

            // Validate password (minimum 6 characters)
            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                errors.Add("Password must be at least 6 characters");
            }

            // If any validation errors, show specific message
            if (errors.Any())
            {
                var errorMsg = errors.First();
                if (errorMsg.Contains("student code"))
                    ViewBag.Error = "Invalid student code format";
                else if (errorMsg.Contains("email"))
                    ViewBag.Error = "Please enter a valid email address";
                else if (errorMsg.Contains("password"))
                    ViewBag.Error = "Password must be at least 6 characters";
                else
                    ViewBag.Error = "Please check all fields and try again";
                return View();
            }

            // Find existing student by student code and email
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.StudentCode == studentCode && s.Email == email, cancellationToken);

            // If student exists, show message and redirect to login
            if (student != null)
            {
                ViewBag.Error = "Student already exists! Please go to login page.";
                return View();
            }

            // Create new student record if not found
            var newStudent = new Student
            {
                StudentCode = studentCode,
                Name = studentCode, // Default name, can be updated later
                Email = email,
                Contact = phone ?? "Not provided",
                Status = "Active"
            };

            _context.Students.Add(newStudent);
            await _context.SaveChangesAsync(cancellationToken);

            // Create user account for new student
            var newUser = new User
            {
                Username = studentCode.ToLower(),
                Password = password,
                Email = email,
                Role = "Student",
                StudentId = newStudent.StudentId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync(cancellationToken);

            ViewBag.Success = "Student account created successfully! You can now login.";
            return View();
        }

        // NEW: Student Forgot Password
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public IActionResult ForgotPassword(string studentCode, string email)
        {
            var student = _context.Students
                .FirstOrDefault(s => s.StudentCode == studentCode && s.Email == email);

            if (student == null)
            {
                ViewBag.Error = "Student not found. Please check your details.";
                return View();
            }

            var user = _context.Users.FirstOrDefault(u => u.StudentId == student.StudentId);
            if (user == null)
            {
                ViewBag.Error = "No account found for this student.";
                return View();
            }

            // Generate temporary password (in real app, send email)
            var tempPassword = GenerateTemporaryPassword();
            user.Password = tempPassword;
            _context.SaveChanges();

            TempData["InfoMessage"] = $"Temporary password: {tempPassword}. Please change it after login.";
            return RedirectToAction("Login");
        }

        // NEW: Change Password (for logged-in users)
        public IActionResult ChangePassword()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("UserId")))
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword)
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login");
            }

            var user = _context.Users.Find(int.Parse(userId));
            if (user == null || user.Password != currentPassword)
            {
                ViewBag.Error = "Current password is incorrect.";
                return View();
            }

            user.Password = newPassword;
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Password changed successfully!";
            return RedirectToAction("Dashboard", "Home");
        }

        private string GenerateTemporaryPassword()
        {
            return Guid.NewGuid().ToString().Substring(0, 8); // Simple temporary password
        }

        // ADMIN ONLY: Create student account (for testing/emergency)
        public IActionResult CreateStudentAccount(int studentId)
        {
            if (HttpContext.Session.GetString("UserRole") != "Admin")
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("AdminDashboard", "Home");
            }

            var student = _context.Students.Find(studentId);
            if (student == null)
            {
                TempData["Error"] = "Student not found.";
                return RedirectToAction("Students", "Admin");
            }

            var existingUser = _context.Users.FirstOrDefault(u => u.StudentId == studentId);
            if (existingUser != null)
            {
                TempData["Error"] = "Student already has an account.";
                return RedirectToAction("Students", "Admin");
            }

            var user = new User
            {
                Username = student.StudentCode.ToLower(),
                Password = "student123", // Default password
                Email = student.Email,
                Role = "Student",
                StudentId = studentId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            TempData["SuccessMessage"] = $"Account created for {student.Name}. Username: {user.Username}, Password: {user.Password}";
            return RedirectToAction("StudentDetails", "Admin", new { id = studentId });
        }
    }
}