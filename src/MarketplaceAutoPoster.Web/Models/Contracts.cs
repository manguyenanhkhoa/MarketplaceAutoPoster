namespace MarketplaceAutoPoster.Web.Models;

public sealed record ListingInput(
    string Title,
    decimal Price,
    string? Description,
    string? Location,
    string? Category,
    string? ImagePaths,
    string? Status);

public sealed record ListingDto(
    int Id,
    string Title,
    decimal Price,
    string Description,
    string Location,
    string Category,
    string ImagePaths,
    string Status,
    DateTime UpdatedAt);

public sealed record ScheduleInput(int ListingId, DateTimeOffset ScheduledAtUtc, string? Notes);

public sealed record ScheduleDto(
    int Id,
    int ListingId,
    string ListingTitle,
    DateTimeOffset ScheduledAtUtc,
    string Status,
    string Notes,
    DateTimeOffset CreatedAt);
