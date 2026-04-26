using System.ComponentModel.DataAnnotations;

namespace KitapTakipBackend.Models
{
    public class PurchaseRequest
    {
        [Required]
        public List<PurchaseItemRequest> Items { get; set; } = [];
    }

    public class PurchaseItemRequest
    {
        [Required]
        public string BookId { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;
    }
}
