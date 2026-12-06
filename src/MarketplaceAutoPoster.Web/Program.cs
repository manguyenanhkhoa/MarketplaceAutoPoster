using MarketplaceAutoPoster.Web.Data;
using MarketplaceAutoPoster.Web.Models;
using MarketplaceAutoPoster.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<SqliteStore>();
builder.Services.AddSingleton<MediaStorage>();
builder.Services.AddSingleton<FacebookBrowserService>();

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
    var validation = ValidateListing(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["listing"] = [validation] });
    var ids = input.TargetGroupIds ?? [];
    if (!await store.TargetGroupsExistAsync(ids, ct))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["targetGroupIds"] = ["Một hoặc nhiều nhóm đã chọn không còn tồn tại."] });
    var created = await store.CreateListingAsync(input, ct);
    return Results.Created($"/api/listings/{created.Id}", created);
});
listings.MapPut("/{id:int}", async (int id, ListingInput input, SqliteStore store, CancellationToken ct) =>
{
    var validation = ValidateListing(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["listing"] = [validation] });
    var ids = input.TargetGroupIds ?? [];
    if (!await store.TargetGroupsExistAsync(ids, ct))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["targetGroupIds"] = ["Một hoặc nhiều nhóm đã chọn không còn tồn tại."] });
    var updated = await store.UpdateListingAsync(id, input, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
});
listings.MapDelete("/{id:int}", async (int id, SqliteStore store, CancellationToken ct) =>
    await store.DeleteListingAsync(id, ct) ? Results.NoContent() : Results.NotFound());

var groups = app.MapGroup("/api/groups");
groups.MapGet("/", async (SqliteStore store, CancellationToken ct) =>
    Results.Ok(await store.GetTargetGroupsAsync(ct)));
groups.MapPost("/", async (TargetGroupInput input, SqliteStore store, CancellationToken ct) =>
{
    var validation = ValidateGroup(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["group"] = [validation] });
    try
    {
        var group = await store.CreateTargetGroupAsync(input, ct);
        return Results.Created($"/api/groups/{group.Id}", group);
    }
    catch (Microsoft.Data.Sqlite.SqliteException)
    {
        return Results.Conflict(new { message = "Nhóm này đã được thêm trước đó." });
    }
});
groups.MapPut("/{id:int}", async (int id, TargetGroupInput input, SqliteStore store, CancellationToken ct) =>
{
    var validation = ValidateGroup(input);
    if (validation is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["group"] = [validation] });
    try
    {
        var updated = await store.UpdateTargetGroupAsync(id, input, ct);
        return updated is null ? Results.NotFound() : Results.Ok(updated);
    }
    catch (Microsoft.Data.Sqlite.SqliteException)
    {
        return Results.Conflict(new { message = "URL nhóm này đã được sử dụng." });
    }
});
groups.MapDelete("/{id:int}", async (int id, SqliteStore store, CancellationToken ct) =>
    await store.DeleteTargetGroupAsync(id, ct) ? Results.NoContent() : Results.NotFound());

app.MapPost("/api/media/upload", async (HttpRequest request, MediaStorage media, CancellationToken ct) =>
{
    try
    {
        var form = await request.ReadFormAsync(ct);
        var uploaded = await media.SaveAsync(form.Files, ct);
        return Results.Ok(new { files = uploaded });
    }
    catch (MediaUploadException ex)
    {
        return Results.Problem(title: "Không thể tải ảnh", detail: ex.Message, statusCode: ex.StatusCode);
    }
}).DisableAntiforgery();

app.MapGet("/api/media/{fileName}", (string fileName, MediaStorage media) =>
{
    var path = media.GetPath(fileName);
    var contentType = MediaStorage.GetContentType(fileName);
    return path is null || contentType is null
        ? Results.NotFound()
        : Results.File(path, contentType, enableRangeProcessing: true);
});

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

var facebook = app.MapGroup("/api/facebook");
facebook.MapGet("/status", (FacebookBrowserService browser) => Results.Ok(browser.GetStatus()));
facebook.MapPost("/login/open", async (FacebookBrowserService browser) =>
{
    try { return Results.Ok(await browser.OpenLoginAsync()); }
    catch (Exception ex) { return Results.Problem(title: "Không mở được Facebook", detail: ex.Message, statusCode: 503); }
});
facebook.MapPost("/login/confirm", (FacebookBrowserService browser) =>
{
    try { return Results.Ok(browser.ConfirmManualLogin()); }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { message = ex.Message }); }
});
facebook.MapPost("/marketplace/open", async (FacebookBrowserService browser) =>
{
    try { return Results.Ok(await browser.OpenMarketplaceComposerAsync()); }
    catch (InvalidOperationException ex) { return Results.BadRequest(new { message = ex.Message }); }
    catch (Exception ex) { return Results.Problem(title: "Không mở được Marketplace", detail: ex.Message, statusCode: 503); }
});

app.Run();

static string? ValidateListing(ListingInput input)
{
    if (string.IsNullOrWhiteSpace(input.Title)) return "Title không được để trống.";
    if (input.Title.Length > 200) return "Title tối đa 200 ký tự.";
    if (input.Price < 0) return "Price không được âm.";
    if (input.Description?.Length > 10000) return "Description tối đa 10000 ký tự.";
    if (input.Location?.Length > 300) return "Location tối đa 300 ký tự.";
    if (input.TargetGroupIds?.Length > 50) return "Tối đa 50 nhóm mục tiêu cho mỗi listing.";
    return null;
}

static string? ValidateGroup(TargetGroupInput input)
{
    if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 120)
        return "Tên nhóm bắt buộc và tối đa 120 ký tự.";
    if (!Uri.TryCreate(input.Url, UriKind.Absolute, out var uri) ||
        uri.Scheme != Uri.UriSchemeHttps ||
        !new[] { "facebook.com", "www.facebook.com", "m.facebook.com" }.Contains(uri.Host, StringComparer.OrdinalIgnoreCase) ||
        !uri.AbsolutePath.StartsWith("/groups/", StringComparison.OrdinalIgnoreCase))
        return "URL phải là liên kết HTTPS của nhóm Facebook, ví dụ https://www.facebook.com/groups/123456789/";
    if (input.Url.Length > 500) return "URL tối đa 500 ký tự.";
    if (input.Notes?.Length > 500) return "Ghi chú tối đa 500 ký tự.";
    return null;
}
