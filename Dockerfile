FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY *.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine
WORKDIR /app
COPY --from=build /app/publish .

RUN apk add --no-cache icu-libs icu-data-full openssl ca-certificates wget
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
ENV ASPNETCORE_URLS=http://+:8080

RUN adduser -D -u 1000 appuser \
    && chown -R appuser:appuser /app \
    && mkdir -p /home/appuser/.aspnet/DataProtection-Keys \
    && chown -R appuser:appuser /home/appuser
USER appuser

EXPOSE 8080

ENTRYPOINT ["dotnet", "GlobalTaskApp.dll"]
