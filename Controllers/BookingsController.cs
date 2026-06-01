using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilliardClub.Web.Controllers
{
    [Authorize(Roles = "Customer")]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var tables = await _context.PoolTables
                .Where(t => t.Status == "Trống")
                .OrderBy(t => t.TableName)
                .ToListAsync();

            ViewBag.PoolTables = tables;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int poolTableId, DateTime reservationTime, string? note)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(x => x.Email == user.Email);

            if (customer == null)
            {
                return NotFound();
            }

            var table = await _context.PoolTables
                .FirstOrDefaultAsync(x => x.PoolTableId == poolTableId);

            if (table == null)
            {
                ModelState.AddModelError("", "Bàn không tồn tại.");
                ViewBag.PoolTables = await _context.PoolTables
                    .Where(t => t.Status == "Trống")
                    .OrderBy(t => t.TableName)
                    .ToListAsync();
                return View();
            }

            if (table.Status != "Trống")
            {
                ModelState.AddModelError("", "Bàn này hiện không còn trống.");
                ViewBag.PoolTables = await _context.PoolTables
                    .Where(t => t.Status == "Trống")
                    .OrderBy(t => t.TableName)
                    .ToListAsync();
                return View();
            }

            var order = new Order
            {
                CustomerId = customer.CustomerId,
                PoolTableId = table.PoolTableId,
                ReservationTime = reservationTime,
                CheckInTime = DateTime.Now,
                Status = "Đặt trước",
                TableFee = table.HourlyRate,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = table.HourlyRate
            };

            table.Status = "Đặt trước";

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đặt bàn thành công.";
            return RedirectToAction("Index", "Customer");
        }
    }
}