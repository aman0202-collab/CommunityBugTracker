namespace BugTracker.Web.Models;

/// <summary>The allowed values. They match the CHECK constraints in the database.</summary>
public static class IssueOptions
{
    public static readonly string[] Priorities = { "Low", "Medium", "High", "Critical" };
    public static readonly string[] Statuses = { "Open", "In Progress", "Resolved", "Closed" };

    /// <summary>Turns "In Progress" into "in-progress" for use in CSS class names.</summary>
    public static string CssName(string value) => value.ToLowerInvariant().Replace(' ', '-');

    /// <summary>First letter of a name, shown in the round avatar (works for Hindi too).</summary>
    public static string Initial(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "?" : System.Globalization.StringInfo.GetNextTextElement(name.Trim());
}

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
}

public class Issue
{
    public int IssueId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Priority { get; set; } = "Medium";
    public string Status { get; set; } = "Open";
    public int ReportedBy { get; set; }
    public string ReporterName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int VoteCount { get; set; }
}

public class Comment
{
    public string AuthorName { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class IssueFilter
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public int? CategoryId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class PagedIssues
{
    public List<Issue> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
}
