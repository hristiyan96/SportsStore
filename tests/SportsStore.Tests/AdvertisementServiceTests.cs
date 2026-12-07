using SportsStore.Services.Advertising;

namespace SportsStore.Tests;

public class AdvertisementServiceTests
{
    [Fact]
    public async Task Active_ads_are_listed_in_order_and_a_bad_path_is_refused()
    {
        using var store = Store.Sqlite();
        var ads = new AdvertisementService(store.Db);

        var outside = await ads.CreateAsync(new AdvertisementDraft
        {
            Title = "Outside",
            Message = "This link leaves the shop.",
            TargetPath = "https://example.com"
        });
        var created = await ads.CreateAsync(new AdvertisementDraft
        {
            Title = "  Water bottles  ",
            Message = "  A bottle that fits the kit bag pocket.  ",
            TargetPath = " /Catalog?categoryId=4 "
        });
        Assert.True(await ads.DeactivateAsync(1));

        var active = await ads.ListActiveAsync();
        var all = await ads.ListAsync();

        Assert.Equal("Enter a title, a short message, and a path inside the shop.", outside);
        Assert.Null(created);
        Assert.Equal(new[] { "Boots for firm ground", "Water bottles" }, active.Select(ad => ad.Title));
        Assert.Equal("/Catalog?categoryId=4", active[1].TargetPath);
        Assert.Contains(all, ad => ad.Title == "Season kit for clubs" && !ad.IsActive);
        Assert.False(await ads.DeactivateAsync(1));
    }
}
