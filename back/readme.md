# MyGoods — backend

ASP.NET Core Web API для учёта товаров, заказов и склада. База данных — PostgreSQL в Docker.

## Стек

- C#, .NET 9, ASP.NET Core Web API
- Entity Framework Core 9 + Npgsql (PostgreSQL)
- PostgreSQL 16 в Docker
- Swagger (Swashbuckle)
- xUnit (тесты)

## Что установить (один раз)

| Что | Зачем | Проверка |
| --- | --- | --- |
| [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) | сборка и запуск API | `dotnet --list-sdks` — в списке есть `9.0.x` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | база PostgreSQL | `docker --version`, в Docker Desktop статус «Engine running» |
| dotnet-ef | миграции базы | `dotnet ef --version` |
| Visual Studio 2022 17.12+ или 2026 (необязательно) | удобный запуск и отладка | — |

Установить `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef --version 9.0.20
```

## Запуск с нуля

Все команды выполняются из папки `back`.

### 1. Запустить базу данных

Пароли базы в репозитории не хранятся. Один раз скопируйте образец и впишите в `back/.env` два своих пароля (файл в git не попадает):

```bash
cp .env.example .env
```

Запустить Docker Desktop и дождаться статуса «Engine running», затем:

```bash
docker compose up -d
```

Поднимется контейнер `mygoods-postgres` с PostgreSQL 16 на порту `5432`. Порт открыт только для этого компьютера (`127.0.0.1`), из локальной сети база недоступна. Данные хранятся в volume `mygoods-pgdata` и не пропадают при перезапуске.

В базе два пользователя:

| Пользователь | Пароль в `.env` | Для чего | Права |
| --- | --- | --- | --- |
| `mygoods` | `POSTGRES_PASSWORD` | миграции (`dotnet ef`) | владелец базы |
| `mygoods_app` | `APP_DB_PASSWORD` | работа API | только чтение и изменение строк, таблицы создавать и удалять не может |

Пользователя `mygoods_app` создаёт скрипт `db/init/01-app-user.sh` при первом запуске базы.

**База уже была создана раньше** (до появления `.env`): Docker не применит новые пароли к существующей базе. Выполните один раз:

```bash
docker compose up -d
docker compose exec postgres sh -c 'psql -U mygoods -d mygoods -c "ALTER ROLE mygoods PASSWORD '"'"'$POSTGRES_PASSWORD'"'"'"'
docker compose exec postgres sh /docker-entrypoint-initdb.d/01-app-user.sh
```

Первая команда пересоздаст контейнер с паролями из `.env`, данные сохранятся. Вторая задаст владельцу пароль из `.env`, третья создаст `mygoods_app`. Если локальные данные не нужны, проще пересоздать базу: `docker compose down -v`, затем `docker compose up -d` и шаг 2.

### 1.1. Строки подключения (user-secrets)

