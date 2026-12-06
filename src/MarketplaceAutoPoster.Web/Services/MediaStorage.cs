using System.Text.RegularExpressions;
using MarketplaceAutoPoster.Web.Models;

namespace MarketplaceAutoPoster.Web.Services;

public sealed class MediaStorage
{
    public const int MaxFilesPerUpload = 10;
    public const long MaxFileBytes = 8 * 1024 * 1024;
    public const long MaxTotalBytes = 24 * 1024 * 1024;
    private static readonly Regex SafeName = new("^[a-f0-9]{32}\\.(jpg|png|webp)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private readonly string _directory;

    public MediaStorage(IConfiguration configuration)
    {
        var configured = configuration["MPA_DATA_DIR"] ?? Environment.GetEnvironmentVariable("MPA_DATA_DIR");
        var dataDirectory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarketplaceAutoPoster")
            : Path.GetFullPath(configured);
        _directory = Path.Combine(dataDirectory, "uploads");
        Directory.CreateDirectory(_directory);
        RestrictDirectory(_directory);
    }

    public async Task<IReadOnlyList<UploadedMediaDto>> SaveAsync(IFormFileCollection files, CancellationToken ct)
    {
        if (files.Count == 0) throw new MediaUploadException("Chưa chọn ảnh.", StatusCodes.Status400BadRequest);
        if (files.Count > MaxFilesPerUpload)
            throw new MediaUploadException($"Mỗi lần chỉ tải tối đa {MaxFilesPerUpload} ảnh.", StatusCodes.Status400BadRequest);

        var totalBytes = files.Sum(file => file.Length);
        if (totalBytes > MaxTotalBytes)
            throw new MediaUploadException("Tổng dung lượng ảnh vượt quá 24 MB.", StatusCodes.Status413PayloadTooLarge);

        var results = new List<UploadedMediaDto>();
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            if (file.Length <= 0) throw new MediaUploadException("Có tệp ảnh rỗng.", StatusCodes.Status400BadRequest);
            if (file.Length > MaxFileBytes)
                throw new MediaUploadException($"Ảnh '{Path.GetFileName(file.FileName)}' vượt quá 8 MB.", StatusCodes.Status413PayloadTooLarge);

            await using var source = file.OpenReadStream();
            var header = new byte[12];
            var bytesRead = await source.ReadAsync(header.AsMemory(), ct);
            var (extension, contentType) = DetectImage(header, bytesRead);
            if (extension is null || contentType is null)
                throw new MediaUploadException($"'{Path.GetFileName(file.FileName)}' không phải ảnh JPEG, PNG hoặc WebP hợp lệ.", StatusCodes.Status415UnsupportedMediaType);

            var fileName = $"{Guid.NewGuid():N}{extension}";
            var destination = Path.Combine(_directory, fileName);
            try
            {
                await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                await output.WriteAsync(header.AsMemory(0, bytesRead), ct);
                await source.CopyToAsync(output, ct);
            }
            catch
            {
                if (File.Exists(destination)) File.Delete(destination);
                throw;
            }

            RestrictFile(destination);
            results.Add(new UploadedMediaDto(fileName, $"/api/media/{fileName}", contentType, file.Length));
        }

        return results;
    }

    public string? GetPath(string fileName)
    {
        if (!SafeName.IsMatch(fileName)) return null;
        var path = Path.Combine(_directory, fileName);
        return File.Exists(path) ? path : null;
    }

    public static string? GetContentType(string fileName) =>
        fileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" :
        fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" :
        fileName.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ? "image/webp" : null;

    private static void RestrictDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try { File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
        catch (PlatformNotSupportedException) { }
    }

    private static void RestrictFile(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        try { File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
        catch (PlatformNotSupportedException) { }
    }

    private static (string? Extension, string? ContentType) DetectImage(byte[] header, int length)
    {
        if (length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return (".jpg", "image/jpeg");
        if (length >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (".png", "image/png");
        if (length >= 12 &&
            header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
            header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");
        return (null, null);
    }
}

public sealed class MediaUploadException(string message, int statusCode) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
