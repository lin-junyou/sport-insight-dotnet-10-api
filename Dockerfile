# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only what's needed to restore first (better layer caching)
COPY SportInsight.sln ./
COPY src/ ./src/
COPY tests/ ./tests/

# HUSKY=0 skips the git-hook install MSBuild target (no git in the image)
RUN dotnet publish src/SportInsight.API/SportInsight.API.csproj \
    -c Release -o /app -p:HUSKY=0

# --- Runtime stage ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./

# Persisted uploads live here (mount a volume in production)
RUN mkdir -p /app/wwwroot/uploads

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "SportInsight.API.dll"]
