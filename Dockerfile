FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["RaceDayMVC/RaceDayMVC.csproj", "RaceDayMVC/"]
RUN dotnet restore "RaceDayMVC/RaceDayMVC.csproj"

COPY ["RaceDayMVC/", "RaceDayMVC/"]
WORKDIR "/src/RaceDayMVC"
RUN dotnet publish "RaceDayMVC.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV API_BASE_URL=http://host.docker.internal:5037
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "RaceDayMVC.dll"]
