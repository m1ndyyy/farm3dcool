# ARCHITECTURE.md — архитектура 3D-прототипа Farm3D

Дата: 26.11.2026.  
Проект: `C:\kawwi\farm3dclod`.  
Движок: Unity `6000.6.10f1`.  
Цель: играбельный 3D-прототип фермерского симулятора с низкополигональным визуалом, одним вертикальным срезом «подготовка поля → посев → уход → уборка → продажа» и расширением до животных/контрактов без переписывания основы.

---

## 1. Цели и ограничения

### 1.1. Обязательные требования

- Одна сцена `Main` с `Bootstrap` и `PreviewWorld`; весь мир, камера, свет, UI и игрок создаются кодом. `PreviewWorld` показывает мир в редакторе до Play.
- Папки: `Scripts/Core`, `Scripts/Player`, `Scripts/Fields`, `Scripts/Vehicles`, `Scripts/Economy`, `Scripts/Animals`, `Scripts/UI`, `Scripts/Editor`.
- Данные культур, орудий и цен — data-driven (JSON).
- 1 единица = 1 метр; происхождение модели — низ по центру; перед — +Z.
- Низкополигональный flat-shaded стиль, 5–8 цветов, бюджеты: проп ≤500 трис, здание ≤3000, техника ≤5000.
- Ортографическая камера PZ-стиля: наклон X≈30°, поворот Y≈45°, Q/E — шаг 90°, зум 5–25, панорамирование средней кнопкой/стрелками, следование за игроком.
- uGUI + TextMeshPro, интерфейс строится кодом.
- После каждого этапа — batchmode-проверка компиляции Unity.

### 1.2. Не цели MVP

- Многопользовательский режим.
- Полная физика FS25 (WheelCollider, деформация почвы, погрузчики, лесозаготовка).
- Все животные, все контракты, все производственные цепочки.
- Фотореализм, PBR-текстуры, открытый мир на десятки квадратных километров.
- Моды и внешние SDK.

---

## 2. Технологический стек

| Параметр | Решение | Причина |
|---|---|---|
| Unity | `6000.6.10f1` | Та же версия, что у 2D-прототипа; уже установлена. |
| Render Pipeline | Built-in | Минимум зависимостей, flat-shaded low-poly не требует URP. |
| Цветовое пространство | Linear | Корректные цвета и освещение. |
| Ввод | Старый Input Manager | Проще, чем Input System; 2D-прототип уже использует его. |
| UI | uGUI + TextMeshPro | Требование; TMP даёт качественный текст. |
| Данные | JSON в `Assets/Resources/Data` | Без ScriptableObject-ассетов и редакторных генераторов. |
| Сохранения | JSON-файлы в `Application.persistentDataPath` | Объём, версии, отладка. |
| Модели | FBX (Quaternius/Blender), GLB через конвертацию | Unity не импортирует GLB нативно без пакета. |
| Физика техники | Аркадный `Rigidbody` + raycast-подвеска | Устойчивее и проще WheelCollider. |
| Игрок | `CharacterController` | Простое движение по земле. |
| Сборка | Windows x64, Mono | Быстрая итерация; IL2CPP — позже. |

### 2.1. Настройки проекта (Stage 1)

- `ProjectSettings/ProjectVersion.txt` → `6000.6.10f1`.
- `Active Input Handling` → `Input Manager (Old)`.
- `Color Space` → `Linear`.
- `Api Compatibility Level` → `.NET Standard 2.1`.
- `Fixed Timestep` → `0.02`.
- `VSync` → выключен; `Application.targetFrameRate = -1` (по требованию пользователя, Stage 2).
- `Company Name` → `Kawwi`; `Product Name` → `Farm3D Low-Poly`.
- `Default Screen Width/Height` → `1920×1080`, windowed; `F11` — fullscreen.
- TMP Essential Resources импортируются один раз в Stage 1.

---

## 3. Сцена и Bootstrap

### 3.1. Сцена

`Assets/Scenes/Main.unity`:

```
Main
└── Bootstrap (GameObject)
    └── Bootstrap (MonoBehaviour)
```

Больше **ничего** в сцене нет: ни камеры, ни света, ни пола, ни Canvas, ни EventSystem.

### 3.2. Почему так

2D-прототип страдал от несовместимости сериализационного layout сцены: любое изменение публичных полей компонентов ломало загрузку. В 3D мы полностью убираем эту проблему:

- сцена не хранит игровые объекты;
- все параметры — в JSON и коде;
- сохранения — в JSON, а не в `PlayerPrefs`;
- нет ручных патчей DLL.

### 3.3. Поток запуска

```
Bootstrap.Awake()
  Application.targetFrameRate = 60
  QualitySettings...
  Game.Create()

Bootstrap.Start()
  Game.StartSession()

Game.Create()
  DataLoader.LoadAll()
  SaveSystem.Init()
  GameRoot = new GameObject("GameRoot")
  Systems = CreateSystems()
  World = WorldBuilder.Build()
  Fields = FieldManager.Create()
  Vehicles = VehicleManager.Create()
  Player = PlayerFactory.Create()
  Camera = CameraRig.Create()
  UI = UIManager.Create()
  Game.Ready = true

Game.StartSession()
  if (SaveSystem.HasSave(slot)) Load(slot)
  else NewGame()
  UI.HUD.RefreshAll()
```

`Game` — статический фасад с ссылкой на `GameContext`. Никаких `FindObjectOfType` в `Update`.

### 3.4. Редакторный помощник

`Scripts/Editor/MainSceneBuilder.cs`:

- пункт меню `Tools/Farm3D/Rebuild Main Scene`;
- создаёт сцену с `Bootstrap` и `PreviewWorld`;
- сохраняет `Assets/Scenes/Main.unity`;
- добавляет сцену в Build Settings.

