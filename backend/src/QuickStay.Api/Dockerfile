FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/src/QuickStay.Api/QuickStay.Api.csproj QuickStay.Api/

RUN dotnet clean QuickStay.Api/QuickStay.Api.csproj -c Release
RUN dotnet restore QuickStay.Api/QuickStay.Api.csproj

COPY backend/src/QuickStay.Api/ QuickStay.Api/
RUN dotnet publish QuickStay.Api/QuickStay.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "QuickStay.Api.dll"]