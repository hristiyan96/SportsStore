namespace SportsStore.Services.Advertising;

public interface IAdvertisementService
{
    Task<IReadOnlyList<AdvertisementItem>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdvertisementItem>> ListAsync(CancellationToken cancellationToken = default);

    Task<string?> CreateAsync(AdvertisementDraft draft, CancellationToken cancellationToken = default);

    Task<bool> DeactivateAsync(int id, CancellationToken cancellationToken = default);
}
