namespace MED.Models;

public class MedUser
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Email { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public string Role { get; set; } = "";
}

public class Notice
{
    public int Id { get; set; }

    public string Title { get; set; } = "";

    public string Device { get; set; } = "";

    public string Type { get; set; } = "";

    public string Description { get; set; } = "";

    public DateTime Date { get; set; } = DateTime.Today;

    // FDA dataset fields

    public string? ProductCode { get; set; }

    public string? ProductCodeName { get; set; }

    public string? RegulationNumber { get; set; }

    public string? WebAddress { get; set; }

    public string? RecallNumber { get; set; }

    public string? ProductDescription { get; set; }

    public string? TradeName { get; set; }

    public int? RecallClass { get; set; }

    public DateTime? ClassificationDate { get; set; }

    public DateTime? PostedInternetDate { get; set; }

    public DateTime? TerminationDate { get; set; }

    public string? FeiNumber { get; set; }

    public string? FirmName { get; set; }

    public string? ManufacturerRecallReason { get; set; }
}

public class Review
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public string Title { get; set; } = "";

    // Retained for existing JSON and UI compatibility.
    public List<int> NoticeIds { get; set; } = new();

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// Relational join table between Reviews and Notices.
public class ReviewNotice
{
    public int ReviewId { get; set; }

    public int NoticeId { get; set; }
}

public class NoticeComment
{
    public int Id { get; set; }

    public int NoticeId { get; set; }

    public int EmployeeId { get; set; }

    public string Text { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Finding
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public int ReviewId { get; set; }

    public string Title { get; set; } = "";

    public string Summary { get; set; } = "";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class FindingShare
{
    public int Id { get; set; }

    public int FindingId { get; set; }

    public int CustomerId { get; set; }

    public DateTime SharedAt { get; set; } = DateTime.UtcNow;
}

public class CustomerComment
{
    public int Id { get; set; }

    public int ShareId { get; set; }

    public int CustomerId { get; set; }

    public string Text { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Retained for existing JSON storage and migration.
public class MedDatabase
{
    public List<MedUser> Users { get; set; } = new();

    public List<Notice> Notices { get; set; } = new();

    public List<Review> Reviews { get; set; } = new();

    public List<NoticeComment> NoticeComments { get; set; } = new();

    public List<Finding> Findings { get; set; } = new();

    public List<FindingShare> Shares { get; set; } = new();

    public List<CustomerComment> CustomerComments { get; set; } = new();
}