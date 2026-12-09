using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyalRestaurant.Data;
using RoyalRestaurant.Models;

namespace RoyalRestaurant.Controllers
{
    public class ReservationController : Controller
    {
        private readonly AppDbContext _context;

        public ReservationController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Reservation/Book?restaurantId=1&tableId=2
        public async Task<IActionResult> Book(int? restaurantId, int? tableId)
        {
            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            
            int selectedRestaurantId = restaurantId ?? (restaurants.FirstOrDefault()?.Id ?? 0);

            var tables = await _context.Tables
                .Where(t => t.RestaurantId == selectedRestaurantId && t.IsActive)
                .OrderBy(t => t.Capacity)
                .ThenBy(t => t.TableNumber)
                .ToListAsync();

            var viewModel = new ReservationFormViewModel
            {
                RestaurantId = selectedRestaurantId,
                RestaurantTableId = tableId ?? (tables.FirstOrDefault()?.Id ?? 0),
                ReservationDate = DateTime.Today,
                ReservationTime = "19:30",
                GuestCount = 2,
                RestaurantsList = new SelectList(restaurants, "Id", "Name", selectedRestaurantId),
                TablesList = new SelectList(tables.Select(t => new { 
                    Id = t.Id, 
                    Text = $"{t.TableNumber} ({t.TableType} - Max {t.Capacity} Guests)" 
                }), "Id", "Text", tableId)
            };

            return View(viewModel);
        }

