
using MED.Models;
using MED.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MED.Controllers;

[Authorize(Roles = "Employee")]
public class NoticesController(MedDbContext db) : Controller
{
    public async Task<IActionResult> Index(
        string? keyword,
        string? type,
        string? device,
        DateTime? startDate,
        DateTime? endDate,
        string? sortOrder,
        int? recallClass,
        string? manufacturer,
        int page = 1)
    {
        const int pageSize = 20;

        // Normalize search inputs
        keyword = keyword?.Trim();
        type = type?.Trim();
        device = device?.Trim();
        manufacturer = manufacturer?.Trim();

        sortOrder = sortOrder == "oldest"
            ? "oldest"
            : "newest";

        // Preserve selected filters
        ViewBag.Keyword = keyword;
        ViewBag.Type = type;
        ViewBag.Device = device;

        ViewBag.StartDate =
            startDate?.ToString("yyyy-MM-dd");

        ViewBag.EndDate =
            endDate?.ToString("yyyy-MM-dd");

        ViewBag.SortOrder = sortOrder;
        ViewBag.RecallClass = recallClass;
        ViewBag.Manufacturer = manufacturer;

        ViewBag.Page = 1;
        ViewBag.TotalPages = 1;
        ViewBag.TotalCount = 0;

        // Read notices directly from SQLite
        var query = db.Notices.AsNoTracking();

        // Available medical devices
        ViewBag.Devices = await query
            .Select(n => n.Device)
            .Where(s => s != "")
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync();

        // Available manufacturers
        ViewBag.Manufacturers = await query
            .Where(n => n.FirmName != null &&
                        n.FirmName != "")
            .Select(n => n.FirmName!)
            .Distinct()
            .OrderBy(s => s)
            .ToListAsync();

        // Validate search inputs
        if (!ModelState.IsValid ||
            (recallClass.HasValue &&
             (recallClass < 1 || recallClass > 3)))
        {
            ViewBag.SearchError =
                "Please enter valid search filter values.";

            return View(new List<Notice>());
        }

        // Validate date range
        if (startDate.HasValue &&
            endDate.HasValue &&
            startDate.Value.Date > endDate.Value.Date)
        {
            ViewBag.SearchError =
                "Start date cannot be later than end date.";

            return View(new List<Notice>());
        }

        // Keyword search
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            // Treat SQL LIKE wildcard characters literally.
            var pattern = "%" +
                keyword
                    .Replace("\\", "\\\\")
                    .Replace("%", "\\%")
                    .Replace("_", "\\_")
                + "%";

            query = query.Where(n =>
                EF.Functions.Like(
                    n.Title, pattern, "\\") ||

                EF.Functions.Like(
                    n.Device, pattern, "\\") ||

                EF.Functions.Like(
                    n.Description, pattern, "\\") ||

                EF.Functions.Like(
                    n.RecallNumber!, pattern, "\\") ||

                EF.Functions.Like(
                    n.FirmName!, pattern, "\\") ||

                EF.Functions.Like(
                    n.ProductCode!, pattern, "\\") ||

                EF.Functions.Like(
                    n.ProductDescription!, pattern, "\\"));
        }

        // Notice type filter
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(n =>
                EF.Functions.Collate(
                    n.Type, "NOCASE") == type);
        }

        // Medical device filter
        if (!string.IsNullOrWhiteSpace(device))
        {
            query = query.Where(n =>
                EF.Functions.Collate(
                    n.Device, "NOCASE") == device);
        }

        // Manufacturer filter
        if (!string.IsNullOrWhiteSpace(manufacturer))
        {
            query = query.Where(n =>
                EF.Functions.Collate(
                    n.FirmName!, "NOCASE") == manufacturer);
        }

        // FDA recall classification filter
        if (recallClass.HasValue)
        {
            query = query.Where(n =>
                n.RecallClass == recallClass);
        }

        // Start date filter
        if (startDate.HasValue)
        {
            query = query.Where(n =>
                n.Date.Date >= startDate.Value.Date);
        }

        // End date filter
        if (endDate.HasValue)
        {
            query = query.Where(n =>
                n.Date.Date <= endDate.Value.Date);
        }

        // Calculate pagination
        var total = await query.CountAsync();

        var pages = Math.Max(
            1,
            (int)Math.Ceiling(
                total / (double)pageSize));

        page = Math.Clamp(page, 1, pages);

        ViewBag.Page = page;
        ViewBag.TotalPages = pages;
        ViewBag.TotalCount = total;

        // Sort results
        var ordered = sortOrder == "oldest"
            ? query.OrderBy(n => n.Date)
                   .ThenBy(n => n.Id)
            : query.OrderByDescending(n => n.Date)
                   .ThenBy(n => n.Id);

        // Retrieve only the current page
        var notices = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return View(notices);
    }
}