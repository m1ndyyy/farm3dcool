# HANDOFF.md — передача проекта Farm3D Low-Poly

Обновлено: 20.12.2026.
Текущий этап: **Stage 8 проверен, Stage 9 завершён и доведён по LOD; Stage 10 — плотные культуры (реализовано, runtime-проверка заблокирована лицензией Unity).** Закрыты оставшиеся низкополигональные пропсы (33 объекта: дороги/двор, магазин, СТО, склад, площадки сбыта и указатели; `LowPolyProps.SpawnModel`, капсульные коллайдеры бака и башни мельницы; один `MeshRenderer` на объект), отсечение природы по камере (`NatureRenderCuller`, 176 батчей, дистанция 210 м; с 20.12.2026 — покадрово после `CameraRig`, по bounds, с плавным затуханием альфы на 175–210 м и возвратом рендереров в кадр) и дистанционный LOD техники (`VehicleRenderLod`: детали до 95 м, тени до 65 м; с 20.12.2026 обновляется каждый кадр без таймера 0,2 с; меняются только `Renderer.enabled` и режим теней), глобальное скрытие всего интерфейса на `F4` (`H` остался частичным переключателем оверлея HUD; открытые панели и меню не закрываются и восстанавливаются как были), баланс топлива/износа/цен/объёмов (§17.11–17.16). Stage 10: культуры стали плотнее и разнообразнее — 2–3 разнесённых кластера по 3–4 растения в клетке (6–12 кустов вместо 3), детерминированный разброс позиций/высоты/ширины/наклона, два оттенка мягкими пятнами по полю, батчи режутся по 1023 инстанса; дальний LOD (`orthographicSize >= 19`) оставляет 1 увеличенный куст на кластер. Бейдж обновлён на `STAGE 9 · ПОЛИРОВКА` (HUD и меню, версия `v1.0`). Ранее подтверждённое сохранено: непрерывная тихая петля двигателя (`tail=0,94 min=0,89`), фоновая музыка, один белый шнек (`-90°` → `0°` → `-90°`), зерно в прицепе от пола (`y=0,98`), отцеп на скорости и задним ходом без застревания, прозрачные перекрывающие здания, сейвы v3. Проверки 19.12.2026 на `4372a45`: `FARM3D_BUILD_OK` (0 ошибок, 0 предупреждений), `FARM3D_SMOKE_OK` (`propMesh=True[props=33 tankCapsule=True towerCapsule=True millFade=True]`, `landSignModel=True`, `optimization=True[natureBatches=176/176 instancing=True crop=chunks=4 cells=600 inst=1800 farInst=600 culled=3 nearVis=1 nearInst=768 farVis=4 farDraw=600 farLod=True natureCull=[renderers=176 far=0/176 partial=48/128 restored=176/176] vehicleLod=[attached=True combine=True details=8/29 near=True mid=True far=130/21 state=True restored=True]]`, `hud=True uiF4=True[help=True hint=True h=True/True f4=True/True wrapper=True/True keepH=True/True] uiF4Panel=True uiF4Menu=True`, `audio=True[clips=14 tail=0,94 min=0,89 music=True]`, `vFuel=259,1`). Проверки 20.12.2026: компиляция `dotnet build tools/compilecheck/Editor.csproj` (Unity SDK) — 0 ошибок, 0 предупреждений; batchmode smoke не запущен — Unity не находит лицензию (`exit=198`), ожидаемые токены и статус — в `PROGRESS.md` §17.17. Логи прошлых прогонов: `stage9_build_log.txt`, `stage9_smoke_log.txt`.
Проект: `C:\kawwi\farm3dclod`, Unity `6000.6.12f1`, Built-in, Linear, Old Input.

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
| 6 | Покупка земли C/D, кредит 100 000 руб. под 0,5 %/день, финансовый журнал, панель `O`, сейвы v2 |
| 7 | Склад 200 000 л, три точки сбыта (ферма/элеватор/мельница), дневная просадка цены от объёма, вкладка «Склад», сейвы v3, фото в меню, разворот мельницы |
| 8 | Экран слотов v3, миграции v1/v2 → v3, автосейв по дню/таймеру/выходу, бэкапы, подтверждение загрузки, износ от ударов |
| 9 | Процедурный звук, плавные крыши и прозрачные перекрывающие здания; остались модели, оптимизация и баланс |

Ключевые цифры Stage 6: поля C и D продаются за 29 000 и 14 000 руб. (60 000 руб./га); кредит в смоуке `debt=53 090`; панель `O` с землёй, кредитом и отчётом; сейвы версии 2 с миграцией v1; Stage 2/4/5-циклы не сломаны.

### Stage 6 — земля, кредит, финансы

| Файл | Назначение |
|---|---|
| `Economy/LandSystem.cs` | Поля A/B — стартовые, C/D продаются; таблички «ПРОДАЁТСЯ», `TryBuy`, автосейв |
| `Economy/LoanSystem.cs` | Лимит 100 000 руб., 0,5 %/день с капитализацией, `Borrow`/`Repay`/`RepayAll` |
| `Economy/FinanceSystem.cs` | Журнал по 12 категориям и по дням (60 дней) |
| `Fields/FieldGrid.IsOwned` | Работы на некупленной земле заблокированы в ручном, тракторном и комбайновом режимах |
| `UI/GamePanels.cs` | Панель `O`: участки, кредит, отчёт за 7 дней, итоги по категориям, чистый капитал |
| `Core/SaveData.cs`, `SaveSystem.cs` | Версия 2: `OwnedFieldIds`, `Loan`, `Finance`; миграция v1 (все поля в собственности) |

