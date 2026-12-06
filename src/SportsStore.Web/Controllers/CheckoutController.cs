using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SportsStore.Services.Cart;
using SportsStore.Services.Orders;
using SportsStore.Web.Infrastructure;
using SportsStore.Web.Models;
using Stripe;
using Stripe.Checkout;

namespace SportsStore.Web.Controllers;

public class CheckoutController : Controller
{
    private const string PendingCardKey = "sportsstore.card-test";

    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly CardCheckout _cards;

    public CheckoutController(ICartService cart, IOrderService orders, CardCheckout cards)
    {
        _cart = cart;
        _orders = orders;
        _cards = cards;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var current = await LoadCartAsync(cancellationToken);
        if (current.Items.Count == 0)
        {
            return RedirectToAction("Index", "Cart");
        }

        ViewData["Cart"] = current;
        ViewData["StripeReady"] = _cards.IsConfigured;
        return View(new CheckoutForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutForm form, CancellationToken cancellationToken)
    {
        var current = await LoadCartAsync(cancellationToken);
        if (current.Items.Count == 0)
        {
            return RedirectToAction("Index", "Cart");
        }

        if (form.PaymentMethod is not ("Cash" or "Card"))
        {
            ModelState.AddModelError(nameof(form.PaymentMethod), "Choose cash or card.");
        }

        if (!ModelState.IsValid)
        {
            ViewData["Cart"] = current;
            ViewData["StripeReady"] = _cards.IsConfigured;
            return View(form);
        }

        var details = new CheckoutDetails
        {
            CustomerName = form.CustomerName,
            Phone = form.Phone,
            ShippingAddress = form.ShippingAddress,
            City = form.City
        };

        if (form.PaymentMethod == "Card")
        {
            if (!_cards.IsConfigured)
            {
                SavePending(new PendingCardPayment
                {
                    CustomerName = details.CustomerName,
                    Phone = details.Phone,
                    ShippingAddress = details.ShippingAddress,
                    City = details.City,
                    UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                    Lines = current.Lines.ToList(),
                    Cents = Money.ToCents(current.Total)
                });
                return RedirectToAction(nameof(TestCard));
            }

            try
            {
                var origin = $"{Request.Scheme}://{Request.Host}";
                var url = await _cards.StartAsync(
                    current,
                    details,
                    User.FindFirstValue(ClaimTypes.NameIdentifier),
                    $"{origin}/Checkout/CardPaid?session_id={{CHECKOUT_SESSION_ID}}",
                    $"{origin}/Checkout",
                    cancellationToken);
                return Redirect(url);
            }
            catch (StripeException)
            {
                ModelState.AddModelError(string.Empty, "Stripe could not start the card payment. Check the secret key and try again.");
                ViewData["Cart"] = current;
                ViewData["StripeReady"] = true;
                return View(form);
            }
        }

        var placed = await _orders.PlaceAsync(
            current.Lines,
            details,
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            SportsStore.Core.Enums.PaymentMethod.Cash,
            cancellationToken: cancellationToken);

        if (placed.Error is not null || placed.OrderId is null)
        {
            ModelState.AddModelError(string.Empty, placed.Error ?? "The order could not be placed.");
            current = await LoadCartAsync(cancellationToken);
            ViewData["Cart"] = current;
            ViewData["StripeReady"] = _cards.IsConfigured;
            return View(form);
        }

        CartSession.Write(HttpContext.Session, Array.Empty<StoredCartLine>());
        return RedirectToAction(nameof(Confirmation), new { id = placed.OrderId });
    }

    public IActionResult TestCard()
    {
        var pending = ReadPending();
        if (pending is null)
        {
            return RedirectToAction(nameof(Index));
        }

        ViewData["Total"] = pending.Cents / 100m;
        return View(new TestCardForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestCard(TestCardForm form, CancellationToken cancellationToken)
    {
        var pending = ReadPending();
        if (pending is null)
        {
            return RedirectToAction(nameof(Index));
        }

        ViewData["Total"] = pending.Cents / 100m;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        if (TestCardForm.Digits(form.CardNumber) != TestCardForm.TestNumber)
        {
            ModelState.AddModelError(nameof(form.CardNumber), "Use the test card 4242 4242 4242 4242. A real card is not accepted in this phase.");
            return View(form);
        }

        var placed = await _orders.PlaceAsync(
            pending.Lines,
            new CheckoutDetails
            {
                CustomerName = pending.CustomerName,
                Phone = pending.Phone,
                ShippingAddress = pending.ShippingAddress,
                City = pending.City
            },
            pending.UserId,
            SportsStore.Core.Enums.PaymentMethod.Card,
            "test_" + Guid.NewGuid().ToString("N"),
            pending.Cents,
            cancellationToken);

        if (placed.Error is not null || placed.OrderId is null)
        {
            return View("CardFailed", placed.Error ?? "The order could not be placed.");
        }

        HttpContext.Session.Remove(PendingCardKey);
        CartSession.Write(HttpContext.Session, Array.Empty<StoredCartLine>());
        return RedirectToAction(nameof(Confirmation), new { id = placed.OrderId });
    }

    public async Task<IActionResult> CardPaid(string session_id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(session_id) || !_cards.IsConfigured)
        {
            return BadRequest();
        }

        Session session;
        try
        {
            session = await _cards.RetrieveAsync(session_id, cancellationToken);
        }
        catch (StripeException)
        {
            return BadRequest();
        }

        var placed = await _cards.CompleteAsync(session, _orders, cancellationToken);
        if (placed.Error is not null || placed.OrderId is null)
        {
            return View("CardFailed", placed.Error ?? "The order could not be placed.");
        }

        CartSession.Write(HttpContext.Session, Array.Empty<StoredCartLine>());
        return RedirectToAction(nameof(Confirmation), new { id = placed.OrderId });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> StripeWebhook(CancellationToken cancellationToken)
    {
        if (!_cards.WebhookIsConfigured)
        {
            return NotFound();
        }

        var json = await new StreamReader(Request.Body).ReadToEndAsync(cancellationToken);
        Event stripeEvent;
        try
        {
            stripeEvent = _cards.ConstructEvent(json, Request.Headers["Stripe-Signature"].ToString());
        }
        catch (StripeException)
        {
            return BadRequest();
        }

        if (stripeEvent.Type == "checkout.session.completed" && stripeEvent.Data.Object is Session session && session.PaymentStatus == "paid")
        {
            await _cards.CompleteAsync(session, _orders, cancellationToken);
        }

        return Ok();
    }

    public async Task<IActionResult> Confirmation(int id, CancellationToken cancellationToken)
    {
        var receipt = await _orders.GetReceiptAsync(id, cancellationToken);
        if (receipt is null)
        {
            return NotFound();
        }

        return View(receipt);
    }

    private void SavePending(PendingCardPayment pending)
    {
        HttpContext.Session.SetString(PendingCardKey, JsonSerializer.Serialize(pending));
    }

    private PendingCardPayment? ReadPending()
    {
        var json = HttpContext.Session.GetString(PendingCardKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        return JsonSerializer.Deserialize<PendingCardPayment>(json);
    }

    private async Task<ShoppingCart> LoadCartAsync(CancellationToken cancellationToken)
    {
        var current = await _cart.GetAsync(CartSession.Read(HttpContext.Session), cancellationToken);
        CartSession.Write(HttpContext.Session, current.Lines);
        return current;
    }
}
