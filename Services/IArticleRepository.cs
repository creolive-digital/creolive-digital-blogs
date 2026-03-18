using ClaudeCodeGuide.Models;

namespace ClaudeCodeGuide.Services;

public interface IArticleRepository
{
    HomePageViewModel GetHomePage();
    IReadOnlyList<ArticleMetadata> GetAll();
    ArticlePageViewModel? GetBySlug(string slug);
    ArticleEditorViewModel? GetForEdit(Guid id);
    void Create(ArticleEditorViewModel model);
    void Update(Guid id, ArticleEditorViewModel model);
    void Delete(Guid id);
    void Move(Guid id, int direction);
}
