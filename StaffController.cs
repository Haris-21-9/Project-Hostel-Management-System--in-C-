using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class StaffController : Controller
    {
        private readonly HostelContext _context;

        public StaffController(HostelContext context)
        {
            _context = context;
        }

        // Helper method to check if user is admin
        private bool IsAdminUser()
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            return userRole == "Admin";
        }

        // GET: Staff - List all staff members
        public async Task<IActionResult> Index()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("AdminDashboard", "Home");
            }

            var staffList = await _context.Staff
                .Include(s => s.Hostel)
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(staffList);
        }

        // GET: Staff/Create - Show create form
        public IActionResult Create()
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            // Load hostels for dropdown
            ViewBag.Hostels = _context.Hostels
                .Select(h => new { h.HostelId, h.Name, h.Location })
                .OrderBy(h => h.Name)
                .ToList();

            return View();
        }

        // POST: Staff/Create - Save new staff - FIXED VERSION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Staff staff)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            // Clear ModelState errors for navigation properties
            ModelState.Remove("Hostel");

            // Manual validation for required fields
            if (string.IsNullOrEmpty(staff.Name))
            {
                ModelState.AddModelError("Name", "Name is required");
            }

            if (string.IsNullOrEmpty(staff.Role))
            {
                ModelState.AddModelError("Role", "Role is required");
            }

            if (string.IsNullOrEmpty(staff.Email))
            {
                ModelState.AddModelError("Email", "Email is required");
            }

            if (string.IsNullOrEmpty(staff.Contact))
            {
                ModelState.AddModelError("Contact", "Contact is required");
            }

            // Validate email format
            if (!string.IsNullOrEmpty(staff.Email) && !staff.Email.Contains("@"))
            {
                ModelState.AddModelError("Email", "Invalid email format");
            }

            // Handle HostelId: if 0 or null, set to null
            if (staff.HostelId == 0)
            {
                staff.HostelId = null;
            }

            // If we have validation errors, return to form
            if (ModelState.ErrorCount > 0)
            {
                ViewBag.Hostels = _context.Hostels
                    .Select(h => new { h.HostelId, h.Name, h.Location })
                    .OrderBy(h => h.Name)
                    .ToList();

                return View(staff);
            }

            // Save to database
            try
            {
                _context.Staff.Add(staff);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Staff member '{staff.Name}' has been added successfully!";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                // Handle database errors
                ModelState.AddModelError("", $"Unable to save changes. Error: {ex.InnerException?.Message ?? ex.Message}");

                ViewBag.Hostels = _context.Hostels
                    .Select(h => new { h.HostelId, h.Name, h.Location })
                    .OrderBy(h => h.Name)
                    .ToList();

                return View(staff);
            }
        }

        // GET: Staff/Details/5 - Show staff details
        public async Task<IActionResult> Details(int? id)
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

            var staff = await _context.Staff
                .Include(s => s.Hostel)
                .FirstOrDefaultAsync(m => m.StaffId == id);

            if (staff == null)
            {
                return NotFound();
            }

            return View(staff);
        }

        // GET: Staff/Edit/5 - Show edit form
        public async Task<IActionResult> Edit(int? id)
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

            var staff = await _context.Staff.FindAsync(id);
            if (staff == null)
            {
                return NotFound();
            }

            ViewBag.Hostels = _context.Hostels
                .Select(h => new { h.HostelId, h.Name, h.Location })
                .OrderBy(h => h.Name)
                .ToList();

            return View(staff);
        }

        // POST: Staff/Edit/5 - Update staff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Staff staff)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            if (id != staff.StaffId)
            {
                return NotFound();
            }

            // Clear ModelState errors for navigation properties
            ModelState.Remove("Hostel");

            // Handle HostelId
            if (staff.HostelId == 0)
            {
                staff.HostelId = null;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(staff);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Staff member '{staff.Name}' has been updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError("", $"Unable to save changes. Error: {ex.InnerException?.Message ?? ex.Message}");
                }
            }

            ViewBag.Hostels = _context.Hostels
                .Select(h => new { h.HostelId, h.Name, h.Location })
                .OrderBy(h => h.Name)
                .ToList();

            return View(staff);
        }

        // GET: Staff/Delete/5 - Show delete confirmation
        public async Task<IActionResult> Delete(int? id)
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

            var staff = await _context.Staff
                .Include(s => s.Hostel)
                .FirstOrDefaultAsync(m => m.StaffId == id);

            if (staff == null)
            {
                return NotFound();
            }

            return View(staff);
        }

        // POST: Staff/Delete/5 - Confirm delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsAdminUser())
            {
                TempData["Error"] = "Access denied. Admin only.";
                return RedirectToAction("Index");
            }

            var staff = await _context.Staff.FindAsync(id);
            if (staff != null)
            {
                _context.Staff.Remove(staff);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Staff member '{staff.Name}' has been deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        // Helper method to check if staff exists
        private bool StaffExists(int id)
        {
            return _context.Staff.Any(e => e.StaffId == id);
        }
    }
}