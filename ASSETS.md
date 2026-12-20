# ASSETS.md — реестр ассетов Farm3D Low-Poly

Дата создания: 27.11.2026. Обновлено: 21.12.2026.  
Статус Stage 9: новых внешних моделей нет. Магазин собран из примитивов, техника и орудия переиспользуют модели Stage 4 через `machines.json`; весь UI — uGUI/TMP из кода. Забор фермы, вывеска «ФЕРМА» и тюки сена — процедурные плоскогранные меши (`LowPolyMeshBuilder`/`LowPolyProps`), кэшируемые в рантайме. Части природы сворачиваются в кэшируемые батчи по материалам и чанкам 48 м (176 вместо 684 рендереров; трава снова пишет тени); материалы палитры и культур используют GPU instancing, культуры рисуются чанками 16×16 клеток с отсечением по фрустуму, полноценным полем из 6×6 рядков многоколосковых пучков (30–36 пучков на клетку 2×2 м) с двумя оттенками и 4×1 палитровой текстурой на материал (листва, акцент початка/лепестков/корнеплода, тёмная серединка, стебель), прежней текстурой поля (1 тексель на клетку в цвет культуры/стадии, возвращена 21.12.2026) и дальним LOD 4×4 увеличенных пучка на клетку. Тринадцать моделей импортированы в Unity (`Assets/Resources/Models`) и используются в `Main`. Записи `verified` означают проверку в Blender 5.3.0, `imported` — импорт в Unity, `in-use` — реальное использование в `Main`.

## Легенда статусов

| Статус | Значение |
|---|---|
| `planned` | Запланирован, файла ещё нет |
| `downloaded` | Файл скачан в `_downloads`, но не проверен |
| `verified` | Проверены формат, трисы, материалы, масштаб |
| `imported` | Импортирован в Unity |
| `optimized` | Прошёл decimate/атлас/LOD |
| `in-use` | Используется в сцене/префабе |
| `rejected` | Не подходит по бюджету/стилю/лицензии |

---

## 1. Паки и наборы

| ID | Пак | Автор | Лицензия | Моделей | Форматы | Источник | Статус | Примечание |
|---|---|---|---:|---|---|---|---|---|
| PACK-001 | Farm Buildings Pack | Quaternius | CC0 1.0 | 13 | FBX, OBJ, Blend | https://quaternius.com/packs/farmbuildings.html · [Drive](https://drive.google.com/drive/folders/1gdZ39vcLML_ULU5sHirkKQ-gEkk458Ak?usp=sharing) | `imported` | Использованы отдельные GLB: House, Open Barn, Silo |
| PACK-002 | Ultimate Crops Pack | Quaternius | CC0 1.0 | 102 | FBX, OBJ, Blend | https://quaternius.com/packs/ultimatecrops.html · [Drive](https://drive.google.com/drive/folders/1uhbi-NWp7pwqOGtraBZurbphyxAvoABZ?usp=sharing) | `imported` | Использованы Wheat и Corn; остальные стадии — масштаб и цвет |
| PACK-003 | Farm Animal Pack | Quaternius | CC0 1.0 | 7 | FBX, OBJ, Blend | https://quaternius.com/packs/farmanimal.html · [Drive](https://drive.google.com/drive/folders/1is1ax2V0mIEDS7BbbzBV_x2Pabya1dVJ?usp=sharing) | `planned` | Cow, Horse, Llama, Pig, Pug, Sheep, Zebra |
| PACK-004 | Ultimate Nature Pack | Quaternius | CC0 1.0 | 150 | FBX, OBJ, Blend | https://quaternius.com/packs/ultimatenature.html · [Drive](https://drive.google.com/drive/folders/1-Kl0L_Jg8awbh0S5T-z3zxh4mVlnxTpa?usp=sharing) | `planned` | Деревья, кусты, камни, трава |
| PACK-005 | Nature Kit | Kenney | CC0 1.0 | 330 файлов | GLB, FBX, OBJ | https://kenney.nl/assets/nature-kit | `planned` | Резерв; скачивать кнопкой Download |
| PACK-006 | Animated Man Pack | Quaternius | CC0 1.0 | 2 | FBX, OBJ, Blend | https://quaternius.com/packs/animatedman.html · [Drive](https://drive.google.com/drive/folders/1XQ3UpQezkOFDdazv6KK16qp3mBXhO9uO?usp=sharing) | `imported` | Взят Farmer с Idle/Walk/Run; лишние клипы удалены |
| PACK-007 | Low Poly Farm Tractor | Innerscene | CC0 1.0 | 1 | GLB | https://www.innerscene.com/tools/library/3d-parts/low-poly-farm-tractor-5c3dc680 | `in-use` | 716 трис; палитровые текстуры заменены плоскими материалами; см. VEH-001 |

