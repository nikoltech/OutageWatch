# Spike for context/features/00-feasibility.md.
# Base tag must match the Microsoft.Playwright package version in Spike.cs: the image ships the matching Chromium.
FROM mcr.microsoft.com/playwright/dotnet:v1.65.2-noble

WORKDIR /spike
COPY Spike.cs .
RUN dotnet publish Spike.cs -o /spike/app

ENTRYPOINT ["dotnet", "/spike/app/Spike.dll"]
