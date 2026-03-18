namespace ClaudeCodeGuide.Models;

public class ArticlePageViewModel
{
    public ArticleMetadata Article { get; set; } = new();
    public string HtmlHeadContent { get; set; } = string.Empty;
    public string HtmlBodyContent { get; set; } = string.Empty;
    public IReadOnlyList<ArticleMetadata> RelatedArticles { get; set; } = [];
}
