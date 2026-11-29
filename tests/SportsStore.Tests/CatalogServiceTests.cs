using SportsStore.Core.Entities;
using SportsStore.Services.Catalog;

namespace SportsStore.Tests;

public class CatalogServiceTests
{
    [Fact]
    public async Task Search_matches_name_brand_and_sku_and_skips_inactive_products()
    {
        await using var db = Store.InMemory();
        db.Brands.Add(new Brand { Id = 50, Name = "Quanta", Country = "Bulgaria", IsActive = true, CreatedOn = DateTime.UtcNow });
        db.Products.Add(Store.Product(900, "Trail Boot", brandId: 50, sku: "QB-1"));
        db.Products.Add(Store.Product(901, "Trail Boot Hidden", brandId: 50, sku: "QB-2", active: false));
        await db.SaveChangesAsync();

        var catalog = new CatalogService(db);

        var byName = await catalog.GetPageAsync("  Trail Boot  ", null, 1);
        var bySku = await catalog.GetPageAsync("QB-1", null, 1);
        var byBrand = await catalog.GetPageAsync("Quanta", null, 1);

        Assert.Equal(new[] { 900 }, byName.Items.Select(item => item.Id));
        Assert.Equal("Trail Boot", byName.Search);

        var blank = await catalog.GetPageAsync("   ", null, 1);
        Assert.Null(blank.Search);
        Assert.True(blank.TotalCount >= 12);
        Assert.Equal(new[] { 900 }, bySku.Items.Select(item => item.Id));
        Assert.Equal(new[] { 900 }, byBrand.Items.Select(item => item.Id));
        Assert.Equal("Quanta", byBrand.Items[0].BrandName);
    }

    [Fact]
    public async Task Inactive_category_is_hidden_and_an_unknown_category_is_ignored()
    {
        await using var db = Store.InMemory();
        db.Categories.Add(new Category { Id = 50, Name = "Winter", Description = "Cold weather", IsActive = true, CreatedOn = DateTime.UtcNow });
        db.Categories.Add(new Category { Id = 51, Name = "Retired", Description = "Old", IsActive = false, CreatedOn = DateTime.UtcNow });
        db.Products.Add(Store.Product(910, "Winter Glove", categoryId: 50));
        db.Products.Add(Store.Product(911, "Old Glove", categoryId: 51));
        await db.SaveChangesAsync();

        var catalog = new CatalogService(db);
        var filtered = await catalog.GetPageAsync(null, 50, 1);
        var unknown = await catalog.GetPageAsync("Winter Glove", 999, 1);

        Assert.Contains(filtered.Categories, category => category.Id == 50);
        Assert.DoesNotContain(filtered.Categories, category => category.Id == 51);
        Assert.Equal(new[] { 910 }, filtered.Items.Select(item => item.Id));
        Assert.Null(unknown.CategoryId);
        Assert.Equal(new[] { 910 }, unknown.Items.Select(item => item.Id));
    }

    [Fact]
    public async Task Paging_uses_six_items_and_clamps_the_requested_page()
    {
        await using var db = Store.InMemory();
        for (var index = 1; index <= 7; index++)
        {
            db.Products.Add(Store.Product(920 + index, $"Batch Item {index:00}"));
        }

        await db.SaveChangesAsync();

        var catalog = new CatalogService(db);
        var first = await catalog.GetPageAsync("Batch Item", null, 0);
        var second = await catalog.GetPageAsync("Batch Item", null, 2);
        var tooFar = await catalog.GetPageAsync("Batch Item", null, 9);

        Assert.Equal(1, first.Page);
        Assert.Equal(6, first.Items.Count);
        Assert.Equal(7, first.TotalCount);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(2, second.Page);
        Assert.Equal(new[] { 927 }, second.Items.Select(item => item.Id));
        Assert.Equal(2, tooFar.Page);
    }

    [Fact]
    public async Task Details_returns_an_active_product_and_hides_the_rest()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(930, "Match Ball", price: 24.5m, stock: 8));
        db.Products.Add(Store.Product(931, "Spare Ball", active: false));
        await db.SaveChangesAsync();

        var catalog = new CatalogService(db);
        var found = await catalog.GetDetailsAsync(930);
        var hidden = await catalog.GetDetailsAsync(931);
        var missing = await catalog.GetDetailsAsync(9999);

        Assert.NotNull(found);
        Assert.Equal("Match Ball", found.Name);
        Assert.Equal(24.5m, found.Price);
        Assert.Equal(8, found.StockQuantity);
        Assert.Equal("Footwear", found.CategoryName);
        Assert.Equal("Nike", found.BrandName);
        Assert.Equal("USA", found.BrandCountry);
        Assert.Null(hidden);
        Assert.Null(missing);
    }
}
