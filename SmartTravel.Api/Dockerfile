FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartTravel.Api/SmartTravel.Api.csproj", "SmartTravel.Api/"]
COPY ["SmartTravel.Shared/SmartTravel.Shared.csproj", "SmartTravel.Shared/"]
RUN dotnet restore "SmartTravel.Api/SmartTravel.Api.csproj"
COPY . .
WORKDIR "/src/SmartTravel.Api"
RUN dotnet build "SmartTravel.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SmartTravel.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SmartTravel.Api.dll"]
