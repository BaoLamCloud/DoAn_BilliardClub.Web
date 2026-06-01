using System.ComponentModel.DataAnnotations;

namespace BilliardClub.Web.Models
{
    public class Booking
    {
        public int BookingId { get; set; }

        [Required]
        public int? PoolTableId { get; set; }

        public int? CustomerId { get; set; }

        [Required]
        public DateTime BookingTime { get; set; }

        public string? Note { get; set; }

        public string Status { get; set; } = "Chờ xác nhận";

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Customer? Customer { get; set; }
        public PoolTable? PoolTable { get; set; }
    }
}