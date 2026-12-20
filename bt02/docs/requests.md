# Lệnh kiểm thử API (curl)

Các lệnh dưới đây chạy với API tại `http://localhost:5000` sau khi đã nạp dữ liệu mẫu từ `sql/02-seed.sql`. Tuỳ chọn `-i` dùng để in kèm HTTP status code và response headers.

| STT | Kịch bản kiểm thử | Mã kỳ vọng |
|---|---|---|
| 1 | Xem danh sách đăng ký của khoá 2 | 200 |
| 2 | Tạo mới đăng ký cho thành viên 4 vào khoá 3 | 201 |
| 3 | Gửi lại yêu cầu tạo đăng ký trùng (thành viên 4, khoá 3) | 409 |
| 4 | Xác nhận phiếu đăng ký số 2 | 200 |
| 5 | Huỷ phiếu đăng ký số 2 | 200 |
| 6 | Thử xác nhận lại phiếu đã huỷ (phiếu số 4) | 409 |
| 7 | Xem danh sách đăng ký của khoá không tồn tại (id = 99) | 404 |
| 8 | Tạo đăng ký với `memberId` không hợp lệ (`0`) | 400 |

```bash
# 1. Lấy danh sách đăng ký của khoá 2 -> 200 OK
curl -i http://localhost:5000/api/v1/courses/2/registrations

# 2. Tạo đăng ký mới -> 201 Created (kèm header Location)
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" \
     -d '{"memberId": 4}'

# 3. Tạo trùng đăng ký -> 409 Conflict
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" \
     -d '{"memberId": 4}'

# 4. Xác nhận phiếu số 2 -> 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" \
     -d '{"status": "confirmed"}'

# 5. Huỷ phiếu số 2 -> 200 OK
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
     -H "Content-Type: application/json" \
     -d '{"status": "cancelled"}'

# 6. Cập nhật phiếu đã bị huỷ (phiếu 4) -> 409 Conflict
curl -i -X PATCH http://localhost:5000/api/v1/registrations/4 \
     -H "Content-Type: application/json" \
     -d '{"status": "confirmed"}'

# 7. Khoá học không tồn tại -> 404 Not Found
curl -i http://localhost:5000/api/v1/courses/99/registrations

# 8. Dữ liệu memberId không hợp lệ -> 400 Bad Request
curl -i -X POST http://localhost:5000/api/v1/courses/3/registrations \
     -H "Content-Type: application/json" \
     -d '{"memberId": 0}'
```

Lưu ý: Khoá 4 có sức chứa `capacity = 2`, nên sau khi đăng ký thành công cho 2 thành viên đầu tiên, yêu cầu đăng ký thứ 3 sẽ trả về `409 Conflict` (`Course is full`).
