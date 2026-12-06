FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/VyshBuild.Contracts/VyshBuild.Contracts.csproj src/VyshBuild.Contracts/
COPY src/VyshBuild.Gateway/VyshBuild.Gateway.csproj src/VyshBuild.Gateway/
RUN dotnet restore src/VyshBuild.Gateway/VyshBuild.Gateway.csproj

COPY src/VyshBuild.Contracts/ src/VyshBuild.Contracts/
COPY src/VyshBuild.Gateway/ src/VyshBuild.Gateway/
RUN dotnet publish src/VyshBuild.Gateway/VyshBuild.Gateway.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.Gateway.dll"]