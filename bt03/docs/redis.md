# Phần 1.1 — Redis bằng Docker và redis-cli

## Dựng Redis

Sử dụng Docker Compose để khởi chạy Redis (`redis:7`) cùng PostgreSQL (`docker compose up -d`), hoặc chạy container Redis riêng:

```bash
docker run -d --name eduhub-redis -p 6379:6379 redis:7
docker compose exec redis redis-cli
```

## Lệnh đã chạy và kết quả

| Lệnh | Kết quả | Ý nghĩa |
|---|---|---|
| `PING` | `PONG` | Xác nhận Redis đang hoạt động bình thường |
| `SET course:1 "Lap trinh Back End"` | `OK` | Lưu cặp key-value vào Redis |
| `GET course:1` | `"Lap trinh Back End"` | Đọc giá trị của key vừa lưu |
| `EXPIRE course:1 60` | `(integer) 1` | Gán thời gian sống (TTL) 60 giây cho key |
| `TTL course:1` | `(integer) 58` (lần sau: `53`, `49`...) | Kiểm tra số giây còn lại trước khi key hết hạn |
| `SET otp:42 "123456" EX 5` | `OK` | Ghi key mới đồng thời đặt TTL 5 giây |
| `GET otp:42` (sau > 5 giây) | `(nil)` | Key đã hết hạn và tự bị xoá |
| `INCR views:course:1` (2 lần) | `(integer) 1`, sau đó `(integer) 2` | Tăng bộ đếm nguyên tử lên 1 mỗi lần gọi |
| `DEL course:1` | `(integer) 1` | Xoá key `course:1` |
| `GET course:1` | `(nil)` | Không tìm thấy key sau khi xoá |
| `TTL course:1` | `(integer) -2` | `-2` báo key không tồn tại (`-1` là key tồn tại nhưng không đặt TTL) |

## Key của API trong Redis

Sau khi gọi `GET /api/v1/courses`, API lưu danh sách khoá học vào Redis với tiền tố `eduhub:` và TTL 60 giây:

```text
> SCAN 0 MATCH eduhub:*
1) "0"
2) 1) "eduhub:courses:list"
> TYPE eduhub:courses:list
hash
> TTL eduhub:courses:list
(integer) 57
> HGET eduhub:courses:list data
"[{\"Id\":1,\"Title\":\"L\\u1EADp tr\\u00ECnh Web\",\"Capacity\":40,\"Registered\":3}, ...]"
```

Do `IDistributedCache` lưu cache dưới dạng cấu trúc **hash** (chứa trường `data` và `absexp`), cần dùng `HGET eduhub:courses:list data` thay vì `GET`. Sau khi thực hiện thành công một yêu cầu `POST` hoặc `PATCH` đăng ký, API gọi `InvalidateAsync` để xoá key, khi đó `EXISTS eduhub:courses:list` trả về `(integer) 0`.

Ảnh chụp: `docs/images/redis-cli.png`, `docs/images/x-cache.png`.