API подключается под `mygoods_app`, а `dotnet ef` — под владельцем. Подставьте пароли из `back/.env`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mygoods;Username=mygoods_app;Password=<APP_DB_PASSWORD>" --project src/MyGoods.Api
dotnet user-secrets set "ConnectionStrings:MigrationsConnection" "Host=localhost;Port=5432;Database=mygoods;Username=mygoods;Password=<POSTGRES_PASSWORD>" --project src/MyGoods.Api
```

Вне разработки (стенд, сервер) те же значения задаются переменными окружения `ConnectionStrings__DefaultConnection` и `ConnectionStrings__MigrationsConnection`.

### 2. Создать таблицы (применить миграции)

```bash
dotnet ef database update --project src/MyGoods.Infrastructure --startup-project src/MyGoods.Api
```

Повторять после каждого `git pull`, в котором появились новые миграции (папка `src/MyGoods.Infrastructure/Migrations`).

### 2.1. Секреты для входа (user-secrets)

Ключ подписи токенов и пароли тестовых учёток в репозитории не хранятся — задайте их локально (из папки `back`):

```bash
dotnet user-secrets set "Jwt:SigningKey" "<случайная строка от 32 символов>" --project src/MyGoods.Api
dotnet user-secrets set "Seed:AdminLogin" "admin" --project src/MyGoods.Api
dotnet user-secrets set "Seed:AdminPassword" "<пароль от 8 символов>" --project src/MyGoods.Api
```

В Development дополнительно создаются менеджер и кладовщик с логинами `manager` и `storekeeper`, если задать пароли:

```bash
dotnet user-secrets set "Seed:ManagerPassword" "<пароль>" --project src/MyGoods.Api
dotnet user-secrets set "Seed:StorekeeperPassword" "<пароль>" --project src/MyGoods.Api
```

Если `Jwt:SigningKey` не задан, в Development API запустится со случайным ключом и предупреждением — токены перестанут действовать после перезапуска. В Production без ключа запуск запрещён.

### 2.2. Ключ журнала действий

Один раз на каждую базу, после миграций:

```bash
dotnet run --project src/MyGoods.Api --launch-profile http -- audit init --out "$HOME/mygoods-audit-key.txt"
```

Файл из `--out` — начальный ключ для проверки. Храните его вне репозитория. Без ключа API в Development работает, но записи только хешируются, без подписи; в Production запуск запрещён. Если базу пересоздали, повторите команду с `--force` и новым именем файла.

### 3. Запустить API

**Visual Studio:** открыть `back/MyGoods.sln` → выбрать проект `MyGoods.Api` и профиль `http` → F5. Браузер сам откроет Swagger.

**Командная строка:**

```bash
dotnet run --project src/MyGoods.Api --launch-profile http
```

### 4. Проверить

Открыть Swagger: http://localhost:8080/swagger — там все эндпоинты, примеры JSON и кнопка **Try it out** для отправки запросов.

### 5. Фронтенд

Запуск фронта описан в [`front/readme.md`](../front/readme.md). Фронт ждёт API по адресу `http://localhost:8080` и работает на `http://localhost:5173` (этот адрес разрешён в CORS).

## Адреса и порты

| Что | Адрес |
| --- | --- |
| API | http://localhost:8080 |
| Swagger | http://localhost:8080/swagger |
| PostgreSQL | `localhost:5432` (только с этого компьютера), база `mygoods`; пользователи и пароли — шаг 1 |
| Фронтенд (разрешён в CORS) | http://localhost:5173 |

## Эндпоинты

