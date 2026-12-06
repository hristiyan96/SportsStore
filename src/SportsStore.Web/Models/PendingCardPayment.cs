using SportsStore.Services.Cart;

namespace SportsStore.Web.Models;

public class PendingCardPayment
{
    public string CustomerName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string? UserId { get; set; }

    public List<StoredCartLine> Lines { get; set; } = new();

    public long Cents { get; set; }
}
