# Phần 2 — Bảo mật

## 2.1 CORS

API cấu hình policy `EduHubWeb` chỉ cho phép origin từ cấu hình `Cors:AllowedOrigins` (`http://localhost:5173`), các method `GET`, `POST`, `PATCH`, header `Content-Type`, expose header `X-Cache` để JavaScript phía trình duyệt đọc được và cache preflight trong 10 phút. Middleware `UseCors` được đặt trước `UseRateLimiter` để request preflight `OPTIONS` không bị tính vào giới hạn lượt gọi.

```http
# Origin hợp lệ (http://localhost:5173)
$ curl -i -X OPTIONS http://localhost:5003/api/v1/courses/1/registrations \
    -H "Origin: http://localhost:5173" \
    -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: content-type"

HTTP/1.1 204 No Content
Access-Control-Allow-Headers: Content-Type
Access-Control-Allow-Methods: GET,POST,PATCH
Access-Control-Allow-Origin: http://localhost:5173
Access-Control-Max-Age: 600

# Origin không nằm trong danh sách cho phép
$ curl -i -X OPTIONS http://localhost:5003/api/v1/courses/1/registrations \
    -H "Origin: http://evil.example" \
    -H "Access-Control-Request-Method: POST" \
    -H "Access-Control-Request-Headers: content-type"

HTTP/1.1 204 No Content
```

Origin lạ không nhận được header `Access-Control-Allow-Origin` vì server đối chiếu `Origin` với danh sách `AllowedOrigins` và chỉ gắn header này khi khớp; khi thiếu header này, trình duyệt sẽ chặn trang web đọc phản hồi từ API.

## 2.2 Rate limiting

Áp dụng thuật toán Fixed Window với policy tên `writes`: tối đa **5 request / 60 giây** (`RateLimiting:PermitLimit = 5`, `RateLimiting:WindowSeconds = 60`, `QueueLimit = 0`), gắn lên hai endpoint ghi dữ liệu (`POST /api/v1/courses/{courseId}/registrations` và `PATCH /api/v1/registrations/{id}`). Khi vượt ngưỡng từ request thứ 6, API trả về `429 Too Many Requests` theo chuẩn `application/problem+json` kèm header `Retry-After`:

```http
HTTP/1.1 429 Too Many Requests
Content-Type: application/problem+json
Retry-After: 54

{
  "type": "https://tools.ietf.org/html/rfc6585#section-4",
  "title": "Too Many Requests",
  "status": 429,
  "detail": "Too many write requests. Please wait and try again."
}
```

## 2.3 Secret và HTTPS

- Không lưu mật khẩu CSDL trong `appsettings.json`. Ở môi trường phát triển, chuỗi kết nối đầy đủ được lưu qua `dotnet user-secrets`:

  ```bash
  cd src/EduHub.MiniApi
  dotnet user-secrets set "ConnectionStrings:Default" \
    "Host=localhost;Port=5433;Database=eduhub_bt03;Username=postgres;Password=<mật khẩu trong .env>"
  ```

  Khi triển khai ở môi trường khác, truyền qua biến môi trường `ConnectionStrings__Default`. Tệp `.env` dùng cho Docker Compose đã được đưa vào `.gitignore`.
- `app.UseHsts()` và `app.UseHttpsRedirection()` chỉ kích hoạt khi ứng dụng không chạy ở môi trường `Development` (`!app.Environment.IsDevelopment()`).

## Vì sao truy vấn tham số chống được SQL injection?

Khi dùng truy vấn tham số (như `WHERE id = @id`), hệ quản trị CSDL nhận cấu trúc câu lệnh SQL và giá trị tham số ở hai phần riêng biệt, sau đó biên dịch kế hoạch thực thi cho câu SQL trước rồi mới gán giá trị vào vị trí tham số. Nhờ vậy, dữ liệu người dùng nhập vào luôn được xử lý như giá trị thuần chứ không bao giờ được diễn giải thành từ khoá hay cú pháp SQL. Ví dụ, nếu kẻ tấn công truyền chuỗi `' OR '1'='1` hoặc `1; DROP TABLE registrations; --`, truy vấn tham số chỉ tìm bản ghi có giá trị khớp đúng chuỗi đó (hoặc báo lỗi kiểu dữ liệu) thay vì làm thay đổi logic điều kiện `WHERE` hay chạy thêm lệnh phá hoại như cách nối chuỗi trực tiếp.