| Метод | Адрес | Что делает |
| --- | --- | --- |
| GET | `/api/v1/products` | каталог: `search`, `categoryId`, `minPrice`, `maxPrice`, `inStock`, `isActive`, `sortBy`, `sortOrder`, `page`, `limit` |
| GET | `/api/v1/products/{id}` | карточка товара с остатком |
| POST | `/api/v1/products` | создать товар |
| PUT | `/api/v1/products/{id}` | изменить товар |
| PATCH | `/api/v1/products/{id}/active` | снять с продажи / вернуть (`{"isActive": false}`) |
| GET | `/api/v1/categories` | дерево категорий (вложенные `children`) |
| GET | `/api/v1/categories/{id}` | категория с подкатегориями |
| POST | `/api/v1/categories` | создать категорию |
| PUT | `/api/v1/categories/{id}` | изменить категорию |
| DELETE | `/api/v1/categories/{id}` | удалить (нельзя, если есть подкатегории или товары) |
| GET | `/api/v1/customers` | покупатели: `search` (имя или телефон), `page`, `limit` |
| GET | `/api/v1/customers/{id}` | покупатель |
| POST | `/api/v1/customers` | создать покупателя |
| GET | `/api/v1/orders` | заказы: `status`, `search` (номер, имя или телефон покупателя), `page`, `limit`; новые сверху |
| GET | `/api/v1/orders/{id}` | карточка заказа: покупатель, позиции, сумма |
| POST | `/api/v1/orders` | создать заказ: существующий покупатель (`customerId`) или новый (`newCustomer`), адрес, позиции |
| PATCH | `/api/v1/orders/{id}/status` | сменить статус заказа (`{"status": "Confirmed"}`) |
| POST | `/api/v1/orders/{id}/cancel` | отменить заказ до отправки (снимает резерв) |
| POST | `/api/v1/orders/{id}/deliver` | отметить отправленный заказ доставленным |
| GET | `/api/v1/suppliers` | поставщики: `search` (название, контактное лицо, ИНН, телефон), `isActive`, `page`, `limit` |
| GET | `/api/v1/suppliers/{id}` | поставщик |
| POST | `/api/v1/suppliers` | создать поставщика (название уникально без учёта регистра, телефон обязателен) |
| PUT | `/api/v1/suppliers/{id}` | изменить поставщика |
| PATCH | `/api/v1/suppliers/{id}/active` | в архив / вернуть из архива (`{"isActive": false}`) |
| GET | `/api/v1/supplies` | поставки: `status`, `supplierId`, `search` (номер или название поставщика), `page`, `limit`; новые сверху |
| GET | `/api/v1/supplies/{id}` | карточка поставки: поставщик, позиции, заказано и принято, суммы |
| POST | `/api/v1/supplies` | оформить поставку: поставщик, `expectedDate`, комментарий, позиции (товар, количество, закупочная цена) |
| POST | `/api/v1/supplies/{id}/receive` | принять поставку: фактическое количество по каждой позиции |
| POST | `/api/v1/supplies/{id}/cancel` | отменить оформленную поставку |
| GET | `/api/v1/write-offs` | заявки на списание: `status`, `reason`, `search`, `page`, `limit`; новые сверху |
| GET | `/api/v1/write-offs/{id}` | карточка заявки |
| POST | `/api/v1/write-offs` | создать заявку: `productId`, `quantity`, `reason` (`Damaged`, `Lost`, `Expired`, `Other`), `comment`; автор берётся из токена |
| POST | `/api/v1/write-offs/{id}/approve` | одобрить: товар списывается, если доступного хватает |
| POST | `/api/v1/write-offs/{id}/reject` | отклонить с причиной (`{"reason": "..."}`) |
| GET | `/api/v1/inventories` | инвентаризации: `status`, `page`, `limit`; новые сверху |
| GET | `/api/v1/inventories/{id}` | карточка: позиции, ожидаемое, резерв, посчитанное |
| POST | `/api/v1/inventories` | начать по категории (с подкатегориями): `categoryId`, `comment`; кто проводит — из токена |
| PUT | `/api/v1/inventories/{id}/items` | внести фактическое количество: `items: [{productId, countedQuantity}]`, можно частями; `null` сбрасывает |
| POST | `/api/v1/inventories/{id}/complete` | завершить: излишек сразу в остаток, недостача — заявкой на списание |
| POST | `/api/v1/inventories/{id}/cancel` | отменить идущую инвентаризацию |
| POST | `/api/v1/auth/login` | вход по логину и паролю: `accessToken` в теле, refresh — в httpOnly-cookie |
| POST | `/api/v1/auth/refresh` | новый access по refresh-cookie, refresh ротируется |
| POST | `/api/v1/auth/logout` | выход: отзывает refresh и удаляет cookie |
| GET | `/api/v1/auth/me` | текущий сотрудник по access-токену |
| GET | `/api/v1/analytics/warehouse/movements` | складская аналитика по дням: `dateFrom`, `dateTo` (YYYY-MM-DD, по UTC; по умолчанию последние 30 дней, максимум 92 дня) |
| GET | `/api/v1/employees` | сотрудники: `search`, `role`, `isActive`, `page`, `limit`; только `Admin` |
| GET | `/api/v1/employees/{id}` | карточка сотрудника; только `Admin` |
| POST | `/api/v1/employees` | создать сотрудника: `login`, `fullName`, `role`, `password`; только `Admin` |
| PUT | `/api/v1/employees/{id}` | изменить имя и роль; только `Admin` |
| PATCH | `/api/v1/employees/{id}/active` | заблокировать/разблокировать (`{"isActive": false}`); только `Admin` |
| POST | `/api/v1/employees/{id}/password` | сбросить пароль сотруднику; только `Admin` |

