---
project: anybyte
tags: [anybyte, api]
---
# 09 API

[[00 Главная]] · [[03 Архитектура]] · [[04 Данные]]

REST с префиксом `/api/v1`. Контракты валидируются общими схемами. Публичные DTO формируются явно, не сериализацией всей строки базы.

## Маршруты

| Метод и путь | Назначение |
| --- | --- |
| GET /projects | Публичный поиск и фильтры |
| GET /projects/:slug | Одобренная версия |
| POST /projects | Черновик; пользователь |
| PATCH /projects/:id | Изменить черновую версию; владелец |
| POST /projects/:id/submit | Отправить revisionId на проверку |
| POST /projects/:id/withdraw | Снять свой проект |
| POST /projects/:id/mark-sold | Отметить продажу своего проекта |
| DELETE /projects/:id | Мягкое удаление своего проекта |
| GET и PATCH /me | Прочитать/изменить свой профиль |
| GET /me/projects | Свои проекты всех статусов |
| POST /repository-connections | Привязать разрешённый репозиторий GitHub App |
| POST /projects/:id/audits | Запустить аудит; 202 + auditId |
| GET /audits/:id | Этап/приватный отчёт; владелец |
| POST /audits/:id/cancel | Отмена своего аудита |
| PUT и DELETE /projects/:id/favorite | Избранное |
| POST /projects/:id/conversations | Получить/создать диалог |
| GET /conversations | Собственные диалоги |
| GET и POST /conversations/:id/messages | История/отправка; участники |
| PUT /conversations/:id/read | Курсор прочтения |
| POST /conversations/:id/offers | Предложение цены |
| POST /offers/:id/accept, /reject, /withdraw | Разрешённый переход предложения |
| PUT и DELETE /users/:id/block | Собственная блокировка |
| POST /reports | Жалоба на объект |
| GET и POST /support/tickets | Свои обращения/создание |
| GET и POST /support/tickets/:id/messages | Сообщения обращения |
| GET /admin/reviews | Очередь проверки |
| POST /admin/projects/:id/decisions | Решение по revisionId |
| POST /admin/projects/:id/hide, /restore | Скрытие/восстановление с причиной |
| DELETE /admin/projects/:id | Мягкое удаление с причиной |
| PATCH /admin/users/:id | Блокировка; роли только администратором |
| GET /admin/actions | Журнал действий |
| GET /notifications | Собственные сохранённые уведомления |

Маршруты входа и callback задаются библиотекой сессий; URL возврата проверяется по allowlist. Все приватные маршруты проверяют роль и принадлежность объекта.

## Пример поиска

```http
GET /api/v1/projects?q=crm&languages=TypeScript,Python&technologies=react&currency=RUB&priceMax=15000000&sort=newest&limit=20
```

priceMax в копейках. OR внутри списка языков, AND между группами. Ответ: items, nextCursor, appliedFilters. Максимальный limit — 50.

## Ошибки и повторы

```json
{"error":{"code":"AUDIT_LIMIT_REACHED","message":"Достигнут лимит аудитов","requestId":"..."}}
```

401 — нет сессии; 403 — действие запрещено; 404 — объект не найден или недоступен для чтения; 409 — конфликт состояния; 422 — неверные поля; 429 — квота с Retry-After; 503 — временная ошибка интеграции. Stack trace клиенту не выдаётся.

PATCH передаёт expectedVersion. Запуск аудита использует Idempotency-Key, связанный с пользователем, маршрутом и хешем тела; другое тело с тем же ключом даёт 409. Сообщения используют clientMessageId. Повтор модерации не создаёт повторные уведомления.

## События

project.submitted, project.published, project.hidden, audit.requested, audit.completed, audit.failed, message.created, offer.updated, repository.access_revoked.

OutboxEvent хранится в outbox_events: id события, created_at, aggregate_id, schema_version и минимальный payload. Диспетчер в API доставляет безопасные сигналы через IHubContext. Поля БД описаны в [[Данные модерации]]. Код, тексты сообщений и токены в outbox не включаются. Задания аудита AuditBackgroundService внутри ASP.NET Core получает из audit_runs; SignalR и outbox не являются очередью запуска аудитов. События могут повторяться; клиент дедуплицирует и восстанавливает состояние через HTTP.



## SignalR: соединения и методы

Hub — протокол вызовов поверх WebSocket, не REST-маршрут. Схемы аргументов и серверных событий хранятся в Anybyte.Contracts и документируются отдельно от OpenAPI.

| Endpoint | Метод клиента | Назначение |
| --- | --- | --- |
| /hubs/chat | JoinConversation(conversationId) | Подписка только после проверки участия |
| /hubs/chat | SendMessage(conversationId, clientMessageId, body) | Сохранить через Messaging; вернуть messageId и sequence |
| /hubs/chat | ReadConversation(conversationId, sequence) | Отметить прочитанную часть |
| /hubs/notifications | Подключение своей сессии | События собственных аудитов и уведомлений |

Серверные события: MessageCreated(eventId, messageDto), ConversationRead(eventId, conversationId, userId, sequence), OfferUpdated(eventId, offerId), AuditStatusChanged(eventId, auditId, status), NotificationCreated(eventId, notificationId).

MessageCreated передаёт только участникам messageDto: conversationId, messageId, senderId, sequence, body и createdAt. Диспетчер получает текст из БД после проверки доступа; в outbox текст не копируется. Приватные отчёты аудита по сокету не передаются: AuditStatusChanged сообщает только состояние, отчёт запрашивается через авторизованный HTTP. Для сообщений курсор истории — sequence внутри диалога. При reconnect подписка и получение пропущенной истории выполняются заново.

HTTP POST отправки и SendMessage используют одну бизнес-операцию и один clientMessageId. В обоих случаях права и квоты одинаковы. Ошибки Hub имеют стабильный code и безопасное message, без stack trace.
