using System.IO;
using Microsoft.Playwright;
namespace MarketplaceAutoPoster.Services;
/// <summary>Persistent mobile-sized Chromium. User signs in manually; no automatic submission.</summary>
public sealed class BrowserService : IAsyncDisposable
{
 private IPlaywright? _playwright; private IBrowserContext? _context; private IPage? _page;
 public async Task OpenMarketplaceAsync()
 {
  if(_page is not null && !_page.IsClosed) { await _page.BringToFrontAsync(); return; }
  _playwright ??= await Playwright.CreateAsync();
  var profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MarketplaceAutoPoster","BrowserProfile");
  Directory.CreateDirectory(profile);
  _context=await _playwright.Chromium.LaunchPersistentContextAsync(profile,new BrowserTypeLaunchPersistentContextOptions {
   Headless=false, ViewportSize=new ViewportSize{Width=430,Height=932}, DeviceScaleFactor=1, IsMobile=true, HasTouch=true, Locale="en-US"
  });
  _page=_context.Pages.FirstOrDefault() ?? await _context.NewPageAsync();
  await _page.GotoAsync("https://www.facebook.com/marketplace/create/",new PageGotoOptions{WaitUntil=WaitUntilState.DOMContentLoaded,Timeout=60000});
 }
 public async Task OpenFacebookAsync()
 {
  if(_page is null || _page.IsClosed) { await OpenMarketplaceAsync(); return; }
  await _page.GotoAsync("https://www.facebook.com/marketplace/",new PageGotoOptions{WaitUntil=WaitUntilState.DOMContentLoaded,Timeout=60000});
 }
 public async ValueTask DisposeAsync()
 {
  if(_context is not null) await _context.CloseAsync();
  _playwright?.Dispose();
 }
}