FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
<<<<<<< HEAD
COPY StudentFeeLedger.sln ./
COPY src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj src/StudentFeeLedger.Api/
RUN dotnet restore src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj
COPY src/ src/
RUN dotnet publish src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj -c Release -o /app --no-restore
=======

# Restore first, with only the project file, so the layer is cached until a dependency changes.
COPY StudentFeeLedger.sln ./
COPY src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj src/StudentFeeLedger.Api/
RUN dotnet restore src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj

# The .dockerignore keeps bin/ and obj/ out of the image, so the restored packages stay valid.
COPY src/ src/
RUN dotnet publish src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj -c Release -o /app
>>>>>>> origin/main

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
<<<<<<< HEAD
=======
ENV DOTNET_RUNNING_IN_CONTAINER=true
>>>>>>> origin/main
EXPOSE 8080
ENTRYPOINT ["dotnet", "StudentFeeLedger.Api.dll"]
