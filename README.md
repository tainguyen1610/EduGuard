# EduGuard

Ứng dụng ASP.NET Core MVC giúp sinh viên theo dõi kết quả học tập, tự đánh giá nguy cơ và trao đổi với cố vấn. Phiếu công khai tại `/tu-danh-gia` dùng được ngay. Không gian quản lý tại `/Dashboard` yêu cầu đăng nhập.

## Chạy trên máy phát triển

1. Cài **.NET SDK 10**, SQL Server Developer hoặc Express và công cụ quản trị SQL Server. Khi cài SQL Server, bật Database Engine, chọn Windows Authentication và cấp quyền phù hợp cho tài khoản Windows chạy ứng dụng. [Tải .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) · [Cài SQL Server](https://learn.microsoft.com/sql/database-engine/install-windows/install-sql-server)
2. Mở PowerShell tại thư mục chứa `EduGuard.slnx`. Kiểm tra SDK và build.

```powershell
dotnet --version
dotnet restore EduGuard.slnx
dotnet build EduGuard.slnx --no-restore
dotnet test EduGuard.slnx --no-build
```

3. Cấu hình kết nối. Giá trị mặc định dùng instance mặc định trên máy, database `EduGuardDb`, xác thực Windows và kết nối mã hóa. Nếu dùng instance có tên, đặt cấu hình riêng bằng User Secrets. Thay tên instance trong ví dụ bằng instance đang chạy. Dùng chứng chỉ SQL Server được máy phát triển tin cậy.

```powershell
dotnet user-secrets set "ConnectionStrings:EduGuardDb" "Server=.\SQLEXPRESS;Database=EduGuardDb;Integrated Security=True;Encrypt=True" --project EduGuard
```

4. Chuẩn bị **database phát triển**. Dự án đã có migration ban đầu. Kiểm tra phiên bản EF Core trong `EduGuard/EduGuard.csproj` và dùng CLI EF Core 10. Lệnh `database update` bên dưới áp dụng migration lên database đã cấu hình. Chỉ thực hiện khi muốn khởi tạo hoặc cập nhật database đó. [Tài liệu EF Core CLI](https://learn.microsoft.com/ef/core/cli/dotnet)

```powershell
dotnet tool install --global dotnet-ef --version "10.*"
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef migrations list --project EduGuard --startup-project EduGuard
dotnet ef database update --project EduGuard --startup-project EduGuard
```

5. Thiết lập HTTPS và chạy ứng dụng. Nếu CLI EF đã được cài, có thể dùng `dotnet tool update` thay cho lệnh cài ở bước 4.

```powershell
dotnet dev-certs https --trust
dotnet run --project EduGuard --launch-profile https
```

Mở [trang chủ cục bộ](https://localhost:7115/). Cookie xác thực và cookie chống giả mạo yêu cầu HTTPS.

## Dữ liệu demo tùy chọn

Seed chỉ chạy khi môi trường là **Development**, `DemoSeed:Enabled=true` và có tham số `--seed-demo`. Năm username là `demo.admin`, `demo.advisor.01`, `demo.advisor.02`, `demo.student.01`, `demo.student.02`. Khóa tương ứng có dạng `DemoSeed:Passwords:<username>`. Dùng dữ liệu giả lập trong database phát triển đã chuẩn bị ở trên.

Nhập từng mật khẩu bằng PowerShell 7.1 trở lên. Vòng lặp chuyển giá trị vào User Secrets qua đầu vào chuẩn. User Secrets phục vụ phát triển cục bộ và nằm ngoài repo. [Tài liệu User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)

```powershell
$names = 'demo.admin','demo.advisor.01','demo.advisor.02','demo.student.01','demo.student.02'
foreach ($name in $names) {
    $entry = @{}
    $entry["DemoSeed:Passwords:$name"] = Read-Host "Mật khẩu cho $name" -MaskInput
    $entry | ConvertTo-Json -Compress | dotnet user-secrets set --project EduGuard
}
Remove-Variable entry
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:DemoSeed__Enabled = "true"
try {
    dotnet run --project EduGuard --no-launch-profile -- --seed-demo
} finally {
    Remove-Item Env:DemoSeed__Enabled
}
```

Seed tạo bộ demo 100 hồ sơ, 400 kết quả theo kỳ và phân công cố vấn. Mật khẩu tài khoản được băm bằng `PasswordHasher<Account>`.

## Chức năng và phạm vi truy cập

| Vai trò | Chức năng |
| --- | --- |
| Khách | Trang chủ, đăng nhập, tự đánh giá nhiều học kỳ, in hoặc lưu phiếu qua hộp thoại in của trình duyệt. |
| Student | Xem hồ sơ, kết quả, dashboard, khuyến nghị và trạng thái tư vấn của chính mình. Ghi chú nội bộ dành cho cố vấn phụ trách. |
| Advisor | Xem sinh viên được phân công, kết quả và dashboard theo phạm vi. Ghi nhận tư vấn, xem lịch sử và cập nhật trạng thái. |
| Admin | Quản lý hồ sơ và kết quả chính thức, xem dashboard tổng hợp. Quyền tư vấn thuộc Advisor. |

FR-01 quản lý phiên đăng nhập. FR-02 và FR-03 quản lý hồ sơ và kết quả. FR-04 đánh giá theo GPA và tỷ lệ tín chỉ trượt. FR-05 tổng hợp dashboard. FR-06 đưa ra khuyến nghị theo nguyên nhân. FR-07 quản lý tư vấn. FR-08 dùng dữ liệu người dùng tự nhập và tính lại phiếu ở mỗi lần gửi. GPA thiếu và GPA bằng 0 được xử lý riêng. Các yếu tố tuyển sinh, tín chỉ nợ và kế hoạch học kỳ dùng để mô tả và tư vấn.

## Kiến trúc và giao diện

- `Controllers` xử lý route, xác thực đầu vào, phân quyền và anti-forgery cho thao tác ghi. `Models` gồm entity và ViewModel riêng cho các biểu mẫu.
- `Data/AppDbContext.cs` ánh xạ SQL Server qua EF Core. Các truy vấn giới hạn dữ liệu theo vai trò và quan hệ phân công hoặc liên kết tài khoản.
- `Services` chứa các dịch vụ đánh giá, khuyến nghị, dashboard và tư vấn. Trang tự đánh giá công khai dùng hai dịch vụ tính toán trực tiếp và không ghi vào bảng học tập.
- `Views` dùng Razor và layout chung. `wwwroot/css/design.css` chứa các kiểu dùng chung và kiểu in. `wwwroot/lib` đóng gói Chart.js, Bootstrap Icons và Be Vietnam Pro cùng giấy phép. Trang không cần CDN để tải biểu đồ, icon hoặc font.
- `EduGuard.Tests` kiểm tra quy tắc, dữ liệu biên, quyền đối với tư vấn và hành vi tự đánh giá. Các ca dùng SQLite trong bộ nhớ tách biệt với database ứng dụng.

