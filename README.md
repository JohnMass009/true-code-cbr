# Currency microservices (тестовое задание .NET)

Микросервисное решение: регистрация/аутентификация пользователей, фоновая загрузка курсов
валют из ЦБ РФ и выдача курсов по «избранному» пользователя.

**Стек:** .NET 8 (LTS), ASP.NET Core Minimal API, EF Core 8, PostgreSQL 16, FluentValidation,
Scrutor (DI-декораторы), YARP, Serilog, Docker Compose. Clean Architecture + CQRS-style, JWT (defense in depth).

```mermaid
flowchart LR
    client([client]) -->|/api/v1/...| GW[API Gateway<br/>YARP :8080<br/>JWT validate]
    GW -->|/v1/users/...| US[UserService<br/>register/login/logout]
    GW -->|/v1/finance/...| FS[FinanceService<br/>rates / favorites]
    US --> PG[(PostgreSQL 16)]
    FS --> PG
    MG[Migrator<br/>one-shot, владелец схемы] --> PG
    CF[CurrencyFetcher<br/>BackgroundService] --> PG
    CF -->|XML_daily.asp| CBR([cbr.ru])
```

---

# Запуск

Нужен только **Docker** с плагином `docker compose`.

## Шаг 1. Создать `.env` и задать JWT-секрет

```bash
git clone <repo> && cd true-code-tz
make env          # создаст deploy/.env из deploy/.env.example
```

Открой `deploy/.env` и впиши свой **`JWT__SECRET`** — это секрет подписи JWT (HS256), общий для
Gateway и сервисов, **минимум 32 байта**. Сгенерировать:

```bash
openssl rand -base64 48      # скопируй вывод в строку JWT__SECRET= в deploy/.env
```

Остальное (`POSTGRES_USER/PASSWORD/DB`) можно оставить как есть.

> Если нужно просто быстро посмотреть — в `.env.example` уже лежит рабочий dev-плейсхолдер секрета
> (≥32 байт), и шаг с генерацией можно пропустить. Но при коротком/пустом `JWT__SECRET` сервисы
> **сознательно падают на старте** с понятной ошибкой для защиты.

## Шаг 2. Поднять весь стек

```bash
make up      # docker compose up --build -d: postgres → migrator → сервисы + gateway + fetcher
```

Порядок гарантирован compose'ом: postgres (healthcheck) → migrator (применяет схему, `service_completed_successfully`) → UserService/FinanceService/CurrencyFetcher/Gateway.

После сборки проверить что точка входа жива:

```bash
curl -s http://localhost:8080/health      # {"status":"ok"}
```

## Шаг 3. Наполнить курсы валют

`CurrencyFetcher` сам сходит в ЦБ РФ и зальёт курсы, но первый цикл может занять время (и требует доступа в интернет из контейнера). Чтобы сразу опробовать функционал, можно засидить пару курсов вручную:

```bash
docker exec -i deploy-postgres-1 psql -U app -d tzwork -c \
"INSERT INTO currency (code,name,nominal,rate,updated_at) VALUES
 ('USD','Доллар США',1,90.5,now()),
 ('EUR','Евро',1,98.7,now())
 ON CONFLICT (code) DO NOTHING;"
```

## Шаг 4. Опробовать функционал

Всё через Gateway на `:8080`. Токен из login кладём в переменную и используем в `Authorization`.

```bash
# 1) регистрация
curl -s -X POST http://localhost:8080/api/v1/users/register \
  -H 'Content-Type: application/json' \
  -d '{"name":"alice","password":"P@ssw0rd123"}'

# 2) login → access_token
TOKEN=$(curl -s -X POST http://localhost:8080/api/v1/users/login \
  -H 'Content-Type: application/json' \
  -d '{"name":"alice","password":"P@ssw0rd123"}' | jq -r .access_token)

# 3) все курсы
curl -s http://localhost:8080/api/v1/finance/rates -H "Authorization: Bearer $TOKEN"

# 4) задать избранное
curl -s -X PUT http://localhost:8080/api/v1/finance/favorites \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"codes":["USD","EUR"]}'

# 5) курсы только по избранному
curl -s http://localhost:8080/api/v1/finance/rates/me -H "Authorization: Bearer $TOKEN"
```

Swagger каждого сервиса (для ручного клика) — напрямую, минуя Gateway:
- UserService — http://localhost:8081/swagger
- FinanceService — http://localhost:8082/swagger

