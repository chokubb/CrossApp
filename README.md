
# CrossApp

Наскрізний навчальний проєкт з курсу «Крос-платформне програмування».

**Предметна область:** замовлення інтернет-магазину.

Проєкт розроблено на C#/.NET. Підтримуються .NET 8 і .NET 10.

## Структура проєкту

- `src/Core/Domain` — доменні сутності та правила.
- `src/Core/Dto` — типи для передачі та збереження даних.
- `src/Core/Abstractions` — інтерфейси.
- `src/Core/Storage` — сховища замовлень.
- `src/Core/Services` — сервісний шар.
- `src/Core/Events` — типи доменних подій.
- `src/Core/Import` — імпорт даних.
- `src/Cli` — консольний застосунок і демонстрація.
- `src/Cli/Notifications` — обробники повідомлень.
- `data` — тестові дані.

Проєкт Cli використовує Core через ProjectReference.

## Збірка

Запускати команди з кореневої папки CrossApp.

```powershell
dotnet build
```

## Запуск лабораторної №6

Для запуску цієї демонстрації потрібно перейти
до відповідного коміту з історії Git.

## Доменна модель

Основні сутності:
- `Order` — замовлення;
- `OrderLine` — позиція замовлення;
- `Customer` — клієнт.

Доменні методи перевіряють інваріанти: коректну
ціну, додатну кількість, допустимі зміни стану тощо.

## Сервісний шар

`OrderService` організовує операції із замовленнями.

Сервіс залежить від інтерфейсу `IOrderStore`,
а не від конкретного сховища.

Реалізації:
- `InMemoryOrderStore` — оперативна пам'ять;
- `FileOrderStore` — JSON-файл;
- `CachingOrderStore` — декоратор кешування.

`StoreFactory` обирає реалізацію за аргументами запуску.

## Лабораторна №6 — доменні події

У `OrderService` оголошено подію `Changed`.

Види змін:
- `OrderCreated`;
- `LineAdded`;
- `OrderConfirmed`;
- `OrderCancelled`;
- `OrderRemoved`.

Події виникають після успішних операцій.

У `OrderEventsDemo` реалізовано:
- два підписники;
- підписку через `+=`;
- відписку через `-=`;
- лічильник подій із лямбдою;
- перевірку відсутності подій після помилок;
- пошук через `Func<Order, bool>`.

Виведення повідомлень і запис логів виконуються
в Cli, а не безпосередньо в доменному коді Core.

### Додаткові завдання

1. `INotificationSink` з реалізаціями `ConsoleSink`
   та `FileSink`. Обробники передаються сервісу
   через конструктор.

2. `Action<string>` в `ProductCsvImporter.Load()`
   повідомляє про пропущені рядки CSV.

Для демонстрації імпорту використовується
`data/sample.csv`.

### Журнали

Під час запуску створюються:

- `src/Cli/bin/Debug/net10.0/logs/app.log`
- `src/Cli/bin/Debug/net10.0/logs/sinks.log`

Це згенеровані файли, які не додаються до Git.

## Попередні лабораторні

Попередні реалізації збережені в історії Git.

| Лабораторна | Коміт |
|---|---|
| №3 | `b772261` |
| №4 | `71faf4c` |
| №5 | `a9c6d61` |
| №6 до рефакторингу | `097697c` |

Наприклад, перехід до лабораторної №5:

```powershell
git switch --detach a9c6d61
dotnet run --project src/Cli -f net10.0
```

Повернення до актуальної версії:

```powershell
git switch main
```

Перед перемиканням необхідно зберегти або
закомітити локальні зміни.


## Лабораторна робота 7 — LINQ-звіти

Предметна область: замовлення інтернет-магазину.

### Реалізація

У Core/Reports створено ReportService і DTO для звітів.

Реалізовано:
- TopCustomers — топ клієнтів за сумою замовлень;
- HighValueOrders — замовлення дорожчі за задану суму;
- TopOrders — найбільші замовлення;
- ByStatus — групування за статусом;
- ByMonth — групування за місяцем;
- Totals — кількість, сума, середній чек і максимум.

