# HANDOFF.md — передача проекта Farm3D Low-Poly

Обновлено: 07.12.2026.  
Состояние: **Stage 5 завершён; 7 исправлений финальной полировки, реальные коллизии сцепленного прицепа и жатки комбайна, живые часы и плавное время, рейтинг ферм с ботами, а также сквозной онлайн-механизм (Unity + FastAPI/SQLite + Tkinter) проверены. Следующий этап — Stage 6 (магазин земли, кредиты, финансы).**  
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

Итерация 06.12.2026 (7 пунктов):

- **Колёса**: у комбайна крутятся все 4 колеса, задняя пара рулит с инвертированным знаком; у прицепа колёса крутятся от измеренной скорости и на сцепке; смоук проверяет направление качения маркером на шине (`wheels=True`, `trailerWheels=True`).
- **Время**: `GameClock.Hour` дробный, свет и HUD обновляются непрерывно, `SecondsPerHour = 120`; смоук `clock=True`.
- **Коллизии сцепки**: прицепы/орудия на слое 11, с предметами слоя 10 сталкиваются, корпус техники (слой 9) — нет; смоук `attachCollide=True`.
- **Управление средой**: вкладка `K` — «Время», кнопки утра/дня/вечера/ночи, погоды и сезона, статус режима; `EnvironmentSystem.SetWeather/UseAutomaticWeather`; смоук `envPanel=True`.
- **Таран техники**: `MachineShove` сдвигает припаркованные машины/прицепы/орудия с передачей массы; смоук `FARM3D_SHOVE moved=0.08 mass=3200`, `shove=True`.
- **HUD**: убраны координаты, FPS и стрелочный спидометр, карточки компактнее, подсказки короче.
- **Проверки**: `FARM3D_BUILD_OK`, `FARM3D_SMOKE_OK`, `FARM3D_PREVIEW_OK=True` (877 рендереров, 207 коллайдеров, `dirty=False`); бейдж остаётся `STAGE 5`.

Предыдущая итерация 05.12.2026:

- **Комбайн**: в той итерации крутились 2 передних колеса, задние поворачивали; 06.12 схема расширена до всех 4 крутящихся колёс и заднего руля.
- **Предметы**: ящики/тюки/бочки на слое 10, не сталкиваются с корпусом техники, толкаются через `BoxCast` с ограниченной скоростью; машина замедляется, предмет сдвигается на ~2.8 м, игрок руками — на ~0.7 м. В смоуке реально шагает PhysX.
- **Сцена при открытии**: `PreviewWorld` + `Game.BuildEditorPreview` показывают полный мир сразу, без Play; предпросмотр `DontSave`, при старте заменяется живой сессией. Проверка: 877 рендереров, 207 коллайдеров, `scene.isDirty=False`.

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
| `Scripts/UI/GamePanels.cs` | Магазин, рынок, время/погода/сезон, помощь, карта, сохранения |
| `Scripts/Core/PreviewWorld.cs`, `Scripts/Editor/PreviewWorldEditor.cs` | Редакторский предпросмотр мира и его восстановление после Play |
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
- Календарь/«Время»: 12 месяцев, сезоны, множитель роста, окна сева/уборки; кнопки утра/дня/вечера/ночи, ручной погоды и сезона; окна посева пока информационные.
- Карта: схема полей A–D, двор, продажа, магазин, игрок и техника; только маркеры и легенда, без подписей, чтобы не перекрывать схему.

### Скриншоты

`Screenshots/stage5.png` (магазин), `stage5_market.png`, `stage5_saves.png`, `stage5_map.png`, `stage5_time.png` (время/погода/сезон) — сняты `Stage5Snapshot` без Play. Дополнительно `stage5_hud.png` и `stage5_drive.png` показывают упрощённый HUD.

### Правки 03.12.2026

