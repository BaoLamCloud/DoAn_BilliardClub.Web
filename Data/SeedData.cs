using BilliardClub.Web.Data;
using BilliardClub.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BilliardClub.Web
{
    public static class SeedData
    {
        public static async Task InitializeAsync(ApplicationDbContext context, IServiceProvider serviceProvider)
        {
            await context.Database.MigrateAsync();

            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // Seed roles
            string[] roles = { "Admin", "Staff", "Customer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Seed admin user
            var adminEmail = "admin@gmail.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Administrator",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin123@");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Seed staff user
            var staffEmail = "staff@gmail.com";
            var staffUser = await userManager.FindByEmailAsync(staffEmail);
            if (staffUser == null)
            {
                staffUser = new ApplicationUser
                {
                    UserName = staffEmail,
                    Email = staffEmail,
                    FullName = "Staff User",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(staffUser, "Staff123@");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(staffUser, "Staff");
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(staffUser, "Staff"))
                {
                    await userManager.AddToRoleAsync(staffUser, "Staff");
                }
            }

            // Seed customer identity users + customer table records
            await SeedCustomerAsync(context, userManager, "a@gmail.com", "Customer A", "Customer123@", "KH001", "0900000001", "HCM", 10);
            await SeedCustomerAsync(context, userManager, "b@gmail.com", "Customer B", "Customer123@", "KH002", "0900000002", "HCM", 20);

            // Seed basic operational data so the app has usable sample records on first run.
            await SeedStaffAsync(context);
            await SeedPoolTablesAsync(context);

            // Seed sample service items with real image URLs
            await SeedServiceItemsAsync(context);
        }

        private static async Task SeedCustomerAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            string email,
            string fullName,
            string password,
            string customerCode,
            string phone,
            string address,
            int points)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, password);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, "Customer");
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(user, "Customer"))
                {
                    await userManager.AddToRoleAsync(user, "Customer");
                }
            }

            var customer = await context.Customers.FirstOrDefaultAsync(x => x.Email == email);
            if (customer == null)
            {
                context.Customers.Add(new Customer
                {
                    CustomerCode = customerCode,
                    FullName = fullName,
                    Phone = phone,
                    Email = email,
                    Address = address,
                    Points = points
                });
            }
            else
            {
                customer.CustomerCode = customerCode;
                customer.FullName = fullName;
                customer.Phone = phone;
                customer.Address = address;
                customer.Points = points;
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedServiceItemsAsync(ApplicationDbContext context)
        {
            var items = new List<ServiceItem>
            {
                new ServiceItem
                {
                    ServiceName = "Bia",
                    Unit = "lon/chai",
                    Price = 20000,
                    Description = "Bia lạnh phục vụ tại bàn",
                    ImageUrl = CreateServiceImageUrl("Bia", "#8b5e3c")
                },
                new ServiceItem
                {
                    ServiceName = "Nước ngọt",
                    Unit = "chai/lon",
                    Price = 15000,
                    Description = "Nước ngọt có gas mát lạnh",
                    ImageUrl = CreateServiceImageUrl("Nước ngọt", "#2563eb")
                },
                new ServiceItem
                {
                    ServiceName = "Coca",
                    Unit = "chai/lon",
                    Price = 15000,
                    Description = "Nước ngọt Coca-Cola chai/lon",
                    ImageUrl = CreateServiceImageUrl("Coca", "#e11d48")
                },
                new ServiceItem
                {
                    ServiceName = "Pepsi",
                    Unit = "chai/lon",
                    Price = 12000,
                    Description = "Nước ngọt Pepsi chai/lon",
                    ImageUrl = CreateServiceImageUrl("Pepsi", "#1d4ed8")
                },
                new ServiceItem
                {
                    ServiceName = "7Up",
                    Unit = "chai/lon",
                    Price = 15000,
                    Description = "Nước ngọt 7Up mát lạnh",
                    ImageUrl = CreateServiceImageUrl("7Up", "#15803d")
                },
                new ServiceItem
                {
                    ServiceName = "Sting",
                    Unit = "chai/lon",
                    Price = 12000,
                    Description = "Nước tăng lực Sting đỏ",
                    ImageUrl = CreateServiceImageUrl("Sting", "#dc2626")
                },
                new ServiceItem
                {
                    ServiceName = "Nước suối",
                    Unit = "chai",
                    Price = 10000,
                    Description = "Nước suối đóng chai",
                    ImageUrl = CreateServiceImageUrl("Nước suối", "#0f766e")
                },
                new ServiceItem
                {
                    ServiceName = "Trà chanh",
                    Unit = "ly",
                    Price = 20000,
                    Description = "Trà chanh tươi mát",
                    ImageUrl = CreateServiceImageUrl("Trà chanh", "#ca8a04")
                },
                new ServiceItem
                {
                    ServiceName = "Bia Tiger",
                    Unit = "lon/chai",
                    Price = 20000,
                    Description = "Bia Tiger lạnh",
                    ImageUrl = CreateServiceImageUrl("Bia Tiger", "#b45309")
                },
                new ServiceItem
                {
                    ServiceName = "Bia Heineken",
                    Unit = "lon/chai",
                    Price = 22000,
                    Description = "Bia Heineken lạnh",
                    ImageUrl = CreateServiceImageUrl("Bia Heineken", "#16a34a")
                }
            };

            var existingItems = await context.ServiceItems.ToListAsync();

            foreach (var item in items)
            {
                var existing = existingItems.FirstOrDefault(x =>
                    string.Equals(x.ServiceName, item.ServiceName, StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                {
                    context.ServiceItems.Add(item);
                    continue;
                }

                existing.Unit = item.Unit;
                existing.Price = item.Price;
                existing.Description = item.Description;
                existing.IsActive = true;

                if (string.IsNullOrWhiteSpace(existing.ImageUrl))
                {
                    existing.ImageUrl = item.ImageUrl;
                }
            }

            foreach (var item in existingItems.Where(x => string.IsNullOrWhiteSpace(x.ImageUrl)))
            {
                item.ImageUrl = CreateServiceImageUrl(item.ServiceName, "#5f846f");
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedPoolTablesAsync(ApplicationDbContext context)
        {
            var existingTables = await context.PoolTables
                .OrderBy(x => x.PoolTableId)
                .ToListAsync();

            var totalTables = Math.Max(existingTables.Count, 12);
            if (totalTables % 2 != 0)
            {
                totalTables += 1;
            }
            var splitPoint = (int)Math.Ceiling(totalTables / 2.0);

            var sampleTables = new List<PoolTable>();

            for (var index = 1; index <= totalTables; index++)
            {
                var isMrSungSide = index <= splitPoint;
                sampleTables.Add(new PoolTable
                {
                    TableName = isMrSungSide ? $"Mr.Sung {index}" : $"Carom 3C {index - splitPoint}",
                    TableType = "VIP",
                    Status = "Trống",
                    HourlyRate = 85000m,
                    Description = isMrSungSide ? "Bàn Mr.Sung" : "Bàn Carom 3C",
                    Note = string.Empty,
                    ImageUrl = CreateServiceImageUrl(isMrSungSide ? $"MS{index}" : $"C3{index - splitPoint}", isMrSungSide ? "#8b5e3c" : "#0f766e")
                });
            }

            var count = Math.Min(existingTables.Count, sampleTables.Count);
            for (var index = 0; index < count; index++)
            {
                var existing = existingTables[index];
                var sample = sampleTables[index];

                existing.TableName = sample.TableName;
                existing.TableType = sample.TableType;
                existing.HourlyRate = sample.HourlyRate;
                existing.Description = sample.Description;
                existing.Note = sample.Note;
                existing.Status = "Trống";
            }

            if (existingTables.Count < sampleTables.Count)
            {
                foreach (var sample in sampleTables.Skip(existingTables.Count))
                {
                    context.PoolTables.Add(sample);
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedStaffAsync(ApplicationDbContext context)
        {
            var sampleStaffs = new List<Staff>
            {
                new Staff
                {
                    FullName = "Nguyễn Văn An",
                    Phone = "0901234567",
                    Position = "Quản lý",
                    Salary = 15000000m,
                    IsActive = true
                },
                new Staff
                {
                    FullName = "Trần Thị Bình",
                    Phone = "0902345678",
                    Position = "Thu ngân",
                    Salary = 10000000m,
                    IsActive = true
                }
            };

            var existingStaffs = await context.Staffs.ToListAsync();

            foreach (var sample in sampleStaffs)
            {
                var existing = existingStaffs.FirstOrDefault(x =>
                    string.Equals(x.FullName, sample.FullName, StringComparison.OrdinalIgnoreCase));

                if (existing == null)
                {
                    context.Staffs.Add(sample);
                    continue;
                }

                existing.Phone = sample.Phone;
                existing.Position = sample.Position;
                existing.Salary = sample.Salary;
                existing.IsActive = true;
            }

            await context.SaveChangesAsync();
        }

        private static string CreateServiceImageUrl(string serviceName, string backgroundColor)
        {
            var label = BuildShortLabel(serviceName);
            var svg = $@"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 400 300'>
  <defs>
    <linearGradient id='g' x1='0%' y1='0%' x2='100%' y2='100%'>
      <stop offset='0%' stop-color='{backgroundColor}' />
      <stop offset='100%' stop-color='#ffffff' stop-opacity='0.18' />
    </linearGradient>
  </defs>
  <rect width='400' height='300' rx='28' fill='url(#g)' />
  <circle cx='325' cy='70' r='42' fill='#ffffff' fill-opacity='0.16' />
  <circle cx='78' cy='230' r='60' fill='#ffffff' fill-opacity='0.11' />
  <text x='200' y='176' text-anchor='middle' font-family='Arial, sans-serif' font-size='86' font-weight='700' fill='#ffffff'>{label}</text>
</svg>";

            return $"data:image/svg+xml;charset=UTF-8,{Uri.EscapeDataString(svg)}";
        }

        private static string BuildShortLabel(string serviceName)
        {
            if (string.IsNullOrWhiteSpace(serviceName))
            {
                return "?";
            }

            var cleaned = serviceName.Trim();
            return cleaned.Length <= 2 ? cleaned.ToUpperInvariant() : cleaned[..2].ToUpperInvariant();
        }
    }
}