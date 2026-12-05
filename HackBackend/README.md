# HackBackend — API платформы «Линт»

Серверная часть «Линта» — платформы для подготовки и проверки нормативных актов. Здесь хранятся пользователи, оргструктура, карточки документов, черновики, маршруты согласования и аналитика. Отсюда же через `docker-compose.yml` поднимается весь стек.

| Репозиторий | Что это | Где |
|---|---|---|
| **HackBackend** (этот) | C# API, PostgreSQL, compose всего стека | `https://github.com/Wep321Artem/HackBackend` |
| HackFrontend | Веб-интерфейс на Next.js | `https://github.com/Sladenki/HackFront` |
| HackMax | Бот мессенджера MAX | `https://github.com/Lesley01110011/MAX_bot` |
| HackAI (KantDoc) | ИИ-сервис: поиск по архиву, проверка, подсказки | `https://github.com/flemimac/HackAI` |

## Как устроена система

```mermaid
flowchart LR
    U[Браузер] --> F[HackFrontend<br/>Next.js :3000]
    M[Мессенджер MAX] --> B[HackMax<br/>бот :8081]
    F -->|JWT, REST| A[HackBackend<br/>ASP.NET Core :8080]
    F -->|поиск по архиву, сводки| K[KantDoc<br/>FastAPI :8000]
    B -->|JWT, REST| A
    A --> P[(PostgreSQL :5434<br/>hackbackend + hackbackend_analytics)]
    A -->|подсказки, разбор архива| K
    K -->|служебная учётка| A
    K -.->|адаптация текста| O[Ollama qwen2.5:7b<br/>на хосте :11434]
```

## Стек

- .NET 10 (`net10.0`), ASP.NET Core, контроллеры.
- MediatR 15 — команды и запросы (CQRS).
- Entity Framework Core 10 + Npgsql 10, PostgreSQL 15.
- Аутентификация: JWT Bearer, пароли хешируются BCrypt.
- Чтение PDF: UglyToad.PdfPig.
- Swagger (Swashbuckle) — только в окружении `Development`.

## Структура решения

Решение `HackBackend/HackBackend.slnx`, четыре проекта:

| Проект | Слой | Содержимое |
|---|---|---|
| `Domain` | Домен | Сущности, перечисления (`RoleName`, `PermissionName`), доменные исключения. Без зависимостей |
| `Application` | Приложение | Команды/запросы MediatR и их обработчики, DTO, мапперы, сервисы, интерфейсы репозиториев (`RepositoryAbstruct`) |
| `Infrastructure` | Инфраструктура | `HackBackendDbContext`, `AnalyticsDbContext`, миграции, репозитории, JWT, сидер, HTTP-клиенты и фоновые задачи для KantDoc |
| `HackBackend` | Веб | `Program.cs`, контроллеры, `AuthMiddleware`, права (`[RequirePermission]`) |

Зависимости идут внутрь: `HackBackend → Infrastructure → Application → Domain`.

## Воспроизведение

### Что нужно

- Docker с Compose v2.
- .NET SDK 10 и `dotnet-ef` 10 — для миграций и запуска без Docker. Инструмент в репозитории не закреплён (`.config/dotnet-tools.json` нет), ставится так: `dotnet tool install -g dotnet-ef`.
- Для ИИ-функций — репозиторий HackAI и модель e5 (см. ниже).

### Пути в compose

`HackBackend/docker-compose.yml` ссылается на соседние папки по абсолютным путям Windows:

| Сервис | Путь в compose |
|---|---|
| `kant-doc` | `D:/HackAI` (исходники HackAI) |
| `kant-doc` | `D:/AI/models--MintplexLabs--multilingual-e5-small/snapshots/4fd851a90ba06323d9428739c08ff91b09a1bfbe` (модель e5, только чтение) |
| `lint-max` | `D:/Hack/HackMax` |

На другой машине эти пути нужно поправить под себя. Без модели e5 KantDoc запускается, но смысловой поиск и подсказки «Умного Т9» не работают: поиск по архиву откатывается на BM25, подсказки возвращают `model_unavailable`.

### Шаг 1. Секреты

Создайте `HackBackend/.env` рядом с `docker-compose.yml`. Файл в `.gitignore`.

