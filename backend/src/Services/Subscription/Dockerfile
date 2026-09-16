# Multi-stage Dockerfile for Subscription Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Subscription/SubscriptionService.csproj", "src/Services/Subscription/"]
RUN dotnet restore "src/Services/Subscription/SubscriptionService.csproj"

COPY . .
WORKDIR "/src/src/Services/Subscription"
RUN dotnet publish "SubscriptionService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SubscriptionService.dll"]
