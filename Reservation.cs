using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalRestaurant.Models
{
    public class Reservation
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Reservation ID")]
        [StringLength(50)]
        public string ReservationCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Customer name is required")]
        [Display(Name = "Customer Name")]
        [StringLength(100)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile number is required")]
        [Display(Name = "Mobile Number")]
        [Phone(ErrorMessage = "Please enter a valid phone number")]
        [RegularExpression(@"^[0-9+\-\s()]{7,15}$", ErrorMessage = "Please enter a valid phone number")]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address")]
        [Display(Name = "Email Address")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Restaurant is required")]
        [Display(Name = "Restaurant")]
        public int RestaurantId { get; set; }

        [ForeignKey("RestaurantId")]
        public virtual Restaurant? Restaurant { get; set; }

        [Required(ErrorMessage = "Table is required")]
        [Display(Name = "Table")]
        public int RestaurantTableId { get; set; }

        [ForeignKey("RestaurantTableId")]
        public virtual RestaurantTable? RestaurantTable { get; set; }

        [Required(ErrorMessage = "Reservation date is required")]
        [Display(Name = "Date")]
        [DataType(DataType.Date)]
        public DateTime ReservationDate { get; set; }

        [Required(ErrorMessage = "Reservation time is required")]
        [Display(Name = "Time")]
        [StringLength(20)]
        public string ReservationTime { get; set; } = string.Empty;

        [Required(ErrorMessage = "Number of guests is required")]
        [Range(1, 20, ErrorMessage = "Guests must be between 1 and 20")]
        [Display(Name = "Number of Guests")]
        public int GuestCount { get; set; } = 2;

        [Display(Name = "Special Request")]
        [StringLength(500)]
        public string? SpecialRequest { get; set; }

        [Display(Name = "Reservation Status")]
        [StringLength(30)]
        public string Status { get; set; } = "Confirmed"; // "Pending", "Confirmed", "Cancelled"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
