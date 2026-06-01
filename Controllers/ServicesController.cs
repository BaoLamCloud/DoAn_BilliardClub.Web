using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace BilliardClub.Web.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ServicesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Services
        public async Task<IActionResult> Index(string searchString)
        {
            var services = from s in _context.ServiceItems select s;

            if (!string.IsNullOrEmpty(searchString))
            {
                services = services.Where(s => s.ServiceName.Contains(searchString));
            }

            return View(await services.ToListAsync());
        }

        // GET: Services/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Services/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ServiceItem serviceItem, IFormFile? image)
        {
            if (ModelState.IsValid)
            {
                if (image != null && image.Length > 0)
                {
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                    var uploads = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "services");
                    Directory.CreateDirectory(uploads);
                    var filePath = Path.Combine(uploads, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await image.CopyToAsync(stream);
                    }
                    serviceItem.ImageUrl = "/uploads/services/" + fileName;
                }

                _context.Add(serviceItem);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(serviceItem);
        }

        // GET: Services/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var serviceItem = await _context.ServiceItems.FindAsync(id);
            if (serviceItem == null)
            {
                return NotFound();
            }
            return View(serviceItem);
        }

        // POST: Services/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ServiceItem serviceItem, IFormFile? image)
        {
            if (id != serviceItem.ServiceItemId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var existing = await _context.ServiceItems.FindAsync(id);
                if (existing == null) return NotFound();

                existing.ServiceName = serviceItem.ServiceName;
                existing.Price = serviceItem.Price;
                existing.Unit = serviceItem.Unit;
                existing.IsActive = serviceItem.IsActive;
                existing.Description = serviceItem.Description;
                existing.Category = serviceItem.Category;

                if (image != null && image.Length > 0)
                {
                    // delete old file
                    if (!string.IsNullOrEmpty(existing.ImageUrl))
                    {
                        try
                        {
                            var oldPath = Path.Combine(_env.WebRootPath ?? "wwwroot", existing.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }
                        catch { }
                    }

                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                    var uploads = Path.Combine(_env.WebRootPath ?? "wwwroot", "uploads", "services");
                    Directory.CreateDirectory(uploads);
                    var filePath = Path.Combine(uploads, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await image.CopyToAsync(stream);
                    }
                    existing.ImageUrl = "/uploads/services/" + fileName;
                }

                try
                {
                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.ServiceItems.Any(e => e.ServiceItemId == id))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(serviceItem);
        }

        // GET: Services/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var serviceItem = await _context.ServiceItems.FindAsync(id);
            if (serviceItem == null)
            {
                return NotFound();
            }
            return View(serviceItem);
        }

        // POST: Services/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var serviceItem = await _context.ServiceItems.FindAsync(id);
            if (serviceItem != null)
            {
                if (!string.IsNullOrEmpty(serviceItem.ImageUrl))
                {
                    try
                    {
                        var oldPath = Path.Combine(_env.WebRootPath ?? "wwwroot", serviceItem.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                        if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                    }
                    catch { }
                }

                _context.ServiceItems.Remove(serviceItem);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}