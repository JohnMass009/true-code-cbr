.PHONY: up down logs test rebuild env

COMPOSE = docker compose -f deploy/docker-compose.yml --env-file deploy/.env

# Create deploy/.env from the example on first run, so `make up` never fails
# with "no .env file".
env:
	@test -f deploy/.env || (cp deploy/.env.example deploy/.env && echo "Created deploy/.env from example")

up: env
	$(COMPOSE) up --build -d

down:
	$(COMPOSE) down -v

logs:
	$(COMPOSE) logs -f

# Brings up only postgres + migrator (schema), then runs the .NET test suite.
# WebApplicationFactory hosts User/Finance in-process; Smoke seeds currency.
test: env
	$(COMPOSE) up -d postgres
	$(COMPOSE) up migrator --abort-on-container-exit
	ConnectionStrings__Default="Host=localhost;Port=5432;Database=$$(grep POSTGRES_DB deploy/.env | cut -d= -f2);Username=$$(grep POSTGRES_USER deploy/.env | cut -d= -f2);Password=$$(grep POSTGRES_PASSWORD deploy/.env | cut -d= -f2)" \
	Jwt__Secret="$$(grep JWT__SECRET deploy/.env | cut -d= -f2)" \
	dotnet test

rebuild: env
	$(COMPOSE) up --build --force-recreate -d
