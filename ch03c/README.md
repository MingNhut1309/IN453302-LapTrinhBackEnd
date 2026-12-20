# EduHub.Api — Chương 3C

Bài làm chương 3 phần C, môn **IN4533 — Lập trình Back End**: mở rộng `EduHub.Api` (.NET 10, EF Core 10 + PostgreSQL) với **Structured Logging** (Serilog, `X-Correlation-Id`), **Kiểm thử tự động** (xUnit, Moq, `WebApplicationFactory`, Postman/Newman) và **Đóng gói / CI** (Dockerfile multi-stage, Docker Compose, GitHub Actions).

## Yêu cầu

- .NET SDK 10.
- Docker (cho PostgreSQL và chạy bằng Docker Compose).
- Node.js (nếu chạy collection Postman bằng Newman).

## Chạy khi phát triển

```bash
dotnet run --project src/EduHub.Api
```

- API: `http://localhost:5082` · Scalar: `/scalar/v1` · Health check: `/health`.
- Log được ghi ra Console (kèm `{CorrelationId}`) và tệp JSON xoay vòng theo ngày tại `src/EduHub.Api/logs/` (tự tắt khi `LogFile:Path` rỗng).

## Chạy kiểm thử

```bash
dotnet test
dotnet test --collect:"XPlat Code Coverage" --results-directory ./coverage
npx -y newman run postman/eduhub.postman_collection.json -e postman/eduhub.postman_environment.json
```

## Chạy bằng Docker Compose

```bash
cp .env.example .env
docker compose up -d --build --wait
curl http://localhost:5082/health
docker compose logs -f api
docker compose down
```