---

## 2. Проверенные индивидуальные ассеты

### 2.1. Персонаж

| ID | Ассет | Тип | Автор | Лицензия | Источник | Трис | Материалы | Текстуры | Размер | Статус | Примечание |
|---|---|---|---|---:|---|---:|---:|---|---:|---|---|
| CHR-001 | Farmer | Персонаж | Quaternius | CC0 1.0 | https://poly.pizza/m/7pn3R6hPvE · [GLB](https://static.poly.pizza/81f2f0cf-6f53-4b57-92ea-dba0928620f2.glb) | 5 476 | 8 | Нет (палитра) | 1.37 МБ | `in-use` | 62 кости; оставлены Idle/Walk/Run; generic avatar строится в рантайме; масштаб 1.8 м |

### 2.2. Техника

| ID | Ассет | Тип | Автор | Лицензия | Источник | Трис | Материалы | Текстуры | Размер | Статус | Примечание |
|---|---|---|---|---:|---|---:|---:|---|---:|---|---|
| VEH-001 | Low Poly Farm Tractor | Трактор | Innerscene | CC0 1.0 | https://www.innerscene.com/tools/library/3d-parts/low-poly-farm-tractor-5c3dc680 · [GLB](https://www.innerscene.com/api/library/low-poly-farm-tractor-5c3dc680/download) | 716 | 6 | Плоские цвета | 68 КБ | `in-use` | 2.49 × 1.94 × 1.66 м после импорта; 29 мешей; визуальный перед +Z, сцепка −Z |

### 2.3. Здания

| ID | Ассет | Тип | Автор | Лицензия | Источник | Трис | Материалы | Размер | Габариты, м | Статус | Примечание |
|---|---|---|---|---:|---|---:|---:|---:|---|---|---|
| BLD-001 | Big Barn | Амбар | Quaternius | CC0 1.0 | https://poly.pizza/m/q1N3xn2SpC · [GLB](https://static.poly.pizza/613c3274-c1d2-409e-82f7-9ae4db261e56.glb) | 4 220 | 4 | 187 КБ | 7.73 × 8.05 × 7.89 | `verified` | Decimate до ≤3 000 |
| BLD-002 | Open Barn | Навес | Quaternius | CC0 1.0 | https://poly.pizza/m/ZIdWHxYsUv · [GLB](https://static.poly.pizza/42b1eade-d1dc-43c8-9769-cfc5ded6c3e6.glb) | 1 612 | 5 | 75 КБ | 5.74 × 6.18 × 4.74 | `in-use` | Амбар во дворе, MeshCollider |
| BLD-003 | Silo | Силос | Quaternius | CC0 1.0 | https://poly.pizza/m/5GhLrv5Ce3 · [GLB](https://static.poly.pizza/3944662c-ccdd-440d-94bf-a1e37624a536.glb) | 1 592 | 5 | 69 КБ | 3.67 × 3.51 × 9.07 | `in-use` | Два экземпляра: ферма и точка продажи |
| BLD-004 | Chicken Coop | Курятник | Quaternius | CC0 1.0 | https://poly.pizza/m/DM0F8siLam · [GLB](https://static.poly.pizza/3f01eddc-5941-42f5-acb7-363f9db61fd8.glb) | 948 | 5 | 48 КБ | 2.41 × 2.15 × 1.85 | `verified` | Stage 7 |
| BLD-005 | House | Дом | Quaternius | CC0 1.0 | https://poly.pizza/m/L7h0SjZX2K · [GLB](https://static.poly.pizza/502869d8-98f4-42c5-a634-905add0d07b3.glb) | 1 028 | 2 | 58 КБ | 0.87 × 0.77 × 1.17 | `in-use` | Масштаб до 5.2 м; ~5.9 × 8.1 м в плане; MeshCollider |

### 2.4. Культуры