Проверено на Unity `6000.6.12f1`: `FARM3D_BUILD_OK` (0 ошибок, 0 предупреждений), `FARM3D_SMOKE_OK` с `land=True loan=True finance=True saves=True autosave=True`, 0 исключений. Логи: `stage6_build_log.txt`, `stage6_smoke_log.txt`.

Ограничения Stage 6: аренды земли нет (только покупка); окна сева/уборки информационные; ставка 0,5 %/день — балансная оценка.

### Stage 7.3 — склад и три точки сбыта (12.12.2026)

| Файл | Назначение |
|---|---|
| `Economy/GrainStorage.cs` | Хранение по культурам, приём/выдача, `Capture`/`Restore`, 200 000 л |
| `Economy/StoragePoint.cs` | Силос `(18, 0, -90)`, радиус 8 м; прицеп в радиусе 24 м или груз игрока; перегрузка только пешком |
| `Economy/SellPoint.cs` | Ферма `(0, -85)` ×0,90 / элеватор `(-42, -120)` ×0,84 / мельница `(42, -120)` ×1,06; дневной объём и просадка цены |
| `UI/GamePanels.cs` | Десятая вкладка «Склад» (`I`), сравнение трёх цен на рынке, маркеры и легенда карты |
| `Vehicles/VehicleManager.cs` | Все прицепы зарегистрированы во всех точках, продажа на ближайшей |
| `Integration/OnlineMarketBridge.cs` | Подписка на продажи каждой точки |
| `Core/SaveData.cs`, `Core/SaveSystem.cs` | Версия 3: склад и продажи за день; миграция v1/v2 |
| `Editor/MainSceneBuilder.cs` | Смоук склада, цен, сброса дня и сохранений v3 |

Цена = рыночная база × множитель точки × `1 − чувствительность × V / (V + мягкий объём)`, но не ниже 0,35. Мягкие объёмы: ферма 40 000 л (0,50), элеватор 120 000 л (0,25), мельница 10 000 л (0,80). Мельница выгодна на малой партии, элеватор — на большой; объёмы сбрасываются на новый день.

Полировка: мельница собрана под пивотом `Mill Body` с поворотом `-90°` (дверь и лопасти смотрят в `-X`); в главном меню фон — нативный рендер стартовой фермы 2040×1076 (`Scripts/Editor/MenuBackdropSnapshot.cs`), он заполняет экран через `AspectRatioFitter.EnvelopeParent`, процедурный `MenuBackdrop` остаётся fallback. PNG импортирован uncompressed (no mipmaps/NPOT), чтобы не было блоков DXT на 1080p; исходный скриншот 1020×538 сохранён в `Screenshots/main_menu_photo_source.png`.

Подробности, ограничения и команды: `PROGRESS.md`, раздел 15. Снимки: `Screenshots/stage7_warehouse.png`, `stage7_sales.png`, `stage7_mill.png`, `stage7_main_menu.png`.

### Stage 8 — сохранения, загрузка и износ от ударов (13.12.2026)

| Файл | Назначение |
|---|---|
| `Core/SaveSystem.cs` | JSON v3, слоты 0–3, атомарная запись `.tmp`, `.bak`, миграции v1/v2 → v3 |
| `Core/SaveManager.cs` | Автосейв по дню/таймеру (180 с)/выходу, `AutoSaveStatusText` с обратным отсчётом, пауза в меню |
| `Core/Game.cs` | `Game.Load` восстанавливает склад, продажи, технику, поля, кредит, финансы, игрока и камеру |
| `UI/GamePanels.cs` | Экран слотов с подтверждением перезаписи, удаления и загрузки; быстрый слот; подписи версий |
| `UI/HUD.cs`, `UI/MainMenu.cs` | Бейдж `STAGE 8 · СОХРАНЕНИЯ`, иконка сохранения, версия `v0.9` |
| `Vehicles/VehicleController.cs` | `ApplyImpactWear`: 0–0,9 % на малой скорости, до 15 % на полной, кулдаун 1,2 с |
| `Vehicles/VehicleManager.cs` | Тост «Удар! Износ +…» |

Ограничения: погода и настройка автосейва не пишутся в сейв; старый файл остаётся своей версии на диске до следующей записи. Подробности: `PROGRESS.md`, раздел 16. Снимок: `Screenshots/stage8_saves.png`.

### Stage 9 — звук, плавная крыша СТО и прозрачные здания (14–17.12.2026)

