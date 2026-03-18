using System.Diagnostics;
using ClaudeCodeGuide.Models;
using ClaudeCodeGuide.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeCodeGuide.Controllers;

public class HomeController(IArticleRepository articleRepository) : Controller
{
    public IActionResult Index()
    {
        var model = articleRepository.GetHomePage();
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
