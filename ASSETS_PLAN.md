# ASSETS_PLAN.md — план ассетов Farm3D Low-Poly

Дата: 27.11.2026.  
Проект: `C:\kawwi\farm3dclod`.  
Цель: собрать низкополигональный фермерский мир из CC0/CC-BY ассетов, не нарушая бюджеты, лицензии и правила загрузки.

> Актуальные статусы и фактические трисы — в `ASSETS.md`. Этот файл сохраняет исходный план; Stage 4 (техника и орудия) уже реализован.

---

## 1. Правила

1. **Лицензии.** Приоритет — CC0. CC-BY используется только там, где нет CC0-альтернативы, с обязательной атрибуцией в `CREDITS.md` и в титрах игры.
2. **Без логинов.** Никаких регистраций, капч, платных подписок и «войдите, чтобы скачать». Если сайт требует логин — ассет не берём, ищем замену.
3. **Форматы.** В `_downloads` качаем только `.glb`, `.gltf`, `.fbx`, `.obj`, `.png`, `.jpg`, `.zip`. Папки `Blend` из паков пропускаем.
4. **Безопасность.** Скачанные архивы распаковываем только после просмотра списка файлов. Никогда не запускаем `.exe`, `.bat`, `.cmd`, `.ps1`, `.dll`, `.msi`, `.vbs`, `.js` из архивов.
5. **Стиль.** Low-poly, flat shading, 5–8 цветов, без фотореалистичных PBR-текстур. Один материал на модель, где возможно; максимум два.
6. **Масштаб.** 1 unit = 1 m. Origin — низ по центру. Перед модели — +Z.
7. **Бюджеты.** Проп ≤ 500 трис, здание ≤ 3 000, техника ≤ 5 000, орудие ≤ 2 000. Для персонажа и животных — отдельные лимиты (см. § 7).
8. **Учёт.** Каждый скачанный и импортированный ассет фиксируется в `ASSETS.md`: автор, лицензия, ссылка, трисы, материалы, текстуры, статус.
9. **Единственный источник истины.** Если модель из пака и её зеркало на Poly Pizza отличаются по трисам/масштабу, в `ASSETS.md` пишем реальные данные проверенного файла, а не данные сайта.

---

## 2. Проверенные источники

### 2.1. Основные паки

| Пак | Автор | Лицензия | Моделей | Форматы | Роль | Страница | Скачивание |
|---|---|---|---:|---|---|---|---|
| Farm Buildings Pack | Quaternius | CC0 1.0 | 13 | FBX, OBJ, Blend | Амбары, силосы, мельницы, заборы, колодец | https://quaternius.com/packs/farmbuildings.html | [Google Drive](https://drive.google.com/drive/folders/1gdZ39vcLML_ULU5sHirkKQ-gEkk458Ak?usp=sharing) |
| Ultimate Crops Pack | Quaternius | CC0 1.0 | 102 | FBX, OBJ, Blend | Пшеница, кукуруза, трава, цветы, 5 стадий | https://quaternius.com/packs/ultimatecrops.html | [Google Drive](https://drive.google.com/drive/folders/1uhbi-NWp7pwqOGtraBZurbphyxAvoABZ?usp=sharing) |
| Farm Animal Pack | Quaternius | CC0 1.0 | 7 | FBX, OBJ, Blend | Корова, овца, свинья, лошадь, коза/лама, собака, зебра | https://quaternius.com/packs/farmanimal.html | [Google Drive](https://drive.google.com/drive/folders/1is1ax2V0mIEDS7BbbzBV_x2Pabya1dVJ?usp=sharing) |
| Ultimate Nature Pack | Quaternius | CC0 1.0 | 150 | FBX, OBJ, Blend | Деревья, кусты, камни, трава, цветы | https://quaternius.com/packs/ultimatenature.html | [Google Drive](https://drive.google.com/drive/folders/1-Kl0L_Jg8awbh0S5T-z3zxh4mVlnxTpa?usp=sharing) |
| Nature Kit | Kenney | CC0 1.0 | 330 файлов | GLB, FBX, OBJ | Резервная природа | https://kenney.nl/assets/nature-kit | Кнопка Download на странице |
| Low Poly Farm Tractor | Innerscene | CC0 1.0 | 1 | GLB | Основной трактор | https://www.innerscene.com/tools/library/3d-parts/low-poly-farm-tractor-5c3dc680 | [Прямой GLB](https://www.innerscene.com/api/library/low-poly-farm-tractor-5c3dc680/download) |