| Файл | Назначение |
|---|---|
| `Core/AudioLibrary.cs` | Процедурные клипы; петли без паузы на стыке, двигатель и музыка — точные периодические сигналы |
| `Core/AudioSystem.cs` | Микс двигателя/жатки/орудий/зерна/погоды/музыки, `PlayService`, клики, проверка `EngineTailRatio`/`EngineMinRatio` |
| `Core/HangarRoofFade.cs` | `Configure(Renderer[], …)` для крыши и балки СТО; общий `FadeMaterial`; пропуск корней с `BuildingOcclusionFade` |
| `Core/FadeMaterial.cs` | Прозрачная копия материала Standard и плавная альфа без изменения исходного материала |
| `Core/BuildingOcclusionFade.cs` | Прозрачность перекрывающих зданий по лучу камеры к фокусу: дом, амбар, силосы, офис, мельница; TMP-подписи не трогает |
| `Core/LowPolyMeshBuilder.cs` | Плоскогранный сборщик мешей: коробка, фаска, сужающийся блок, тело вращения; несколько сабмешей на один меш |
| `Core/LowPolyProps.cs` | Кэшируемые модели забора, вывески «ФЕРМА» и тюка сена; `SpawnVisual` — один `MeshFilter`/`MeshRenderer` |
| `Core/FarmsteadBuilder.cs` | `Fence`/`Farm Sign`/`Hay Bales` на низкополигональных мешах вместо примитивов, коллайдеры/масса/подписи сохранены |
| `Core/MeshBatchBuilder.cs` | `MeshBatchSource` кэширует вершины/нормали/треугольники, `MeshBatchBuilder` склеивает трансформированные копии в один меш (нормали через inverse-transpose) |
| `Core/NatureBuilder.cs` | 684 части природы свёрнуты в 176 кэшируемых батчей по материалу/категории/теням в чанках 48 м; корни, позиции, RNG, коллайдеры и массы сохранены; трава не пишет тени |
| `Core/Palette.cs` | `enableInstancing = true` у общих материалов палитры |
| `Fields/CropVisualizer.cs` | Чанки 16×16 клеток с кэшем матриц и bounds, отсечение по фрустуму `Camera.main`; с 20.12.2026 (Stage 10) — 2–3 кластера по 3–4 растения на клетку (6–12 кустов), разброс позиций/высоты/ширины/наклона, два оттенка мягкими пятнами, батчи по `MaxBatch=1023`, дальний LOD 1 увеличенный куст на кластер при `orthographicSize ≥ 19`; `RefreshNow` в edit-mode рисует все чанки для снимков |
| `Editor/OptimizationProbe.cs` | Пункт меню `Tools/Farm3D/Optimization Probe`, лог `FARM3D_OPT_PROBE` с рендерерами, батчами природы и draw-вызовами культур near/far |
| `Vehicles/ServiceStation.cs` | Крыша СТО плавно уходит в альфу 0,14 вместо резкого `SetActive` |
| `Vehicles/GrainAuger.cs` | Один белый процедурный шнек на левой кромке бункера по центру: `BuildPipe` — труба радиусом 0,16 м и длиной 2,25 м (10 сегментов) с тёмными соплом и шарниром, пивот local `(-1,15; 2,615; -0,55)`; жёлтая рейка-заготовка и её тёмный торец вырезаются из копии меша FBX; в покое `-90°` — назад вдоль кромки, на выгрузке `0°` — на 90° влево к прицепу, затем возврат; `DarkenHeaderReel` затемняет мотовило жатки |
| `Vehicles/VehicleManager.cs` | Звуки сервиса, сцепки/отцепа, ошибок и продажи с прицепа |
| `Vehicles/TrailerController.cs`, `Vehicles/ImplementController.cs` | `Detach` регистрирует корпус для направленного игнора, пока трактор не выедет из пересечения |
| `Vehicles/TrailerGrainVisual.cs` | Насыпь в кузове растёт от найденного пола: горизонтальные грани (`abs(normal.y) > 0,7`) внутри кольца стен суммируются по полосам 0,02 м, берётся самая высокая полоса с площадью ≥ 50% от максимума (верх пола 0,96 м); `FloorY`/`BedTopY`/`BedCenter` для смоука и снимков |
| `Vehicles/VehicleController.cs` | Направленный игнор отцепленного корпуса: выезд из пересечения разрешён, движение глубже блокируется; снимается при повторной сцепке или отъезде на 2,5 м |
| `Economy/ShopSystem.cs`, `Economy/SellPoint.cs` | Подтверждение покупки, ошибка при нехватке денег, звук продажи |
| `Core/SaveManager.cs`, `UI/GamePanels.cs` | Сохранение/загрузка, клики кнопок, покупка земли |
| `Editor/MainSceneBuilder.cs` | Смоук шнека (`angle=0` на выгрузке, `-90` в покое), музыки (`clips=14`), отцепа на скорости, отцепа со сдачей назад и выездом на 60 fps, тарана, `propModels` (6 секций забора, вывеска с 2 материалами, 3 тюка с 2 сабмешами) и `buildingFade` (офис скрывается, восстанавливается, TMP-подписи не в целях), а также `grainFloor` (низ зерна в 0,80–1,30 м, `y=0,98`) |

Причина провала двигателя: старый `CrossfadeLoop` гасил последнюю восьмую клипа в ноль, поэтому каждый оборот 2,4-секундной петли давал паузу. Теперь двигатель собран из гармоник и низкого шума с целым числом периодов, петля 4 с, кроссфейд не нужен; громкость снижена до 0,09–0,22. `EngineTailRatio` и `EngineMinRatio` подтверждают ровный уровень. Смоук: `audio=True[clips=14 tail=0,94 min=0,89 music=True]`, `detachRev=True[back=0,06 fwd=23,8 after=10,6]`, `canopy=[hidden=True restored=True]`, `buildingFade=True[officeTargets=9 hidden=True restored=True labels=True alpha=1,00]`, Stage 8 флаги все `True`. Логи: `stage9_build_log.txt`, `stage9_smoke_log.txt`; снимки шнека: `Screenshots/combine_*.png`.

Итерация 14.12.2026 (4 пункта):

