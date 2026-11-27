using System.ComponentModel.DataAnnotations;

namespace BugTracker.Web.Models;

public class RegisterViewModel
{
    [Required, StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8,
        ErrorMessage = "Password must be at least 8 characters.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The two passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class IssueFormViewModel
{
    [Required, StringLength(150, MinimumLength = 5,
        ErrorMessage = "Title must be 5 to 150 characters.")]
    public string Title { get; set; } = "";

    [Required, StringLength(4000, MinimumLength = 10,
        ErrorMessage = "Description must be 10 to 4000 characters.")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Choose a category."), Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Required, RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "Choose a valid priority.")]
    public string Priority { get; set; } = "Medium";

    // Filled by the controller to build the drop-down list
    public List<Category> Categories { get; set; } = new();
}

public class IssueListViewModel
{
    public IssueFilter Filter { get; set; } = new();
    public PagedIssues Results { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
}

public class IssueDetailsViewModel
{
    public Issue Issue { get; set; } = new();
    public List<Comment> Comments { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool HasVoted { get; set; }
}

public class DashboardViewModel
{
    public Dictionary<string, int> StatusCounts { get; set; } = new();
    public List<Issue> LatestIssues { get; set; } = new();
}
