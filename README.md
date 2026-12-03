# Farm3D Low-Poly

Прототип 3D-симулятора фермы на Unity: low-poly графика, ортографическая камера в духе Project Zomboid, русский интерфейс. Вдохновлён 2D-прототипом `FarmPrototype` и Farming Simulator 25.

## Требования

- Windows 10/11.
- Unity Hub и редактор **Unity 6000.6.10f1**.
- Ничего больше устанавливать не нужно: модели уже лежат в `Assets/Resources/Models`, сторонних пакетов нет.

## Как открыть и запустить

1. Откройте **Unity Hub**.
2. `Add` → `Add project from disk` → выберите папку `C:\kawwi\farm3dclod`.
3. Откройте проект редактором **6000.6.10f1**. Первый импорт занимает 1–3 минуты.
4. В окне `Project` откройте `Assets/Scenes/Main.unity`.
5. Нажмите **Play** (▶).

Сцена `Main` намеренно почти пустая: в ней лежит только объект `Bootstrap`. Земля, поля, игрок, камера, техника, экономика и HUD создаются из кода при старте. Поэтому в окне `Game` до нажатия Play будет надпись «No cameras rendering» — это нормально.

Если сцена потерялась или её нужно пересобрать: меню **Tools → Farm3D → Rebuild Main Scene**.

## Что есть на Stage 5

Экономика и интерфейс:

- магазин техники и орудий: 6 машин, покупка добавляет рабочую единицу, стартовый набор уже выдан;
- рынок с базовой/текущей ценой, трендом, историей из 8 значений и прогнозом;
- календарь сезонов и окон сева/уборки, помощь и схематичная карта фермы;
- 3 ручных слота сохранений и автосейв по дню, выходу и покупке; `F5`/`F9` — быстрые сейв/лоад;
- модальные панели останавливают время и блокируют управление, HUD скрывается.

Техника и орудия Stage 4:

- трактор с аркадной кинематической физикой, топливом и износом;
- комбайн с жаткой 6 м и бункером 5 000 л;
- прицеп на 12 000 л со сцепкой;
- плуг 3 м, сеялка 4 м и разбрасыватель удобрений 12 м;
- у трактора, комбайна и прицепа крутятся колёса, передние колёса поворачивают по рулю;
- в кабине показывается спидометр со стрелкой, цифрой `км/ч` и полосой скорости;
- вход/выход по `F`, камера переключается на технику;
- топливо, износ, ремонт и заправка по `H` рядом с техникой;
- выгрузка зерна из комбайна в прицеп по `U`, продажа из прицепа по `P`.

Ручные инструменты Stage 2 сохранены как fallback: четыре поля, пять культур, рост по игровым часам, удобрение, уборка в груз и продажа.

Основной цикл техникой: подъехать к орудию или прицепу во дворе → нажать `G`, чтобы сцепить → сесть в трактор → опустить плуг (`Space`) → вспахать полосу → вернуться, нажать `G` (отцепить) → подъехать к сеялке, снова `G` → посеять → ускорить время → сесть в комбайн → опустить жатку → убрать → подъехать с прицепом и выгрузиться (`U`) → продать урожай из прицепа (`P`).

Задняя точка сцепки одна: `G` сцепляет ближайшее свободное орудие или прицеп и отцепляет текущее. Свободные прицепы и орудия стоят во дворе с самого старта, у них есть коллайдеры. Клавиша `R` в технике больше не переключает орудия; пешком `R` по-прежнему меняет культуру.

Магазин техники стоит во дворе у точки `(10, 0, -88)` и открывается по `F`; из любой точки — по `B`. Сохранения лежат в `Application.persistentDataPath/saves`: `autosave.json` и `slot1.json` … `slot3.json`, рядом `.bak` для восстановления.

Low-poly мир Stage 3 на месте: дом, амбар, силос, забор с воротами, вывеска «ФЕРМА», стога сена, точка продажи, анимированный Farmer (Idle/Walk/Run), клампы культур, процедурные деревья, кусты и камни. У зданий, забора, деревьев, камней и стогов есть коллизии.

## Управление

### Пешком

| Клавиша | Действие |
|---|---|
| `WASD` | Ходьба |
| `Shift` | Бег |
| `1` / `2` / `3` / `4` | Плуг / сеялка / удобрение / уборка (ручной fallback) |
| `ЛКМ` | Работа ручным инструментом по полю |
| `R` | Следующая культура |
| `T` | +1 игровой час |
| `Y` | +1 игровой день |
| `F` | Сесть в ближайшую технику или продать урожай у точки продажи |
| `H` | Заправить и отремонтировать технику рядом |
| `Q` / `E` | Поворот камеры на 90° |
| Колесо мыши | Зум 5–25 |
| Средняя кнопка мыши | Панорамирование |
| Стрелки | Панорамирование |
| `C` | Вернуть камеру к игроку |

### В технике

| Клавиша | Действие |
|---|---|
| `W` / `S` | Газ / назад |
| `A` / `D` | Руль |
| `Space` | Опустить/поднять орудие или жатку |
| `V` | Следующая культура для сеялки (трактор) |
| `G` | Сцепить/отцепить ближайшее орудие или прицеп (трактор) |
| `U` | Выгрузить бункер комбайна в прицеп |
| `P` | Продать урожай из прицепа у точки продажи |
| `F` | Выйти из техники |