- **Двигатель**: непрерывная петля 4 с без затухания на стыке и без секундных провалов; громкость снижена, мастер-громкость действует на все каналы.
- **Музыка**: процедурная петля 24 с (C–Am–F–G, бас/пэд/арпеджио), отдельный `AudioSource` на 0,14, mute и общая громкость.
- **Шнек**: один шнек на левой кромке бункера по центру. Жёлтая труба-заготовка и её тёмный торец вырезаются из копии меша FBX, процедурная труба в покое развёрнута назад и лежит вдоль кромки; при выгрузке поворачивается на 90° влево к прицепу (сторона — по локальной X цели, по умолчанию левый борт); струя идёт из сопла на конце повёрнутой трубы. Смоук ставит прицеп в 4 м слева и проверяет `-90°` → `0°` → `-90°`.
- **Отцеп**: при unhitch корпус прицепа/орудия получает направленный игнор. Пока корпус пересекается с шасси, трактор может выехать из пересечения, но не может шагнуть глубже; после выезда и отъезда на 2,5 м игнор снимается. Повторная сцепка снимает его сразу, таран по-прежнему работает (`shove=True`), а сдача назад больше не оставляет трактор застрявшим (`detachRev=True[back=0,06 fwd=23,8 after=10,6]`).

Итерация 17.12.2026:

- **Прозрачные здания**: `FadeMaterial` и `BuildingOcclusionFade` навешены на `Farm House`, `Open Barn`, `Farm Silo`, `Shop Office`, `Elevator Silo A/B` и `Mill Body` (включая fallback-силос). Луч от ортокамеры к фокусу проверяется по AABB; при перекрытии материалы плавно уходят в альфу 0,18, затем возвращаются исходные. Подписи `WorldLabel` (TMP) исключены из целей; `HangarRoofFade` ангаров и СТО работает по-прежнему и использует общий хелпер. Смоук: `buildingFade=True[officeTargets=9 hidden=True restored=True labels=True alpha=1,00]`, `hangarRoof=True`, `canopy=[hidden=True restored=True alpha=1,00]`.
- **Пропсы фермы**: Blender в окружении не установлен, поэтому забор (6 пролётов), вывеска «ФЕРМА» и 3 тюка сена собраны процедурными плоскогранными мешами через `LowPolyMeshBuilder`/`LowPolyProps` и кэшируются. У каждого пролёта один `MeshRenderer` и один `BoxCollider`; вывеска — 1 меш (2 сабмеша) + 3 отдельных коллайдера; тюк — визуальный меш `Straw` (2 сабмеша) и прежний выпуклый `MeshCollider` 1,2³ м. Смоук: `propModels=True[fence=6 sign=True bales=3]`.
- **Оптимизация (обновлено 20.12.2026, см. Stage 10 ниже)**: `MeshBatchBuilder`/`MeshBatchSource` склеивают части природы в 176 кэшируемых батчей вместо 684 рендереров (чанки 48 м, нормали через inverse-transpose, трава без теней). У материалов `Palette` и культур включён инстансинг. `CropVisualizer` кэширует матрицы по чанкам 16×16 клеток и режет их по `MaxBatch=1023`, в `LateUpdate` отсекает чанки по фрустуму и при `orthographicSize ≥ 19` оставляет 1 увеличенный куст на кластер; `RefreshNow` в edit-mode рисует все чанки для снимков. Прежние числа на `4372a45` (3 куста/клетка, 1 цвет): `cropChunks=4 cropInstances=1800 cropFarInstances=600 nearDrawnInstances=1800 farInstances=600`; новые ожидаемые — в Stage 10 ниже.

- **Баланс износа**: при 100% износа мощность `1 → 0.5` (было `0.55`) — максимальная скорость вперёд/назад падает вдвое, техника едет примерно в два раза медленнее; текст презентации обновлён на «минус 50 процентов».

Итерация 18.12.2026:

- **Шнек как на фото**: `GrainAuger.BuildPipe` строит белую трубу (радиус 0,16 м, длина 2,25 м, 10 сегментов) с тёмными колпачком-соплом и шарниром на пивоте local `(-1,15; 2,615; -0,55)`. В покое `-90°` — лежит назад вдоль левой кромки бункера за кабиной (сопло local `z=-2,80`), при выгрузке `0°` — поворот на 90° влево над прицепом (сопло local `x=-3,40; z=-0,55`), после выгрузки возвращается (`stowed=True`). Жёлтая рейка-заготовка и тёмный торец по-прежнему вырезаются из копии меша FBX (`removed combine model auger rail`). `DarkenHeaderReel` затемняет материалы `Metal` мотовила жатки до `(0,30, 0,31, 0,32)`, чтобы мотовило не читалось вторым шнеком. Смоук: `auger=True`, `-90° → 0° → -90°`, `over=True`, `drops=16`.
- **Зерно в прицепе на полу кузова**: `TrailerGrainVisual` ищет пол по горизонтальным граням (`|normal.y| > 0,7`) внутри кольца стен: площадь суммируется по полосам 0,02 м, выбирается самая высокая полоса с площадью ≥ 50% от максимальной → верх пола 0,96 м (полоса 0,98), а не шасси 0,54–0,76. Старый поиск по нижней вершине оставлен fallback'ом. Добавлены `FloorY`/`BedTopY`/`BedCenter`; смоук `grainFloorOk` требует `FloorY` в 0,80–1,30 м и входит в `vehicleCycleOk`; лог `grain=True/True grainFloor=True[y=0,98]`.
- **Снимки**: `Stage5Snapshot` для крупного плана зерна переставляет прицеп на открытую дорогу `(0, 0, -40)` и фокусируется по `Grain.BedCenter`; обновлены `stage5_grain.png`, `stage7_auger*.png`. Проверки: `FARM3D_BUILD_OK` (0/0), `FARM3D_SMOKE_OK`, `FARM3D_STAGE5_SNAPSHOT_OK` (логи `stage9_build_log.txt`, `stage9_smoke_log.txt`, `snapshot_log.txt`).

