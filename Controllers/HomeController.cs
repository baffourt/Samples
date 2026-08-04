using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using LetterGeneratorApp.Models;
using LetterGeneratorApp.Services;

namespace LetterGeneratorApp.Controllers;

public class HomeController : Controller
{
    private readonly ITemplateService _templateService;

    public HomeController(ITemplateService templateService)
    {
        _templateService = templateService;
    }

    public async Task<IActionResult> Index()
    {
        var templates = await _templateService.GetAllTemplatesAsync();
        return View(templates);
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