| ID | Ассет | Тип | Автор | Лицензия | Источник | Трис | Материалы | Размер | Габариты, м | Статус | Примечание |
|---|---|---|---|---:|---|---:|---:|---:|---|---|---|
| CROP-001 | Wheat | Пшеница | Quaternius | CC0 1.0 | https://poly.pizza/m/lPspzfC8Pu · [GLB](https://static.poly.pizza/799054f9-931b-4c31-8811-b5199bf94e59.glb) | 408 | 1 | 24 КБ | 0.36 × 1.10 × 0.36 | `in-use` | 5 стадий масштабом; ячмень/рапс/трава — тонированные копии |
| CROP-002 | Corn | Кукуруза | Quaternius | CC0 1.0 | https://poly.pizza/m/IhhB7kGaAQ · [GLB](https://static.poly.pizza/89af1f9b-305a-40a0-8c7a-e2ad81a529b9.glb) | 470 | 2 | 43 КБ | 0.82 × 1.98 × 1.10 | `optimized` | Decimate 734 → 470 в Blender 5.3; материалы сохранены |
| CROP-003 | Grass | Трава | Quaternius | CC0 1.0 | https://poly.pizza/m/UGTOzcO3P2 · [GLB](https://static.poly.pizza/99357ca2-6364-4990-8d4c-9bc5a1a5e859.glb) | 574 | 1 | 768 КБ | 0.75 × 0.51 × 0.50 | `verified` | 516 + 58; не импортирована: трава — тонированная пшеница |

### 2.5. Животные

| ID | Ассет | Тип | Автор | Лицензия | Источник | Трис | Материалы | Размер | Анимации | Статус | Примечание |
|---|---|---|---|---:|---|---:|---:|---:|---:|---|---|
| ANI-001 | Cow | Корова | Quaternius | CC0 1.0 | https://poly.pizza/m/5XSc2Fka3F · [GLB](https://static.poly.pizza/48c5f4af-07d6-4493-a261-0919967afe85.glb) | 796 | 3 | 331 КБ | 6 | `verified` | Удалить `Icosphere`; масштаб ~1.5 м в холке |
| ANI-002 | Sheep | Овца | Quaternius | CC0 1.0 | https://poly.pizza/m/C39AUXUUes · [GLB](https://static.poly.pizza/a4bd2c4e-fe71-4dbd-9881-cf3ac8a00bbf.glb) | 610 | 2 | 157 КБ | 2 | `verified` | Опционально |
| ANI-003 | Pig | Свинья | Quaternius | CC0 1.0 | https://poly.pizza/m/TNvG3QUFlp · [GLB](https://static.poly.pizza/665ee586-6494-4fbd-be46-fcbe600f653e.glb) | 562 | 2 | 160 КБ | 2 | `verified` | Опционально |
| ANI-004 | Chicken | Курица | Quaternius | CC0 1.0 | https://poly.pizza/m/ineV9pU5VL · [GLB](https://static.poly.pizza/a0001762-9352-48c3-9abd-be91e42db114.glb) | 2 984 | 5 | 140 КБ | 9 | `verified` | Decimate до ≤1 500 |
| ANI-005 | Goat | Коза | Quaternius | CC0 1.0 | https://poly.pizza/m/d7dImmjtF8E · [GLB](https://static.poly.pizza/6f11087b-2aae-4bea-8a18-c1e8428d31b0.glb) | 958 | 1 | 283 КБ | 0 | `verified` | Без анимаций; опционально |

---

## 3. Кастомные ассеты

Автор: Kawwi (проект). Лицензия: проектная. Все модели — Blender, flat-shaded, 5–8 цветов, один материал. Реализованные модели проверены `Stage4Probe` и импортированы в `Assets/Resources/Models/Vehicles`.

