# syntax=docker/dockerfile:1
# Image de l'API Marmite. Contexte de build : le dossier backend/.
#   docker build -t marmite-api backend

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Les fichiers de projet d'abord : la restauration reste en cache tant qu'ils ne changent pas.
COPY src/Marmite.SharedKernel/*.csproj          Marmite.SharedKernel/
COPY src/Marmite.Domain/*.csproj                Marmite.Domain/
COPY src/Marmite.Application/*.csproj           Marmite.Application/
COPY src/Marmite.Contracts/*.csproj             Marmite.Contracts/
COPY src/Marmite.Infrastructure.Common/*.csproj Marmite.Infrastructure.Common/
COPY src/Marmite.Persistence/*.csproj           Marmite.Persistence/
COPY src/Marmite.Infrastructure/*.csproj        Marmite.Infrastructure/
COPY src/Marmite.Api/*.csproj                   Marmite.Api/
RUN dotnet restore Marmite.Api/Marmite.Api.csproj

COPY src/ .
RUN dotnet publish Marmite.Api/Marmite.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

# Utilisateur non privilégié.
USER $APP_UID

# Le port est fourni par l'hébergeur via PORT (Render, Railway...) ; 8080 par défaut.
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://0.0.0.0:8080 \
    DOTNET_gcServer=0 \
    DOTNET_GCHeapHardLimitPercent=70

EXPOSE 8080
ENTRYPOINT ["dotnet", "Marmite.Api.dll"]
