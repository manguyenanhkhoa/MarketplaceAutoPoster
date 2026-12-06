using MarketplaceAutoPoster.Web.Data;
using MarketplaceAutoPoster.Web.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<SqliteStore>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "MarketplaceAutoPoster.Web" }));

var listings = app.MapGroup("/api/listings");
listings.MapGet("/", async (SqliteStore store, CancellationToken ct) =>
    Results.Ok(await store.GetListingsAsync(ct)));
listings.MapGet("/{id:int}", async (int id, SqliteStore store, CancellationToken ct) =>
{
    var item = await store.GetListingAsync(id, ct);
    return item is null ? Results.NotFound() : Results.Ok(item);
});
listings.MapPost("/", async (ListingInput input, SqliteStore store, CancellationToken ct) =>
{
    var validation = Validate(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["listing"] = [validation] });
    var created = await store.CreateListingAsync(input, ct);
    return Results.Created($"/api/listings/{created.Id}", created);
});
listings.MapPut("/{id:int}", async (int id, ListingInput input, SqliteStore store, CancellationToken ct) =>
{
    var validation = Validate(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["listing"] = [validation] });
    var updated = await store.UpdateListingAsync(id, input, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
});
listings.MapDelete("/{id:int}", async (int id, SqliteStore store, CancellationToken ct) =>
    await store.DeleteListingAsync(id, ct) ? Results.NoContent() : Results.NotFound());

var schedules = app.MapGroup("/api/schedules");
schedules.MapGet("/", async (SqliteStore store, CancellationToken ct) =>
    Results.Ok(await store.GetSchedulesAsync(ct)));
schedules.MapPost("/", async (ScheduleInput input, SqliteStore store, CancellationToken ct) =>
{
    if (input.ListingId <= 0 || input.ScheduledAtUtc <= DateTimeOffset.UtcNow)
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["schedule"] = ["ListingId phải hợp lệ và ScheduledAtUtc phải ở tương lai (UTC)."] });
    if (await store.GetListingAsync(input.ListingId, ct) is null) return Results.NotFound("Không tìm thấy listing.");
    var item = await store.CreateScheduleAsync(input, ct);
    return Results.Created($"/api/schedules/{item.Id}", item);
});
schedules.MapPut("/{id:int}/cancel", async (int id, SqliteStore store, CancellationToken ct) =>
    await store.CancelScheduleAsync(id, ct) ? Results.NoContent() : Results.NotFound());

app.Run();

static string? Validate(ListingInput input)
{
    if (string.IsNullOrWhiteSpace(input.Title)) return "Title không được để trống.";
    if (input.Title.Length > 200) return "Title tối đa 200 ký tự.";
    if (input.Price < 0) return "Price không được âm.";
    if (input.Description?.Length > 10000) return "Description tối đa 10000 ký tự.";
    if (input.Location?.Length > 300) return "Location tối đa 300 ký tự.";
    return null;
}
