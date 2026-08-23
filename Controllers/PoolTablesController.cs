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

        public PoolTablesController(
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // =========================================================
        // HÀM LẤY SỐ TRONG TÊN BÀN
        // =========================================================
        private static int? ExtractLeadingNumber(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var digits = new string(
                name.Where(char.IsDigit).ToArray()
            );

            if (int.TryParse(digits, out int number))
                return number;

            return null;
        }

        // =========================================================
        // CREATE GET
        // =========================================================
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

        // =========================================================
        // CREATE POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PoolTable poolTable,
            IFormFile? image)
        {
            if (poolTable.HourlyRate <= 0)
            {
                poolTable.HourlyRate =
                    poolTable.TableType == "VIP"
                        ? 85000m
                        : 65000m;

                ModelState.Remove(nameof(PoolTable.HourlyRate));
            }

            if (!ModelState.IsValid)
                return View(poolTable);

            // Khi tạo mới luôn là bàn trống
            poolTable.Status = "Trống";

            // =====================================================
            // UPLOAD ẢNH
            // =====================================================
            if (image != null && image.Length > 0)
            {
                var uploads = Path.Combine(
                    _env.WebRootPath ?? "wwwroot",
                    "uploads",
                    "tables"
                );

                Directory.CreateDirectory(uploads);

                var fileName =
                    Guid.NewGuid().ToString()
                    + Path.GetExtension(image.FileName);

                var filePath =
                    Path.Combine(uploads, fileName);

                using var stream =
                    System.IO.File.Create(filePath);

                await image.CopyToAsync(stream);

                poolTable.ImageUrl =
                    "/uploads/tables/" + fileName;
            }

            _context.PoolTables.Add(poolTable);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã thêm bàn thành công.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // EDIT GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var table =
                await _context.PoolTables.FindAsync(id);

            if (table == null)
                return NotFound();

            return View(table);
        }

        // =========================================================
        // EDIT POST
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PoolTable poolTable,
            IFormFile? image)
        {
            if (id != poolTable.PoolTableId)
                return NotFound();

            if (poolTable.HourlyRate <= 0)
            {
                poolTable.HourlyRate =
                    poolTable.TableType == "VIP"
                        ? 85000m
                        : 65000m;

                ModelState.Remove(nameof(PoolTable.HourlyRate));
            }

            if (!ModelState.IsValid)
                return View(poolTable);

            var existing =
                await _context.PoolTables.FindAsync(id);

            if (existing == null)
                return NotFound();

            // =====================================================
            // KIỂM TRA ORDER ĐANG HOẠT ĐỘNG
            // =====================================================
            var hasActiveOrder =
                await _context.Orders.AnyAsync(o =>
                    o.PoolTableId == id &&
                    (
                        o.Status == "Đặt trước" ||
                        o.Status == "Đang sử dụng" ||
                        o.Status == "Đang dùng"
                    )
                );

            // =====================================================
            // CẬP NHẬT THÔNG TIN BÀN
            // =====================================================
            existing.TableName = poolTable.TableName;
            existing.TableType = poolTable.TableType;
            existing.HourlyRate = poolTable.HourlyRate;
            existing.Description = poolTable.Description;
            existing.Note = poolTable.Note;

            // Không cho sửa trạng thái nếu đang có order hoạt động
            if (!hasActiveOrder)
            {
                existing.Status = poolTable.Status;
            }

            // =====================================================
            // UPLOAD ẢNH MỚI
            // =====================================================
            if (image != null && image.Length > 0)
            {
                // Xóa ảnh cũ
                if (!string.IsNullOrWhiteSpace(existing.ImageUrl) &&
                    existing.ImageUrl.StartsWith("/uploads/tables/"))
                {
                    try
                    {
                        var oldPath = Path.Combine(
                            _env.WebRootPath ?? "wwwroot",
                            existing.ImageUrl
                                .TrimStart('/')
                                .Replace(
                                    '/',
                                    Path.DirectorySeparatorChar
                                )
                        );

                        if (System.IO.File.Exists(oldPath))
                            System.IO.File.Delete(oldPath);
                    }
                    catch
                    {
                        // Không làm dừng quá trình cập nhật
                    }
                }

                var uploads = Path.Combine(
                    _env.WebRootPath ?? "wwwroot",
                    "uploads",
                    "tables"
                );

                Directory.CreateDirectory(uploads);

                var fileName =
                    Guid.NewGuid().ToString()
                    + Path.GetExtension(image.FileName);

                var filePath =
                    Path.Combine(uploads, fileName);

                using var stream =
                    System.IO.File.Create(filePath);

                await image.CopyToAsync(stream);

                existing.ImageUrl =
                    "/uploads/tables/" + fileName;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã cập nhật bàn thành công.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    tableId = id
                }
            );
        }

        // =========================================================
        // DELETE GET
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var table =
                await _context.PoolTables
                    .FirstOrDefaultAsync(
                        x => x.PoolTableId == id
                    );

            if (table == null)
                return NotFound();

            var activeStatuses = new[]
            {
                "Đặt trước",
                "Đang sử dụng",
                "Đang dùng"
            };

            ViewBag.HasActiveOrder =
                await _context.Orders.AnyAsync(
                    o =>
                        o.PoolTableId == id &&
                        activeStatuses.Contains(o.Status)
                );

            ViewBag.TotalOrders =
                await _context.Orders.CountAsync(
                    o => o.PoolTableId == id
                );

            return View(table);
        }

        // =========================================================
        // DELETE POST
        // =========================================================
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var table =
                await _context.PoolTables.FindAsync(id);

            if (table == null)
                return NotFound();

            var activeStatuses = new[]
            {
                "Đặt trước",
                "Đang sử dụng",
                "Đang dùng"
            };

            var hasActiveOrder =
                await _context.Orders.AnyAsync(
                    o =>
                        o.PoolTableId == id &&
                        activeStatuses.Contains(o.Status)
                );

            if (hasActiveOrder)
            {
                TempData["ErrorMessage"] =
                    "Không thể xóa bàn đang có order hoạt động.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId = id
                    }
                );
            }

            // =====================================================
            // XÓA ẢNH
            // =====================================================
            if (!string.IsNullOrWhiteSpace(table.ImageUrl) &&
                table.ImageUrl.StartsWith("/uploads/tables/"))
            {
                try
                {
                    var imagePath = Path.Combine(
                        _env.WebRootPath ?? "wwwroot",
                        table.ImageUrl
                            .TrimStart('/')
                            .Replace(
                                '/',
                                Path.DirectorySeparatorChar
                            )
                    );

                    if (System.IO.File.Exists(imagePath))
                        System.IO.File.Delete(imagePath);
                }
                catch
                {
                    // Không làm dừng quá trình xóa
                }
            }

            _context.PoolTables.Remove(table);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã xóa bàn thành công.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // INDEX - TÌNH TRẠNG BÀN
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index(int? tableId)
        {
            // =====================================================
            // LẤY DANH SÁCH BÀN
            // =====================================================
            //
            // QUAN TRỌNG:
            // Không dùng ExtractLeadingNumber() trực tiếp trong
            // OrderBy của IQueryable vì EF Core không dịch được
            // hàm C# này sang SQL.
            //
            // Phải ToListAsync() trước rồi mới OrderBy bằng C#.
            // =====================================================

            var tables =
                await _context.PoolTables
                    .ToListAsync();

            tables = tables
                .OrderBy(
                    t => ExtractLeadingNumber(t.TableName)
                         ?? int.MaxValue
                )
                .ThenBy(t => t.TableName)
                .ToList();

            PoolTable? selectedTable = null;
            Order? currentOrder = null;

            // =====================================================
            // ĐỒNG BỘ TRẠNG THÁI BÀN THEO ORDER
            // =====================================================

            foreach (var table in tables)
            {
                // Không thay đổi trạng thái bàn bảo trì
                if (table.Status == "Bảo trì")
                    continue;

                var activeOrder =
                    await _context.Orders
                        .Where(o =>
                            o.PoolTableId == table.PoolTableId &&
                            (
                                o.Status == "Đặt trước" ||
                                o.Status == "Đang sử dụng" ||
                                o.Status == "Đang dùng"
                            )
                        )
                        .OrderByDescending(
                            o => o.OrderId
                        )
                        .FirstOrDefaultAsync();

                // =================================================
                // KHÔNG CÓ ORDER HOẠT ĐỘNG
                // =================================================
                if (activeOrder == null)
                {
                    if (table.Status != "Trống")
                    {
                        table.Status = "Trống";
                    }
                }

                // =================================================
                // ĐANG ĐẶT TRƯỚC
                // =================================================
                else if (activeOrder.Status == "Đặt trước")
                {
                    table.Status = "Đặt trước";
                }

                // =================================================
                // ĐANG SỬ DỤNG
                // =================================================
                else
                {
                    table.Status = "Đang sử dụng";
                }
            }

            // Lưu trạng thái mới
            await _context.SaveChangesAsync();

            // =====================================================
            // LOAD LẠI DANH SÁCH BÀN
            // =====================================================

            tables =
                await _context.PoolTables
                    .ToListAsync();

            // Sắp xếp sau khi đã lấy dữ liệu từ DB
            tables = tables
                .OrderBy(
                    t => ExtractLeadingNumber(t.TableName)
                         ?? int.MaxValue
                )
                .ThenBy(t => t.TableName)
                .ToList();

            // =====================================================
            // LẤY BÀN ĐANG ĐƯỢC CHỌN
            // =====================================================

            if (tableId.HasValue &&
                tableId.Value > 0)
            {
                selectedTable =
                    await _context.PoolTables
                        .FirstOrDefaultAsync(
                            x =>
                                x.PoolTableId ==
                                tableId.Value
                        );

                // =================================================
                // LẤY ORDER HIỆN TẠI
                // =================================================
                if (selectedTable != null)
                {
                    currentOrder =
                        await _context.Orders
                            .Include(o => o.Customer)
                            .Include(o => o.PoolTable)
                            .Include(o => o.Staff)
                            .Include(o => o.OrderDetails)
                                .ThenInclude(
                                    d => d.ServiceItem
                                )
                            .Where(o =>
                                o.PoolTableId ==
                                    tableId.Value &&
                                (
                                    o.Status == "Đặt trước" ||
                                    o.Status == "Đang sử dụng" ||
                                    o.Status == "Đang dùng"
                                )
                            )
                            .OrderByDescending(
                                o => o.OrderId
                            )
                            .FirstOrDefaultAsync();
                }
            }

            // =====================================================
            // VIEWBAG
            // =====================================================

            ViewBag.SelectedTable = selectedTable;
            ViewBag.SelectedTableId = tableId;
            ViewBag.CurrentOrder = currentOrder;

            return View(tables);
        }

        // =========================================================
        // START TABLE
        //
        // TRƯỜNG HỢP:
        //
        // 1. Bàn trống
        //    -> tạo Order mới
        //
        // 2. Bàn đặt trước
        //    -> lấy Order đặt trước
        //    -> chuyển thành Đang sử dụng
        //    -> CheckInTime = thời điểm khách nhận bàn
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartTable(
            int tableId,
            int? customerId)
        {
            var table =
                await _context.PoolTables
                    .FirstOrDefaultAsync(
                        t => t.PoolTableId == tableId
                    );

            if (table == null)
                return NotFound();

            // =====================================================
            // 1. BÀN ĐẶT TRƯỚC
            // =====================================================

            var reservedOrder =
                await _context.Orders
                    .FirstOrDefaultAsync(o =>
                        o.PoolTableId == tableId &&
                        o.Status == "Đặt trước"
                    );

            if (reservedOrder != null)
            {
                // Khách tới nhận bàn
                reservedOrder.Status =
                    "Đang sử dụng";

                // Thời gian chơi bắt đầu từ lúc nhận bàn
                reservedOrder.CheckInTime =
                    DateTime.Now;

                reservedOrder.CheckOutTime = null;

                if (customerId.HasValue)
                {
                    reservedOrder.CustomerId =
                        customerId.Value;
                }

                reservedOrder.TableFee = 0;
                reservedOrder.ServiceFee = 0;
                reservedOrder.Discount = 0;
                reservedOrder.FinalAmount = 0;

                table.Status =
                    "Đang sử dụng";

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] =
                    "Đã nhận bàn đặt trước. Bắt đầu tính giờ.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId
                    }
                );
            }

            // =====================================================
            // 2. BÀN KHÔNG PHẢI TRỐNG
            // =====================================================

            if (table.Status != "Trống")
            {
                TempData["ErrorMessage"] =
                    $"Không thể nhận bàn. Trạng thái hiện tại: {table.Status}.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId
                    }
                );
            }

            // =====================================================
            // 3. BÀN TRỐNG -> TẠO ORDER
            // =====================================================

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = tableId,
                StaffId = null,

                CheckInTime =
                    DateTime.Now,

                ReservationTime = null,

                CheckOutTime = null,

                Status =
                    "Đang sử dụng",

                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            _context.Orders.Add(order);

            table.Status =
                "Đang sử dụng";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã nhận bàn. Bắt đầu tính giờ.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    tableId
                }
            );
        }

        // =========================================================
        // RESERVE TABLE
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReserveTable(
            int tableId,
            int? customerId)
        {
            var table =
                await _context.PoolTables
                    .FirstOrDefaultAsync(
                        t => t.PoolTableId == tableId
                    );

            if (table == null)
                return NotFound();

            // Chỉ cho đặt bàn trống
            if (table.Status != "Trống")
            {
                TempData["ErrorMessage"] =
                    $"Không thể đặt trước. Bàn đang ở trạng thái: {table.Status}.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId
                    }
                );
            }

            // =====================================================
            // KHÔNG CHO TẠO 2 RESERVATION CHO CÙNG BÀN
            // =====================================================

            var oldReservation =
                await _context.Orders
                    .FirstOrDefaultAsync(o =>
                        o.PoolTableId == tableId &&
                        o.Status == "Đặt trước"
                    );

            if (oldReservation != null)
            {
                TempData["ErrorMessage"] =
                    "Bàn này đã được đặt trước.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId
                    }
                );
            }

            // =====================================================
            // TẠO ORDER ĐẶT TRƯỚC
            // =====================================================

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = tableId,

                // Thời điểm đặt trước
                ReservationTime =
                    DateTime.Now,

                // Giữ lại theo cấu trúc Order hiện tại
                // nhưng KHÔNG dùng để tính tiền trước khi nhận bàn
                CheckInTime =
                    DateTime.Now,

                CheckOutTime = null,

                Status =
                    "Đặt trước",

                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            _context.Orders.Add(order);

            table.Status =
                "Đặt trước";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã đặt trước bàn thành công.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    tableId
                }
            );
        }

        // =========================================================
        // CANCEL RESERVE
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReserve(
            int tableId)
        {
            var table =
                await _context.PoolTables
                    .FirstOrDefaultAsync(
                        t => t.PoolTableId == tableId
                    );

            if (table == null)
                return NotFound();

            var reservation =
                await _context.Orders
                    .FirstOrDefaultAsync(o =>
                        o.PoolTableId == tableId &&
                        o.Status == "Đặt trước"
                    );

            if (reservation != null)
            {
                _context.Orders.Remove(reservation);
            }

            table.Status =
                "Trống";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã hủy đặt trước thành công.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    tableId
                }
            );
        }

        // =========================================================
        // END TABLE
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndTable(
            int orderId)
        {
            var order =
                await _context.Orders
                    .Include(o => o.PoolTable)
                    .Include(o => o.OrderDetails)
                    .FirstOrDefaultAsync(
                        o => o.OrderId == orderId
                    );

            if (order == null)
                return NotFound();

            // =====================================================
            // ORDER ĐẶT TRƯỚC
            // =====================================================

            if (order.Status == "Đặt trước")
            {
                TempData["ErrorMessage"] =
                    "Bàn chưa được nhận nên chưa thể trả bàn.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId = order.PoolTableId
                    }
                );
            }

            // =====================================================
            // ORDER ĐÃ THANH TOÁN
            // =====================================================

            if (order.Status == "Đã thanh toán")
            {
                TempData["ErrorMessage"] =
                    "Order này đã được thanh toán.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId = order.PoolTableId
                    }
                );
            }

            // =====================================================
            // THỜI GIAN TRẢ BÀN
            // =====================================================

            order.CheckOutTime =
                DateTime.Now;

            order.Status =
                "Đã thanh toán";

            // =====================================================
            // TÍNH TIỀN BÀN
            // =====================================================

            if (order.PoolTable != null)
            {
                var table =
                    order.PoolTable;

                decimal hourlyRate =
                    table.TableType == "VIP"
                        ? 85000m
                        : 65000m;

                var totalMinutes =
                    (decimal)(
                        order.CheckOutTime.Value
                        - order.CheckInTime
                    ).TotalMinutes;

                if (totalMinutes < 0)
                    totalMinutes = 0;

                order.TableFee =
                    Math.Round(
                        totalMinutes
                        * (hourlyRate / 60m),
                        0
                    );

                // Trả bàn
                table.Status =
                    "Trống";
            }

            // =====================================================
            // TÍNH TIỀN DỊCH VỤ
            // =====================================================

            order.ServiceFee =
                await _context.OrderDetails
                    .Where(
                        x =>
                            x.OrderId ==
                            order.OrderId
                    )
                    .SumAsync(
                        x => x.Amount
                    );

            // =====================================================
            // TÍNH TỔNG TIỀN
            // =====================================================

            order.FinalAmount =
                order.TableFee
                + order.ServiceFee
                - order.Discount;

            if (order.FinalAmount < 0)
                order.FinalAmount = 0;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Trả bàn thành công.";

            // Chuyển sang hóa đơn
            return RedirectToAction(
                "Invoice",
                "Orders",
                new
                {
                    orderId
                }
            );
        }

        // =========================================================
        // TRANSFER TABLE
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferTable(
            int orderId,
            int newTableId)
        {
            var order =
                await _context.Orders
                    .Include(o => o.PoolTable)
                    .FirstOrDefaultAsync(
                        o => o.OrderId == orderId
                    );

            if (order == null)
                return NotFound();

            // =====================================================
            // KHÔNG CHUYỂN ORDER ĐẶT TRƯỚC
            // =====================================================

            if (order.Status == "Đặt trước")
            {
                TempData["ErrorMessage"] =
                    "Không thể chuyển bàn khi order đang đặt trước.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId = order.PoolTableId
                    }
                );
            }

            // =====================================================
            // LẤY BÀN MỚI
            // =====================================================

            var newTable =
                await _context.PoolTables
                    .FirstOrDefaultAsync(
                        t => t.PoolTableId == newTableId
                    );

            if (newTable == null)
                return NotFound();

            // =====================================================
            // KIỂM TRA BÀN MỚI
            // =====================================================

            if (newTable.Status != "Trống")
            {
                TempData["ErrorMessage"] =
                    "Bàn mới không trống.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        tableId = order.PoolTableId
                    }
                );
            }

            // =====================================================
            // BÀN CŨ -> TRỐNG
            // =====================================================

            if (order.PoolTable != null)
            {
                order.PoolTable.Status =
                    "Trống";
            }

            // =====================================================
            // ORDER -> BÀN MỚI
            // =====================================================

            order.PoolTableId =
                newTableId;

            // =====================================================
            // BÀN MỚI -> ĐANG SỬ DỤNG
            // =====================================================

            newTable.Status =
                "Đang sử dụng";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Chuyển bàn thành công.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    tableId = newTableId
                }
            );
        }
    }
}