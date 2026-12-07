CrossApp-наскрізний проєкт з крос-платформного програмування.

## Предметна область: Склад
- **Сутності:** 
  - `Product` (товар) — найменування, характеристики та облік номенклатури.
  - `StockBatch` (партія) — інформація про конкретну партію товару, дату надходження та термін придатності.
  - `Warehouse` (склад) — адреса та характеристики приміщення зберігання.
  - `Movement` (переміщення) — фіксація внутрішніх та зовнішніх переміщень партій між складами.
- **Призначення:** облік залишків товарів на складах у розрізі партій та відстеження їх переміщень.



## Середовище розробки
.NET SDK: 9.0.100 (x64)
Цільова платформа (TFM):** `net9.0`
RID: `win-x64`
Операційна система: Windows 11 Pro x64 (Build 26200)
Інструменти: Visual Studio Code, Git Bash, Docker Desktop



## Додаткове завдання 1: Порівняння розмірів self-contained публікацій

Було виконано автономну (self-contained) публікацію консольного застосунку під дві різні цільові платформи (RID):

`win-x64`: 75 MB  
  Команда: `dotnet publish src/Cli -c Release -r win-x64 --self-contained true`
`linux-x64`: 77 MB  
  Команда: `dotnet publish src/Cli -c Release -r linux-x64 --self-contained true`


## Додаткове завдання 3: Запуск у Docker-контейнері

Проєкт змонтовано та запущено в офіційному SDK-образі .NET без зміни вихідного коду:
 bash
