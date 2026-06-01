using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilliardClub.Web.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        private static int? ExtractLeadingNumber(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var digits = new string(name.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var n)) return n;
            return null;
        }

        public OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Index(int? orderId, int? tableId)
        {
            ViewBag.ServiceItems = await _context.ServiceItems
                .Where(x => x.IsActive)
                .ToListAsync();

            var tables = await _context.PoolTables.ToListAsync();
            tables = tables
                .OrderBy(t => ExtractLeadingNumber(t.TableName) ?? int.MaxValue)
                .ThenBy(t => t.TableName)
                .ToList();
            ViewBag.PoolTables = tables;

            ViewBag.Customers = await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync();

            var ordersQuery = _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.PoolTable)
                .Include(o => o.Staff)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.ServiceItem)
                .Where(o => o.Status == "Đang dùng" || o.Status == "Đang sử dụng" || o.Status == "Đặt trước")
                .OrderByDescending(o => o.OrderId)
                .AsQueryable();

            if (orderId.HasValue && orderId.Value > 0)
            {
                ordersQuery = ordersQuery.Where(o => o.OrderId == orderId.Value);
            }
            else if (tableId.HasValue && tableId.Value > 0)
            {
                ordersQuery = ordersQuery.Where(o => o.PoolTableId == tableId.Value);
            }

            var currentOrder = await ordersQuery.FirstOrDefaultAsync();
            ViewBag.CurrentOrderId = currentOrder?.OrderId;
            ViewBag.SelectedTableId = tableId ?? currentOrder?.PoolTableId;

            var orders = await ordersQuery.ToListAsync();
            return View(orders);
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Invoice(int orderId, bool? print)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.PoolTable)
                .Include(o => o.Staff)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.ServiceItem)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null)
            {
                return NotFound();
            }

            ViewBag.Print = print == true;
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Create(int? customerId, int? poolTableId, int? staffId, bool? isOnsite)
        {
            if (isOnsite == true && !poolTableId.HasValue)
            {
                TempData["ErrorMessage"] = "Vui lòng chọn bàn khi khách chơi tại quán.";
                return RedirectToAction(nameof(Index));
            }
            // If a table is selected, ensure it's available and mark it as in-use
            PoolTable? table = null;
            if (poolTableId.HasValue)
            {
                table = await _context.PoolTables.FindAsync(poolTableId.Value);
                if (table == null)
                {
                    TempData["ErrorMessage"] = "Bàn không tồn tại.";
                    return RedirectToAction(nameof(Index));
                }

                if (table.Status != "Trống")
                {
                    TempData["ErrorMessage"] = "Bàn hiện không trống, không thể tạo order cho bàn này.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = poolTableId,
                StaffId = staffId,
                CheckInTime = DateTime.Now,
                Status = "Đang sử dụng",
                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            _context.Orders.Add(order);

            if (table != null)
            {
                table.Status = "Đang sử dụng";
                _context.PoolTables.Update(table);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { orderId = order.OrderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> AddServiceToOrder(int serviceId, int? orderId)
        {
            var service = await _context.ServiceItems.FindAsync(serviceId);
            if (service == null) return NotFound();

            Order order;

            if (orderId.HasValue && orderId.Value > 0)
            {
                order = await _context.Orders
                    .Include(o => o.OrderDetails)
                    .FirstOrDefaultAsync(o => o.OrderId == orderId.Value);

                if (order == null) return NotFound();
            }
            else
            {
                // If creating an order without a table (ordering from menu), do not mark it as a running table order.
                order = new Order
                {
                    CheckInTime = DateTime.Now,
                    Status = "Khách lẻ",
                    TableFee = 0,
                    ServiceFee = 0,
                    Discount = 0,
                    FinalAmount = 0
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
            }

            var existingDetail = await _context.OrderDetails
                .FirstOrDefaultAsync(x => x.OrderId == order.OrderId && x.ServiceItemId == serviceId);

            if (existingDetail != null)
            {
                existingDetail.Quantity += 1;
                existingDetail.Amount = existingDetail.Quantity * existingDetail.UnitPrice;
            }
            else
            {
                var detail = new OrderDetail
                {
                    OrderId = order.OrderId,
                    ServiceItemId = serviceId,
                    Quantity = 1,
                    UnitPrice = service.Price,
                    Amount = service.Price
                };
                _context.OrderDetails.Add(detail);
            }

            order.ServiceFee = await _context.OrderDetails
                .Where(x => x.OrderId == order.OrderId)
                .SumAsync(x => x.Amount);

            order.FinalAmount = order.TableFee + order.ServiceFee - order.Discount;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { orderId = order.OrderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> ClearOrderDetails(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return NotFound();

            var details = await _context.OrderDetails
                .Where(d => d.OrderId == orderId)
                .ToListAsync();

            _context.OrderDetails.RemoveRange(details);

            order.ServiceFee = 0;
            order.FinalAmount = order.TableFee - order.Discount;
            if (order.FinalAmount < 0) order.FinalAmount = 0;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> ReleaseTable(int orderId, bool? print)
        {
            var order = await _context.Orders
                .Include(o => o.PoolTable)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.ServiceItem)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return NotFound();

            order.CheckOutTime = DateTime.Now;
            order.Status = "Đã thanh toán";

            if (order.PoolTable != null)
            {
                var table = order.PoolTable;
                decimal hourlyRate = table.TableType == "VIP" ? 85000m : 65000m;

                var totalMinutes = (decimal)(order.CheckOutTime.Value - order.CheckInTime).TotalMinutes;
                if (totalMinutes < 0) totalMinutes = 0;

                var pricePerMinute = hourlyRate / 60m;
                order.TableFee = Math.Round(totalMinutes * pricePerMinute, 0);

                table.Status = "Trống";
            }

            order.ServiceFee = await _context.OrderDetails
                .Where(x => x.OrderId == order.OrderId)
                .SumAsync(x => x.Amount);

            order.FinalAmount = order.TableFee + order.ServiceFee - order.Discount;
            if (order.FinalAmount < 0) order.FinalAmount = 0;

            await _context.SaveChangesAsync();

            // Redirect to invoice. If print requested, include flag so the invoice view can trigger printing.
            return RedirectToAction(nameof(Invoice), new { orderId, print = (print == true) });
        }

        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CustomerHistory()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(x => x.Email == user.Email);

            if (customer == null) return NotFound();

            var orders = await _context.Orders
                .Include(o => o.PoolTable)
                .Include(o => o.OrderDetails)
                    .ThenInclude(d => d.ServiceItem)
                .Where(o => o.CustomerId == customer.CustomerId)
                .OrderByDescending(o => o.CheckInTime)
                .ToListAsync();

            return View(orders);
        }
    }
}