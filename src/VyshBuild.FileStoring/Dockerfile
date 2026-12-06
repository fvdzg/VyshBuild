FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/VyshBuild.Contracts/VyshBuild.Contracts.csproj src/VyshBuild.Contracts/
COPY src/VyshBuild.FileStoring/VyshBuild.FileStoring.csproj src/VyshBuild.FileStoring/
RUN dotnet restore src/VyshBuild.FileStoring/VyshBuild.FileStoring.csproj

COPY src/VyshBuild.Contracts/ src/VyshBuild.Contracts/
COPY src/VyshBuild.FileStoring/ src/VyshBuild.FileStoring/
RUN dotnet publish src/VyshBuild.FileStoring/VyshBuild.FileStoring.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.FileStoring.dll"]