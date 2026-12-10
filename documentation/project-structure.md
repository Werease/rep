# Структура проекта

Проект организован по слоям на сервере и по функциям во фронтенде. Запуск, маршруты API, схема БД и настройки интеграций при переносе файлов не изменены.

## Backend

В `backend/Anybyte.Api` сохранены слои `Controllers`, `Servises`, `Interface`, `Models`, `Contracts`. Внутри каждого слоя используются тематические папки; пустые папки не создаются.

| Тема | Содержимое |
| --- | --- |
| `Account` | Вход, сессии, профиль, почтовые коды и безопасность |
| `Administration` | Модерация, роли, жалобы и блокировки |
| `Projects` | Объявления, каталог, активы и избранное |
| `Repositories` | Получение и статическая проверка репозиториев |
| `GitHub` | OAuth, токены и подключение GitHub |
| `Audits` | Анализ кода, проверка цитат и отчёты |
| `Messaging` | Диалоги, сообщения, уведомления и outbox |
| `Email` | SMTP-транспорт и MIME-сообщения |
| `Files` | Загрузка, выдача и обработка файлов |
| `Infrastructure` | Системные маршруты и инфраструктурные контракты |

Пример: `Controllers/Account/AuthController.cs`, `Servises/Account/AuthService.cs`, `Interface/Account/IAuthService.cs`, `Contracts/Account/LoginRequest.cs`.

Обработчики в `BackgroundServices` также разделены по темам. В `Data/Initialization` находятся инициализация базы и начальные данные, в `Data/SchemaUpgrades` — дополнение схемы существующих баз, в `Data/Configurations` — связи EF и правила удаления. `Data/AppDb.cs` содержит контекст EF.

Небольшие служебные папки `Configuration`, `Mappings`, `Validation`, `Middleware`, `Hubs`, `Extensions`, `Exceptions`, `Serialization` сохранены отдельно. Шаблон письма остаётся в `EmailTemplates/SecurityCodeEmail.cs`. `Program.cs`, файл проекта и настройки остаются в корне API. Пространства имён `Anybyte` подключаются обычными `using` в использующих их файлах; `GlobalUsings.cs` удалён. Стандартные неявные импорты SDK (`ImplicitUsings`) остаются включены.

При переносе C#-файлов сохранены прежние пространства имён (`Anybyte.Models`, `Anybyte.Servises` и другие). Тематические подпапки отвечают за навигацию по исходникам; имена типов, DI-регистрация и идентичность EF-моделей не менялись. Для новых классов используйте пространство имён соответствующего слоя. Название `Servises` сохранено в соответствии с принятой структурой проекта.

## Frontend

В `frontend/src`:

- `app/App.tsx`: сессия, маршруты и SignalR.
- `app/AppContext.ts`: общий контекст и `useApp`; страницы импортируют контекст отсюда.
- `app/layout`: шапка и подвал.
- `features/account`: вход, проверка почты, безопасность и профили.
- `features/catalog`: главная, каталог и описание процесса покупки.
- `features/projects`: просмотр и редактирование проекта; `components` содержит карточки, обложки, статусы и распределение языков.
- `features/dashboard`: кабинет продавца.
- `features/audits`: статический и ИИ-отчёт.
- `features/github`: подключение GitHub, результат OAuth и выбор репозитория.
- `features/messages`: чат.
- `features/admin`: административная панель.
- `shared/api`: HTTP-клиент и CSRF.
- `shared/ui`: компоненты, не зависящие от конкретной функции продукта.
- `shared/lib`: форматирование дат и цен.

Типы и константы функции находятся рядом с её кодом (`types.ts`, `constants.ts`, `emailTypes.ts`). Импорты ведут непосредственно к файлам без объединяющих barrel-модулей. Компоненты больше не импортируют `App.tsx`. Общие стили остаются в `styles.css`, изображения — в `assets`.

## Тесты и вспомогательные файлы

В `tests/Anybyte.GitHub.Tests` проверки разделены на `Account`, `Administration`, `Audits`, `Email`, `Infrastructure`. `Fixtures` содержит HTTP-клиент и подмены внешних сервисов. `Program.cs` запускает проверки; команда запуска тестов сохранена.

`scripts` содержит команды настройки и диагностики, `deploy` — инструкции сервера, `documentation` — описание продукта и интеграций. Пути скриптов настройки не менялись. `artifacts` содержит игнорируемые Git результаты проверок и временные материалы.

## Правила для нового кода

1. Определите функцию и слой. Например, новая операция над объявлением: `Controllers/Projects`, `Servises/Projects`, `Interface/Projects`, `Contracts/Projects`.
2. Размещайте отдельный C#-тип в отдельном файле. EF-сущности — в `Models`, обновления схемы — в `Data/SchemaUpgrades`.
3. Во фронтенде добавляйте страницу, компоненты и типы в соответствующую папку `features`. В `shared` выносите только код, общий для нескольких функций.
4. Проверки добавляйте в соответствующую тему тестового проекта, подмены интеграций — в `Fixtures`.

## Проверка и запуск

Из корня репозитория последовательно:

```powershell
npm --prefix frontend run build
dotnet build tests/Anybyte.GitHub.Tests --configuration Release
dotnet run --project tests/Anybyte.GitHub.Tests --configuration Release --no-build
```

Сначала завершите сборку фронтенда, затем собирайте backend: Vite обновляет `wwwroot`, содержимое которого учитывает .NET SDK. Локальный запуск: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\start.ps1`.