`PreviewWorld` (`[ExecuteAlways]`) при открытии сцены вызывает `Game.BuildEditorPreview`: строит обычный мир, помечает корень `DontSave` и не даёт сцене считаться изменённой. При Play `Bootstrap.Awake` уничтожает предпросмотр и создаёт живую сессию. Помощник нужен для воспроизводимости; вручную объекты в сцену не добавлять.

---

## 4. Структура проекта

```
C:\kawwi\farm3dclod\
├── Assets\
│   ├── Scenes\
│   │   └── Main.unity
│   ├── Scripts\
│   │   ├── Core\
│   │   │   ├── Bootstrap.cs
│   │   │   ├── Game.cs
│   │   │   ├── GameContext.cs
│   │   │   ├── GameClock.cs
│   │   │   ├── SeasonSystem.cs
│   │   │   ├── WeatherSystem.cs
│   │   │   ├── DataLoader.cs
│   │   │   ├── SaveSystem.cs
│   │   │   ├── WorldBuilder.cs
│   │   │   ├── CameraRig.cs
│   │   │   └── ...
│   │   ├── Player\
│   │   │   ├── PlayerController.cs
│   │   │   ├── PlayerInteractor.cs
│   │   │   └── PlayerFactory.cs
│   │   ├── Fields\
│   │   │   ├── FieldGrid.cs
│   │   │   ├── FieldCell.cs
│   │   │   ├── FieldManager.cs
│   │   │   ├── FieldView.cs
│   │   │   ├── FieldRenderer.cs
│   │   │   └── FieldOperations.cs
│   │   ├── Vehicles\
│   │   │   ├── VehicleController.cs
│   │   │   ├── VehicleManager.cs
│   │   │   ├── ImplementController.cs
│   │   │   ├── TrailerController.cs
│   │   │   └── CombineHarvester.cs
│   │   ├── Economy\
│   │   │   ├── Wallet.cs
│   │   │   ├── MarketSystem.cs
│   │   │   ├── SellPoint.cs
│   │   │   ├── ShopSystem.cs
│   │   │   ├── SupplyShop.cs
│   │   │   ├── VehicleShop.cs
│   │   │   └── Workshop.cs
│   │   ├── Integration\
│   │   │   └── OnlineMarketBridge.cs
│   │   ├── Animals\
│   │   │   ├── AnimalManager.cs
│   │   │   ├── AnimalBuilding.cs
│   │   │   └── AnimalHerd.cs
│   │   ├── UI\
│   │   │   ├── UIManager.cs
│   │   │   ├── HUD.cs
│   │   │   ├── ContextPrompt.cs
│   │   │   ├── ToastQueue.cs
│   │   │   ├── ShopUI.cs
│   │   │   ├── SellUI.cs
│   │   │   ├── CalendarUI.cs
│   │   │   ├── HelpUI.cs
│   │   │   ├── SaveUI.cs
│   │   │   ├── MapUI.cs
│   │   │   ├── UITheme.cs
│   │   │   └── TMPFontProvider.cs
│   │   └── Editor\
│   │       ├── MainSceneBuilder.cs
│   │       ├── DataValidator.cs
│   │       └── AssetBudgetChecker.cs
│   ├── Resources\
│   │   ├── Data\
│   │   │   ├── crops.json
│   │   │   ├── implements.json
│   │   │   ├── economy.json
│   │   │   ├── machines.json
│   │   │   ├── online.json
│   │   │   └── world.json
│   │   ├── Models\
│   │   │   ├── Crops\
│   │   │   ├── Buildings\
│   │   │   ├── Vehicles\
│   │   │   ├── Implements\
│   │   │   ├── Animals\
│   │   │   └── Props\
│   │   ├── Materials\
│   │   ├── Textures\
│   │   └── UI\
│   ├── ThirdParty\
│   │   ├── Quaternius\
│   │   ├── Kenney\
│   │   └── Innerscene\
│   └── Settings\
├── _downloads\          (вне Assets; сюда качаются архивы)
├── Docs\                (по желанию; основные .md лежат в корне)
├── Bridge\              (FastAPI + SQLite + Tkinter; отдельный процесс)
├── PROGRESS.md
├── 2D_ANALYSIS.md
├── MECHANICS.md
├── ARCHITECTURE.md
├── ASSETS_PLAN.md
└── ASSETS.md
```

**Правило:** `Assets/Resources/Models` содержит только те модели, которые реально загружаются кодом. Оригинальные паки лежат в `Assets/ThirdParty` и `_downloads`, чтобы не раздувать билд.

---

## 5. Runtime-архитектура

```
Bootstrap
└── GameRoot
    ├── Systems
    │   ├── GameClock
    │   ├── SeasonSystem
    │   ├── WeatherSystem
    │   ├── Wallet
    │   ├── MarketSystem
    │   ├── SaveSystem
    │   ├── FieldManager
    │   ├── VehicleManager
    │   ├── OnlineMarketBridge
    │   ├── AnimalManager        (Stage 7)
    │   └── ContractSystem       (Stage 8)
    ├── World
    │   ├── Terrain
    │   ├── Roads
    │   ├── Farmyard
    │   ├── Fields
    │   │   ├── Field_A (FieldView)
    │   │   ├── Field_B
    │   │   ├── Field_C
    │   │   └── Field_D
    │   └── Props
    ├── Vehicles
    ├── Player
    ├── CameraRig
    └── UI
```

### 5.1. Связи

- `GameClock` — источник времени; все системы подписываются на `OnHour`/`OnDay`/`OnMonth`/`OnSeason`.
- `FieldManager` — реестр полей; `FieldGrid` — чистая логика; `FieldView` — рендер.
- `VehicleManager` — реестр техники; `ImplementController` вызывает `FieldGrid.Apply`.
- `MarketSystem` — цены; `SellPoint` и `ShopSystem` используют его.
- `OnlineMarketBridge` — подписан на `SellPoint.Sold`, отправляет продажи в FastAPI и применяет внешние множители к `MarketSystem`; при недоступности сервера работает офлайн.
- `SaveSystem` — собирает снимки систем через интерфейс `ISaveable`.
- `UIManager` — единственное место, где создаётся Canvas; остальные UI-классы получают ссылки.

