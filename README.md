# Предметна область: Замовлення

## Назва

**Система управління замовленнями**

## Сутності

1. **Клієнт** — особа, яка оформлює замовлення.
2. **Товар** — товар, який можна придбати.
3. **Замовлення** — оформлена покупка клієнта.
4. **Рядок замовлення** — позиція замовлення, що містить конкретний товар, його кількість та ціну.

## Призначення застосунку

Застосунок призначений для обліку клієнтів, товарів і замовлень, а також для керування складом замовлень та їх окремими позиціями.

## Лабораторна робота 4: доменна модель

- Головна сутність: `Order`; пов'язана сутність: `OrderLine`.
- `Order.Create()` перевіряє непорожні `Id` і `CustomerId`.
- `Order.AddLine()` перевіряє непорожні `ProductId` та `Name`, ціну `>= 0` і кількість `> 0`.
- Додавати позиції можна лише до замовлення у стані `Draft`.
- Підтверджувати порожнє замовлення заборонено.
- `Confirm()` і `Cancel()` викликають `ChangeStatus()` — центральну перевірку переходів.
- Дозволені переходи статусів: `Draft -> Confirmed`, `Draft -> Cancelled`, `Confirmed -> Cancelled`.
- Зворотні переходи або повторне підтвердження заборонені.
- `Order.Lines` — лише для читання (`AsReadOnly`); `Status` має `private set`.
- `ToDto()` зберігає статус і рядки, а `FromDto()` повторно перевіряє дані через `Create`, `AddLine` і `ChangeStatus`.

### Запуск

Із кореня проєкту за наявності .NET 8 SDK:

```bash
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab04
```

Для демонстрації імпорту лабораторної 3 (також із кореня проєкту):

```bash
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- data/sample.csv
```

### Важливо

У вихідному архіві `OrderDto` мав булеве поле `IsConfirmed`. У цій підготовленій
копії воно замінене рядковим полем `Status`, інакше після `ToDto`/`FromDto`
неможливо відновити статус `Cancelled`.


## Лабораторна робота 5: сервісний шар, два сховища, ручний DI

- Інтерфейс `Core.Abstractions.IOrderStore`: `List`, `GetById`, `Add`, `Update`, `Remove`.
- Реалізації: `InMemoryOrderStore` (словник) та `FileOrderStore` (JSON).
- `Core.Services.OrderService` отримує сховище як `IOrderStore` у конструкторі, викликає методи сутності `Order`.
- `Core.SampleData.Orders()` генерує 16 валідних демонстраційних замовлень.
- `src/Cli/Program.cs` — composition root для ручного вибору без DI-контейнера.
- Файлове сховище пише `OrderDto` до `data/orders.json` і читає через `Order.FromDto()`; 16 початкових записів додаються лише тоді, коли файла ще немає.
- Обидва сховища віддають відокремлені копії замовлень: зміни фіксуються викликом `Update()`.

### Запуск (з кореня проєкту)

```powershell
dotnet build src/Cli/Cli.csproj --framework net8.0
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab05
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab05 --file
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab05-extra
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab05-extra --file --cache
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab05 --factory --file
```

Перший запуск без `--file`: 16 → 17 записів, повторний теж 16 → 17.
З `--file`: спочатку 16 → 17, повторно 17 → 18 (якщо JSON-файла ще не було).
Для чистої демонстрації файлу збережіть резервну копію та видаліть **лише** `data/orders.json`.

### Додаткові завдання №5

1. `CachingOrderStore` — декоратор `IOrderStore`, після змін очищує кеш; лічильники `Hits`, `Misses`, `Invalidations`.
2. `OrderService.Search(Func<Order,bool>)` — фільтрація замовлень за довільним предикатом.
3. `Cli.StoreFactory.Create(args, path)` — альтернативний спосіб винесення створення сховища із `Program.cs`.

### Попередні лабораторні

Збережені запуски `--lab04` (ЛР4) та звичайний імпорт CSV/JSON (ЛР3).
Перевірте зміни, зробіть коміт `lab05`; файл `data/orders.json` ігнорується Git.

Технічне очищення для вимоги ЛР5: у `Core/Import/ProductJsonImporter.cs` прибрано зайвий `Console.WriteLine(items)`; сам алгоритм імпорту залишено без змін.


## Лабораторна робота 6: події, делегати та лямбда-вирази

- `Core.Events.OrderChangeKind` має `OrderCreated`, `LineAdded`, `OrderConfirmed`, `OrderCancelled`, `OrderRemoved`.
- `OrderChangedEventArgs` містить `OrderId`, `Kind`, `LinesCount`, `Total`, `At`.
- `OrderService.Changed` має тип `EventHandler<OrderChangedEventArgs>`; `OnChanged` викликається **лише після** успішної зміни стану та `_store.Update`/`Add`/`Remove`.
- Два підписники в Cli: локальна функція `OnOrderChanged` (консоль та `logs/app.log`) і лямбда-лічильник із замиканням.
- Відписка `-= OnOrderChanged` зупиняє запис у журнал, але не заважає лямбді продовжувати підрахунок подій.
- Невдала операція (спроба змінити підтверджене замовлення) генерує виняток, а подію НЕ створює.
- `FindAll(Func<Order,bool>)` дозволяє повертати значення за предикатом; метод `Search` попередньої лабораторної збережено як псевдонім.
- Журнал подій створюється консольним клієнтом за шляхом `logs/app.log`; **демонстраційний режим очищує журнал на початку кожного запуску**.

