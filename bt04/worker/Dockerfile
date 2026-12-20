# syntax=docker/dockerfile:1
# Image for the email worker (worker/). Build context = the folder above (see compose.yaml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY worker/EduHub.EmailWorker.csproj worker/
RUN dotnet restore worker/EduHub.EmailWorker.csproj
COPY worker/ worker/
RUN dotnet publish worker/EduHub.EmailWorker.csproj -c Release -o /app/publish --no-restore

# A worker has no HTTP endpoint, so the plain .NET runtime is enough (no ASP.NET Core).
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "EduHub.EmailWorker.dll"]
