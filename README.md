# RePoint

**Тема на дипломната работа** — „Платформа за координация на разделно събиране и предаване на отпадъци“

**Втора контролна проверка** — 18.12.2026 г.

**Окончателно предаване** — 19.04.2027 г.

RePoint е монолитно уеб приложение с ASP.NET Core MVC, Razor, C#, .NET 10, ASP.NET Core Identity и EF Core Code First за Microsoft SQL Server.

## Архитектура

| Слой | Проект | Отговорност |
| --- | --- | --- |
| Presentation Layer | [RePoint.Web](src/RePoint.Web/) | MVC контролери, Razor, вход и сесия, валидация на формите и визуализация. |
| Service Layer | [RePoint.Services](src/RePoint.Services/) | Каталог, правила за количества, подаване и история на заявки, регистрация и профил. |
| Data Layer | [RePoint.Data](src/RePoint.Data/) | EF Core, модели на данните, миграции, заявки и транзакции към SQL Server, Identity stores. |

Проектите се изграждат и стартират като едно приложение. При подаване на заявка `RequestsController` предава въведените данни и идентификатора на текущия потребител на `HandoverService`. Услугата проверява количеството чрез `IHandoverPolicy`. `HandoverRepository` проверява приеманите материали и записва заявката в една транзакция. Контролерът показва резултата.

`HandoverRepository` реализира шаблона **Repository**. Интерфейсът му предоставя конкретните операции за заявки и позволява бизнес правилата и страницирането да се тестват отделно от SQL Server. [Диаграма](docs/architecture.mmd) · [Тестове](tests/RePoint.Tests/)

## Етап 2

Работещата версия позволява на потребител да се регистрира, да влезе, да намери демонстрационен пункт и да подаде заявка за предаване. Новите акаунти получават роля `User`. От „Профил“ потребителят може да промени името си за показване.

Каталогът показва приеманите материали на всеки пункт и предлага филтри по град и материал. От подробностите за пункт формата се отваря с избран пункт и показва само материалите, които той приема. Сървърът проверява комбинацията пункт–материал и количеството. След запис заявката се вижда в „Моите заявки“ със статус „Подадена“ и приблизително количество. Количество може да се въведе с десетична запетая или точка. Списъкът е достъпен само след вход и показва заявките на текущия акаунт по 12 на страница, с местен час за София.

![Начална страница на RePoint](docs/screenshots/etap-2-home.png)

### Демонстрация

1. Отвори „Пунктове“, избери София и „Хартия и картон“ и отвори „Демо пункт – Център“.
2. Натисни „Създай заявка“. Влез или създай акаунт. Приложението ще те върне към формата за избрания пункт.
3. Избери материал, въведи примерно тегло от 12,345 кг и натисни „Изпрати заявка“. Провери записа в „Моите заявки“.
4. Излез и влез отново, за да покажеш запазения запис. С друг акаунт се виждат само неговите заявки.

`InitialCreate` създава 5 материала, 2 фиктивни пункта, 4 комбинации пункт–материал и 4 Identity роли. Ролите „Оператор“, „Организатор“ и „Администратор“ са дефинирани в базата.

## Бъдещи планове

Планираният ред след Етап 2 следва основния процес от заявката до потвърденото предаване и отчета.

1. **Операторско потвърждение.** Операторът обработва заявки за поверените му пунктове, въвежда действителното тегло и записва едно потвърждение на заявка.
2. **Екрани и права за управление.** Организаторът управлява кампании. Администраторът управлява пунктове, материали, потребители и роли. Правата се проверяват на сървъра.
3. **Отчети, сигнали и известия.** Отчетите обобщават действително потвърдените количества. Потребителите могат да подават сигнали за пунктове и да получават известия за промяна на статуса на заявките си.
4. **Търсене и карта.** Към филтрите по град и материал се добавят карта, търсене по местоположение и филтър по работно време.
5. **Финални проверки и публикуване.** Интеграционни тестове за заявките, потвържденията, правата и отчетите, проверки на сигурността и тестове на различни устройства и браузъри. Финалната цел е минимум 65% автоматично измерено покритие на изпълнимите редове в бизнес логиката, CI/CD за публикуването и публичен URL с демонстрационни акаунти за ролите.

Виж [проследимостта на индивидуалното задание](docs/requirements-traceability.md) и [проверките на Етап 2](E2_VERIFICATION.md).

## Локално стартиране

Необходими са актуален [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [Git](https://git-scm.com/install/windows) и Microsoft SQL Server. Следващите команди се изпълняват в PowerShell от корена на проекта.

### SQL Server Express LocalDB под Windows

Инсталирай LocalDB чрез SQL Server Express, ако липсва. При тази конфигурация се използва Windows автентикация.

```powershell
sqllocaldb start MSSQLLocalDB
dotnet user-secrets set 'ConnectionStrings:RePointDb' 'Server=(localdb)\MSSQLLocalDB;Database=RePointDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project src/RePoint.Web
```

### SQL Server 2022 в Docker

Инсталирай [Docker Desktop с WSL 2](https://docs.docker.com/desktop/setup/install/windows-install/) и го стартирай. Копирай `.env.example` в `.env` и задай собствена силна парола в `.env`. Портът е достъпен само на локалния интерфейс.

```powershell
Copy-Item .env.example .env
# Редактирай .env преди стартиране.
docker compose up -d
docker compose logs sqlserver
```

Изчакай съобщението, че SQL Server приема връзки. Въведи същата парола от `.env` в скритото поле на следващата команда. PowerShell подава връзката към User Secrets през стандартния вход, а `.env` е игнориран от Git.

```powershell
$sqlPassword = Read-Host 'Локална SQL парола' -MaskInput
$sqlConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
$sqlConnection.ConnectionString = 'Server=localhost,14333;Database=RePointDb;User Id=sa;Encrypt=True;TrustServerCertificate=True'
$sqlConnection['Password'] = $sqlPassword
@{ 'ConnectionStrings:RePointDb' = $sqlConnection.ConnectionString } |
    ConvertTo-Json -Compress | dotnet user-secrets set --project src/RePoint.Web
Remove-Variable sqlPassword,sqlConnection
```

### Компилация и миграция

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool restore
dotnet restore RePoint.slnx
dotnet build RePoint.slnx -c Release --no-restore
dotnet ef database update --project src/RePoint.Data --startup-project src/RePoint.Web --configuration Release --no-build
dotnet dev-certs https --trust
dotnet run --project src/RePoint.Web -c Release --no-build --no-launch-profile --urls https://localhost:7246
```

Отвори [локалното приложение](https://localhost:7246). Миграцията е в `src/RePoint.Data/Migrations/`. За проверка на таблиците и началните данни използвай [SQL инструкциите](db/README.md).

## Тестове и документация

```powershell
dotnet test RePoint.slnx -c Release --no-build --logger trx --collect:"XPlat Code Coverage" --results-directory TestResults
```

GitHub Actions изпълнява restore, Release build и unit тестове и съхранява TRX и Cobertura. Отчетите описват проверките за [Етап 2](E2_VERIFICATION.md) и [Етап 1](E1_VERIFICATION.md). [GitHub Actions](https://github.com/CnapKy/RePoint/actions)

Материалите за предаване са описани в [Етап 2](docs/predavane-etap2.md). Публичното хранилище е [CnapKy/RePoint](https://github.com/CnapKy/RePoint).
