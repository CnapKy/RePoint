# Източници и права за използване

## София

[OpenStreetMap](https://www.openstreetmap.org/copyright) © OpenStreetMap contributors. Файлът [sofia.json](../src/RePoint.Web/sofia.json) е отделен набор под [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). Извадката чрез [Overpass](https://overpass-api.de/) от 29.12.2026 UTC съдържа първите 20 възела за контейнери за стъклени бутилки в част от София. Запазени са ID, координати и положителни тагове за материали. Не са включени редактори. Посочена е дата на справка с източника, без теренна проверка. Номерът е идентификатор на OSM. Материалите са обобщени категории, а конкретните ограничения се проверяват на контейнера.

```overpass
[out:json][timeout:18];node["amenity"="recycling"]["recycling:glass_bottles"="yes"](42.661,23.28,42.71,23.355);out meta 20;
```

След миграциите изпълни от корена `dotnet run --project src/RePoint.Web --no-launch-profile -- --import-sofia` със зададена връзка за правилната база. При обновяване провери извадката и промени датата на извличане в Program.cs. Уникален SourceKey и проверка на границите защитават импорта. Отсъстващите от извадката точки не се изтриват. Не се записват измислени улици, часове или контакти. Външните плочки се зареждат при показване на картата по [правилата на OSM](https://operations.osmfoundation.org/policies/tiles/). За по-голям трафик е нужен подходящ доставчик.

[Столична община](https://www.sofia.bg/bg/otpadaci), [ЕКОПАК](https://www.ecopack.bg/bg/za-grajdani/polezni-pravila-za-razdelno-sybirane), [Екобулпак](https://www.ecobulpack.bg/informacziya-za-grazhdani/) и [порталът за отворени данни](https://data.egov.bg/) са прегледани като възможни източници. Няма потвърден лиценз за конкретен допълнителен набор с координати. Няма копирани регистри, твърдения за партньорства или реална обработка на заявки от тези организации.

## Изображения и компоненти

- [Ecopack Bulgaria bins 20090406 001](https://commons.wikimedia.org/wiki/File:Ecopack_Bulgaria_bins_20090406_001.JPG), Apostoloff, [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Локалните варианти collection-*.webp са преоразмерени и конвертирани под същия лиценз. Илюстративна фотография, без връзка с конкретен пункт.
- Логото repoint.png е запазено. Manrope и Bootstrap Icons имат лицензи в wwwroot/fonts и wwwroot/icons. Leaflet 1.9.4 и Leaflet.markercluster 1.5.3 са локални с лицензи в wwwroot/vendor/leaflet.
- Предишните генерирани recycling-city, battery, glass, metal, paper, plastic и leaves и снимките repoint-cardboard.jpg и separate-collection.jpg с непотвърден произход не се използват в новия интерфейс.
