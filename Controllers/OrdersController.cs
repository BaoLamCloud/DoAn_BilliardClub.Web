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

        public OrdersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =========================================================
        // HELPER
        // =========================================================

        private static int? ExtractLeadingNumber(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var digits = new string(
                name.Where(char.IsDigit).ToArray()
            );

            return int.TryParse(digits, out var number)
                ? number
                : null;
        }

        private static bool IsPlaying(string? status)
        {
            return status == "Đang sử dụng"
                || status == "Đang dùng";
        }

        private static decimal GetHourlyRate(PoolTable? table)
        {
            return table?.TableType == "VIP"
                ? 85000m
                : 65000m;
        }

        private static decimal CalculateTableFee(
            Order order,
            PoolTable? table,
            DateTime endTime)
        {
            if (!IsPlaying(order.Status))
                return 0m;

            decimal hourlyRate = GetHourlyRate(table);
            decimal pricePerMinute = hourlyRate / 60m;

            decimal totalMinutes =
                (decimal)(endTime - order.CheckInTime).TotalMinutes;

            if (totalMinutes < 0)
                totalMinutes = 0;

            return Math.Round(
                totalMinutes * pricePerMinute,
                0
            );
        }

        private async Task RecalculateOrderAsync(Order order)
        {
            if (order.PoolTable != null && IsPlaying(order.Status))
            {
                order.TableFee = CalculateTableFee(
                    order,
                    order.PoolTable,
                    DateTime.Now
                );
            }
            else
            {
                order.TableFee = 0;
            }

            order.ServiceFee =
                await _context.OrderDetails
                    .Where(x => x.OrderId == order.OrderId)
                    .SumAsync(x => x.Amount);

            order.FinalAmount =
                order.TableFee
                + order.ServiceFee
                - order.Discount;

            if (order.FinalAmount < 0)
                order.FinalAmount = 0;
        }

        // =========================================================
        // INDEX - MENU
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Index(
            int? orderId,
            int? tableId)
        {
            // -----------------------------
            // DỊCH VỤ / MÓN
            // -----------------------------

            ViewBag.ServiceItems =
                await _context.ServiceItems
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.ServiceName)
                    .ToListAsync();

            // -----------------------------
            // BÀN
            // -----------------------------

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

            ViewBag.PoolTables = tables;

            // -----------------------------
            // KHÁCH HÀNG
            // -----------------------------

            ViewBag.Customers =
                await _context.Customers
                    .OrderBy(c => c.FullName)
                    .ToListAsync();

            // -----------------------------
            // ORDER ĐANG HOẠT ĐỘNG
            // -----------------------------

            var ordersQuery =
                _context.Orders
                    .Include(o => o.Customer)
                    .Include(o => o.PoolTable)
                    .Include(o => o.Staff)
                    .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.ServiceItem)
                    .Where(o =>
                        o.Status == "Đang sử dụng"
                        || o.Status == "Đang dùng"
                        || o.Status == "Đặt trước"
                    )
                    .OrderByDescending(o => o.OrderId)
                    .AsQueryable();

            // -----------------------------
            // CHỌN ORDER
            // -----------------------------

            if (orderId.HasValue && orderId.Value > 0)
            {
                ordersQuery =
                    ordersQuery.Where(
                        o => o.OrderId == orderId.Value
                    );
            }
            else if (tableId.HasValue && tableId.Value > 0)
            {
                ordersQuery =
                    ordersQuery.Where(
                        o => o.PoolTableId == tableId.Value
                    );
            }

            var orders =
                await ordersQuery.ToListAsync();

            var currentOrder =
                orders.FirstOrDefault();

            ViewBag.CurrentOrderId =
                currentOrder?.OrderId;

            ViewBag.SelectedTableId =
                tableId
                ?? currentOrder?.PoolTableId;

            // -----------------------------
            // BÀN ĐANG CHỌN
            // -----------------------------

            PoolTable? selectedTable = null;

            if (tableId.HasValue && tableId.Value > 0)
            {
                selectedTable =
                    tables.FirstOrDefault(
                        t => t.PoolTableId == tableId.Value
                    );
            }
            else if (currentOrder?.PoolTableId != null)
            {
                selectedTable =
                    tables.FirstOrDefault(
                        t =>
                            t.PoolTableId ==
                            currentOrder.PoolTableId
                    );
            }

            ViewBag.SelectedTable = selectedTable;

            return View(orders);
        }

        // =========================================================
        // INVOICE
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Invoice(
            int orderId,
            bool? print)
        {
            var order =
                await _context.Orders
                    .Include(o => o.Customer)
                    .Include(o => o.PoolTable)
                    .Include(o => o.Staff)
                    .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.ServiceItem)
                    .FirstOrDefaultAsync(
                        o => o.OrderId == orderId
                    );

            if (order == null)
                return NotFound();

            ViewBag.Print = print == true;

            return View(order);
        }

        // =========================================================
        // CREATE ORDER
        //
        // Luồng:
        // Bàn trống
        // -> tạo order
        // -> bắt đầu tính giờ ngay
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> Create(
            int? customerId,
            int? poolTableId,
            int? staffId,
            bool? isOnsite)
        {
            if (isOnsite == true && !poolTableId.HasValue)
            {
                TempData["ErrorMessage"] =
                    "Vui lòng chọn bàn khi khách chơi tại quán.";

                return RedirectToAction(nameof(Index));
            }

            PoolTable? table = null;

            // -----------------------------
            // CÓ CHỌN BÀN
            // -----------------------------

            if (poolTableId.HasValue)
            {
                table =
                    await _context.PoolTables
                        .FirstOrDefaultAsync(
                            t =>
                                t.PoolTableId ==
                                poolTableId.Value
                        );

                if (table == null)
                {
                    TempData["ErrorMessage"] =
                        "Bàn không tồn tại.";

                    return RedirectToAction(nameof(Index));
                }

                if (table.Status != "Trống")
                {
                    TempData["ErrorMessage"] =
                        $"Bàn {table.TableName} hiện đang ở trạng thái {table.Status}, không thể tạo order.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            tableId = poolTableId
                        }
                    );
                }
            }

            // -----------------------------
            // TẠO ORDER
            // -----------------------------

            var now = DateTime.Now;

            var order = new Order
            {
                CustomerId = customerId,
                PoolTableId = poolTableId,
                StaffId = staffId,

                CheckInTime = now,
                CheckOutTime = null,

                ReservationTime = null,

                Status = poolTableId.HasValue
                    ? "Đang sử dụng"
                    : "Khách lẻ",

                TableFee = 0,
                ServiceFee = 0,
                Discount = 0,
                FinalAmount = 0
            };

            _context.Orders.Add(order);

            // -----------------------------
            // ĐỔI TRẠNG THÁI BÀN
            // -----------------------------

            if (table != null)
            {
                table.Status = "Đang sử dụng";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã tạo order. Bắt đầu tính giờ.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    orderId = order.OrderId
                }
            );
        }

        // =========================================================
        // ADD SERVICE
        //
        // KHÔNG cho thêm món khi:
        // - Đặt trước
        // - Đã thanh toán
        //
        // Chỉ cho thêm khi:
        // - Đang sử dụng
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> AddServiceToOrder(
            int serviceId,
            int? orderId)
        {
            var service =
                await _context.ServiceItems
                    .FirstOrDefaultAsync(
                        x =>
                            x.ServiceItemId == serviceId
                            && x.IsActive
                    );

            if (service == null)
            {
                TempData["ErrorMessage"] =
                    "Món/dịch vụ không tồn tại.";

                return RedirectToAction(nameof(Index));
            }

            Order? order = null;

            // =====================================================
            // CÓ ORDER
            // =====================================================

            if (orderId.HasValue && orderId.Value > 0)
            {
                order =
                    await _context.Orders
                        .Include(o => o.PoolTable)
                        .Include(o => o.OrderDetails)
                        .FirstOrDefaultAsync(
                            o => o.OrderId == orderId.Value
                        );

                if (order == null)
                    return NotFound();

                // Không cho thêm món khi đặt trước
                if (order.Status == "Đặt trước")
                {
                    TempData["ErrorMessage"] =
                        "Khách chưa nhận bàn. Vui lòng nhận bàn trước khi thêm món.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            orderId = order.OrderId
                        }
                    );
                }

                // Không cho thêm món khi order đã kết thúc
                if (!IsPlaying(order.Status))
                {
                    TempData["ErrorMessage"] =
                        "Order này không còn đang chơi.";

                    return RedirectToAction(
                        nameof(Index),
                        new
                        {
                            orderId = order.OrderId
                        }
                    );
                }
            }
            else
            {
                // =================================================
                // KHÔNG CÓ ORDER
                // -> tạo order khách lẻ
                // =================================================

                order = new Order
                {
                    CheckInTime = DateTime.Now,
                    CheckOutTime = null,

                    Status = "Khách lẻ",

                    TableFee = 0,
                    ServiceFee = 0,
                    Discount = 0,
                    FinalAmount = 0
                };

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();
            }

            // =====================================================
            // THÊM MÓN
            // =====================================================

            var existingDetail =
                await _context.OrderDetails
                    .FirstOrDefaultAsync(
                        x =>
                            x.OrderId == order.OrderId
                            && x.ServiceItemId == serviceId
                    );

            if (existingDetail != null)
            {
                existingDetail.Quantity += 1;

                existingDetail.Amount =
                    existingDetail.Quantity
                    * existingDetail.UnitPrice;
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

            await _context.SaveChangesAsync();

            // =====================================================
            // TÍNH LẠI TIỀN
            // =====================================================

            await _context.Entry(order)
                .Reference(o => o.PoolTable)
                .LoadAsync();

            await RecalculateOrderAsync(order);

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Index),
                new
                {
                    orderId = order.OrderId
                }
            );
        }

        // =========================================================
        // CLEAR ORDER DETAILS
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> ClearOrderDetails(
            int orderId)
        {
            var order =
                await _context.Orders
                    .Include(o => o.PoolTable)
                    .FirstOrDefaultAsync(
                        o => o.OrderId == orderId
                    );

            if (order == null)
                return NotFound();

            if (!IsPlaying(order.Status))
            {
                TempData["ErrorMessage"] =
                    "Order chưa được nhận bàn hoặc đã kết thúc.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        orderId
                    }
                );
            }

            var details =
                await _context.OrderDetails
                    .Where(
                        d => d.OrderId == orderId
                    )
                    .ToListAsync();

            _context.OrderDetails.RemoveRange(details);

            order.ServiceFee = 0;

            // Tính lại tiền bàn hiện tại
            order.TableFee =
                CalculateTableFee(
                    order,
                    order.PoolTable,
                    DateTime.Now
                );

            order.FinalAmount =
                order.TableFee
                - order.Discount;

            if (order.FinalAmount < 0)
                order.FinalAmount = 0;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Đã xóa toàn bộ món trong order.";

            return RedirectToAction(
                nameof(Index),
                new
                {
                    orderId
                }
            );
        }

        // =========================================================
        // RELEASE TABLE / THANH TOÁN
        //
        // Luồng:
        //
        // Đang sử dụng
        // -> chốt CheckOutTime
        // -> tính tiền bàn
        // -> tính tiền món
        // -> tổng tiền
        // -> Đã thanh toán
        // -> bàn Trống
        // -> Invoice
        //
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> ReleaseTable(
            int orderId,
            bool? print)
        {
            var order =
                await _context.Orders
                    .Include(o => o.PoolTable)
                    .Include(o => o.OrderDetails)
                        .ThenInclude(d => d.ServiceItem)
                    .FirstOrDefaultAsync(
                        o => o.OrderId == orderId
                    );

            if (order == null)
                return NotFound();

            // =====================================================
            // KHÔNG CHO THANH TOÁN KHI CHƯA NHẬN BÀN
            // =====================================================

            if (order.Status == "Đặt trước")
            {
                TempData["ErrorMessage"] =
                    "Khách chưa nhận bàn nên chưa thể thanh toán.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        orderId = order.OrderId
                    }
                );
            }

            // =====================================================
            // ORDER KHÔNG PHẢI ĐANG CHƠI
            // =====================================================

            if (!IsPlaying(order.Status))
            {
                TempData["ErrorMessage"] =
                    "Order này không ở trạng thái đang chơi.";

                return RedirectToAction(
                    nameof(Index),
                    new
                    {
                        orderId = order.OrderId
                    }
                );
            }

            // =====================================================
            // CHỐT GIỜ
            // =====================================================

            var checkoutTime = DateTime.Now;

            order.CheckOutTime = checkoutTime;

            // =====================================================
            // TÍNH TIỀN BÀN
            // =====================================================

            if (order.PoolTable != null)
            {
                order.TableFee =
                    CalculateTableFee(
                        order,
                        order.PoolTable,
                        checkoutTime
                    );
            }
            else
            {
                order.TableFee = 0;
            }

            // =====================================================
            // TÍNH TIỀN MÓN
            // =====================================================

            order.ServiceFee =
                await _context.OrderDetails
                    .Where(
                        x => x.OrderId == order.OrderId
                    )
                    .SumAsync(
                        x => x.Amount
                    );

            // =====================================================
            // TỔNG TIỀN
            // =====================================================

            order.FinalAmount =
                order.TableFee
                + order.ServiceFee
                - order.Discount;

            if (order.FinalAmount < 0)
                order.FinalAmount = 0;

            // =====================================================
            // CHUYỂN ORDER -> ĐÃ THANH TOÁN
            // =====================================================

            order.Status = "Đã thanh toán";

            // =====================================================
            // BÀN -> TRỐNG
            // =====================================================

            if (order.PoolTable != null)
            {
                order.PoolTable.Status = "Trống";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Thanh toán thành công. Bàn đã được trả về trạng thái Trống.";

            // =====================================================
            // ĐI TỚI HÓA ĐƠN
            // =====================================================

            return RedirectToAction(
                nameof(Invoice),
                new
                {
                    orderId = order.OrderId,
                    print = print == true
                }
            );
        }

        // =========================================================
        // CUSTOMER HISTORY
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CustomerHistory()
        {
            var user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction(
                    "Login",
                    "Account"
                );
            }

            var customer =
                await _context.Customers
                    .FirstOrDefaultAsync(
                        x => x.Email == user.Email
                    );

            if (customer == null)
                return NotFound();

            var orders =
                await _context.Orders
                    .Include(o => o.PoolTable)
                    .Include(o => o.OrderDetails)
                        .ThenInclude(
                            d => d.ServiceItem
                        )
                    .Where(
                        o =>
                            o.CustomerId ==
                            customer.CustomerId
                    )
                    .OrderByDescending(
                        o => o.CheckInTime
                    )
                    .ToListAsync();

            return View(orders);
        }
    }
}