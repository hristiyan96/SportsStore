using SportsStore.Core.Entities;

namespace SportsStore.Data.Seeding;

public static class AdvertisementSeed
{
    public static Advertisement[] Advertisements { get; } =
    [
        new()
        {
            Id = 1,
            Title = "Season kit for clubs",
            Message = "Order jerseys and shorts while the sizes are still on the shelf.",
            TargetPath = "/Catalog?categoryId=2",
            IsActive = true,
            SortOrder = 1,
            CreatedOn = CatalogSeed.SeededOn
        },
        new()
        {
            Id = 2,
            Title = "Boots for firm ground",
            Message = "The footwear wall is stocked for the next match.",
            TargetPath = "/Catalog?categoryId=1",
            IsActive = true,
            SortOrder = 2,
            CreatedOn = CatalogSeed.SeededOn
        }
    ];
}
