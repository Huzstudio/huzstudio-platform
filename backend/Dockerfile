FROM mcr.microsoft.com/dotnet/sdk:10.0.405@sha256:20ea3ff66cb468380b277c332b64cf816a385e44179a11f43fbd9385de4b0f60 AS build
WORKDIR /source
COPY . .
RUN dotnet restore src/Huzstudio.Platform.Api/Huzstudio.Platform.Api.csproj --locked-mode
RUN dotnet publish src/Huzstudio.Platform.Api/Huzstudio.Platform.Api.csproj -c Release --no-restore -o /app --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16@sha256:482bca7e7729e4a3231f67968b91a9ae167943e8d9f1c9b3e8f4ec0216c3afeb
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=3 CMD ["dotnet", "Huzstudio.Platform.Api.dll", "--health-probe"]
ENTRYPOINT ["dotnet", "Huzstudio.Platform.Api.dll"]
