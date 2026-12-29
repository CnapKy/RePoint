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

## Основен процес от Етап 2

Работещата версия позволява на потребител да се регистрира, да влезе, да намери демонстрационен пункт и да подаде заявка за предаване. Новите акаунти получават роля `User`. От „Профил“ потребителят може да промени името си за показване.

Търсенето по град и материал е достъпно на началната страница и в „Пунктове“. Всяка карта на материал показва колко активни пункта го приемат. При избор на пункт от резултатите или от подробностите му формата запазва съвместимия материал и след вход.

Преди изпращане потребителят вижда [преглед на заявката](docs/screenshots/request-preview.png). Може да въведе тегло с точка или запетая. Без JavaScript бутонът „Зареди материалите“ обновява списъка за избрания пункт и запазва въведеното тегло. Сървърът проверява дали пунктът приема материала и дали теглото е допустимо.

В „Моите заявки“ се показват само записите на текущия акаунт, по 12 на страница, с местен час за София. Статусът „Подадена“ означава, че посоченото количество все още е приблизително.

![Начална страница на RePoint](docs/screenshots/repoint-home.png)

[Мобилен изглед](docs/screenshots/repoint-mobile.png) · [Фотография и лицензи](docs/sources.md)

При празен резултат за конкретен град бутонът „Търси само по материал“ запазва избрания материал, ако има активен пункт за него другаде. Ако никой пункт не приема материала, това се вижда още в списъка за избор.

От „Моите заявки“ можеш да избереш „Нова заявка по образец“ за активен пункт. Формата проверява отново приеманите материали и оставя теглото празно. Нов запис се създава само при изпращане.

### Демонстрация

1. На началната страница въведи София, избери „Хартия и картон“ и натисни „Търси“.
2. В резултата „Демо пункт – Център“ натисни „Създай заявка“. Влез или създай акаунт. Провери дали пунктът и материалът са избрани.
3. Въведи 12,345 кг, прегледай данните и натисни „Изпрати заявка“. Провери статуса и теглото в „Моите заявки“.
4. Излез и влез отново, за да покажеш запазения запис. С друг акаунт се виждат само неговите заявки.

`InitialCreate` създава 5 материала, 2 фиктивни пункта, 4 комбинации пункт–материал и 4 Identity роли. Ролите „Оператор“, „Организатор“ и „Администратор“ са дефинирани в базата.

## След Етап 2

- **Карта и търсене.** Leaflet показва локациите с координати. Търсенето разбира град, име, адрес, материал и част от предметите в помощника. Избери няколко материала, текущо работно време или само пунктове със заявки. При разрешение за позиция разстоянията са по права линия. При липса на карта използвай списъка.
- **Лично табло.** От иконата за известия или от „Профил“ отвори статистиката по месец и материал, любимите пунктове, кампаниите и личния CSV. Само потвърдените предавания участват в сумите. Можеш да отмениш своя подадена заявка.
- **Оператор.** След назначаване към пункт вижда до 50 чакащи заявки на други потребители. Потвърждава еднократно измереното количество. Повторно изпращане със същия идентификатор не създава втора заявка.
- **Организатор.** Публикува събитие с пункт и местни часове за София. Участниците могат да се запишат, отпишат и изтеглят iCalendar файл. В проекта няма предварително обявени партньорски събития.
- **Администратор.** Управлява пунктове, материали и помощника, дава и отнема роли Operator и Organizer, обработва сигнали, избира отчетен период и вижда последните действия. Правото Administrator се предоставя отделно от отговорника за инсталацията. Няма предварително зададени пароли.

Преди промяна на съществуваща база направи резервно копие и провери миграциите на отделна инстанция. След InitialCreate се прилагат CommunityWorkflow и DisposalGuide. Последната добавя осем правила. По избор импортирай [извадката за София](docs/sources.md). Тя добавя 20 информационни локации от OpenStreetMap. Само двата демонстрационни пункта в началните данни приемат заявки.

## Бъдещи планове

Приоритети са проверката на адресите и условията с оператори, потвърждаване на имейл и възстановяване на достъп, история на административните промени, разширени филтри и работа с големи каталози. Преди публично пускане остават преглед на личните данни и сигурността, тестове на реални устройства, избор на хостинг, CD, резервни копия и проверени демонстрационни профили. Виж [актуалния контролен списък](REQUIREMENTS_CHECKLIST.md).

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
# По избор за информационните локации
dotnet run --project src/RePoint.Web -c Release --no-build --no-launch-profile -- --import-sofia
dotnet dev-certs https --trust
dotnet run --project src/RePoint.Web -c Release --no-build --no-launch-profile --urls https://localhost:7246
```

Отвори [локалното приложение](https://localhost:7246). Миграциите са в `src/RePoint.Data/Migrations/`. За проверка на таблиците и началните данни използвай [SQL инструкциите](db/README.md).

## Тестове и документация

```powershell
dotnet test RePoint.slnx -c Release --no-build --logger trx --collect:"XPlat Code Coverage" --results-directory TestResults
```

GitHub Actions изпълнява restore, Release build и unit тестове, съхранява TRX и Cobertura и показва покритието на `RePoint.Services` в обобщението на проверката. Отчетите описват проверките за [Етап 2](E2_VERIFICATION.md) и [Етап 1](E1_VERIFICATION.md). [GitHub Actions](https://github.com/CnapKy/RePoint/actions)

Интерфейсът зарежда локално [Manrope](src/RePoint.Web/wwwroot/fonts/Manrope-LICENSE.txt) и [Bootstrap Icons](src/RePoint.Web/wwwroot/icons/Bootstrap-Icons-LICENSE.txt). Новата снимка е от Apostoloff под CC BY-SA 3.0. [Данни, библиотеки и лицензи](docs/sources.md).

Последната локална проверка включва 61 преминали .NET теста и 196 от 238 изпълними реда в RePoint.Services (82,35%). [Браузърните проверки](tests/browser/README.md) използват отделна тестова база. При публична инсталация задай PublicOrigin като доверен HTTPS адрес без път за sitemap.xml. Без него robots.txt изключва индексирането.

Материалите за предаване са описани в [Етап 2](docs/predavane-etap2.md). Публичното хранилище е [CnapKy/RePoint](https://github.com/CnapKy/RePoint).
