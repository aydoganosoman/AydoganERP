# Build from the repository root so that every module project is in the build context:
#   docker build -f src/WebAPI/AydoganERP.WebAPI/Dockerfile -t aydoganerp-api .

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore src/WebAPI/AydoganERP.WebAPI/AydoganERP.WebAPI.csproj
RUN dotnet publish src/WebAPI/AydoganERP.WebAPI/AydoganERP.WebAPI.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
USER $APP_UID
ENTRYPOINT ["dotnet", "AydoganERP.WebAPI.dll"]