        // POST: /Reservation/Book
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(ReservationFormViewModel model)
        {
            // Reload select lists in case of model error
            var restaurants = await _context.Restaurants.OrderBy(r => r.Name).ToListAsync();
            var tables = await _context.Tables
                .Where(t => t.RestaurantId == model.RestaurantId && t.IsActive)
                .OrderBy(t => t.Capacity)
                .ThenBy(t => t.TableNumber)
                .ToListAsync();

            model.RestaurantsList = new SelectList(restaurants, "Id", "Name", model.RestaurantId);
            model.TablesList = new SelectList(tables.Select(t => new { 
                Id = t.Id, 
                Text = $"{t.TableNumber} ({t.TableType} - Max {t.Capacity} Guests)" 
            }), "Id", "Text", model.RestaurantTableId);

            // Date validation: Cannot book for past dates
            if (model.ReservationDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("ReservationDate", "Reservation date cannot be in the past.");
            }

            // Check if selected table belongs to the selected restaurant
            var selectedTable = await _context.Tables
                .Include(t => t.Restaurant)
                .FirstOrDefaultAsync(t => t.Id == model.RestaurantTableId && t.RestaurantId == model.RestaurantId);

            if (selectedTable == null)
            {
                ModelState.AddModelError("RestaurantTableId", "The selected table does not belong to this restaurant or is invalid.");
            }
            else
            {
                // Check table capacity vs guest count
                if (selectedTable.Capacity < model.GuestCount)
                {
                    ModelState.AddModelError("GuestCount", $"Selected table {selectedTable.TableNumber} can only accommodate up to {selectedTable.Capacity} guests. Please select a larger table or reduce guest count.");
                }

                // Check double booking!
                // Prevent booking an already reserved table for the same date and time
                var isDoubleBooked = await _context.Reservations.AnyAsync(r =>
                    r.RestaurantTableId == model.RestaurantTableId &&
                    r.ReservationDate.Date == model.ReservationDate.Date &&
                    r.ReservationTime == model.ReservationTime &&
                    r.Status != "Cancelled");

                if (isDoubleBooked)
                {
                    ModelState.AddModelError("", $"Table {selectedTable.TableNumber} is already reserved for {model.ReservationDate:dd-MMM-yyyy} at {model.ReservationTime}. Please select a different time or table.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Generate clean unique reservation reference code
            var randomCode = RandomNumberGenerator.GetInt32(1000, 9999);
            var reservationCode = $"RR-{model.ReservationDate:yyyyMM}-{randomCode}";

            // Ensure unique code in DB
            while (await _context.Reservations.AnyAsync(r => r.ReservationCode == reservationCode))
            {
                randomCode = RandomNumberGenerator.GetInt32(1000, 9999);
                reservationCode = $"RR-{model.ReservationDate:yyyyMM}-{randomCode}";
            }

            var reservation = new Reservation
            {
                ReservationCode = reservationCode,
                CustomerName = model.CustomerName.Trim(),
                CustomerPhone = model.CustomerPhone.Trim(),
                CustomerEmail = model.CustomerEmail.Trim(),
                RestaurantId = model.RestaurantId,
                RestaurantTableId = model.RestaurantTableId,
                ReservationDate = model.ReservationDate.Date,
                ReservationTime = model.ReservationTime,
                GuestCount = model.GuestCount,
                SpecialRequest = model.SpecialRequest?.Trim(),
                Status = "Confirmed",
                CreatedAt = DateTime.UtcNow
            };

            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your table reservation has been successfully confirmed!";
            return RedirectToAction(nameof(Confirmation), new { id = reservation.Id });
        }

        // GET: /Reservation/Confirmation/5
        public async Task<IActionResult> Confirmation(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var reservation = await _context.Reservations
                .Include(r => r.Restaurant)
                .Include(r => r.RestaurantTable)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation could not be found.";
                return RedirectToAction("Index", "Home");
            }

            return View(reservation);
        }

        // GET: /Reservation/MyReservations?query=9876543210
        public async Task<IActionResult> MyReservations(string? query)
        {
            var viewModel = new ReservationSearchViewModel
            {
                SearchQuery = query,
                HasSearched = !string.IsNullOrWhiteSpace(query)
            };

            if (!string.IsNullOrWhiteSpace(query))
            {
                var cleanQuery = query.Trim().ToLower();

                viewModel.Results = await _context.Reservations
                    .Include(r => r.Restaurant)
                    .Include(r => r.RestaurantTable)
                    .Where(r => r.CustomerPhone.ToLower().Contains(cleanQuery) ||
                                r.ReservationCode.ToLower().Contains(cleanQuery) ||
                                r.CustomerEmail.ToLower().Contains(cleanQuery))
                    .OrderByDescending(r => r.ReservationDate)
                    .ThenByDescending(r => r.CreatedAt)
                    .ToListAsync();
            }

            return View(viewModel);
        }

        // POST: /Reservation/CancelReservation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReservation(int id, string? returnQuery)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation == null)
            {
                TempData["ErrorMessage"] = "Reservation record not found.";
                return RedirectToAction(nameof(MyReservations));
            }

            if (reservation.Status == "Cancelled")
            {
                TempData["InfoMessage"] = "This reservation is already cancelled.";
            }
            else
            {
                reservation.Status = "Cancelled";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Reservation #{reservation.ReservationCode} has been successfully cancelled.";
            }

            return RedirectToAction(nameof(MyReservations), new { query = returnQuery ?? reservation.CustomerPhone });
        }

        // AJAX API: /Reservation/GetTablesByRestaurant?restaurantId=1&date=2026-10-30&time=19:30&guests=2
        [HttpGet]
        public async Task<IActionResult> GetTablesByRestaurant(int restaurantId, DateTime? date, string? time, int? guests)
        {
            var bookingDate = date?.Date ?? DateTime.Today;
            var bookingTime = time ?? "19:00";
            var guestCount = guests ?? 1;

            var tables = await _context.Tables
                .Where(t => t.RestaurantId == restaurantId && t.IsActive)
                .OrderBy(t => t.Capacity)
                .ThenBy(t => t.TableNumber)
                .ToListAsync();

            // Find all tables that are reserved for this date and time
            var reservedTableIds = await _context.Reservations
                .Where(r => r.RestaurantId == restaurantId &&
                            r.ReservationDate.Date == bookingDate &&
                            r.ReservationTime == bookingTime &&
                            r.Status != "Cancelled")
                .Select(r => r.RestaurantTableId)
                .ToListAsync();

            var result = tables.Select(t => new
            {
                id = t.Id,
                tableNumber = t.TableNumber,
                capacity = t.Capacity,
                tableType = t.TableType,
                isReserved = reservedTableIds.Contains(t.Id),
                isSuitable = t.Capacity >= guestCount,
                statusText = reservedTableIds.Contains(t.Id) ? "Booked" : (t.Capacity < guestCount ? $"Too small (< {guestCount} guests)" : "Available")
            });

            return Json(result);
        }
    }
}
