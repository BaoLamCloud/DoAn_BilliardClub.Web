namespace BilliardClub.Web.Models
{
    public class ServiceItem
    {
        public int ServiceItemId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        // Category: use "Food" for đồ ăn, "Drink" for đồ uống
        public string? Category { get; set; }
    }
}