| Файл | Что изменено |
|---|---|
| `Scripts/Vehicles/VehicleManager.cs` | Одна задняя точка сцепки: `G` сцепляет ближайшее свободное орудие/прицеп или отцепляет текущее; `R` в технике убран. Свободные орудия и прицепы стоят во дворе и имеют `BoxCollider`. |
| `Scripts/Vehicles/VehicleWheelVisual.cs` | Новый рантайм-риг колёс: пивоты по шинам/ступицам трактора; разделение шинного сабмеша комбайна и прицепа на 4 колеса. Вращение от `SpeedMps`, поворот передних от `SteerInput`. |
| `Scripts/Vehicles/VehicleController.cs` | `BoxCast` по всем слоям, игнорирует только коллайдеры внутри самой машины; при выходе водителя скорость и руль обнуляются. |
| `Scripts/Editor/FarmerControllerBuilder.cs`, `ModelImportPostprocessor.cs` | Idle/Walk/Run зациклены в импортёре; контроллер пересобирается, если клипы не loop. |
| `Scripts/Core/FarmsteadBuilder.cs` | Коллайдеры на каждом столбе и каждой перекладине забора. |
| `Scripts/UI/UITheme.cs`, `HUD.cs`, `GamePanels.cs` | Тёплая кремово-зелёная тема, новые карточки/кнопки/вкладки, цифровая скорость и полоса; 06.12 стрелочный спидометр убран, HUD упрощён. |
| `Scripts/Editor/MainSceneBuilder.cs` | Смоук проверяет стартовое состояние сцепки, `G`, коллайдеры, 4 колеса и зацикленные клипы фермера. |

Проверки: `FARM3D_BUILD_OK`, `FARM3D_SMOKE_OK`, в строке смоука `farmer=True`, `vehicles=True`, `hitch=True`, `gHitch=True`, `wheels=True`.

### Правки 04–05.12.2026 (11 пунктов)

| Область | Что изменено |
|---|---|
| Выход из техники | Игрок ставится рядом с текущей позицией машины (бок/зад/перед, привязка к земле и `WorldBounds`), а не в точку посадки; смоук `exit=True` |
| Колёса комбайна | Классификация по локальной оси Z машины; 06.12 все 4 колеса крутятся, задние поворачивают с инвертированным знаком; у прицепа — все 4; `wheels=True trailerWheels=True` |
| Тёмная тема | `UITheme` — графитовая палитра; HUD, панели, карта и подсказки перекрашены |
| Масса и инерция | `MassBody`, `PushUtility`, `PhysicsMaterials`: динамические ящики/тюки/бочки на слое 10, толкание игроком и техникой через `BoxCast`, замедление машины, ограниченная скорость; смоук шагает PhysX (`moved=2.81`, `hand=0.70`) |
| Шарнирная сцепка | `TrailerController`/`ImplementController` не парентятся к трактору, следуют за точкой сцепки пружиной по рысканию |
| Календарь | Кнопки `+1 час`, `+1 день`, «До созревания»; `N` — глобальный пропуск до зрелости; 06.12 добавлены кнопки времени, погоды и сезона |
| Погода и сезоны | `EnvironmentSystem`: день/ночь, солнце/амбиент/туман, дождь/туман/снег, сезонные цвета, температура, множитель роста; ручной режим через `SetWeather`/`UseAutomaticWeather` |
| Границы карты | Невидимые стены ±145 м, `WorldBounds.SafeHalfExtent=143.5`, кламп игрока и техники |
| Меню | `MainMenu`: Продолжить, Новая игра, Загрузка, Помощь; учитывается в `UIManager.IsModalOpen` |
| Документация | `PROGRESS.md`, `README.md`, `HANDOFF.md` обновлены; `N` добавлен в справку и README |

Ключевые флаги финального смоука: `env=True clock=True boundary=True mass=True theme=True menu=True calendar=True envPanel=True exit=True hitch=True gHitch=True wheels=True trailerWheels=True attachCollide=True shove=True vehicleCycle=True push=True`. Дополнительно: `FARM3D_PREVIEW_OK=True` (877 рендереров, 207 коллайдеров, `dirty=False`); `FARM3D_SHOVE moved=0.08 mass=3200`.

### Правки 07.12.2026: коллизии и онлайн-мост

