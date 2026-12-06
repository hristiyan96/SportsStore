using SportsStore.Services.Admin;

namespace SportsStore.Tests;

public class CatalogAdminServiceTests
{
    [Fact]
    public async Task Create_lists_and_refuses_a_duplicate_category_name()
    {
        using var store = Store.Sqlite();
        var admin = new CatalogAdminService(store.Db);

        var created = await admin.CreateCategoryAsync(new CategoryInput
        {
            Name = "  Winter  ",
            Description = "  Cold weather  ",
            IsActive = true
        });
        var duplicate = await admin.CreateCategoryAsync(new CategoryInput { Name = "Winter", Description = "Again" });
        var rows = await admin.ListCategoriesAsync();
        var saved = rows.Single(row => row.Name == "Winter");
        var loaded = await admin.GetCategoryAsync(saved.Id);

        Assert.Null(created);
        Assert.Equal("That name is already used.", duplicate);
        Assert.Equal("Cold weather", saved.Detail);
        Assert.Equal(0, saved.ProductCount);
        Assert.True(saved.IsActive);
        Assert.Equal("Winter", loaded!.Name);
        Assert.Null(await admin.GetCategoryAsync(999));
    }

    [Fact]
    public async Task Update_changes_a_category_and_keeps_names_unique()
    {
        using var store = Store.Sqlite();
        var admin = new CatalogAdminService(store.Db);
        await admin.CreateCategoryAsync(new CategoryInput { Name = "Winter", Description = "Cold", IsActive = true });
        var id = (await admin.ListCategoriesAsync()).Single(row => row.Name == "Winter").Id;

        var missing = await admin.UpdateCategoryAsync(999, new CategoryInput { Name = "Missing", Description = "None" });
        var taken = await admin.UpdateCategoryAsync(id, new CategoryInput { Name = " Footwear ", Description = "Boots" });
        var updated = await admin.UpdateCategoryAsync(id, new CategoryInput
        {
            Name = " Indoor ",
            Description = " Hall sports ",
            IsActive = false
        });
        var loaded = await admin.GetCategoryAsync(id);

        Assert.Equal("That category was not found.", missing);
        Assert.Equal("That name is already used.", taken);
        Assert.Null(updated);
        Assert.Equal("Indoor", loaded!.Name);
        Assert.Equal("Hall sports", loaded.Description);
        Assert.False(loaded.IsActive);
    }

    [Fact]
    public async Task Deactivate_turns_an_active_category_off()
    {
        using var store = Store.Sqlite();
        var admin = new CatalogAdminService(store.Db);

        await admin.DeactivateCategoryAsync(4);
        await admin.DeactivateCategoryAsync(4);
        var loaded = await admin.GetCategoryAsync(4);

        Assert.False(loaded!.IsActive);
    }

    [Fact]
    public async Task Brands_follow_the_same_create_update_and_deactivate_rules()
    {
        using var store = Store.Sqlite();
        var admin = new CatalogAdminService(store.Db);

        var created = await admin.CreateBrandAsync(new BrandInput { Name = "  Puma  ", Country = "  Germany  ", IsActive = true });
        var duplicate = await admin.CreateBrandAsync(new BrandInput { Name = "Puma", Country = "France" });
        var rows = await admin.ListBrandsAsync();
        var saved = rows.Single(row => row.Name == "Puma");
        var taken = await admin.UpdateBrandAsync(saved.Id, new BrandInput { Name = " Nike ", Country = "USA" });
        var missing = await admin.UpdateBrandAsync(999, new BrandInput { Name = "Missing", Country = "None" });
        var updated = await admin.UpdateBrandAsync(saved.Id, new BrandInput { Name = " Diadora ", Country = " Italy ", IsActive = false });
        await admin.DeactivateBrandAsync(3);
        var loaded = await admin.GetBrandAsync(saved.Id);
        var wilson = await admin.GetBrandAsync(3);

        Assert.Null(created);
        Assert.Equal("That name is already used.", duplicate);
        Assert.Equal("Germany", saved.Detail);
        Assert.Equal(0, saved.ProductCount);
        Assert.Equal("That name is already used.", taken);
        Assert.Equal("That brand was not found.", missing);
        Assert.Null(updated);
        Assert.Equal("Diadora", loaded!.Name);
        Assert.Equal("Italy", loaded.Country);
        Assert.False(loaded.IsActive);
        Assert.False(wilson!.IsActive);
        Assert.Null(await admin.GetBrandAsync(999));
    }
}
