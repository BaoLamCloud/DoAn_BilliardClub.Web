namespace BilliardClub.Web.Models
{
    public class Order
    {
        public int OrderId { get; set; }

        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public int? PoolTableId { get; set; }
        public PoolTable? PoolTable { get; set; }

        public int? StaffId { get; set; }
        public Staff? Staff { get; set; }

        public DateTime CheckInTime { get; set; } = DateTime.Now;
        public DateTime? ReservationTime { get; set; }
        public DateTime? CheckOutTime { get; set; }

        public string Status { get; set; } = "Đang sử dụng";

        public decimal TableFee { get; set; }
        public decimal ServiceFee { get; set; }
        public decimal Discount { get; set; }
        public decimal FinalAmount { get; set; }

        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}