# Imagen para Render (Docker). Contexto de compilación: carpeta DashboardApi.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY NuGet.Config ./
COPY src/Prehospitalaria.Web/Prehospitalaria.Web.csproj src/Prehospitalaria.Web/
RUN dotnet restore src/Prehospitalaria.Web/Prehospitalaria.Web.csproj
COPY src/Prehospitalaria.Web/ src/Prehospitalaria.Web/
RUN dotnet publish src/Prehospitalaria.Web/Prehospitalaria.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
# Render inyecta PORT; la app escucha en 0.0.0.0:$PORT (ver Program.cs).
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://0.0.0.0:8080 \
    DOTNET_EnableDiagnostics=0
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Prehospitalaria.Web.dll"]
