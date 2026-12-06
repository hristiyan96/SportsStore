using SportsStore.Core.Entities;
using SportsStore.Core.Enums;
using SportsStore.Services.Admin;

namespace SportsStore.Tests;

public class OrderAdminServiceTests
{
    [Fact]
    public async Task List_and_get_show_the_newest_order_and_its_lines()
    {
        using var store = Store.Sqlite();
        store.Db.Orders.Add(Order(1, "Older", new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), 10m, "Boots"));
        store.Db.Orders.Add(Order(2, "Newer", new DateTime(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc), 30m, "Jersey", "Shorts"));
        await store.Db.SaveChangesAsync();
        var admin = new OrderAdminService(store.Db);

        var rows = await admin.ListAsync();
        var detail = await admin.GetAsync(rows[0].Id);

        Assert.Equal(new[] { "Newer", "Older" }, rows.Select(row => row.CustomerName));
        Assert.Equal(2, rows[0].ItemCount);
        Assert.Equal(PaymentMethod.Card, detail!.PaymentMethod);
        Assert.Equal(PaymentStatus.Paid, detail.PaymentStatus);
        Assert.Equal(new[] { "Jersey", "Shorts" }, detail.Lines.Select(line => line.ProductName));
        Assert.Null(await admin.GetAsync(999));
    }

    [Fact]
    public async Task Update_status_changes_one_order()
    {
        using var store = Store.Sqlite();
        store.Db.Orders.Add(Order(1, "Mila", DateTime.UtcNow, 12.50m, "Bottle"));
        await store.Db.SaveChangesAsync();
        var admin = new OrderAdminService(store.Db);
        var id = (await admin.ListAsync()).Single().Id;

        var updated = await admin.UpdateStatusAsync(id, OrderStatus.Shipped);
        var missing = await admin.UpdateStatusAsync(999, OrderStatus.Cancelled);
        var detail = await admin.GetAsync(id);

        Assert.True(updated);
        Assert.False(missing);
        Assert.Equal(OrderStatus.Shipped, detail!.Status);
    }

    private static CustomerOrder Order(int sequence, string name, DateTime createdOn, decimal total, params string[] lines)
    {
        return new CustomerOrder
        {
            CustomerName = name,
            Phone = "088800000" + sequence,
            ShippingAddress = sequence + " Pitch Lane",
            City = "Sofia",
            Total = total,
            Status = OrderStatus.Pending,
            PaymentMethod = PaymentMethod.Card,
            PaymentStatus = PaymentStatus.Paid,
            CreatedOn = createdOn,
            Items = lines.Select(line => new OrderItem
            {
                ProductId = 1,
                ProductName = line,
                Quantity = 1,
                UnitPrice = total,
                CreatedOn = createdOn
            }).ToList()
        };
    }
}
