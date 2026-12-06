# Marketplace Auto Poster

Project gồm V1 (Windows WPF) và V2 (Web Admin + API).

## V1 — Windows WPF

V1 hỗ trợ CRUD listing trong SQLite, nhập CSV và mở Chromium với viewport mobile. Đăng nhập Facebook được thực hiện thủ công; ứng dụng không tự submit listing, không vượt CAPTCHA, xác minh tài khoản hoặc rate limit.

Chạy V1:

~~~powershell
dotnet restore
dotnet run --project .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
~~~

## V2 — Web Admin + API

### Tính năng hiện có

- Responsive admin cho điện thoại và laptop.
- Tạo, xem, sửa, xóa listing.
- Upload ảnh JPEG, PNG, WebP (tối đa 10 ảnh/listing, 8 MB/ảnh, 24 MB/lần upload).
- Xem trước ảnh, kéo thả đổi thứ tự; có nút lên/xuống cho điện thoại.
- Ảnh được lưu trên server trong thư mục dữ liệu, database chỉ giữ tên file theo thứ tự; không cần lưu đường dẫn từ máy người dùng.
- Quản lý danh sách URL nhóm Facebook do người dùng tự thêm.
- Chọn các nhóm mục tiêu cho từng listing.
- Mở cửa sổ Chromium có profile riêng để người dùng đăng nhập Facebook thủ công.
- Mở trang tạo listing Marketplace sau khi người dùng xác nhận đã đăng nhập.
- CRUD lịch dự kiến và hủy lịch trong SQLite.

### Chạy Web Admin local trên Windows

~~~powershell
dotnet restore
dotnet build .\src\MarketplaceAutoPoster.Web\MarketplaceAutoPoster.Web.csproj
.\src\MarketplaceAutoPoster.Web\bin\Debug\net10.0\playwright.ps1 install chromium
dotnet run --project .\src\MarketplaceAutoPoster.Web\MarketplaceAutoPoster.Web.csproj
~~~

Mở dashboard tại http://localhost:5080/ và Swagger tại http://localhost:5080/swagger.

Nếu PowerShell báo không tìm thấy pwsh, chạy script bằng Windows PowerShell:

~~~powershell
powershell -ExecutionPolicy Bypass -File ".\src\MarketplaceAutoPoster.Web\bin\Debug\net10.0\playwright.ps1" install chromium
~~~

Cửa sổ Facebook được mở trên máy đang chạy Web API. Nếu truy cập Web Admin từ điện thoại trong tương lai, cửa sổ đăng nhập vẫn xuất hiện trên máy chủ chạy API, không xuất hiện trên điện thoại.

### Quản lý nhóm Facebook — giới hạn nền tảng

Bạn có thể thêm URL nhóm mình biết, lưu tên/ghi chú, rồi chọn nhóm mục tiêu theo từng listing. Ứng dụng không tự quét danh sách nhóm thành viên.

Đây là trợ lý chuẩn bị niêm yết: sau khi mở Marketplace, người dùng tự kiểm tra nội dung, tự chọn “List in more places”/nhóm nếu Facebook hiển thị tùy chọn đó và tự bấm Publish. Không có API Groups chính thức cho ứng dụng này tự xuất bản bài viết vào nhóm; tài liệu Meta cho biết edge /user/groups không hỗ trợ publishing. Không có thao tác tự tick nhóm hay tự đăng hàng loạt.

### API endpoints

- GET/POST/PUT/DELETE /api/listings
- GET/POST/PUT/DELETE /api/groups
- POST /api/media/upload
- GET /api/media/{fileName}
- GET /api/facebook/status
- POST /api/facebook/login/open
- POST /api/facebook/login/confirm
- POST /api/facebook/marketplace/open
- GET/POST /api/schedules
- PUT /api/schedules/{id}/cancel

### Lưu trữ

Mặc định dữ liệu nằm tại %LOCALAPPDATA%\MarketplaceAutoPoster\:
- marketplace.db
- uploads\ — ảnh listing đã tải lên
- FacebookBrowserProfile\ — phiên Chromium; chứa cookie đăng nhập và phải được bảo vệ như mật khẩu

Trên Linux/VPS, đặt biến môi trường MPA_DATA_DIR thành thư mục persistent, ví dụ /var/lib/marketplace-auto-poster. Database local trên laptop không tự đồng bộ sang database trên VPS.

### Bảo mật

Web API hiện chưa có đăng nhập quản trị/phân quyền. Chỉ chạy local trên máy tin cậy. Không public port lên Internet, reverse proxy ra ngoài hoặc triển khai VPS có thể truy cập công khai trước khi bổ sung authentication, authorization, HTTPS, bảo vệ CSRF phù hợp, rate limiting và quản lý secrets. Không chia sẻ, commit hoặc tải lên FacebookBrowserProfile. Không lưu mật khẩu Facebook trong ứng dụng; người dùng đăng nhập trực tiếp trong cửa sổ Chromium.

### Chưa triển khai

- Worker chạy lịch nền.
- Tự động submit listing hoặc tự động chọn/tick nhóm trên Facebook.
- Xác minh đăng nhập Facebook tự động.
- Đồng bộ database giữa nhiều máy.
