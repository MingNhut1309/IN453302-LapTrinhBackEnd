# syntax=docker/dockerfile:1

# Giai đoạn 1: khôi phục gói và publish bằng .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/EduHub.Api/EduHub.Api.csproj src/EduHub.Api/
RUN dotnet restore src/EduHub.Api/EduHub.Api.csproj
COPY src/EduHub.Api/ src/EduHub.Api/
RUN dotnet publish src/EduHub.Api/EduHub.Api.csproj -c Release -o /app/publish --no-restore

# Giai đoạn 2: chạy ứng dụng trên runtime image nhẹ với tài khoản non-root
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.Api.dll"]
