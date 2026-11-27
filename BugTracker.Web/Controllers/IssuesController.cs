using System.Security.Claims;
using BugTracker.Web.Data;
using BugTracker.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Web.Controllers;

public class IssuesController : Controller
{
    private readonly IIssueRepository _issues;

    public IssuesController(IIssueRepository issues) => _issues = issues;

    // GET /Issues?Search=...&Status=...&Page=2
    public IActionResult Index(IssueFilter filter)
    {
        filter.PageSize = 10;
        return View(new IssueListViewModel
        {
            Filter = filter,
            Results = _issues.Search(filter),
            Categories = _issues.GetActiveCategories()
        });
    }

    public IActionResult Details(int id)
    {
        var issue = _issues.GetById(id);
        if (issue is null) return NotFound();

        var userId = CurrentUserId();
        return View(new IssueDetailsViewModel
        {
            Issue = issue,
            Comments = _issues.GetComments(id),
            CanEdit = CanEdit(issue),
            HasVoted = userId is not null && _issues.HasVoted(id, userId.Value)
        });
    }

    [Authorize, HttpGet]
    public IActionResult Create()
    {
        return View(new IssueFormViewModel { Categories = _issues.GetActiveCategories() });
    }

    [Authorize, HttpPost]
    public IActionResult Create(IssueFormViewModel model)
    {
        model.Categories = _issues.GetActiveCategories();
        CheckCategory(model);
        if (!ModelState.IsValid) return View(model);

        var id = _issues.Create(new Issue
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            CategoryId = model.CategoryId!.Value,
            Priority = model.Priority,
            ReportedBy = CurrentUserId()!.Value
        });
        TempData["Message"] = "Your issue has been reported.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpGet]
    public IActionResult Edit(int id)
    {
        var issue = _issues.GetById(id);
        if (issue is null) return NotFound();
        if (!CanEdit(issue)) return Forbid();

        return View(new IssueFormViewModel
        {
            Title = issue.Title,
            Description = issue.Description,
            CategoryId = issue.CategoryId,
            Priority = issue.Priority,
            Categories = CategoriesFor(issue)
        });
    }

    [Authorize, HttpPost]
    public IActionResult Edit(int id, IssueFormViewModel model)
    {
        var issue = _issues.GetById(id);
        if (issue is null) return NotFound();
        if (!CanEdit(issue)) return Forbid(); // check again on post

        model.Categories = CategoriesFor(issue);
        CheckCategory(model);
        if (!ModelState.IsValid) return View(model);

        issue.Title = model.Title.Trim();
        issue.Description = model.Description.Trim();
        issue.CategoryId = model.CategoryId!.Value;
        issue.Priority = model.Priority;
        _issues.Update(issue);

        TempData["Message"] = "Issue updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public IActionResult ChangeStatus(int id, string status)
    {
        if (!IssueOptions.Statuses.Contains(status)) return BadRequest();
        if (_issues.GetById(id) is null) return NotFound();

        TempData["Message"] = _issues.ChangeStatus(id, status, CurrentUserId()!.Value)
            ? "Status updated."
            : "The issue already has that status.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin"), HttpPost]
    public IActionResult Delete(int id)
    {
        if (!_issues.Delete(id)) return NotFound();

        TempData["Message"] = "Issue deleted.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost]
    public IActionResult Comment(int id, string? body)
    {
        if (_issues.GetById(id) is null) return NotFound();

        body = body?.Trim();
        if (string.IsNullOrEmpty(body) || body.Length > 1000)
            TempData["Message"] = "A comment must be 1 to 1000 characters.";
        else
            _issues.AddComment(id, CurrentUserId()!.Value, body);

        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize, HttpPost]
    public IActionResult Support(int id)
    {
        if (_issues.GetById(id) is null) return NotFound();

        _issues.ToggleVote(id, CurrentUserId()!.Value);
        return RedirectToAction(nameof(Details), new { id });
    }

    private int? CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private bool CanEdit(Issue issue) =>
        User.IsInRole("Admin") || issue.ReportedBy == CurrentUserId();

    // An issue may keep its old category even after that category is switched off
    private List<Category> CategoriesFor(Issue issue)
    {
        var categories = _issues.GetActiveCategories();
        if (categories.All(c => c.CategoryId != issue.CategoryId))
            categories.Add(new Category { CategoryId = issue.CategoryId, Name = issue.CategoryName });
        return categories;
    }

    private void CheckCategory(IssueFormViewModel model)
    {
        if (model.CategoryId is not null &&
            model.Categories.All(c => c.CategoryId != model.CategoryId))
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Choose a valid category.");
        }
    }
}