MSYS_NO_PATHCONV=1 docker run --rm -v "${PWD}:/src" -w /src [mcr.microsoft.com/dotnet/sdk:9.0](https://mcr.microsoft.com/dotnet/sdk:9.0) dotnet run --project src/Cli


## Запуск застосунку
  bash
`dotnet build`
`dotnet run --project src/Cli`




## Лабораторна робота 2: Бібліотека Core та режими публікації

### Структура рішення
- `src/Core` — class library (Multi-targeting: `net8.0`, `net10.0`), містить логіку збору інформації про середовище (`EnvironmentInfo`, `EnvironmentReport`).
- `src/Cli` — консольний застосунок, що взаємодіє з бібліотекою `Core` через `ProjectReference` та відповідає за вивід інформації (текст/JSON).

### Структура каталогу Core
- `Core/Dto/` — record-типи для передачі даних (лабораторна 3).
- `Core/Domain/` — бізнес-моделі предметної області "Склад" (лабораторна 4).
- `Core/Storage/` — сховища та сервіси доступу до даних (лабораторна 5).

### Порівняння режимів публікації

| RID | Режим | Розмір publish | Потрібен runtime | Призначення |
| :--- | :--- | :--- | :--- | :--- |
| **win-x64** | **Self-contained** | 78 МБ | ні | Повна автономність для систем без встановленого .NET. |
| **win-x64** | **Framework-dependent** | 213 КБ | так (.NET 10) | Мінімальний розмір завдяки використанню системного рантайму. |
| **win-x64** | **Single-file** | 71 МБ | ні | Зручність розповсюдження: один монолітний файл `Cli.exe`. |
| **win-x64** | **Single-file + Trimmed** | 13 МБ | ні | Максимальна оптимізація розміру (видалено невикористовуваний BCL). |

### Команди для збірки та запуску
- Запуск CLI: `dotnet run --project src/Cli`
- Публікація Self-contained: `dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained true -o publish/self-contained`
- Публікація Framework-dependent: `dotnet publish src/Cli -c Release -r win-x64 -f net10.0 --self-contained false -o publish/framework-dependent`
- Прямий запуск скомпільованого файлу: `./publish/self-contained/Cli.exe`

### Додаткові завдання lab2
* **Single-file:** прапорець `-p:PublishSingleFile=true` упакував усі залежності та runtime в один файл `Cli.exe` (розмір папки — 71 МБ). Програма успішно запускається автономно.
* **Trimming:** прапорець `-p:PublishTrimmed=true` зменшив розмір з 71 МБ до 13 МБ. Отримано warning `IL2026` (`JsonSerializer.Serialize`). Trimming небезпечний для коду з рефлексією, оскільки IL Linker видаляє типи й методи без явних статичних посилань, що призводить до збоїв у runtime під час динамічного виклику.
* **Multi-targeting та умовна компіляція:** у `src/Core` реалізовано властивість `BuildNote` через препроцесорні директиви `#if NET10_0_OR_GREATER` та `#else`:
  * `net10.0`: виводить `збірка під net10.0` (Runtime: .NET 10.0.12)
  * `net8.0`: виводить `збірка під net8.0` (Runtime: .NET 8.0.16)



  ## Лабораторна робота 4: Доменна модель, інваріанти, інкапсуляція

### Доменні сутності
* **Product** — сутність товару зі складом та операціями зміни балансу (прихід, видача).

### Таблиця інваріантів
| Інваріант / Бізнес-правило | Тип винятку | Метод перевірки |
| :--- | :--- | :--- |
| Ідентифікатор, SKU, назва та одиниця вимірювання не можуть бути порожніми | `ArgumentException` | `Product.Create` |
| Початковий залишок не може бути від'ємним (`< 0`) | `ArgumentOutOfRangeException` | `Product.Create` |
| Кількість приходу товару має бути строго більшою за нуль (`<= 0`) | `ArgumentOutOfRangeException` | `Product.RegisterArrival` |
| Кількість видачі товару має бути строго більшою за нуль (`<= 0`) | `ArgumentOutOfRangeException` | `Product.Issue` |
| Не можна видати товару більше, ніж є на залишку (захист від перевитрати) | `InvalidOperationException` | `Product.Issue` |

### Додаткові завдання (Лабораторна 4)
1. **Зв'язок із тижнем 3:** Реалізовано `ProductMapper.ToDomainEntities`, що конвертує `ImportResult<ProductDto>` у доменні сутності `Product` з перехопленням порушень інваріантів у список помилок.
2. **Інваріант двох сутностей:** Реалізовано перевірку ліміту місткості складу `Warehouse.Capacity` при розміщенні товару `Product`. Логіку винесено за межі сутностей (прообраз сервісу) для дотримання SRP та уникнення жорсткої зв'язаності.
3. **Керування станом через switch expression:** Реалізовано `StockReceipt` з перелічуванням `StockReceiptStatus` (Draft -> Confirmed -> Cancelled) та валідацією допустимих переходів за допомогою tuple switch pattern.




# Лабораторна робота 5: Архітектура Catalog Service та принципи SOLID

Цей проєкт демонструє побудову сервісу каталогу товарів із дотриманням принципів чистої архітектури, патернів проєктування та принципу інверсії залежностей (**DIP** із SOLID).

---

## Архітектура та ключові компоненти

### 1. Абстракція сховища (Interface)
* **`ICatalogStore`** — базовий контракт (Repository), що визначає CRUD-операції над сутностями `Product` (`List`, `GetById`, `Add`, `Update`, `Remove`), абстрагуючи спосіб збереження даних від бізнес-логіки.

### 2. Реалізації сховища (Implementations)
* **`InMemoryCatalogStore`** — збереження каталогу виключно в оперативній пам'яті (на основі внутрішньої колекції). Використовується для швидкого прототипування та модульного тестування.
* **`FileCatalogStore`** — файлове сховище з персистентністю, яке серіалізує та десеріалізує стан каталогу у файл `catalog.json`.
* **`CachingCatalogStore`** — реалізація патерну **Decorator**, що обгортає будь-яку іншу реалізацію `ICatalogStore`. Кешує результати точкових запитів `GetById` у внутрішньому словнику, оптимізуючи повторні звернення.

### 3. Сервісний шар (Service Layer)
* **`CatalogService`** — модуль високого рівня, що містить бізнес-правила (додавання, зміна залишків через `Receive`, валідація існування товару, обробка винятків `InvalidOperationException`).
  * **DIP (Dependency Inversion Principle):** сервіс не залежить від деталей збереження на диску чи в пам'яті, а отримує абстракцію `ICatalogStore` через конструктор (Constructor Injection).
  * **Пошук через делегат `Func`:** реалізовано метод `Find(Func<Product, bool> predicate)`, який дозволяє передавати довільні предикати фільтрації товарів.

### 4. Конфігурація та створення (Composition Root / Factory)
* **`StoreFactory`** — статична фабрика (патерн **Factory**), яка інкапсулює логіку аналізу консольних аргументів (`--file`, `--cached`), підготовку шляхів до файлів та побудову готового дерева об'єктів сховища.

---

## Інструкція запуску та перевірки

Проєкт підтримує запуск у різних конфігураціях за допомогою прапорців CLI:

### 1. Запуск за замовчуванням (InMemory)
```bash
dotnet run --project src/Cli
```

## Лабораторна робота №6: Подійно-орієнтована архітектура та делегати

### 🚀 Основні результати

* **Події та обробники (`Core.Events`):** Додано `CatalogChangedEventArgs` та подію `Changed` у `CatalogService`[cite: 1, 3]. У `src/Cli` реалізовано підписку на логування (консоль/файл) та лічильник подій із замиканням, а також перевірено відписку (`-=`)[cite: 1].
* **Фільтрація та обробка помилок:** Реалізовано метод `FindAll` з фільтрацією через `Func<Product, bool>`, перевірено відсутність подій при помилках (`try/catch`)[cite: 3].

### ⭐️ Додаткові завдання

1. **`INotificationSink` (Ручний DI):** Реалізовано `ConsoleSink` і `FileSink`. На відміну від `event` (підтримує мультивещание та динамічну підписку), Sink фіксує єдиний канал сповіщень при створенні сервісу[cite: 1].
2. **`Action<string>` Callback:** У `CatalogImporter.ImportCsv` додано параметр `Action<string>? onSkippedLine` для передачі діагностики пропущені рядків у викликаючий код.
3. **Аналіз `async void`:** З'ясовано, що `async void` вимагається сигнатурою `EventHandler`, але є небезпечним через неможливість перехоплення винятків (`try/catch` не працює -> Crash), відсутність очікування (Fire-and-Forget) та ризик Race Conditions.

---

### 💻 Запуск

```bash
dotnet build
dotnet run --project src/Cli 
```



# Лабораторна робота №7: Звіти та аналітика через LINQ to Objects

## 📋 Команди для запуску та тестування в CLI

Виконувати з кореневої папки проєкту:

### Основні звіти 
* Звіт Top-5 товарів за кількістю:
  dotnet run --project src/Cli -- report-top

* Звіт по дефіцитних товарах (< 10):
  dotnet run --project src/Cli -- report-low

* Згрупований звіт за одиницями виміру (GroupBy):
  dotnet run --project src/Cli -- report-groups

* Загальні підсумкові агрегати (сума, середнє, максимум):
  dotnet run --project src/Cli -- report-sum

### Додаткові звіти 
* Зведений звіт GroupJoin (Товари × Переміщення):
  dotnet run --project src/Cli -- report-join

* Бенчмарк Stopwatch на 100 000 записів (ToList vs Lazy Execution):
  dotnet run --project src/Cli -- report-bench

### ⚙️ Граничні випадки CLI
* Запуск без параметрів (автоматично спрацьовує report-top):
  dotnet run --project src/Cli

* Ігнорування прапорців конфігурації (наприклад, --file з 5-го тижня):
  dotnet run --project src/Cli -- --file data.csv report-groups

* Виклики з невідомою командою (вивід списку доступних команд):
  dotnet run --project src/Cli -- report-unknown

---

## 💡 Пояснення відкладеного виконання (Deferred Execution)

У коді LINQ-запит:
  var query = source.Where(p => p.Quantity < 10);
не виконується в момент його оголошення, а лише створює дерево виклику. Безпосереднє обчислення відбувається в момент виклику термінальних операторів, таких як Count() або ToList().

Чому два виклики Count() дали різні числа:
1. Перший виклик query.Count() проітерував початкову колекцію source і знайшов 3 дефіцитні товари.
2. Після додавання нового елемента через source.Add(...) другий виклик query.Count() знову заново пройшовся по оновленій колекції source, тому повернув 4.
3. Виклик query.ToList() матеріалізував (зафіксував) результати в окремому масиві в пам'яті, зробивши знімок snapshot незалежним від подальшого очищення source.Clear().

---

## 🚀 Реалізація додаткових завдань

### 1. Зведений звіт через GroupJoin (Товари × Переміщення)
* Реалізовано метод ProductMovementsSummary, який за допомогою GroupJoin об'єднує колекції Product та StockMovement.
* Результат проєктується у DTO MovementSummary із розрахунком сумарного обсягу отриманого товару та кількості проведених операцій.

### 2. Власний метод-розширення TopBy
* Створено метод-розширення:
  public static IEnumerable<T> TopBy<T, TKey>(this IEnumerable<T> source, Func<T, TKey> keySelector, int count)
* Метод використано у двох звітах ReportService: TopByQuantity та TopLowStock.

### 3. Порівняння Fluent Syntax vs Query Syntax
* Звіт report-groups реалізовано у двох варіантах: ByUnit (Method/Fluent Syntax) та ByUnitQuerySyntax (Query Syntax).
* Fluent Syntax: компактний, зручний для простих ланцюжків дій та застосування кастомних методів-розширень.
* Query Syntax: читабельніший при складному групуванні (group ... by ... into ...) та з'єднанні кількох джерел даних.

### 4. Замір продуктивності Stopwatch (100 000 записів)
* Без ToList() усередині ланцюжка: 11 ms (Lazy Execution, обробка потоком без зайвого виділення пам'яті).
* З ToList() усередині ланцюжка: 8 ms.
* Висновок: Викликання ToList() посеред ланцюжка змушує матеріалізувати проміжну колекцію в оперативній пам'яті, що при великих обсягах даних створює додаткове навантаження на Garbage Collector (GC).



## Лабораторна робота №8: Асинхронний імпорт, токени скасування, DomainException та Unit-тестування

### Основні зміни:
1. **DomainException**: Створено власну доменну виняткову ситуацію для обробки помилок валідації та некоректних даних.
2. **Асинхронний імпорт та IAsyncEnumerable**:
   - Реалізовано `JsonCatalogImporter` із підтримкою асинхронного завантаження списку (`LoadAsync`) та потокового читання елементів (`StreamAsync` з атрибутом `[EnumeratorCancellation]`).
   - У `CatalogService` додано методи `ImportAsync` та `ImportStreamAsync` з ідемпотентною перевіркою дублікатів та підняттям подій `Changed`.
3. **Обробка скасування та зв'язані токени**:
   - Інтегровано `CancellationToken` у всі асинхронні ланцюги.
   - Реалізовано обробку `Ctrl+C` через `Console.CancelKeyPress`.
   - Використано `CancellationTokenSource.CreateLinkedTokenSource` для комбінування токена користувача та таймауту.
4. **IProgress<T>**: Додано відстеження прогресу імпорту із виводом стану у CLI.
5. **Тестування (xUnit)**:
   - Створено тестовий проєкт `Core.Tests` із 10 unit-тестами.
   - Покрито ключові інваріанти, події, звіти, скасування, доменні винятки, таймаути та прогрес.

### Покриття коду (Code Coverage):
У результаті виконання команди `dotnet test --collect:"XPlat Code Coverage"` згенеровано звіт `coverage.cobertura.xml`.

**Примітка щодо покриття:**
Основна бізнес-логіка модуля `Core` покрита на понад 90%. Непокритими залишаються виключно захисні гілки конструкторів (перевірки `ArgumentNullException`), файлові реалізації сховища (`FileCatalogStore`), які замінені у тестах на `InMemoryCatalogStore` для забезпечення ізольованості тестів, та стандартні серіалізатори, що є повністю прийнятною практикою модульного тестування.




# CrossApp — Лабораторна робота №9

## 📌 Основні властивості
- Кросплатформність: Відсутність жорстких шляхів. Шляхи будуються відносно AppContext.BaseDirectory через Path.Combine.
- Багаторівнева конфігурація: Підтримка appsettings.json, appsettings.Development.json, user-secrets, env та аргументів CLI.
- Атомарність: FileCatalogStore зберігає JSON через тимчасовий файл (.tmp) та File.Move.

## 🔑 Ключі конфігурації
- EnvironmentName | Джерело: appsettings.json | Env: CROSSAPP_ENVIRONMENT | Опис: Середовище (Development/Production)
- Storage:DataPath | Джерело: appsettings.json | Env: CROSSAPP_DATA_PATH | Опис: Папка даних
- Storage:FileName | Джерело: appsettings.json | Env: CROSSAPP_Storage__FileName | Опис: Назва файлу JSON
- Logging:MinimumLevel | Джерело: appsettings.json | Env: CROSSAPP_Logging__MinimumLevel | Опис: Рівень логування
- Integration:ApiKey | Джерело: user-secrets | Env: CROSSAPP_Integration__ApiKey | Опис: Ключ API (секрет)

## 🔒 Налаштування User Secrets
- Ініціалізація: dotnet user-secrets init --project src/Cli
- Встановлення: dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
- Перевірка: dotnet user-secrets list --project src/Cli

Шлях до secrets.json:
- Windows: %APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json
- Linux/macOS: ~/.microsoft/usersecrets/<UserSecretsId>/secrets.json

## 🚀 Приклади запуску
- Експорт з кореня проєкта:
  dotnet run --project src/Cli -- --export

- Перевірка переносимості з src/Cli:
  cd src/Cli && dotnet run -- --export

- Зміна шляху даних (PowerShell):
  $env:CROSSAPP_DATA_PATH = "C:\Users\Public\data"; dotnet run --project src/Cli -- --export

- Зміна шляху даних (Bash / Git Bash):
  CROSSAPP_DATA_PATH=/tmp/data dotnet run --project src/Cli -- --export

- Запуск тестів:
  dotnet test

- Перевірка створення файлу на диску:
  ls -l src/Cli/bin/Debug/net10.0/data/



## Лабораторна робота №10 — Minimal API (`src/Api`)

### Запуск сервера
API запускається на фіксованому порту **`5080`**:

    dotnet run --project src/Api

* **OpenAPI JSON:** `http://localhost:5080/openapi/v1.json`
* **Scalar UI (інтерактивна документація):** `http://localhost:5080/scalar/v1`

---

### Приклади перевірки через `curl`

1. **Перевірка стану сервісу (`200 OK`):**

    curl -i http://localhost:5080/health

2. **Створення товару (`201 Created` + заголовок `Location`):**

    curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"A-100","name":"Cement M400","unit":"bag","quantity":40}'

3. **Список товарів із пагінацією та пошуком (`200 OK`):**

    curl -i "http://localhost:5080/api/products?page=1&pageSize=20&search=Cement"

4. **Отримання товару за ID (`200 OK` або `404 Not Found`):**

    curl -i http://localhost:5080/api/products/<id>

5. **Фільтр товарів із низьким залишком (`200 OK`):**

    curl -i "http://localhost:5080/api/products/low-stock?threshold=5"

6. **Оновлення товару (`200 OK`):**

    curl -i -X PUT http://localhost:5080/api/products/<id> -H "Content-Type: application/json" -d '{"sku":"A-100","name":"Cement M500","unit":"bag","quantity":25}'

7. **Видалення товару (`204 No Content`):**

    curl -i -X DELETE http://localhost:5080/api/products/<id> f0284558

8. **Перевірка валідації (`400 Bad Request`, RFC 9457 `ValidationProblemDetails`):**

    curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"","name":"X","unit":"","quantity":-1}'