### 5.2. `GameContext`

```csharp
public sealed class GameContext
{
    public GameClock Clock;
    public SeasonSystem Seasons;
    public WeatherSystem Weather;
    public Wallet Wallet;
    public MarketSystem Market;
    public FieldManager Fields;
    public VehicleManager Vehicles;
    public PlayerController Player;
    public CameraRig Camera;
    public UIManager UI;
    public SaveSystem Save;
    public OnlineMarketBridge Online;
}
```

Никаких глобальных синглтонов, кроме `Game.Context`; это упрощает тесты и загрузку.

---

## 6. Данные (data-driven)

### 6.1. Файлы

| Файл | Содержимое |
|---|---|
| `crops.json` | культуры, окна посева/уборки, урожайность, норма высева, цена, часы роста, модели стадий |
| `implements.json` | орудия, операция, ширина, рабочая скорость, ёмкость, цена, модель, смещение сцепки |
| `economy.json` | стартовые деньги, рынок, сезонные множители, точки продажи, цены расходников |
| `world.json` | поля, здания, дороги, точки продажи, стартовые позиции |

### 6.2. Пример `crops.json`

```json
{
  "crops": [
    {
      "id": "wheat",
      "displayName": "Пшеница",
      "sowMonths": [9, 10],
      "harvestMonths": [7, 8],
      "growthHours": 72,
      "yieldLPerHa": 8900,
      "seedLPerHa": 308,
      "basePricePer1000L": 1011,
      "requiresPlow": false,
      "isGrass": false,
      "color": "#D8B45A",
      "stageModels": [
        "Models/Crops/Wheat_0",
        "Models/Crops/Wheat_1",
        "Models/Crops/Wheat_2",
        "Models/Crops/Wheat_3",
        "Models/Crops/Wheat_4"
      ]
    }
  ]
}
```

### 6.3. Пример `implements.json`

```json
{
  "implements": [
    {
      "id": "plow",
      "displayName": "Плуг",
      "operation": "Plow",
      "workingWidthM": 3.0,
      "workingSpeedKmh": 8.0,
      "capacityL": 0,
      "price": 3000,
      "modelPath": "Models/Implements/Plow",
      "attachOffset": { "x": 0.0, "y": 0.0, "z": -1.8 }
    }
  ]
}
```

### 6.4. Пример `economy.json`

```json
{
  "startMoney": 25000,
  "dailyDrift": 0.05,
  "minMultiplier": 0.70,
  "maxMultiplier": 1.40,
  "fuelPricePerLiter": 1.2,
  "seasonalMultipliers": {
    "wheat": [1.0, 1.0, 1.0, 1.0],
    "barley": [1.0, 1.0, 1.0, 1.0],
    "canola": [1.0, 1.05, 1.05, 1.0],
    "corn": [1.0, 1.0, 1.0, 1.0],
    "grass": [0.9, 0.9, 0.9, 0.9]
  },
  "sellPoints": [
    { "id": "elevator", "multiplier": 1.0, "accepts": ["wheat", "barley", "canola", "corn"] },
    { "id": "market", "multiplier": 0.9, "accepts": ["wheat", "barley", "canola", "corn", "grass"] },
    { "id": "feedmill", "multiplier": 0.95, "accepts": ["corn", "grass"] }
  ]
}
```

`JsonUtility` не поддерживает словари, поэтому `seasonalMultipliers` лучше хранить массивом записей:

```json
"seasonalMultipliers": [
  { "cropId": "wheat", "multipliers": [1.0, 1.0, 1.0, 1.0] }
]
```

### 6.5. Валидация

`Scripts/Editor/DataValidator.cs`:

- проверяет уникальность `id`;
- проверяет, что `sowMonths`/`harvestMonths` в 1..12;
- проверяет, что модели стадий существуют в `Resources`;
- проверяет, что `workingWidthM > 0`;
- проверяет, что цены > 0;
- логирует ошибки с путём к файлу.

В рантайме `DataLoader` при ошибке подставляет безопасные значения по умолчанию и пишет `Debug.LogError`, но не роняет игру.

---

## 7. Мир

### 7.1. Масштаб

- 1 unit = 1 m.
- Земля 300×300 м; по периметру — процедурный лес и камни.
- Четыре поля:

| Поле | Размер | Площадь |
|---|---:|---:|
| A | 120×80 м | 0.96 га |
| B | 100×72 м | 0.72 га |
| C | 80×60 м | 0.48 га |
| D | 60×40 м | 0.24 га |
| **Итого** | | **2.40 га** |

- Сетка поля 4×4 м.
- Фермерский двор 64×50 м у южного края (`x ±32`, `z −108…−58`): дом, амбар, силос, забор с воротами, стога, точка продажи.
- Дорога `z=25`, подъезд `x=0`.

### 7.2. Генерация

`WorldBuilder`:

1. `TerrainMeshBuilder` — сетка 200×200 вершин (2.5 м) с высотами: плоские поля/двор, холмы по краям, лёгкий шум. Вершинные цвета — 4–5 оттенков зелёного.
2. `RoadBuilder` — плоские меши поверх земли, цвет гравия.
3. `FarmyardBuilder` — бетонная площадка, здания, забор, фонари.
4. `FieldFactory` — создаёт `FieldGrid` + `FieldView` для каждого поля из `world.json`.
5. `PropScatter` — деревья, камни, кусты; избегает полей, дорог и двора.
6. `Lighting` — directional sun, ambient, fog, gradient skybox.

### 7.3. Реализация Stage 3

