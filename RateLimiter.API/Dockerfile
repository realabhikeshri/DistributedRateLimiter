# =============================
# BUILD STAGE
# =============================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY *.sln .
COPY RateLimiter.API/ RateLimiter.API/
COPY RateLimiter.Application/ RateLimiter.Application/
COPY RateLimiter.Domain/ RateLimiter.Domain/
COPY RateLimiter.Infrastructure/ RateLimiter.Infrastructure/

RUN dotnet restore RateLimiter.API/RateLimiter.API.csproj

RUN dotnet publish RateLimiter.API/RateLimiter.API.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# =============================
# RUNTIME STAGE
# =============================
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "RateLimiter.API.dll"]