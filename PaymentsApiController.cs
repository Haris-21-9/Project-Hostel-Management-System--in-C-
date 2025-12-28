using HostelProject.Data;
using HostelProject.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace HostelProject.Controllers
{
    [Route("api/payments")]
    [ApiController]
    public class PaymentsApiController : ControllerBase
    {
        private readonly HostelContext _context;

        public PaymentsApiController(HostelContext context)
        {
            _context = context;
        }

        // GET: api/payments/student/{studentId}
        [HttpGet("student/{studentId}")]
        public async Task<IActionResult> GetStudentPayments(int studentId)
        {
            try
            {
                // Verify student exists
                var studentExists = await _context.Students.AnyAsync(s => s.StudentId == studentId);
                if (!studentExists)
                {
                    return NotFound(new { success = false, message = "Student not found" });
                }

                var payments = await _context.Payments
                    .Where(p => p.StudentId == studentId)
                    .OrderByDescending(p => p.PaymentDate)
                    .Select(p => new
                    {
                        paymentId = p.PaymentId,
                        amount = p.Amount,
                        paymentDate = p.PaymentDate,
                        month = p.Month ?? "",
                        status = p.Status ?? "Pending",
                        entryType = p.EntryType ?? "Credit",
                        description = p.Description ?? "",
                        studentName = p.Student != null ? p.Student.Name : ""
                    })
                    .ToListAsync();

                return Ok(new { success = true, payments });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error retrieving payments", error = ex.Message });
            }
        }

        // GET: api/payments/student/{studentId}/summary
        [HttpGet("student/{studentId}/summary")]
        public async Task<IActionResult> GetPaymentSummary(int studentId)
        {
            try
            {
                // Verify student exists
                var studentExists = await _context.Students.AnyAsync(s => s.StudentId == studentId);
                if (!studentExists)
                {
                    return NotFound(new { success = false, message = "Student not found" });
                }

                var payments = await _context.Payments
                    .Where(p => p.StudentId == studentId)
                    .ToListAsync();
                
                var summary = new
                {
                    totalPaid = payments
                        .Where(p => (p.Status ?? "Pending") == "Paid" && (p.EntryType ?? "Credit") == "Credit")
                        .Sum(p => p.Amount),
                    totalPending = payments
                        .Where(p => (p.Status ?? "Pending") == "Pending" && (p.EntryType ?? "Credit") == "Credit")
                        .Sum(p => p.Amount),
                    totalFines = payments
                        .Where(p => (p.EntryType ?? "Credit") == "Debit")
                        .Sum(p => p.Amount),
                    lastPayment = payments
                        .OrderByDescending(p => p.PaymentDate)
                        .Select(p => new
                        {
                            paymentId = p.PaymentId,
                            amount = p.Amount,
                            paymentDate = p.PaymentDate,
                            status = p.Status ?? "Pending",
                            entryType = p.EntryType ?? "Credit"
                        })
                        .FirstOrDefault(),
                    paymentCount = payments.Count
                };

                return Ok(new { success = true, summary });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error retrieving payment summary", error = ex.Message });
            }
        }

        // GET: api/payments/admin/summary
        [HttpGet("admin/summary")]
        public async Task<IActionResult> GetAdminPaymentSummary()
        {
            var payments = await _context.Payments.Include(p => p.Student).ToListAsync();
            
            var summary = new
            {
                TotalPayments = payments.Count,
                TotalAmount = payments.Sum(p => p.Amount),
                PaidAmount = payments.Where(p => p.Status == "Paid").Sum(p => p.Amount),
                PendingAmount = payments.Where(p => p.Status == "Pending").Sum(p => p.Amount),
                CreditAmount = payments.Where(p => p.EntryType == "Credit").Sum(p => p.Amount),
                DebitAmount = payments.Where(p => p.EntryType == "Debit").Sum(p => p.Amount),
                RecentPayments = payments.OrderByDescending(p => p.PaymentDate).Take(5).Select(p => new
                {
                    p.PaymentId,
                    p.Amount,
                    p.PaymentDate,
                    p.Status,
                    p.EntryType,
                    StudentName = p.Student.Name,
                    StudentCode = p.Student.StudentCode
                }).ToList()
            };

            return Ok(new { success = true, summary });
        }

        // GET: api/payments/all
        [HttpGet("all")]
        public async Task<IActionResult> GetAllPayments()
        {
            var payments = await _context.Payments
                .Include(p => p.Student)
                .OrderByDescending(p => p.PaymentDate)
                .Select(p => new
                {
                    p.PaymentId,
                    p.Amount,
                    p.PaymentDate,
                    p.Month,
                    p.Status,
                    p.EntryType,
                    p.Description,
                    StudentName = p.Student.Name,
                    StudentCode = p.Student.StudentCode,
                    StudentId = p.StudentId
                })
                .ToListAsync();

            return Ok(new { success = true, payments });
        }

        // GET: api/payments/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetPaymentStats()
        {
            var payments = await _context.Payments.ToListAsync();
            
            var stats = new
            {
                TotalCount = payments.Count,
                TotalAmount = payments.Sum(p => p.Amount),
                PaidCount = payments.Count(p => p.Status == "Paid"),
                PendingCount = payments.Count(p => p.Status == "Pending"),
                CreditCount = payments.Count(p => p.EntryType == "Credit"),
                DebitCount = payments.Count(p => p.EntryType == "Debit"),
                ThisMonthPayments = payments.Where(p => p.PaymentDate.Month == DateTime.Now.Month && p.PaymentDate.Year == DateTime.Now.Year).Sum(p => p.Amount)
            };

            return Ok(new { success = true, stats });
        }
    }
}
