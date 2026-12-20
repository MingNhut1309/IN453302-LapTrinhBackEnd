# EduHub mini — Bài tập 03

Bài làm cho **Bài tập 03**, môn **IN4533 — Lập trình Back End**: mở rộng API của BT02 với cache-aside bằng Redis, cấu hình bảo mật (CORS, rate limiting, quản lý secret, HTTPS) và bộ kiểm thử tự động bằng xUnit, Moq và `WebApplicationFactory`.

```text
sql/01-schema.sql   sql/02-seed.sql            # Lược đồ và dữ liệu mẫu (CSDL eduhub_bt03)
src/EduHub.MiniApi/
  Program.cs                                   # Cấu hình Redis, CORS, rate limiting, HTTPS và endpoints
  Data/                                        # Repository PostgreSQL qua IEduHubRepository
  Caching/CourseService.cs                     # Cache-aside và xoá cache khi ghi
  Rules/RegistrationRules.cs                   # Quy tắc nghiệp vụ đăng ký
tests/EduHub.MiniApi.Tests/                    # Unit test & Integration test (xUnit + Moq)
docs/redis.md   docs/security.md               # Báo cáo phần Redis và bảo mật
docker-compose.yml  .env.example               # PostgreSQL 18 + Redis 7
```

## Chạy ứng dụng

Yêu cầu .NET SDK 10 và Docker.

```bash
cp .env.example .env
docker compose up -d

cd src/EduHub.MiniApi
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5433;Database=eduhub_bt03;Username=postgres;Password=<mật khẩu trong .env>"
dotnet run
```

API chạy tại `http://localhost:5003`. Để khởi tạo lại dữ liệu CSDL từ đầu: `docker compose down -v && docker compose up -d`.

### Các endpoint chính

| Endpoint | Mã trạng thái | Ghi chú |
|---|---|---|
| `GET /api/v1/courses` | 200 | Kèm header `X-Cache: HIT \| MISS`; lưu Redis với key `eduhub:courses:list` (TTL 60s) |
| `POST /api/v1/courses/{courseId}/registrations` | 201, 400, 404, 409, 429 | Giới hạn tần suất `writes`, xoá cache sau khi tạo |
| `PATCH /api/v1/registrations/{id}` | 200, 400, 404, 409, 429 | Giới hạn tần suất `writes`, xoá cache sau khi cập nhật |

## Chạy kiểm thử

Tại thư mục gốc (`EduHub.Bt03.slnx`), chạy:

```bash
dotnet test
```

Toàn bộ unit test và integration test đều sử dụng `FakeEduHubRepository` và bộ nhớ cache trong RAM nên có thể chạy độc lập không cần PostgreSQL hay Redis.