Фактическая сборка мира в `WorldBuilder`:

1. Земля — плоскость 300×300 м, дорога `z=25` и подъезд `x=0` — плоские меши.
2. `FarmsteadBuilder` — дом, амбар, силос, забор с воротами, вывеска «ФЕРМА», стога.
3. `NatureBuilder` — процедурные деревья, камни, кусты и трава; seeded `Random(20261128)`, обходит поля, дороги и двор.
4. `FieldManager` — 4 поля; `FieldView` рисует текстуру почвы, `CropVisualizer` — instanced-клампы культур.
5. `PlayerFactory` — Farmer вместо капсулы; `PlayerVisual` ведёт `Speed` в Animator; fallback-капсула при отсутствии модели.
6. `SellPoint` — модель силоса, зерновая куча, вывеска «ПРОДАЖА».

Модели грузятся из `Assets/Resources/Models` через `ModelLibrary`: нормализация bottom-center, масштаб по высоте, yaw вокруг world Y, `MeshCollider` для зданий. TerrainMeshBuilder, RoadBuilder, PropScatter и сезонная смена цвета — Stage 6+.

### 7.4. Сезоны и погода

- `SeasonVisuals` меняет цвет земли, листвы и травы через `MaterialPropertyBlock`.
- Зима: белый оверлей земли, снег на крышах, частицы снега.
- Осень: жёлто-оранжевые деревья, листопад.
- Весна: цветущие деревья, лепестки.
- Дождь/гроза: частицы, тёмное небо, туман, звук.
- Ночь: свет фар, окна зданий, синий ambient.

---

## 8. Поле

### 8.1. Классы

| Класс | Ответственность |
|---|---|
| `FieldCell` | struct: состояние, культура, рост, удобрение, сорняки, известь, мульча, каток, гербицид, остаток урожая |
| `FieldGrid` | чистая логика: массив клеток, `Apply`, `Grow`, `Harvest`, `Save`, `Load` |
| `FieldManager` | реестр полей, тик по часам, запросы для HUD/техники |
| `FieldView` | меш поля, текстура почвы |
| `CropVisualizer` | instanced-клампы культур по клеткам и стадиям роста |
| `FieldRenderer` | обновление текстуры и батчей растений (план) |
| `FieldOperations` | enum операций и правила переходов |

### 8.2. Клетка

```csharp
public struct FieldCell
{
    public SoilState Soil;       // Stubble, Plowed, Cultivated, Sown
    public string CropId;
    public float GrowthHours;
    public byte GrowthStage;     // 0..4
    public byte FertStage;       // 0..2
    public float Weeds;          // 0..1
    public byte LimeHarvests;    // 0..3
    public bool Mulched;
    public bool Rolled;
    public bool HerbicideUsed;
    public string LastCropId;
    public float RemainingYieldL;
}
```

### 8.3. Рендер почвы

- `FieldView` создаёт quad-меш с UV 0..1.
- `Texture2D` размером `cellsX × cellsZ`, `FilterMode.Point`.
- Цвет пикселя зависит от состояния: стерня, вспахано, посеяно, сорняки, известь, мульча.
- При изменении клетки обновляется только нужный пиксель; `Apply(false)` раз в кадр.
- Материал — `Unlit/Texture` или `Standard` с шероховатостью 1.0, без бликов.

### 8.4. Рендер растений

- Для каждой клетки — один clump-меш культуры текущей стадии.
- `Graphics.DrawMeshInstanced` батчами до 1023 экземпляров.
- Матрица: позиция центра клетки + случайный поворот/масштаб (seeded by cell index).
- Батчи пересобираются при смене стадии или уборке.
- На дальней дистанции — LOD-билборд или просто цветной квад.

### 8.5. Операции

`FieldGrid.Apply(FieldOperation op, Rect footprint, string cropId, float amount)`:

- вычисляет индексы клеток, попавших в прямоугольник орудия;
- проверяет правила;
- применяет эффект;
- возвращает количество обработанных клеток и причину отказа.

`ImplementController`:

- при опускании создаёт `HashSet<int> touched`;
- каждый `FixedUpdate` считает footprint по ширине и положению;
- применяет операцию к клеткам, которых ещё нет в `touched`;
- при поднятии очищает `touched`.

Это предотвращает многократное удобрение одной клетки за один проход.

### 8.6. Рост

`FieldManager` подписан на `GameClock.OnHour`:

```
factor = SeasonSystem.GrowthFactor(month) * WeatherSystem.GrowthMultiplier;
foreach cell in Sown:
    cell.GrowthHours += factor;
    cell.Weeds = Clamp01(cell.Weeds + 0.008f * factor);
    cell.GrowthStage = Min(4, floor(cell.GrowthHours / (growthHours / 4)));
```

При `GrowthStage == 4` клетка готова. Уборка переводит в `Stubble`, увеличивает `LimeHarvests`, запоминает `LastCropId`.

---

## 9. Техника

### 9.1. Аркадная физика

`VehicleController` (реализовано на Stage 4):

- кинематическое движение без `Rigidbody` и `WheelCollider`;
- `BoxCollider` по корпусу, слой техники 9; прицепы и орудия — слой 11;
- `Tick(dt, throttle, steer)` детерминирован: его вызывают и `Update`, и batchmode-смоук;
- двигатель: скорость плавно ведётся к целевой, ограничение максимальной скорости;
- руление: поворот вокруг Y со скоростью, зависящей от скорости; задний ход — инверсия;
- торможение при отпускании газа и при смене направления;
- препятствия: `Physics.BoxCast` по всем слоям; игнорируются только коллайдеры внутри самой машины и собственные прицеп/орудие;
- предметы слоя 10 не сталкиваются с корпусом слоя 9 через PhysX: `PushUtility` толкает их импульсом, машина теряет скорость;
- прицепы/орудия слоя 11 с предметами слоя 10 сталкиваются обычным PhysX, поэтому сцепленный прицеп продолжает сметать ящики;
- припаркованная техника/прицепы/орудия двигаются `MachineShove` с передачей массы; управляемые и сцепленные машины остаются твёрдыми;
- топливо, износ, снижение мощности до −45 %, `Refuel`/`Repair`/`GetServiceCost`.