### Панели и сохранения

| Клавиша | Действие |
|---|---|
| `B` | Магазин техники |
| `J` | Рынок зерна |
| `K` | Календарь |
| `M` | Карта фермы |
| `F1` | Помощь |
| `F3` / `Esc` | Сохранения (3 слота) |
| `F5` / `F9` | Быстрое сохранение / загрузка выбранного слота |
| `F` у прилавка | Открыть магазин |

Панели останавливают время и блокируют управление; `Esc` закрывает панель. `H` остаётся сервисом техники, поэтому помощь вынесена на `F1`.

Частота кадров не ограничена: `Application.targetFrameRate = -1`, VSync выключен.

## Скриншоты

- `Screenshots/stage5.png` — магазин техники.
- `Screenshots/stage5_hud.png` — HUD на пешем ходу.
- `Screenshots/stage5_drive.png` — HUD техники со спидометром.
- `Screenshots/stage5_market.png` — рынок с историей и прогнозом.
- `Screenshots/stage5_saves.png` — слоты сохранений.
- `Screenshots/stage5_map.png` — схема фермы.
- `Screenshots/stage4.png` — трактор с плугом на вспаханной полосе.
- `Screenshots/stage4_yard.png` — комбайн, прицеп и трактор на фермерском дворе.

Снимки делает editor-метод `Farm3D.Editor.Stage5Snapshot.Capture` в batchmode, без входа в Play.

## Сборка

`File → Build Settings…` → платформа `Windows` → `Build`. Сцена `Assets/Scenes/Main.unity` уже добавлена в список сцен.

## Проверка из командной строки

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe"
& $unity -batchmode -quit -projectPath "C:\kawwi\farm3dclod" `
  -executeMethod Farm3D.Editor.MainSceneBuilder.BuildForBatch `
  -logFile "C:\kawwi\farm3dclod\build_log.txt"
```

В логе не должно быть строк `error CS`. Смоук-тест сцены, техники, экономики, сохранений и шрифта:

```powershell
$cli = "C:\Users\mary\AppData\Local\Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache\Local\Unity\bin\unity.exe"
& $cli run "C:\kawwi\farm3dclod" -- -executeMethod Farm3D.Editor.MainSceneBuilder.SmokeTest -logFile "C:\kawwi\farm3dclod\smoke_log.txt"
```

Ожидаемая строка: `FARM3D_SMOKE_OK`. В деталях должны быть `shop=True`, `panels=True`, `saves=True`, `autosave=True`, `market=True`, `vehicles=True`, `vehicleCycle=True`, `hitch=True`, `gHitch=True`, `wheels=True`, `farmer=True` и ненулевые `vPlowed`, `vSown`, `vHarvest`, `trailer`, `vSale`.

## Кириллица и шрифт

TMP Essential Resources импортированы в `Assets/TextMesh Pro`. Игровой шрифт `Assets/Resources/Fonts/Farm3D Cyrillic SDF.asset` — динамический TMP-шрифт на основе `LiberationSans.ttf` (лицензия SIL OFL, лежит в TMP Essentials). Он содержит кириллицу и не зависит от шрифтов Windows.

Знак рубля `₽` в LiberationSans отсутствует, поэтому в HUD используется «руб.». Если позже понадобится `₽`, нужно добавить fallback-шрифт с этим глифом.

Логи Unity пишутся в UTF-8. Если PowerShell показывает кириллицу «кракозябрами», читайте файл с `-Encoding UTF8` или откройте его в редакторе — сам лог корректен.

## Структура

```
Assets/
  Scenes/Main.unity          — единственная сцена, только Bootstrap
  Scripts/Core/              — Bootstrap, Game, часы, мир, камера, палитра,
                               сохранения (SaveData, SaveSystem, SaveManager),
                               ModelLibrary, FarmsteadBuilder, NatureBuilder
  Scripts/Player/            — Farmer, PlayerController, PlayerVisual
  Scripts/Fields/            — сетка полей, культуры, инструменты, рост,
                               CropVisualizer (instanced-клампы)
  Scripts/Vehicles/          — VehicleController, VehicleManager,
                               ImplementController, TrailerController,
                               CombineHarvester, VehicleWheelVisual
  Scripts/Economy/           — кошелёк, груз, рынок, точка продажи,
                               каталог машин и магазин (ShopSystem, ShopPoint)
  Scripts/UI/                — Canvas, HUD, UITheme, TMP-шрифт,
                               GamePanels (Stage 5)
  Scripts/Editor/            — сборка сцены, импорт моделей, смоук-тест,
                               Stage4Probe, Stage4Snapshot, Stage5Snapshot
  Resources/Data/            — crops.json, economy.json, machines.json
  Resources/Fonts/           — сгенерированный TMP-шрифт
  Resources/Models/          — House, OpenBarn, Silo, Wheat, Corn, Farmer + Animator
  Resources/Models/Vehicles/ — Tractor, Combine, CombineHeader, Trailer,
                               Plow, Seeder, Spreader
  TextMesh Pro/              — TMP Essential Resources
Screenshots/                 — stage5*.png, stage4.png, stage4_yard.png
```

Подробности этапов — в `PROGRESS.md`, механики — в `MECHANICS.md`, архитектура — в `ARCHITECTURE.md`. Передача проекта следующему разработчику/ИИ — в `HANDOFF.md`.