### Жизненный цикл заказа

```text
New (Новый) → Confirmed (Подтверждён) → Assembled (Собран) → Shipped (Отправлен) → Delivered (Доставлен)
          ↘ Cancelled (Отменён) — из New, Confirmed или Assembled
```

- Перескок, возврат назад и повтор статуса запрещены — `409`.
- При **создании** заказа товар резервируется: у остатка два счётчика — `quantity` (на складе) и `reserved` (в неотправленных заказах), доступно к заказу `available = quantity − reserved`. Если доступного не хватает — `409`, заказ не создаётся.
- При переходе в `Shipped` товар уходит со склада: уменьшаются и `quantity`, и `reserved`.
- Резерв и списание выполняются условным `UPDATE` в одной транзакции — два одновременных заказа не могут продать один и тот же товар. В базе стоит ограничение `0 ≤ reserved ≤ quantity`.
- Цена позиции фиксируется в момент создания заказа и дальше не меняется.
- Телефон покупателя уникален и хранится в виде `79991234567` (`+7 912 345-67-89` и `8 912 345 67 89` — один номер).
- При отмене товар остаётся на складе, снимается только резерв этого заказа.

### Поставки и приёмка товара

```text
Created (Оформлена) → Received (Принята)
                    ↘ Cancelled (Отменена)
```

- **Оформление** — только у активного поставщика (архивного — `400`). Один товар — одна строка, количество от 1, закупочная цена больше 0, ожидаемая дата (`expectedDate`, необязательно) — не в прошлом. Товар, снятый с продажи, закупать можно. Остатки при оформлении **не меняются**.
- **Приёмка** — кладовщик указывает по **каждой** позиции, сколько фактически пришло: от 0 до заказанного (больше — `400`). Недопоставка — нормально: на склад добавляется принятое. Остаток товара увеличивается на принятое количество (`quantity += принято`); если у товара ещё не было записи остатка, она создаётся.
- **Отмена** — только оформленной поставки, остатки не меняются. Принятую и отменённую поставку нельзя ни принять, ни отменить — `409`.
- Приёмка выполняется в одной транзакции: сначала условный `UPDATE … WHERE Status = Created` «занимает» поставку, затем растут остатки. При двух одновременных «Принять» товар добавится один раз, второй запрос получит `409`.
- В базе стоят ограничения: количество и закупочная цена больше 0, `0 ≤ принято ≤ заказано`. Поставщика с поставками удалить нельзя — только архивировать.
- В ответе: `totalAmount` — сумма по заказанному, `receivedAmount` — по принятому (пусто, пока поставка не принята), у позиции `sum` = заказано × цена.

### Заявки на списание

```text
Pending (Ожидает) → Approved (Одобрена)
                  ↘ Rejected (Отклонена)
```

- Заявку оформляет кладовщик или администратор: товар, количество, причина (`Damaged`, `Lost`, `Expired`, `Other`), комментарий. Для причины `Other` комментарий обязателен. Автор берётся из access-токена, поле `createdBy` в запросе игнорируется.
- **Одобрение** уменьшает остаток только из доступного: `quantity − reserved ≥ количество`. Зарезервированный под заказы товар списать нельзя — `409` с текстом «доступно N, в резерве M». Уже рассмотренная заявка — `409`. Одобрение и списание идут одной транзакцией.
- **Отклонение** требует причину (`reason`) и остаток не меняет. Уже рассмотренная заявка — `409`.
- Недостача по инвентаризации создаёт такую же заявку с причиной `Lost`, отдельного эндпоинта нет.

### Инвентаризация