Почему не `WheelCollider`: сложная настройка, нестабильность на низкополигональных колёсах, долгая итерация. Кинематическая модель даёт предсказуемое управление, стабильна на плоском ground и пригодна для batchmode-проверок.

### 9.2. Ввод

`VehicleManager`:

- `W/S` — газ/назад;
- `A/D` — руль;
- `Space` — рабочее положение орудия/жатки (опустить/поднять);
- `F` — сесть/выйти;
- `G` — сцепить ближайшее свободное орудие/прицеп или отцепить текущее (только с трактора);
- `V` — следующая культура сеялки;
- `U` — выгрузка бункера комбайна;
- `P` — продажа урожая из прицепа.

### 9.3. Орудия

`ImplementController`:

- определение орудия пока в `VehicleManager`: операция, ширина, смещение, модель;
- состояния: `Lowered`, `Working`;
- при опускании: `FieldGrid.ApplyFootprint` по прямоугольнику ширины захвата;
- повторная обработка клеток за один проход исключается через `HashSet<int>`;
- расход семян/удобрений — из `Wallet`, стоимость зависит от культуры и числа клеток;
- при поднятии — остановка обработки.

### 9.4. Прицеп и груз

`TrailerController`:

- шарнирная сцепка к трактору без `SetParent`: позиция прицепа приклеена к точке сцепки, рыскание следует пружиной с демпфированием;
- одна задняя точка: прицеп и орудие не крепятся одновременно;
- `CargoHold` на 12 000 л;
- `MeasuredSpeedMps` считается по смещению прицепа за кадр и крутит колёса на сцепке;
- `SellPoint` забирает груз прицепа, только если прицеп рядом с точкой;
- визуальная загрузка пока не сделана.

`CargoHold`:

- список партий `{cropId, liters}`;
- capacity;
- `Add`, `Remove`, `TransferTo`.

### 9.5. Комбайн

`CombineHarvester`:

- жатка 6 м, дочерний объект впереди комбайна;
- бункер 5 000 л;
- уборка клеток впереди через `ApplyFootprint`;
- при полном бункере часть урожая теряется, выводится предупреждение;
- выгрузка в прицеп рядом (`U`), продажа — через прицеп на точке (`P`).

### 9.6. Вход/выход

`VehicleManager`:

- `F` рядом с техникой (радиус 6 м) — сесть;
- `F` в технике — выйти в безопасную точку справа/слева от корпуса;
- камера переключает target на технику/игрока;
- игрок скрывается вместе с `CharacterController`;
- `FieldInteraction` отключается на время вождения.

### 9.7. Колёса

`VehicleWheelVisual`:

- у трактора шины и ступицы группируются в пивоты по именам;
- у комбайна и прицепа шинный сабмеш делится на 4 пространственных колеса; к каждому добавляются контрастные спицы, чтобы вращение было видно;
- оси вращения и руля берутся из локальных осей корня машины, а не из повёрнутого FBX-визуала;
- трактор: все колёса крутятся, передние рулят;
- комбайн: все 4 крутятся, задняя пара рулит с `SteerSign = -1`;
- прицеп: все 4 крутятся от `TrailerController.MeasuredSpeedMps`, поэтому работают и на сцепке;
- направление качения проверяется смоуком по маркеру на верху шины: верх колеса должен двигаться к носу машины.

---

## 10. Игрок

- `CharacterController` capsule: radius 0.35, height 1.8.
- Скорость 4 м/с, бег 7 м/с.
- Движение относительно yaw камеры (изометрическая камера).
- Гравитация вручную, без Rigidbody.
- `PlayerInteractor`:
  - `Physics.OverlapSphere` радиус 3 м;
  - ищет `IInteractable` (техника, магазин, точка продажи, орудие);
  - показывает `ContextPrompt`;
  - `F` — взаимодействие.
- В MVP нет ручных инструментов; вся полевая работа — техникой. Серп/ручная уборка — возможное расширение.

---

## 11. Экономика

### 11.1. Кошелёк

`Wallet`:

- `Money` (int);
- `Add`, `Spend`, `CanAfford`;
- события `OnChanged`;
- старт из `economy.json`.

### 11.2. Рынок

`MarketSystem`:

- базовые цены из `crops.json`;
- сезонные множители из `economy.json`;
- ежедневный дрейф `±dailyDrift`, clamp;
- множитель точки продажи;
- событие `OnPricesChanged` для UI.

### 11.3. Магазины

- `SupplyShop`: семена, удобрение, известь, гербицид, топливо.
- `VehicleShop`: тракторы, комбайн, прицеп, орудия.
- `Workshop`: ремонт техники.
- `SellPoint`: приём урожая, множитель, список культур.
- Все магазины — триггеры у зданий; UI открывается по `F`.

### 11.4. Кредиты и земля

Stage 8. `LoanSystem`:

- шаг $5 000;
- ежедневные проценты;
- погашение в любой момент;
- максимальная сумма зависит от сложности.

`LandSystem`:

- покупка полей;
- цена $60 000/га (по источнику, требует проверки);
- поле становится доступным для работы.

### 11.5. Онлайн-рынок (интеграция)

Три компонента образуют один механизм:

```
Unity ── POST /api/sales ──► FastAPI + SQLite ── GET /api/analytics/summary ──► Tkinter
  ▲                               ▲                                              │
  └── GET /api/market/adjustments ┘◄──── POST /api/market/quotes ◄── BeautifulSoup
```

