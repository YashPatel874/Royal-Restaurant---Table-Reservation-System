using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RoyalRestaurant.Models
{
    public class ReservationFormViewModel
    {
        [Required(ErrorMessage = "Please enter your full name")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 100 characters")]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your mobile number")]
        [Display(Name = "Mobile Number")]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        [RegularExpression(@"^[0-9+\-\s()]{7,15}$", ErrorMessage = "Please enter a valid phone number (at least 7 digits)")]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your email address")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        [Display(Name = "Email Address")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a restaurant")]
        [Display(Name = "Select Restaurant")]
        public int RestaurantId { get; set; }

        [Required(ErrorMessage = "Please select reservation date")]
        [Display(Name = "Reservation Date")]
        [DataType(DataType.Date)]
        public DateTime ReservationDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Please select reservation time")]
        [Display(Name = "Reservation Time")]
        public string ReservationTime { get; set; } = "19:00";

        [Required(ErrorMessage = "Please specify number of guests")]
        [Range(1, 20, ErrorMessage = "Number of guests must be between 1 and 20")]
        [Display(Name = "Number of Guests")]
        public int GuestCount { get; set; } = 2;

        [Required(ErrorMessage = "Please select a table")]
        [Display(Name = "Select Table")]
        public int RestaurantTableId { get; set; }

        [Display(Name = "Special Requests (Optional)")]
        [StringLength(500)]
        public string? SpecialRequest { get; set; }

        // Select lists for dropdown rendering
        public SelectList? RestaurantsList { get; set; }
        public SelectList? TablesList { get; set; }
    }

    public class ReservationSearchViewModel
    {
        [Display(Name = "Search by Mobile Number or Reservation ID")]
        public string? SearchQuery { get; set; }

        public List<Reservation> Results { get; set; } = new List<Reservation>();
        public bool HasSearched { get; set; } = false;
    }

    public class AdminLoginViewModel
    {
        [Required(ErrorMessage = "Username is required")]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int TotalRestaurants { get; set; }
        public int TotalTables { get; set; }
        public int TotalReservations { get; set; }
        public int AvailableTablesCount { get; set; }
        public int ConfirmedReservationsCount { get; set; }
        public int CancelledReservationsCount { get; set; }
        public int PendingReservationsCount { get; set; }
        public int TodayReservationsCount { get; set; }

        public List<Reservation> RecentReservations { get; set; } = new List<Reservation>();
        public List<Restaurant> Restaurants { get; set; } = new List<Restaurant>();
    }

    public class RestaurantFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Restaurant name is required")]
        [StringLength(100)]
        [Display(Name = "Restaurant Name")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required")]
        [StringLength(150)]
        public string Location { get; set; } = string.Empty;

        [Range(1.0, 5.0, ErrorMessage = "Rating must be between 1.0 and 5.0")]
        public double Rating { get; set; } = 4.5;

        [Required(ErrorMessage = "Description is required")]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Contact number is required")]
        [Display(Name = "Contact Number")]
        public string ContactNumber { get; set; } = string.Empty;

        [Display(Name = "Image URL or Path")]
        public string? ImageUrl { get; set; }

        [Display(Name = "Upload New Image")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Cuisine Type")]
        public string CuisineType { get; set; } = "Multi-Cuisine";

        [Display(Name = "Opening Hours")]
        public string OpeningHours { get; set; } = "11:00 AM - 11:00 PM";
    }

    public class TableFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Table number is required")]
        [Display(Name = "Table Number")]
        [StringLength(50)]
        public string TableNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a restaurant")]
        [Display(Name = "Restaurant")]
        public int RestaurantId { get; set; }

        [Required(ErrorMessage = "Capacity is required")]
        [Range(1, 20, ErrorMessage = "Capacity must be between 1 and 20")]
        public int Capacity { get; set; } = 4;

        [Required(ErrorMessage = "Table type is required")]
        [Display(Name = "Table Type")]
        public string TableType { get; set; } = "4 Seater";

        [Display(Name = "Status")]
        public string Status { get; set; } = "Available";

        public SelectList? RestaurantsList { get; set; }
    }
}
