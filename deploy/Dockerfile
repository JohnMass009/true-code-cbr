# Single multi-stage template for every service. PROJECT selects what to publish,
# ENTRY_DLL selects the entrypoint assembly (see deploy/docker-compose.yml).
ARG PROJECT
ARG ENTRY_DLL

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG PROJECT
WORKDIR /src
COPY . .
RUN dotnet publish ${PROJECT} -c Release -o /app --no-self-contained

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
ARG ENTRY_DLL
WORKDIR /app
COPY --from=build /app .
# ENTRY_DLL is an ARG (build-time), so bake it into an ENV the shell-form
# ENTRYPOINT can read. aspnet image is used for all services for simplicity;
# console services (Migrator/Fetcher) would use the runtime image in prod.
ENV ENTRY_DLL=${ENTRY_DLL}
ENTRYPOINT ["sh", "-c", "exec dotnet \"$ENTRY_DLL\""]