- `SellPoint.Sold` → `OnlineMarketBridge`: очередь в `persistentDataPath/farm3d_online_queue.json`, отправка пачкой, retry, лимит 200 записей.
- `MarketSystem.SetExternalMultipliers`: внешний множитель = котировка / базовая цена, clamp `0.80…1.25`; итог = локальный дрейф × внешний, clamp `0.70…1.40`.
- `Resources/Data/online.json`: `BaseUrl`, `Enabled`, `SyncSeconds`, `TimeoutSeconds`.
- `Bridge/`: FastAPI, SQLite (`sales`, `market_quotes`), Tkinter-аналитик, BeautifulSoup-парсер, matplotlib, pytest и HTTP-смоук. Подробности — `Bridge/README.md`.
- Все сетевые/файловые ошибки обрабатываются локально; в batchmode сеть и очередь отключены, чтобы смоук не оставлял следов.

---

## 12. Время и погода

### 12.1. `GameClock`

```csharp
public sealed class GameClock
{
    public int Year;
    public int Month;      // 1..12
    public int Day;        // 1..daysPerMonth
    public float Hour;     // 0..24, дробный
    public int DaysPerMonth;
    public float SecondsPerHour; // 120
    public float TimeScale;

    public event Action OnHour;
    public event Action OnDay;
    public event Action OnMonth;
    public event Action OnYear;

    public void Tick(float deltaTime);
    public void AdvanceHours(int hours);
    public void AdvanceContinuous(float hours);
    public void SetHour(float hour);
    public void SetMonth(int month);
    public ClockSaveData Capture();
    public void Restore(ClockSaveData data);
}
```

- `GameClockRunner.Update` вызывает `Tick(Time.deltaTime)`.
- `Tick` переводит реальные секунды в дробные игровые часы: `dt * TimeScale / SecondsPerHour`.
- `Hour` дробный: `EnvironmentSystem` и HUD обновляются каждый кадр, без рывков на границе часа.
- `AdvanceContinuous` при пересечении целого часа вызывает `OnHour` ровно один раз, затем проверяет день/месяц/год. Это сохраняет рост культур и автосейв по часам/дням.
- `SetHour`/`SetMonth` меняют время и сезон без событий; используются кнопками панели «Время».
- Один игровой час = 120 реальных секунд; кнопки `+1 час`/`+1 день` прокручивают время мгновенно.

### 12.2. Сезоны

Сезон вычисляется из месяца в `GameClock`:

- `SeasonName` — «Зима/Весна/Лето/Осень»;
- `GrowthFactor` — 1.2 / 1.4 / 0.7 / 0.0 с множителем погоды;
- окна сева/уборки хранятся в `crops.json` и пока информационные;
- кнопки панели «Время» вызывают `SetMonth` и `FieldManager.RefreshVisuals`.

### 12.3. Погода

`EnvironmentSystem`:

- погода детерминирована от года/месяца/дня/часа, без отдельного сохранения;
- `CurrentWeather`: ясно, облачно, дождь, туман, снег;
- `SetWeather(weather)` включает ручной режим до `UseAutomaticWeather()`;
- `GrowthMultiplier` пишется в `GameClock.WeatherGrowthMultiplier`;
- визуал: солнце/амбиент/туман по времени суток, сезонные цвета земли и листвы, частицы дождя и снега;
- панель «Время» показывает текущий режим: «(вручную)» или «(авто)».

---

## 13. UI

### 13.1. Создание

`UIManager.Create()`:

- `EventSystem` + `StandaloneInputModule`;
- `Canvas` (Screen Space Overlay);
- `CanvasScaler` 1920×1080, match 0.5;
- `GraphicRaycaster`;
- `TMPFontProvider` — шрифт с кириллицей;
- HUD, меню, тосты.

### 13.2. Шрифт и кириллица

TMP default font может не содержать кириллицу. Решение:

```csharp
Font osFont = Font.CreateDynamicFontFromOSFont(
    new[] { "Segoe UI", "Arial", "Tahoma" }, 18);
TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(osFont);
```

- На Windows это даёт кириллицу без скачивания `.ttf` (скачивание шрифтов не входит в разрешённые расширения).
- Если шрифт не найден — fallback на `TMP_Settings.defaultFontAsset` и предупреждение в лог.
- Проверка кириллицы — в Stage 1.

### 13.3. Экраны

| Экран | Содержимое |
|---|---|
| HUD | деньги, дата, время, погода, скорость, топливо, износ, культура/орудие, поле; компактные карточки без координат, FPS и стрелочного спидометра |
| ContextPrompt | «F — сесть», «F — открыть магазин», «F — продать» |
| ShopUI | вкладки: семена, удобрения, техника, орудия |
| SellUI | список культур, литры, цена, итог |
| CalendarUI/«Время» | 12 месяцев, окна посева/уборки, время, погода и сезон |
| HelpUI | управление, шпаргалка |
| SaveUI | 3 слота, Save/Load/New/Restart |
| MapUI | схема полей, техника, магазины, игрок |
| ToastQueue | до 3 сообщений |
| SettingsUI | громкость, качество, fullscreen |

### 13.4. Стиль

- Низкополигональный UI: плоские панели, 2–3 акцентных цвета, скругления 4 px.
- Тёмная полупрозрачная подложка, светлый текст.
- Крупные цифры денег/скорости.
- Русский текст; код и комментарии — английские.

---

## 14. Камера

`CameraRig`:

```
CameraRig (pivot at focus)
└── Camera (orthographic, local offset)
```

Параметры:

| Параметр | Значение |
|---|---|
| Pitch | 30° |
| Yaw | 45° |
| Distance | 80 м |
| Orthographic Size | 14 (старт), 5–25 |
| Follow Smooth | 0.2 с |
| Rotate Step | 90° (Q/E) |
| Pan | средняя кнопка мыши, стрелки |
| Recenter | C |
| Zoom | колесо мыши |

Поведение:

