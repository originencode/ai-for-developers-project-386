FROM node:24-bookworm-slim AS frontend
WORKDIR /web
COPY src/Calendar.WebApp/package.json src/Calendar.WebApp/pnpm-lock.yaml src/Calendar.WebApp/pnpm-workspace.yaml ./
RUN corepack enable && pnpm install --frozen-lockfile
COPY src/Calendar.WebApp/ ./
RUN pnpm build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /build
COPY global.json Directory.Build.props .editorconfig ./
COPY src/Calendar.WebApi/Calendar.WebApi.csproj src/Calendar.WebApi/
RUN dotnet restore src/Calendar.WebApi/Calendar.WebApi.csproj
COPY src/Calendar.WebApi/ src/Calendar.WebApi/
RUN dotnet publish src/Calendar.WebApi/Calendar.WebApi.csproj -c Release --no-restore -o /publish -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Calendar="Data Source=/data/calendar.db"
RUN install -d -o app -g app /data
COPY --from=backend /publish/ ./
COPY --from=frontend /web/dist/ ./wwwroot/
# UID of the app user in the .NET runtime image.
USER 1654
EXPOSE 8080
ENTRYPOINT ["dotnet", "Calendar.WebApi.dll"]
