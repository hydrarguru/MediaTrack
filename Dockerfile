FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/MediaTrack.Contracts/MediaTrack.Contracts.csproj src/MediaTrack.Contracts/
COPY src/MediaTrack.Api/MediaTrack.Api.csproj src/MediaTrack.Api/
RUN dotnet restore src/MediaTrack.Api
COPY src/MediaTrack.Contracts/ src/MediaTrack.Contracts/
COPY src/MediaTrack.Api/ src/MediaTrack.Api/
RUN dotnet publish src/MediaTrack.Api --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
RUN mkdir /home/app/.aspnet
ENTRYPOINT ["dotnet", "MediaTrack.Api.dll"]
