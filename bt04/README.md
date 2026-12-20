# EduHub mini — Bài tập 04

Bài làm cho **Bài tập 04**, môn **IN4533 — Lập trình Back End**: đóng gói API EduHub (.NET 10) bằng Docker multi-stage, chạy 2 instance API sau Nginx (reverse proxy + cân bằng tải + phục vụ file tĩnh), lưu dữ liệu PostgreSQL trên volume bền vững và xử lý sự kiện bất đồng bộ qua Kafka cùng Email Worker idempotent.

```text
src/                Minimal API (.NET 10 + Npgsql + Kafka producer)
worker/             EduHub.EmailWorker (Kafka consumer + idempotent qua email_log)
sql/                01-schema.sql, 02-seed.sql, 03-email-log.sql
nginx/eduhub.conf   Cấu hình reverse proxy, load balancing và trang tĩnh
public/index.html   Trang web tĩnh phục vụ trực tiếp từ Nginx
docs/               docker.md, webserver.md, architecture.md
Dockerfile          Build multi-stage cho API (chạy user non-root)
compose.yaml        Toàn bộ hệ thống (nginx, api1, api2, postgres, kafka, kafka-init, worker)
scripts/smoke.sh    Kịch bản kiểm tra nhanh toàn bộ hệ thống
```

## Khởi chạy hệ thống

Yêu cầu Docker Desktop (Linux containers). Tạo tệp `.env` từ `.env.example` và đặt mật khẩu `DB_PASSWORD` (không commit `.env` lên Git):

```bash
cp .env.example .env
docker compose up -d --build
docker compose ps
```

Truy cập `http://localhost:8082` để mở trang tĩnh. Service `kafka-init` thoát với mã `0` sau khi tạo xong topic `registration-created`; các service còn lại ở trạng thái `Up` / `healthy`.

## Kiểm tra nhanh

```bash
# Kiểm tra API và cân bằng tải (header X-Instance luân phiên api1 / api2)
curl -i http://localhost:8082/api/v1/courses/1/registrations

# Tạo đăng ký mới và theo dõi worker xử lý sự kiện từ Kafka
curl -i -X POST http://localhost:8082/api/v1/courses/4/registrations \
     -H "Content-Type: application/json" -d '{"memberId": 5}'
docker compose logs -f worker

# Chạy smoke test tự động (Git Bash / WSL)
bash scripts/smoke.sh http://localhost:8082
```

## Dừng và dọn dẹp

```bash
docker compose down      # Dừng container nhưng giữ dữ liệu trong volume pgdata
docker compose down -v   # Dừng và xoá cả volume dữ liệu
```
