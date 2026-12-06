using MarketplaceAutoPoster.Web.Models;
using Microsoft.Playwright;

namespace MarketplaceAutoPoster.Web.Services;

/// <summary>
/// Opens a visible browser for the user to sign in manually. The app never receives or stores a Facebook password.
/// The persistent browser profile contains session cookies and must be treated as a credential.
/// </summary>
public sealed class FacebookBrowserService : IAsyncDisposable
{
    private readonly string _profileDirectory;
    private IPlaywright? _playwright;
    private IBrowserContext? _context;
    private IPage? _page;
    private bool _userConfirmedLogin;

    public FacebookBrowserService(IConfiguration configuration)
    {
        var configured = configuration["MPA_DATA_DIR"] ?? Environment.GetEnvironmentVariable("MPA_DATA_DIR");
        var dataDirectory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarketplaceAutoPoster")
            : Path.GetFullPath(configured);
        _profileDirectory = Path.Combine(dataDirectory, "FacebookBrowserProfile");
        Directory.CreateDirectory(_profileDirectory);
        if (!OperatingSystem.IsWindows())
        {
            try { File.SetUnixFileMode(_profileDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
            catch (PlatformNotSupportedException) { }
        }
    }

    public async Task<FacebookSessionStatus> OpenLoginAsync()
    {
        await EnsureBrowserAsync();
        _userConfirmedLogin = false;
        await _page!.GotoAsync("https://www.facebook.com/login/",
            new PageGotoOptions { WaitUntil = WaitUntilState.Commit, Timeout = 60000 });
        return GetStatus();
    }

    public FacebookSessionStatus ConfirmManualLogin()
    {
        if (_page is null || _page.IsClosed)
            throw new InvalidOperationException("Hãy mở cửa sổ Facebook và đăng nhập trước.");
        _userConfirmedLogin = true;
        return GetStatus();
    }

    public async Task<FacebookSessionStatus> OpenMarketplaceComposerAsync()
    {
        if (!_userConfirmedLogin)
            throw new InvalidOperationException("Hãy mở Facebook, tự đăng nhập và bấm 'Tôi đã đăng nhập' trước.");
        await EnsureBrowserAsync();
        await _page!.GotoAsync("https://www.facebook.com/marketplace/create/",
            new PageGotoOptions { WaitUntil = WaitUntilState.Commit, Timeout = 60000 });
        return GetStatus();
    }

    public FacebookSessionStatus GetStatus()
    {
        var running = _context is not null && _page is not null && !_page.IsClosed;
        return new FacebookSessionStatus(
            running,
            running && _userConfirmedLogin,
            !running
                ? "Chưa mở cửa sổ Facebook."
                : _userConfirmedLogin
                    ? "Bạn đã xác nhận thủ công rằng mình đăng nhập. Hãy kiểm tra trực tiếp trên cửa sổ Facebook."
                    : "Cửa sổ Facebook đang mở. Hãy đăng nhập thủ công rồi quay lại xác nhận.");
    }

    private async Task EnsureBrowserAsync()
    {
        if (_context is not null && _page is not null && !_page.IsClosed) return;

        if (_context is not null)
        {
            try { await _context.CloseAsync(); } catch { /* The user may have closed Chromium manually. */ }
            _context = null;
            _page = null;
        }

        _playwright ??= await Playwright.CreateAsync();
        _context = await _playwright.Chromium.LaunchPersistentContextAsync(
            _profileDirectory,
            new BrowserTypeLaunchPersistentContextOptions
            {
                Headless = false,
                ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
                Locale = "vi-VN"
            });
        _page = _context.Pages.FirstOrDefault() ?? await _context.NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_context is not null) await _context.CloseAsync();
        _playwright?.Dispose();
    }
}