- Проводится **по категории**: в пересчёт входят товары категории и всех её подкатегорий, включая снятые с продажи (они физически лежат на складе).
- **Одновременно идёт только одна инвентаризация** на всю систему: начать вторую, пока первая не завершена или не отменена, — `409`. Два одновременных запроса разводит уникальный индекс в базе.
- При старте запоминается ожидаемое количество (`expectedQuantity`) и резерв. Остатки не меняются.
- Пересчёт вносится частями: `countedQuantity` от 0; `null` означает «не посчитано» и сбрасывает ранее введённое значение. Товар не из инвентаризации — `400`.
- **Завершение** возможно, только когда посчитаны все позиции (иначе `400` со списком). В одной транзакции: статус `Completed`, и:
  - **излишек** (`посчитано > ожидалось`) сразу увеличивает остаток;
  - **недостача** создаёт заявку на списание `Lost` на разницу — остаток уменьшится только после её одобрения.
- Повторное завершение и отмена завершённой — `409`. Отмена идущей заявок не создаёт.

### Вход и роли

- Access-токен — JWT на 15 минут, передаётся в `Authorization: Bearer <token>`. Refresh-токен — в httpOnly-cookie `mygoods_refresh` (`Secure`, `SameSite=Strict`, `Path=/api/v1/auth`), живёт 7 дней и ротируется при обновлении; в теле ответа его нет.
- Неверный логин, пароль или заблокированная учётка — одинаковый `401` «Неверный логин или пароль.». Пять неудачных попыток подряд — `429` на 5 минут.
- Лимит с одного IP: 10 запросов в минуту к `/auth/login` и 30 к `/auth/refresh`, сверх — `429` с заголовком `Retry-After: 60`.
- На каждый запрос API сверяет сотрудника из токена с базой: заблокированный или сменивший роль получает `401` сразу, не дожидаясь конца 15 минут. Фронт на `401` обновляет сессию: со сменённой ролью выдаётся новый токен, заблокированному — отказ.
- `401` — нет токена или он недействителен, `403` — токен есть, но роли не хватает. Оба ответа в формате ProblemDetails.
- Роли: `Admin`, `Manager`, `Storekeeper`. Основное:
  - товары и категории — смотреть все, менять `Admin`/`Manager`;
  - заказы — смотреть и менять статус все, создавать/отменять `Admin`/`Manager` (статус `Cancelled` через `PATCH …/status` — тоже только им);
  - поставки — смотреть все, оформлять/принимать/отменять `Admin`/`Storekeeper`;
  - поставщики — смотреть `Admin`/`Storekeeper`, менять `Admin`;
  - списания — оформлять и смотреть `Admin`/`Storekeeper`, одобрять `Admin`;
  - инвентаризация — `Admin`/`Storekeeper`; аналитика и сотрудники — `Admin`.
- В Development создаются тестовые учётки `admin`, `manager`, `storekeeper` (пароли — в user-secrets, см. шаг 2.1). В Production их нет.
- Журнал безопасности — категория логов `MyGoods.Security`, строка на событие: `Security <событие>: user=… ip=… target=… path=…`. События: `login_succeeded`, `login_failed`, `login_locked_out`, `rate_limited`, `refresh_rejected`, `refresh_reuse_detected` (старый refresh-токен использован повторно — все сессии отозваны), `logout`, `token_rejected`, `access_denied`, `employee_created`, `employee_role_changed`, `employee_blocked`, `employee_unblocked`, `employee_password_changed`. Введённый при неудачном входе логин не пишется, если такого сотрудника нет: в это поле по ошибке вводят пароль или почту.
- Ответы API идут с заголовками `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Content-Security-Policy`, `Referrer-Policy: no-referrer`, `Cache-Control: no-store`; заголовка `Server` нет.

Ошибки возвращаются в формате ProblemDetails: `400` — неверные данные, `401` — нет доступа или плохой токен, `403` — не хватает роли, `404` — не найдено, `409` — конфликт (например, артикул занят), `429` — слишком много попыток входа или запросов с одного IP, `500` — внутренняя ошибка.

### Журнал действий

Каждое изменение данных, вход, выход и отказ в доступе попадают в таблицу `AuditRecords`. Просмотры не пишутся.

