using SportsStore.Core.Entities;
using SportsStore.Core.Enums;
using SportsStore.Services.Admin;

namespace SportsStore.Tests;

public class DashboardServiceTests
{
    [Fact]
    public async Task Get_counts_orders_stock_and_skips_inactive_products()
    {
        await using var db = Store.InMemory();
        var before = await new DashboardService(db).GetAsync();

        db.Orders.Add(new CustomerOrder
        {
            CustomerName = "Mila Petrova",
            Phone = "0888123456",
            ShippingAddress = "12 Pitch Lane",
            City = "Sofia",
            Total = 20m,
            Status = OrderStatus.Pending,
            CreatedOn = DateTime.UtcNow
        });
        db.Orders.Add(new CustomerOrder
        {
            CustomerName = "Ivan Stoyanov",
            Phone = "0888000000",
            ShippingAddress = "4 Depot Street",
            City = "Plovdiv",
            Total = 5m,
            Status = OrderStatus.Paid,
            CreatedOn = DateTime.UtcNow
        });
        db.Products.Add(Store.Product(900, "Empty Shelf", stock: 0));
        db.Products.Add(Store.Product(901, "Hidden Stock", stock: 9, active: false));
        await db.SaveChangesAsync();

        var dashboard = await new DashboardService(db).GetAsync();

        Assert.Equal(0, before.OrderCount);
        Assert.Equal(0m, before.OrderTotal);
        Assert.Equal(12, before.ProductCount);
        Assert.Equal(0, before.OutOfStockCount);
        Assert.Equal(2, dashboard.OrderCount);
        Assert.Equal(1, dashboard.PendingOrderCount);
        Assert.Equal(25m, dashboard.OrderTotal);
        Assert.Equal(before.ProductCount + 1, dashboard.ProductCount);
        Assert.Equal(before.UnitsInStock, dashboard.UnitsInStock);
        Assert.Equal(1, dashboard.OutOfStockCount);
    }
}