| ID | Ассет | Бюджет трис | Трис факт | Этап | Статус | Примечание |
|---|---|---:|---:|---|---|---|
| CUS-001 | Combine | 5 000 | 416 | 4 | `in-use` | 4.40 × 3.17 × 5.80 м; бункер 5 000 л |
| CUS-002 | Trailer | 5 000 | 432 | 4 | `in-use` | 2.58 × 1.99 × 5.42 м; 12 000 л; сцепка в origin, кузов −Z |
| CUS-003 | Plow | 2 000 | 144 | 4 | `in-use` | 3.0 × 0.69 × 2.93 м; ширина 3 м |
| CUS-004 | Cultivator | 2 000 | — | 4 | `planned` | 4 м |
| CUS-005 | Seeder | 2 000 | 380 | 4 | `in-use` | 4.0 × 1.55 × 2.52 м; ширина 4 м, бак семян |
| CUS-006 | Fertilizer Spreader | 2 000 | 224 | 4 | `in-use` | 1.9 × 1.78 × 2.33 м; рабочий разброс 12 м |
| CUS-007 | Roller | 2 000 | — | 4 | `planned` | 6 м |
| CUS-008 | Mower | 2 000 | — | 4 | `planned` | 6 м |
| CUS-009 | Weeder | 2 000 | — | 4 | `planned` | 6 м |
| CUS-010 | Sprayer | 2 000 | — | 4 | `planned` | 12 м |
| CUS-011 | Lime Spreader | 2 000 | — | 4 | `planned` | 12 м |
| CUS-012 | Shop | 3 000 | 48 | 5 | `in-use` | Примитивы: прилавок, два столба, крыша, ящик; вывеска TMP; отдельной FBX нет |
| CUS-013 | Elevator / Sell Point | 3 000 | — | 3–5 | `in-use` | Силос BLD-003 + куча зерна и вывеска из примитивов |
| CUS-014 | Market Stall | 500 | — | 5 | `planned` | Рынок реализован как UI-панель; отдельный прилавок не нужен |
| CUS-015 | Fuel Tank / Pump | 500 | — | 4 | `planned` | Заправка |
| CUS-016 | Signs | 20 | — | 3 | `planned` | TMP-текст на кваде |
| CUS-017 | Grain Pile | 300 | — | 4 | `planned` | Для продажи/погрузки |
| CUS-018 | Animal Pen / Trough | 500 | — | 7 | `planned` | Загон, кормушка, поилка |
| CUS-019 | Farmhouse Porch | 300 | — | 3 | `planned` | Опционально к BLD-005 |
| CUS-020 | Combine Header | 2 000 | 96 | 4 | `in-use` | 6.16 × 1.26 × 1.96 м; жатка 6 м, крепится спереди комбайна |

---

## 4. Резервные и отклонённые

| ID | Ассет | Автор | Лицензия | Трис | Источник | Статус | Причина |
|---|---|---|---:|---|---|---|---|
| FB-001 | Tractor | Poly by Google | CC BY 3.0 | ~2 800 | https://poly.pizza/m/5TGoA5N14c5 | `fallback` | Если Innerscene не подойдёт; нужна атрибуция |
| FB-002 | Cultivator | Daniel Doran | CC BY 3.0 | ~700 | https://poly.pizza/m/92k_3jmWtZ6 | `fallback` | Резерв для CUS-004; нужна атрибуция |
| FB-003 | Combine Harvester | Grab3D | CC0 1.0 | 34 488 | https://grab3d.com/models/vehicles/combine-harvester/ | `fallback` | Высокополигональный, 2K PBR; только decimate/референс |
| FB-004 | Combine Harvester | kernelCAD | CC0 1.0 | 448 | https://kernelcad.com/catalog/farm-machinery/combine-harvester/ | `reference` | Нет прямой ссылки на файл |
| REJ-001 | Grab3D Tractor | Grab3D | CC0 1.0 | 32 784 | https://grab3d.com/models/vehicles/tractor/ | `rejected` | 2K PBR, 32k трис; не в бюджет |
| REJ-002 | Small Farm | Quaternius | CC0 1.0 | 2 232 | https://poly.pizza/m/nELNHkk0Uh | `rejected` | Мини-диорама 1.8 × 1.1 × 1.1 м |
| REJ-003 | Crops (Farm Dirt Level3) | Quaternius | CC0 1.0 | 35 076 | https://poly.pizza/m/Ro6K0Yg7mx | `rejected` | Диорама, не отдельная культура |

---

## 5. Журнал проверок (временные файлы, не импортированы)

