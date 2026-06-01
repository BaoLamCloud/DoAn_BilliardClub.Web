using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Microsoft.EntityFrameworkCore;

namespace BilliardClub.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StaffsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public StaffsController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Staffs
        public async Task<IActionResult> Index(string searchString)
        {
            var staffs = from s in _context.Staffs select s;

            if (!string.IsNullOrEmpty(searchString))
            {
                staffs = staffs.Where(s => s.FullName.Contains(searchString) || s.Phone.Contains(searchString));
            }

            return View(await staffs.ToListAsync());
        }

        // GET: Staffs/Create
        public IActionResult Create()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Get(int id)
        {
            var staff = await _context.Staffs.FindAsync(id);
            if (staff == null) return NotFound();
            return Json(new {
                staff.StaffId,
                staff.FullName,
                staff.Phone,
                staff.Position,
                Salary = staff.Salary,
                staff.IsActive,
                staff.ImageUrl
            });
        }

        // POST: Staffs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Staff staff, IFormFile? avatar)
        {
            // Normalize empty numeric form fields to avoid binder errors like "The value \"\" is invalid."
            if (Request.HasFormContentType)
            {
                if (string.IsNullOrWhiteSpace(Request.Form["Salary"]))
                {
                    staff.Salary = 0m;
                    ModelState.Remove("Salary");
                }
                if (string.IsNullOrWhiteSpace(Request.Form["StaffId"]))
                {
                    ModelState.Remove("StaffId");
                }
            }

            if (ModelState.IsValid)
            {
                if (avatar != null && avatar.Length > 0)
                {
                    var uploads = Path.Combine(_env.WebRootPath, "uploads", "staffs");
                    Directory.CreateDirectory(uploads);
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                    var filePath = Path.Combine(uploads, fileName);
                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await avatar.CopyToAsync(stream);
                    }
                    // create resized thumbnail to limit file size and dimensions
                    ResizeImageInPlace(filePath, 400, 400);
                    staff.ImageUrl = $"/uploads/staffs/{fileName}";
                }
                _context.Add(staff);
                await _context.SaveChangesAsync();

                // If AJAX, return newly created staff as JSON
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    var fresh = await _context.Staffs.FindAsync(staff.StaffId);
                    return Json(new { success = true, staff = fresh });
                }

                return RedirectToAction(nameof(Index));
            }
            // If AJAX, return validation errors as JSON so client can display them
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var errors = ModelState.Where(kvp => kvp.Value.Errors.Any())
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray());
                return BadRequest(new { success = false, errors });
            }
            return View(staff);
        }

        // GET: Staffs/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var staff = await _context.Staffs.FindAsync(id);
            if (staff == null)
            {
                return NotFound();
            }
            return View(staff);
        }

        // POST: Staffs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Staff staff, IFormFile? avatar)
        {
            if (id != staff.StaffId)
            {
                return NotFound();
            }

            // Normalize empty numeric form fields to avoid binder errors
            if (Request.HasFormContentType)
            {
                if (string.IsNullOrWhiteSpace(Request.Form["Salary"]))
                {
                    staff.Salary = 0m;
                    ModelState.Remove("Salary");
                }
                if (string.IsNullOrWhiteSpace(Request.Form["StaffId"]))
                {
                    ModelState.Remove("StaffId");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    if (avatar != null && avatar.Length > 0)
                    {
                        // delete old
                        if (!string.IsNullOrEmpty(staff.ImageUrl))
                        {
                            var oldPath = Path.Combine(_env.WebRootPath, staff.ImageUrl.TrimStart('/', '\\'));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }
                        var uploads = Path.Combine(_env.WebRootPath, "uploads", "staffs");
                        Directory.CreateDirectory(uploads);
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(avatar.FileName);
                        var filePath = Path.Combine(uploads, fileName);
                        using (var stream = System.IO.File.Create(filePath))
                        {
                            await avatar.CopyToAsync(stream);
                        }
                        // resize uploaded image
                        ResizeImageInPlace(filePath, 400, 400);
                        staff.ImageUrl = $"/uploads/staffs/{fileName}";
                    }
                    _context.Update(staff);
                    await _context.SaveChangesAsync();

                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        var fresh = await _context.Staffs.FindAsync(staff.StaffId);
                        return Json(new { success = true, staff = fresh });
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Staffs.Any(e => e.StaffId == id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var errors = ModelState.Where(kvp => kvp.Value.Errors.Any())
                    .ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray());
                return BadRequest(new { success = false, errors });
            }
            return View(staff);
        }

        // GET: Staffs/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var staff = await _context.Staffs.FindAsync(id);
            if (staff == null)
            {
                return NotFound();
            }
            return View(staff);
        }

        // POST: Staffs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var staff = await _context.Staffs.FindAsync(id);
            if (staff != null)
            {
                // remove avatar file if exists
                if (!string.IsNullOrEmpty(staff.ImageUrl))
                {
                    var oldPath = Path.Combine(_env.WebRootPath, staff.ImageUrl.TrimStart('/', '\\'));
                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                }
                _context.Staffs.Remove(staff);
                await _context.SaveChangesAsync();
            }
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, id });
            }
            return RedirectToAction(nameof(Index));
        }

        private void ResizeImageInPlace(string filePath, int maxWidth, int maxHeight)
        {
            try
            {
                using var src = Image.FromFile(filePath);
                var ratioX = (double)maxWidth / src.Width;
                var ratioY = (double)maxHeight / src.Height;
                var ratio = Math.Min(ratioX, ratioY);
                var newWidth = (int)(src.Width * ratio);
                var newHeight = (int)(src.Height * ratio);

                using var dest = new Bitmap(newWidth, newHeight);
                dest.SetResolution(src.HorizontalResolution, src.VerticalResolution);
                using var g = Graphics.FromImage(dest);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(src, 0, 0, newWidth, newHeight);

                // overwrite original
                dest.Save(filePath, ImageFormat.Jpeg);
            }
            catch
            {
                // silently ignore resize failures
            }
        }
    }
}