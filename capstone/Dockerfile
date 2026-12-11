# syntax=docker/dockerfile:1
# Build from the REPOSITORY ROOT so the shared build files are in the context:
#   docker build -f capstone/Dockerfile -t tasktracker-api .

# ---- build stage: the full SDK (about 900 MB). Never shipped. ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only what restore needs first. This layer is cached until a dependency changes,
# so editing a .cs file does not re-download NuGet packages. (Same idea as copying
# package.json + lockfile before `npm ci`.)
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY capstone/src/TaskTracker.Api/TaskTracker.Api.csproj capstone/src/TaskTracker.Api/
RUN dotnet restore capstone/src/TaskTracker.Api/TaskTracker.Api.csproj

COPY capstone/src/TaskTracker.Api/ capstone/src/TaskTracker.Api/
RUN dotnet publish capstone/src/TaskTracker.Api/TaskTracker.Api.csproj \
    --configuration Release --no-restore --output /app/publish

# ---- runtime stage: ASP.NET Core runtime only (about 230 MB), no compiler, no source. ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# A writable place for the SQLite file, owned by the non-root user the image provides.
RUN mkdir /data && chown $APP_UID /data
VOLUME /data

COPY --from=build /app/publish .

# Configuration through the environment (module 08 and 20): no rebuild per environment.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Tasks="Data Source=/data/tasktracker.db"
EXPOSE 8080

# Never run as root. $APP_UID is defined by the official .NET images (user "app").
USER $APP_UID

ENTRYPOINT ["dotnet", "TaskTracker.Api.dll"]
