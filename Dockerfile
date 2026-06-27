# syntax=docker/dockerfile:1

# --- Étape de build ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["Projet.csproj", "./"]
RUN dotnet restore "Projet.csproj"
COPY . .
RUN dotnet publish "Projet.csproj" -c Release -o /app/publish /p:UseAppHost=false

# --- Étape d'exécution ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
# Render fournit la variable $PORT ; Kestrel doit écouter dessus (défaut 10000)
EXPOSE 10000
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000} dotnet Projet.dll"]