### 2.2. Индивидуальные CC0-модели Quaternius на Poly Pizza

Poly Pizza отдаёт готовые GLB по прямым статическим ссылкам без логина. Это удобнее, чем качать целый пак, и не упирается в квоту Google Drive.

| Модель | Страница | Прямой GLB | Трис | Материалы | Примечание |
|---|---|---|---:|---:|---|
| Farmer | https://poly.pizza/m/7pn3R6hPvE | https://static.poly.pizza/81f2f0cf-6f53-4b57-92ea-dba0928620f2.glb | 5 476 | 8 | 24 анимации, 62 кости; удалить `Icosphere` |
| House | https://poly.pizza/m/L7h0SjZX2K | https://static.poly.pizza/502869d8-98f4-42c5-a634-905add0d07b3.glb | 1 028 | 2 | Маленький макет; масштабировать ×4–5 |
| Big Barn | https://poly.pizza/m/q1N3xn2SpC | https://static.poly.pizza/613c3274-c1d2-409e-82f7-9ae4db261e56.glb | 4 220 | 4 | Чуть выше бюджета; decimate до ≤3 000 |
| Open Barn | https://poly.pizza/m/ZIdWHxYsUv | https://static.poly.pizza/42b1eade-d1dc-43c8-9769-cfc5ded6c3e6.glb | 1 612 | 5 | Мастерская / навес для техники |
| Silo | https://poly.pizza/m/5GhLrv5Ce3 | https://static.poly.pizza/3944662c-ccdd-440d-94bf-a1e37624a536.glb | 1 592 | 5 | 3.67 × 3.51 × 9.07 м |
| Chicken Coop | https://poly.pizza/m/DM0F8siLam | https://static.poly.pizza/3f01eddc-5941-42f5-acb7-363f9db61fd8.glb | 948 | 5 | 2.4 × 2.15 × 1.85 м |
| Wheat | https://poly.pizza/m/lPspzfC8Pu | https://static.poly.pizza/799054f9-931b-4c31-8811-b5199bf94e59.glb | 408 | 1 | Зрелый сноп 1.1 м; стадии — масштабом/цветом |
| Corn | https://poly.pizza/m/IhhB7kGaAQ | https://static.poly.pizza/89af1f9b-305a-40a0-8c7a-e2ad81a529b9.glb | 734 | 2 | 0.82 × 1.98 × 1.10 м; decimate до ≤500 |
| Grass | https://poly.pizza/m/UGTOzcO3P2 | https://static.poly.pizza/99357ca2-6364-4990-8d4c-9bc5a1a5e859.glb | 574 | 1 | Два клампа: 516 + 58; decimate до ≤500 |
| Cow | https://poly.pizza/m/5XSc2Fka3F | https://static.poly.pizza/48c5f4af-07d6-4493-a261-0919967afe85.glb | 796 | 3 | 6 анимаций; удалить `Icosphere` |
| Sheep | https://poly.pizza/m/C39AUXUUes | https://static.poly.pizza/a4bd2c4e-fe71-4dbd-9881-cf3ac8a00bbf.glb | 610 | 2 | 2 анимации; удалить `Icosphere` |
| Pig | https://poly.pizza/m/TNvG3QUFlp | https://static.poly.pizza/665ee586-6494-4fbd-be46-fcbe600f653e.glb | 562 | 2 | 2 анимации; удалить `Icosphere` |
| Chicken | https://poly.pizza/m/ineV9pU5VL | https://static.poly.pizza/a0001762-9352-48c3-9abd-be91e42db114.glb | 2 984 | 5 | 9 анимаций; decimate до ≤1 500 |
| Goat | https://poly.pizza/m/d7dImmjtF8E | https://static.poly.pizza/6f11087b-2aae-4bea-8a18-c1e8428d31b0.glb | 958 | 1 | Без анимаций; опционально |

> Проверка выполнена 27.11.2026 через Blender 5.3.0: импорт GLB, подсчёт `loop_triangles`, размеры, материалы, список действий. Файлы лежат во временной папке и в проект пока не добавлены.

### 2.3. Резервные и вспомогательные источники

