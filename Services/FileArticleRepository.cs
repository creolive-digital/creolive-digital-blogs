using System.Text.Json;
using System.Text.RegularExpressions;
using ClaudeCodeGuide.Models;

namespace ClaudeCodeGuide.Services;

public class FileArticleRepository : IArticleRepository
{
    private readonly string _dataFilePath;
    private readonly string _articlesDirectory;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private readonly object _syncRoot = new();

    public FileArticleRepository(IWebHostEnvironment environment)
    {
        var appDataDirectory = Path.Combine(environment.ContentRootPath, "App_Data");
        _articlesDirectory = Path.Combine(appDataDirectory, "Articles");
        _dataFilePath = Path.Combine(appDataDirectory, "articles.json");

        Directory.CreateDirectory(appDataDirectory);
        Directory.CreateDirectory(_articlesDirectory);
        EnsureSeedData();
    }

    public HomePageViewModel GetHomePage()
    {
        var articles = LoadMetadata()
            .Where(article => article.IsPublished)
            .OrderBy(article => article.SortOrder)
            .ToList();

        return new HomePageViewModel
        {
            FeaturedArticles = articles
        };
    }

    public IReadOnlyList<ArticleMetadata> GetAll()
    {
        return LoadMetadata()
            .OrderBy(article => article.SortOrder)
            .ThenBy(article => article.Title)
            .ToList();
    }

    public ArticlePageViewModel? GetBySlug(string slug)
    {
        var normalizedSlug = NormalizeSlug(slug);
        var articles = LoadMetadata();
        var article = articles.FirstOrDefault(item =>
            item.IsPublished &&
            string.Equals(item.Slug, normalizedSlug, StringComparison.OrdinalIgnoreCase));

        if (article is null)
        {
            return null;
        }

        var htmlDocument = ReadArticleHtml(article.HtmlFileName);
        var (headContent, bodyContent) = SplitHtmlDocument(htmlDocument);

        return new ArticlePageViewModel
        {
            Article = article,
            HtmlHeadContent = headContent,
            HtmlBodyContent = bodyContent,
            RelatedArticles = articles
                .Where(item => item.IsPublished && item.Id != article.Id)
                .OrderBy(item => item.SortOrder)
                .ToList()
        };
    }