| Дата | Файл | Источник | Размер | Проверка | Результат |
|---|---|---|---:|---|---|
| 2026-11-27 | `innerscene_tractor.glb` | Innerscene | 68 292 Б | Blender 5.3.0 | 716 трис, 6 матов, 64×64 текстуры, 29 мешей |
| 2026-11-27 | `quaternius_farmer.glb` | Poly Pizza | 1 370 524 Б | Blender 5.3.0 | 5 476 трис + 80 helper, 24 анимации |
| 2026-11-27 | `quaternius_barn.glb` | Poly Pizza | 187 260 Б | Blender 5.3.0 | 4 220 трис, 4 мата |
| 2026-11-27 | `quaternius_openbarn.glb` | Poly Pizza | 75 416 Б | Blender 5.3.0 | 1 612 трис, 5 матов |
| 2026-11-27 | `quaternius_silo.glb` | Poly Pizza | 69 244 Б | Blender 5.3.0 | 1 592 трис, 5 матов |
| 2026-11-27 | `quaternius_chickencoop.glb` | Poly Pizza | 47 872 Б | Blender 5.3.0 | 948 трис, 5 матов |
| 2026-11-27 | `quaternius_house.glb` | Poly Pizza | 57 660 Б | Blender 5.3.0 | 1 028 трис, 2 мата |
| 2026-11-27 | `quaternius_wheat.glb` | Poly Pizza | 24 108 Б | Blender 5.3.0 | 408 трис, 1 мат, 1.10 м |
| 2026-11-27 | `quaternius_corn.glb` | Poly Pizza | 43 288 Б | Blender 5.3.0 | 734 трис, 2 мата, 1.98 м |
| 2026-11-27 | `quaternius_grass.glb` | Poly Pizza | 767 660 Б | Blender 5.3.0 | 574 трис, 1 мат |
| 2026-11-27 | `quaternius_cow.glb` | Poly Pizza | 331 280 Б | Blender 5.3.0 | 796 трис + 80 helper, 6 анимаций |
| 2026-11-27 | `quaternius_sheep.glb` | Poly Pizza | 156 948 Б | Blender 5.3.0 | 610 трис + 80 helper, 2 анимации |
| 2026-11-27 | `quaternius_pig.glb` | Poly Pizza | 159 724 Б | Blender 5.3.0 | 562 трис + 80 helper, 2 анимации |
| 2026-11-27 | `quaternius_chicken.glb` | Poly Pizza | 140 112 Б | Blender 5.3.0 | 2 984 трис + 80 helper, 9 анимаций |
| 2026-11-27 | `quaternius_goat.glb` | Poly Pizza | 283 068 Б | Blender 5.3.0 | 958 трис, 0 анимаций |
| 2026-11-27 | Quaternius Farm Animal FBX | Google Drive | — | HTTP | `Quota exceeded`; повторить позже/зеркало |
| 2026-11-27 | Kenney signed link | Kenney | — | HTTP | 404; использовать кнопку Download |

---

## 6. Бюджетный аудит

| ID | Ассет | Трис | Бюджет | Статус |
|---|---|---:|---:|---|
| CHR-001 | Farmer | 5 476 | 6 000 | ✅ |
| VEH-001 | Tractor | 716 | 5 000 | ✅ |
| BLD-001 | Big Barn | 4 220 | 3 000 | ⚠️ decimate |
| BLD-002 | Open Barn | 1 612 | 3 000 | ✅ |
| BLD-003 | Silo | 1 592 | 3 000 | ✅ |
| BLD-004 | Chicken Coop | 948 | 3 000 | ✅ |
| BLD-005 | House | 1 028 | 3 000 | ✅ |
| CROP-001 | Wheat | 408 | 500 | ✅ |
| CROP-002 | Corn | 470 | 500 | ✅ decimate 734 → 470 |
| CROP-003 | Grass | 574 | 500 | ⚠️ не импортирована |
| ANI-001 | Cow | 796 | 2 500 | ✅ |
| ANI-002 | Sheep | 610 | 2 500 | ✅ |
| ANI-003 | Pig | 562 | 2 500 | ✅ |
| ANI-004 | Chicken | 2 984 | 1 500 | ⚠️ decimate |
| ANI-005 | Goat | 958 | 2 500 | ✅ |
| CUS-001 | Combine | 416 | 5 000 | ✅ |
| CUS-002 | Trailer | 432 | 5 000 | ✅ |
| CUS-003 | Plow | 144 | 2 000 | ✅ |
| CUS-005 | Seeder | 380 | 2 000 | ✅ |
| CUS-006 | Spreader | 224 | 2 000 | ✅ |
| CUS-012 | Shop (primitives) | 48 | 3 000 | ✅ |
| CUS-020 | Combine Header | 96 | 2 000 | ✅ |

