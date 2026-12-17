# Календарь звонков

Сервис, где один пользователь публикует доступные интервалы, а другой человек выбирает свободное время и бронирует встречу.

В проекте нет авторизации, личных кабинетов и интеграций с внешними календарями.

Владелец календаря в приложении один и задан заранее. Он заводит типы встреч, у каждого есть название, описание и длительность, и смотрит список предстоящих встреч всех типов. Гость заходит без регистрации, выбирает тип встречи, открывает календарь на ближайшие 14 дней и записывается на свободный слот. Слот длится столько, сколько выбранный тип встречи. Одно и то же время нельзя занять дважды, даже разными типами встреч.

[![hexlet-check](https://github.com/originencode/ai-for-developers-project-386/actions/workflows/hexlet-check.yml/badge.svg)](https://github.com/originencode/ai-for-developers-project-386/actions)

Разработайте совместно с ИИ сервис для бронирования календаря

Учебный проект Хекслета: <https://ru.hexlet.io/programs/ai-for-developers>
Как это должно работать: <https://files.hexlet.app/a/2ipc5m>

## Стек

- ASP.NET backend
- React + Vite + shadcn frontend

## Запуск в Docker

Выполните из корня проекта:

```bash
docker build -t hexlet-calendar .
docker run --rm -p 127.0.0.1:8080:8080 -v calendar-data:/data hexlet-calendar
```

Откройте [календарь](http://localhost:8080) или [раздел владельца](http://localhost:8080/owner).
ASP.NET Core раздаёт фронтенд и API на одном порту. База SQLite хранится в томе `calendar-data` и сохраняется при пересоздании контейнера.

По умолчанию раздел владельца открыт всем, кто имеет доступ к сервису. Для защиты задайте `Owner__Token` в окружении и добавьте `-e Owner__Token` перед именем образа в команде `docker run`.

## Установка

Требования: .NET SDK 10, Node.js 24 и pnpm (версии закреплены в `mise.toml`/`global.json`; удобнее всего через [mise](https://mise.jdx.dev/): `mise install`).

```bash
git clone https://github.com/originencode/ai-for-developers-project-386.git
cd ai-for-developers-project-386
mise run setup  # или: pnpm --dir src/Calendar.WebApp install --frozen-lockfile
```

Переменные окружения:

- `Owner__Token` (бэкенд) — токен владельца. Если не задан, раздел владельца открыт всем (удобно в dev).
- `ConnectionStrings__Calendar` (бэкенд) — строка подключения SQLite, по умолчанию `Data Source=calendar.db`.
- `VITE_API_HOST` (фронтенд, dev) — адрес запущенного бэкенда для прокси `/api/*`, например `http://localhost:5998`. Прописывается в `src/Calendar.WebApp/.env.local`.

## Использование

Разработка — два процесса:

```bash
dotnet run --project src/Calendar.WebApi          # бэкенд, порт смотрите в выводе
pnpm --dir src/Calendar.WebApp dev                # фронтенд с прокси /api на VITE_API_HOST
```

Гостевой сценарий: на главной странице выберите тип встречи, день и свободный слот, укажите имя. Раздел владельца — `/owner` (при заданном `Owner__Token` попросит токен): типы встреч, окна доступности и список предстоящих встреч.

Продакшен — один процесс: соберите фронтенд и скопируйте его в `wwwroot` бэкенда, затем запустите WebApi — он раздаст и статику, и API:

```bash
pnpm --dir src/Calendar.WebApp build
Copy-Item -Recurse src/Calendar.WebApp/dist/* src/Calendar.WebApi/wwwroot/
dotnet run --project src/Calendar.WebApi
```

Проверки: `dotnet test` — тесты бэкенда, `mise run check` — весь quality gate (линтеры, форматирование, тесты, typecheck фронтенда).

---

<details>
<summary>Автоматические тесты Хекслета</summary>

Тесты запускаются на каждый коммит. За запуск отвечает файл `.github/workflows/hexlet-check.yml` — не удаляйте и не переименовывайте ни его, ни репозиторий.

</details>

## О Хекслете

[Хекслет](https://ru.hexlet.io/) — школа программирования: авторские программы обучения с практикой, поддержкой наставников и реальными проектами, которые остаются в резюме. Этот репозиторий — один из таких проектов.