Остаток Stage 9 на 19.12.2026: дорога/указатели/мелкие пропсы (склад, СТО, магазин, площадки сбыта), оставшаяся оптимизация (дистанции отрисовки и LOD техники), баланс цен/топлива/объёмов после Play-теста. На 20.12.2026 Stage 9 закрыт, LOD доведён (см. ниже).

### Stage 10 — плотные культуры и доводка LOD (20.12.2026)

| Файл | Что сделано |
|---|---|
| `Core/NatureRenderCuller.cs` | Покадровый `LateUpdate` (`DefaultExecutionOrder(100)`, после `CameraRig`) вместо обновления раз в 0,25 с. Дистанция — `renderer.bounds.SqrDistance(camera.position)`, `MaxDistance=210`, `FadeDistance=35`: в полосе 175–210 м альфа плавно гасится по smoothstep через прозрачную копию `FadeMaterial.Create(source)` и `MaterialPropertyBlock` (`_Color`), тени на время фейда выключены. `RestoreRenderer` возвращает исходный материал, тени, block и снова включает `Renderer.enabled` (исправлено «залипание» после возврата в кадр). `CullStats` дополнен `Faded`; `MeasureForCamera(null)`/`SetAllVisible()`/`OnEnable` включают всё |
| `Vehicles/VehicleRenderLod.cs` | Убран `RefreshInterval`/таймер 0,2 с: `LateUpdate` с порядком 100 обновляет `LastStats` каждый кадр после камеры. Пороги 95/65 м и логика `Renderer.enabled`/`shadowCastingMode` без изменений; `Restore` и `MeasureForCamera(null)` возвращают исходное состояние |
| `Fields/CropVisualizer.cs` | В каждой засеянной клетке 2–3 кластера по 3–4 растения — 6–12 кустов (`MinClumpsPerCell=6`, `MaxClumpsPerCell=12`) вместо 3. Кластеры детерминированно разбросаны по клетке с минимальным расстоянием (до 4 попыток, `ClusterSpread=0.68`, `ClusterSpacing=0.30`); растения внутри кластера распределены золотым углом со случайным радиусом, рысканием и наклоном ±7°. Высота/ширина варьируются хешем (0,76–1,24 × clusterBoost), ширина зависит от стадии. Два оттенка на культуру/стадию (`ColorVariants=2`, второй теплее/светлее через `VaryColor`) выбираются мягкими пятнами (крупный хеш 0,65 + клеточный 0,35), `MaterialKey` включает вариант. Чанки 16×16 клеток режутся по `MaxBatch=1023`; `ColorVariantCount`/`FarInstanceCount` доступны смоуку. Дальний LOD (`orthographicSize >= 19`) оставляет 1 увеличенный куст на кластер (2–3 на клетку; ширина ×1,30, высота ×1,12) |
| `Editor/MainSceneBuilder.cs` | Смоук культур принимает 6–12 кустов на клетку, `ColorVariantCount >= 2`, дальний LOD `VisibleCells * 2..3`; near-проба у края поля проверяет `VisibleChunks >= 1 && < ChunkCount` и согласованные `CulledChunks`; far-проба — `FarLod`, `FarChunks == VisibleChunks`, `NearChunks == 0`, `Instances <= FarInstanceCount < InstanceCount`. `OptimizationProbe` логирует динамические счётчики без изменений |

Ожидаемый токен смоука (расчёт по хешу для поля D, 600 клеток; **запуском не подтверждён**): `optimization=True[natureBatches=176/176 instancing=True crop=chunks=11 cells=600 inst=5339 farInst=1573 culled=7 nearVis=4 nearInst=2256 farVis=11 farDraw=1573 farLod=True natureCull=[renderers=176 far=0/176 partial=48/128 restored=176/176] vehicleLod=[attached=True combine=True details=8/29 near=True mid=True far=130/21 state=True restored=True]]`.

Проверки 20.12.2026: компиляция `dotnet build tools/compilecheck/Editor.csproj` (Unity SDK 6000.6.12f1) — 0 ошибок, 0 предупреждений; BOM у всех изменённых `.cs` сохранён. Unity batchmode smoke/снимки/`OptimizationProbe` не запускались: Unity выходит с `exit=198`, `No valid Unity Editor license found` (404/401 в логах лицензии). Перед приёмкой нужен повторный прогон сборки и смоука на машине с лицензией, затем ручная проверка зума/панорамы (LOD без резких появлений) и вида полей. Подробности — `PROGRESS.md` §17.17.

Итерация 06.12.2026 (7 пунктов):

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

### Правки 08.12.2026: полировка по замечаниям игрока

