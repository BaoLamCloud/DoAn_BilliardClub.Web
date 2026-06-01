using BilliardClub.Web.Data;
using BilliardClub.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace BilliardClub.Web.Controllers
{
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Reports/Revenue
        public async Task<IActionResult> Revenue()
        {
            var paidOrders = await _context.Orders
                .Where(o => o.Status == "Đã thanh toán")
                .ToListAsync();

            var vm = new RevenueViewModel
            {
                TotalOrders = paidOrders.Count,
                TotalTableFee = paidOrders.Sum(o => o.TableFee),
                TotalServiceFee = paidOrders.Sum(o => o.ServiceFee),
                TotalRevenue = paidOrders.Sum(o => o.FinalAmount)
            };

            return View(vm);
        }

        // GET: Reports/GetRevenueData
        [HttpGet]
        public async Task<JsonResult> GetRevenueData(string period = "month", int? year = null, int? month = null)
        {
            var paidOrders = await _context.Orders
                .Where(o => o.Status == "Đã thanh toán" && o.CheckOutTime != null)
                .ToListAsync();

            var now = DateTime.Now;
            year ??= now.Year;

            if (period == "day")
            {
                var m = month ?? now.Month;
                var days = DateTime.DaysInMonth(year.Value, m);
                var labels = Enumerable.Range(1, days).Select(d => d.ToString()).ToArray();
                var data = new decimal[days];
                for (int d = 1; d <= days; d++)
                {
                    data[d - 1] = paidOrders
                        .Where(o => o.CheckOutTime.HasValue && o.CheckOutTime.Value.Year == year && o.CheckOutTime.Value.Month == m && o.CheckOutTime.Value.Day == d)
                        .Sum(o => o.FinalAmount);
                }
                return Json(new { labels, data });
            }

            if (period == "month")
            {
                var labels = CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedMonthNames.Take(12).ToArray();
                var data = new decimal[12];
                for (int m = 1; m <= 12; m++)
                {
                    data[m - 1] = paidOrders
                        .Where(o => o.CheckOutTime.HasValue && o.CheckOutTime.Value.Year == year && o.CheckOutTime.Value.Month == m)
                        .Sum(o => o.FinalAmount);
                }
                return Json(new { labels, data });
            }

            // year
            var currentYear = now.Year;
            var startYear = (year ?? currentYear) - 4; // last 5 years
            var years = Enumerable.Range(startYear, 5).ToArray();
            var labelsY = years.Select(y => y.ToString()).ToArray();
            var dataY = years.Select(y => paidOrders.Where(o => o.CheckOutTime.HasValue && o.CheckOutTime.Value.Year == y).Sum(o => o.FinalAmount)).ToArray();
            return Json(new { labels = labelsY, data = dataY });
        }
    }
}