using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SiteTrack.Data;
using SiteTrack.Models;
using SiteTrack.ViewModels;

namespace SiteTrack.Controllers;

public class HomeController : Controller
{
    private readonly SiteTrackDbContext _context;

    public HomeController(SiteTrackDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            ViewData["AuthenticatedRedirectPending"] = true;
        }

        bool dbConnected;
        try
        {
            dbConnected = await _context.Database.CanConnectAsync();
        }
        catch
        {
            dbConnected = false;
        }

        return View(new HomeOverviewViewModel
        {
            DatabaseConnected = dbConnected
        });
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
}
