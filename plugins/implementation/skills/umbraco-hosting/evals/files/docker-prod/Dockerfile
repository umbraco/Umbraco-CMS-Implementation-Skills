FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/Contoso.Web/Contoso.Web.csproj", "src/Contoso.Web/"]
RUN dotnet restore "src/Contoso.Web/Contoso.Web.csproj"
COPY . .
WORKDIR "/src/src/Contoso.Web"
RUN dotnet publish "Contoso.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
HEALTHCHECK --interval=15s --timeout=5s --retries=3 CMD curl -f http://localhost:8080/ || exit 1
ENTRYPOINT ["dotnet", "Contoso.Web.dll"]