Для запитів використовуються Where, Select, GroupBy,
OrderBy, OrderByDescending, ThenBy, Take, Sum,
Average, Max і Count.

Методи звітів приймають IEnumerable<Order> та
повертають DTO. Загальні підсумки повертаються
іменованим кортежем.

Для Top-N використовується додаткове сортування
за ID, щоб порядок результатів був стабільним.

Порожня колекція обробляється без винятків.

SampleData містить 18 замовлень із різними
статусами, сумами та місяцями створення.

### Команди

```powershell
dotnet run --project src/Cli -f net10.0 -- report-top
dotnet run --project src/Cli -f net10.0 -- report-high
dotnet run --project src/Cli -f net10.0 -- report-groups
dotnet run --project src/Cli -f net10.0 -- report-months
dotnet run --project src/Cli -f net10.0 -- report-sum
dotnet run --project src/Cli -f net10.0 -- report-orders-top
dotnet run --project src/Cli -f net10.0 -- report-deferred
dotnet run --project src/Cli -f net10.0 -- report-empty
```

Без указаної команди запускається report-top.

### Відкладене виконання LINQ

Метод DeferredHighValue створює запит Where/Select,
але не викликає ToList(), тому обробка відкладається.

Перший Count() виконує запит над початковим списком.
Після додавання ще одного відповідного замовлення
другий Count() повертає число на одиницю більше.

Після виклику ToList() створюється окремий знімок
результату. Подальше очищення вихідного списку
вже не змінює цей знімок.

### Додаткові завдання

1. GroupJoin — об'єднання клієнтів та їхніх
   замовлень у CustomerOrderSummary.

2. TopBy — власний метод-розширення для
   вибору N елементів із найбільшими показниками.
   Використаний у TopCustomers і TopOrders.

3. ByStatusQuery — групування через синтаксис
   запитів from/group/into/orderby/select.
   Порівняно з методним синтаксисом у ByStatus.
   Методний синтаксис зручний для коротких
   послідовних операцій, а синтаксис запитів
   може бути наочнішим для групування.

4. BenchmarkTop — порівняння часу LINQ-запитів
   на 100 000 записах за допомогою Stopwatch.
   Порівнюються варіанти з проміжним ToList()
   і без нього. Час вимірюється окремо
   від створення тестових даних.

### Команди додаткових завдань

```powershell
dotnet run --project src/Cli -f net10.0 -- report-join
dotnet run --project src/Cli -f net10.0 -- report-orders-top
dotnet run --project src/Cli -f net10.0 -- report-query
dotnet run --project src/Cli -f net10.0 -- report-benchmark
```

Усі LINQ-запити звітів розташовані в Core.
Cli відповідає за вибір команди та виведення результатів.


## Лабораторна робота 8 — async/await, скасування та unit-тести

Предметна область: замовлення.

### Асинхронний імпорт

Реалізовано інтерфейс IOrderLineImporter та клас
JsonOrderLineImporter для читання товарних позицій із JSON.

LoadAsync() використовує FileStream(useAsync: true)
і JsonSerializer.DeserializeAsync із CancellationToken.

OrderService.ImportAsync() додає позиції до замовлення,
використовуючи наявний метод AddLine() та його інваріанти.

Подія LineAdded виникає після кожного успішного додавання.

Повторний імпорт позицій з однаковими ProductId
не створює дублікатів у межах одного замовлення.

### Скасування

У Cli використано CancellationTokenSource.

Скасування підтримується через:
- Ctrl+C;
- таймаут;
- заздалегідь скасований токен.

Токен передається від Cli до OrderService,
а звідти до JsonOrderLineImporter.

OperationCanceledException обробляється окремо
від доменних і технічних помилок.

Потоковий імпорт може залишити вже додані позиції,
якщо скасування відбудеться посеред обробки.
Транзакційного відкату в цій лабораторній немає.

### Винятки