## Порты

| Порт | Что | Назначение |
|---|---|---|
| 8080 | API Gateway | главная точка входа `/api/v1/...` |
| 8081 | UserService | прямой доступ/Swagger |
| 8082 | FinanceService | прямой доступ/Swagger |
| 5432 | PostgreSQL | для smoke-тестов / локальной отладки |

---

# Тонкие настройки и справка

## Переменные окружения

Все секреты — только через ENV (в `deploy/.env`), в `appsettings.json` их нет. Коммитится лишь `deploy/.env.example` с плейсхолдерами; `deploy/.env` — в `.gitignore`.

| Переменная | Где | Назначение | Откуда взять |
|---|---|---|---|
| `JWT__SECRET` | Gateway, User, Finance | ключ подписи JWT (HS256), ≥32 байт, общий | `openssl rand -base64 48` |
| `POSTGRES_USER` | postgres + строки подключения | пользователь БД | по умолчанию `app` |
| `POSTGRES_PASSWORD` | postgres + строки подключения | пароль БД | смени на свой для прода |
| `POSTGRES_DB` | postgres + строки подключения | имя БД | по умолчанию `tzwork` |
| `Fetcher__IntervalSeconds` | CurrencyFetcher | период опроса ЦБ | по умолчанию 21600 (6 ч) |
| `ConnectionStrings__Default` | сервисы/Migrator | строка подключения | собирается compose'ом из POSTGRES_* |

> `JWT__SECRET` (двойное подчёркивание, ENV) маппится в `Jwt:Secret` конфигурации .NET. Внутри compose значение прокидывается сервисам как `Jwt__Secret`.

## Команды Makefile

| Команда | Действие |
|---|---|
| `make env` | создать `deploy/.env` из примера (если ещё нет) |
| `make up` | собрать и поднять весь стек в фоне |
| `make down` | остановить и удалить контейнеры + том БД (`-v`) |
| `make logs` | хвост логов всех сервисов |
| `make rebuild` | пересобрать и пересоздать контейнеры |
| `make test` | поднять postgres+migrator и прогнать `dotnet test` |

## Troubleshooting

- **`/health` не отвечает / Gateway падает.** Проверь логи: `make logs`. Самая частая причина при кастомизации — `JWT__SECRET` пустой или короче 32 байт: сервисы **сознательно** падают на старте (fail-fast).
- **`rates` пустой.** Курсы ещё не загружены — выполни Шаг 3 (seed) или дождись цикла fetcher (нужен интернет из контейнера).
- **401 на finance.** Истёк токен (TTL 1 час) — перелогинься; или забыл заголовок `Authorization: Bearer ...`.
- **Порт занят.** Освободи 8080/8081/8082/5432 или поменяй маппинг в `deploy/docker-compose.yml`.
- **Полный сброс.** `make down` удаляет том БД — следующий `make up` поднимет чистую базу.

## Запуск без Docker

Нужен .NET 8 SDK и локальный PostgreSQL 16. Задать `ConnectionStrings__Default` и `Jwt__Secret` через ENV, прогнать Migrator (`dotnet run --project src/Migrator`), затем запустить сервисы (`dotnet run --project src/UserService/User.Api` и т.д.). Docker-путь проще и рекомендуется.

---

# Техническая информация

## ТЗ → реализация

| Требование ТЗ | Где реализовано |
|---|---|
| Регистрация/аутентификация | UserService: `/v1/users/register`, `/login`, `/logout`; BCrypt (work factor 11), JWT HS256 |
| Фоновая загрузка курсов ЦБ | CurrencyFetcher: `BackgroundService`, XML `XML_daily.asp` (windows-1251), Polly retry, UPSERT |
| Курсы по избранному | FinanceService: `/v1/finance/rates`, `/rates/me`, `/favorites` (GET/PUT) |
| Единая точка входа | API Gateway на YARP, `:8080`, JWT-валидация (defense in depth) |
| Хранение | PostgreSQL 16, схема — во владении Migrator (EF Core migrations) |

## Эндпоинты (через Gateway)

