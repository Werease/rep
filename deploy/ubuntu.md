# Развёртывание на Ubuntu 24.04

Один экземпляр приложения, PostgreSQL в Docker Compose, Caddy на хосте. Сборка выполняется на сервере. Исходники клонируются в `/opt/anybyte` пользователем `deploy`; приложение внутри контейнера работает от пользователя `app`.

## Настройки сервера

Создайте `.env` из `.env.example` без перезаписи существующего файла; права 600. Значения заполняются только на сервере, файл исключён из Git. Для any-byte.ru:

```dotenv
APP_ORIGIN=https://any-byte.ru
ALLOWED_HOSTS=any-byte.ru;www.any-byte.ru;localhost;127.0.0.1
GITHUB_CALLBACK_URL=https://any-byte.ru/api/github/callback
ADMIN_EMAIL=
ADMIN_PASSWORD=
OWNER_EMAIL=EMAIL_ВЛАДЕЛЬЦА
OWNER_PASSWORD=НОВЫЙ_ПАРОЛЬ_МИНИМУМ_16_СИМВОЛОВ
POSTGRES_PASSWORD=СЛУЧАЙНЫЙ_ПАРОЛЬ_БАЗЫ
```

PostgreSQL создаст новую независимую базу. Локальные аккаунты SQLite автоматически не переносятся. Для нового владельца нужны email и пароль; после успешного первоначального создания удалите OWNER_PASSWORD из окружения. Не удаляйте volumes PostgreSQL или App_Data при обновлении приложения.

## Доверенный прокси

Приложение принимает X-Forwarded-For и X-Forwarded-Proto только от явно перечисленных `ReverseProxy:KnownProxies`, один переход, с одинаковым количеством значений. Без настройки прокси заголовки игнорируются. X-Forwarded-Host не используется. Порт приложения опубликован только на 127.0.0.1, PostgreSQL не публикуется на хост.

Caddy на хосте обычно виден внутри контейнера как шлюз сети Docker. После настройки остальных переменных соберите образ и создайте контейнеры **без запуска**:

```bash
sudo docker compose build
sudo docker compose create
sudo docker inspect "$(sudo docker compose ps --all -q app)" --format '{{range $name, $network := .NetworkSettings.Networks}}{{$name}} gateway={{$network.Gateway}}{{println}}{{end}}'
```

Если gateway ещё пустой до старта, узнайте его через `sudo docker network inspect ИМЯ_СЕТИ --format '{{range .IPAM.Config}}{{.Gateway}}{{println}}{{end}}'`, где имя сети взято из предыдущей команды. Укажите адрес gateway в `TRUSTED_PROXY_IP` внутри `.env`, затем `sudo docker compose up -d`. При пересоздании сети проверьте адрес заново. Для другого расположения прокси настройте фактический IP непосредственного доверенного узла. Не используйте доверие ко всем адресам и не включайте ASPNETCORE_FORWARDEDHEADERS_ENABLED.

`sudo docker compose config --quiet` проверяет Compose без вывода секретов. Полный вывод `docker compose config`, `docker inspect` без ограничения формата и содержимое `.env` могут содержать секреты; не публикуйте их.

## HTTPS

Когда A-записи any-byte.ru и www.any-byte.ru видны в публичном DNS и указывают на сервер, установите `deploy/Caddyfile` в `/etc/caddy/Caddyfile`, сохранив прежнюю конфигурацию. Выполните `sudo caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile`, затем `sudo systemctl reload caddy`. Порты 80 и 443 должны быть доступны извне. Caddy получает сертификаты и продлевает их автоматически.

Проверьте сайт, `/api/session`, вход по паролю, защищённые cookie, GitHub callback и чат через HTTPS. Запрос к API должен восприниматься приложением как HTTPS, иначе production anti-forgery cookie может не выдаваться. Лимиты по IP должны учитывать IP клиента, а не один общий адрес прокси.

GitHub App для production должна содержать callback `https://any-byte.ru/api/github/callback`. Ключи GitHub и Selectel задаются отдельно в `.env`; локальный appsettings.Local.json не переносится. Реальный аудит требует согласия на передачу кода и оплаты провайдеру; при первичной проверке сервера не запускайте его автоматически.

Схема обновляется EF migrations. Перед первым запуском этой версии сохраните резервную копию БД и App_Data и проверьте обновление на восстановленной копии; запускайте миграцию одним экземпляром приложения. Новая цепочка принимает известную прежнюю схему без пересоздания пользовательских таблиц. Подробности: [обновление базы](../documentation/backend-hardening.md). Docker-развёртывание и восстановление копии нужно проверить отдельно.

## Почтовая проверка входа

Настройка VK WorkSpace (`noreply@any-byte.ru`), переменные `EMAIL_*`, порядок включения и восстановления доступа описаны в [инструкции почтовой безопасности](../documentation/email-security.md). После добавления SMTP-пароля в `.env` пересоздайте контейнер приложения; обычный `docker compose restart` новые переменные не применит.
