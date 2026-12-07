using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Entities;
using SportsStore.Data;

namespace SportsStore.Services.Advertising;

public class AdvertisementService : IAdvertisementService
{
    private readonly ApplicationDbContext _db;

    public AdvertisementService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<IReadOnlyList<AdvertisementItem>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        return ListCore(_db.Advertisements.Where(ad => ad.IsActive), cancellationToken);
    }

    public Task<IReadOnlyList<AdvertisementItem>> ListAsync(CancellationToken cancellationToken = default)
    {
        return ListCore(_db.Advertisements, cancellationToken);
    }

    public async Task<string?> CreateAsync(AdvertisementDraft draft, CancellationToken cancellationToken = default)
    {
        var title = draft.Title.Trim();
        var message = draft.Message.Trim();
        var path = draft.TargetPath.Trim();

        if (title.Length is < 2 or > 80 || message.Length is < 10 or > 240 || !IsStorePath(path))
        {
            return "Enter a title, a short message, and a path inside the shop.";
        }

        var next = await _db.Advertisements.MaxAsync(ad => (int?)ad.SortOrder, cancellationToken) ?? 0;
        _db.Advertisements.Add(new Advertisement
        {
            Title = title,
            Message = message,
            TargetPath = path,
            IsActive = true,
            SortOrder = next + 1,
            CreatedOn = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<bool> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var updated = await _db.Advertisements
            .Where(ad => ad.Id == id && ad.IsActive)
            .ExecuteUpdateAsync(setters => setters.SetProperty(ad => ad.IsActive, false), cancellationToken);

        return updated == 1;
    }

    private static async Task<IReadOnlyList<AdvertisementItem>> ListCore(IQueryable<Advertisement> query, CancellationToken cancellationToken)
    {
        return await query
            .AsNoTracking()
            .OrderBy(ad => ad.SortOrder)
            .ThenBy(ad => ad.Id)
            .Select(ad => new AdvertisementItem
            {
                Id = ad.Id,
                Title = ad.Title,
                Message = ad.Message,
                TargetPath = ad.TargetPath,
                IsActive = ad.IsActive,
                SortOrder = ad.SortOrder
            })
            .ToListAsync(cancellationToken);
    }

    private static bool IsStorePath(string path)
    {
        return path.Length is >= 1 and <= 200
            && path.StartsWith('/')
            && !path.StartsWith("//")
            && !path.Contains(':')
            && !path.Contains(' ');
    }
}
