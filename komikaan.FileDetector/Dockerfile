#See https://aka.ms/containerfastmode to understand how Visual Studio uses this Dockerfile to build your images for faster debugging.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# komikaan.Common comes from ./packages (see nuget.config), so the config and the vendored
# package have to be copied before restore runs.
COPY ["nuget.config", "./"]
COPY ["packages/", "./packages/"]
COPY ["komikaan.FileDetector/komikaan.FileDetector.csproj", "komikaan.FileDetector/"]
RUN dotnet restore "komikaan.FileDetector/komikaan.FileDetector.csproj"
COPY . .
WORKDIR "/src/komikaan.FileDetector"
RUN dotnet build "komikaan.FileDetector.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "komikaan.FileDetector.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "komikaan.FileDetector.dll"]