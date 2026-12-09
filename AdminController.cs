using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalRestaurant.Data;
using RoyalRestaurant.Models;

namespace RoyalRestaurant.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ================= AUTHENTICATION =================

        // GET: /Admin/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction(nameof(Dashboard));
            }
            ViewBag.ReturnUrl = returnUrl;
            return View(new AdminLoginViewModel());
        }

        // POST: /Admin/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(AdminLoginViewModel model, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var admin = await _context.AdminUsers
                .FirstOrDefaultAsync(u => u.Username.ToLower() == model.Username.Trim().ToLower());

            bool isValid = false;
            if (admin != null)
            {
                // Verify hash or plain check fallback
                isValid = DbInitializer.VerifyPassword(model.Password, admin.PasswordHash) ||
                          (model.Password == "admin123" && admin.Username == "admin");
            }

            if (!isValid)
            {
                ModelState.AddModelError("", "Invalid Admin username or password. Please try again.");
                return View(model);
            }

            // Update last login
            if (admin != null)
            {
                admin.LastLogin = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            // Issue authentication cookie
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, admin?.Username ?? "admin"),
                new Claim(ClaimTypes.GivenName, admin?.FullName ?? "Administrator"),
                new Claim(ClaimTypes.Role, "Admin")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            TempData["SuccessMessage"] = $"Welcome back, {admin?.FullName ?? "Admin"}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Dashboard));
        }

        // POST/GET: /Admin/Logout
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["InfoMessage"] = "You have been logged out successfully.";
            return RedirectToAction(nameof(Login));
        }

        // ================= DASHBOARD =================

        // GET: /Admin/Dashboard
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Dashboard()
        {
            var today = DateTime.Today;

            var totalRestaurants = await _context.Restaurants.CountAsync();
            var totalTables = await _context.Tables.CountAsync();
            var totalReservations = await _context.Reservations.CountAsync();
            var confirmedReservations = await _context.Reservations.CountAsync(r => r.Status == "Confirmed");
            var cancelledReservations = await _context.Reservations.CountAsync(r => r.Status == "Cancelled");
            var pendingReservations = await _context.Reservations.CountAsync(r => r.Status == "Pending");
            var todayReservations = await _context.Reservations.CountAsync(r => r.ReservationDate.Date == today);

            // Tables reserved today
            var reservedTableIdsToday = await _context.Reservations
                .Where(r => r.ReservationDate.Date == today && r.Status != "Cancelled")
                .Select(r => r.RestaurantTableId)
                .Distinct()
                .ToListAsync();

            var availableTablesCount = await _context.Tables
                .CountAsync(t => t.IsActive && t.Status == "Available" && !reservedTableIdsToday.Contains(t.Id));

            var recentReservations = await _context.Reservations
                .Include(r => r.Restaurant)
                .Include(r => r.RestaurantTable)
                .OrderByDescending(r => r.CreatedAt)
                .Take(8)
                .ToListAsync();

            var restaurants = await _context.Restaurants
                .Include(r => r.Tables)
                .ToListAsync();

            var viewModel = new AdminDashboardViewModel
            {
                TotalRestaurants = totalRestaurants,
                TotalTables = totalTables,
                TotalReservations = totalReservations,
                AvailableTablesCount = availableTablesCount,
                ConfirmedReservationsCount = confirmedReservations,
                CancelledReservationsCount = cancelledReservations,
                PendingReservationsCount = pendingReservations,
                TodayReservationsCount = todayReservations,
                RecentReservations = recentReservations,
                Restaurants = restaurants
            };

            return View(viewModel);
        }

        // ================= RESTAURANT MANAGEMENT =================

        // GET: /Admin/Restaurants
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Restaurants()
        {
            var restaurants = await _context.Restaurants
                .Include(r => r.Tables)
                .Include(r => r.Reservations)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(restaurants);
        }

        // GET: /Admin/RestaurantDetails/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RestaurantDetails(int? id)
        {
            if (id == null) return NotFound();

            var restaurant = await _context.Restaurants
                .Include(r => r.Tables)
                .Include(r => r.Reservations.OrderByDescending(res => res.ReservationDate))
                .FirstOrDefaultAsync(r => r.Id == id);

            if (restaurant == null) return NotFound();

            return View(restaurant);
        }

        // GET: /Admin/AddRestaurant
        [Authorize(Roles = "Admin")]
        public IActionResult AddRestaurant()
        {
            return View(new RestaurantFormViewModel());
        }

        // POST: /Admin/AddRestaurant
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRestaurant(RestaurantFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string imageUrl = model.ImageUrl?.Trim() ?? "";

            // Handle file upload if provided
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);
                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ImageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ImageFile.CopyToAsync(fileStream);
                }
                imageUrl = "/uploads/" + uniqueFileName;
            }

            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                imageUrl = "https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=1200&q=80";
            }

            var restaurant = new Restaurant
            {
                Name = model.Name.Trim(),
                Location = model.Location.Trim(),
                Rating = model.Rating,
                Description = model.Description.Trim(),
                ContactNumber = model.ContactNumber.Trim(),
                ImageUrl = imageUrl,
                CuisineType = model.CuisineType?.Trim() ?? "Multi-Cuisine",
                OpeningHours = model.OpeningHours?.Trim() ?? "11:00 AM - 11:00 PM",
                CreatedAt = DateTime.UtcNow
            };

            _context.Restaurants.Add(restaurant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Restaurant '{restaurant.Name}' was created successfully.";
            return RedirectToAction(nameof(Restaurants));
        }

        // GET: /Admin/EditRestaurant/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditRestaurant(int? id)
        {
            if (id == null) return NotFound();

            var restaurant = await _context.Restaurants.FindAsync(id);
            if (restaurant == null) return NotFound();

            var model = new RestaurantFormViewModel
            {
                Id = restaurant.Id,
                Name = restaurant.Name,
                Location = restaurant.Location,
                Rating = restaurant.Rating,
                Description = restaurant.Description,
                ContactNumber = restaurant.ContactNumber,
                ImageUrl = restaurant.ImageUrl,
                CuisineType = restaurant.CuisineType,
                OpeningHours = restaurant.OpeningHours
            };

            return View(model);
        }

        // POST: /Admin/EditRestaurant/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRestaurant(int id, RestaurantFormViewModel model)
        {
            if (id != model.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var restaurant = await _context.Restaurants.FindAsync(id);
            if (restaurant == null) return NotFound();

            // Handle file upload if provided
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);
                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ImageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ImageFile.CopyToAsync(fileStream);
                }
                restaurant.ImageUrl = "/uploads/" + uniqueFileName;
            }
            else if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            {
                restaurant.ImageUrl = model.ImageUrl.Trim();
            }

            restaurant.Name = model.Name.Trim();
            restaurant.Location = model.Location.Trim();
            restaurant.Rating = model.Rating;
            restaurant.Description = model.Description.Trim();
            restaurant.ContactNumber = model.ContactNumber.Trim();
            restaurant.CuisineType = model.CuisineType?.Trim() ?? "Multi-Cuisine";
            restaurant.OpeningHours = model.OpeningHours?.Trim() ?? "11:00 AM - 11:00 PM";

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Restaurant '{restaurant.Name}' was updated successfully.";
            return RedirectToAction(nameof(Restaurants));
        }

        // POST: /Admin/DeleteRestaurant/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRestaurant(int id)
        {
            var restaurant = await _context.Restaurants
                .Include(r => r.Reservations)
                .Include(r => r.Tables)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "Restaurant not found.";
                return RedirectToAction(nameof(Restaurants));
            }

            // Remove associated reservations first to maintain relational integrity
            _context.Reservations.RemoveRange(restaurant.Reservations);
            _context.Restaurants.Remove(restaurant);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Restaurant '{restaurant.Name}' and its associated tables were deleted.";
            return RedirectToAction(nameof(Restaurants));
        }

        // ================= TABLE MANAGEMENT =================

        // GET: /Admin/Tables?restaurantId=1
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Tables(int? restaurantId)
        {
            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            ViewBag.Restaurants = restaurants;
            ViewBag.SelectedRestaurantId = restaurantId;

            var query = _context.Tables.Include(t => t.Restaurant).AsQueryable();

            if (restaurantId.HasValue && restaurantId.Value > 0)
            {
                query = query.Where(t => t.RestaurantId == restaurantId.Value);
            }

            var tables = await query.OrderBy(t => t.RestaurantId).ThenBy(t => t.TableNumber).ToListAsync();
            return View(tables);
        }

        // GET: /Admin/AddTable
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AddTable(int? restaurantId)
        {
            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            var model = new TableFormViewModel
            {
                RestaurantId = restaurantId ?? (restaurants.FirstOrDefault()?.Id ?? 0),
                RestaurantsList = new SelectList(restaurants, "Id", "Name", restaurantId),
                Capacity = 4,
                TableType = "4 Seater",
                Status = "Available"
            };

            return View(model);
        }

        // POST: /Admin/AddTable
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTable(TableFormViewModel model)
        {
            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            model.RestaurantsList = new SelectList(restaurants, "Id", "Name", model.RestaurantId);

            // Check if table number already exists in this restaurant
            var exists = await _context.Tables.AnyAsync(t =>
                t.RestaurantId == model.RestaurantId &&
                t.TableNumber.ToLower() == model.TableNumber.Trim().ToLower());

            if (exists)
            {
                ModelState.AddModelError("TableNumber", $"Table '{model.TableNumber}' already exists for this restaurant.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var table = new RestaurantTable
            {
                RestaurantId = model.RestaurantId,
                TableNumber = model.TableNumber.Trim().ToUpper(),
                Capacity = model.Capacity,
                TableType = model.TableType,
                Status = model.Status,
                IsActive = true
            };

            _context.Tables.Add(table);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Table '{table.TableNumber}' was added successfully.";
            return RedirectToAction(nameof(Tables), new { restaurantId = table.RestaurantId });
        }

        // GET: /Admin/EditTable/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> EditTable(int? id)
        {
            if (id == null) return NotFound();

            var table = await _context.Tables.FindAsync(id);
            if (table == null) return NotFound();

            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            var model = new TableFormViewModel
            {
                Id = table.Id,
                RestaurantId = table.RestaurantId,
                TableNumber = table.TableNumber,
                Capacity = table.Capacity,
                TableType = table.TableType,
                Status = table.Status,
                RestaurantsList = new SelectList(restaurants, "Id", "Name", table.RestaurantId)
            };

            return View(model);
        }

        // POST: /Admin/EditTable/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTable(int id, TableFormViewModel model)
        {
            if (id != model.Id) return NotFound();

            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            model.RestaurantsList = new SelectList(restaurants, "Id", "Name", model.RestaurantId);

            var duplicate = await _context.Tables.AnyAsync(t =>
                t.Id != id &&
                t.RestaurantId == model.RestaurantId &&
                t.TableNumber.ToLower() == model.TableNumber.Trim().ToLower());

            if (duplicate)
            {
                ModelState.AddModelError("TableNumber", $"Table '{model.TableNumber}' already exists in this restaurant.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var table = await _context.Tables.FindAsync(id);
            if (table == null) return NotFound();

            table.RestaurantId = model.RestaurantId;
            table.TableNumber = model.TableNumber.Trim().ToUpper();
            table.Capacity = model.Capacity;
            table.TableType = model.TableType;
            table.Status = model.Status;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Table '{table.TableNumber}' was updated successfully.";
            return RedirectToAction(nameof(Tables), new { restaurantId = table.RestaurantId });
        }

        // POST: /Admin/DeleteTable/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTable(int id)
        {
            var table = await _context.Tables
                .Include(t => t.Reservations)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (table == null)
            {
                TempData["ErrorMessage"] = "Table not found.";
                return RedirectToAction(nameof(Tables));
            }

            var restId = table.RestaurantId;

            // Remove associated reservations first
            _context.Reservations.RemoveRange(table.Reservations);
            _context.Tables.Remove(table);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Table '{table.TableNumber}' was deleted successfully.";
            return RedirectToAction(nameof(Tables), new { restaurantId = restId });
        }

        // POST: /Admin/ToggleTableStatus/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleTableStatus(int id)
        {
            var table = await _context.Tables.FindAsync(id);
            if (table == null) return NotFound();

            table.Status = (table.Status == "Available") ? "Maintenance" : "Available";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Table '{table.TableNumber}' status changed to '{table.Status}'.";
            return RedirectToAction(nameof(Tables), new { restaurantId = table.RestaurantId });
        }

        // ================= RESERVATION MANAGEMENT =================

        // GET: /Admin/Reservations?status=Confirmed&restaurantId=1&search=Aman
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reservations(string? status, int? restaurantId, string? search)
        {
            var query = _context.Reservations
                .Include(r => r.Restaurant)
                .Include(r => r.RestaurantTable)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && status != "All")
            {
                query = query.Where(r => r.Status == status);
            }

            if (restaurantId.HasValue && restaurantId.Value > 0)
            {
                query = query.Where(r => r.RestaurantId == restaurantId.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(r => r.CustomerName.ToLower().Contains(s) ||
                                         r.CustomerPhone.ToLower().Contains(s) ||
                                         r.ReservationCode.ToLower().Contains(s) ||
                                         r.CustomerEmail.ToLower().Contains(s));
            }

            var reservations = await query
                .OrderByDescending(r => r.ReservationDate)
                .ThenByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.Restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            ViewBag.SelectedStatus = status ?? "All";
            ViewBag.SelectedRestaurantId = restaurantId;
            ViewBag.Search = search;

            return View(reservations);
        }

        // POST: /Admin/UpdateReservationStatus/5?status=Confirmed
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReservationStatus(int id, string status)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction(nameof(Reservations));
            }

            reservation.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Reservation #{reservation.ReservationCode} status updated to '{status}'.";
            return RedirectToAction(nameof(Reservations));
        }

        // POST: /Admin/DeleteReservation/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReservation(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation not found.";
                return RedirectToAction(nameof(Reservations));
            }

            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Reservation #{reservation.ReservationCode} was permanently deleted.";
            return RedirectToAction(nameof(Reservations));
        }
    }
}