DomainException використовується для порушень
правил замовлення та некоректних імпортованих даних.

ArgumentException і ArgumentOutOfRangeException
залишаються для неправильних аргументів методів.

FileNotFoundException, IOException і JsonException
обробляються як технічні помилки.

### Unit-тести

Створено окремий проєкт tests/Core.Tests,
який має посилання на Core, але не залежить від Cli.

Тести перевіряють:
- інваріанти замовлення;
- незмінність стану після відмови;
- одноразове виникнення події;
- LINQ-звіти та стабільне сортування;
- асинхронний імпорт;
- правильну суму замовлення;
- потоковий імпорт;
- скасування;
- доменні винятки.

Тестові дані незалежні від SampleData.

Запуск:

```powershell
dotnet test
```

### Команди імпорту

```powershell
dotnet run --project src/Cli -f net10.0 -- import
dotnet run --project src/Cli -f net10.0 -- import-stream
dotnet run --project src/Cli -f net10.0 -- import-bad
dotnet run --project src/Cli -f net10.0 -- import-closed
dotnet run --project src/Cli -f net10.0 -- import-timeout
dotnet run --project src/Cli -f net10.0 -- import-wait
```

### Додаткові завдання

1. Потоковий імпорт через IAsyncEnumerable та await foreach.

2. Зв'язані CancellationTokenSource і тест,
   який перевіряє скасування саме таймаутом.

3. IProgress<int> для відображення відсотків
   виконання звичайного імпорту.

4. Вимірювання покриття Core unit-тестами.

Команда покриття:

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

Результат формується у coverage.cobertura.xml.

### Попередні лабораторні

LINQ-звіти з лабораторної №7 залишаються доступними
через підкоманди report-top, report-groups, report-sum
та інші.

Історичні версії лабораторних також збережені в Git.

## Репозиторій

https://github.com/chokubb/CrossApp


## Лабораторна робота 10 — Minimal API

Створено HTTP API для предметної області «Замовлення».

Використано ASP.NET Core Minimal API, OpenAPI, Scalar,
DTO, FluentValidation, EndpointFilter і DI.

### Запуск

```powershell
dotnet run --project src/Api -f net10.0 --urls http://localhost:5080
```

Scalar UI: http://localhost:5080/scalar/v1

OpenAPI: http://localhost:5080/openapi/v1.json

### Маршрути

| Метод | Шлях | Призначення |
|---|---|---|
| GET | /api/orders | Список із пагінацією |
| GET | /api/orders/{id} | Замовлення за ID |
| POST | /api/orders | Створення |
| PUT | /api/orders/{id} | Повна заміна чернетки |
| DELETE | /api/orders/{id} | Видалення |
| GET | /api/orders/{id}/total | Загальна сума |

### Приклади curl

```powershell
curl.exe -i http://localhost:5080/health
curl.exe -i http://localhost:5080/api/orders
curl.exe -i "http://localhost:5080/api/orders?page=1&pageSize=5"
curl.exe -i http://localhost:5080/api/orders/O-SEED-001
```

Для POST використовується JSON із customerId, createdAt
та непорожнім масивом lines.

POST повертає 201 Created із Location.
GET неіснуючого замовлення повертає 404.
PUT з неправильними даними повертає 400.
PUT підтвердженого замовлення повертає 409.
DELETE успішно видаленого замовлення повертає 204.

### Dependency Injection

InMemoryOrderStore зареєстровано як Singleton.

Це один екземпляр сховища протягом роботи сервера.
Доступ до словника синхронізовано через lock.

API працює через IAsyncOrderStore і CancellationToken.

### Додаткові завдання

1. Пагінація і пошук у GET /api/orders.
2. FluentValidation через EndpointFilter.
3. DomainException відображається як 409 Conflict.
4. Інтеграційні тести через WebApplicationFactory.

### Тести

```powershell
dotnet build
dotnet test
```

CLI та Core залишаються окремими проєктами.
Сервер Api використовує Core через ProjectReference.


## Лабораторна №11 — EF Core + SQLite

