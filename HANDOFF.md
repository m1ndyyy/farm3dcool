# HANDOFF.md — передача проекта Farm3D Low-Poly

Обновлено: 03.12.2026.  
Состояние: **Stage 5 завершён; исправлены сцепка, коллизии, анимация фермера, колёса и UI. Следующий этап — Stage 6 (сезоны, погода, звук).**  
Проект: `C:\kawwi\farm3dclod`, Unity `6000.6.10f1`, Built-in, Linear, Old Input.

---

## 1. Что уже сделано

| Этап | Итог |
|---|---|
| 0 | Исследование, `MECHANICS.md`, `ARCHITECTURE.md`, `ASSETS.md`, `ASSETS_PLAN.md` |
| 1 | Каркас Unity, `Main` + `Bootstrap`, земля, игрок, ортокамера, HUD, TMP-кириллица |
| 2 | 4 поля, 5 культур, ручные инструменты, рост, груз, рынок, продажа, полный цикл |
| 3 | Low-poly дом/амбар/силос, Farmer с Idle/Walk/Run, клампы культур, процедурная природа, 119 коллайдеров |
| 4 | Трактор, комбайн, прицеп, плуг/сеялка/разбрасыватель, топливо, износ, сервис, выгрузка, продажа с прицепа |
| 5 | Магазин техники, рынок с историей/прогнозом, календарь, помощь, карта, 3 слота + автосейв |

Ключевые цифры Stage 5: 6 машин в `machines.json`; покупка плуга в смоуке `owned=1->2`, деньги `17 696`; сохранение содержит 3 единицы техники; панели и рынок проходят; Stage 4-цикл (`vPlowed=28`, `vSown=28`, `vHarvest=370`, `trailer=370`, `vSale=335`) и Stage 2-цикл (150 клеток, 3 097 л, +2 818 руб.) не сломаны.

---

## 2. Что именно добавлено на Stage 5

### Код

| Файл | Назначение |
|---|---|
| `Scripts/Core/SaveData.cs` | DTO JSON-сохранения версии 1 |
| `Scripts/Core/SaveSystem.cs` | Слоты 0–3, атомарная запись `.tmp`, `.bak`, чтение с восстановлением, `RootOverride` |
| `Scripts/Core/SaveManager.cs` | Автосейв по дню/выходу/покупке, быстрые `F5`/`F9`, тосты |
| `Scripts/Economy/MachineCatalog.cs`, `MachineDefinition.cs` | Загрузка каталога из `Resources/Data/machines.json` |
| `Scripts/Economy/ShopSystem.cs` | Покупка, проверка денег, количество единиц |
| `Scripts/Economy/ShopPoint.cs` | Прилавок магазина у двора `(10, 0, -88)`, `F` — открыть |
| `Scripts/UI/GamePanels.cs` | Магазин, рынок, календарь, помощь, карта, сохранения |
| `Scripts/UI/UIManager.cs` | `Panels`, `IsModalOpen`, UI-слой 5 |
| `Scripts/Editor/Stage5Snapshot.cs` | Batch-скриншоты панелей |
| `Resources/Data/machines.json` | 6 машин: цена, модель, топливо, ширина, описание |

Дополнительно изменены: `Wallet.Restore`, `CargoHold.Capture/Restore`, `MarketSystem` (история, тренд, прогноз, capture/restore), `FieldGrid.CaptureCells/RestoreCells`, `FieldManager.Capture/Restore/RefreshVisuals`, `CameraRig.Zoom/Restore`, `VehicleController.RestoreState`, `FieldInteraction.SetSelectedCropIndex`, `GameClock.MonthTitleFor/Capture/Restore`, `VehicleManager` (парк, покупка, сохранение), `SellPoint` (несколько прицепов), `Game.Load`, `HUD`, блокировка ввода при модальных панелях.

### Сохранения

