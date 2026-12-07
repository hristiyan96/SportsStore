namespace SportsStore.Services.Partnerships;

public interface IBrandOfferService
{
    Task<string?> SubmitAsync(BrandOfferDraft draft, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BrandOfferRow>> ListAsync(CancellationToken cancellationToken = default);

    Task<string?> AcceptAsync(int id, CancellationToken cancellationToken = default);

    Task<string?> DeclineAsync(int id, CancellationToken cancellationToken = default);
}