| Метод | Путь | Auth | Назначение |
|---|---|---|---|
| POST | `/api/v1/users/register` | нет | регистрация (идемпотентна: повтор → 409) |
| POST | `/api/v1/users/login` | нет | выдать JWT (`access_token`, TTL 1 ч) |
| POST | `/api/v1/users/logout` | да | stateless, клиент выбрасывает токен |
| GET | `/api/v1/finance/rates` | да | все курсы (нормализованные) |
| GET | `/api/v1/finance/rates/me` | да | курсы только по избранному |
| GET | `/api/v1/finance/favorites` | да | коды избранного |
| PUT | `/api/v1/finance/favorites` | да | заменить избранное (валидация кодов) |

## Структура solution

```
src/
  Migrator/            one-shot, владелец схемы (EF migrations + pg_advisory_lock)
  CurrencyFetcher/     BackgroundService, забор курсов из ЦБ РФ
  UserService/         User.Api → User.Application → User.Domain ; User.Infrastructure
  FinanceService/      Finance.Api → Finance.Application → Finance.Domain ; Finance.Infrastructure
  ApiGateway/          YARP reverse proxy + JWT
tests/                 unit (Domain/Application) + smoke (WebApplicationFactory)
deploy/                Dockerfile, docker-compose.yml, .env.example
```

## Ключевые решения

- **Clean Architecture + CQRS-style.** Api→Application→Domain; Domain — только BCL. Команды и запросы — отдельные хэндлеры (`IRequestHandler<TReq,TResp>`), эндпоинт инжектит нужный хэндлер напрямую. Оговорка: это **не** полноценный CQRS (нет разделённых read/write моделей и БД) — разделены только хэндлеры, чего достаточно для масштаба задачи. Валидация — FluentValidation, навешана на каждый хэндлер открытым декоратором (`ValidationDecorator` через Scrutor). Почему без MediatR — ниже.
- **JWT — HS256, defense in depth.** Валидация и на Gateway, и на каждом сервисе (сервис self-contained и без Gateway). TTL 1 ч, ClockSkew 30 с. Обоснование выбора HS256 vs RS256 — ниже.
- **Без Shared-проекта.** `Result<T>`, `JwtConstants`, `ValidationBehavior`, `CorrelationIdMiddleware` дублируются по сервисам сознательно — чтобы сервисы оставались автономными (микросервисный принцип, цена — небольшое дублирование).
- **Schema ownership.** Только Migrator создаёт/меняет схему; сервисы имеют узкие read/write DbContext'ы. snake_case через EFCore.NamingConventions.
- **Конкурентность в БД.** `pg_advisory_lock` (session-level) в Migrator против параллельных миграций; `pg_advisory_xact_lock(hashtextextended(userId,0))` при PUT favorites.
- **Нормализация курса.** В БД хранится сырой курс ЦБ; `Rate.Normalize` (cbrRate/nominal) применяется на чтении.
- **Идемпотентная регистрация.** Гонка по уникальному имени → ловим `PostgresException` SqlState 23505 → 409.
- **Fetcher.** windows-1251 через `CodePagesEncodingProvider`; Polly retry (3× экспоненциально, без circuit breaker); UPSERT `ON CONFLICT` в одной транзакции.
- **Observability.** Serilog `CompactJsonFormatter` в консоль; CorrelationId middleware (генерится на Gateway, пробрасывается в сервисы); `/health` у каждого сервиса.

### Почему HS256, а не RS256

RS256 надёжнее **не** криптографически (стойкость сопоставима при адекватных ключах), а **архитектурно** — за счёт асимметрии: приватным ключом токен **подписывает только один** сервис-эмитент, а все остальные верифицируют **публичным** ключом. Это ценно, когда:

- эмитентов токена несколько или их много, и нельзя доверять секрет каждому;
- верификаторы — внешние/третьи стороны, которым нельзя давать ключ подписи;
- ключи раздаются через JWKS-endpoint и ротация ключей делается централизованно (типичный OAuth2/OIDC-провайдер: Auth0, Keycloak, IdentityServer).

В этом задании всё наоборот:

- **один-единственный эмитент** — UserService; больше токены никто не выпускает;
- **верификаторы — свои же сервисы** в одном trust boundary (Gateway, FinanceService), они и так живут в одном compose и читают один и тот же `JWT__SECRET` из ENV;
- нет внешних потребителей токена, нет federation, нет JWKS.

