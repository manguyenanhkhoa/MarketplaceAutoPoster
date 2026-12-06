# Marketplace Auto Poster

Project hiện có V1 (Windows desktop) và nhánh phát triển V2 (Web Admin + API).

## V1 — Windows WPF

### Chức năng
- Quản lý listing căn hộ trong SQLite.
- Lưu tiêu đề, giá, mô tả, địa điểm, danh mục và đường dẫn ảnh.
- Import CSV.
- Mở Chromium với viewport mobile và persistent browser profile.
- Mở Facebook Marketplace Mobile Web để người dùng tự kiểm tra và xác nhận.

V1 không tự động submit bài đăng, không vượt CAPTCHA, xác minh tài khoản, rate limit hoặc các cơ chế bảo vệ. Cấu trúc trang Facebook thay đổi theo tài khoản/khu vực/thử nghiệm; người dùng cần kiểm tra giao diện thực tế.

### Môi trường
- Windows 11 64-bit
- .NET 10 SDK
- Visual Studio 2022 workload ".NET desktop development" hoặc VS Code + C# Dev Kit
- Android Studio (tùy chọn để kiểm tra trên Android Emulator)

Vì cấu hình dùng Mobile Web, Playwright Chromium trên laptop mới là trình duyệt thực hiện công việc. Android Emulator chỉ phục vụ kiểm tra tương thích, không bắt buộc để chạy app.

### Chạy V1

Mở solution MarketplaceAutoPoster.sln, restore NuGet và build. Sau đó cài Chromium:

~~~powershell
dotnet build .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
.\src\MarketplaceAutoPoster\bin\Debug\net10.0-windows\playwright.ps1 install chromium
~~~

Chạy ứng dụng:

~~~powershell
dotnet run --project .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
~~~

### CSV mẫu

Header:

~~~csv
Title,Price,Description,Location,Category,ImagePaths
"Studio apartment near District 4",9000000,"Furnished studio, balcony","District 4, Ho Chi Minh City","Property Rentals","C:\Listings\room1.jpg|C:\Listings\room2.jpg"
~~~

Giá dùng số thuần, ví dụ 9000000. Nhiều ảnh phân cách bằng dấu |.

Dữ liệu V1 và profile trình duyệt nằm tại:
%LOCALAPPDATA%\MarketplaceAutoPoster\

Không lưu mật khẩu Facebook trong ứng dụng; đăng nhập thủ công trong cửa sổ Chromium.

## V2 — Web Admin + API (nhánh feature/v2-web-api)

- src/MarketplaceAutoPoster: existing Windows WPF app (preserved).
- src/MarketplaceAutoPoster.Web: ASP.NET Core Web API + responsive admin page in wwwroot/index.html.
- Listing CRUD qua SQLite: tạo, xem, sửa, xóa.
- Schedule queue: lưu lịch dự kiến và hủy lịch.
- Responsive layout cho màn hình điện thoại và laptop.

Cả hai project dùng cùng schema SQLite. Khi chạy trên cùng Windows user account, mặc định chúng dùng %LOCALAPPDATA%\MarketplaceAutoPoster\marketplace.db. Trên Linux/VPS, đặt MPA_DATA_DIR thành thư mục persistent. Database trên VPS nằm ở server; database local trên laptop không tự đồng bộ sang VPS.

### Chạy Web Admin local

~~~powershell
dotnet restore
dotnet run --project .\src\MarketplaceAutoPoster.Web\MarketplaceAutoPoster.Web.csproj
~~~

Mở URL local được ASP.NET Core in ra (launch profile dùng http://localhost:5080). Dashboard ở /; Swagger ở /swagger trong Development.

### API
- GET /api/listings
- GET /api/listings/{id}
- POST /api/listings
- PUT /api/listings/{id}
- DELETE /api/listings/{id}
- GET /api/schedules
- POST /api/schedules
- PUT /api/schedules/{id}/cancel

Schedule hiện chỉ là bản ghi được lưu trong database. Chưa có scheduler/worker chạy nền và không có tin nào được tự động submit lên Facebook. Worker tương lai phải tuân thủ quy định Facebook và giữ bước người dùng kiểm tra/xác nhận. Không tự động vượt CAPTCHA, xác minh danh tính, rate limit hoặc biện pháp bảo vệ nền tảng.

### Giới hạn bảo mật hiện tại

V2 Web API chưa có đăng nhập hoặc phân quyền. Chỉ dùng trên máy cá nhân hoặc mạng phát triển riêng đáng tin cậy. Không public ra Internet hoặc triển khai VPS có thể truy cập từ bên ngoài trước khi bổ sung authentication, authorization, HTTPS, CSRF protection phù hợp, rate limiting và quản lý secrets/config an toàn. Bảo vệ file SQLite, ảnh listing và browser profile như dữ liệu riêng tư.

Mặc định API lưu marketplace.db trong local application data của user hiện tại. Trên VPS, cấu hình MPA_DATA_DIR đến thư mục persistent, ví dụ /var/lib/marketplace-auto-poster.
