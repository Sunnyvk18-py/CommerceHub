FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY CommerceHub.API/CommerceHub.API.csproj CommerceHub.API/
RUN dotnet restore CommerceHub.API/CommerceHub.API.csproj
COPY CommerceHub.API/ CommerceHub.API/
WORKDIR /src/CommerceHub.API
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "CommerceHub.API.dll"]
