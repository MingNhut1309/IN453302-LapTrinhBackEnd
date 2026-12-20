# EduHub mini — Bài tập 02

Bài làm cho **Bài tập 02**, môn **IN4533 — Lập trình Back End**, gồm các tệp SQL cho PostgreSQL, tài liệu thiết kế REST API và ứng dụng Minimal API (.NET 10 + Npgsql).

```text
sql/01-schema.sql   sql/02-seed.sql   sql/03-queries.sql   # Phần 1: CSDL và truy vấn
docs/api.md         docs/requests.md                        # Phần 2 & 3.1: Thiết kế API và kiểm thử curl
src/                Minimal API (EduHub.MiniApi)            # Phần 3.2: Cài đặt endpoint
docker-compose.yml  Cấu hình PostgreSQL bằng Docker
```

## 1. Khởi chạy PostgreSQL

Sử dụng Docker Compose để chạy PostgreSQL (CSDL `eduhub_bt02`, tài khoản `postgres` / `postgres`, ánh xạ cổng `5433:5432`):

```bash
docker compose up -d
```

## 2. Nạp lược đồ và dữ liệu mẫu

```bash
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/01-schema.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/02-seed.sql
docker compose exec -T postgres psql -U postgres -d eduhub_bt02 < sql/03-queries.sql
```

## 3. Chạy API và kiểm thử

Yêu cầu .NET SDK 10:

```bash
cd src
dotnet run
```

API chạy tại `http://localhost:5000`. Có thể ghi đè chuỗi kết nối bằng biến môi trường `ConnectionStrings__Default` nếu dùng cấu hình PostgreSQL khác.

Các endpoint đã cài đặt:
- `GET /api/v1/courses/{courseId}/registrations` (200, 404)
- `POST /api/v1/courses/{courseId}/registrations` (201, 400, 404, 409)
- `PATCH /api/v1/registrations/{id}` (200, 400, 404, 409)

Xem chi tiết thiết kế tại [`docs/api.md`](docs/api.md) và các lệnh kiểm thử tại [`docs/requests.md`](docs/requests.md).
