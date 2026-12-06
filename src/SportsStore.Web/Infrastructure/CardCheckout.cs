using Microsoft.Extensions.Options;
using SportsStore.Services.Cart;
using SportsStore.Services.Orders;
using Stripe;
using Stripe.Checkout;

namespace SportsStore.Web.Infrastructure;

public class StripeOptions
{
    public const string SectionName = "Stripe";

    public string SecretKey { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;
}

public class CardCheckout
{
    private readonly StripeOptions _options;

    public CardCheckout(IOptions<StripeOptions> options)
    {
        _options = options.Value;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.SecretKey);

    public bool WebhookIsConfigured => !string.IsNullOrWhiteSpace(_options.WebhookSecret);

    public async Task<string> StartAsync(ShoppingCart cart, CheckoutDetails details, string? userId, string successUrl, string cancelUrl, CancellationToken cancellationToken)
    {
        StripeConfiguration.ApiKey = _options.SecretKey;
        var encoded = string.Join(",", cart.Items.Select(item => $"{item.ProductId}:{item.Quantity}"));
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            LineItems = cart.Items.Select(item => new SessionLineItemOptions
            {
                Quantity = item.Quantity,
                PriceData = new SessionLineItemPriceDataOptions
                {
                    Currency = "eur",
                    UnitAmount = Money.ToCents(item.UnitPrice),
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = item.Name
                    }
                }
            }).ToList(),
            Metadata = new Dictionary<string, string>
            {
                ["name"] = details.CustomerName.Trim(),
                ["phone"] = details.Phone.Trim(),
                ["address"] = details.ShippingAddress.Trim(),
                ["city"] = details.City.Trim(),
                ["user"] = userId ?? string.Empty,
                ["lines"] = encoded
            }
        };

        var session = await new SessionService().CreateAsync(options, cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(session.Url))
        {
            throw new InvalidOperationException("Stripe did not return a payment page.");
        }

        return session.Url;
    }

    public Task<Session> RetrieveAsync(string sessionId, CancellationToken cancellationToken)
    {
        StripeConfiguration.ApiKey = _options.SecretKey;
        return new SessionService().GetAsync(sessionId, cancellationToken: cancellationToken);
    }

    public Event ConstructEvent(string json, string signature)
    {
        return EventUtility.ConstructEvent(json, signature, _options.WebhookSecret);
    }

    public Task<PlacedOrder> CompleteAsync(Session session, IOrderService orders, CancellationToken cancellationToken)
    {
        if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new PlacedOrder { Error = "The card payment was not completed." });
        }

        if (!string.Equals(session.Currency, "eur", StringComparison.OrdinalIgnoreCase) || session.AmountTotal is null)
        {
            return Task.FromResult(new PlacedOrder { Error = "The card payment could not be verified." });
        }

        var metadata = session.Metadata;
        if (metadata is null
            || !metadata.TryGetValue("name", out var name)
            || !metadata.TryGetValue("phone", out var phone)
            || !metadata.TryGetValue("address", out var address)
            || !metadata.TryGetValue("city", out var city)
            || !metadata.TryGetValue("lines", out var encoded)
            || !TryReadLines(encoded, out var lines))
        {
            return Task.FromResult(new PlacedOrder { Error = "The card payment is missing the order." });
        }

        metadata.TryGetValue("user", out var userId);
        return orders.PlaceAsync(
            lines,
            new CheckoutDetails
            {
                CustomerName = name,
                Phone = phone,
                ShippingAddress = address,
                City = city
            },
            string.IsNullOrWhiteSpace(userId) ? null : userId,
            SportsStore.Core.Enums.PaymentMethod.Card,
            session.Id,
            session.AmountTotal,
            cancellationToken);
    }

    private static bool TryReadLines(string encoded, out List<StoredCartLine> lines)
    {
        lines = new List<StoredCartLine>();
        foreach (var part in encoded.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = part.Split(':');
            if (bits.Length != 2 || !int.TryParse(bits[0], out var productId) || !int.TryParse(bits[1], out var quantity) || quantity < 1)
            {
                lines = new List<StoredCartLine>();
                return false;
            }

            lines.Add(new StoredCartLine { ProductId = productId, Quantity = quantity });
        }

        return lines.Count > 0;
    }
}
