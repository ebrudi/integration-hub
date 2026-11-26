FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/IntegrationHub.Domain/ src/IntegrationHub.Domain/
COPY src/IntegrationHub.Application/ src/IntegrationHub.Application/
COPY src/IntegrationHub.Infrastructure/ src/IntegrationHub.Infrastructure/
COPY src/IntegrationHub.Worker/ src/IntegrationHub.Worker/
RUN --mount=type=cache,id=integrationhub-nuget,target=/root/.nuget/packages,sharing=locked dotnet publish src/IntegrationHub.Worker -c Release -o /app
FROM mcr.microsoft.com/dotnet/runtime:10.0@sha256:0a0e20d12b84b081fb737fddb92d8d205edce9ac2dc62796d2aab30f03804498
WORKDIR /app
COPY --from=build /app .
COPY THIRD_PARTY_NOTICES.md /app/THIRD_PARTY_NOTICES.md
USER app
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s CMD ["dotnet","IntegrationHub.Worker.dll","--health-check"]
ENTRYPOINT ["dotnet", "IntegrationHub.Worker.dll"]
