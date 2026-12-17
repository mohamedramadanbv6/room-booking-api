# ---------------------------------------------------------------------------
# Stage 1: build. This image has the .NET SDK, the compilers, everything.
# Stage 2: run.  This image has only the ASP.NET Core runtime.
# The final image never contains the SDK, so it is much smaller and has less
# in it that could be exploited.
#
# Only the API is containerised. The Angular client is a folder of static files,
# so Render serves it from its CDN instead of from a container: no server process
# to pay for, nothing to keep alive.
# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The repository-wide build rules live at the root. Copying them first means the
# image compiles with the same analyzers and warnings-as-errors as CI does.
COPY Directory.Build.props ./
COPY .editorconfig ./

# Copy the project files on their own first. Docker caches this layer, so a code
# change does not force NuGet to download every package again. The API project
# pulls the other three in through project references, so restoring it restores
# the whole graph.
COPY src/RoomBooking.Domain/RoomBooking.Domain.csproj src/RoomBooking.Domain/
COPY src/RoomBooking.Application/RoomBooking.Application.csproj src/RoomBooking.Application/
COPY src/RoomBooking.Infrastructure/RoomBooking.Infrastructure.csproj src/RoomBooking.Infrastructure/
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

# Render sends traffic to port 10000 unless you change it in the dashboard.
# The app must listen on 0.0.0.0, not localhost, or Render cannot reach it.
ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]