### Додаткові завдання №6

1. `Core.Abstractions.INotificationSink` + `Cli.Notifications.ConsoleSink` / `FileSink` демонструють пряме сповіщення через DI. `OrderService` приймає необов'язковий `INotificationSink` через конструктор. Для FileSink використовується `logs/notifications.log`.
2. `ProductCsvImporter.Load(path, Action<string>? onSkipped = null)` викликає делегат на кожному пропущеному рядку та зберігає перелік помилок у `ImportResult`. Старі виклики з одним аргументом залишаються сумісними.
3. `async void` небезпечний для обробників подій: винятки після `await` складно керовано перехоплювати, а викликаючий код не може дочекатися завершення; у цій роботі використовуються синхронні обробники.

### Запуск із кореня CrossApp

```powershell
dotnet build src/Cli/Cli.csproj --framework net8.0
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab06
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab06-extra
```

Файли ЛР1-ЛР5 та їхні режими запуску збережені. У `Core` немає викликів консолі або записів лог-журналу. Після перевірки рекомендується `git add .`, `git commit -m "lab06"`.

## Лабораторна №7 — звіти через LINQ to Objects

`Core/Reports/ReportService.cs` приймає `IEnumerable<Order>` і повертає матеріалізовані DTO (або record з агрегатами). Логіка звітів у Core, форматування і switch команд у `Cli/ReportCommands.cs`. `OrderService`, доменна модель, імпортери, події та попередні режими збережені. У SampleData залишено 16 замовлень із динамічними ID; тепер є три статуси (9 Draft, 4 Confirmed, 3 Cancelled). Суми включають усі статуси, це звіт про вартість замовлень, а не виручка.

```powershell
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-top
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-expensive
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-groups
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-sum
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-top-orders
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-deferred
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- report-empty
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab07
dotnet run --project src/Cli/Cli.csproj --framework net8.0 -- --lab07-extra
```

`report-low` — сумісна назва з методички, у домені замовлень виконує `report-expensive` (Total > 500). `--lab07` запускає всі основні звіти, `--lab07-extra` або `report-extra` — усі додаткові. `--file` можна додавати до будь-якої підкоманди: використовується `data/orders.json`; якщо файл уже існує, показники залежать від збережених даних. Прапорці не вважаються назвою звіту. Без них використовуються початкові 16 замовлень. Звіт не змінює замовлення в сховищі (файлове сховище створює початковий JSON, якщо його ще немає). Для net10.0 замініть `--framework net8.0` на `--framework net10.0`.

### Запити

- `ExpensiveOrders`: Where, OrderByDescending, ThenBy, Select.
- `TopCustomers`: GroupBy, Select, Sum, Count, TopBy (OrderByDescending, ThenBy, Take). Другий ключ — стабільний CustomerId, тому динамічні ID замовлень не впливають на порядок топу клієнтів.
- `ByStatus`: GroupBy, сортування, Select, Sum, Count.
- `Totals`: Count, Sum, Average, Max; порожня послідовність повертає чотири нулі.
- `TopOrders`: TopBy, Select; другий ключ — Order.Id.

### Відкладене виконання

`Where` і `Select` у `DeferredDemo` описують запит над одним локальним списком, але не матеріалізують його. Перший `Count()` запускає обчислення (8), після додавання замовлення із сумою 501 повторний `Count()` бачить 9. `ToList()` матеріалізує DTO; після `Clear()` локального джерела в знімку залишається 9, а повторне виконання запиту дає 0. Початкове сховище не змінюється.

### Додаткові завдання

1. `ByCustomer` використовує GroupJoin за CustomerDto.Id = Order.CustomerId і повертає DTO. `CLIENT-007` має 0 замовлень, але залишається у звіті. Це зведення для клієнтів із переданого довідника, тож замовлення з невідомим довіднику CustomerId (наприклад у старому файловому режимі) не входять до нього.
2. `ReportExtensions.TopBy<T,TKey>` приймає ключ, додатковий ключ і N; використовується в `TopCustomers` та `TopOrders`.
3. `ByStatusQuery` використовує `from/group/into/let/orderby/select` з такими ж ключами, як `ByStatus`. Query syntax зручний для групування та проміжного `let`; method syntax — для послідовного ланцюжка і явного задання компаратора. Демонстрація перевіряє `SequenceEqual` результатів.
4. `ReportBenchmark.Measure` вимірює Stopwatch фільтрацію, сортування та проєкцію 100 000 замовлень з і без проміжного ToList після Where. Кінцева матеріалізація є в обох варіантах. Генерація джерела, прогрів та порівняння не входять у таймер. 5 повторів із чергуванням порядку, медіана мілісекунд, перевірка однакових DTO; очікувана кількість рядків 59 900. Час залежить від комп'ютера і GC, наперед не задається.

Після локальної збірки та перевірки створіть коміт `lab07`. Не додавайте до репозиторію старі збірки або службові файли.
