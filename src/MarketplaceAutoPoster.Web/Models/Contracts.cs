namespace MarketplaceAutoPoster.Web.Models;

public sealed record ListingInput(
    string Title,
    decimal Price,
    string? Description,
    string? Location,
    string? Category,
    string? ImagePaths,
    string? Status,
    int[]? TargetGroupIds = null);

public sealed record ListingDto(
    int Id,
    string Title,
    decimal Price,
    string Description,
    string Location,
    string Category,
    string ImagePaths,
    string Status,
    DateTime UpdatedAt,
    int[] TargetGroupIds);

public sealed record ScheduleInput(int ListingId, DateTimeOffset ScheduledAtUtc, string? Notes);

public sealed record ScheduleDto(
    int Id,
    int ListingId,
    string ListingTitle,
    DateTimeOffset ScheduledAtUtc,
    string Status,
    string Notes,
    DateTimeOffset CreatedAt);

public sealed record TargetGroupInput(string Name, string Url, string? Notes);

public sealed record TargetGroupDto(int Id, string Name, string Url, string Notes, DateTime CreatedAt);

public sealed record UploadedMediaDto(string FileName, string Url, string ContentType, long SizeBytes);

public sealed record FacebookSessionStatus(bool BrowserRunning, bool UserConfirmedLogin, string Message);