| Область | Что изменено |
|---|---|
| Ворота фермы | `FarmsteadBuilder.BuildFence`: `gate` 4.5 → 6 — проём 12 м вместо 9. Комбайн (4,4 м) с жаткой (6,16 м) проезжает свободно. |
| Габариты корпуса | `VehicleController.ConfigureBody(center, halfExtents)` + свойства `BodyCenter`/`BodyHalfExtents`. `TryFindBlockingHit` больше не хардкодит `(0.72, 0.55, 1.05)`, а кастует реальный `BoxCollider` машины. `VehicleManager.CreateVehicle` вызывает `ConfigureBody` после создания модели. Задняя коллизия комбайна теперь на всю длину корпуса. |
| Коллизия стогов | `FarmsteadBuilder.CreateBale`: `BoxCollider.size` (1, 2, 1) вместо (1, 1, 1) — высота 1,2 м совпадает с визуалом, машины и игрок не проваливаются в сено. |
| Автоматические фары | Новый `Assets/Scripts/Vehicles/VehicleLights.cs`: два Spot-Light по габаритам модели (intensity 3.2, range 26, spotAngle 62, без теней). Автовключение по `EnvironmentSystem.Daylight01`: вкл < 0.34, выкл > 0.42 (гистерезис). `Attach` вызывается из `VehicleManager.CreateVehicle`. Публичные `SetOn(bool)` и `EvaluateDaylight(float)` для смоука. |
| Статистика на F2 | `HUD`: панель `Diagnostics Panel` (FPS, мс, рендереры, коллайдеры, объекты, версия Unity, разрешение), по умолчанию выключена, `F2` — toggle, обновление раз в 0.25 с. Свойство `DiagnosticsVisible`, метод `ToggleDiagnostics()`. |
| Смоук-проверки | `chassisSweepOk` (габариты различаются и совпадают с коллайдерами), `reverseClearanceOk` (комбайн задним ходом встаёт в 0,3 м от стены), `headlightsOk` (день/ночь/гистерезис), `baleHullsOk` (1,2³ у всех стогов), `hudDiagOk` (F2 скрыт → показан → скрыт). |

Новые флаги смоука: `sweep=True reverse=True lights=True bales=True diag=True`. `revInfo=stop=True clear=True moved=True gap=0,3`.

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

### Правки 09.12.2026: стога сена

| Область | Что изменено |
|---|---|
| Позиции | Три стога сдвинуты на 5 м левее, к дому: `(-12; -9,8; -10,9)` → `(-17; -15; -16)`, z −70…−68,7. Полоса свободна: дом кончается на x = −20, стоящий комбайн занимает x = −10,6…−6,2. |
| Коллизия | Вместо `BoxCollider` 1,2³ — выпуклый `MeshCollider` из 16-гранного цилиндра Ø1,2 × 1,2 м (`LowPolyMesh.CreateCylinder`). Корень стога оставлен с единичным масштабом, визуальный цилиндр — дочерний объект, чтобы обойти ограничения convex-меша при неравномерном масштабе. Стог катится и отъезжает, а не цепляется углами; масса 28 кг сохранена. |
| Смоук | `BaleHullSizesOk` теперь проверяет выпуклый `MeshCollider` и размеры меша 1,2³; флаг `bales=True`. |

---

## 3. Последние проверки

### Сборка сцены

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\compilecheck\launch_build.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File tools\compilecheck\check_build.ps1
```

`launch_build.ps1` запускает Unity detached (иначе таймаут убивает процесс), лог — `stage7_build_log.txt`, код возврата — `stage7_build_exit.txt`.

Результат: exit 0, `FARM3D_BUILD_OK`, **0** `error CS`, **0** `warning CS`.

### Смоук-тест

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\compilecheck\launch_smoke.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File tools\compilecheck\read_smoke.ps1
```

Смоук пишет в `stage6_smoke_log.txt` (имя файла историческое) и `stage6_smoke_exit.txt`. Прогон занимает ~1,5–2 минуты.

Результат: `FARM3D_SMOKE_OK`, 0 исключений. Ключевые поля последнего прогона (09.12.2026):

```
money=18617 earned=2766 liters=3097 plowed=600 sown=600 harvested=600
vehicles=True vehicleCycle=True hitch=True gHitch=True gDock=True wheels=True
attachCollide=True implementCollide=True shove=True push=True
sweep=True reverse=True lights=True bales=True diag=True
revInfo=stop=True clear=True moved=True z=103,4 spd=0,00 gap=0,1
bodyBox=(2.18, 1.30, 2.88)
land=True loan=True finance=True debt=53090
saves=True autosave=True market=True online=True serviceStation=True rating=True
FARM3D_CONTACT trailerPush=4,19 trailerBlock=True headerPush=5,02 headerBlock=True
FARM3D_PUSH moved=3,93 hand=1,37 mass=28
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

### Фон главного меню

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath "C:\kawwi\farm3dclod" `
  -executeMethod Farm3D.Editor.MenuBackdropSnapshot.CaptureForBatch `
  -logFile "C:\kawwi\farm3dclod\menu_backdrop_log.txt"
```

Результат: `FARM3D_MENU_BACKDROP_OK`; обновлены `Screenshots/menu_backdrop_hd.png` и `Assets/Resources/UI/main_menu_photo.png`.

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
| 6 | ✅ Магазин земли, кредиты, банк, финансы — завершён |
| 7 | Силосы, прицепы, точки сбыта, динамические цены и логистика |
| 8 | Расширение сохранений/загрузки под новые системы |
| 9 | ✅ Звук, крыши, прозрачные здания, пропсы фермы и оставшиеся пропсы, отсечение природы и LOD техники, `F4`, баланс — завершён |
| 10 | 🟨 Плотные и разнообразные культуры на полях (2–3 кластера × 3–4 растения, два оттенка, LOD) — код готов, нужен runtime-прогон на машине с лицензией Unity |
| 10+ | Животные, производство, контракты, помощники, лес — только после явного запроса |

Правило работы: **один этап за раз**, затем короткий отчёт и остановка до команды «дальше».  
Перед каждым Stage 10+ — отдельный ресёрч механики и поиск нужных моделей.

---

## 5. Конкретные задачи для следующей нейросети

### Задача A — Stage 7.3: выполнено

