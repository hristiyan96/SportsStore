using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportsStore.Data.Seeding;
using SportsStore.Services.Advertising;
using SportsStore.Web.Models;

namespace SportsStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeeder.AdministratorRole)]
public class AdvertisementsController : Controller
{
    private readonly IAdvertisementService _ads;

    public AdvertisementsController(IAdvertisementService ads)
    {
        _ads = ads;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["Error"] = TempData["AdError"] as string;
        return View(await _ads.ListAsync(cancellationToken));
    }

    public IActionResult Create()
    {
        return View(new AdvertisementForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdvertisementForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var error = await _ads.CreateAsync(form.ToDraft(), cancellationToken);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(form);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        if (!await _ads.DeactivateAsync(id, cancellationToken))
        {
            TempData["AdError"] = "That advertisement is already hidden.";
        }

        return RedirectToAction(nameof(Index));
    }
}