- JSON версии **1** в `Application.persistentDataPath/saves`.
- Слот **0** — `autosave.json`, слоты **1–3** — `slot1.json` … `slot3.json`.
- Запись атомарная: `.tmp` → замена; предыдущий файл остаётся `.bak`. Если основной файл битый, `Read` пробует `.bak`.
- Автосейв: смена дня, выход из игры, покупка в магазине.
- Ручное сохранение/загрузка/удаление — панель `F3`/`Esc`. `F5`/`F9` — быстрое сохранение/загрузка выбранного слота (по умолчанию 1).
- Сохраняются: часы/скорость времени, деньги, рынок, 4 поля, груз игрока, парк техники (позиции, топливо, износ, орудие, груз прицепов), игрок, камера, выбранная культура.
- Открытая панель ставит время на паузу; `SaveSystem.Capture` пишет `TimeScale = 1`, чтобы загрузка не осталась на паузе.
- Смоук и `Stage5Snapshot` пишут только во временную папку через `SaveSystem.RootOverride` и удаляют её.

### Магазин

| Машина | Цена, руб. | На старте |
|---|---:|---|
| Трактор | 42 000 | да |
| Комбайн | 145 000 | да |
| Прицеп | 18 000 | да |
| Плуг | 9 000 | да |
| Сеялка | 16 000 | да |
| Разбрасыватель | 12 000 | да |

- Стартовый парк бесплатный; покупка добавляет ещё одну рабочую единицу, а не заменяет существующую.
- Открытие: `F` у прилавка или `B` в любой момент.
- В панели: название, описание, цена, количество в хозяйстве, кнопка «Купить» / «Нет денег».
- После покупки — тост и автосейв.
- Прилавок собран из примитивов, отдельной FBX-модели нет.

### Панели и управление

- Панели — отдельный `Canvas` с `sortingOrder = 100`; при открытии HUD скрывается, время останавливается, ввод игрока/камеры/техники/инструментов/точек блокируется. `Esc` закрывает.
- `B` — магазин, `J` — рынок, `K` — календарь, `M` — карта, `F1` — помощь, `F3`/`Esc` — сохранения, `F5`/`F9` — быстрые сейв/лоад.
- `H` остаётся сервисом техники. Помощь на `F1` — осознанное отклонение от `ARCHITECTURE.md` (там был `H`); это зафиксировано в документации.
- Рынок: база, текущая цена за 1 000 л, тренд, история из 8 значений, прогноз; дрейф раз в день ±3 %, множитель 0.80–1.25.
- Календарь: 12 месяцев, сезоны, множитель роста, окна сева/уборки; окна пока информационные.
- Карта: схема полей A–D, двор, продажа, магазин, игрок и техника; только маркеры и легенда, без подписей, чтобы не перекрывать схему.

### Скриншоты

`Screenshots/stage5.png` (магазин), `stage5_market.png`, `stage5_saves.png`, `stage5_map.png` — сняты `Stage5Snapshot` без Play. Дополнительно `stage5_hud.png` и `stage5_drive.png` показывают новый HUD и спидометр.

### Правки 03.12.2026

| Файл | Что изменено |
|---|---|
| `Scripts/Vehicles/VehicleManager.cs` | Одна задняя точка сцепки: `G` сцепляет ближайшее свободное орудие/прицеп или отцепляет текущее; `R` в технике убран. Свободные орудия и прицепы стоят во дворе и имеют `BoxCollider`. |
| `Scripts/Vehicles/VehicleWheelVisual.cs` | Новый рантайм-риг колёс: пивоты по шинам/ступицам трактора; разделение шинного сабмеша комбайна и прицепа на 4 колеса. Вращение от `SpeedMps`, поворот передних от `SteerInput`. |
| `Scripts/Vehicles/VehicleController.cs` | `BoxCast` по всем слоям, игнорирует только коллайдеры внутри самой машины; при выходе водителя скорость и руль обнуляются. |
| `Scripts/Editor/FarmerControllerBuilder.cs`, `ModelImportPostprocessor.cs` | Idle/Walk/Run зациклены в импортёре; контроллер пересобирается, если клипы не loop. |
| `Scripts/Core/FarmsteadBuilder.cs` | Коллайдеры на каждом столбе и каждой перекладине забора. |
| `Scripts/UI/UITheme.cs`, `HUD.cs`, `GamePanels.cs` | Тёплая кремово-зелёная тема, новые карточки/кнопки/вкладки, стрелочный спидометр с цифрой и полосой скорости. |
| `Scripts/Editor/MainSceneBuilder.cs` | Смоук проверяет стартовое состояние сцепки, `G`, коллайдеры, 4 колеса и зацикленные клипы фермера. |

