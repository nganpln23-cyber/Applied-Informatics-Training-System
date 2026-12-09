using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AppliedInformaticsTraining.Web.Models;

namespace AppliedInformaticsTraining.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(string? id = null)
    {
        return View(new ErrorViewModel { RequestId = id ?? Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}