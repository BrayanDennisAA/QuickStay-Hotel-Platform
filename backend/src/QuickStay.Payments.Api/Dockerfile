FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/src/QuickStay.Payments.Api/QuickStay.Payments.Api.csproj QuickStay.Payments.Api/

RUN dotnet clean QuickStay.Payments.Api/QuickStay.Payments.Api.csproj -c Release
RUN dotnet restore QuickStay.Payments.Api/QuickStay.Payments.Api.csproj

COPY backend/src/QuickStay.Payments.Api/ QuickStay.Payments.Api/
RUN dotnet publish QuickStay.Payments.Api/QuickStay.Payments.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "QuickStay.Payments.Api.dll"]
