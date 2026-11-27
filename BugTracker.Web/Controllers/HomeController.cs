using BugTracker.Web.Data;
using BugTracker.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace BugTracker.Web.Controllers;

public class HomeController : Controller
{
    private readonly IIssueRepository _issues;

    public HomeController(IIssueRepository issues) => _issues = issues;

    public IActionResult Index()
    {
        return View(new DashboardViewModel
        {
            StatusCounts = _issues.GetStatusCounts(),
            LatestIssues = _issues.Search(new IssueFilter { PageSize = 5 }).Items
        });
    }

    [IgnoreAntiforgeryToken]
    public IActionResult Error() => View();
}