9. **Перевірка бізнес-конфлікту дубліката SKU (`409 Conflict`, `DomainException`):**

    curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" -d '{"sku":"A-100","name":"Cement M400","unit":"bag","quantity":40}'

---

### Збірка та запуск тестів (юніт + інтеграційні `WebApplicationFactory`)

    dotnet build
    dotnet test
    
### Додаткові можливості Web API (Лабораторна №10)

* **Пагінація та пошук:** маршрут `GET /api/products?page=1&pageSize=20&search=...` підтримує фільтрацію за назвою або артикулом (`Sku`) і повертає структуру `{ items, total, page, pageSize }` з валідацією параметрів запиту (`400 Bad Request` при виході за межі допустимих значень).
     curl -i "http://localhost:5080/api/products?page=1&pageSize=2&search=Cement"

* **Валідація через FluentValidation:** правила перевірки `SaveProductRequest` винесені у `SaveProductRequestValidator` та автоматично виконуються через універсальний фільтр `ValidationFilter<T>` (`.AddEndpointFilter(...)`), повертаючи `ValidationProblemDetails` (RFC 9457).
* **Обробка бізнес-конфліктів (`409 Conflict`):** спроба створити або оновити товар із дубльованим `Sku` генерує `DomainException`, який перехоплюється `DomainExceptionHandler` (`IExceptionHandler`) і повертається клієнту у форматі `ProblemDetails` зі статусом `409 Conflict`.
* **Інтеграційне тестування (`tests/Api.Tests`):** реалізовано автоматичні тести на базі `WebApplicationFactory<Program>`, що перевіряють сценарії `POST` (`201 Created` + заголовок `Location`), подальший `GET` (`200 OK`), валідацію (`400 Bad Request`) та конфлікт дублікатів (`409 Conflict`).
dotnet test tests/Api.Tests