Проверки: `FARM3D_BUILD_OK`, `FARM3D_SMOKE_OK`, в строке смоука `farmer=True`, `vehicles=True`, `hitch=True`, `gHitch=True`, `wheels=True`.

---

## 3. Последние проверки

### Сборка сцены

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath "C:\kawwi\farm3dclod" `
  -executeMethod Farm3D.Editor.MainSceneBuilder.BuildForBatch `
  -logFile "C:\kawwi\farm3dclod\build_log.txt"
```

Результат: exit 0, `FARM3D_BUILD_OK`, **0** строк `error CS`.

### Смоук-тест

```powershell
$cli = "C:\Users\mary\AppData\Local\Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache\Local\Unity\bin\unity.exe"
& $cli run "C:\kawwi\farm3dclod" -- `
  -executeMethod Farm3D.Editor.MainSceneBuilder.SmokeTest `
  -logFile "C:\kawwi\farm3dclod\smoke_log.txt"
```

Результат: `FARM3D_SMOKE_OK`. Ключевые поля:

```
shop=True owned=1->2 panels=True saves=True autosave=True market=True
saveVehicles=3 savedMoney=17696 savedPlowed=0
vPlowed=28 vSown=28 vHarvest=370 trailer=370 vSale=335
hitch=True gHitch=True wheels=True service=True trailerSale=True
farmer=True vehicles=True vehicleCycle=True
plowed=150 sown=150 fert=300 harvested=150
money=17696 earned=2818 liters=3097 target=-1 vSync=0
```

Смоук также проверяет мутацию поля после записи слота и восстановление исходного количества вспаханных клеток при загрузке.

### Скриншоты

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath "C:\kawwi\farm3dclod" `
  -executeMethod Farm3D.Editor.Stage5Snapshot.Capture `
  -logFile "C:\kawwi\farm3dclod\snapshot_log.txt"
```

Результат: `FARM3D_STAGE5_SNAPSHOT_OK`; четыре PNG в `Screenshots/`.

Важно: PowerShell может показывать кириллицу «кракозябрами»; лог в UTF-8, читать так:

```powershell
[IO.File]::ReadAllText("C:\kawwi\farm3dclod\smoke_log.txt", [Text.Encoding]::UTF8)
```

BOM для `.cs` (обязательно, иначе кириллица ломается):

```powershell
$root = "C:\kawwi\farm3dclod\Assets\Scripts"
$utf8Bom = New-Object System.Text.UTF8Encoding($true)
Get-ChildItem -Path $root -Recurse -Filter *.cs | ForEach-Object {
  $text = [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8)
  [IO.File]::WriteAllText($_.FullName, $text, $utf8Bom)
}
```

---

## 4. Что осталось по ТЗ

| Этап | Содержание |
|---|---|
| 6 | Сезоны, погода, звук, снег/дождь, смена цвета листвы |
| 7 | Животные: коровы, куры, продукция, загоны |
| 8 | Контракты, производство, оптимизация, финальный билд |

Правило работы: **один этап за раз**, затем короткий отчёт и остановка до команды «дальше».

---

## 5. Конкретные задачи для следующей нейросети

### Задача A — Stage 6, сезоны, погода и звук (приоритет)