| Ассет | Автор | Лицензия | Трис | Ссылка | Когда использовать |
|---|---|---|---:|---|---|
| Tractor | Poly by Google | CC BY 3.0 | ~2 800 | https://poly.pizza/m/5TGoA5N14c5 | Если Innerscene не подойдёт по стилю/материалам |
| Cultivator | Daniel Doran | CC BY 3.0 | ~700 | https://poly.pizza/m/92k_3jmWtZ6 | Резерв для культиватора |
| Combine Harvester | Grab3D | CC0 1.0 | 34 488 | https://grab3d.com/models/vehicles/combine-harvester/ | Только референс или decimate до ≤5 000; 2K PBR не в стиле |
| Combine Harvester | kernelCAD | CC0 1.0 | 448 | https://kernelcad.com/catalog/farm-machinery/combine-harvester/ | Референс; прямого файла нет, экспорт через веб-студию |
| Farm Plow / Seed Drill / Trailer | Grab3D | CC0 1.0 | 10 600 / 22 600 / 31 568 | https://grab3d.com/kits/cozy-farm/ | Только референс; слишком высокополигональные |
| UI Pack / Game Icons | Kenney | CC0 1.0 | — | https://kenney.nl/assets/ui-pack | Опционально на Stage 5 |
| Audio packs | Kenney | CC0 1.0 | — | https://kenney.nl/assets/category:Audio | Stage 6, звук техники/UI |

**Почему не берём Grab3D как основной источник:** 34 тыс. трис и 2K PBR-текстуры не соответствуют бюджету 5 000 и flat-shaded стилю. После decimate и уменьшения текстур модель всё равно будет выбиваться из Quaternius-палитры. Используем как визуальный референс для собственного комбайна.

---

## 3. Карта ассетов по игровым задачам

### 3.1. Фермерский двор и здания

| Нужно | Основной ассет | Трис | Бюджет | Этап | Примечание |
|---|---|---:|---:|---|---|
| Дом фермера | Quaternius House | 1 028 | 3 000 | 3 | Масштаб ×4–5; добавить крыльцо/трубу при необходимости |
| Мастерская / гараж | Quaternius Open Barn | 1 612 | 3 000 | 3 | Ворота, верстак, ящики |
| Склад / сенной амбар | Quaternius Big Barn | 4 220 | 3 000 | 3 | Decimate до 2 800–3 000 |
| Силос ×2 | Quaternius Silo | 1 592 | 3 000 | 3 | Один у амбара, один у элеватора |
| Курятник | Quaternius Chicken Coop | 948 | 3 000 | 7 | Stage 7 |
| Ветряная мельница | Quaternius Windmill | TBD | 3 000 | 3 | Из пака; проверить трисы |
| Ветряной насос | Quaternius TowerWindmill | TBD | 3 000 | 3 | Из пака |
| Водонапорная башня | Quaternius WaterTower | TBD | 3 000 | 3 | Из пака |
| Колодец | Quaternius Well | TBD | 500 | 3 | Из пака |
| Забор | Quaternius Fence / Fence2 | TBD | 500 | 3 | Модульные сегменты; static batching |
| Магазин | Custom / Open Barn + вывеска | ≤3 000 | 3 000 | 5 | Простая коробка с навесом и TMP-вывеской |
| Элеватор (sell point) | Silo + custom hopper | ≤3 000 | 3 000 | 5 | Силос + приёмный бункер + вывеска |
| Рынок (sell point) | Custom stall | ≤500 | 500 | 5 | Навес, прилавок, ящики |
| Кормовой завод | Custom | ≤3 000 | 3 000 | 8 | Одно производство |
| Топливный бак / колонка | Custom | ≤500 | 500 | 4 | Заправка техники |
| Вывески | TMP-текст на кваде | ≤20 | 500 | 3 | Без текстур, кириллица через TMP |

### 3.2. Культуры

| Культура | Основной ассет | Трис | Стадии | Примечание |
|---|---|---:|---|---|
| Пшеница | Quaternius Wheat | 408 | 5 | Масштаб 0.25 / 0.45 / 0.7 / 0.9 / 1.0 + оттенок |
| Ячмень | Quaternius Wheat (recolor) | 408 | 5 | Светлее, чуть ниже; отдельный материал |
| Рапс | Quaternius Flower / custom | ≤300 | 5 | Жёлтые цветы, зелёный стебель; проверить пак |
| Кукуруза | Quaternius Corn | 734 → ≤500 | 5 | Масштаб по стадиям; mature 1.98 м |
| Трава | Quaternius Grass | 574 → ≤500 | 3–4 | Клампами; уборка косилкой |

