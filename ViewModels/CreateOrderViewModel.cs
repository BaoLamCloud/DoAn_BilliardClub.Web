using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace BilliardClub.Web.ViewModels
{
    public class CreateOrderViewModel
    {
        [Required]
        public int CustomerId { get; set; }

        [Required]
        public int PoolTableId { get; set; }

        public List<SelectListItem> Customers { get; set; } = new();
        public List<SelectListItem> PoolTables { get; set; } = new();
    }
}