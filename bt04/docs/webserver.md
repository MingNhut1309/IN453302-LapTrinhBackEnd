# Phần 2 — Web server

## 2.1 Reverse proxy

Nginx đóng vai trò điểm vào duy nhất của hệ thống (`http://localhost:8082`). Mọi yêu cầu có tiền tố `/api/` được chuyển tiếp về upstream `eduhub_api` kèm các header chuyển tiếp:

| Header | Vai trò |
|---|---|
| `Host` | Giữ nguyên tên miền mà client gửi lên |
| `X-Real-IP` | Địa chỉ IP thực của client |
| `X-Forwarded-For` | Chuỗi địa chỉ IP qua các tầng proxy |
| `X-Forwarded-Proto` | Giao thức ban đầu (`http` hoặc `https`) |

Ở phía ASP.NET Core, `app.UseForwardedHeaders()` được gọi đầu pipeline (xoá `KnownIPNetworks` và `KnownProxies` vì IP container Nginx được cấp động trong mạng Docker). Kết quả kiểm tra endpoint `/api/v1/whoami`:

```bash
curl -s http://localhost:8082/api/v1/whoami
# {"instance":"api1","remoteIp":"192.168.155.1","scheme":"http"}
```

Nếu không cấu hình `UseForwardedHeaders`, API sẽ chỉ thấy IP nội bộ của container Nginx. Đồng thời, nhờ `ForwardLimit = 1` mặc định, header `X-Forwarded-For` giả mạo từ client sẽ bị bỏ qua vì API chỉ đọc giá trị cuối do Nginx gắn thêm.

## 2.2 Load balancing

Cụm upstream gồm `api1:8080` và `api2:8080`, sử dụng thuật toán mặc định round robin kết hợp `zone eduhub_api 64k` để các worker process của Nginx dùng chung bộ đếm:

```bash
for i in 1 2 3 4; do
  curl -s -D - -o /dev/null http://localhost:8082/api/v1/courses/1/registrations | grep -i x-instance
done
# X-Instance: api1
# X-Instance: api2
# X-Instance: api1
# X-Instance: api2
```

Tham số `max_fails=3 fail_timeout=30s` giúp Nginx tạm loại instance gặp sự cố trong 30 giây và chuyển toàn bộ lưu lượng sang instance còn lại (ví dụ khi dừng `api2`, mọi request vẫn được `api1` xử lý bình thường).

**Lý do API cần thiết kế stateless:** Khi cân bằng tải round robin, các request liên tiếp của cùng một người dùng có thể đi tới các instance khác nhau. Nếu ứng dụng lưu phiên đăng nhập, giỏ hàng hay trạng thái tạm trong bộ nhớ RAM của từng container thì request sau sang container khác sẽ không thấy dữ liệu. Vì vậy, mọi trạng thái dùng chung phải được đẩy ra ngoài (PostgreSQL, Redis hoặc token JWT gửi kèm request) để các instance API có thể mở rộng ngang linh hoạt.

## 2.3 Phục vụ file tĩnh và IIS

- Khối `location /` trong `nginx/eduhub.conf` trả trực tiếp tệp `public/index.html` từ `/usr/share/nginx/html` mà không đi qua Kestrel. Vì giao diện và API cùng chạy qua cổng `8082` của Nginx nên không phát sinh vấn đề CORS.
- **IIS (Internet Information Services)** là web server tích hợp sẵn trên Windows Server, quản trị qua IIS Manager (Site, Binding, Application Pool), phù hợp với hạ tầng Windows cần Windows Authentication hoặc Active Directory. Để chạy ứng dụng ASP.NET Core trên IIS, cần cài **Hosting Bundle** (chứa **ASP.NET Core Module — ANCM**); khi publish sẽ tạo `web.config` khai báo `AspNetCoreModuleV2`. Với `hostingModel="inprocess"`, ứng dụng chạy trực tiếp trong tiến trình `w3wp.exe` cho hiệu năng cao; với `outofprocess`, IIS làm reverse proxy chuyển tiếp tới Kestrel tương tự Nginx. Application Pool của ứng dụng ASP.NET Core được cấu hình ở chế độ **No Managed Code**.