| Область | Что изменено |
|---|---|
| Коллизия сцепленного прицепа | `VehicleController.RegisterSweepProbe`/`UnregisterSweepProbe`; `TrailerController.Hull` — реальный `BoxCollider`, регистрируется при сцепке и снимается при отцепке/уничтожении. Sweep останавливает связку у статических препятствий и толкает предметы через `PushUtility`. |
| Коллизия жатки | `VehicleManager` создаёт нетриггерный `BoxCollider` по границам префаба на слое 11 и регистрирует его как проб комбайна. Жатка останавливается у стены и толкает ящики. |
| Коллизия прикреплённого орудия | `ImplementController.Hull` — реальный `BoxCollider`, регистрируется при сцепке и снимается при отцепке/уничтожении; теперь плуг, сеялка и разбрасыватель блокируют трактор так же, как прицеп. Смоук: `implementCollide=True`. |
| Живые часы и плавное время | `HUD` — виджет часов `ЧЧ:ММ · момент суток` (`RefreshClock`), `EnvironmentSystem` — демпфирование солнца/освещения (2 с), плавное изменение времени. |
| Онлайн-мост в игре | `Scripts/Integration/OnlineMarketBridge.cs`, `Resources/Data/online.json`; `SellPoint.Sold`, `MarketSystem.SetExternalMultipliers/GetExternalMultiplier`, `GameContext.Online`, статус в панели «Рынок» (`J`). Очередь продаж на диске, retry, офлайн-режим, в batchmode сеть отключена. |
| Веб-сервис | `Bridge/api.py` (FastAPI), `Bridge/database.py` (SQLite `sales`, `market_quotes`), Pydantic-валидация, структурированные ошибки, HTML-дашборд, `/docs`. |
| Десктоп-аналитик | `Bridge/desktop.py` (Tkinter), `Bridge/market_parser.py` (BeautifulSoup), `Bridge/data/market_sample.html`, графики matplotlib, журнал и статусная строка; ошибки сети/HTML показываются пользователю, окно не падает. |
| Тесты | `Bridge/tests/test_api.py`, `Bridge/tests/test_market_parser.py` — 18 passed; `Bridge/smoke_bridge.py` — HTTP-проверка; `desktop.py --self-test` — без окна. |
| Тестовые деньги | В панели «Время» (`K`) кнопка «Выдать 100 000 руб.»: +100 000 за нажатие, статус баланса и тост; смоук `grant=True`. |
| Рейтинг ферм | Новый `FarmRating` (`Assets/Scripts/Economy/FarmRating.cs`): боты с доходом за игровой день, игрок в том же рейтинге по балансу; панель `L` «Рейтинг ферм». |

Новые флаги смоука: `market=True online=True attachCollide=True implementCollide=True grant=True rating=True`. Контактный лог: `FARM3D_CONTACT trailerPush=2,98 trailerBlock=True headerPush=4,41 headerBlock=True`. Проверки моста: `FARM3D_BRIDGE_OK quotes=5 sales=3 revenue=3710 adjustments=5 db=connected`, `FARM3D_DESKTOP_SELFTEST_OK quotes=5 crops=2 matplotlib=True`.

### Правки 08.12.2026: живые часы, плавное время, коллизии орудий, рейтинг

| Область | Что изменено |
|---|---|
| Живые часы | `HUD` получил виджет часов `ЧЧ:ММ · момент суток` (текст из `GameClock.ClockText`/`TimeOfDayName`), обновляется через `HUD.RefreshClock()` каждый кадр; флаг `clockText` в смоуке. |
| Плавное время | `EnvironmentSystem.ApplyLighting` демпитирует солнце/интенсивность/`Daylight01` к целевым значениям за 2 с — прыжок часов из панели стал плавным. |
| Коллизии орудий | `ImplementController.Hull` + sweep-проба при сцепке; плуг/сеялка/разбрасыватель блокируют трактор (смоук `implementCollide=True`). |
| Рейтинг | `FarmRating` (боты + игрок), панель `L`/`GamePanel.Rating`, `RefreshRating`, статус игрока, цель «1 место по балансу»; боты теперь с средним балансом ~40 000 руб. |

### Правки 07.12.2026 (продолжение): минимальный HUD, бот-баланс, старт 10:00, парковки

