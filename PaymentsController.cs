using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    public class PaymentsController : Controller
    {
        private readonly HostelContext _context;

        public PaymentsController(HostelContext context)
        {
            _context = context;
        }

        // GET: Payments
        public async Task<IActionResult> Index()
        {
            var payments = await _context.Payments
                .Include(p => p.Student)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            return View(payments);
        }

        // GET: Payments/Create
        public IActionResult Create()
        {
            // Get current student ID from session
            var studentIdStr = HttpContext.Session.GetString("StudentId");
            if (string.IsNullOrEmpty(studentIdStr))
            {
                TempData["Error"] = "Please login as a student to make payments";
                return RedirectToAction("Login", "Account");
            }

            var payment = new Payment
            {
                StudentId = int.Parse(studentIdStr),
                PaymentDate = DateTime.Now,
                Status = "Pending"
            };

            // Get student info
            var student = _context.Students.Find(payment.StudentId);
            if (student != null)
            {
                ViewBag.StudentName = student.Name;
                ViewBag.StudentCode = student.StudentCode;
            }

            return View(payment);
        }

        // POST: Payments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Payment payment)
        {
            try
            {
                // ✅ Ensure payment is linked to logged-in student
                var studentIdStr = HttpContext.Session.GetString("StudentId");
                var userRole = HttpContext.Session.GetString("UserRole");

                if (userRole == "Student" && !string.IsNullOrEmpty(studentIdStr))
                {
                    payment.StudentId = int.Parse(studentIdStr);
                }
                else if (payment.StudentId <= 0)
                {
                    TempData["Error"] = "Please select a student";
                    return View(payment);
                }

                // Set payment date to now if not provided
                if (payment.PaymentDate == default)
                {
                    payment.PaymentDate = DateTime.Now;
                }

                // Set default month if not provided
                if (string.IsNullOrEmpty(payment.Month))
                {
                    payment.Month = DateTime.Now.ToString("MMMM yyyy");
                }

                // Simple validation
                if (payment.Amount <= 0)
                {
                    ModelState.AddModelError("Amount", "Amount must be greater than 0");
                }

                // Set default values for new fields
                if (string.IsNullOrEmpty(payment.EntryType))
                {
                    payment.EntryType = "Credit"; // Default to Credit for payments
                }
                
                if (string.IsNullOrEmpty(payment.Description))
                {
                    payment.Description = "Monthly payment"; // Default description
                }

                if (string.IsNullOrEmpty(payment.Status))
                {
                    payment.Status = "Pending";
                }

                if (ModelState.IsValid)
                {
                    _context.Add(payment);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Payment of PKR {payment.Amount} added successfully!";

                    // Redirect based on user role
                    if (userRole == "Student")
                    {
                        return RedirectToAction("MyPayments", "Student");
                    }
                    else
                    {
                        return RedirectToAction(nameof(Index));
                    }
                }

                return View(payment);
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error: {ex.Message}";
                return View(payment);
            }
        }

        // GET: Payments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var payment = await _context.Payments
                .Include(p => p.Student)
                .FirstOrDefaultAsync(m => m.PaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }

        // GET: Payments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var payment = await _context.Payments.FindAsync(id);
            if (payment == null)
            {
                return NotFound();
            }

            ViewBag.Students = await _context.Students.ToListAsync();
            return View(payment);
        }

        // POST: Payments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Payment payment)
        {
            if (id != payment.PaymentId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(payment);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PaymentExists(payment.PaymentId))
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
            return View(payment);
        }

        // GET: Payments/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var payment = await _context.Payments
                .Include(p => p.Student)
                .FirstOrDefaultAsync(m => m.PaymentId == id);

            if (payment == null)
            {
                return NotFound();
            }

            return View(payment);
        }

        // POST: Payments/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var payment = await _context.Payments.FindAsync(id);
            if (payment != null)
            {
                _context.Payments.Remove(payment);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PaymentExists(int id)
        {
            return _context.Payments.Any(e => e.PaymentId == id);
        }
    }
}