**Если пак Ultimate Crops недоступен:** используем один зрелый кламп на культуру и 5 стадий через масштаб/цвет. Это хуже визуально, но полностью сохраняет механику. Пак даёт готовые `Wheat_1..4`, `Corn_1..4`, `Grass_1..4`, `Flower_1..4`, `*_Crop`, `*_Harvested`.

### 3.3. Техника и орудия

| Нужно | Основной ассет | Трис | Бюджет | Этап | Примечание |
|---|---|---:|---:|---|---|
| Трактор | Innerscene Low Poly Farm Tractor | 716 | 5 000 | 4 | 6 материалов, 64×64 текстуры, отдельные колёса |
| Комбайн | Custom Blender | ≤5 000 | 5 000 | 4 | Жатка 6 м, бункер 5 000 л, выгрузной шнек |
| Прицеп | Custom Blender | ≤5 000 | 5 000 | 4 | 12 000 л, сцепка, задний борт |
| Плуг | Custom Blender | ≤2 000 | 2 000 | 4 | 3 м |
| Культиватор | Custom / Poly Pizza Cultivator | ≤2 000 | 2 000 | 4 | 4 м; резерв CC-BY 700 трис |
| Сеялка | Custom Blender | ≤2 000 | 2 000 | 4 | 4 м, бак семян |
| Разбрасыватель удобрений | Custom Blender | ≤2 000 | 2 000 | 4 | 12 м, бак |
| Каток | Custom Blender | ≤2 000 | 2 000 | 4 | 6 м |
| Косилка | Custom Blender | ≤2 000 | 2 000 | 4 | 6 м |
| Прополочник | Custom Blender | ≤2 000 | 2 000 | 4 | 6 м |
| Опрыскиватель | Custom Blender | ≤2 000 | 2 000 | 4 | 12 м, бак |
| Разбрасыватель извести | Custom Blender | ≤2 000 | 2 000 | 4 | 12 м, бак |
| Жатка | Часть комбайна | ≤2 000 | 2 000 | 4 | Съёмная/анимируемая |

**Почему техника кастомная:** готовые CC0-комбайны и прицепы на найденных сайтах — 10–35 тыс. трис и 2K PBR. Простая low-poly модель из boxes/cylinders в Blender быстрее вписывается в бюджет и стиль, чем decimate + перетекстурирование.

### 3.4. Персонаж и животные

| Нужно | Основной ассет | Трис | Бюджет | Этап | Примечание |
|---|---|---:|---:|---|---|
| Фермер | Quaternius Farmer | 5 476 | 6 000 | 3 | 24 анимации; Idle/Walk/Run/Interact |
| Корова | Quaternius Cow | 796 | 2 500 | 7 | 6 анимаций; Idle/Walk/WalkSlow |
| Курица | Quaternius Chicken | 2 984 → ≤1 500 | 1 500 | 7 | 9 анимаций; decimate |
| Овца | Quaternius Sheep | 610 | 2 500 | 7+ | Опционально |
| Свинья | Quaternius Pig | 562 | 2 500 | 7+ | Опционально |
| Коза | Quaternius Goat | 958 | 2 500 | 7+ | Без анимаций; опционально |
| Лошадь | Quaternius Horse | TBD | 2 500 | 8 | Из пака; опционально |

### 3.5. Природа и пропы

| Нужно | Основной ассет | Трис | Бюджет | Этап | Примечание |
|---|---|---:|---:|---|---|
| Деревья ×4–6 | Ultimate Nature | ≤800 | 800 | 3 | 2–3 LOD; разные цвета |
| Кусты ×3 | Ultimate Nature | ≤300 | 500 | 3 | |
| Камни ×3 | Ultimate Nature | ≤300 | 500 | 3 | |
| Трава/цветы | Ultimate Nature / Kenney | ≤100 | 500 | 3 | Instancing |
| Сено/тюки | Farm Buildings | TBD | 500 | 3 | Из пака |
| Ящики/бочки | Custom / Farm Buildings | ≤500 | 500 | 3 | |
| Зерновые кучи | Custom | ≤300 | 500 | 4 | Для продажи/погрузки |

### 3.6. UI и звук