| Область | Что изменено |
|---|---|
| Минимальный HUD в технике | `HUD` — при движении включается `SetMinimalVehicleMode`: скрываются контекстная карточка, подсказка, тост; видны только окно слева сверху (баланс/время/погода) и панель техники со спидометром. Подсказка 56→44, контекст 106→88. |
| Баланс ботов | `FarmRating` боты: 20 000 / 30 000 / 40 000 / 50 000 / 60 000 руб. — среднее арифметическое = ровно 40 000 руб. Цель «1 место по балансу» достижима. |
| Стартовое время | `GameConfig.StartHour` и `Resources/Data/economy.json` `StartHour` → 10 — новая игра стартует в 10:00 (утро). |
| Парковки | `VehicleManager.ImplementParkingPosition` z: −80 → −90, `TrailerParkingPosition` z: −75 → −85 — прицепы и орудия стоят далеко от забора (`z ≈ −58`), не вплотную, реалистично зацепляются сцепкой. |
| Парковки после сохранения | `VehicleManager.Restore` больше не возвращает паркованный прицеп/орудие к сохранённым координатам — паркованные возвращаются в безопасные позиции парковки (`TrailerParkingPosition`/`ImplementParkingPosition`). Раньше старый autosave «вешал» технику у забора. |
| Откат интерфейса | Мини-HUD (`SetMinimalVehicleMode`) удалён, контекстная карточка и подсказка возвращены к прежним размерам (106 / 56). |
| Разворот прицепа | `TrailerController.RotateYaw` + парковка прицепа с поворотом 90° (hitch налево) вместо прямого положения; позиция прицепа не менялась. |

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
shop=True owned=1->2 panels=True saves=True autosave=True market=True online=True grant=True
saveVehicles=3 savedMoney=17673 savedPlowed=0
vPlowed=28 vSown=28 vHarvest=370 trailer=370 vSale=335
hitch=True gHitch=True wheels=True service=True trailerSale=True
env=True boundary=True mass=True theme=True menu=True calendar=True
exit=True vehicleCycle=True push=True trailerWheels=True attachCollide=True
shove=True envPanel=True
plowed=150 sown=150 fert=300 harvested=150
money=17673 earned=2818 liters=3097 target=-1 vSync=0
FARM3D_CONTACT trailerPush=2,98 trailerBlock=True headerPush=4,41 headerBlock=True
FARM3D_PUSH moved=2.81 hand=0.70 mass=38
```

Смоук также проверяет мутацию поля после записи слота и восстановление исходного количества вспаханных клеток при загрузке.

### Онлайн-мост

```bat
cd C:\kawwi\farm3dclod\Bridge
.venv\Scripts\python.exe -m pytest -q
.venv\Scripts\python.exe desktop.py --self-test
```

Ожидается `18 passed` и `FARM3D_DESKTOP_SELFTEST_OK`. Полный HTTP-тест требует запущенного сервера:

```bat
Bridge\run_server.bat
Bridge\.venv\Scripts\python.exe Bridge\smoke_bridge.py
```

Ожидается `FARM3D_BRIDGE_OK quotes=5 sales=3 revenue=3710 adjustments=5 db=connected` на чистой БД (при повторных прогонах цифры накапливаются). Сервер слушает `http://127.0.0.1:8765`, БД — `Bridge/data/farm3d.db`. Unity в batchmode сеть не трогает и очередь продаж не пишет.

### Предпросмотр сцены

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -nographics -quit -projectPath "C:\kawwi\farm3dclod" `
  -executeMethod Farm3D.Editor.MainSceneBuilder.ValidateEditorPreview `
  -logFile "C:\kawwi\farm3dclod\preview_log.txt"
