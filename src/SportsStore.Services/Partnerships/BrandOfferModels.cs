namespace SportsStore.Services.Partnerships;

public class BrandOfferDraft
{
    public string BrandName { get; set; } = string.Empty;

    public string Country { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;
}

public class BrandOfferRow
{
    public int Id { get; init; }

    public string BrandName { get; init; } = string.Empty;

    public string Country { get; init; } = string.Empty;

    public string ContactName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public DateTime CreatedOn { get; init; }
}