- Камера следует за игроком или активной техникой.
- Средняя кнопка/стрелки создают временное смещение фокуса; через 2.5 с без ввода камера возвращается к цели (как в 2D).
- `C` — мгновенный возврат.
- Q/E — плавный поворот yaw на 90°.
- Зум — плавное изменение orthographic size.
- Ограничение по границам мира.
- Если курсор над UI — панорамирование/зум не работают.

---

## 15. Сохранения

### 15.1. Формат

`SaveData` (JSON, версия 1):

```json
{
  "version": 1,
  "slot": 1,
  "clock": { "year": 1, "month": 3, "day": 1, "hour": 6.0, "timeScale": 1 },
  "wallet": { "money": 25000 },
  "market": { "multipliers": [1.0, 1.0, 1.0, 1.0, 1.0] },
  "fields": [
    {
      "id": "field_a",
      "cells": [
        { "soil": 3, "crop": "wheat", "growth": 12.5, "stage": 1, "fert": 0, "weeds": 0.1, "lime": 0, "mulched": false, "rolled": true, "herb": false, "last": "barley", "remaining": 0 }
      ]
    }
  ],
  "vehicles": [],
  "player": { "x": 0, "y": 0, "z": 0, "yaw": 0, "inVehicle": false },
  "settings": { "masterVolume": 1.0, "quality": 2 }
}
```

### 15.2. Путь и слоты

- `Application.persistentDataPath/saves/slot1.json`, `slot2.json`, `slot3.json`.
- `slot1.json.bak` — предыдущая версия.
- Автосейв: при выходе, при смене дня, после крупной покупки.
- Ручной: `F5` / `F9`.

### 15.3. Надёжность

- Запись через временный файл + `File.Replace` (атомарно).
- `try/catch` вокруг чтения/записи.
- Если файл повреждён — попытка `.bak`, затем новый старт с сообщением.
- Версия сохраняется; `SaveMigrator` добавляет поля по умолчанию.
- Поля сохраняются плоским массивом, чтобы не зависеть от порядка клеток.

---

## 16. Управление

| Клавиша | Действие |
|---|---|
| `W A S D` | движение / газ / руль |
| `Shift` | бег / ускорение |
| `Q` / `E` | поворот камеры на 90° |
| `C` | вернуть камеру к цели |
| `F` | взаимодействие: сесть/выйти, магазин, продажа |
| `Space` | опустить/поднять орудие; ручник |
| `R` | следующая культура (пешком) |
| `V` | следующая культура для сеялки |
| `G` | сцепить/отцепить орудие или прицеп (трактор) |
| `1–4` | инструмент Stage 2: плуг / сеялка / удобрение / уборка |
| `T` | +1 игровой час (отладка Stage 2; позже календарь) |
| `Y` / `Shift+Y` | +1 день / следующий день |
| `H` | сервис техники: заправка и ремонт |
| `B` | магазин техники |
| `J` | рынок зерна |
| `K` | календарь |
| `M` | карта |
| `F1` | помощь |
| `F3` / `Esc` | сохранения (3 слота) |
| `F5` / `F9` | быстрое сохранение / загрузка выбранного слота |
| `F11` | полный экран |
| `Esc` | закрыть UI / пауза |
| Колесо мыши | зум |
| Средняя кнопка / стрелки | панорамирование |

**Отличие от 2D:** `E` теперь поворот камеры, поэтому взаимодействие на `F`. Это следствие требования Q/E.

**Stage 5:** помощь вынесена на `F1`, потому что `H` занят сервисом техники из Stage 4. Магазин, рынок, календарь и сохранения получили отдельные клавиши `B`, `J`, `K`, `F3`; `F5`/`F9` работают с выбранным ручным слотом.

---

## 17. Производительность

### 17.1. Бюджеты

| Показатель | Цель |
|---|---|
| FPS | 60 при 1920×1080 |
| Видимые треугольники | < 150 000 |
| Draw calls | < 500 |
| Проп | ≤ 500 трис |
| Здание | ≤ 3 000 трис |
| Техника | ≤ 5 000 трис |
| Орудие | ≤ 2 000 трис |
| Растение (clump) | ≤ 300 трис |
| Текстура | ≤ 1024×1024, палитра 256 |
| Материалов на модель | 1, максимум 2 |

### 17.2. Приёмы

- GPU instancing для растений.
- Static batching для зданий и заборов.
- Один материал на пакет моделей (палитра).
- LOD для деревьев (2 уровня) и, при необходимости, для зданий.
- Тени: directional, shadow distance 150 м, cascade 2.
- Без real-time GI; ambient + directional.
- Кроп-текстура поля обновляется точечно, не каждый кадр.
- Профилировать `Profiler` и `Frame Debugger` на Stage 4/8.

---

## 18. Проверки и тесты

### 18.1. Компиляция

После каждого этапа:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -quit `
  -projectPath "C:\kawwi\farm3dclod" `
  -logFile "C:\kawwi\farm3dclod\build_log.txt"
