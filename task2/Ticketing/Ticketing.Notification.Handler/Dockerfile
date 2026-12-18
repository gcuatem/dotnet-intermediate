FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Ticketing.Notifications.Contracts/Ticketing.Notifications.Contracts.csproj Ticketing.Notifications.Contracts/
COPY Ticketing.Notification.Handler/Ticketing.Notification.Handler.csproj Ticketing.Notification.Handler/
RUN dotnet restore Ticketing.Notification.Handler/Ticketing.Notification.Handler.csproj

COPY Ticketing.Notifications.Contracts/ Ticketing.Notifications.Contracts/
COPY Ticketing.Notification.Handler/ Ticketing.Notification.Handler/
RUN dotnet publish Ticketing.Notification.Handler/Ticketing.Notification.Handler.csproj \
    --configuration Release \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Ticketing.Notification.Handler.dll"]
