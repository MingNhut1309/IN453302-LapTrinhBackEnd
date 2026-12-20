# Phần 4 — Kiến trúc

## Tách lớp đề xuất cho EduHub mini

Để tránh dồn toàn bộ xử lý vào `src/Program.cs`, có thể tổ chức mã nguồn theo kiến trúc 3 lớp với chiều phụ thuộc một chiều từ trên xuống dưới:

```text
Presentation   Program.cs (MapGet / MapPost / MapPatch)    Nhận HTTP request, validate đầu vào, trả JSON & status code
     │
     ▼
Business       RegistrationService                         Áp dụng quy tắc nghiệp vụ (còn chỗ, không trùng, không đổi phiếu đã huỷ)
     │
     ▼
Data           RegistrationRepository (Npgsql)             Thực thi truy vấn SQL có tham số
               KafkaRegistrationEventPublisher             Phát sự kiện registration-created sang Kafka
```

Phân loại các thành phần hiện có:

| Thành phần trong mã nguồn | Lớp tương ứng |
|---|---|
| `api.MapPost(...)`, `Results.Created`, `NotFound(...)`, `Conflict(...)` | Presentation |
| Kiểm tra `COUNT(r.id) >= c.capacity`, chặn cập nhật phiếu ở trạng thái `cancelled` | Business |
| Truy vấn `NpgsqlCommand` dùng tham số (`@courseId`, `@memberId`, `@id`), `CourseExists`, `MemberExists` | Data |
| `Messaging/RegistrationEventPublisher.cs` | Data (hoặc tầng Infrastructure trong Clean Architecture) |

Nếu áp dụng Clean Architecture: `Domain` (các thực thể và bất biến nghiệp vụ) ← `Application` (use case và các interface như `IRegistrationRepository`, `IRegistrationEventPublisher`) ← `Infrastructure` (cài đặt Npgsql, Kafka) và `Api` (endpoint, DI). Hiện mã nguồn đã có sẵn bước tách interface `IRegistrationEventPublisher` với lớp cài đặt `KafkaRegistrationEventPublisher`.

## Phân tách Command và Query (CQRS)

| Endpoint | Nhóm | Tên đề xuất |
|---|---|---|
| `GET /api/v1/courses/{courseId}/registrations` | Query | `GetCourseRegistrationsQuery` |
| `GET /api/v1/whoami` | Query | `WhoAmIQuery` |
| `POST /api/v1/courses/{courseId}/registrations` | Command | `RegisterForCourseCommand` |
| `PATCH /api/v1/registrations/{id}` (`confirmed`) | Command | `ConfirmRegistrationCommand` |
| `PATCH /api/v1/registrations/{id}` (`cancelled`) | Command | `CancelRegistrationCommand` |

Các **Command** chịu trách nhiệm thay đổi trạng thái hệ thống và kiểm soát luật nghiệp vụ, còn **Query** chỉ đọc dữ liệu và trả thẳng DTO tối ưu cho hiển thị.

## Thiết kế Aggregate

- **Course** đóng vai trò **Aggregate Root**, quản lý danh sách entity con **Registration**. **Member** là một Aggregate độc lập, nên `Course` chỉ tham chiếu qua `MemberId`.
- Các bất biến (invariants) do `Course` bảo vệ:
  1. Tổng số phiếu chưa bị huỷ không vượt quá `Capacity`.
  2. Mỗi `MemberId` chỉ tồn tại tối đa một phiếu đăng ký trong cùng khoá học (đồng thời được bảo vệ ở tầng CSDL bằng `UNIQUE (member_id, course_id)`).
  3. Phiếu đã chuyển sang `cancelled` không được phép đổi trạng thái thêm.
- Mọi thao tác như `Course.Enroll(memberId)` hay `Course.Cancel(registrationId)` đều đi qua Aggregate Root để đảm bảo quy tắc nghiệp vụ nhất quán tại một nơi duy nhất.
