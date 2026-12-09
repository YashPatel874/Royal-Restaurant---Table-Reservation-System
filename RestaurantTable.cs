using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyalRestaurant.Models
{
    public class RestaurantTable
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Table number is required")]
        [Display(Name = "Table Number")]
        [StringLength(50)]
        public string TableNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Restaurant is required")]
        [Display(Name = "Restaurant")]
        public int RestaurantId { get; set; }

        [ForeignKey("RestaurantId")]
        public virtual Restaurant? Restaurant { get; set; }

        [Required(ErrorMessage = "Capacity is required")]
        [Range(1, 20, ErrorMessage = "Capacity must be between 1 and 20")]
        public int Capacity { get; set; } = 4;

        [Required(ErrorMessage = "Table type is required")]
        [Display(Name = "Table Type")]
        [StringLength(50)]
        public string TableType { get; set; } = "4 Seater"; // "2 Seater", "4 Seater", "6 Seater", "8 Seater"

        [Display(Name = "Status")]
        [StringLength(50)]
        public string Status { get; set; } = "Available"; // "Available", "Occupied", "Maintenance"

        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
