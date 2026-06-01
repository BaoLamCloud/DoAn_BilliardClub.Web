using BilliardClub.Web.Models;
namespace BilliardClub.Web.ViewModels
{
    public class CustomerDashboardViewModel
    {
        public Customer? Customer { get; set; }
        public List<Order> RecentOrders { get; set; } = new List<Order>();
        public List<Booking> RecentBookings { get; set; } = new List<Booking>();
    }
}
