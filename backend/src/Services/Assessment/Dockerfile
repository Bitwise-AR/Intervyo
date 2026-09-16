# Multi-stage Dockerfile for Assessment Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Assessment/AssessmentService.csproj", "src/Services/Assessment/"]
RUN dotnet restore "src/Services/Assessment/AssessmentService.csproj"

COPY . .
WORKDIR "/src/src/Services/Assessment"
RUN dotnet publish "AssessmentService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AssessmentService.dll"]
