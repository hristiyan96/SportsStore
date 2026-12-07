using Microsoft.EntityFrameworkCore;
using SportsStore.Core.Entities;
using SportsStore.Core.Enums;
using SportsStore.Data;

namespace SportsStore.Services.Partnerships;

public class BrandOfferService : IBrandOfferService
{
    private readonly ApplicationDbContext _db;

    public BrandOfferService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string?> SubmitAsync(BrandOfferDraft draft, CancellationToken cancellationToken = default)
    {
        var name = draft.BrandName.Trim();
        var country = draft.Country.Trim();
        var contact = draft.ContactName.Trim();
        var email = draft.Email.Trim();
        var note = draft.Note.Trim();

        if (name.Length is < 2 or > 80 || country.Length is < 2 or > 80 || contact.Length is < 2 or > 120 || note.Length is < 10 or > 1000 || !IsEmail(email))
        {
            return "Check the brand, country, contact, email, and the note.";
        }

        var alreadyStocked = await _db.Brands.AnyAsync(brand => brand.Name == name, cancellationToken);
        var alreadyOffered = await _db.BrandOffers.AnyAsync(
            offer => offer.BrandName == name && offer.Status == BrandOfferStatus.Pending,
            cancellationToken);

        if (alreadyStocked || alreadyOffered)
        {
            return "That brand is already in the collection or waiting on a deal.";
        }

        _db.BrandOffers.Add(new BrandOffer
        {
            BrandName = name,
            Country = country,
            ContactName = contact,
            Email = email,
            Note = note,
            Status = BrandOfferStatus.Pending,
            CreatedOn = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(cancellationToken);
        return null;
    }

    public async Task<IReadOnlyList<BrandOfferRow>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _db.BrandOffers
            .AsNoTracking()
            .OrderByDescending(offer => offer.CreatedOn)
            .Select(offer => new BrandOfferRow
            {
                Id = offer.Id,
                BrandName = offer.BrandName,
                Country = offer.Country,
                ContactName = offer.ContactName,
                Email = offer.Email,
                Note = offer.Note,
                Status = offer.Status.ToString(),
                CreatedOn = offer.CreatedOn
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<string?> AcceptAsync(int id, CancellationToken cancellationToken = default)
    {
        var offer = await _db.BrandOffers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (offer is null)
        {
            return "That offer was not found.";
        }

        if (offer.Status != BrandOfferStatus.Pending)
        {
            return "That offer is already decided.";
        }

        if (await _db.Brands.AnyAsync(brand => brand.Name == offer.BrandName, cancellationToken))
        {
            return "That name is already used.";
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var brand = new Brand
        {
            Name = offer.BrandName,
            Country = offer.Country,
            IsActive = true,
            CreatedOn = DateTime.UtcNow
        };
        _db.Brands.Add(brand);
        await _db.SaveChangesAsync(cancellationToken);

        offer.Status = BrandOfferStatus.Accepted;
        offer.BrandId = brand.Id;
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task<string?> DeclineAsync(int id, CancellationToken cancellationToken = default)
    {
        var offer = await _db.BrandOffers.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (offer is null)
        {
            return "That offer was not found.";
        }

        if (offer.Status != BrandOfferStatus.Pending)
        {
            return "That offer is already decided.";
        }

        offer.Status = BrandOfferStatus.Declined;
        await _db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private static bool IsEmail(string email)
    {
        var at = email.IndexOf('@');
        return at > 0 && at < email.Length - 1 && email.IndexOf('.', at) > at + 1 && email.Length <= 160;
    }
}
