using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Enums;
using SportsStore.Services.Partnerships;

namespace SportsStore.Tests;

public class BrandOfferServiceTests
{
    [Fact]
    public async Task Submit_rejects_a_short_note_and_a_brand_already_stocked()
    {
        using var store = Store.Sqlite();
        var offers = new BrandOfferService(store.Db);

        var incomplete = await offers.SubmitAsync(Draft("Puma", "A note"));
        var stocked = await offers.SubmitAsync(Draft("Nike", "We can supply match boots for the season."));

        Assert.Equal("Check the brand, country, contact, email, and the note.", incomplete);
        Assert.Equal("That brand is already in the collection or waiting on a deal.", stocked);
        Assert.Equal(0, await store.Db.BrandOffers.CountAsync());
    }

    [Fact]
    public async Task Accept_adds_the_brand_and_decline_leaves_the_collection_unchanged()
    {
        using var store = Store.Sqlite();
        var offers = new BrandOfferService(store.Db);
        Assert.Null(await offers.SubmitAsync(Draft("Diadora", "Club boots and indoor shoes for the spring season.")));
        Assert.Null(await offers.SubmitAsync(Draft("Lotto", "Match balls and training bibs for school orders.")));
        var rows = await offers.ListAsync();
        var diadora = rows.Single(row => row.BrandName == "Diadora");
        var lotto = rows.Single(row => row.BrandName == "Lotto");

        Assert.Null(await offers.AcceptAsync(diadora.Id));
        Assert.Null(await offers.DeclineAsync(lotto.Id));
        Assert.Equal("That offer is already decided.", await offers.AcceptAsync(diadora.Id));
        Assert.Equal("That offer was not found.", await offers.DeclineAsync(999));

        var brand = await store.Db.Brands.SingleAsync(item => item.Name == "Diadora");
        var accepted = await store.Db.BrandOffers.SingleAsync(item => item.Id == diadora.Id);
        var declined = await store.Db.BrandOffers.SingleAsync(item => item.Id == lotto.Id);

        Assert.True(brand.IsActive);
        Assert.Equal("Italy", brand.Country);
        Assert.Equal(BrandOfferStatus.Accepted, accepted.Status);
        Assert.Equal(brand.Id, accepted.BrandId);
        Assert.Equal(BrandOfferStatus.Declined, declined.Status);
        Assert.False(await store.Db.Brands.AnyAsync(item => item.Name == "Lotto"));
    }

    private static BrandOfferDraft Draft(string brand, string note)
    {
        return new BrandOfferDraft
        {
            BrandName = "  " + brand + "  ",
            Country = brand == "Diadora" ? " Italy " : "Italy",
            ContactName = "Mila Petrova",
            Email = "deals@example.com",
            Note = note
        };
    }
}
