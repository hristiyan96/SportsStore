using SportsStore.Services.Advertising;
using SportsStore.Services.Catalog;

namespace SportsStore.Web.Models;

public class HomePage
{
    public IReadOnlyList<CatalogItem> Products { get; init; } = Array.Empty<CatalogItem>();

    public IReadOnlyList<AdvertisementItem> Advertisements { get; init; } = Array.Empty<AdvertisementItem>();
}
