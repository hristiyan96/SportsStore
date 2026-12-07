namespace SportsStore.Services.Advertising;

public class AdvertisementItem
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string TargetPath { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public int SortOrder { get; init; }
}

public class AdvertisementDraft
{
    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string TargetPath { get; set; } = string.Empty;
}
