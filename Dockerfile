FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ZonaGest.sln ./
COPY ZonaGest.Domain/ZonaGest.Domain.csproj ZonaGest.Domain/
COPY ZonaGest.Application/ZonaGest.Application.csproj ZonaGest.Application/
COPY ZonaGest.Infrastructure/ZonaGest.Infrastructure.csproj ZonaGest.Infrastructure/
COPY ZonaGest.Api/ZonaGest.Api.csproj ZonaGest.Api/

RUN dotnet restore ZonaGest.sln

COPY ZonaGest.Domain/ ZonaGest.Domain/
COPY ZonaGest.Application/ ZonaGest.Application/
COPY ZonaGest.Infrastructure/ ZonaGest.Infrastructure/
COPY ZonaGest.Api/ ZonaGest.Api/

RUN dotnet publish ZonaGest.Api/ZonaGest.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
# Railway injeta PORT no runtime; ${PORT} no ENV da imagem não expande no build — use 8080 (Railway mapeia).
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ZonaGest.Api.dll"]