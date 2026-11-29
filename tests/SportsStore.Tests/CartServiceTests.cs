using SportsStore.Services.Cart;

namespace SportsStore.Tests;

public class CartServiceTests
{
    [Fact]
    public async Task Add_merges_duplicate_lines_until_stock_runs_out()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(800, "Court Shoe", stock: 4, price: 80m));
        await db.SaveChangesAsync();

        var cart = new CartService(db);
        var stored = new List<StoredCartLine>
        {
            new() { ProductId = 800, Quantity = 1 },
            new() { ProductId = 800, Quantity = 1 }
        };

        var added = await cart.AddAsync(stored, 800, 1);
        var over = await cart.AddAsync(added.Lines, 800, 2);

        Assert.Null(added.Error);
        Assert.Equal(3, added.Items.Single().Quantity);
        Assert.Equal(240m, added.Total);
        Assert.Equal("Only 4 are in stock.", over.Error);
        Assert.Equal(3, over.Lines.Single().Quantity);
    }

    [Fact]
    public async Task Add_rejects_a_bad_quantity_or_a_missing_product()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(801, "Hidden Shoe", active: false));
        await db.SaveChangesAsync();

        var cart = new CartService(db);
        var low = await cart.AddAsync(Array.Empty<StoredCartLine>(), 801, 0);
        var missing = await cart.AddAsync(Array.Empty<StoredCartLine>(), 801, 1);

        Assert.Equal("Enter a quantity of at least 1.", low.Error);
        Assert.Empty(low.Lines);
        Assert.Equal("That product is no longer available.", missing.Error);
    }

    [Fact]
    public async Task SetQuantity_updates_a_line_or_explains_why_it_cannot()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(810, "Training Ball", stock: 3, price: 12m));
        db.Products.Add(Store.Product(811, "Retired Ball", active: false));
        await db.SaveChangesAsync();

        var cart = new CartService(db);
        var lines = new List<StoredCartLine> { new() { ProductId = 810, Quantity = 1 } };

        var updated = await cart.SetQuantityAsync(lines, 810, 2);
        var tooMany = await cart.SetQuantityAsync(lines, 810, 4);
        var zero = await cart.SetQuantityAsync(lines, 810, 0);
        var absent = await cart.SetQuantityAsync(lines, 811, 1);
        var gone = await cart.SetQuantityAsync(
            new List<StoredCartLine> { new() { ProductId = 811, Quantity = 1 } },
            811,
            1);

        Assert.Null(updated.Error);
        Assert.Equal(2, updated.Items.Single().Quantity);
        Assert.Equal(24m, updated.Total);
        Assert.Equal("Only 3 are in stock.", tooMany.Error);
        Assert.Equal(1, tooMany.Lines.Single().Quantity);
        Assert.Equal("Enter a quantity of at least 1.", zero.Error);
        Assert.Equal("That product is not in the cart.", absent.Error);
        Assert.Equal("That product is no longer available.", gone.Error);
        Assert.Empty(gone.Lines);
    }

    [Fact]
    public async Task Get_drops_inactive_products_and_clamps_quantity_to_stock()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(820, "Cap", stock: 2, price: 15m));
        db.Products.Add(Store.Product(821, "Old Cap", active: false));
        db.Products.Add(Store.Product(822, "Empty Cap", stock: 0));
        await db.SaveChangesAsync();

        var cart = new CartService(db);
        var result = await cart.GetAsync(new List<StoredCartLine>
        {
            new() { ProductId = 820, Quantity = 9 },
            new() { ProductId = 821, Quantity = 1 },
            new() { ProductId = 822, Quantity = 1 },
            new() { ProductId = 820, Quantity = 0 }
        });

        Assert.Equal(2, result.Items.Single().Quantity);
        Assert.Equal(30m, result.Total);
        Assert.Equal(2, result.ItemCount);
        Assert.Equal(new[] { 820 }, result.Lines.Select(line => line.ProductId));
    }

    [Fact]
    public void Remove_drops_the_requested_line()
    {
        var cart = new CartService(Store.InMemory());
        var result = cart.Remove(
            new List<StoredCartLine>
            {
                new() { ProductId = 1, Quantity = 2 },
                new() { ProductId = 2, Quantity = 1 }
            },
            1);

        Assert.Equal(new[] { 2 }, result.Lines.Select(line => line.ProductId));
        Assert.Empty(result.Items);
    }
}
