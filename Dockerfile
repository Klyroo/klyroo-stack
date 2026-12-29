# Minimal container running the published Klyroo.Stack.Mcp offline stdio server.
# Enables MCP registries (such as Glama) to build and introspect klyroo-stack-mcp without sibling repository checkouts.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS install

ARG KLYROO_MCP_VERSION=0.1.0-preview.4
RUN dotnet tool install --tool-path /app Klyroo.Stack.Mcp --version "${KLYROO_MCP_VERSION}"

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime

WORKDIR /app
COPY --from=install /app /app

ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1

USER $APP_UID
ENTRYPOINT ["/app/klyroo-stack-mcp"]
CMD ["--site-url", "https://klyroo.xyz"]