#### Запуск інтеграційних тестів
```bash
dotnet test


## База даних і міграції (Лабораторна робота №11)

Для постійного зберігання даних використовується **SQLite** та **Entity Framework Core 10**.

* **Ключ конфігурації підключення:** `ConnectionStrings:AppDb` у файлі `src/Api/appsettings.json` (за замовчуванням `"Data Source=data/app.db"`). Відносний шлях автоматично перетворюється на абсолютний відносно `ContentRootPath` (`src/Api/data/app.db`).

### Основні команди EF Core CLI

* **Створити нову міграцію:**
  ```bash
  dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api
  ```

* **Застосувати міграції та створити/оновити БД:**
  ```bash
  dotnet ef database update --project src/Infrastructure --startup-project src/Api
  ```

* **Переглянути список міграцій:**
  ```bash
  dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
  ```

* **Скинути базу даних (повне очищення і перестворення схеми):**
  ```bash
  dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api
  dotnet ef database update --project src/Infrastructure --startup-project src/Api
  ```
  *(Альтернативно можна видалити файл `src/Api/data/app.db` і виконати `dotnet ef database update` або запустити API у режимі `Development`.)*


  ## Вебклієнт Blazor (`src/Web`, Лабораторна робота №12)

### Архітектура та режим відтворення
* **Режим Blazor:** `Blazor Web App` із глобальним режимом **Interactive Server** (`--interactivity Server --all-interactive`).
* **Де виконується код:** увесь C#-код компонентів (`.razor`) і типізований клієнт `ProductsApiClient` виконуються **на сервері `src/Web`**, а оновлення інтерфейсу (DOM) і події користувача передаються між браузером і сервером `Web` через з'єднання **SignalR**.
* **Ізоляція шарів:** `src/Web` не посилається на `src/Infrastructure` і не має доступу до SQLite — уся робота з даними відбувається по HTTP через `src/Api`.
* **Навіщо налаштовано CORS у `src/Api`:** звернення від `Interactive Server` до `Api` є міжсерверними (`server-to-server`), тому браузерний CORS до них не застосовується. Політика CORS (`Cors:WebOrigin`) додана в `src/Api` для підтримки браузерних клієнтів з іншим origin (наприклад, `Blazor WebAssembly` на порті `5090`).

### Ключі конфігурації
* **`src/Web/appsettings.json`** — `Api:BaseUrl`: `"http://localhost:5080"` (базова адреса бекенду для `ProductsApiClient`).
* **`src/Api/appsettings.json`** — `Cors:WebOrigin`: `"http://localhost:5090"` (дозволений origin вебклієнта).

### Запуск двох процесів
1. **Термінал 1 — запуск `Api` (порт `5080`):**
   ```bash
   dotnet run --project src/Api --urls http://localhost:5080
   ```
2. **Термінал 2 — запуск `Web` (порт `5090`):**
   ```bash
   dotnet run --project src/Web --urls http://localhost:5090
   ```
3. Відкрити у браузері: `http://localhost:5090/products` (Scalar UI бекенду: `http://localhost:5080/scalar`).

