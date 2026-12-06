using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Enums;
using SportsStore.Services.Cart;
using SportsStore.Services.Orders;

namespace SportsStore.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task Place_rejects_incomplete_details_and_an_empty_cart()
    {
        using var store = Store.Sqlite();
        var orders = new OrderService(store.Db);
        var details = new CheckoutDetails
        {
            CustomerName = "A",
            Phone = "1",
            ShippingAddress = "X",
            City = "Y"
        };

        var invalid = await orders.PlaceAsync(new[] { new StoredCartLine { ProductId = 1, Quantity = 1 } }, details);
        var empty = await orders.PlaceAsync(Array.Empty<StoredCartLine>(), ValidDetails());

        Assert.Equal("Check the name, phone, address, and city.", invalid.Error);
        Assert.Null(invalid.OrderId);
        Assert.Equal("The cart is empty.", empty.Error);
        Assert.Equal(0, await store.Db.Orders.CountAsync());
    }

    [Fact]
    public async Task Place_rejects_a_product_that_is_no_longer_available()
    {
        using var store = Store.Sqlite();
        store.Db.Products.Add(Store.Product(700, "Withdrawn Boot", active: false, stock: 4));
        await store.Db.SaveChangesAsync();

        var orders = new OrderService(store.Db);
        var placed = await orders.PlaceAsync(
            new[] { new StoredCartLine { ProductId = 700, Quantity = 1 } },
            ValidDetails());

        Assert.Equal("A product in the cart is no longer available.", placed.Error);
        Assert.Equal(0, await store.Db.Orders.CountAsync());
    }

    [Fact]
    public async Task Place_saves_the_order_and_reduces_stock()
    {
        using var store = Store.Sqlite();
        store.Db.Products.Add(Store.Product(710, "Match Jersey", stock: 4, price: 55m));
        await store.Db.SaveChangesAsync();

        var orders = new OrderService(store.Db);
        var placed = await orders.PlaceAsync(
            new[] { new StoredCartLine { ProductId = 710, Quantity = 2 } },
            ValidDetails(),
            "   ");

        var receipt = await orders.GetReceiptAsync(placed.OrderId!.Value);
        var stock = await store.Db.Products.Where(product => product.Id == 710).Select(product => product.StockQuantity).SingleAsync();
        var saved = await store.Db.Orders.Include(order => order.Items).SingleAsync();

        Assert.Null(placed.Error);
        Assert.Equal(110m, placed.Total);
        Assert.Equal(2, stock);
        Assert.Null(saved.UserId);
        Assert.Equal(OrderStatus.Pending, saved.Status);
        Assert.NotNull(receipt);
        Assert.Equal("Mila Petrova", receipt.CustomerName);
        Assert.Equal("Pending", receipt.Status);
        Assert.Equal(110m, receipt.Lines.Single().LineTotal);
    }

    [Fact]
    public async Task Place_rolls_stock_back_when_a_later_line_is_short()
    {
        using var store = Store.Sqlite();
        store.Db.Products.Add(Store.Product(720, "Home Shirt", stock: 5, price: 40m));
        store.Db.Products.Add(Store.Product(721, "Away Shirt", stock: 1, price: 40m));
        await store.Db.SaveChangesAsync();

        var orders = new OrderService(store.Db);
        var placed = await orders.PlaceAsync(
            new[]
            {
                new StoredCartLine { ProductId = 720, Quantity = 2 },
                new StoredCartLine { ProductId = 721, Quantity = 2 }
            },
            ValidDetails());

        var home = await store.Db.Products.AsNoTracking().SingleAsync(product => product.Id == 720);
        var away = await store.Db.Products.AsNoTracking().SingleAsync(product => product.Id == 721);

        Assert.Equal("Only 1 of Away Shirt are in stock.", placed.Error);
        Assert.Null(placed.OrderId);
        Assert.Equal(5, home.StockQuantity);
        Assert.Equal(1, away.StockQuantity);
        Assert.Equal(0, await store.Db.Orders.CountAsync());
    }

    [Fact]
    public async Task Receipt_is_null_when_the_order_does_not_exist()
    {
        using var store = Store.Sqlite();
        var orders = new OrderService(store.Db);

        Assert.Null(await orders.GetReceiptAsync(404));
    }

    [Fact]
    public async Task Place_records_a_card_payment_once()
    {
        using var store = Store.Sqlite();
        store.Db.Products.Add(Store.Product(730, "Paid Ball", stock: 3, price: 10m));
        await store.Db.SaveChangesAsync();

        var orders = new OrderService(store.Db);
        var lines = new[] { new StoredCartLine { ProductId = 730, Quantity = 2 } };
        var first = await orders.PlaceAsync(lines, ValidDetails(), paymentMethod: PaymentMethod.Card, stripeSessionId: "cs_test_once", chargedCents: 2000);
        var second = await orders.PlaceAsync(lines, ValidDetails(), paymentMethod: PaymentMethod.Card, stripeSessionId: "cs_test_once", chargedCents: 2000);
        var stock = await store.Db.Products.Where(product => product.Id == 730).Select(product => product.StockQuantity).SingleAsync();
        var saved = await store.Db.Orders.SingleAsync();

        Assert.Null(first.Error);
        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(1, stock);
        Assert.Equal(OrderStatus.Paid, saved.Status);
        Assert.Equal(PaymentMethod.Card, saved.PaymentMethod);
        Assert.Equal(PaymentStatus.Paid, saved.PaymentStatus);
    }

    private static CheckoutDetails ValidDetails()
    {
        return new CheckoutDetails
        {
            CustomerName = " Mila Petrova ",
            Phone = " 0888123456 ",
            ShippingAddress = " 12 Pitch Lane ",
            City = " Sofia "
        };
    }
}
