# Multi-stage Dockerfile for Interview Service
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

COPY ["src/Services/Interview/InterviewService.csproj", "src/Services/Interview/"]
RUN dotnet restore "src/Services/Interview/InterviewService.csproj"

COPY . .
WORKDIR "/src/src/Services/Interview"
RUN dotnet publish "InterviewService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "InterviewService.dll"]
