FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/IntegrationHub.Domain/ src/IntegrationHub.Domain/
COPY src/IntegrationHub.Application/ src/IntegrationHub.Application/
COPY src/IntegrationHub.Infrastructure/ src/IntegrationHub.Infrastructure/
COPY src/IntegrationHub.API/ src/IntegrationHub.API/
RUN --mount=type=cache,id=integrationhub-nuget,target=/root/.nuget/packages,sharing=locked dotnet publish src/IntegrationHub.API -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21
WORKDIR /app
COPY --from=build /app .
COPY THIRD_PARTY_NOTICES.md /app/THIRD_PARTY_NOTICES.md
USER app
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s CMD ["dotnet","IntegrationHub.API.dll","--health-check"]
ENTRYPOINT ["dotnet", "IntegrationHub.API.dll"]