| Нужно | Решение | Лицензия | Этап |
|---|---|---|---|
| Шрифт с кириллицей | Системный Segoe UI через `Font.CreateDynamicFontFromOSFont` + TMP | Системный | 1 |
| Панели/кнопки | Код, 9-slice через `Sprite.Create` | — | 1 |
| Иконки | Опционально Kenney UI Pack / Game Icons | CC0 | 5 |
| Звуки техники/UI | Kenney Audio Packs | CC0 | 6 |
| Музыка | Не планируется в MVP | — | — |

---

## 4. Проверенные данные моделей

Данные ниже получены импортом GLB в Blender 5.3.0 и подсчётом треугольников. Это основа для `ASSETS.md`; после импорта в Unity трисы могут незначительно измениться из-за триангуляции.

| ID | Ассет | Трис | Материалы | Размеры, м | Анимации | Файл |
|---|---|---:|---:|---|---:|---|
| CHR-001 | Farmer | 5 476 | 8 | ~1.8 в высоту | 24 | 1.37 МБ |
| VEH-001 | Tractor | 716 | 6 | 2.485 × 1.660 × 1.940 | колёса | 68 КБ |
| BLD-001 | Big Barn | 4 220 | 4 | 7.73 × 8.05 × 7.89 | — | 187 КБ |
| BLD-002 | Open Barn | 1 612 | 5 | 5.74 × 6.18 × 4.74 | — | 75 КБ |
| BLD-003 | Silo | 1 592 | 5 | 3.67 × 3.51 × 9.07 | — | 69 КБ |
| BLD-004 | Chicken Coop | 948 | 5 | 2.41 × 2.15 × 1.85 | — | 48 КБ |
| BLD-005 | House | 1 028 | 2 | 0.87 × 0.77 × 1.17 | — | 58 КБ |
| CROP-001 | Wheat | 408 | 1 | 0.36 × 1.10 × 0.36 | — | 24 КБ |
| CROP-002 | Corn | 734 | 2 | 0.82 × 1.98 × 1.10 | — | 43 КБ |
| CROP-003 | Grass | 574 | 1 | 0.75 × 0.51 × 0.50 | — | 768 КБ |
| ANI-001 | Cow | 796 | 3 | ~2.5 в длину | 6 | 331 КБ |
| ANI-002 | Sheep | 610 | 2 | ~1.5 в длину | 2 | 157 КБ |
| ANI-003 | Pig | 562 | 2 | ~1.5 в длину | 2 | 160 КБ |
| ANI-004 | Chicken | 2 984 | 5 | ~0.4 в высоту | 9 | 140 КБ |
| ANI-005 | Goat | 958 | 1 | ~1.4 в высоту | 0 | 283 КБ |

**Про `Icosphere`:** у Farmer, Cow, Sheep, Pig и Chicken в GLB есть лишний объект `Icosphere` (80 трис, 2 м). Это служебный/теневой прокси. Удаляем при импорте, иначе он будет висеть в сцене и ломать bounding box.

**Про масштаб животных:** локальные размеры мешей в GLB могут быть в сантиметрах/дециметрах (арматура часто имеет scale 100). Нормализуем по мировому bounding box: корова ~1.5 м в холке и ~2.5 м в длину, курица ~0.4 м, фермер 1.8 м. Не полагаемся на «родной» масштаб файла.

---

## 5. Скачивание

### 5.1. Порядок

1. Создать `C:\kawwi\farm3dclod\_downloads`.
2. Сначала скачать индивидуальные GLB с Poly Pizza: они без логина, без квоты и уже проверены.
3. Потом попробовать паки Quaternius через Google Drive. Если квота «Too many users have viewed or downloaded this file» — не блокироваться, использовать Poly Pizza-зеркала и повторить позже.
4. Kenney Nature Kit — только через кнопку Download на странице (подписанная ссылка генерируется заново и быстро истекает; старую ссылку из checkpoint использовать нельзя — она уже отдаёт 404).
5. Innerscene — прямым GET-запросом (HEAD возвращает 405, это нормально).
6. Резервные Grab3D/Poly Pizza CC-BY — только если основной ассет не подошёл.

### 5.2. Примеры команд

```powershell
$dl = "C:\kawwi\farm3dclod\_downloads"
New-Item -ItemType Directory -Force $dl

# Poly Pizza: прямой CC0 GLB
Invoke-WebRequest -UseBasicParsing `
  "https://static.poly.pizza/81f2f0cf-6f53-4b57-92ea-dba0928620f2.glb" `
  -OutFile "$dl\chr_farmer.glb"

# Innerscene: GET, не HEAD
Invoke-WebRequest -UseBasicParsing `
  "https://www.innerscene.com/api/library/low-poly-farm-tractor-5c3dc680/download" `
  -OutFile "$dl\veh_tractor_innerscene.glb"

# Хеш и размер
Get-FileHash "$dl\chr_farmer.glb" -Algorithm SHA256
Get-Item "$dl\chr_farmer.glb" | Select-Object Name, Length
```

