# Multi-stage Dockerfile for Analytics Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Analytics/AnalyticsService.csproj", "src/Services/Analytics/"]
RUN dotnet restore "src/Services/Analytics/AnalyticsService.csproj"

COPY . .
WORKDIR "/src/src/Services/Analytics"
RUN dotnet publish "AnalyticsService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AnalyticsService.dll"]