При таком профиле RS256 добавил бы стоимость без выгоды: генерация/хранение/ротация пары ключей, раздача публичного ключа (или JWKS-endpoint), сложнее конфиг и тесты. HS256 даёт ровно то, что нужно — целостность и подлинность токена внутри одного периметра — одним симметричным секретом. Безопасность HS256 целиком держится на этом секрете: поэтому он только в ENV (никогда в appsettings/репозитории), ≥32 байт, и сервисы fail-fast при слабом секрете.

> **Когда переключился бы на RS256 / asymmetric.** Как только появляется внешний потребитель токена, второй эмитент, или требование «верификатор не должен мочь выпускать токены». Тогда: UserService держит приватный ключ, публикует JWKS, остальные валидируют по нему. Архитектурно это локальная замена — `TokenValidationParameters` уже централизованы, меняется тип ключа и источник (JWKS вместо общего секрета).

### Почему без MediatR (прямой инжект хэндлеров)

MediatR — популярный способ оформить request/response, но у него есть издержки, которые на этом масштабе не окупаются:

- **Скрытая диспетчеризация.** `sender.Send(new Command())` резолвит хэндлер в рантайме через рефлексию — теряется навигация и compile-time связь «команда→хэндлер».
- **Лицензия.** С 2024–2025 MediatR (как и AutoMapper) ушёл в коммерческую модель — в новом проекте это самостоятельный довод против.
- **Часто избыточен.** Ту же архитектуру даёт чистый DI.

Поэтому здесь:

- объявлен **свой** интерфейс `IRequestHandler<TRequest,TResponse>` (10 строк), хэндлеры реализуют его;
- эндпоинт **инжектит конкретный хэндлер** напрямую — связь видна компилятору, F12 ведёт в реализацию, нет рефлексии и маркер-интерфейсов;
- единственная выгода MediatR (pipeline для cross-cutting) воспроизведена **открытым декоратором** `ValidationDecorator<,>`, навешенным на все хэндлеры через `Scrutor.Decorate` (Scrutor — MIT, без лицензионного риска). Валидация (FluentValidation) прогоняется перед каждым хэндлером единообразно, без копипасты.

Итог: те же тонкие эндпоинты, тот же единый pipeline валидации, но без индирекции/«магии» и без коммерческой зависимости. На богатом домене с десятками сквозных поведений и динамической маршрутизацией MediatR (или своя шина) снова стал бы оправдан.

**Короткий итог:** технически переписать можно, основная работа — (а) найти/сформулировать настоящие агрегаты и инварианты в бедном домене, (б) развести межагрегатную проверку «избранное×валюты» без потери простоты чтений, (в) перенести конкурентность из advisory-lock в доменную optimistic concurrency, (г) аккуратно замапить богатые агрегаты в EF. На текущем объёме ТЗ это дало бы больше абстракций, чем пользы.

## Сознательно НЕ сделано

| Фича | Почему нет |
|---|---|
| Refresh-токены / отзыв JWT | TTL 1 ч, stateless logout достаточно для ТЗ |
| Rate limiting на Gateway | нет нагрузки/сценария abuse; в проде добавил бы |
| Circuit breaker | по одной реплике на сервис, fallback'а нет |
| Shared-библиотека | автономность сервисов важнее устранения дублей |
| Distributed tracing (OTel) | CorrelationId покрывает потребность ТЗ |

## Failure modes (как система ведёт себя при сбоях)

- **Слабый/пустой `JWT__SECRET`** → сервисы падают на старте (fail-fast, понятная ошибка).
- **Нет строки подключения у Migrator** → exit 2, до миграций дело не доходит.
- **Параллельные Migrator'ы** → второй ждёт advisory-lock, видит применённые миграции, exit 0.
- **ЦБ недоступен** → Polly retry (3×), затем цикл завершится, повтор по интервалу; уже загруженные курсы остаются.
- **Гонка регистрации одинакового имени** → один 201, второй 409 (ловим 23505).

## Замечания по сборке/окружению

- Требуется **.NET 8 runtime** (8.0.x). Тесты не запускать с `DOTNET_ROLL_FORWARD=LatestMajor` — TestHost 8.0 на рантайме 10 даёт `PipeWriter.UnflushedBytes`.
- `make test` поднимает postgres+migrator и прогоняет `dotnet test` (33 теста: Domain/Application unit + happy-path smoke на `WebApplicationFactory`).
- Сборка: 0 ошибок, 0 предупреждений; миграции идемпотентны при повторном запуске.