### 5.3. Проверка файлов

```powershell
# GLB: первые 4 байта должны быть "glTF"
Format-Hex "$dl\chr_farmer.glb" -Count 4

# ZIP: первые 2 байта "PK"
Format-Hex "$dl\kenney_nature.zip" -Count 2

# Список файлов в ZIP без распаковки
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::OpenRead("$dl\kenney_nature.zip").Entries |
  Select-Object FullName, Length
```

**Запрещённые расширения в архивах:** `.exe`, `.bat`, `.cmd`, `.ps1`, `.dll`, `.msi`, `.vbs`, `.js`, `.scr`, `.com`. Если такие файлы есть — архив не распаковываем, удаляем, ищем другой источник.

### 5.4. Известные проблемы (проверено)

| Проблема | Симптом | Решение |
|---|---|---|
| Google Drive quota | HTML «Quota exceeded» вместо FBX | Использовать Poly Pizza-зеркало; повторить позже |
| Kenney signed link | 404 на старую `download-link` | Открыть страницу и нажать Download заново |
| Poly Pizza login | Кнопка Download просит аккаунт | Прямые `static.poly.pizza/*.glb` работают без логина; если 403 — пропустить |
| Innerscene HEAD | 405 Method Not Allowed | Использовать GET |
| Grab3D high-poly | 34 488 трис, 2K PBR | Только референс/decimate; не основной ассет |
| kernelCAD | Нет прямой ссылки на файл | Только референс; не тратить время на экспорт |

---

## 6. Импорт и подготовка

### 6.1. Blender-скрипт

Создать `Tools/AssetPrep/import_glb.py` на Stage 3. Скрипт:

1. `bpy.ops.wm.read_factory_settings(use_empty=True)`.
2. `bpy.ops.import_scene.gltf(filepath=...)`.
3. Удалить объекты с именем `Icosphere` (служебный прокси Quaternius).
4. Применить трансформации (`Object > Apply > All Transforms`).
5. Поставить origin в низ по центру: 3D-курсор в (0,0,0), `Origin to 3D Cursor`, затем сдвинуть меш так, чтобы минимум Z = 0.
6. Масштабировать под целевую таблицу § 6.3.
7. `Shade Flat`; отключить auto-smooth.
8. Удалить неиспользуемые материалы; по возможности свести палитру к 1–2 материалам.
9. Экспортировать FBX:
   - `use_selection=True`;
   - `apply_scale_options='FBX_SCALE_ALL'`;
   - `axis_forward='-Z'`, `axis_up='Y'`;
   - `bake_anim=True` для анимированных моделей;
   - `mesh_smooth_type='FACE'` (flat).

**Ориентация:** в Blender модель должна смотреть в **−Y**. При экспорте с `Forward = -Z`, `Up = Y` в Unity она смотрит в **+Z**. Проверить на модели с явным «передом» (трактор, фермер) и при необходимости добавить поворот на 180° в prefab.

### 6.2. Unity Import Settings

| Параметр | Значение |
|---|---|
| Scale Factor | 1 |
| Convert Units | On |
| Bake Axis Conversion | On (проверить на тракторе) |
| Import Cameras/Lights | Off |
| Read/Write | Off |
| Generate Colliders | Off |
| Normals | Import |
| Tangents | None |
| Mesh Compression | Off (модели маленькие) |
| Optimize Mesh | On |
| Animation Type | Generic (для животных/фермера) |
| Avatar Definition | Create From This Model |
| Materials | Extract Materials → назначить палитру вручную |
| Texture Type | Sprite/Default, Point, no mipmaps для 64×64 палитры |

### 6.3. Целевые размеры

