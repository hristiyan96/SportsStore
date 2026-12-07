using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SportsStore.Services.Advertising;
using SportsStore.Services.Catalog;
using SportsStore.Web.Models;

namespace SportsStore.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ICatalogService _catalog;
    private readonly IAdvertisementService _ads;

    public HomeController(ILogger<HomeController> logger, ICatalogService catalog, IAdvertisementService ads)
    {
        _logger = logger;
        _catalog = catalog;
        _ads = ads;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(new HomePage
        {
            Products = await _catalog.ListActiveAsync(cancellationToken),
            Advertisements = await _ads.ListActiveAsync(cancellationToken)
        });
    }

    public IActionResult About()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code)
    {
        if (code == 404)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return View("NotFound");
        }

        Response.StatusCode = code > 0 ? code : StatusCodes.Status404NotFound;
        return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
