# HackFrontend — веб-интерфейс «Линта»

Веб-приложение платформы «Линт» для подготовки и проверки нормативных актов. Сотрудник загружает документы и проверяет их, ищет по архиву, собирает черновик по ГОСТ с ИИ-подсказками и смотрит годовую аналитику. Администратор настраивает маршрут согласования.

Фронтенд работает с двумя серверами:

| Сервер | Переменная | Что даёт |
|---|---|---|
| HackBackend (C# API) — `https://github.com/Wep321Artem/HackBackend` | `API_ORIGIN` | Вход, документы, проверки, черновики, «Умный Т9», маршруты, аналитика |
| KantDoc (HackAI) — `https://github.com/flemimac/HackAI` | `SEARCH_ORIGIN` | Поиск по архиву, PDF архива, сводки, кадровый аудит, проект поправки |

Как поднять оба сервера, описано в README репозитория HackBackend.

## Стек

- Next.js 16.5 (App Router, Turbopack, Server Actions, `cacheComponents`).
- React 19.3, TypeScript 5 (`strict: true`).
- Tailwind CSS 4.
- GSAP 3 — анимации, `@xyflow/react` 13 — редактор маршрута, JSZip — чтение и сборка `.docx` и `.xlsx` в браузере.

## Как устроено

```mermaid
flowchart LR
    B[Браузер] --> N[Next.js<br/>страницы и Server Actions]
    N -->|Bearer из httpOnly cookie token| A[HackBackend API_ORIGIN]
    N -->|search.ts и прокси-маршруты| K[KantDoc SEARCH_ORIGIN]
```

Браузер не ходит в API напрямую. Все запросы идут через серверные функции (`"use server"`) и маршруты `route.ts`. JWT лежит в httpOnly cookie `token` и подставляется на сервере в заголовок `Authorization: Bearer` (`app/backend.ts`).

| Маршрут | Файл | Что это |
|---|---|---|
| `/` | `app/(main)/page.tsx` | Рабочее пространство (`documents-screen.tsx`). Без входа — переход на `/auth` |
| `/auth` | `app/(auth)/auth/page.tsx` | Вход. Регистрации в интерфейсе нет |
| `/profile` | `app/(main)/profile/page.tsx` | Профиль из `GET /api/me` |
| `/admin` | `app/(admin)/admin/page.tsx` | Редактор маршрута согласования. Доступ по `GET /api/admin` |
| `/archive-file/[name]` | `app/(main)/archive-file/[name]/route.ts` | PDF из архива KantDoc |
| `/document-file/[id]` | `app/(main)/document-file/[id]/route.ts` | PDF карточки пользователя из API |
| `/api/analytics/reports/[report]` | `app/api/analytics/reports/[report]/route.ts` | Прокси отчётов аналитики |
| `/api/briefs/compose` | `app/api/briefs/compose/route.ts` | Прокси сводки KantDoc → `.docx` |
| `/api/audit/amendment` | `app/api/audit/amendment/route.ts` | Прокси проекта поправки KantDoc → `.docx` |

Серверные функции по модулям:

| Модуль | Куда ходит |
|---|---|
| `app/register.ts` | `POST /api/login`, `POST /api/logout` (и `POST /api/register`, без интерфейса) |
| `app/documents.ts` | `/api/documents`, `/api/documents/file`, `/api/documents/{id}`, `/check`, `/api/checks` |
| `app/drafts.ts` | `/api/drafts/current`, `/review`, `/expand` |
| `app/hints.ts` | `/api/documents/suggest-hints`, `/api/documents/adapt-hint` |
| `app/search.ts` | KantDoc: `/api/search-files`, `/api/audit/personnel` |
| `app/(admin)/admin/route-api.ts` | `/api/routes/current` |
| `app/(admin)/admin/actions.ts` | `/api/structure/...` |

## Возможности

Разделы рабочего пространства переключаются без перехода по страницам (`documents-screen.tsx`).

- **Главная** (`home-analytics.tsx`). Годовой лист по отчётам `acts`, `decisions`, `amounts`, `activity`, выгрузка в Excel (`sheet-xlsx.ts`).
- **Документы** (`document-panels.tsx`). Загрузка PDF до 20 МБ, список с фильтром, карточка с результатом проверки, просмотр PDF.
- **Поиск по архиву** (`archive-search.tsx`). Запрос обычными словами, выбор фрагментов и сборка сводки `.docx`. Кадровый аудит: найти акты, где упомянут сотрудник, и получить проект поправки `.docx`.
- **Черновики** (`drafts-editor.tsx`, `draft-docx.ts`):
  - открыть `.docx` или `.pdf`, или развернуть суть своими словами в проект по ГОСТ Р 7.0.97;
  - редактировать текст на листах A4 с полями ГОСТ;
  - видеть балл готовности, цифровой паспорт (тип, бюджет, сроки) и карточки замечаний с исправлением в один клик;
  - скачать результат в `.docx`, собранный в браузере.
- **«Умный Т9»** в правой панели редактора. Через 500 мс после паузы в наборе показывает похожий акт своего архива («Внутренний дубль») и решение другого региона («Практика других регионов», БЕТА). Кнопка «Адаптировать и вставить» вставляет фрагмент с заменой региона в место курсора. Подсказки выключаются переключателем, выбор запоминается в `localStorage`.
- **Маршрут согласования** (`/admin`, `hierarchy.tsx`). Граф на `@xyflow/react`, отмена и повтор, сохранение в `/api/routes/current`.

Название и цвета бренда задаются в `app/brand.ts`.

## Воспроизведение

### Что нужно

- Node.js и npm. Версия в `package.json` не закреплена (`engines` и `.nvmrc` нет). Проверено на Node 24.19. Модуль `app/(admin)/admin/store.js` импортирует `node:sqlite`, который без флага доступен с Node 22.13. На более старых версиях работа не проверялась.
- Запущенные HackBackend и KantDoc.

### Запуск

```powershell
npm ci
```

Создайте `.env.local` (он в `.gitignore`, шаблона `.env.example` в репозитории нет):

```env
API_ORIGIN=http://localhost:8080
SEARCH_ORIGIN=http://127.0.0.1:8000
```

| Переменная | По умолчанию | Назначение |
|---|---|---|
| `API_ORIGIN` | `http://localhost:5212` | Адрес HackBackend. 8080 — порт из compose, 5212 — `dotnet run` |
| `SEARCH_ORIGIN` | — | Адрес KantDoc |
| `STRUCTURE_USERS_PATH` | — | Необязательно. Путь на API к справочнику сотрудников для оргструктуры |

```powershell
npm run dev      # http://localhost:3000
```

Войдите учётной записью из HackBackend, например администратором из секции `Seed`.

### Production-сборка

```powershell
npm run build
npm run start
```

**Сейчас `npm run build` падает** на проверке типов (проверено 05.12.2026):

```text
app/layout.tsx(9,35): error TS2353: Object literal may only specify known properties,
and '"--brand"' does not exist in type 'Properties<string | number, string & {}>'.
```

CSS-переменные в `style` корневого `<html>` не проходят тип `CSSProperties`. `npm run dev` при этом работает.

Dockerfile для фронтенда нет, в compose HackBackend он не входит.

## Качество кода

Что есть:

| Проверка | Команда | Результат на 05.12.2026 |
|---|---|---|
| ESLint (`eslint-config-next`: core-web-vitals + typescript) | `npm run lint` | 9 ошибок, 31 предупреждение |
| TypeScript strict | `npx tsc --noEmit` | 1 ошибка (`app/layout.tsx`, см. выше) |
| Сборка | `npm run build` | Падает на той же ошибке типов |

Все 9 ошибок ESLint — правила React Compiler из `eslint-plugin-react-hooks`: `set-state-in-effect`, `refs`, `immutability`. Где они:

- `app/(admin)/admin/hierarchy.tsx` — 6;
- `app/(main)/documents-screen.tsx` — 2;
- `app/(main)/home-analytics.tsx` — 1.

Чего нет:

- Тестов (unit, e2e) и конфигов Jest, Vitest, Playwright.
- CI.
- Prettier.
- Отдельного скрипта проверки типов в `package.json`.
- Dockerfile.

## Устаревший код

Остался от первой версии с локальной SQLite-авторизацией:

- `app/accounts.js` и `app/session-token.js` нигде не импортируются;
- `app/(admin)/admin/store.js` импортируется только ради класса `StructureError`;
- `app/(admin)/admin/workspace.tsx` (интерфейс оргструктуры) на страницу `/admin` не подключён;
- функция `isAdmin` и переменная `ADMIN_EMAILS` в `app/access.ts` не используются: права проверяются через `GET /api/admin`.

`proxy.ts` пропускает все запросы без изменений (`NextResponse.next()`) и авторизацию не проверяет.

## Прочее

- `backend-gaps.md` — ТЗ к бэкенду на доработку поправки и развёртывания черновика.
- `AGENTS.md` — подсказки для ИИ-агентов по Next.js 16.
