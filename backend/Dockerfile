FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY StudentFeeLedger.sln ./
COPY StudentFeeLedger.Api.csproj ./
RUN dotnet restore StudentFeeLedger.Api.csproj
COPY src/ src/
RUN dotnet publish StudentFeeLedger.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "StudentFeeLedger.Api.dll"]
