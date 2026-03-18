using System.ComponentModel.DataAnnotations;

namespace ClaudeCodeGuide.Models;

public class ArticleEditorViewModel
{
    public Guid? Id { get; set; }

    [Required]
    [MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(160)]
    public string Summary { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    public string Slug { get; set; } = string.Empty;

    [Range(1, 999)]
    public int SortOrder { get; set; } = 1;

    public bool IsPublished { get; set; } = true;

    [Required]
    public string HtmlContent { get; set; } = string.Empty;
}
