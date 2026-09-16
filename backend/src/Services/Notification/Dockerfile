# Multi-stage Dockerfile for Notification Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Notification/NotificationService.csproj", "src/Services/Notification/"]
RUN dotnet restore "src/Services/Notification/NotificationService.csproj"

COPY . .
WORKDIR "/src/src/Services/Notification"
RUN dotnet publish "NotificationService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "NotificationService.dll"]
