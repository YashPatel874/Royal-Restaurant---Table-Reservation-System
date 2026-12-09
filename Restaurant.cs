using System.ComponentModel.DataAnnotations;

namespace RoyalRestaurant.Models
{
    public class Restaurant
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
        [Phone(ErrorMessage = "Invalid phone number")]
        [Display(Name = "Contact Number")]
        public string ContactNumber { get; set; } = string.Empty;

        [Display(Name = "Image URL")]
        public string ImageUrl { get; set; } = string.Empty;

        [Display(Name = "Cuisine Type")]
        public string CuisineType { get; set; } = "Multi-Cuisine";

        [Display(Name = "Opening Hours")]
        public string OpeningHours { get; set; } = "11:00 AM - 11:00 PM";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public virtual ICollection<RestaurantTable> Tables { get; set; } = new List<RestaurantTable>();
        public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
