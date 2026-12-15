
using MED.Models;
using MED.Services;
using MED.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MED.Controllers;

[Authorize(Roles = "Employee")]
public class FindingsController(
    MedStore store,
    MedDbContext db) : Controller
{
    private int UserId =>
        int.Parse(
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)!);

    // Search and sort employee findings.
    public async Task<IActionResult> Index(
        string? keyword,
        string? sortOrder)
    {
        keyword = keyword?.Trim();

        sortOrder = sortOrder switch
        {
            "oldest" => "oldest",
            "title" => "title",
            _ => "newest"
        };

        ViewBag.Keyword = keyword;
        ViewBag.SortOrder = sortOrder;

        // Restrict results to the current employee.
        var query = db.Findings
            .AsNoTracking()
            .Where(f => f.EmployeeId == UserId);

        ViewBag.TotalFindings =
            await query.CountAsync();

        // Search finding title and summary.
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pattern = "%" +
                keyword
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_")
                + "%";

            query = query.Where(f =>
                EF.Functions.Like(
                    f.Title, pattern, "\\") ||

                EF.Functions.Like(
                    f.Summary, pattern, "\\"));
        }

        // Apply selected sorting.
        query = sortOrder switch
        {
            "oldest" => query
                .OrderBy(f => f.UpdatedAt)
                .ThenBy(f => f.Id),

            "title" => query
                .OrderBy(f => f.Title)
                .ThenBy(f => f.Id),

            _ => query
                .OrderByDescending(f => f.UpdatedAt)
                .ThenBy(f => f.Id)
        };

        var findings = await query.ToListAsync();

        return View(findings);
    }

    // Display finding creation page.
    public IActionResult Create(int reviewId)
    {
        var r = store.Read(d =>
            d.Reviews.FirstOrDefault(x =>
                x.Id == reviewId &&
                x.EmployeeId == UserId));

        if (r == null)
        {
            return NotFound();
        }

        ViewBag.Review = r;

        return View();
    }

    // Create a new finding.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(
        int reviewId,
        string title,
        string summary)
    {
        if (string.IsNullOrWhiteSpace(title) ||
            title.Length > 120 ||
            summary?.Length > 3000)
        {
            return BadRequest();
        }

        var ok = store.Change(d =>
        {
            if (!d.Reviews.Any(r =>
                    r.Id == reviewId &&
                    r.EmployeeId == UserId))
            {
                return false;
            }

            d.Findings.Add(new Finding
            {
                Id = MedStore.Next(
                    d.Findings,
                    f => f.Id),

                EmployeeId = UserId,

                ReviewId = reviewId,

                Title = title.Trim(),

                Summary = summary?.Trim() ?? ""
            });

            return true;
        });

        if (!ok)
        {
            return Forbid();
        }

        TempData["FindingSuccess"] =
            "Finding created successfully.";

        return RedirectToAction("Index");
    }

    // Display details of an owned finding.
    public IActionResult Details(int id)
    {
        var f = store.Read(d =>
            d.Findings.FirstOrDefault(x =>
                x.Id == id &&
                x.EmployeeId == UserId));

        if (f == null)
        {
            return NotFound();
        }

        return View(f);
    }
}
