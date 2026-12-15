
using ClosedXML.Excel;
using MED.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MED.Tests.Jenulee;

public class FdaDatasetImporterTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly MedDbContext db;
    private readonly string testDirectory;

    // Create an isolated database for each test.
    public FdaDatasetImporterTests()
    {
        connection = new SqliteConnection(
            "Data Source=:memory:");

        connection.Open();

        var options =
            new DbContextOptionsBuilder<MedDbContext>()
                .UseSqlite(connection)
                .Options;

        db = new MedDbContext(options);

        db.Database.EnsureCreated();

        testDirectory = Path.Combine(
            Path.GetTempPath(),
            "MED-Tests-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(testDirectory);
    }

    // Create a synthetic FDA Excel dataset.
    private string CreateDataset(
        bool invalidHeader = false,
        int recallClass = 2,
        bool missingOptionalFields = false)
    {
        var filePath = Path.Combine(
            testDirectory,
            Guid.NewGuid().ToString("N") + ".xlsx");

        using var workbook = new XLWorkbook();

        var sheet = workbook.AddWorksheet("Sheet1");

        string[] headers =
        {
            "ID",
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

        for (int i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = headers[i];
        }

        if (invalidHeader)
        {
            sheet.Cell(1, 6).Value = "INVALID_HEADER";
        }

        // Required test data.
        sheet.Cell(2, 1).Value = 1;
        sheet.Cell(2, 2).Value = "BSZ";
        sheet.Cell(2, 3).Value = "Test Medical Device";
        sheet.Cell(2, 4).Value = "868.5160";
        sheet.Cell(2, 5).Value = "https://www.fda.gov";
        sheet.Cell(2, 6).Value = "Z-TEST-001";
        sheet.Cell(2, 7).Value = "Synthetic test product";
        sheet.Cell(2, 9).Value = recallClass;

        sheet.Cell(2, 10).Value =
            new DateTime(2026, 9, 16);

        sheet.Cell(2, 15).Value =
            "Synthetic recall reason for testing.";

        // Optional FDA fields.
        if (!missingOptionalFields)
        {
            sheet.Cell(2, 8).Value = "Test Device";

            sheet.Cell(2, 11).Value =
                new DateTime(2026, 9, 17);

            sheet.Cell(2, 12).Value =
                new DateTime(2026, 10, 1);

            sheet.Cell(2, 13).Value = "1234567";

            sheet.Cell(2, 14).Value =
                "Test Manufacturer";
        }

        workbook.SaveAs(filePath);

        return filePath;
    }

    // JUT01 - Import a valid FDA dataset.
    [Fact]
    public async Task JUT01_ValidDataset_ImportsRecord()
    {
        var filePath = CreateDataset();

        var imported =
            await FdaDatasetImporter.ImportAsync(
                db,
                filePath);

        Assert.Equal(1, imported);

        var notice =
            await db.Notices.SingleAsync();

        Assert.Equal(
            "Z-TEST-001",
            notice.RecallNumber);

        Assert.Equal(
            "Test Device",
            notice.Title);

        Assert.Equal(
            "Test Medical Device",
            notice.Device);

        Assert.Equal(
            "Recall",
            notice.Type);

        Assert.Equal(
            (int?)2,
            notice.RecallClass);

        Assert.Equal(
            "Test Manufacturer",
            notice.FirmName);

        Assert.Equal(
            new DateTime(2026, 9, 17),
            notice.Date);
    }

    // JUT02 - Prevent repeated initial imports.
    [Fact]
    public async Task JUT02_RepeatedImport_DoesNotDuplicate()
    {
        var filePath = CreateDataset();

        var firstImport =
            await FdaDatasetImporter.ImportAsync(
                db,
                filePath);

        var secondImport =
            await FdaDatasetImporter.ImportAsync(
                db,
                filePath);

        Assert.Equal(1, firstImport);

        Assert.Equal(0, secondImport);

        Assert.Equal(
            1,
            await db.Notices.CountAsync());
    }

    // JUT03 - Handle a missing Excel file.
    [Fact]
    public async Task JUT03_MissingFile_ThrowsException()
    {
        var missingFile = Path.Combine(
            testDirectory,
            "MissingDataset.xlsx");

        await Assert.ThrowsAsync<FileNotFoundException>(
            () => FdaDatasetImporter.ImportAsync(
                db,
                missingFile));

        Assert.Equal(
            0,
            await db.Notices.CountAsync());
    }

    // JUT04 - Reject invalid dataset headers.
    [Fact]
    public async Task JUT04_InvalidHeader_RejectsDataset()
    {
        var filePath = CreateDataset(
            invalidHeader: true);

        var exception =
            await Assert.ThrowsAsync<InvalidDataException>(
                () => FdaDatasetImporter.ImportAsync(
                    db,
                    filePath));

        Assert.Contains(
            "Invalid FDA dataset header",
            exception.Message);

        Assert.Equal(
            0,
            await db.Notices.CountAsync());
    }

    // JUT05 - Reject an invalid recall classification.
    [Fact]
    public async Task JUT05_InvalidRecallClass_RejectsRecord()
    {
        var filePath = CreateDataset(
            recallClass: 4);

        var exception =
            await Assert.ThrowsAsync<InvalidDataException>(
                () => FdaDatasetImporter.ImportAsync(
                    db,
                    filePath));

        Assert.Contains(
            "Invalid recall class",
            exception.Message);

        Assert.Equal(
            0,
            await db.Notices.CountAsync());
    }

    // JUT06 - Handle missing optional FDA fields.
    [Fact]
    public async Task JUT06_MissingOptionalFields_ImportsRecord()
    {
        var filePath = CreateDataset(
            missingOptionalFields: true);

        var imported =
            await FdaDatasetImporter.ImportAsync(
                db,
                filePath);

        Assert.Equal(1, imported);

        var notice =
            await db.Notices.SingleAsync();

        Assert.Null(notice.TradeName);

        Assert.Null(notice.FirmName);

        Assert.Null(notice.FeiNumber);

        Assert.Null(notice.PostedInternetDate);

        Assert.Null(notice.TerminationDate);

        // Use product code name when trade name is missing.
        Assert.Equal(
            "Test Medical Device",
            notice.Title);

        // Use classification date when posted date is missing.
        Assert.Equal(
            new DateTime(2026, 9, 16),
            notice.Date);
    }

    // Release temporary test resources.
    public void Dispose()
    {
        db.Dispose();

        connection.Dispose();

        if (Directory.Exists(testDirectory))
        {
            Directory.Delete(
                testDirectory,
                recursive: true);
        }
    }
}
