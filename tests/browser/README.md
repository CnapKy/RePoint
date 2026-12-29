# Локална проверка с Chromium и SQL Server

Използвай само отделна локална инстанция. Скриптовете очакват чиста база RePointProductQA с миграциите, двата демо пункта и еднократен импорт на 20 точки. За Windows са нужни SQL Server LocalDB, sqlcmd, SDK 10, доверен сертификат за localhost, Node.js 22 и npm. Тестовете не изтриват данни. flow.cjs регистрира случайни профили в example.test, дава администраторска роля чрез sqlcmd само на новия тестов администратор, сменя оператора на демо пункт 1 и записва сценарии. Паролата се генерира в паметта. Не използвай профили на реални хора и не публикувай тестовата инстанция.

В първи PowerShell от корена на проекта изпълни следното, след като си проверил името на базата.

```powershell
$env:ConnectionStrings__RePointDb = 'Server=(localdb)\MSSQLLocalDB;Database=RePointProductQA;Integrated Security=true;TrustServerCertificate=true'
$env:PublicOrigin = 'https://localhost:7266'
dotnet tool restore
dotnet ef database update --project src/RePoint.Data --startup-project src/RePoint.Web --configuration Release
dotnet run -c Release --project src/RePoint.Web --no-launch-profile -- --import-sofia
dotnet run -c Release --project src/RePoint.Web --no-launch-profile -- --urls https://localhost:7266
```

Във втори PowerShell от корена изпълни командите поотделно. При липса на мрежа външните картни плочки може да са недостъпни.

```powershell
Set-Location tests/browser
npm ci --ignore-scripts
npx playwright-core install chromium --only-shell
$env:REPOINT_ISOLATED_QA = 'RePointProductQA'
node map.cjs 7266
node scan.cjs 7266
node flow.cjs 7266
node lighthouse.mjs 7266
```

map.cjs проверява търсене, филтри, карта, симулирана позиция, отказ, грешки и помощник. scan.cjs и flow.cjs измерват хоризонтално преливане на десет ширини и изпълняват axe-core на настолна ширина. flow.cjs проверява също правата и реалните записи в SQL Server. lighthouse.mjs измерва началната страница, като стартира отделен браузър с локален порт 9338 и записва игнориран lighthouse.local.json. Не споделяй този файл. Сертификатните изключения са само в локалния инструмент. GitHub Actions изпълнява .NET тестовете. Тези браузърни сценарии са отделни.
