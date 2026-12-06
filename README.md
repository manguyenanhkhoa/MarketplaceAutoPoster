# Marketplace Auto Poster

Project gồm V1 (Windows WPF) và V2 (Web Admin + API).

## V1 — Windows WPF

V1 hỗ trợ CRUD listing trong SQLite, nhập CSV và mở Chromium với viewport mobile. Đăng nhập Facebook được thực hiện thủ công; ứng dụng không tự submit listing, không vượt CAPTCHA, xác minh tài khoản hoặc rate limit.

Chạy V1:

~~~powershell
dotnet restore
dotnet build .\src\MarketplaceAutoPoster\MarketplaceAutoPoster.csproj
.\src\MarketplaceAutoPoster\bin\Debug\net10.0-windows\playwright.ps1 install chromium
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
- Facebook Login SDK chính thức; dùng phiên Chrome/Edge hiện tại để SSO sau khi người dùng chấp thuận kết nối.
- Hiện tên, avatar và App-Scoped User ID lấy từ public_profile; lưu metadata trong localStorage của trình duyệt. Không lưu mật khẩu, cookie hoặc access token.
- CRUD lịch dự kiến và hủy lịch trong SQLite.

### Chạy Web Admin local trên Windows

~~~powershell
dotnet restore
dotnet build .\src\MarketplaceAutoPoster.Web\MarketplaceAutoPoster.Web.csproj
dotnet run --project .\src\MarketplaceAutoPoster.Web\MarketplaceAutoPoster.Web.csproj
~~~

Mở dashboard tại http://localhost:5080/ và Swagger tại http://localhost:5080/swagger. Không cần cài Playwright Chromium cho Web Admin.

### Cấu hình Facebook Login

1. Tạo một Meta App tại https://developers.facebook.com/apps và thêm sản phẩm Facebook Login cho Web.
2. Trong cài đặt app, thêm domain localhost và địa chỉ website http://localhost:5080/ (và cấu hình redirect/JavaScript SDK theo hướng dẫn hiển thị trong Meta App Dashboard).
3. Nếu app vẫn ở Development Mode, tài khoản Facebook dùng thử phải có vai trò Admin, Developer hoặc Tester trong Meta App.
4. Sao chép **App ID** (không phải App Secret), dán vào ô Meta App ID trong Web Admin và bấm Lưu App ID.
5. Bấm Kết nối tài khoản Facebook. Nếu cùng Chrome/Edge đã đăng nhập Facebook, Facebook Login có thể hiển thị Continue as; người dùng vẫn phải chấp thuận quyền public_profile.

Khi SDK nhận trạng thái connected, dashboard gọi /me với các field id, name, picture và hiện avatar/tên tài khoản. Tên, App-Scoped User ID, URL ảnh đại diện và thời điểm xác thực gần nhất được lưu ở localStorage của trình duyệt để hiển thị lại; access token không được lưu. Khi mở lại dashboard, SDK kiểm tra trạng thái đăng nhập Facebook Login trước khi đánh dấu tài khoản đang kết nối. Nếu chưa có App ID hoặc chưa cấp quyền, dashboard sẽ báo chưa kết nối thay vì hiện trạng thái giả.

Facebook Login không thể âm thầm lấy thông tin một tài khoản chưa cấp quyền cho app. Nó có thể tận dụng phiên đăng nhập hiện tại để giảm thao tác nhập lại mật khẩu, nhưng cần consent rõ ràng.

### Quản lý nhóm Facebook — giới hạn nền tảng

Bạn có thể thêm URL nhóm mình biết, lưu tên/ghi chú, rồi chọn nhóm mục tiêu theo từng listing. Danh sách tên/URL và các lựa chọn này được lưu trong SQLite.

Không thể xây tính năng tự quét toàn bộ membership và tự đăng nhóm dựa trên API Groups cũ: Meta đã loại bỏ Groups API cùng các quyền publish_to_groups và groups_access_member_info từ ngày 22/04/2024. Trang tham chiếu /user/groups cũng nêu edge đó không hỗ trợ publishing. Các tài liệu còn hiển thị user_groups có thể là tài liệu legacy; không nên coi đó là quyền đang được bảo đảm cho app mới.

Luồng hỗ trợ hiện tại: chọn các nhóm đã lưu, mở Marketplace, copy nội dung và tự kiểm tra/chọn nhóm mà Facebook hiển thị rồi bấm Publish. Không tự động tick nhóm, gọi endpoint nội bộ không công khai hay đăng hàng loạt.

### API endpoints

- GET/POST/PUT/DELETE /api/listings
- GET/POST/PUT/DELETE /api/groups
- POST /api/media/upload
- GET /api/media/{fileName}
- GET/POST /api/schedules
- PUT /api/schedules/{id}/cancel

### Lưu trữ

Mặc định dữ liệu nằm tại %LOCALAPPDATA%\MarketplaceAutoPoster\:
- marketplace.db
- uploads\ — ảnh listing đã tải lên

Trên Linux, app đặt quyền thư mục dữ liệu và ảnh upload chỉ cho tài khoản chạy ứng dụng đọc/ghi. Phiên Facebook do Chrome/Edge quản lý trong profile trình duyệt của người dùng, không được lưu ở thư mục dữ liệu của Web API.

Trên Linux/VPS, đặt biến môi trường MPA_DATA_DIR thành thư mục persistent, ví dụ /var/lib/marketplace-auto-poster. Database local trên laptop không tự đồng bộ sang database trên VPS.

### Bảo mật

Web API hiện chưa có đăng nhập quản trị/phân quyền. Chỉ chạy local trên máy tin cậy. Không public port lên Internet, reverse proxy ra ngoài hoặc triển khai VPS có thể truy cập công khai trước khi bổ sung authentication, authorization, HTTPS, bảo vệ CSRF phù hợp, rate limiting và quản lý secrets. Không lưu mật khẩu/cookie Facebook trong ứng dụng; người dùng đăng nhập trực tiếp trên facebook.com bằng trình duyệt bình thường.

### Chưa triển khai

- Worker chạy lịch nền.
- Tự động submit listing hoặc tự động chọn/tick nhóm trên Facebook.
- Tự động lấy danh sách toàn bộ nhóm thành viên qua API chính thức (Groups API cũ đã bị gỡ).
- Đồng bộ database giữa nhiều máy.
