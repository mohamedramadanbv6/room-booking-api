# ---------------------------------------------------------------------------
# Stage 1: build. This image has the .NET SDK, the compilers, everything.
# Stage 2: run.  This image has only the ASP.NET Core runtime.
# The final image never contains the SDK, so it is much smaller and has less
# in it that could be exploited.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The repository-wide build rules live at the root. Copying them first means the
# image compiles with the same analyzers and warnings-as-errors as CI does.
COPY Directory.Build.props ./
COPY .editorconfig ./

# Copy the project file on its own first. Docker caches this layer, so a code
# change does not force NuGet to download every package again.
COPY src/RoomBooking.Api/RoomBooking.Api.csproj src/RoomBooking.Api/
RUN dotnet restore src/RoomBooking.Api/RoomBooking.Api.csproj

# Now copy the rest of the source and publish.
COPY src/ src/
RUN dotnet publish src/RoomBooking.Api/RoomBooking.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./

# Render sends traffic to port 10000 unless you change PORT in the dashboard.
# The app must listen on 0.0.0.0, not localhost, or Render cannot reach it.
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]
