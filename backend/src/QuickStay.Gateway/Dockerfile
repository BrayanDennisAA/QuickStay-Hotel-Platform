FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/src/QuickStay.Gateway/QuickStay.Gateway.csproj QuickStay.Gateway/

RUN dotnet clean QuickStay.Gateway/QuickStay.Gateway.csproj -c Release
RUN dotnet restore QuickStay.Gateway/QuickStay.Gateway.csproj

COPY backend/src/QuickStay.Gateway/ QuickStay.Gateway/
RUN dotnet publish QuickStay.Gateway/QuickStay.Gateway.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "QuickStay.Gateway.dll"]
