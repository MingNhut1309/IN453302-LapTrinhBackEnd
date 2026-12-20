# Phần 1 — Docker

## Các lệnh thao tác chính

| Mục đích | Lệnh |
|---|---|
| Tạo file biến môi trường | `cp .env.example .env` và thiết lập `DB_PASSWORD` |
| Build riêng image API | `docker build -t eduhub-bt04-api:1.0 .` |
| Build và khởi chạy toàn bộ stack | `docker compose up -d --build` |
| Kiểm tra trạng thái service | `docker compose ps` |
| Theo dõi log API / Worker | `docker compose logs -f api1` · `docker compose logs -f worker` |
| Kết nối PostgreSQL trong container | `docker compose exec postgres psql -U eduhub eduhub` |
| Dừng container (giữ volume dữ liệu) | `docker compose down` |
| Dừng và xoá sạch volume | `docker compose down -v` |

## Giải thích Dockerfile multi-stage

- **Stage `build`**: Dùng image `mcr.microsoft.com/dotnet/sdk:10.0` để `restore` và `publish`. File `.csproj` được copy và `dotnet restore` trước khi copy mã nguồn để tận dụng layer cache của Docker mỗi khi chỉ sửa code.
- **Stage `final`**: Chỉ copy kết quả từ `/app/publish` sang runtime image `mcr.microsoft.com/dotnet/aspnet:10.0` nên kích thước image nhỏ hơn đáng kể và không chứa SDK hay mã nguồn.
- Container chạy dưới tài khoản không có quyền root (`USER $APP_UID`), mở cổng nội bộ `8080`, không nhúng mật khẩu hay chuỗi kết nối vào image.
- Tệp `.dockerignore` loại trừ `bin/`, `obj/`, `.git/`, `.env` khỏi build context.

## Tổ chức trong `compose.yaml`

- Các service `api1`, `api2` và `worker` kết nối PostgreSQL qua tên service `Host=postgres` (không dùng `localhost` vì mỗi container có namespace mạng riêng).
- `postgres` và `kafka` đều có `healthcheck`; API chỉ khởi động khi PostgreSQL đã `healthy` và `kafka-init` đã tạo xong topic (`service_completed_successfully`).
- Thư mục `sql/` được mount vào `/docker-entrypoint-initdb.d` để tự động nạp `01-schema.sql`, `02-seed.sql`, `03-email-log.sql` khi khởi tạo volume rỗng lần đầu.
- Mật khẩu CSDL lấy từ `.env` (không commit lên Git, chỉ đưa `.env.example`).
- Chỉ duy nhất `nginx` publish cổng ra máy host (`WEB_PORT`, mặc định `8082:80`); các service còn lại giao tiếp trong mạng nội bộ của Compose.

## Kiểm chứng dữ liệu bền vững qua `down` / `up`

```bash
curl -s -X POST http://localhost:8082/api/v1/courses/4/registrations \
  -H 'Content-Type: application/json' -d '{"memberId":5}'
# {"id":8,"memberId":5,"courseId":4,"status":"pending"}

docker compose down
docker compose up -d

curl -s http://localhost:8082/api/v1/courses/4/registrations
# [{"id":8,"memberId":5,"memberName":"Huỳnh Quốc Bảo","courseId":4,"status":"pending"}]
```

Dữ liệu vẫn còn sau khi chạy `docker compose down` và `up -d` vì PostgreSQL lưu dữ liệu trong named volume `pgdata` (độc lập với vòng đời container). Khi chạy lại `up -d`, volume đã có sẵn dữ liệu nên các script trong `sql/` không chạy lại; chỉ khi dùng `docker compose down -v` volume mới bị xoá để khởi tạo lại từ đầu.