API використовує постійне сховище SQLite через
Infrastructure.EfOrderStore та IAsyncOrderStore.

Структура залежностей:
Api → Infrastructure → Core.

Сутності зберігання:
- OrderRow — таблиця Orders;
- OrderLineRow — таблиця OrderLines.

Зв'язок: OrderRow 1:N OrderLineRow.
Видалення пов'язаних позицій — Cascade.

Рядок підключення:
ConnectionStrings:AppDb

База даних:
data/app.db

### Створення та застосування міграції

dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api --output-dir Migrations

dotnet ef database update --project src/Infrastructure --startup-project src/Api

### Запуск

dotnet run --project src/Api -f net10.0 --urls http://localhost:5080

Документація:
http://localhost:5080/scalar/v1

### Скидання бази

Зупинити API, видалити data/app.db,
після чого виконати dotnet ef database update.

Файли міграцій зберігаються в Git,
а локальний файл бази даних ігнорується.

Існуючі маршрути та DTO лабораторної №10 не змінені.## Лабораторна робота №12 — Blazor Web до Orders API

Режим: **Blazor Web App, Interactive Server**. Компоненти C# виконуються
на сервері Web; оновлення UI доставляються через SignalR. Виклики
HttpClient йдуть **сервер Web → сервер Api**, тому CORS до цих викликів
не застосовується, але CORS налаштовано для майбутнього WASM-клієнта.

Архітектура: `Web -> HTTP -> Api -> Infrastructure -> SQLite`.
Web має посилання лише на спільний `Contracts`, а не на `Infrastructure`
і не містить рядка підключення до БД. Внутрішню бізнес-логіку зберігає `Core`.

1. Термінал 1: `dotnet run --project src/Api -f net10.0 --urls http://localhost:5080`
2. Термінал 2: `dotnet run --project src/Web -f net10.0 --urls http://localhost:5090`
3. Вебклієнт: http://localhost:5090/orders
4. Документація API: http://localhost:5080/scalar/v1

Конфігурація: `src/Web/appsettings.json` — `Api:BaseUrl`, а
`src/Api/appsettings.json` — `Cors:WebOrigin`. У `.razor` немає localhost.

Маршрути й HTTP-виклики:

| Сторінка / дія | Маршрут Web | Метод до API | Очікування |
|---|---|---|---|
| Список, пошук, сортування | `/orders` | GET `/api/orders?page=...&search=...&sort=...` | 200 |
| Відкриття редагування | `/orders/{id}` | GET `/api/orders/{id}` | 200 або 404 |
| Створення | `/orders/new` | POST `/api/orders` | 201 або 400 |
| Збереження редагування | `/orders/{id}` | PUT `/api/orders/{id}` | 200, 400, 404 або 409 |
| Видалення з підтвердженням | `/orders` | DELETE `/api/orders/{id}` | 204 або 404 |

Клієнтська валідація: `EditForm`, `DataAnnotationsValidator`,
`IValidatableObject`; серверна: FluentValidation у Api. Серверні
ValidationProblemDetails з `errors` показуються біля відповідних полів.
Для демонстрації 400 можна ввести **однаковий ProductId у двох позиціях**:
це перевіряє API, а не локальна форма. Для 409 відредагувати Confirmed.

Додаткові завдання:
1. DELETE із браузерним `confirm()` і локальним оновленням списку.
2. Пошук і сортування виконуються на API; параметри `search`, `sort`.
3. `src/Contracts` містить спільні транспортні DTO для Api та Web.
   Плюс — єдиний контракт, менше дублювання; мінус — клієнт і сервер
   потрібно узгоджено версіонувати при зміні DTO.
4. `CancellationTokenSource` скасовує попередній GET, коли користувач
   оновлює список або залишає сторінку.

Немає прямого доступу Web до БД. CRUD відображається і в Scalar, і в UI.
Після `dotnet build` виконайте `dotnet test`. Перед комітом перевірте
`git status` і не додавайте файл `data/app.db` до Git.
