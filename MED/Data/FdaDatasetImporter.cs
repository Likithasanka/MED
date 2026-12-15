
using System.Globalization;
using ClosedXML.Excel;
using MED.Models;
using Microsoft.EntityFrameworkCore;

namespace MED.Data;

public static class FdaDatasetImporter
{
    public static async Task<int> ImportAsync(
        MedDbContext db,
        string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                "FDA dataset file was not found.",
                filePath);
        }

        using var workbook = new XLWorkbook(filePath);

        var worksheet = workbook.Worksheet("Sheet1");

        ValidateHeaders(worksheet);

        var notices = new List<Notice>();

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            var recallNumber = ReadText(row.Cell(6));

            // Skip rows without a recall reference.
            if (string.IsNullOrWhiteSpace(recallNumber))
            {
                continue;
            }

            var productCodeName = ReadText(row.Cell(3));
            var tradeName = ReadText(row.Cell(8));
            var productDescription = ReadText(row.Cell(7));
            var recallReason = ReadText(row.Cell(15));

            var classificationDate = ReadDate(row.Cell(10));
            var postedDate = ReadDate(row.Cell(11));
            var terminationDate = ReadDate(row.Cell(12));

            var recallClass = ReadRecallClass(row.Cell(9));

            var noticeDate = postedDate ?? classificationDate
                ?? throw new InvalidDataException(
                    $"Missing notice date at row {row.RowNumber()}.");

            var notice = new Notice
            {
                Title = tradeName
                    ?? productCodeName
                    ?? recallNumber,

                Device = productCodeName
                    ?? "Unknown device",

                Type = "Recall",

                Description = recallReason
                    ?? productDescription
                    ?? "",

                Date = noticeDate,

                ProductCode = ReadText(row.Cell(2)),

                ProductCodeName = productCodeName,

                RegulationNumber = ReadText(row.Cell(4)),

                WebAddress = ReadText(row.Cell(5)),

                RecallNumber = recallNumber,

                ProductDescription = productDescription,

                TradeName = tradeName,

                RecallClass = recallClass,

                ClassificationDate = classificationDate,

                PostedInternetDate = postedDate,

                TerminationDate = terminationDate,

                FeiNumber = ReadText(row.Cell(13)),

                FirmName = ReadText(row.Cell(14)),

                ManufacturerRecallReason = recallReason
            };

            notices.Add(notice);
        }

        if (notices.Count == 0)
        {
            throw new InvalidDataException(
                "No valid FDA recall records were found.");
        }

        using var transaction =
            await db.Database.BeginTransactionAsync();

        // Initial dataset import only.
        // Prevent repeated imports from duplicating records.
        if (await db.Notices.AnyAsync())
        {
            await transaction.RollbackAsync();
            return 0;
        }

        db.Notices.AddRange(notices);

        await db.SaveChangesAsync();

        await transaction.CommitAsync();

        return notices.Count;
    }

    private static string? ReadText(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        var value = cell.GetString()
            .Replace("_x000D_", "")
            .Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static DateTime? ReadDate(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.DataType == XLDataType.DateTime)
        {
            return cell.GetDateTime().Date;
        }

        var value = ReadText(cell);

        if (value == null)
        {
            return null;
        }

        string[] formats =
        {
            "MM/dd/yyyy",
            "M/d/yyyy",
            "M/dd/yyyy",
            "MM/d/yyyy",
            "yyyy-MM-dd"
        };

        if (DateTime.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return date.Date;
        }

        throw new InvalidDataException(
            $"Invalid date at cell {cell.Address}: {value}");
    }

    private static int? ReadRecallClass(IXLCell cell)
    {
        var value = ReadText(cell);

        if (value == null)
        {
            return null;
        }

        if (int.TryParse(value, out var recallClass)
            && recallClass >= 1
            && recallClass <= 3)
        {
            return recallClass;
        }

        throw new InvalidDataException(
            $"Invalid recall class at cell {cell.Address}.");
    }

    private static void ValidateHeaders(
        IXLWorksheet worksheet)
    {
        string[] expectedHeaders =
        {
            "PRODUCT CODE",
            "Product Code Name",
            "Regulation Number",
            "WEB_ADDRESS",
            "RECALL_NUMBER",
            "PRODUCT_DESCRIPTION",
            "TRADE_NAME",
            "RECALL_CLASS",
            "CENTER_CLASSIFICATION_DT",
            "POSTED_INTERNET_DT",
            "TERMINATION_DT",
            "FEI_NUMBER",
            "FIRM_NAME",
            "MANUFACTURER_RECALL_REASON"
        };

        for (int i = 0; i < expectedHeaders.Length; i++)
        {
            var actual = ReadText(
                worksheet.Cell(1, i + 2));

            if (!string.Equals(
                    actual,
                    expectedHeaders[i],
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    $"Invalid FDA dataset header at column {i + 2}.");
            }
        }
    }
}