```env
MAX_BOT_TOKEN=<токен бота из кабинета MAX>
# необязательно
LINT_API_TOKEN=
```

Остальные настройки — учётки Postgres, JWT, служебная учётка KantDoc — лежат прямо в `docker-compose.yml` и `appsettings*.json` и годятся только для разработки.

### Шаг 2. Запуск стека

```powershell
cd HackBackend
docker compose up -d --build
```

| Сервис | Контейнер | Порт на хосте |
|---|---|---|
| `hackbackend-db` | `hackbackend_postgres` | 5434 |
| `hackbackend-api` | `hackbackend_api` | 8080 |
| `kant-doc` | `kant_doc` | 8000 |
| `lint-max` | `lint_max` | 8081 |

API ждёт, пока Postgres пройдёт healthcheck. При первом старте тома `docker/postgres/init-analytics.sql` создаёт вторую базу `hackbackend_analytics`.

### Шаг 3. Миграции

**Миграции при старте не применяются:** в коде нет `Database.Migrate()` и `EnsureCreated()`. На пустой базе их нужно применить вручную, с хоста, пока Postgres слушает порт 5434. Строки подключения из `appsettings.json` уже смотрят на `localhost:5434`.

```powershell
cd HackBackend
dotnet ef database update --project Infrastructure --startup-project HackBackend --context HackBackendDbContext
dotnet ef database update --project Infrastructure --startup-project HackBackend --context AnalyticsDbContext
```

Первая миграция `Initial` создаёт роли и права. После миграций перезапустите API (`docker compose restart hackbackend-api`), чтобы сидер создал администратора.

### Шаг 4. Проверка

- Swagger: http://localhost:8080/swagger (окружение `Development`, оно задано в compose).
- Вход администратора: `POST /api/login` с `{"email": "...", "password": "..."}`. Учётка создаётся при старте из секции `Seed` в `HackBackend/HackBackend/appsettings.json`, если такой почты ещё нет.
- KantDoc: http://localhost:8000/docs.

### Запуск API без Docker

```powershell
cd HackBackend
docker compose up -d hackbackend-db
dotnet run --project HackBackend/HackBackend.csproj
```

Профиль `http` из `launchSettings.json` слушает http://localhost:5212. Фронтенд по умолчанию (`API_ORIGIN` не задан) ходит именно сюда.

### Данные KantDoc

Не всё нужное для ИИ-части хранится в git:

