using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class VisitorsController : Controller
    {
        private readonly HostelContext _context;

        public VisitorsController(HostelContext context)
        {
            _context = context;
        }

        // GET: Visitors - Different views based on role
        public async Task<IActionResult> Index()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var studentIdStr = HttpContext.Session.GetString("StudentId");

            IQueryable<Visitor> query = _context.Visitors.Include(v => v.Student);

            // Students can only see their own visitors
            if (userRole == "Student" && !string.IsNullOrEmpty(studentIdStr))
            {
                int studentId = int.Parse(studentIdStr);
                query = query.Where(v => v.StudentId == studentId);

                var student = await _context.Students.FindAsync(studentId);
                if (student != null)
                {
                    ViewBag.StudentName = student.Name;
                    ViewBag.StudentCode = student.StudentCode;
                }

                // Return the default Index view, but filtered for student
                var visitors = await query.OrderByDescending(v => v.VisitDate).ToListAsync();
                return View(visitors);
            }

            // Admin/Staff see all visitors
            var allVisitors = await query.OrderByDescending(v => v.VisitDate).ToListAsync();
            return View(allVisitors);
        }

        // GET: Visitors/Create - ONLY for Admin/Staff
        public async Task<IActionResult> Create()
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can create visitors
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can register visitors.";
                return RedirectToAction("Index");
            }

            var visitor = new Visitor
            {
                VisitDate = DateTime.Now
            };

            // Load students for dropdown
            ViewBag.Students = await _context.Students
                .OrderBy(s => s.Name)
                .Select(s => new { s.StudentId, s.Name, s.StudentCode })
                .ToListAsync();

            return View(visitor);
        }

        // POST: Visitors/Create - ONLY for Admin/Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Visitor visitor)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can create visitors
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can register visitors.";
                return RedirectToAction("Index");
            }

            try
            {
                // Validate student exists
                var studentExists = await _context.Students.AnyAsync(s => s.StudentId == visitor.StudentId);
                if (!studentExists)
                {
                    ModelState.AddModelError("StudentId", "Selected student does not exist");
                }

                // Validate required fields
                if (string.IsNullOrEmpty(visitor.Name))
                {
                    ModelState.AddModelError("Name", "Visitor name is required");
                }

                if (string.IsNullOrEmpty(visitor.Contact))
                {
                    ModelState.AddModelError("Contact", "Contact number is required");
                }

                if (visitor.VisitDate == default)
                {
                    visitor.VisitDate = DateTime.Now;
                }

                if (ModelState.IsValid)
                {
                    _context.Add(visitor);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Visitor '{visitor.Name}' registered successfully!";
                    return RedirectToAction(nameof(Index));
                }

                // If validation fails, reload students
                ViewBag.Students = await _context.Students
                    .OrderBy(s => s.Name)
                    .Select(s => new { s.StudentId, s.Name, s.StudentCode })
                    .ToListAsync();

                return View(visitor);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";

                // Reload students on error
                ViewBag.Students = await _context.Students
                    .OrderBy(s => s.Name)
                    .Select(s => new { s.StudentId, s.Name, s.StudentCode })
                    .ToListAsync();

                return View(visitor);
            }
        }

        // GET: Visitors/Details/5 - Everyone can view
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var visitor = await _context.Visitors
                .Include(v => v.Student)
                .FirstOrDefaultAsync(m => m.VisitorId == id);

            if (visitor == null)
            {
                return NotFound();
            }

            // Check if student is viewing their own visitor
            var userRole = HttpContext.Session.GetString("UserRole");
            var studentIdStr = HttpContext.Session.GetString("StudentId");

            if (userRole == "Student" && !string.IsNullOrEmpty(studentIdStr))
            {
                int studentId = int.Parse(studentIdStr);
                if (visitor.StudentId != studentId)
                {
                    TempData["Error"] = "You can only view your own visitors.";
                    return RedirectToAction("Index");
                }
            }

            return View(visitor);
        }

        // GET: Visitors/Edit/5 - ONLY for Admin/Staff
        public async Task<IActionResult> Edit(int? id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can edit
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can edit visitor records.";
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var visitor = await _context.Visitors.FindAsync(id);
            if (visitor == null)
            {
                return NotFound();
            }

            ViewBag.Students = await _context.Students
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(visitor);
        }

        // POST: Visitors/Edit/5 - ONLY for Admin/Staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Visitor visitor)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can edit
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can edit visitor records.";
                return RedirectToAction("Index");
            }

            if (id != visitor.VisitorId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(visitor);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Visitor updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VisitorExists(visitor.VisitorId))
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

            ViewBag.Students = await _context.Students.ToListAsync();
            return View(visitor);
        }

        // GET: Visitors/Delete/5 - ONLY for Admin/Staff
        public async Task<IActionResult> Delete(int? id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can delete
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can delete visitor records.";
                return RedirectToAction("Index");
            }

            if (id == null)
            {
                return NotFound();
            }

            var visitor = await _context.Visitors
                .Include(v => v.Student)
                .FirstOrDefaultAsync(m => m.VisitorId == id);

            if (visitor == null)
            {
                return NotFound();
            }

            return View(visitor);
        }

        // POST: Visitors/Delete/5 - ONLY for Admin/Staff
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userRole = HttpContext.Session.GetString("UserRole");

            // Only Admin/Staff can delete
            if (userRole != "Admin" && userRole != "Staff" && userRole != "Warden")
            {
                TempData["Error"] = "Access denied. Only staff can delete visitor records.";
                return RedirectToAction("Index");
            }

            var visitor = await _context.Visitors.FindAsync(id);
            if (visitor != null)
            {
                _context.Visitors.Remove(visitor);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Visitor deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool VisitorExists(int id)
        {
            return _context.Visitors.Any(e => e.VisitorId == id);
        }
    }
}