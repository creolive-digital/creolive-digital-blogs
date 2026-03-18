using System.Security.Claims;
using ClaudeCodeGuide.Models;
using ClaudeCodeGuide.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeCodeGuide.Controllers;

[Route("cd-admin")]
public class AdminController(IArticleRepository articleRepository) : Controller
{
    private const string AdminUsername = "admin";
    private const string AdminPassword = "ClaudeGuide@2026";

    [AllowAnonymous]
    [HttpGet("")]
    public IActionResult Entry()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Index));
        }

        return View(new AdminLoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!string.Equals(model.Username, AdminUsername, StringComparison.Ordinal) ||
            !string.Equals(model.Password, AdminPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, AdminUsername)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet("dashboard")]
    public IActionResult Index()
    {
        var model = new AdminDashboardViewModel
        {
            Articles = articleRepository.GetAll()
        };

        return View(model);
    }

    [Authorize]
    [HttpGet("articles/new")]
    public IActionResult Create()
    {
        var model = new ArticleEditorViewModel
        {
            SortOrder = articleRepository.GetAll().Count + 1,
            IsPublished = true,
            HtmlContent = """
                <section>
                    <h2>Your new article heading</h2>
                    <p>Write the article body here using HTML.</p>
                </section>
                """
        };

        return View("Edit", model);
    }

    [Authorize]
    [HttpPost("articles/new")]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ArticleEditorViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Edit", model);
        }

        articleRepository.Create(model);
        TempData["StatusMessage"] = "Article created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpGet("articles/{id:guid}/edit")]
    public IActionResult Edit(Guid id)
    {
        var article = articleRepository.GetForEdit(id);
        if (article is null)
        {
            return NotFound();
        }

        return View(article);
    }

    [Authorize]
    [HttpPost("articles/{id:guid}/edit")]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Guid id, ArticleEditorViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        articleRepository.Update(id, model);
        TempData["StatusMessage"] = "Article updated.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost("articles/{id:guid}/delete")]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id)
    {
        articleRepository.Delete(id);
        TempData["StatusMessage"] = "Article removed.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost("articles/{id:guid}/move-up")]
    [ValidateAntiForgeryToken]
    public IActionResult MoveUp(Guid id)
    {
        articleRepository.Move(id, -1);
        return RedirectToAction(nameof(Index));
    }

    [Authorize]
    [HttpPost("articles/{id:guid}/move-down")]
    [ValidateAntiForgeryToken]
    public IActionResult MoveDown(Guid id)
    {
        articleRepository.Move(id, 1);
        return RedirectToAction(nameof(Index));
    }
}
