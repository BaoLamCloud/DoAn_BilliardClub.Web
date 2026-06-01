using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace BilliardClub.Web.ViewModels
{
    public class AddServiceViewModel
    {
        [Required]
        public int ServiceItemId { get; set; }

        [Required]
        [Range(1, 9999)]
        public int Quantity { get; set; }

        public List<SelectListItem> Services { get; set; } = new();
        public int OrderId { get; set; }
    }
}