using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Entities;
using SportsStore.Services.Admin;

namespace SportsStore.Tests;

public class ProductAdminServiceTests
{
    [Fact]
    public async Task Create_saves_a_product_and_lists_its_category_and_brand()
    {
        using var store = Store.Sqlite();
        var admin = new ProductAdminService(store.Db);

        var created = await admin.CreateAsync(Sample("  Club Cone  ", "  Marker for drills.  ", "  CONE-01  ", 8.50m, 20));
        var rows = await admin.ListAsync();
        var row = rows.Single(item => item.Sku == "CONE-01");
        var loaded = await admin.GetAsync(row.Id);

        Assert.Null(created);
        Assert.Equal("Club Cone", row.Name);
        Assert.Equal(8.50m, row.Price);
        Assert.Equal(20, row.StockQuantity);
        Assert.Equal("Footwear", row.CategoryName);
        Assert.Equal("Nike", row.BrandName);
        Assert.Equal("Marker for drills.", loaded!.Description);
        Assert.Null(await admin.GetAsync(999));
    }

    [Fact]
    public async Task Create_rejects_bad_numbers_a_missing_reference_and_a_used_sku()
    {
        using var store = Store.Sqlite();
        store.Db.Suppliers.Add(new Supplier
        {
            Id = 90,
            Name = "Closed Warehouse",
            Email = "closed@example.com",
            Phone = "0",
            Address = "Nowhere",
            IsActive = false,
            CreatedOn = DateTime.UtcNow
        });
        await store.Db.SaveChangesAsync();
        var admin = new ProductAdminService(store.Db);
        var negative = Sample("Cone", "Marker", "CONE-02", -1m, 1);
        var shortStock = Sample("Cone", "Marker", "CONE-02", 1m, -1);
        var closedSupplier = Sample("Cone", "Marker", "CONE-02", 1m, 1);
        closedSupplier.SupplierId = 90;
        var missing = Sample("Cone", "Marker", "CONE-02", 1m, 1);
        missing.CategoryId = 999;
        var usedSku = Sample("Cone", "Marker", "BOOT-NIKE-MRC", 1m, 1);

        Assert.Equal("Price and stock cannot be negative.", await admin.CreateAsync(negative));
        Assert.Equal("Price and stock cannot be negative.", await admin.CreateAsync(shortStock));
        Assert.Equal("Choose a category, brand, and supplier.", await admin.CreateAsync(closedSupplier));
        Assert.Equal("Choose a category, brand, and supplier.", await admin.CreateAsync(missing));
        Assert.Equal("That SKU is already used.", await admin.CreateAsync(usedSku));
        Assert.Equal(12, await store.Db.Products.CountAsync());
    }

    [Fact]
    public async Task Update_changes_a_product_and_keeps_its_own_sku()
    {
        using var store = Store.Sqlite();
        var admin = new ProductAdminService(store.Db);
        var input = Sample("Club Cone", "Marker for drills.", "CONE-01", 8.50m, 20);
        await admin.CreateAsync(input);
        var id = (await admin.ListAsync()).Single(item => item.Sku == "CONE-01").Id;
        input.Name = " Tall Cone ";
        input.Price = 9m;
        input.IsActive = false;

        var missing = await admin.UpdateAsync(999, input);
        var updated = await admin.UpdateAsync(id, input);
        var loaded = await admin.GetAsync(id);

        Assert.Equal("That product was not found.", missing);
        Assert.Null(updated);
        Assert.Equal("Tall Cone", loaded!.Name);
        Assert.Equal(9m, loaded.Price);
        Assert.False(loaded.IsActive);
    }

    [Fact]
    public async Task Deactivate_turns_an_active_product_off_once()
    {
        using var store = Store.Sqlite();
        var admin = new ProductAdminService(store.Db);

        var first = await admin.DeactivateAsync(12);
        var second = await admin.DeactivateAsync(12);
        var loaded = await admin.GetAsync(12);

        Assert.True(first);
        Assert.False(second);
        Assert.False(loaded!.IsActive);
        Assert.False(await admin.DeactivateAsync(999));
    }

    [Fact]
    public async Task Choices_include_only_active_categories_brands_and_suppliers()
    {
        using var store = Store.Sqlite();
        var admin = new ProductAdminService(store.Db);
        await new CatalogAdminService(store.Db).DeactivateCategoryAsync(4);
        await new CatalogAdminService(store.Db).DeactivateBrandAsync(4);

        var categories = await admin.CategoriesAsync();
        var brands = await admin.BrandsAsync();
        var suppliers = await admin.SuppliersAsync();

        Assert.DoesNotContain(categories, choice => choice.Name == "Accessories");
        Assert.Contains(categories, choice => choice.Name == "Footwear");
        Assert.DoesNotContain(brands, choice => choice.Name == "Select");
        Assert.Contains(brands, choice => choice.Name == "Nike");
        Assert.Equal(new[] { "Balkan Sports Supply", "Pitchline Distribution" }, suppliers.Select(choice => choice.Name));
    }

    private static ProductSave Sample(string name, string description, string sku, decimal price, int stock)
    {
        return new ProductSave
        {
            Name = name,
            Description = description,
            Sku = sku,
            Price = price,
            StockQuantity = stock,
            CategoryId = 1,
            BrandId = 1,
            SupplierId = 1,
            IsActive = true
        };
    }
}
