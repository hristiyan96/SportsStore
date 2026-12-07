using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsStore.Data.Seeding;
using SportsStore.Services.Partnerships;

namespace SportsStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeeder.AdministratorRole)]
public class BrandOffersController : Controller
{
    private readonly IBrandOfferService _offers;

    public BrandOffersController(IBrandOfferService offers)
    {
        _offers = offers;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Error"] = TempData["OfferError"] as string;
        return View(await _offers.ListAsync(cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id, CancellationToken cancellationToken)
    {
        var error = await _offers.AcceptAsync(id, cancellationToken);
        if (error is not null)
        {
            TempData["OfferError"] = error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline(int id, CancellationToken cancellationToken)
    {
        var error = await _offers.DeclineAsync(id, cancellationToken);
        if (error is not null)
        {
            TempData["OfferError"] = error;
        }

        return RedirectToAction(nameof(Index));
    }
}
