namespace BilliardClub.Web.Models
{
    public class PoolTable
    {
        public int PoolTableId { get; set; }

        public string TableName { get; set; } = string.Empty;

        public string TableType { get; set; } = "Thường"; // Thường / VIP

        public string Status { get; set; } = "Trống";

        public decimal HourlyRate { get; set; }

        public string? ImageUrl { get; set; }

        public string? Description { get; set; }

        public string? Note { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}