| Объект | Цель |
|---|---|
| Фермер | 1.80 м в высоту |
| Корова | 1.50 м в холке, 2.50 м в длину |
| Курица | 0.40 м в высоту |
| Овца | 0.90 м в холке |
| Свинья | 0.80 м в холке |
| Трактор | 2.485 × 1.660 × 1.940 м (уже верно) |
| Комбайн | ~3.5 м в ширину, ~7 м в длину, ~3.8 м в высоту; жатка 6 м |
| Прицеп | ~2.5 м в ширину, ~6 м в длину |
| Дом | ~6 × 5 × 6 м |
| Амбар | ~8 × 8 × 8 м |
| Силос | 3.7 × 3.5 × 9.1 м |
| Курятник | 2.4 × 2.2 × 1.9 м |
| Пшеница | 1.0–1.2 м |
| Кукуруза | 2.0 м |
| Трава | 0.5 м |

### 6.4. Анимации

| Модель | Клипы | Использование |
|---|---|---|
| Farmer | `Idle`, `Walk`, `Run`, `Interact`, `Wave` | Idle в покое, Walk/Run по скорости, Interact у магазина |
| Cow | `Idle`, `Walk`, `WalkSlow`, `Run` | Пастбище/коровник |
| Chicken | `Idle`, `Walk`, `Bite` | Курятник/двор |
| Sheep/Pig | `Idle`, `Walk` | Опционально |

Настройки: loop для Idle/Walk/Run, `Bake Root Motion` off, скорость клипа синхронизировать со скоростью движения. Не проигрывать `Death`/`Gun_Shoot`/`Sword_Slash` — они не нужны.

### 6.5. LOD и коллайдеры

- Деревья: LOD0 ≤800, LOD1 ≤300, LOD2 — билборд/простой крест.
- Здания: LOD0 полный, LOD1 упрощённый; на дальних дистанциях — static batching.
- Техника: LOD не обязателен, но кабина/колёса — отдельные меши для анимации.
- Коллайдеры: box/convex, не mesh collider. Для забора — box на сегмент. Для деревьев — capsule/cylinder.
- Растения: без коллайдеров; поле — единый box-триггер.

---

## 7. Бюджеты и оптимизация

### 7.1. Бюджеты

| Категория | Бюджет | Проверено |
|---|---:|---|
| Проп | ≤500 | Wheat 408 ✓ |
| Растение (кламп) | ≤500 | Corn 734 → decimate; Grass 574 → decimate |
| Здание | ≤3 000 | Open Barn 1 612 ✓; Big Barn 4 220 → decimate |
| Техника | ≤5 000 | Tractor 716 ✓ |
| Орудие | ≤2 000 | Custom |
| Животное | ≤2 500 | Cow 796 ✓; Chicken 2 984 → decimate |
| Персонаж | ≤6 000 | Farmer 5 476 ✓ |
| Материалов на модель | 1–2 | Tractor 6 → свести к 2–3 |
| Текстура | ≤512, палитра 64–256 | Tractor 64×64 ✓ |

### 7.2. План decimate

| Модель | Исходно | Цель | Метод |
|---|---:|---:|---|
| Big Barn | 4 220 | 2 800 | Decimate Collapse 0.66, сохранить силуэт |
| Corn | 734 | 500 | Decimate 0.68 |
| Grass | 574 | 450 | Decimate 0.78 или удалить мелкий кламп |
| Chicken | 2 984 | 1 200 | Decimate 0.40, проверить анимацию |
| Grab3D Combine (если) | 34 488 | 5 000 | Decimate 0.15 + текстура 512; только fallback |

### 7.3. Материалы и текстуры

- Quaternius: палитровые материалы, часто 2–8 на модель. Свести к 1–2 через `MaterialPropertyBlock` или общий атлас.
- Innerscene Tractor: 6 материалов, 6 текстур 64×64. Оставить как есть на Stage 4; при оптимизации — собрать в один атлас 128×128.
- Custom Blender: один материал с vertex colors или палитрой 64×64.
- Отключить mipmaps для палитр, `FilterMode.Point`, `Compression.None`.
- Все материалы — `Standard` с `Smoothness = 0`, без normal map; или `Unlit` для растений.

### 7.4. Draw calls

- Растения — `Graphics.DrawMeshInstanced` по стадиям/культурам.
- Заборы, деревья, камни — static batching.
- Здания — отдельные prefab'ы, но общий материал.
- UI — один Canvas, батчинг через один атлас (если иконки).

---

## 8. Лицензии и атрибуция

### 8.1. CC0

Quaternius, Kenney, Innerscene, Grab3D, kernelCAD — CC0 1.0. Атрибуция не обязательна, но мы указываем авторов в `CREDITS.md` и в титрах.

### 8.2. CC BY 3.0

Если используем резервные модели:

| Модель | Автор | Лицензия | Ссылка | Изменения |
|---|---|---|---|---|
| Tractor | Poly by Google | CC BY 3.0 | https://poly.pizza/m/5TGoA5N14c5 | Масштаб, материалы, возможно decimate |
| Cultivator | Daniel Doran | CC BY 3.0 | https://poly.pizza/m/92k_3jmWtZ6 | Масштаб, материалы |

**Текст атрибуции:**
> "Tractor" by Poly by Google, licensed under CC BY 3.0. Source: https://poly.pizza/m/5TGoA5N14c5. Modified: scaled, materials adjusted.
> "Cultivator" by Daniel Doran, licensed under CC BY 3.0. Source: https://poly.pizza/m/92k_3jmWtZ6. Modified: scaled, materials adjusted.

### 8.3. Хранение лицензий

- `Assets/ThirdParty/<Pack>/LICENSE.txt` — оригинальный текст.
- `CREDITS.md` в корне — сводка.
- `ASSETS.md` — построчный реестр.
- В игре — экран Credits в HelpUI (Stage 5).

---

## 9. План по этапам

| Этап | Ассеты |
|---|---|
| Stage 1 | Ничего внешнего: примитивы, серый пол, капсула, HUD |
| Stage 2 | Ничего внешнего: кубы/капсулы для поля и техники |
| Stage 3 | Farmer, House, Open Barn, Big Barn (decimate), Silo, Wheat/Corn/Grass, деревья/камни, заборы |
| Stage 4 | Innerscene Tractor, custom Combine/Trailer/орудия, топливный бак |
| Stage 5 | UI-иконки (опционально), вывески, рынок, элеватор |
| Stage 6 | Звуки Kenney (опционально), партиклы |
| Stage 7 | Cow, Chicken, Chicken Coop, кормушки/поилки |
| Stage 8 | LOD, decimate, атласы, финальные Credits |

---

## 10. Чек-лист Stage 3

- [ ] Создать `_downloads` и `Assets/ThirdParty`.
- [ ] Скачать 15 индивидуальных GLB с Poly Pizza (список § 2.2).
- [ ] Проверить GLB-заголовки и хеши.
- [ ] Попробовать скачать паки Quaternius (FBX-папки); при квоте — использовать зеркала.
- [ ] Скачать Kenney Nature Kit через кнопку Download.
- [ ] Проверить архивы на запрещённые файлы.
- [ ] Конвертировать GLB → FBX через Blender.
- [ ] Удалить `Icosphere`, выставить origin, масштаб, flat shading.
- [ ] Импортировать в Unity, назначить материалы.
- [ ] Прогнать бюджеты, записать реальные трисы в `ASSETS.md`.
- [ ] Собрать prefab'ы с коллайдерами.
- [ ] Сделать скриншот фермерского двора.
- [ ] Обновить `PROGRESS.md`.

---

## 11. Риски

| Риск | Вероятность | Мера |
|---|---|---|
| Google Drive quota | Высокая | Poly Pizza-зеркала; повторить позже |
| Poly Pizza 403/логин | Средняя | Пропустить модель; custom/Blender |
| Масштаб GLB «плавает» | Высокая | Нормализация по bounding box, таблица § 6.3 |
| Анимации ломаются при decimate | Средняя | Decimate до риггинга или тест в Blender |
| 2K PBR у Grab3D | Высокая | Не использовать как основной; только референс |
| Стиль Kenney отличается от Quaternius | Средняя | Использовать только как дальний план/резерв |
| Не хватает модели (комбайн, прицеп) | Высокая | Custom Blender по бюджетированным примитивам |
| Кириллица в TMP | Высокая | Системный шрифт, проверка на Stage 1 |
| Слишком много материалов | Средняя | Палитра, атлас, `MaterialPropertyBlock` |

---

## 12. Итог

- **Основа:** Quaternius (здания, культуры, животные, природа, фермер) + Innerscene (трактор) + custom Blender (комбайн, прицеп, орудия, магазины).
- **Лицензии:** всё CC0, кроме двух резервных CC-BY моделей; атрибуция готова.
- **Бюджеты:** основные модели уже вписываются; Big Barn, Corn, Grass и Chicken требуют decimate.
- **Скачивание:** начинать с Poly Pizza, паки — после; квота Google Drive не блокирует Stage 3.
- **Стиль:** flat-shaded low-poly, 5–8 цветов, палитровые текстуры 64–256.