1. Добавить состояние погоды (ясно/облачно/дождь/снег) с сезонными вероятностями и ветром; визуал — частицы, туман, цвет солнца/неба, без тяжёлых постэффектов.
2. Связать сезоны с цветом листвы, травы и поля; снежный покров зимой; мягкие переходы, чтобы не ломать low-poly стиль.
3. Добавить звук: эмбиент, двигатель трактора/комбайна, работа орудий, продажа/покупка; только CC0/CC-BY, без скачанных `.exe`.
4. Расширить `SaveData` до версии 2 (погода/сезон/звук), сохранив чтение версии 1; обновить смоук.
5. Обновить бейдж HUD на `STAGE 6` и проверку `StageText.Contains("STAGE 6")`; не сломать магазин, панели, сохранения и циклы Stage 2/4.
6. Прогнать build, smoke и скриншоты; при новых ассетах обновить `ASSETS.md`.

### Задача B — визуальная проверка Play (Stage 5)

1. Открыть проект, `Assets/Scenes/Main.unity`, Play.
2. Проверить панели `B`, `J`, `K`, `M`, `F1`, `F3` при 1920×1080: текст не обрезан, кнопки доступны, HUD скрывается и возвращается.
3. Купить машину, сохранить слот 1, изменить поле/деньги, загрузить слот 1 — проверить восстановление.
4. Проверить, что при открытой панели игрок/техника не двигаются, время стоит, `Esc` закрывает.
5. Подойти к прилавку `(10, 0, -88)`, проверить промпт `F — магазин техники`.
6. Сделать скриншот Play 1920×1080 при необходимости.

### Задача C — технический долг

1. `VehicleManager` разросся (~800+ строк): вынести ввод, HUD-текст и сервис в отдельные классы.
2. Прицеп жёстко прикреплён к трактору, без шарнира; добавить запаздывание yaw.
3. Нет визуального уровня зерна в прицепе/бункере; можно масштабировать «кучу».
4. Формат сохранения версии 1 без миграций; при Stage 6 нужен конвертер или совместимые поля.
5. Карта без подписей; при желании вернуть подписи только с проверкой перекрытий.
6. `Stage5Snapshot` строит мир в edit mode и вызывает `Game.Shutdown`; не запускать одновременно с Play.
7. Автосейв только по событиям; при необходимости добавить таймер и настройку в панели.

---

## 6. Важные ограничения и подводные камни

