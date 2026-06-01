using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BilliardClub.Web.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class PoolTablesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PoolTablesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private static int? ExtractLeadingNumber(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            // Try find first occurrence of a number in the name
            var digits = new string(name.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var n)) return n;
            return null;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PoolTable
            {
                Status = "Trống",
                TableType = "Thường",
                HourlyRate = 65000m
            });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var poolTable = await _context.PoolTables.FindAsync(id);
            if (poolTable == null)
            {
                return NotFound();
            }

            return View(poolTable);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PoolTable poolTable, IFormFile? image)
        {
            if (Request.HasFormContentType)
            {
                if (string.IsNullOrWhiteSpace(Request.Form[nameof(PoolTable.HourlyRate)]))
                {
                    poolTable.HourlyRate = poolTable.TableType == "VIP" ? 85000m : 65000m;
                    ModelState.Remove(nameof(PoolTable.HourlyRate));
                }
            }

            if (ModelState.IsValid)
            {
                if (poolTable.HourlyRate <= 0)
                {
                    poolTable.HourlyRate = poolTable.TableType == "VIP" ? 85000m : 65000m;
                }

                if (image != null && image.Length > 0)
                {
                    var uploads = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "tables");
                    Directory.CreateDirectory(uploads);
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                    var filePath = Path.Combine(uploads, fileName);

                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await image.CopyToAsync(stream);
                    }

                    poolTable.ImageUrl = $"/uploads/tables/{fileName}";
                }

                _context.Add(poolTable);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            return View(poolTable);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PoolTable poolTable, IFormFile? image)
        {
            if (id != poolTable.PoolTableId)
            {
                return NotFound();
            }

            if (Request.HasFormContentType)
            {
                if (string.IsNullOrWhiteSpace(Request.Form[nameof(PoolTable.HourlyRate)]))
                {
                    poolTable.HourlyRate = poolTable.TableType == "VIP" ? 85000m : 65000m;
                    ModelState.Remove(nameof(PoolTable.HourlyRate));
                }
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.PoolTables.FindAsync(id);
                if (existing == null)
                {
                    return NotFound();
                }

                existing.TableName = poolTable.TableName;
                existing.TableType = poolTable.TableType;
                existing.Status = poolTable.Status;
                existing.HourlyRate = poolTable.HourlyRate <= 0
                    ? (poolTable.TableType == "VIP" ? 85000m : 65000m)
                    : poolTable.HourlyRate;
                existing.Description = poolTable.Description;
                existing.Note = poolTable.Note;

                if (image != null && image.Length > 0)
                {
                    if (!string.IsNullOrWhiteSpace(existing.ImageUrl) && existing.ImageUrl.StartsWith("/uploads/tables/"))
                    {
                        try
                        {
                            var oldPath = Path.Combine(_env.WebRootPath ?? "wwwroot", existing.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                            if (System.IO.File.Exists(oldPath))
                            {
                                System.IO.File.Delete(oldPath);
                            }
                        }
                        catch
                        {
                            // ignore file cleanup errors
                        }
                    }

                    var uploads = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "tables");
                    Directory.CreateDirectory(uploads);
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                    var filePath = Path.Combine(uploads, fileName);

                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await image.CopyToAsync(stream);
                    }

                    existing.ImageUrl = $"/uploads/tables/{fileName}";
                }

                _context.Update(existing);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index), new { tableId = existing.PoolTableId });
            }

            return View(poolTable);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var poolTable = await _context.PoolTables
                .FirstOrDefaultAsync(x => x.PoolTableId == id);

            if (poolTable == null)
            {
                return NotFound();
            }

            var activeStatuses = new[] { "Đang dùng", "Đang sử dụng", "Đặt trước" };
            ViewBag.HasActiveOrder = await _context.Orders
                .AnyAsync(o => o.PoolTableId == id && activeStatuses.Contains(o.Status));
            ViewBag.TotalOrders = await _context.Orders.CountAsync(o => o.PoolTableId == id);

            return View(poolTable);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var poolTable = await _context.PoolTables.FindAsync(id);
            if (poolTable == null)
            {
                return NotFound();
            }

            var activeStatuses = new[] { "Đang dùng", "Đang sử dụng", "Đặt trước" };
            var hasActiveOrder = await _context.Orders.AnyAsync(o => o.PoolTableId == id && activeStatuses.Contains(o.Status));
            if (hasActiveOrder)
            {
                TempData["ErrorMessage"] = "Không thể xóa bàn đang có order hoạt động.";
                return RedirectToAction(nameof(Index), new { tableId = id });
            }

            if (!string.IsNullOrWhiteSpace(poolTable.ImageUrl) && poolTable.ImageUrl.StartsWith("/uploads/tables/"))
            {
                try
                {
                    var imagePath = Path.Combine(_env.WebRootPath ?? "wwwroot", poolTable.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(imagePath))
                    {
                        System.IO.File.Delete(imagePath);
                    }
                }
                catch
                {
                    // ignore cleanup failures
                }
            }

            _context.PoolTables.Remove(poolTable);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã xóa bàn thành công.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? tableId)
        {
            var tables = await _context.PoolTables
                .ToListAsync();

            // Order tables numerically when possible (e.g., "Bàn 2" before "Bàn 10").
            tables = tables
                .OrderBy(t => ExtractLeadingNumber(t.TableName) ?? int.MaxValue)
                .ThenBy(t => t.TableName)
                .ToList();

            PoolTable? selectedTable = null;
            Order? currentOrder = null;

            // Synchronize table statuses from active orders to avoid stale/inconsistent states.
            var activeStatuses = new[] { "Đang dùng", "Đang sử dụng", "Đặt trước" };
            var activeOrders = await _context.Orders
                .Where(o => o.PoolTableId != null && activeStatuses.Contains(o.Status))
                .ToListAsync();

            var saveNeeded = false;
            foreach (var t in tables)
            {
                if (t.Status == "Bảo trì") continue; // do not override maintenance

                var hasActiveOrder = activeOrders.Any(o => o.PoolTableId == t.PoolTableId);
                var expected = hasActiveOrder ? "Đang sử dụng" : "Trống";
                if (t.Status != expected)
                {
                    t.Status = expected;
                    _context.PoolTables.Update(t);
                    saveNeeded = true;
                }
            }

            if (saveNeeded)
            {
                await _context.SaveChangesAsync();
                // refresh local list from db to reflect persisted changes
                tables = await _context.PoolTables.ToListAsync();
                tables = tables
                    .OrderBy(t => ExtractLeadingNumber(t.TableName) ?? int.MaxValue)
                    .ThenBy(t => t.TableName)
                    .ToList();
            }

            if (tableId.HasValue && tableId.Value > 0)
            {
                selectedTable = await _context.PoolTables
                    .FirstOrDefaultAsync(x => x.PoolTableId == tableId.Value);

                if (selectedTable != null)
                {
                    currentOrder = await _context.Orders
                        .Include(o => o.Customer)
                        .Include(o => o.PoolTable)
                        .Include(o => o.Staff)
                        .Include(o => o.OrderDetails)
                            .ThenInclude(d => d.ServiceItem)
                        .Where(o =>
                            o.PoolTableId == tableId.Value &&
                            (o.Status == "Đang dùng" || o.Status == "Đang sử dụng" || o.Status == "Đặt trước"))
                        .OrderByDescending(o => o.OrderId)
                        .FirstOrDefaultAsync();
                }
            }

            ViewBag.SelectedTable = selectedTable;
            ViewBag.SelectedTableId = tableId;
            ViewBag.CurrentOrder = currentOrder;

            return View(tables);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartTable(int tableId, int? customerId)
        {
            var table = await _context.PoolTables.FindAsync(tableId);
            if (table == null) return NotFound();

            if (table.Status != "Trống")
            {
                TempData["ErrorMessage"] = "Bàn không trống nên không thể đặt.";
                return RedirectToAction(nameof(Index), new { tableId });
            }

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = tableId,
                CheckInTime = DateTime.Now,
                Status = "Đang sử dụng",
                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            table.Status = "Đang sử dụng";

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đặt bàn thành công.";
            return RedirectToAction(nameof(Index), new { tableId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReserveTable(int tableId, int? customerId)
        {
            var table = await _context.PoolTables.FindAsync(tableId);
            if (table == null) return NotFound();

            if (table.Status != "Trống")
            {
                TempData["ErrorMessage"] = "Bàn không trống nên không thể đặt trước.";
                return RedirectToAction(nameof(Index), new { tableId });
            }

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = tableId,
                CheckInTime = DateTime.Now,
                Status = "Đặt trước",
                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            table.Status = "Đặt trước";

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đặt trước bàn thành công.";
            return RedirectToAction(nameof(Index), new { tableId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReserve(int tableId)
        {
            var table = await _context.PoolTables.FindAsync(tableId);
            if (table == null) return NotFound();

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.PoolTableId == tableId && o.Status == "Đặt trước");

            if (order != null)
            {
                _context.Orders.Remove(order);
            }

            table.Status = "Trống";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hủy đặt trước thành công.";
            return RedirectToAction(nameof(Index), new { tableId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReleaseTable(int orderId)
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

            TempData["SuccessMessage"] = "Trả bàn thành công.";
            return RedirectToAction("Invoice", "Orders", new { orderId = order.OrderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferTable(int orderId, int newTableId)
        {
            var order = await _context.Orders
                .Include(o => o.PoolTable)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return NotFound();

            var newTable = await _context.PoolTables.FindAsync(newTableId);
            if (newTable == null) return NotFound();

            if (newTable.Status != "Trống")
            {
                TempData["ErrorMessage"] = "Bàn mới không trống.";
                return RedirectToAction(nameof(Index), new { tableId = order.PoolTableId });
            }

            if (order.PoolTable != null)
            {
                order.PoolTable.Status = "Trống";
            }

            order.PoolTableId = newTableId;
            newTable.Status = "Đang sử dụng";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Chuyển bàn thành công.";
            return RedirectToAction(nameof(Index), new { tableId = newTableId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndTable(int orderId)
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

            return RedirectToAction("Invoice", "Orders", new { orderId = order.OrderId });
        }
    }
}