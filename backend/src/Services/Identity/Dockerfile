# Multi-stage Dockerfile for Identity Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Identity/IdentityService.csproj", "src/Services/Identity/"]
RUN dotnet restore "src/Services/Identity/IdentityService.csproj"

COPY . .
WORKDIR "/src/src/Services/Identity"
RUN dotnet publish "IdentityService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "IdentityService.dll"]