Склад на 200 000 л, три точки сбыта, дневная просадка цены от объёма, вкладка «Склад», сравнение цен и сейвы v3 готовы. Проверки: `FARM3D_BUILD_OK` (0/0), `FARM3D_SMOKE_OK` (`silo=True stock=4321 millSold=777`), `FARM3D_MENU_SNAPSHOT_OK backdrop=True buttons=5`; снимки в `Screenshots/stage7_*.png`.

Ближайшие кандидаты (не начинать без команды):

1. Визуальный Play-тест Stage 8–10: загрузка слотов, подтверждение, автосейв по таймеру, удар на полной скорости; зум 5–25 и панорама без резкого появления природы/камней; плотные пятнистые поля с двумя оттенками.
2. Runtime-прогон Stage 10 на машине с лицензией Unity: `run_smoke.ps1` (ожидаемый токен в `PROGRESS.md` §17.17), снимки культур/`Stage5Snapshot`, `OptimizationProbe`.
3. Баланс цен и объёмов, если понадобится после Play-теста.

### Задача B — визуальная проверка Play (Stage 5/6)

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
12. Проверить полировку 08.12: комбайн заезжает в ворота фермы (проём 12 м), задним ходом упирается в забор, а не проваливается; стога сена держат игрока и технику на полной высоте; ночью на технике сами включаются фары, на рассвете гаснут; `F2` показывает и прячет панель FPS, на старте её нет.

### Задача C — технический долг

1. `VehicleManager` разросся (~1 600 строк): вынести ввод, HUD-текст и сервис в отдельные классы.
2. У прицепа/орудий пружинное следование по рысканию; нет жёсткого ограничения угла складывания — при желании добавить лимит.
3. У бункера комбайна нет визуального уровня зерна (в прицепе `TrailerGrainVisual` уже растит насыпь от пола кузова).
4. Формат сохранения v3; миграции v1/v2 и бэкапы готовы. При добавлении полей не забывать `Migrate` и смоук.
5. Карта без подписей; при желании вернуть подписи только с проверкой перекрытий.
6. `Stage5Snapshot` строит мир в edit mode и вызывает `Game.Shutdown`; не запускать одновременно с Play.
7. Автосейв пишется по дню, таймеру и выходу; настройка «вкл/выкл» хранится только в рантайме.

---

## 6. Важные ограничения и подводные камни

