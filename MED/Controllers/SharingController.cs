
using MED.Models;
using MED.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MED.Controllers;

[Authorize(Roles = "Employee")]
public class SharingController(MedStore store) : Controller
{
    private int UserId =>
        int.Parse(
            User.FindFirstValue(
                ClaimTypes.NameIdentifier)!);

    // Display available customers and sharing status.
    public IActionResult Index(int findingId)
    {
        var employeeId = UserId;

        var result = store.Read(d =>
        {
            var finding = d.Findings.FirstOrDefault(f =>
                f.Id == findingId &&
                f.EmployeeId == employeeId);

            var customers = d.Users
                .Where(u => u.Role == "Customer")
                .OrderBy(u => u.Name)
                .ToList();

            var sharedCustomerIds = d.Shares
                .Where(s => s.FindingId == findingId)
                .Select(s => s.CustomerId)
                .ToHashSet();

            return new
            {
                Finding = finding,
                Customers = customers,
                SharedCustomerIds = sharedCustomerIds
            };
        });

        if (result.Finding == null)
        {
            return NotFound();
        }

        ViewBag.FindingId = findingId;

        ViewBag.FindingTitle =
            result.Finding.Title;

        ViewBag.SharedCustomerIds =
            result.SharedCustomerIds;

        return View(result.Customers);
    }

    // Share an owned finding with a registered customer.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Share(
        int findingId,
        int customerId)
    {
        if (!ModelState.IsValid ||
            findingId <= 0 ||
            customerId <= 0)
        {
            return BadRequest(
                "Invalid finding or customer.");
        }

        var employeeId = UserId;

        var result = store.Change(d =>
        {
            // Verify finding ownership.
            var finding = d.Findings.FirstOrDefault(f =>
                f.Id == findingId &&
                f.EmployeeId == employeeId);

            if (finding == null)
            {
                return "not-found";
            }

            // Verify customer account and role.
            var customer = d.Users.FirstOrDefault(u =>
                u.Id == customerId &&
                u.Role == "Customer");

            if (customer == null)
            {
                return "invalid-customer";
            }

            // Prevent duplicate sharing.
            if (d.Shares.Any(s =>
                s.FindingId == findingId &&
                s.CustomerId == customerId))
            {
                return "already-shared";
            }

            // Create the sharing record.
            d.Shares.Add(new FindingShare
            {
                Id = MedStore.Next(
                    d.Shares,
                    s => s.Id),

                FindingId = findingId,

                CustomerId = customerId
            });

            return "success";
        });

        switch (result)
        {
            case "not-found":

                return NotFound();

            case "invalid-customer":

                TempData["SharingError"] =
                    "Please select a valid customer account.";

                break;

            case "already-shared":

                TempData["SharingError"] =
                    "This finding has already been shared " +
                    "with the selected customer.";

                break;

            case "success":

                TempData["SharingSuccess"] =
                    "Finding shared successfully.";

                break;
        }

        return RedirectToAction(
            nameof(Index),
            new { findingId });
    }
}
