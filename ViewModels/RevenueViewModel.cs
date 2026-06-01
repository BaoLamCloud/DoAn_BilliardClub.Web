namespace BilliardClub.Web.ViewModels
{
    public class RevenueViewModel
    {
        public int TotalOrders { get; set; }
        public decimal TotalTableFee { get; set; }
        public decimal TotalServiceFee { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}