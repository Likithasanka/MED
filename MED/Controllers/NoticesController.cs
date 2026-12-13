
using MED.Models;
using MED.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MED.Controllers;

[Authorize(Roles = "Employee")]
public class NoticesController(MedStore store) : Controller
{
    public IActionResult Index(
        string? keyword,
        string? type,
        string? device,
        DateTime? startDate,
        DateTime? endDate,
        string? sortOrder)
    {
        // Normalize search inputs

        keyword = keyword?.Trim();
        type = type?.Trim();
        device = device?.Trim();

        sortOrder = sortOrder == "oldest"
            ? "oldest"
            : "newest";

        // Preserve selected filters

        ViewBag.Keyword = keyword;
        ViewBag.Type = type;
        ViewBag.Device = device;
        ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
        ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
        ViewBag.SortOrder = sortOrder;

        // Get available medical devices

        ViewBag.Devices = store.Read(d =>
            d.Notices
                .Select(n => n.Device)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name)
                .ToList()
        );

        // Validate search inputs

        if (!ModelState.IsValid)
        {
            ViewBag.SearchError =
                "Please enter valid search filter values.";

            return View(new List<Notice>());
        }

        // Validate selected date range

        if (startDate.HasValue &&
            endDate.HasValue &&
            startDate.Value.Date > endDate.Value.Date)
        {
            ViewBag.SearchError =
                "Start date cannot be later than end date.";

            return View(new List<Notice>());
        }

        // Apply search filters

        var notices = store.Read(d =>
        {
            IEnumerable<Notice> query = d.Notices;

            // Keyword search

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(n =>
                    n.Title.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    n.Device.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    n.Description.Contains(
                        keyword,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            // Notice type filter

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(n =>
                    string.Equals(
                        n.Type,
                        type,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            // Medical device filter

            if (!string.IsNullOrWhiteSpace(device))
            {
                query = query.Where(n =>
                    string.Equals(
                        n.Device,
                        device,
                        StringComparison.OrdinalIgnoreCase
                    )
                );
            }

            // Start date filter

            if (startDate.HasValue)
            {
                query = query.Where(n =>
                    n.Date.Date >= startDate.Value.Date
                );
            }

            // End date filter

            if (endDate.HasValue)
            {
                query = query.Where(n =>
                    n.Date.Date <= endDate.Value.Date
                );
            }

            // Sort search results

            query = sortOrder == "oldest"
                ? query.OrderBy(n => n.Date)
                       .ThenBy(n => n.Id)
                : query.OrderByDescending(n => n.Date)
                       .ThenBy(n => n.Id);

            return query.ToList();
        });

        return View(notices);
    }
}
