# Marketplace Auto Poster – Starter V1

## Chức năng
- Quản lý listing căn hộ trong SQLite.
- Lưu tiêu đề, giá, mô tả, địa điểm, danh mục và đường dẫn ảnh.
- Import CSV.
- Mở Chromium với viewport mobile và persistent browser profile.
- Mở Facebook Marketplace Mobile Web để người dùng tự kiểm tra và xác nhận.

**Giới hạn:** Phiên bản này không tự động submit bài đăng, không vượt CAPTCHA, xác minh tài khoản, rate limit hoặc các cơ chế bảo vệ. Cấu trúc trang Facebook thay đổi theo tài khoản/khu vực/thử nghiệm; người dùng cần kiểm tra giao diện thực tế.

## Môi trường
- Windows 11 64-bit
- .NET 10 SDK
- Visual Studio 2022 workload ".NET desktop development" hoặc VS Code + C# Dev Kit
- Android Studio (tùy chọn để kiểm tra trên Android Emulator)

Vì cấu hình dùng Mobile Web, Playwright Chromium trên laptop mới là trình duyệt thực hiện công việc. Android Emulator chỉ phục vụ kiểm tra tương thích, không bắt buộc để chạy app.

## Chạy
Mở solution `MarketplaceAutoPoster.sln`, restore NuGet và build. Sau đó cài Chromium:

```powershell
dotnet build .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
pwsh .\src\MarketplaceAutoPoster\bin\Debug\net10.0-windows\playwright.ps1 install chromium
```

Nếu chưa có PowerShell 7 (`pwsh`), thử Windows PowerShell:

```powershell
.\src\MarketplaceAutoPoster\bin\Debug\net10.0-windows\playwright.ps1 install chromium
```

Chạy ứng dụng:

```powershell
dotnet run --project .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
```

## CSV mẫu
Header:
`Title,Price,Description,Location,Category,ImagePaths`

```csv
Title,Price,Description,Location,Category,ImagePaths
"Studio apartment near District 4",9000000,"Furnished studio, balcony","District 4, Ho Chi Minh City","Property Rentals","C:\Listings\room1.jpg|C:\Listings\room2.jpg"
```
Giá dùng số thuần, ví dụ `9000000`. Nhiều ảnh phân cách bằng dấu `|`.

## Dữ liệu
Database và profile trình duyệt nằm tại:
`%LOCALAPPDATA%\MarketplaceAutoPoster\`

Không lưu mật khẩu Facebook trong ứng dụng; đăng nhập thủ công trong cửa sổ Chromium.
