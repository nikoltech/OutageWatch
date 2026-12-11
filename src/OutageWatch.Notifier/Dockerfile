# The tag must match the Microsoft.Playwright package version: the image ships the matching Chromium.
# Visual Studio fast-mode debugging runs the app in the stage named base.
FROM mcr.microsoft.com/playwright/dotnet:v1.65.2-noble AS base
WORKDIR /app

# The SDK tag must match global.json: the floating 10.0 tag can lag behind the pinned SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0.400 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Restore inputs only, found by pattern: the restore layer is rebuilt when they change, not on every code change.
COPY --parents global.json **/*.csproj **/Directory.Build.props ./
RUN dotnet restore "./src/OutageWatch.Notifier/OutageWatch.Notifier.csproj" \
 && dotnet restore "./tests/OutageWatch.Tests/OutageWatch.Tests.csproj"
COPY . .
RUN dotnet publish "./src/OutageWatch.Notifier/OutageWatch.Notifier.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OutageWatch.Notifier.dll"]

FROM build AS test-build
RUN dotnet publish "./tests/OutageWatch.Tests/OutageWatch.Tests.csproj" -c $BUILD_CONFIGURATION -o /app/tests --no-restore

FROM final AS live-test
COPY --from=test-build /app/tests .
ENTRYPOINT ["dotnet", "OutageWatch.Tests.dll", "-explicit", "only", "-trait", "Browser=live"]

FROM final AS offline-test
COPY --from=test-build /app/tests .
ENTRYPOINT ["dotnet", "OutageWatch.Tests.dll", "-explicit", "only", "-trait", "Browser=offline"]