- **Запись в той же транзакции.** `AuditInterceptor` добавляет записи последним шагом перед `COMMIT`. Если журнал недоступен, изменение не сохранится.
- **Изменения через `ExecuteUpdate`** EF не отслеживает: репозиторий сообщает о них сам — `AuditStock`, `AuditStatus` или `AuditEvent` внутри транзакции. Новый `ExecuteUpdate` без такого вызова в журнал не попадёт.
- **Цепочка хешей.** `Hash = SHA-256(PrevHash + поля записи)`, номера идут без пропусков.
- **Пакеты.** Пакет закрывается на 100 записях или через 10 секунд после первой (`Audit:BatchSize`, `Audit:BatchSeconds`) и подписывается HMAC-SHA256 в таблице `AuditBatches`.
- **Смена ключа.** После каждого пакета ключ заменяется на `HMAC(ключ, "mygoods-audit-next-key-v1")`, прежний затирается. Текущий ключ лежит в `~/.mygoods/audit-key.json` (`Audit:KeyFile`). Подписывать должен один экземпляр API.
- **Чувствительные данные.** Значения пишутся только для полей из белого списка `AuditCatalog`. У остальных (пароль, ФИО, телефон, почта, адрес, комментарии) — только факт «изменено». Новое поле скрыто, пока его не добавят в список.
- **Права.** `mygoods_app` может только читать и добавлять строки в обе таблицы.

Команды (из папки `back`):

```bash
dotnet run --project src/MyGoods.Api --launch-profile http -- audit show --last 20
dotnet run --project src/MyGoods.Api --launch-profile http -- audit verify --key-file "$HOME/mygoods-audit-key.txt"
```

`verify` завершается с кодом `0`, если журнал цел, и `1`, если нарушен. Журнал не видит правок, сделанных прямо в базе в обход API. Тот, кто захватил сам сервер, сможет подделывать новые записи, но не прошлые подписанные пакеты.

### Складская аналитика

`GET /api/v1/analytics/warehouse/movements?dateFrom=2026-12-01&dateTo=2026-12-09` — движение товара по дням за период (дни по UTC). Доступно только `Admin`.

- `dateFrom` / `dateTo` — `YYYY-MM-DD`; если не указаны — последние 30 дней; максимум 92 дня; `dateFrom > dateTo` или период больше 92 дней — `400`.
- В ответе: `dateFrom`, `dateTo`, `totals` и `days` — все дни периода подряд, включая пустые (с нулями).
- Приход считается по принятым поставкам (`Supply.ReceivedAt`, статус `Received`), количество — сумма фактически принятого.
- Отправка — по `Order.ShippedAt` (статусы `Shipped` и `Delivered`), количество — сумма позиций.
- Списание — по одобренным заявкам (`WriteOff.ReviewedAt`, статус `Approved`), количество — сумма.
- Поля: `suppliesCount`, `receivedQuantity`, `ordersCount`, `shippedQuantity`, `writeOffsCount`, `writtenOffQuantity`.

### Сотрудники

`/api/v1/employees` — управление учётными записями. Все эндпоинты доступны только роли `Admin` (`401` без токена, `403` с токеном другой роли).

- Список: `search` (логин или имя), `role` (`Admin`, `Manager`, `Storekeeper`), `isActive`, `page`, `limit`.
- Создание: `login` (3–50 символов: латиница, цифры, `.`, `_`, `-`; хранится в нижнем регистре, уникален без учёта регистра — дубль `409`), `fullName`, `role`, `password` (от 8 символов).
- Пароль хранится только хешем (`PasswordHasher`, PBKDF2 с солью), в ответах `passwordHash` никогда не возвращается.
- Изменение: только `fullName` и `role`; снять роль администратора с последнего активного администратора нельзя — `409`.
- Блокировка: `PATCH /{id}/active` с `{"isActive": false}`; нельзя заблокировать себя и последнего активного администратора — `409`.
- Сброс пароля: `POST /{id}/password` с `{"password": "..."}` — дополнительно сбрасывает `FailedLoginCount` и `LockoutUntil`, а также отзывает все refresh-токены сотрудника; при блокировке refresh-токены тоже отзываются, чтобы старые сессии не оживали после разблокировки.
- В Development создаются тестовые учётки `admin`, `manager`, `storekeeper` (пароли — в user-secrets, см. шаг 2.1).

