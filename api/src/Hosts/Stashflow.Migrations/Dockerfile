FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo

COPY .editorconfig global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet publish src/Hosts/Stashflow.Migrations/Stashflow.Migrations.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/runtime:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .

ENTRYPOINT ["dotnet", "Stashflow.Migrations.dll"]
