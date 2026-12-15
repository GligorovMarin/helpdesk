# Build and test image: the full SDK, with the source copied in.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

# Copy only the project files first, so the restore layer is reused until a package changes.
COPY Helpdesk.slnx ./
COPY src/Helpdesk.Api/Helpdesk.Api.csproj src/Helpdesk.Api/
COPY tests/Helpdesk.Tests/Helpdesk.Tests.csproj tests/Helpdesk.Tests/
RUN dotnet restore

COPY . .

# Compile the API in Release mode into /out.
FROM dev AS publish
RUN dotnet publish src/Helpdesk.Api/Helpdesk.Api.csproj -c Release --no-restore -o /out

# The image that runs in production: only the runtime and the published app, as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=publish /out ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Helpdesk.Api.dll"]