```

Проверить:

- нет `error CS...`;
- нет `Exception` при импорте;
- `build_log.txt` заканчивается успешным выходом.

### 18.2. Данные

`Tools/Farm3D/Validate Data`:

- проверяет JSON;
- проверяет ссылки на модели;
- проверяет бюджеты трис (через `AssetBudgetChecker`).

### 18.3. Playmode smoke test

На Stage 2+:

1. Запустить `Main`.
2. Проверить, что `GameRoot` создан, HUD виден, камера следует.
3. Вспахать, посеять, удобрить, убрать, продать.
4. Сохранить, выйти, загрузить, проверить состояние.
5. Проверить логи на ошибки.

### 18.4. Визуальная проверка

- Скриншот 1920×1080.
- Проверить кириллицу в TMP.
- Проверить, что модели не проваливаются и не висят.
- Проверить тени и z-fighting полей.

---

## 19. Дорожная карта этапов

### Stage 1 — каркас проекта

- Создать Unity-проект в `C:\kawwi\farm3dclod`.
- Настроить Built-in, Linear, Old Input.
- Папки, `Main` сцена с `Bootstrap` и `PreviewWorld`.
- `Bootstrap` создаёт свет, землю-плейсхолдер, капсулу игрока, камеру, HUD-заглушку.
- TMP + кириллица.
- Batchmode-компиляция без ошибок.
- `PROGRESS.md`.

**Готово, если:** Play показывает землю, капсулу, камеру; HUD с русским текстом; 0 `error CS`.

### Stage 2 — вертикальный срез на примитивах

- `FieldGrid`, `FieldView` с цветной текстурой.
- Плуг, сеялка, удобрение, уборка, продажа — на кубах/капсулах.
- `GameClock`, `SeasonSystem`, `MarketSystem`, `Wallet`.
- HUD с деньгами/датой/полем.
- Сохранение/загрузка (минимум).

**Готово, если:** полный цикл «вспахать → посеять → удобрить → убрать → продать» проходится за 5–10 минут.

### Stage 3 — ассеты и мир — ✅ реализовано

- Импортированы House, OpenBarn, Silo, Wheat, Corn, Farmer; Corn decimate 734 → 470.
- Фермерский двор, забор с воротами, вывеска, стога, точка продажи с силосом.
- Farmer с Idle/Walk/Run; generic avatar в рантайме.
- Клампы культур через `Graphics.DrawMeshInstanced`; процедурная природа.
- Коллизии: 119 коллайдеров; `ASSETS.md` обновлён.

**Готово, если:** мир выглядит как low-poly farm, цикл Stage 2 работает, бюджеты соблюдены, 0 `error CS`.

### Stage 4 — техника и орудия ✅

- Трактор, комбайн, прицеп, орудия.
- Аркадная физика, сцепка, опускание, ширина захвата.
- Бункер/прицеп, разгрузка, продажа.
- Топливо, износ, ремонт.

**Готово, если:** можно проехать, вспахать, посеять, убрать комбайном и продать с прицепа. — **выполнено на Stage 4: смоук `vehicles=True vehicleCycle=True`.**

### Stage 5 — экономика и UI

- Магазины, рынок, календарь, помощь, карта.
- 3 слота сохранений, автосейв.
- Баланс стартового набора.
- Кредиты/земля — по желанию.

**Готово, если:** игрок может купить технику, продать урожай, сохраниться/загрузиться.

### Stage 6 — сезоны, погода, звук

- Визуальные сезоны, снег, дождь, освещение.
- Звуки техники, шагов, UI.
- Частицы уборки/пыли.

**Готово, если:** сезоны и погода видны и влияют на рост/уборку.

### Stage 7 — животные

- Коровник, пастбище, коровы, куры.
- Корм, вода, солома, продукция, продажа.
- UI животноводства.

**Готово, если:** животные дают ежедневный доход и требуют ресурсов.

### Stage 8 — контракты, производство, оптимизация

- Контракты, доска заказов, награды.
- Одно производство (элевейтор/корм).
- Кредиты/земля.
- Профилирование, билд Windows, финальный smoke-test.

**Готово, если:** есть вторичный цикл дохода, билд запускается, 60 FPS, сохранения работают.

---

## 20. Риски и меры

| Риск | Вероятность | Мера |
|---|---|---|
| Unity batchmode требует лицензию/активацию | Средняя | Проверить в Stage 1; при необходимости открыть Hub вручную. |
| TMP без кириллицы | Высокая | `TMPFontProvider` с системным шрифтом; проверить в Stage 1. |
| GLB не импортируется | Высокая | Конвертировать в FBX через Blender headless. |
| Quaternius Drive недоступен | Средняя | Fallback: Poly Pizza, Kenney, custom Blender. |
| Модели превышают бюджеты | Средняя | Decimate в Blender, `AssetBudgetChecker`. |
| Физика трактора нестабильна | Средняя | Аркадная модель, тесты на Stage 4. |
| Поле тормозит | Средняя | Текстура + instancing, батчи, LOD. |
| Слишком большой объём MVP | Высокая | Строгие этапы, животные/контракты только после Stage 6. |
| Сохранения ломаются при обновлении | Средняя | Версия + мигратор + `.bak`. |
| Скачивание ассетов блокируется | Средняя | Только CC0/CC-BY, без логина; fallback. |

---

## 21. Соглашения по коду

- Код и комментарии — **на английском**; UI-текст — на русском.
- Типы, методы, свойства — `PascalCase`; приватные поля — `_camelCase`; локальные — `camelCase`.
- Один класс — один файл, желательно < 300 строк.
- Без `FindObjectOfType` в `Update`; только реестры и ссылки.
- Без ручных патчей DLL и без зависимости от сериализационного layout сцены.
- Данные — `[Serializable]` DTO + `JsonUtility`.
- События вместо опроса состояния, где возможно.
- Проверки на `null` и логирование ошибок с контекстом.
- Никаких `Resources.Load` в горячем цикле; кэшировать.
- Все игровые числа — в JSON, а не в коде, кроме констант рендера/физики.

---

## 22. Критерии приёмки Stage 0

- [x] Проанализирован 2D-прототип.
- [x] Исследованы механики FS25 с источниками.
- [x] Выбраны и проверены инструменты (Unity, Blender).
- [x] Составлен план ассетов с лицензиями.
- [x] Описана архитектура и дорожная карта.
- [x] Созданы `2D_ANALYSIS.md`, `MECHANICS.md`, `ARCHITECTURE.md`, `ASSETS_PLAN.md`, `ASSETS.md`, `PROGRESS.md`.
- [ ] Компиляция Unity — **не применимо на Stage 0**: проект ещё не создан. Будет выполнена на Stage 1.
