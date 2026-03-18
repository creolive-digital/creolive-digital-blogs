using ClaudeCodeGuide.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeCodeGuide.Controllers;

public class ArticlesController(IArticleRepository articleRepository) : Controller
{
    [HttpGet]
    public IActionResult Details(string slug)
    {
        var article = articleRepository.GetBySlug(slug);
        if (article is null)
        {
            return NotFound();
        }

        return View(article);
    }
}