```

Результат: `FARM3D_PREVIEW_OK=True ready=True renderers=877 colliders=208 dirty=False`.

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
| 6 | Магазин земли, кредиты, банк, финансы, расширение хозяйства |
| 7 | Силосы, прицепы, точки сбыта, динамические цены и логистика |
| 8 | Расширение сохранений/загрузки под новые системы |
| 9 | Замена примитивов моделями, прозрачные перекрывающие здания, CC0-звуки, полировка |
| 10+ | Животные, производство, контракты, помощники, лес — только после явного запроса |

Правило работы: **один этап за раз**, затем короткий отчёт и остановка до команды «дальше».  
Перед каждым Stage 10+ — отдельный ресёрч механики и поиск нужных моделей.

---

## 5. Конкретные задачи для следующей нейросети

### Задача A — Stage 6, магазин земли, кредиты и финансы (приоритет)

1. Исследовать экономику земли/кредитов FS25 и 2D-прототипа; зафиксировать числа в `MECHANICS.md`.
2. Добавить каталог участков: поле A–D, цена, доходность, покупка/аренда; визуальные маркеры и панель сделки.
3. Добавить банк: кредитный лимит, процентная ставка, ежедневный платёж, досрочное погашение; запрет отрицательного баланса.
4. Расширить `SaveData` (версия 2) полями земли/кредита, сохранив чтение версии 1.
5. UI: вкладка «Земля/Банк» в магазине или отдельная панель; обновить справку `F1` и HUD.
6. Смоук: покупка участка, выдача кредита, платёж по дню, погашение, save/load; не сломать Stage 2/4/5.
7. Обновить бейдж HUD на `STAGE 6` и проверку `StageText.Contains("STAGE 6")`; прогнать build/smoke.

### Задача B — визуальная проверка Play (Stage 5)

1. Открыть проект, `Assets/Scenes/Main.unity`, Play.
2. Проверить стартовое меню: Продолжить/Новая игра/Загрузка/Помощь, паузу часов и возврат HUD.
3. Проверить панели `B`, `J`, `K`, `M`, `F1`, `F3` при 1920×1080: тёмная тема, текст не обрезан, кнопки доступны.
4. Проверить панель `K`: кнопки утра/дня/вечера/ночи, погоды (включая «Авто») и сезона; `+1 час`, `+1 день`, «До созревания», горячую клавишу `N`.
5. Выйти из трактора у стены/забора: игрок должен появиться рядом с машиной, не в точке посадки.
6. Сцепить прицеп, проехать поворот: прицеп должен складываться, колёса — крутиться; проверить, что ящики у дороги всё ещё отлетают от прицепа.
7. Проверить день/ночь без рывков, ручную погоду, смену сезона, таран припаркованного прицепа/орудия и границу карты.
8. Проверить комбайн: все 4 колеса крутятся, задние поворачивают в сторону поворота машины; трактор — передние рулят, все колёса крутятся вперёд.
9. Сцепить прицеп и проверить, что он останавливается у забора/стены и толкает ящики; жатка комбайна тоже должна упираться в препятствие.
10. Запустить `Bridge\run_server.bat`, продать урожай, открыть `Bridge\run_desktop.bat`, нажать «Обновить» и «Спарсить и отправить»; через 20 секунд проверить статус в панели «Рынок».
11. Сделать скриншоты Play 1920×1080 при необходимости.

### Задача C — технический долг

1. `VehicleManager` разросся (~1 600 строк): вынести ввод, HUD-текст и сервис в отдельные классы.
2. У прицепа/орудий пружинное следование по рысканию; нет жёсткого ограничения угла складывания — при желании добавить лимит.
3. Нет визуального уровня зерна в прицепе/бункере; можно масштабировать «кучу».
4. Формат сохранения версии 1 без миграций; на Stage 6 добавить версию 2 и конвертер.
5. Карта без подписей; при желании вернуть подписи только с проверкой перекрытий.
6. `Stage5Snapshot` строит мир в edit mode и вызывает `Game.Shutdown`; не запускать одновременно с Play.
7. Автосейв только по событиям; при необходимости добавить таймер и настройку в панели.

---

## 6. Важные ограничения и подводные камни

- **Сцена**: `Bootstrap` + `PreviewWorld`; весь мир создаётся кодом. `PreviewWorld` строит редакторский предпросмотр при открытии сцены и не сохраняется в `Main.unity`; не добавлять объекты в сцену вручную.
- **Предпросмотр**: `Game.BuildEditorPreview` работает только в редакторе вне Play и `-batchmode`; при Play `Bootstrap.Awake` вызывает `Game.DestroyEditorPreview` и создаёт живую сессию. После выхода из Play `PreviewWorldEditor` восстанавливает предпросмотр.
- **Смоук**: проверяет `StageText.Contains("STAGE 5")`; на Stage 6 обновить бейдж и проверку.
- **Онлайн-мост**: `Bridge/.venv` — локальное окружение, не коммитить; БД `Bridge/data/farm3d.db` создаётся сама. Сервер только `127.0.0.1`, без авторизации. В batchmode `OnlineMarketBridge` не подписывается на продажи и не ходит в сеть. При правке `crops.json` перезапустить сервер, чтобы он перечитал каталог.
- **BOM**: все `.cs` — UTF-8 with BOM; после правок восстанавливать BOM.
- **Кириллица**: шрифт `Farm3D Cyrillic SDF`; знак `₽` отсутствует — писать «руб.».
- **Модели зданий**: `ModelLibrary.Spawn` сохраняет ось FBX и применяет yaw вокруг world Y; не заменять на `localRotation`.
- **Локальные координаты**: `FarmsteadBuilder.CreateCube` и `WorldLabel.Create` используют `localPosition`; иначе вывески уедут в центр карты.
- **Farmer**: generic avatar собирается в рантайме через `AvatarBuilder.BuildGenericAvatar`; не удалять.
- **Corn**: decimate 734 → 470; при повторном экспорте проверить 2 материала и высоту ~1.98 м.
- **Техника**: слой 9 (`VehicleController.VehicleLayer`); `Physics.BoxCast` проверяет все слои и игнорирует только коллайдеры внутри самой машины (включая сцепленный прицеп/орудие). Не менять слой коллайдеров техники без проверки смоука.
- **Топливо/износ**: `VehicleController.Tick` детерминирован и вызывается и из `Update`, и напрямую из смоука; не добавлять `Time.deltaTime` внутрь.
- **Сцепка**: одна задняя точка для орудия или прицепа. `G` сцепляет ближайшее свободное или отцепляет текущее. Свободные орудия/прицепы стоят во дворе с `BoxCollider`; прицепы/орудия не парентятся к трактору, а следуют за `HitchPoint` через `FollowTick` с пружиной по рысканию.
- **Масса и толкание**: `MassBody` — маркер массы; динамические предметы (`Rigidbody`) обязаны иметь `PhysicsMaterials.Prop` и слой 10 (`MassBody.PushableLayer`). Слой 9 (техника) не сталкивается с предметами физически: толчок идёт через `BoxCast` и `PushUtility`, иначе кинематическая машина «продавливает» предмет сквозь себя. Не делать динамическими здания/забор.
- **Границы**: `WorldBounds.WallHalfExtent=145`, `SafeHalfExtent=143.5`; новые телепорты и спавны держать внутри `SafeHalfExtent`.
- **Погода**: `EnvironmentSystem` детерминирован от даты/6-часового блока; ручной выбор хранится только в рантайме и не пишется в сейв. При добавлении эффектов не ломать `GameClock.WeatherGrowthMultiplier`.
- **Меню**: `MainMenu` — часть модального UI; `UIManager.IsModalOpen` должен учитывать его, иначе игрок будет двигаться под меню.
- **Выход из техники**: `ExitVehicleInternal` перебирает боковые/заднюю/переднюю точки и клампит по `WorldBounds`; не возвращать старую логику с точкой посадки.
- **Колёса**: `VehicleWheelVisual` крутит колёса от `SpeedMps` (у прицепа — от `MeasuredSpeedMps`) и рулит от `SteerInput`. Колёса классифицируются в локальном пространстве корня машины (+Z — перед): у комбайна крутятся все четыре, задняя пара поворачивает с `SteerSign=-1`; у прицепа крутятся все четыре. Оси вращения/руля берутся из локальных осей пивотов. При выходе водителя скорость и руль обнуляются.
- **Время**: `GameClock.Hour` дробный; не заменять на целые часы, иначе свет снова станет рывками. `SecondsPerHour=120`; `Tick` накапливает дробные часы, `OnHour` срабатывает на границе часа.
- **Слои техники**: 9 — корпус (с предметами 10 не сталкивается, толкает через `BoxCast`), 11 — прицепы/орудия (с предметами 10 сталкиваются). Не отключать `Physics.IgnoreLayerCollision(9,10)`.
- **Таран техники**: `MachineShove` на тракторе/комбайне/прицепах/орудиях; `Apply` игнорирует управляемые и сцепленные машины; `VehicleController.MoveStep` вызывает его после `PushUtility`.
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
| `Assets/Scripts/Core/EnvironmentSystem.cs` | День/ночь, погода, сезоны, осадки |
| `Assets/Scripts/UI/MainMenu.cs` | Стартовое меню и модальность |
| `Assets/Scripts/Core/MassBody.cs` | Маркеры массы и динамические предметы |
| `Assets/Scripts/Core/PushUtility.cs` | Импульсы при столкновении машины с предметами |
| `Assets/Scripts/Core/WorldBounds.cs` | Границы карты и кламп позиций |
| `Assets/Scripts/Fields/FieldGrid.cs` | Сетка, capture/restore клеток |
| `Assets/Scripts/Core/ModelLibrary.cs` | Загрузка/масштаб/коллайдеры моделей |
