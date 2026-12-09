using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalRestaurant.Data;
using RoyalRestaurant.Models;

namespace RoyalRestaurant.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var restaurants = await _context.Restaurants
                .Include(r => r.Tables)
                .OrderByDescending(r => r.Rating)
                .ToListAsync();

            ViewBag.TotalRestaurants = await _context.Restaurants.CountAsync();
            ViewBag.TotalTables = await _context.Tables.CountAsync();
            ViewBag.TotalReservations = await _context.Reservations.CountAsync();

            return View(restaurants);
        }

        public IActionResult About()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