    public ArticleEditorViewModel? GetForEdit(Guid id)
    {
        var article = LoadMetadata().FirstOrDefault(item => item.Id == id);
        if (article is null)
        {
            return null;
        }

        return new ArticleEditorViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Summary = article.Summary,
            Slug = article.Slug,
            SortOrder = article.SortOrder,
            IsPublished = article.IsPublished,
            HtmlContent = ReadArticleHtml(article.HtmlFileName)
        };
    }

    public void Create(ArticleEditorViewModel model)
    {
        lock (_syncRoot)
        {
            var articles = LoadMetadata();
            var id = Guid.NewGuid();
            var slug = EnsureUniqueSlug(articles, model.Slug, null);
            var htmlFileName = $"{id:N}.html";

            articles.Add(new ArticleMetadata
            {
                Id = id,
                Title = model.Title.Trim(),
                Summary = model.Summary.Trim(),
                Slug = slug,
                HtmlFileName = htmlFileName,
                SortOrder = model.SortOrder,
                IsPublished = model.IsPublished,
                UpdatedUtc = DateTime.UtcNow
            });

            NormalizeOrder(articles);
            File.WriteAllText(Path.Combine(_articlesDirectory, htmlFileName), model.HtmlContent.Trim());
            SaveMetadata(articles);
        }
    }

    public void Update(Guid id, ArticleEditorViewModel model)
    {
        lock (_syncRoot)
        {
            var articles = LoadMetadata();
            var article = articles.FirstOrDefault(item => item.Id == id);
            if (article is null)
            {
                return;
            }

            article.Title = model.Title.Trim();
            article.Summary = model.Summary.Trim();
            article.Slug = EnsureUniqueSlug(articles, model.Slug, id);
            article.SortOrder = model.SortOrder;
            article.IsPublished = model.IsPublished;
            article.UpdatedUtc = DateTime.UtcNow;

            NormalizeOrder(articles);
            File.WriteAllText(Path.Combine(_articlesDirectory, article.HtmlFileName), model.HtmlContent.Trim());
            SaveMetadata(articles);
        }
    }

    public void Delete(Guid id)
    {
        lock (_syncRoot)
        {
            var articles = LoadMetadata();
            var article = articles.FirstOrDefault(item => item.Id == id);
            if (article is null)
            {
                return;
            }

            articles.Remove(article);
            var articlePath = Path.Combine(_articlesDirectory, article.HtmlFileName);
            if (File.Exists(articlePath))
            {
                File.Delete(articlePath);
            }

            NormalizeOrder(articles);
            SaveMetadata(articles);
        }
    }

    public void Move(Guid id, int direction)
    {
        lock (_syncRoot)
        {
            var articles = LoadMetadata()
                .OrderBy(item => item.SortOrder)
                .ToList();

            var index = articles.FindIndex(item => item.Id == id);
            var newIndex = index + direction;
            if (index < 0 || newIndex < 0 || newIndex >= articles.Count)
            {
                return;
            }

            (articles[index], articles[newIndex]) = (articles[newIndex], articles[index]);
            NormalizeOrder(articles);
            SaveMetadata(articles);
        }
    }

    private List<ArticleMetadata> LoadMetadata()
    {
        if (!File.Exists(_dataFilePath))
        {
            return [];
        }

        var json = File.ReadAllText(_dataFilePath);
        return JsonSerializer.Deserialize<List<ArticleMetadata>>(json) ?? [];
    }

    private void SaveMetadata(List<ArticleMetadata> articles)
    {
        var json = JsonSerializer.Serialize(articles.OrderBy(item => item.SortOrder), _jsonOptions);
        File.WriteAllText(_dataFilePath, json);
    }

    private string ReadArticleHtml(string htmlFileName)
    {
        var path = Path.Combine(_articlesDirectory, htmlFileName);
        return File.Exists(path) ? File.ReadAllText(path) : "<p>Article content is missing.</p>";
    }

    private static void NormalizeOrder(List<ArticleMetadata> articles)
    {
        var ordered = articles
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i + 1;
        }
    }

    private void EnsureSeedData()
    {
        lock (_syncRoot)
        {
            if (File.Exists(_dataFilePath))
            {
                return;
            }

            var seedArticles = new List<(ArticleMetadata Meta, string Html)>
            {
                CreateSeedArticle(
                    "How to Install Claude Code",
                    "Install Claude Code, verify the CLI, and prepare your machine for daily work.",
                    "how-to-install-claude-code",
                    1,
                    """
                    <section>
                        <h2>1. Prepare your machine</h2>
                        <p>Install the required runtime for your operating system and confirm you can use a modern terminal such as PowerShell, Windows Terminal, or a Unix shell.</p>
                    </section>
                    <section>
                        <h2>2. Install Claude Code</h2>
                        <p>Follow the official Claude Code installation guide for your platform. Once installation finishes, reopen the terminal so the command is available on your <code>PATH</code>.</p>
                    </section>
                    <section>
                        <h2>3. Verify the installation</h2>
                        <p>Run the version command and confirm the CLI responds correctly. If the command is not found, restart the terminal and verify the installation location.</p>
                    </section>
                    <section>
                        <h2>4. Sign in and test</h2>
                        <p>Authenticate with your Claude account, then open a small test folder and ask Claude Code to inspect the files so you know the environment is working.</p>
                    </section>
                    """
                ),
                CreateSeedArticle(
                    "How to Start With Claude Code in a New Project",
                    "A practical flow for creating a new project with Claude Code from an empty folder.",
                    "how-to-start-with-claude-code-in-a-new-project",
                    2,
                    """
                    <section>
                        <h2>1. Create a clean project folder</h2>
                        <p>Start from an empty directory so Claude Code can understand the project boundaries and generate the initial structure without unrelated files.</p>
                    </section>
                    <section>
                        <h2>2. Define the goal</h2>
                        <p>Write a short project brief that covers the stack, features, constraints, and expected outputs. This gives Claude Code the right operating context from the first prompt.</p>
                    </section>
                    <section>
                        <h2>3. Scaffold deliberately</h2>
                        <p>Ask Claude Code to inspect the folder, choose the right starter template, and create the initial structure. Review the result before moving to the next feature.</p>
                    </section>
                    <section>
                        <h2>4. Build feature by feature</h2>
                        <p>Move in small increments: setup, first screen or endpoint, data flow, tests, polish. Short cycles keep the output reviewable and reduce rework.</p>
                    </section>
                    """
                ),
                CreateSeedArticle(
                    "How to Start With Claude Code in an Existing Project",
                    "Bring Claude Code into a live codebase without losing structure, conventions, or safety.",
                    "how-to-start-with-claude-code-in-an-existing-project",
                    3,
                    """
                    <section>
                        <h2>1. Let Claude read before it writes</h2>
                        <p>Begin by asking Claude Code to inspect the repository, the build system, and the main entry points. It should understand the project before changing anything.</p>
                    </section>
                    <section>
                        <h2>2. Share the local rules</h2>
                        <p>Point to important conventions, deployment constraints, coding standards, and folders that must not be touched. This prevents avoidable regressions.</p>
                    </section>
                    <section>
                        <h2>3. Start with a bounded task</h2>
                        <p>Use a bug fix, one new screen, or a single integration as the first assignment. Tight scope makes it easier to validate how Claude Code works with the repo.</p>
                    </section>
                    <section>
                        <h2>4. Review diffs carefully</h2>
                        <p>Check the modified files, run the test/build commands, and confirm the architecture still matches your expectations before merging more changes.</p>
                    </section>
                    """
                ),
                CreateSeedArticle(
                    "Claude Code Best Practices",
                    "The habits that keep Claude Code fast, accurate, and predictable in real projects.",
                    "claude-code-best-practices",
                    4,
                    """
                    <section>
                        <h2>Use specific prompts</h2>
                        <p>State the task, target files, constraints, and acceptance criteria. Clear prompts consistently produce better output than broad requests.</p>
                    </section>
                    <section>
                        <h2>Prefer small iterations</h2>
                        <p>Ask for one meaningful change at a time, verify the result, then continue. This keeps the project stable and makes debugging straightforward.</p>
                    </section>
                    <section>
                        <h2>Always verify locally</h2>
                        <p>Run builds, tests, and smoke checks after important edits. Claude Code accelerates work, but verification still belongs in your process.</p>
                    </section>
                    <section>
                        <h2>Keep project context current</h2>
                        <p>When the requirements change, tell Claude Code. Updated constraints and exact goals are more useful than assuming previous prompts still apply.</p>
                    </section>
                    """
                )
            };

            foreach (var article in seedArticles)
            {
                File.WriteAllText(Path.Combine(_articlesDirectory, article.Meta.HtmlFileName), article.Html);
            }

            SaveMetadata(seedArticles.Select(item => item.Meta).ToList());
        }
    }

    private static (ArticleMetadata Meta, string Html) CreateSeedArticle(
        string title,
        string summary,
        string slug,
        int sortOrder,
        string html)
    {
        var id = Guid.NewGuid();

        return (
            new ArticleMetadata
            {
                Id = id,
                Title = title,
                Summary = summary,
                Slug = slug,
                HtmlFileName = $"{id:N}.html",
                SortOrder = sortOrder,
                IsPublished = true,
                UpdatedUtc = DateTime.UtcNow
            },
            html.Trim());
    }

    private static string EnsureUniqueSlug(IEnumerable<ArticleMetadata> articles, string input, Guid? currentId)
    {
        var baseSlug = NormalizeSlug(input);
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "article";
        }

        var existing = articles
            .Where(item => item.Id != currentId)
            .Select(item => item.Slug)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var slug = baseSlug;
        var counter = 2;
        while (existing.Contains(slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private static string NormalizeSlug(string value)
    {
        var slug = value.Trim().ToLowerInvariant();
        slug = Regex.Replace(slug, @"[^a-z0-9]+", "-");
        slug = Regex.Replace(slug, @"-{2,}", "-").Trim('-');
        return slug;
    }

    private static (string HeadContent, string BodyContent) SplitHtmlDocument(string html)
    {
        if (!Regex.IsMatch(html, @"<html[\s>]", RegexOptions.IgnoreCase))
        {
            return (string.Empty, html);
        }

        var headMatch = Regex.Match(
            html,
            @"<head[^>]*>(.*?)</head>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        var bodyMatch = Regex.Match(
            html,
            @"<body[^>]*>(.*?)</body>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        var headContent = headMatch.Success ? SanitizeHeadContent(headMatch.Groups[1].Value) : string.Empty;
        var bodyContent = bodyMatch.Success ? bodyMatch.Groups[1].Value.Trim() : html;

        return (headContent, bodyContent);
    }

    private static string SanitizeHeadContent(string headContent)
    {
        var sanitized = Regex.Replace(headContent, @"<title[^>]*>.*?</title>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        sanitized = Regex.Replace(sanitized, @"<meta[^>]*charset[^>]*>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        sanitized = Regex.Replace(sanitized, @"<meta[^>]*name\s*=\s*[""']viewport[""'][^>]*>", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Singleline);
        return sanitized.Trim();
    }
}