- **Сцена**: `Bootstrap` + `PreviewWorld`; весь мир создаётся кодом. `PreviewWorld` строит редакторский предпросмотр при открытии сцены и не сохраняется в `Main.unity`; не добавлять объекты в сцену вручную.
- **Предпросмотр**: `Game.BuildEditorPreview` работает только в редакторе вне Play и `-batchmode`; при Play `Bootstrap.Awake` вызывает `Game.DestroyEditorPreview` и создаёт живую сессию. После выхода из Play `PreviewWorldEditor` восстанавливает предпросмотр.
- **Смоук**: проверяет `StageText.Contains("STAGE 8")` и `impact=True`; при следующем этапе обновить бейдж и проверку.
- **Онлайн-мост**: `Bridge/.venv` — локальное окружение, не коммитить; БД `Bridge/data/farm3d.db` создаётся сама. Сервер только `127.0.0.1`, без авторизации. В batchmode `OnlineMarketBridge` не подписывается на продажи и не ходит в сеть. При правке `crops.json` перезапустить сервер, чтобы он перечитал каталог.
- **BOM**: все `.cs` — UTF-8 with BOM; после правок восстанавливать BOM.
- **Кириллица**: шрифт `Farm3D Cyrillic SDF`; знак `₽` отсутствует — писать «руб.».
- **Модели зданий**: `ModelLibrary.Spawn` сохраняет ось FBX и применяет yaw вокруг world Y; не заменять на `localRotation`.
- **Локальные координаты**: `WorldLabel.Create` и `LowPolyProps.SpawnVisual` используют локальные координаты родителя; иначе вывески и секции забора уедут в центр карты.
- **Farmer**: generic avatar собирается в рантайме через `AvatarBuilder.BuildGenericAvatar`; не удалять.
- **Corn**: decimate 734 → 470; при повторном экспорте проверить 2 материала и высоту ~1.98 м.
- **Техника**: слой 9 (`VehicleController.VehicleLayer`); `Physics.BoxCast` проверяет все слои и игнорирует только коллайдеры внутри самой машины (включая сцепленный прицеп/орудие). Не менять слой коллайдеров техники без проверки смоука.
- **Топливо/износ**: `VehicleController.Tick` детерминирован и вызывается и из `Update`, и напрямую из смоука; не добавлять `Time.deltaTime` внутрь. Ударный износ считается только по свежему контакту: порог 2 м/с, кулдаун 1,2 с, максимум 15 % за удар; скольжение вдоль стены не должно накапливать урон.
- **Сцепка**: одна задняя точка для орудия или прицепа. `G` сцепляет ближайшее свободное или отцепляет текущее. Свободные орудия/прицепы стоят во дворе с `BoxCollider`; прицепы/орудия не парентятся к трактору, а следуют за `HitchPoint` через `FollowTick` с пружиной по рысканию.
- **Масса и толкание**: `MassBody` — маркер массы; динамические предметы (`Rigidbody`) обязаны иметь `PhysicsMaterials.Prop` и слой 10 (`MassBody.PushableLayer`). Слой 9 (техника) не сталкивается с предметами физически: толчок идёт через `BoxCast` и `PushUtility`, иначе кинематическая машина «продавливает» предмет сквозь себя. Не делать динамическими здания/забор.
- **Границы**: `WorldBounds.WallHalfExtent=145`, `SafeHalfExtent=143.5`; новые телепорты и спавны держать внутри `SafeHalfExtent`.
- **Погода**: `EnvironmentSystem` детерминирован от даты/6-часового блока; ручной выбор хранится только в рантайме и не пишется в сейв. При добавлении эффектов не ломать `GameClock.WeatherGrowthMultiplier`.
- **Меню**: `MainMenu` — часть модального UI; `UIManager.IsModalOpen` должен учитывать его, иначе игрок будет двигаться под меню.
- **Фото меню**: `Assets/Resources/UI/main_menu_photo.png` — нативный рендер `MenuBackdropSnapshot` (2040×1076); исходный скриншот 1020×538 лежит в `Screenshots/main_menu_photo_source.png`. `AspectRatioFitter` висит на дочернем объекте `Photo` (режим `EnvelopeParent`). Не вешать фиттер на корневой `Backdrop`: он растянет карточку меню и обрежет логотип. PNG импортирован без сжатия, мипмапов и NPOT-масштабирования (макс. 4096), иначе на 1080p снова появятся блоки DXT. Процедурный `MenuBackdrop` — fallback, если PNG нет.
- **Мельница**: модель собрана под пивотом `Mill Body` с `localRotation = -90°` по Y; дверь и лопасти смотрят в `-X`, лопасти крутятся вокруг локальной Z. Не возвращать старые мировые координаты двери/ступицы.
- **Силос**: `StoragePoint` на `(18, 0, -90)`, радиус 8 м; перегрузка только пешком, прицеп ищется в радиусе 24 м, иначе груз игрока. `I` открывает склад издалека, но приём/выдача требуют близости.
- **Выход из техники**: `ExitVehicleInternal` перебирает боковые/заднюю/переднюю точки и клампит по `WorldBounds`; не возвращать старую логику с точкой посадки.
- **Колёса**: `VehicleWheelVisual` крутит колёса от `SpeedMps` (у прицепа — от `MeasuredSpeedMps`) и рулит от `SteerInput`. Колёса классифицируются в локальном пространстве корня машины (+Z — перед): у комбайна крутятся все четыре, задняя пара поворачивает с `SteerSign=-1`; у прицепа крутятся все четыре. Оси вращения/руля берутся из локальных осей пивотов. При выходе водителя скорость и руль обнуляются.
- **Время**: `GameClock.Hour` дробный; не заменять на целые часы, иначе свет снова станет рывками. `SecondsPerHour=120`; `Tick` накапливает дробные часы, `OnHour` срабатывает на границе часа.
- **Слои техники**: 9 — корпус (с предметами 10 не сталкивается, толкает через `BoxCast`), 11 — прицепы/орудия (с предметами 10 сталкиваются). Не отключать `Physics.IgnoreLayerCollision(9,10)`.
- **Таран техники**: `MachineShove` на тракторе/комбайне/прицепах/орудиях; `Apply` игнорирует управляемые и сцепленные машины; `VehicleController.MoveStep` вызывает его после `PushUtility`.
- **Farmer loop**: Idle/Walk/Run должны иметь `loopTime=1` в `Farmer.fbx.meta`; `FarmerControllerBuilder.Ensure` пересобирает контроллер, если клипы не зациклены. Не отключать проверку.
- **Модальные панели**: отдельный Canvas `sortingOrder 100`; при открытии HUD скрывается, время ставится на паузу, ввод блокируется. Не отключать это при добавлении Stage 6 UI.
- **Пауза и сохранение**: `SaveSystem.Capture` принудительно пишет `TimeScale = 1`, если панель поставила 0; иначе загрузка будет стоять на паузе.
- **Сохранения**: версия 3; `Read` отвергает файлы новее текущей версии и пробует `.bak`; v1/v2 мигрируют в пустой склад и нулевые дневные продажи. Не менять формат без миграции.
- **Тестовые сейвы**: смоук и snapshot используют `SaveSystem.RootOverride`; всегда сбрасывать его и удалять временную папку.
- **Магазин**: покупка добавляет единицу; `VehicleManager.Restore` подрезает парк, но обязан оставлять минимум один трактор/комбайн/прицеп.
- **Поле**: `FieldGrid.Changed` обновляет визуал; `RestoreCells` должен вызывать событие, иначе после загрузки останется старая картинка.
- **Карта**: подписи убраны, чтобы не перекрывать маркеры; не возвращать без визуальной проверки.
- **FPS** не ограничен: `targetFrameRate = -1`, `vSyncCount = 0`.
- **Git**: папка является репозиторием; в рабочем дереве много незакоммиченных исходников и служебных файлов `Library/`. Не делать `git clean`/`reset --hard` без подтверждения.
- **Лицензия Unity Personal** активирована; Blender в этом окружении не установлен, поэтому новые низкополигональные пропсы собираются процедурно (`LowPolyMeshBuilder`/`LowPolyProps`) и кэшируются.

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
| `Assets/Scripts/UI/GamePanels.cs` | Все панели, включая склад Stage 7 |
| `Assets/Scripts/Economy/SellPoint.cs` | Три точки сбыта и цены от объёма |
| `Assets/Scripts/Economy/GrainStorage.cs` | Склад зерна по культурам |
| `Assets/Scripts/Economy/StoragePoint.cs` | Силос и перегрузка из прицепа/игрока |
| `Assets/Resources/UI/main_menu_photo.png` | Нативный рендер фермы 2040×1076 на титульном экране |
| `Assets/Scripts/Editor/MenuBackdropSnapshot.cs` | Batch-рендер фона меню из стартовой сцены |
| `Assets/Scripts/Editor/MenuSnapshot.cs` | Снимок главного меню |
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