---

## 7. Лицензии и атрибуция

### 7.1. CC0 1.0

Следующие авторы/паки не требуют атрибуции, но мы указываем их в `CREDITS.md`:

- Quaternius — https://quaternius.com/ — CC0 1.0.
- Kenney — https://kenney.nl/ — CC0 1.0.
- Innerscene — https://www.innerscene.com/ — CC0 1.0.
- Grab3D — https://grab3d.com/ — CC0 1.0.
- kernelCAD — https://kernelcad.com/ — CC0 1.0.

### 7.2. CC BY 3.0

Используются только если взяты FB-001/FB-002:

> "Tractor" by Poly by Google, licensed under CC BY 3.0. Source: https://poly.pizza/m/5TGoA5N14c5. Modified: scaled, materials adjusted, possibly decimated.
>
> "Cultivator" by Daniel Doran, licensed under CC BY 3.0. Source: https://poly.pizza/m/92k_3jmWtZ6. Modified: scaled, materials adjusted, possibly decimated.

### 7.3. Где хранить

- `Assets/ThirdParty/Quaternius/LICENSE.txt`
- `Assets/ThirdParty/Kenney/LICENSE.txt`
- `Assets/ThirdParty/Innerscene/LICENSE.txt`
- `Assets/ThirdParty/Grab3D/LICENSE.txt`
- `CREDITS.md` — сводка.
- `ASSETS.md` — этот файл.

---

## 8. Stage 3 — импорт в Unity

Все файлы лежат в `Assets/Resources/Models` и грузятся кодом через `ModelLibrary`. Исходные GLB остались во временной папке и в `_downloads`; в Unity импортированы только нужные модели.

| Файл | Трис в Unity | Материалы | Использование | Коллайдер |
|---|---:|---:|---|---|
| `House.fbx` | 1 028 | 2 (Wood, Stone) | Дом фермы, высота 5.2 м | `MeshCollider` |
| `OpenBarn.fbx` | 1 612 | 5 | Амбар во дворе | `MeshCollider` |
| `Silo.fbx` | 1 592 | 5 | Силос фермы + силос продажи | `MeshCollider` |
| `Wheat.fbx` | 408 | 1 | Клампы пшеницы/ячменя/рапса/травы | нет |
| `Corn.fbx` | 470 | 2 | Клампы кукурузы | нет |
| `Farmer.fbx` | 5 476 | 8 | Визуал игрока, Idle/Walk/Run | нет (CharacterController) |
| `FarmerController.controller` | — | — | AnimatorController, параметр `Speed` | — |

- `ModelImportPostprocessor` включает Read/Write, отключает камеры/свет/BlendShapes, для Farmer — Generic-анимацию и Keyframe Reduction.
- Модели зданий нормализуются по bounding box: origin bottom-center, нужная высота, поворот вокруг world Y.
- Farmer использует generic avatar, собранный в рантайме (`AvatarBuilder.BuildGenericAvatar`), потому что FBX-импорт не отдаёт Avatar отдельным ресурсом.
- Природа (деревья, камни, кусты, трава) — процедурная, из `LowPolyMesh`; это не внешние ассеты. Визуальные части деревьев, камней, кустов и травы сворачиваются в кэшируемые батчи через `MeshBatchBuilder`/`MeshBatchSource` (материал + категория + тени + чанк 48 м), корни, коллайдеры и массы сохранены; трава снова пишет тени (21.12.2026). Культуры — процедурные меши `CropMeshFactory` (многоколосковые пучки; кукуруза с двумя початками, метёлкой и широкими листьями; подсолнечник с диском, тёмной серединкой и венком лепестков; свёкла с приподнятым бордовым корнеплодом и розеткой), рисуются GPU-инстансингом чанками 16×16 клеток с отсечением по камере, 6×6 рядками пучков на клетку и дальним LOD 4×4. Цвета частей задаёт 4×1 палитровая текстура на материал (UV выбирают слот), а `FieldView` рисует под растениями прежнюю текстуру поля (1 тексель на клетку в цвет культуры/стадии; нейтральная мозаика Stage 10 отменена 21.12.2026).
- Забор (6 секций `Fence Segment`), вывеска «ФЕРМА» (`Sign Model`) и стога сена (`Straw`, меш `Hay Bale`) — процедурные низкополигональные меши из `LowPolyMeshBuilder`/`LowPolyProps`; `WorldLabel` и коллайдеры сохранены. Blender в окружении отсутствует, поэтому отдельные FBX для них не создавались.

