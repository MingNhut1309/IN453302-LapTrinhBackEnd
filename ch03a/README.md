# EduHub.Api — Chương 3A

Bài làm chương 3 phần A, môn **IN4533 — Lập trình Back End**: Web API theo mô hình **Controller-based** trên **ASP.NET Core (.NET 10)** kết hợp **EF Core 10** và **PostgreSQL**.

## Yêu cầu và cách chạy

- .NET SDK 10.
- PostgreSQL 14+ (hoặc chạy bằng Docker: `docker compose up -d`).

```bash
dotnet run
```

Ở môi trường `Development`, ứng dụng tự động áp dụng EF Core migration và nạp dữ liệu mẫu khi khởi động:
- API: `http://localhost:5080`
- Tài liệu Scalar: `http://localhost:5080/scalar/v1`
- OpenAPI JSON: `http://localhost:5080/openapi/v1.json`

## Migration (EF Core)

```bash
dotnet tool restore
dotnet dotnet-ef migrations add InitialCreate
dotnet dotnet-ef database update
```

## Các endpoint chính

| Method | URI | Mã trạng thái |
|---|---|---|
| `GET` | `/api/courses?search=&page=1&size=10` | 200, 400 |
| `GET` | `/api/courses/{id}` | 200, 404 |
| `POST` | `/api/courses` | 201, 400, 409 |
| `PUT` | `/api/courses/{id}` | 200, 400, 404, 409 |
| `DELETE` | `/api/courses/{id}` | 204, 404, 409 |
| `GET`, `POST` | `/api/members` · `GET /api/members/{id}` | 200, 201, 400, 404, 409 |
| `GET` | `/api/courses/{courseId}/registrations?status=` | 200, 404 |
| `POST` | `/api/courses/{courseId}/registrations` | 201, 400, 404, 409 |
| `PATCH` | `/api/registrations/{id}` | 200, 400, 404, 409 |