## Тесты

```bash
dotnet test
```

## Структура решения

```text
back/
├── docker-compose.yml          — PostgreSQL в Docker
├── MyGoods.sln
├── src/
│   ├── MyGoods.Core            — сущности, интерфейсы репозиториев, enum'ы
│   ├── MyGoods.Infrastructure  — AppDbContext, репозитории, миграции
│   ├── MyGoods.Application     — сервисы (бизнес-логика), маппинг, исключения
│   ├── MyGoods.Dto             — DTO запросов и ответов, интерфейсы сервисов
│   └── MyGoods.Api             — контроллеры, Program.cs, обработчик ошибок
└── tests/
    └── MyGoods.Tests           — unit-тесты (xUnit)
```

Путь запроса: **Controller → Service → Repository → AppDbContext → PostgreSQL**.

## Работа с базой

Создать новую миграцию после изменения сущностей или `AppDbContext`:

```bash
dotnet ef migrations add НазваниеМиграции --project src/MyGoods.Infrastructure --startup-project src/MyGoods.Api --output-dir Migrations
```

Пересоздать базу с нуля (все данные удалятся):

```bash
dotnet ef database drop -f --project src/MyGoods.Infrastructure --startup-project src/MyGoods.Api
dotnet ef database update --project src/MyGoods.Infrastructure --startup-project src/MyGoods.Api
```

Остановить базу: `docker compose down` (данные сохранятся). Удалить вместе с данными: `docker compose down -v`.

## Частые проблемы

| Симптом | Причина и решение |
| --- | --- |
| `Failed to connect to 127.0.0.1:5432`, API отвечает 500 | Не запущен Docker Desktop или контейнер. Запустить Docker Desktop, затем `docker compose up -d` |
| `failed to connect to the docker API ... dockerDesktopLinuxEngine` | Docker Desktop не запущен — запустить и дождаться «Engine running» |
| `relation "AuditRecords" does not exist`, изменения отвечают 500 | Не применена миграция журнала — шаг 2 |
| `Журнал действий не подписан: … ключ от другой базы` | Базу пересоздали, а ключ остался — шаг 2.2 с `--force` |
| `relation "Products" does not exist` | Не применены миграции — шаг 2 |
| `Не задана строка подключения ConnectionStrings:…` | Не заданы строки подключения — шаг 1.1 |
| `password authentication failed for user "mygoods_app"` или `role "mygoods_app" does not exist` | База создана до появления `.env` — шаг 1, «База уже была создана раньше» |
| `docker compose up`: `Задайте POSTGRES_PASSWORD в back/.env` | Нет файла `back/.env` — шаг 1 |
| `permission denied for table …` при запуске API | Таблицу создали не миграцией владельца — повторить `docker compose exec postgres sh /docker-entrypoint-initdb.d/01-app-user.sh` |
| `dotnet test` пишет «Тестовый запуск прерван», не найден `Microsoft.NETCore.App 9.0` | Не установлен .NET 9 — поставить .NET 9 SDK |
| Сборка: «не удалось скопировать MyGoods.Api.exe ... файл используется другим процессом» | API уже запущен — остановить его (Shift+F5 в VS или Ctrl+C в терминале) |
| `address already in use` / порт 8080 занят | Запущен второй экземпляр API или другая программа на 8080 — закрыть её |
| `dotnet ef: command not found` | Не установлен dotnet-ef — см. «Что установить» |
| Windows 10: бесконечные окна «Удалённый рабочий стол / RemoteApp» после запуска Docker | Это WSLg. В файл `%USERPROFILE%\.wslconfig` добавить `[wsl2]` и `guiApplications=false`, выполнить `wsl --shutdown` и перезапустить Docker Desktop |
