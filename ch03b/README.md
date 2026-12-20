# EduHub.Api — Chương 3B

Bài làm chương 3 phần B, môn **IN4533 — Lập trình Back End**: mở rộng `EduHub.Api` từ Ch03A với các tính năng **Caching** (`IMemoryCache`, Redis `IDistributedCache`, Output Caching), **HTTP Client có resilience** (`Microsoft.Extensions.Http.Resilience`) và **Xác thực + Phân quyền** (ASP.NET Core Identity, JWT, Role/Claim Policy, CORS).

## Yêu cầu và cách chạy

- .NET SDK 10.
- PostgreSQL 14+ và Redis 7 (hoặc chạy nhanh bằng Docker: `docker compose up -d`).

```bash
docker compose up -d
dotnet run
```

- API: `http://localhost:5081` · Scalar: `http://localhost:5081/scalar/v1`.
- Trong môi trường `Development`, ứng dụng tự áp dụng migration, seed dữ liệu mẫu và tạo tài khoản Admin mẫu (`admin@eduhub.local` / `Admin@12345`).
- Các biến môi trường có thể ghi đè: `ConnectionStrings__Default`, `Redis__ConnectionString`, `Jwt__SecretKey`.

## Các endpoint chính

| Method | URI | Quyền | Mã trạng thái |
|---|---|---|---|
| `POST` | `/api/auth/register` | Công khai | 201, 400, 409 |
| `POST` | `/api/auth/login` | Công khai | 200, 400, 401 |
| `GET` | `/api/auth/me` | Đã đăng nhập | 200, 401 |
| `GET` | `/api/courses/catalog` | Công khai (Output Cache 60s + `Cache-Control`) | 200 |
| `GET` | `/api/courses`, `/api/courses/{id}` | Công khai (Redis / `IMemoryCache`) | 200, 400, 404 |
| `POST`, `PUT` | `/api/courses` | Policy `AdminOnly` | 201/200, 400, 401, 403, 404, 409 |
| `DELETE` | `/api/courses/{id}` | Policy `CanDeleteCourses` | 204, 401, 403, 404, 409 |
| `GET`, `POST` | `/api/members` | Policy `AdminOnly` | 200, 201, 400, 401, 403, 404, 409 |
| `POST`, `PATCH` | Đăng ký khoá học | Đã đăng nhập | 201/200, 400, 401, 404, 409 |
| `GET` | `/api/courses/{id}/registrations` | Policy `AdminOnly` | 200, 401, 403, 404 |
| `GET` | `/api/weather` | Công khai | 200, 502, 503, 504 |
