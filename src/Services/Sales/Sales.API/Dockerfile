FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar arquivos de projeto
COPY ["src/Services/Sales/Sales.API/Sales.API.csproj", "src/Services/Sales/Sales.API/"]
COPY ["src/Services/Sales/Sales.Application/Sales.Application.csproj", "src/Services/Sales/Sales.Application/"]
COPY ["src/Services/Sales/Sales.Domain/Sales.Domain.csproj", "src/Services/Sales/Sales.Domain/"]
COPY ["src/Services/Sales/Sales.Infrastructure/Sales.Infrastructure.csproj", "src/Services/Sales/Sales.Infrastructure/"]
COPY ["src/Shared/Shared.Common/Shared.Common.csproj", "src/Shared/Shared.Common/"]
COPY ["src/Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "src/Shared/Shared.Infrastructure/"]

# Restaurar dependências
RUN dotnet restore "src/Services/Sales/Sales.API/Sales.API.csproj"

# Copiar código fonte
COPY . .

# Build da aplicação
WORKDIR "/src/src/Services/Sales/Sales.API"
RUN dotnet build "Sales.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Sales.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Sales.API.dll"]
