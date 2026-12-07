using Microsoft.AspNetCore.Mvc;
using SportsStore.Services.Partnerships;
using SportsStore.Web.Models;

namespace SportsStore.Web.Controllers;

public class PartnershipsController : Controller
{
    private readonly IBrandOfferService _offers;

    public PartnershipsController(IBrandOfferService offers)
    {
        _offers = offers;
    }

    public IActionResult Index()
    {
        ViewData["Sent"] = TempData["OfferSent"] as string;
        return View(new BrandOfferForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(BrandOfferForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var error = await _offers.SubmitAsync(form.ToDraft(), cancellationToken);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(form);
        }

        TempData["OfferSent"] = form.BrandName.Trim();
        return RedirectToAction(nameof(Index));
    }
}
