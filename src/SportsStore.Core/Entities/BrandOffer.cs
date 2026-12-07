using SportsStore.Core.Enums;

namespace SportsStore.Core.Entities;

public class BrandOffer : BaseEntity
{
    public string BrandName { get; set; } = string.Empty;

    public string Country { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    public BrandOfferStatus Status { get; set; } = BrandOfferStatus.Pending;

    public int? BrandId { get; set; }

    public Brand? Brand { get; set; }
}
