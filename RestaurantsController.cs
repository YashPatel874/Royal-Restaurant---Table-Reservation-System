using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyalRestaurant.Data;

namespace RoyalRestaurant.Controllers
{
    public class RestaurantsController : Controller
    {
        private readonly AppDbContext _context;

        public RestaurantsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Restaurants?search=royal&location=center
        public async Task<IActionResult> Index(string? search, string? location)
        {
            var query = _context.Restaurants
                .Include(r => r.Tables)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(r => r.Name.ToLower().Contains(s) || r.Description.ToLower().Contains(s));
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                var loc = location.Trim().ToLower();
                query = query.Where(r => r.Location.ToLower().Contains(loc));
            }

            var restaurants = await query.OrderByDescending(r => r.Rating).ToListAsync();

            ViewBag.Search = search;
            ViewBag.Location = location;

            return View(restaurants);
        }

        // GET: /Restaurants/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var restaurant = await _context.Restaurants
                .Include(r => r.Tables)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (restaurant == null)
            {
                TempData["ErrorMessage"] = "The requested restaurant could not be found.";
                return RedirectToAction(nameof(Index));
            }

            return View(restaurant);
        }
    }
}