### Скріншот інтерфейсу
![Список товарів у Blazor Web](image.png)


## Архітектура та напрямок залежностей

Залежності спрямовані всередину — до доменної моделі (`Core`), яка не залежить від бази даних чи вебфреймворку:

```text
Core           -> нічого з наших проєктів не використовує (домен, інваріанти, інтерфейси)
Contracts      -> нічого з наших проєктів не використовує (спільні DTO для Api та Web)
Infrastructure -> Core (EF Core, AppDbContext, міграції, EfCatalogStore)
Api            -> Core, Infrastructure, Contracts (Minimal API, валідація, DI)
Cli            -> Core, Infrastructure (консольний клієнт)
Web            -> Contracts (Blazor Interactive Server, лише HTTP-контракт Api)
Core.Tests     -> Core (модульні тести домену)
Api.Tests      -> Api, Contracts, Infrastructure (інтеграційні тести)
```

### Команди міграцій EF Core

```bash
dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

## Версіонування API (`/api/v1/...`)

Усі публічні ендпоінти каталогу розміщені під префіксом `/api/v1/products`.

### Політика щодо `v1` після змін контракту

* **Зворотно сумісні зміни** (додавання нових необов'язкових полів у відповідь DTO або нових фільтрів запиту) вносяться в межах поточної версії `v1` без зміни маршруту.
* **Ламаючі зміни контракту** (видалення або перейменування полів, зміна типів даних, зміна обов'язкових параметрів чи семантики кодів відповіді) не вносяться у `v1`. Замість цього створюється нова гілка маршрутів `/api/v2/products`, а `v1` залишається незмінною та працездатною протягом перехідного періоду (deprecation window), щоб існуючі клієнти (`Web`, зовнішні інтеграції) не зламалися.
* Перед виведенням `v1` з експлуатації клієнти отримують попередження (наприклад, через заголовки `Deprecation` / `Sunset` та документацію OpenAPI), і лише після їх міграції на `v2` підтримка `v1` припиняється.