- **Поисковый индекс** `D:\HackAI\search_index\` (`passages.jsonl`, `vectors.npy`) в репозиторий HackAI не входит. Он собирается из папки PDF командой `python retrieval.py <папка>` внутри контейнера `kant_doc`.
- **Модель** multilingual-e5-small (ONNX, `model_quantized.onnx` и `tokenizer.json`) скачивается отдельно и монтируется томом.
- **Папка регионов** `D:\HackAI\data\regional_samples\` — пять актов других регионов и `manifest.json` для «Практики других регионов».
- **Ollama** с моделью `qwen2.5:7b` на хосте (`OLLAMA_URL`). Без неё адаптация подсказок идёт по правилам, а шаги KantDoc, которые обращаются к модели, возвращают пустой результат. Оценка черновика `POST /api/drafts/current/review` считается правилами в C# (`DraftReview`) и от Ollama не зависит.

## Настройки

| Секция `appsettings` | Ключи | Назначение |
|---|---|---|
| `ConnectionStrings` | `HackBackend`, `HackBackendAnalytics` | Основная база и база аналитики |
| `JwtOptions` | `SecretKey`, `Issuer`, `Audience`, `ExpiresHours` | Подпись и срок JWT |
| `Seed` | `AdminEmail`, `AdminPassword`, `AdminName` | Администратор при старте |
| `DocumentResearch` | `DatasetFolder`, `ApiUrl` | Ночная разметка PDF из папки. Пусто — задача выключена |
| `AnalyticsExtract` | `ApiUrl`, `Limit`, `ModelLimit` | Разбор архива KantDoc для отчётов: через 20 секунд после старта и каждую полночь |
| `DocumentHints` | `BaseUrl`, `QueryChars`, `SuggestTimeoutSeconds`, `AdaptTimeoutSeconds` | Подсказки «Умного Т9» |

В compose ключи переопределяются переменными вида `Секция__Ключ` (например `DocumentHints__BaseUrl`). В `appsettings.Development.json` есть секция `Email`, но в коде она не используется.

## API

Ответы и тела запросов в camelCase. Исключение — эндпоинты подсказок, у них snake_case по ТЗ. Ошибки приходят в виде `{"error": "текст"}`. Без входа защищённые маршруты отвечают 401 `{"error": "Войдите в систему."}`. JWT принимается в заголовке `Authorization: Bearer` или в cookie `Token`.

| Маршрут | Доступ | Что делает |
|---|---|---|
| `POST /api/register`, `POST /api/login`, `POST /api/logout` | все | Регистрация, вход (JWT в теле и в cookie), выход |
| `GET /api/me` | право `Profile` | Текущий пользователь |
| `GET /api/admin` | право `Admin` | Проверка прав администратора |
| `/api/structure/...` | право `Admin` | CRUD организаций, подразделений, должностей, назначений |
| `GET/POST /api/documents`, `GET /api/documents/{id}`, `/file`, `/check`, `POST /api/documents/file`, `POST /api/documents/batch` | вход | Карточки документов, загрузка PDF с проверкой, файл, результат проверки |
| `POST /api/documents/suggest-hints` | вход | «Умный Т9»: похожий акт в своём архиве и практика других регионов |
| `POST /api/documents/adapt-hint` | вход | Переписать фрагмент другого региона под свой |
| `GET /api/checks` | вход | Проверки пользователя |
| `GET/PUT/DELETE /api/drafts/current` | вход | Текущий черновик |
| `POST /api/drafts/current/review` | вход | Оценка черновика: балл, цифровой паспорт, замечания |
| `POST /api/drafts/current/expand` | вход | Развернуть суть в проект документа по ГОСТ |
| `GET/PUT /api/routes/current` | вход, сохранение — `Admin` | Граф маршрута согласования |
| `/api/analytics/...` | вход | CRUD фактов аналитики, отчёты `reports/acts`, `decisions`, `amounts`, `activity`, запуск разбора `extract` |

Полный список с телами запросов — в Swagger. Описания берутся из XML-комментариев контроллеров (`GenerateDocumentationFile`).

## Качество кода

Что есть, проверено 05.12.2026:

| Проверка | Результат |
|---|---|
| `dotnet build HackBackend.slnx` | 0 ошибок, 0 предупреждений |
| Nullable reference types | Включены во всех четырёх проектах |
| XML-документация публичного API | Включена в веб-проекте, видна в Swagger |
| Слои и зависимости | Domain без зависимостей, доступ к данным только через интерфейсы репозиториев |

Чего нет:

- Тестовых проектов (xUnit, NUnit и др.).
- CI (`.github/workflows` и т.п.).
- `.editorconfig`, `Directory.Build.props`, анализаторов (StyleCop и др.), `TreatWarningsAsErrors`.
- Автоматического применения миграций.

Ручное тестирование API описано в `ТестированиеAPI.docx` в корне репозитория.

## Известные проблемы

- **Бот MAX не может войти.** HackMax отправляет `POST /api/login` с полем `login`, а API ждёт `email` (`LoginUserDTO`). С полем `login` API отвечает 400. Проверено 05.12.2026.
- В `HackBackend/HackBackend.http` остался пример `GET /weatherforecast/`. У `WeatherForecastController` нет действий, запрос вернёт 404.
- Пути в compose абсолютные и завязаны на машину разработчика (см. «Пути в compose»).

## Документы в корне

| Файл | О чём |
|---|---|
| `Как используется ИИ.docx` | Простое описание ИИ-части: индекс, векторы, две модели, пайплайн |
| `Документы.docx` | Загрузка документа: инструкция для фронтенда |
| `Отчёты.docx` | Годовой лист «Что министерство сделало за год»: графики и их источники |
| `Подразделение.docx` | Конструктор организационной иерархии: сценарий администратора, таблицы, дерево |
| `ТестированиеAPI.docx` | Ручная проверка API: запросы, заголовки, ожидаемые ответы |
| `frontend-gaps.md` | ТЗ на доработку бэкенда под фронтенд |
