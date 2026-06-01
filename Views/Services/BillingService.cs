namespace BilliardClub.Web.Views.Services
{
    public class BillingService
    {
        public decimal CalculateTableFee(DateTime checkIn, DateTime checkOut, decimal hourlyRate)
        {
            var totalHours = (decimal)(checkOut - checkIn).TotalHours;

            if (totalHours < 1)
                totalHours = 1;

            return Math.Ceiling(totalHours) * hourlyRate;
        }

        public decimal CalculateFinalAmount(decimal tableFee, decimal serviceFee, decimal discount)
        {
            var total = tableFee + serviceFee - discount;
            return total < 0 ? 0 : total;

        }
    }
}
