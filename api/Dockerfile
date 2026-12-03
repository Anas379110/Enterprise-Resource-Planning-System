FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ErpPlatform.sln ./
COPY src/Erp.Api/Erp.Api.csproj src/Erp.Api/
COPY tests/Erp.Tests/Erp.Tests.csproj tests/Erp.Tests/
COPY tests/Erp.ArchitectureTests/Erp.ArchitectureTests.csproj tests/Erp.ArchitectureTests/
RUN dotnet restore
COPY . .
RUN dotnet publish src/Erp.Api/Erp.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Erp.Api.dll"]