---

## 9. Stage 4 — техника и орудия

Все семь FBX лежат в `Assets/Resources/Models/Vehicles` и грузятся через `ModelLibrary`. Модели созданы в Blender 5.3.0, материалы заменены плоскими цветами; трисы и габариты проверены `Stage4Probe`.

| Файл | Трис в Unity | Материалы | Габариты, м | Использование | Коллайдер |
|---|---:|---:|---:|---|---|
| `Tractor.fbx` | 716 | 6 | 1.66 × 1.94 × 2.49 | Трактор игрока | `BoxCollider` |
| `Combine.fbx` | 416 | 4 | 4.40 × 3.17 × 5.80 | Комбайн, бункер 5 000 л | `BoxCollider` |
| `CombineHeader.fbx` | 96 | 4 | 6.16 × 1.26 × 1.96 | Жатка 6 м, дочерний объект комбайна | нет |
| `Trailer.fbx` | 432 | 3 | 2.58 × 1.99 × 5.42 | Прицеп 12 000 л | `BoxCollider` |
| `Plow.fbx` | 144 | 4 | 3.00 × 0.69 × 2.93 | Плуг 3 м | `BoxCollider` |
| `Seeder.fbx` | 380 | 4 | 4.00 × 1.55 × 2.52 | Сеялка 4 м | `BoxCollider` |
| `Spreader.fbx` | 224 | 3 | 1.90 × 1.78 × 2.33 | Разбрасыватель, разброс 12 м | `BoxCollider` |

- Одна задняя точка сцепки: орудие или прицеп крепятся в `localPosition.z ≈ −1.35`; одновременно не ставятся. Свободные орудия и прицепы стоят во дворе с `BoxCollider`.
- Визуальный перед трактора/комбайна — `+Z`, сцепка — `−Z`. У прицепа сцепка в origin, кузов уходит в `−Z`.
- Жатка крепится спереди комбайна; при поднятии смещается вверх на 0.45 м.
- Палитровые текстуры трактора Innerscene заменены плоскими материалами, чтобы Unity показывал цвет; исходный GLB остался в `_downloads`.
- Лимиты `Stage4Probe`: техника ≤ 5 000 трис, орудия ≤ 2 000; все модели проходят.

---

## 10. Stage 5 — экономика и UI

Новых скачанных моделей, текстур и звуков на Stage 5 нет. Использованы только существующие ассеты и код.

| Объект | Реализация | Трис | Примечание |
|---|---|---:|---|
| Прилавок магазина | Примитивы `Cube` + `WorldLabel` | 48 | Стол, два столба, крыша, ящик; коллайдер только у прилавка |
| Вывеска «МАГАЗИН» | `WorldLabel` / TMP | — | Кириллица через `Farm3D Cyrillic SDF` |
| Техника в магазине | Модели Stage 4 из `Resources/Models/Vehicles` | 96–716 | Пути заданы в `Resources/Data/machines.json` |
| Панели UI | uGUI + TMP, построение из кода | — | Магазин, рынок, календарь, помощь, карта, сохранения |
| Сохранения | JSON + `File` API | — | Без внешних плагинов и DLL |

- Магазин не добавляет новых FBX: покупка спавнит уже существующие модели трактора, комбайна, прицепа и орудий.
- Иконок и портретов техники нет; строки магазина текстовые, в стиле HUD.
- Карта и календарь рисуются uGUI-панелями, без спрайтов и текстур.
- Аудио на Stage 5 не добавлялось.

---

## 11. Правила обновления

1. Каждый новый файл получает ID и строку в § 2 (или § 3 для кастомного).
2. После импорта в Unity обновить `Трис`, `Материалы`, `Текстуры`, `Статус`.
3. Если трисы в Unity отличаются от Blender — писать реальные Unity-значения.
4. Если ассет отклонён — перенести в § 4 с причиной, не удалять строку.
5. Если лицензия неизвестна — статус `rejected`, пока не найдётся источник.
6. Не добавлять ассет без прямой ссылки на страницу/файл.
7. Все CC-BY — в `CREDITS.md` до первого публичного билда.
