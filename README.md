# EduCore — Cổng Quản Lý Đào Tạo Đại Học

Ứng dụng ASP.NET Core MVC & REST API quản lý sinh viên, học phần, giảng viên, ghi danh, điểm số và phân quyền chi tiết (RBAC) với PostgreSQL và JWT Authentication.

## Chạy ứng dụng

Yêu cầu .NET 9 SDK (hoặc mới hơn) và Docker Desktop.

### Cách 1: Phát triển cục bộ (PostgreSQL qua Docker + `dotnet run`)

1. Khởi động PostgreSQL:

```powershell
docker compose up -d postgres
```

2. Chạy ứng dụng:

```powershell
dotnet run --project StudentManagerment.csproj
```

- Ứng dụng chạy tại `http://localhost:5000` (hoặc `--launch-profile https` cho `https://localhost:5001`).
- Tài liệu API tương tác (Swagger UI): `http://localhost:5000/swagger`.
- Lần khởi chạy đầu tiên tự động chạy EF Core Migration (`InitialCreate`), cập nhật schema và nạp dữ liệu mẫu.

### Cách 2: Chạy toàn bộ bằng Docker Compose

```powershell
docker compose up -d --build
```

Sau khi dựng xong, mở `http://localhost:5000` (hoặc `http://localhost:5000/swagger`). Tham khảo `.env.example` để cấu hình biến môi trường cho production.

## Chạy kiểm thử tự động (Automated Tests)

```powershell
dotnet test StudentManagerment.Tests/StudentManagerment.Tests.csproj
```

## Kiến trúc & tính năng chính

- **Domain (`Domain/Entities`, `Domain/Constants`)**: thực thể `Student`, `Course`, `Instructor`, `Enrollment` (hỗ trợ điểm số `Score`, trạng thái `Active`/`Completed`/`Dropped`), `Role` (hỗ trợ `Permissions`), `User`.
- **Application (`Application/Services`, `Application/Models`)**:
  - `LinkedProfileService`: tự động đồng bộ hồ sơ `Student` / `Instructor` cả khi đăng ký công khai và khi Admin tạo/đổi vai trò User.
  - `UserService`: quản lý tài khoản, cập nhật hồ sơ cá nhân, đổi mật khẩu, Admin đặt lại mật khẩu, chống tự khóa/xóa Admin cuối cùng.
  - `RoleService`: phân quyền RBAC theo danh sách `Permissions` áp dụng thực tế qua JWT claims và `ProtectedRouteAttribute`.
  - `EnrollmentService`: ghi danh, chấm điểm (Admin chấm tất cả; Giảng viên chỉ chấm lớp do mình phụ trách), cập nhật trạng thái & ghi chú.
  - `PagedResult<T>`: tìm kiếm, lọc và phân trang trên danh sách Sinh viên, Học phần, Giảng viên, Ghi danh và Tài khoản.
- **Infrastructure (`Infrastructure/Persistence`, `Infrastructure/Repositories`, `Infrastructure/Security`)**: EF Core Migrations cho PostgreSQL, PBKDF2 password hashing, JWT token + xác thực DB theo thời gian thực.
- **REST API & Swagger (`/api/auth/*`, `/api/*`, `/swagger`)**: đầy đủ CRUD cho `students`, `courses`, `instructors`, `enrollments`, `users`, `roles` và `profile`/`change-password`.

## Tài khoản mặc định

- **Admin:** `admin@gmail.com` / `123456` — Toàn quyền hệ thống.
- **Teacher:** `teacher@gmail.com` / `123456` — Xem sinh viên, học phần, quản lý lớp học phần, điểm danh từng tiết và chấm điểm các lớp mình phụ trách.
- **Student:** `student@gmail.com` / `123456` — Đăng ký học phần, xem thời khóa biểu, trạng thái điểm danh từng tiết, thông báo và bảng điểm GPA cá nhân.
