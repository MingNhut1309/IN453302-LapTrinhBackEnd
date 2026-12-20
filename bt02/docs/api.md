# Thiết kế REST API — registrations

Tiền tố đường dẫn: `/api/v1`. Dữ liệu trao đổi dùng JSON (`application/json`), phản hồi lỗi tuân theo chuẩn Problem Details (`application/problem+json`, RFC 9457).

## Bảng thiết kế endpoint

| Chức năng | Method | URI | Mã thành công | Mã lỗi có thể gặp |
|---|---|---|---|---|
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | 200 | 404 (không tìm thấy khoá học) |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | 201 (có header `Location`) | 400 (`memberId` không hợp lệ), 404 (không có khoá học hoặc thành viên), 409 (đã đăng ký trước đó hoặc hết chỗ) |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{id}` (body `{"status": "confirmed"}`) | 200 | 400 (`status` sai giá trị), 404 (không tìm thấy phiếu), 409 (phiếu đã huỷ) |
| Huỷ đăng ký | `PATCH` | `/api/v1/registrations/{id}` (body `{"status": "cancelled"}`) | 200 | 400 (`status` sai giá trị), 404 (không tìm thấy phiếu), 409 (phiếu đã huỷ) |

Một số quy ước áp dụng:
- Tên tài nguyên ở URI dùng danh từ số nhiều (`courses`, `registrations`), không đưa động từ vào đường dẫn.
- Khi lấy danh sách hoặc tạo mới theo khoá học thì đặt lồng dưới `/courses/{courseId}/registrations`; khi cập nhật một phiếu cụ thể thì truy cập trực tiếp qua `/registrations/{id}`.
- Dùng `PATCH` để cập nhật riêng trường `status` thay vì `PUT`; huỷ đăng ký chỉ đổi trạng thái sang `cancelled` để lưu vết thay vì xoá hẳn bằng `DELETE`.
- Phiếu ở trạng thái `cancelled` không thể chuyển sang trạng thái khác (trả 409), và một thành viên không thể tạo bản ghi trùng cho cùng khoá học do ràng buộc `UNIQUE (member_id, course_id)`.

## JSON mẫu cho chức năng tạo đăng ký

### Request

```http
POST /api/v1/courses/2/registrations
Content-Type: application/json

{
  "memberId": 3
}
```

### Response thành công (201 Created)

```http
HTTP/1.1 201 Created
Location: /api/v1/registrations/8
Content-Type: application/json

{
  "id": 8,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi trùng đăng ký (409 Conflict)

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Duplicate registration",
  "status": 409,
  "detail": "Member 3 has already registered for course 2."
}
```

### Response lỗi dữ liệu đầu vào (400 Bad Request)

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "memberId": ["memberId must be a positive integer."]
  }
}
```
