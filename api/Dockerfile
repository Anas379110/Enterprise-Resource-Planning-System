FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG SERVICE=Erp.Gateway
WORKDIR /src
COPY src/ src/
RUN dotnet restore src/${SERVICE}/${SERVICE}.csproj
RUN dotnet publish src/${SERVICE}/${SERVICE}.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
ARG SERVICE=Erp.Gateway
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 SERVICE_DLL=${SERVICE}.dll
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet $SERVICE_DLL"]