- **Сцена**: только `Bootstrap`; весь мир создаётся кодом. Не добавлять объекты в `Main.unity` вручную.
- **Смоук**: проверяет `StageText.Contains("STAGE 5")`; на Stage 6 обновить бейдж и проверку.
- **BOM**: все `.cs` — UTF-8 with BOM; после правок восстанавливать BOM.
- **Кириллица**: шрифт `Farm3D Cyrillic SDF`; знак `₽` отсутствует — писать «руб.».
- **Модели зданий**: `ModelLibrary.Spawn` сохраняет ось FBX и применяет yaw вокруг world Y; не заменять на `localRotation`.
- **Локальные координаты**: `FarmsteadBuilder.CreateCube` и `WorldLabel.Create` используют `localPosition`; иначе вывески уедут в центр карты.
- **Farmer**: generic avatar собирается в рантайме через `AvatarBuilder.BuildGenericAvatar`; не удалять.
- **Corn**: decimate 734 → 470; при повторном экспорте проверить 2 материала и высоту ~1.98 м.
- **Техника**: слой 9 (`VehicleController.VehicleLayer`); `Physics.BoxCast` проверяет все слои и игнорирует только коллайдеры внутри самой машины (включая сцепленный прицеп/орудие). Не менять слой коллайдеров техники без проверки смоука.
- **Топливо/износ**: `VehicleController.Tick` детерминирован и вызывается и из `Update`, и напрямую из смоука; не добавлять `Time.deltaTime` внутрь.
- **Сцепка**: одна задняя точка для орудия или прицепа. `G` сцепляет ближайшее свободное или отцепляет текущее. Свободные орудия/прицепы стоят во дворе с `BoxCollider`; не ставить одновременно, если нужна красивая картинка.
- **Колёса**: `VehicleWheelVisual` крутит колёса от `SpeedMps` и рулит от `SteerInput`. У трактора оси локальные X (вращение) и Y (руль); у комбайна/прицепа visual повёрнут на 270° по X, поэтому руль идёт вокруг локальной Z, а вращение — вокруг X. При выходе водителя скорость и руль обнуляются.
- **Farmer loop**: Idle/Walk/Run должны иметь `loopTime=1` в `Farmer.fbx.meta`; `FarmerControllerBuilder.Ensure` пересобирает контроллер, если клипы не зациклены. Не отключать проверку.
- **Модальные панели**: отдельный Canvas `sortingOrder 100`; при открытии HUD скрывается, время ставится на паузу, ввод блокируется. Не отключать это при добавлении Stage 6 UI.
- **Пауза и сохранение**: `SaveSystem.Capture` принудительно пишет `TimeScale = 1`, если панель поставила 0; иначе загрузка будет стоять на паузе.
- **Сохранения**: версия 1; `Read` отвергает файлы новее текущей версии и пробует `.bak`. Не менять формат без миграции.
- **Тестовые сейвы**: смоук и snapshot используют `SaveSystem.RootOverride`; всегда сбрасывать его и удалять временную папку.
- **Магазин**: покупка добавляет единицу; `VehicleManager.Restore` подрезает парк, но обязан оставлять минимум один трактор/комбайн/прицеп.
- **Поле**: `FieldGrid.Changed` обновляет визуал; `RestoreCells` должен вызывать событие, иначе после загрузки останется старая картинка.
- **Карта**: подписи убраны, чтобы не перекрывать маркеры; не возвращать без визуальной проверки.
- **FPS** не ограничен: `targetFrameRate = -1`, `vSyncCount = 0`.
- **Git**: папка не является репозиторием. Если нужна история — инициализировать git и сделать первый коммит.
- **Лицензия Unity Personal** активирована; Blender 5.3.0 — `C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe`.

---

## 7. Полезные файлы

| Файл | Зачем |
|---|---|
| `PROGRESS.md` | Полный журнал этапов и проверок |
| `ASSETS.md` | Трисы, лицензии, статусы, импорт Stage 3/4/5 |
| `ARCHITECTURE.md` | Архитектура и дорожная карта |
| `MECHANICS.md` | Числа FS25 со ссылками |
| `README.md` | Запуск, управление, структура |
| `Assets/Scripts/Core/SaveSystem.cs` | Формат, слоты, атомарная запись |
| `Assets/Scripts/Core/SaveManager.cs` | Автосейв и быстрые слоты |
| `Assets/Scripts/Core/Game.cs` | Создание систем и `Game.Load` |
| `Assets/Scripts/UI/GamePanels.cs` | Все панели Stage 5 |
| `Assets/Scripts/Economy/ShopSystem.cs` | Покупка техники |
| `Assets/Resources/Data/machines.json` | Каталог и цены |
| `Assets/Scripts/Editor/MainSceneBuilder.cs` | Сборка сцены и смоук |
| `Assets/Scripts/Editor/Stage5Snapshot.cs` | Batch-скриншоты панелей |
| `Assets/Scripts/Vehicles/VehicleManager.cs` | Парк, ввод, сцепка, сервис |
| `Assets/Scripts/Vehicles/VehicleWheelVisual.cs` | Вращение и поворот колёс техники |
| `Assets/Scripts/UI/UITheme.cs` | Палитра и общие элементы интерфейса |
| `Assets/Scripts/Fields/FieldGrid.cs` | Сетка, capture/restore клеток |
| `Assets/Scripts/Core/ModelLibrary.cs` | Загрузка/масштаб/коллайдеры моделей |
