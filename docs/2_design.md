# 2.1 Контекстне та контейнерне моделювання системи (C4 Model: Context & Container)

## C4 Level 1 (System Context)

```mermaid
C4Context
    title C4 Level 1: System Context — Кінематична система PCG та DDA

    Person(player, "Гравець", "Керує персонажем у 2D-просторі; опосередковано впливає на генерацію.")
    Person(developer, "Розробник / Геймдизайнер", "Налаштовує KinematicProfile, DifficultyCurve та аналізує звіти.")
    System_Ext(ci_pipeline, "CI/CD (GitHub Actions)", "Запускає пакетну генерацію, бенчмарки та перевірку детермінізму.")

    %% Порядок у нижньому ряду: Godot (зліва) — Система PCG (по центру) — ФС (справа)
    System_Ext(godot_engine, "Godot Engine (v4.3+)", "Фізична симуляція (120 Гц), рендеринг та редактор (Editor UI).")
    System(pcg_system, "Система кінематичної PCG та DDA", "Синтезує 2D-сегменти (Q32.32 Fixed-Point) та адаптує складність у реальному часі.")
    SystemDb_Ext(local_fs, "Локальна файлова система", "Конфіги, Fallback Cache, логи помилок, снапшоти (без PII) та звіти QA.")

    Rel(player, godot_engine, "Керує актором<br/>«Гравець»", "OS Input (HID)")
    Rel(developer, godot_engine, "Редагує профілі та<br/>переглядає параболи", "Godot Editor UI")

    Rel(godot_engine, pcg_system, "Кадри гравця, події<br/>та конфігурації", "GodotSharp / .NET 8")
    Rel(pcg_system, godot_engine, "Binary Segment Buffer<br/>та дані траєкторій", "Little-Endian / API")

    Rel(ci_pipeline, pcg_system, "Пакетна генерація<br/>та верифікація", "CLI / Headless")
    Rel(pcg_system, local_fs, "Валідація конфігів, кеш,<br/>логи та SHA-256 звіти", "System.IO")

    %% Стилізація для читабельності на темній темі та розведення підписів
    UpdateRelStyle(player, godot_engine, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="-60", $offsetY="-20")
    UpdateRelStyle(developer, godot_engine, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-30")
    UpdateRelStyle(ci_pipeline, pcg_system, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="20", $offsetY="-20")
    UpdateRelStyle(godot_engine, pcg_system, $textColor="#e0e0e0", $lineColor="#888888", $offsetY="-40")
    UpdateRelStyle(pcg_system, godot_engine, $textColor="#e0e0e0", $lineColor="#888888", $offsetY="30")
    UpdateRelStyle(pcg_system, local_fs, $textColor="#e0e0e0", $lineColor="#888888", $offsetY="-35")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

### Опис вузлів та акторів (Level 1)

- **Гравець (Person):** Кінцевий користувач, який керує ігровим персонажем у двовимірному просторі. Взаємодіє із системою опосередковано через ігровий рушій; патерни його руху та спрацювання компенсаторних механік формують вхідну телеметрію для модуля динамічної адаптації складності (DDA).
- **Розробник / Геймдизайнер (Person):** Інженер-проєктувальник, який задає фізичні константи руху (`KinematicProfile`), налаштовує криві розподілу складності (`DifficultyCurve`) та візуально верифікує розрахункові траєкторії в редакторі (SRS-FUN-12, SRS-FUN-13).
- **CI/CD Конвеєр — GitHub Actions (External System):** Зовнішнє середовище автоматизації, яке ініціює пакетну генерацію рівнів, бенчмарки продуктивності (`BenchmarkDotNet`) та матричну перевірку побітового детермінізму (`Linux` / `Windows`) у headless-режимі (SRS-FUN-14, SRS-FUN-15, SRS-NFR-INFR-1).
- **Godot Engine v4.3+ (External System):** Хост-середовище (Runtime та Editor), що виконує 2D-фізичну симуляцію з фіксованим кроком $\Delta t = 1/120\text{ с}$, рендеринг сцени та надає графічний інтерфейс редагування ресурсів.
- **Система кінематичної PCG та DDA (Target System):** Цільова програмна підсистема, що здійснює детермінований синтез 2D-сегментів (`100 × 50` комірок) на базі арифметики з фіксованою комою `Q32.32`, гарантує досяжність шляхом побудови `ReachabilityGraph` та асинхронно адаптує складність на основі телеметрії.
- **Локальна файлова система (External Storage):** Файлове сховище ОС для зберігання конфігураційних файлів (`.json`, `.tres`), попередньо верифікованих резервних шаблонів (`Fallback Cache`), локальних логів помилок, знеособлених зрізів телеметрії (без PII) та звітів верифікації.

### Протоколи та канали взаємодії (Level 1)

| **Джерело** | **Призначення** | **Протокол / Механізм** | **Призначення взаємодії та вимоги SRS** |
| --- | --- | --- | --- |
| Гравець | Godot Engine | `OS Input Events (HID)` | Передача сигналів керування актором «Гравець» із пристроїв вводу. |
| Розробник | Godot Engine | `Godot Editor UI / Custom Resource` | Редагування параметрів `KinematicProfile` і `DifficultyCurve` без зміни коду (SRS-FUN-12). |
| Godot Engine | Система PCG та DDA | `GodotSharp P/Invoke / .NET 8.0 API` | Передача просторово-часових кадрів гравця (120 Гц), подій перетину меж сегментів та оновлених конфігурацій (SRS-FUN-9, SRS-FUN-11). |
| Система PCG та DDA | Godot Engine | `Little-Endian Buffer / In-Process API` | Передача серіалізованого `Binary Segment Buffer` для квантованої інстанціації геометрії та масивів точок парабол для візуалізації в редакторі (SRS-FUN-7, SRS-FUN-8, SRS-FUN-13). |
| CI/CD (GitHub Actions) | Система PCG та DDA | `OS Process / CLI (Headless Mode)` | Запуск консольного раннера без графічної підсистеми з аргументами командного рядка (SRS-FUN-14, SRS-NFR-PERF-4). |
| Система PCG та DDA | Локальна ФС | `System.IO (File I/O)` | Валідація конфігурацій за JSON Schema Draft 2020-12, завантаження `Fallback Cache`, запис логів критичних збоїв, експорт агрегованих `TelemetrySnapshot` (0 PII) та SHA-256 звітів (SRS-NFR-SEC-1, SRS-NFR-SEC-2, SRS-NFR-INFR-2). |

## C4 Level 2 (Container Diagram)

```mermaid
C4Container
    title C4 Level 2: Container Diagram — Виконувані контейнери системи

    %% Верхній ряд: актори та CI
    Person(player, "Гравець", "Взаємодіє з ігровою сценою.")
    Person(developer, "Розробник", "Налаштовує профілі руху та криві складності.")
    System_Ext(ci_pipeline, "GitHub Actions CI", "Автоматизоване тестування, матрична збірка (Linux/Windows) та бенчмарки.")

    %% Другий ряд: рушій зліва (прямо під Гравцем і над Runtime Host)
    System_Ext(godot_runtime, "Godot 2D Runtime & SceneTree", "Фізичний рушій (Semi-Implicit Euler, Δt = 1/120 с) та рендеринг.")

    %% Третій ряд: межа системи з 3 контейнерами
    System_Boundary(pcg_boundary, "Система кінематичної PCG та DDA (.NET 8.0 / Godot 4.3+)") {

        Container(runtime_host, "Godot Runtime Integration Host", "C# / .NET 8.0 + GodotSharp v4.3+", "Виконуваний модуль у процесі гри. Об'єднує Integration.Godot, ядро (Core.Kinematics, Core.PCG, Core.DDA), Watchdog (≤15 мс), кеші та адаптери інфраструктури.")

        Container(editor_plugin, "Godot Editor & Visualization Plugin", "C# / Godot EditorPlugin", "Окремий процес у Godot Editor. Custom Resource інспектор для профілів, валідація (JSON Schema 2020-12) та візуалізація парабол ≤16.6 мс (SRS-FUN-12..13).")

        Container(qa_cli, "Headless Verification & Benchmark CLI", "C# / .NET 8.0 Console, NUnit", "Окремий консольний процес. Пакетна генерація (≥500 сегм./с), перевірка графів досяжності, SHA-256 детермінізму та алокацій (SRS-FUN-14..15).")
    }

    %% Четвертий ряд (внизу): файлова система під контейнерами
    SystemDb_Ext(local_fs, "Локальна файлова система", "JSON/Resource конфіги, Fallback Cache, локальні логи, агреговані звіти.")

    %% Взаємодія (зверху вниз)
    Rel(player, godot_runtime, "Керує актором<br/>«Гравець»", "OS Input (HID)")
    Rel(godot_runtime, runtime_host, "Стан гравця та<br/>події сегмента N", "P/Invoke (120 Hz)")
    Rel(runtime_host, godot_runtime, "Квантована інстанціація<br/>TileMapLayer (K ≤ 5)", "SceneTree API")

    Rel(developer, editor_plugin, "Редагує профілі<br/>та аналізує параболи", "Godot Editor UI")
    Rel(ci_pipeline, qa_cli, "Запускає верифікацію<br/>та бенчмарки", "OS Process / CLI")

    %% Взаємодія з ФС (вниз)
    Rel(runtime_host, local_fs, "Конфіги, Fallback Cache,<br/>логи та снапшоти", "Async File I/O")
    Rel(editor_plugin, local_fs, "Зчитує/зберігає<br/>.tres та .json", "File I/O")
    Rel(qa_cli, local_fs, "Валідує JSON, зчитує Seed,<br/>пише SHA-256 звіти", "File I/O")

    %% Стилізація та розведення підписів
    UpdateRelStyle(player, godot_runtime, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="10", $offsetY="-15")
    UpdateRelStyle(godot_runtime, runtime_host, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="-130", $offsetY="-35")
    UpdateRelStyle(runtime_host, godot_runtime, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-35")

    UpdateRelStyle(developer, editor_plugin, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-60")
    UpdateRelStyle(ci_pipeline, qa_cli, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-60")

    UpdateRelStyle(runtime_host, local_fs, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="-120", $offsetY="10")
    UpdateRelStyle(editor_plugin, local_fs, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="10", $offsetY="10")
    UpdateRelStyle(qa_cli, local_fs, $textColor="#e0e0e0", $lineColor="#888888", $offsetX="20", $offsetY="10")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

### Опис виконуваних контейнерів (Level 2)

| **Контейнер** | **Стек та середовище виконання** | **Зона відповідальності та трасування SRS** |
| --- | --- | --- |
| **Godot Runtime Integration Host** | `C# / .NET 8.0`, `GodotSharp v4.3+` (In-Process усередині клієнта гри) | Основний runtime-контейнер. Інкапсулює ізольоване математичне ядро (`Core.Kinematics`, `Core.PCG`, `Core.DDA` — 0 посилань на `GodotSharp`), шар інтеграції (`Integration.Godot`), буфери `Lookahead Cache` / `Fallback Cache`, таймер переривання `Watchdog` ($\le 15.0\text{ мс}$) та інфраструктурні адаптери (`ConfigValidator`, `Storage`, `Diagnostics`). Забезпечує `Zero-Allocation` у ядрі та квантовану інстанціацію (SRS-FUN-1..11, SRS-NFR-PERF-1..3, SRS-NFR-INFR-2..3). |
| **Godot Editor & Visualization Plugin** | `C# / Godot EditorPlugin` (окремий процес `Godot Editor`) | Контейнер середовища розробки. Реалізує інспектор `Custom Resource` для редагування `KinematicProfile` і `DifficultyCurve`, виконує попередню валідацію конфігурацій за `JSON Schema Draft 2020-12` та викликає `Core.Kinematics` для рендерингу зон досяжності в реальному часі із затримкою $\le 16.6\text{ мс}$ (SRS-FUN-12, SRS-FUN-13, SRS-NFR-DC-2). |
| **Headless Verification & Benchmark CLI** | `C# / .NET 8.0 Console`, `NUnit`, `BenchmarkDotNet` (автономний процес ОС) | Автономний консольний контейнер без графічної підсистеми. Виконує пакетну генерацію ($\ge 500\text{ сегм./с}$ на 4 vCPU), валідацію зв'язності графів `ReachabilityGraph`, перевірку побітового збігу SHA-256 хешів між ОС та профілювання алокацій пам'яті в CI (SRS-FUN-14, SRS-FUN-15, SRS-NFR-PERF-4, SRS-NFR-INFR-1). |

### Протоколи та канали взаємодії (Level 2)

| **Джерело** | **Призначення** | **Протокол / Механізм** | **Характеристика потоку даних та обмеження** |
| --- | --- | --- | --- |
| Гравець | Godot 2D Runtime | `OS Input Events (HID)` | Апаратні події вводу для керування фізичним тілом гравця. |
| Godot 2D Runtime | Runtime Integration Host | `GodotSharp P/Invoke (120 Hz)` | Передача вектора стану актора в колбеку `_PhysicsProcess` та сигналів перетину межі сегмента $N$ (бюджет алокацій: `0 B/frame` у `Core.DDA`). |
| Runtime Integration Host | Godot 2D Runtime | `GodotSharp SceneTree API (Main Thread)` | Квантована інстанціація вузлів `TileMapLayer` та `CollisionPolygon2D` на основі `Binary Segment Buffer` ($\le 1.2\text{ мс/кадр}$, $K \le 5$ кадрів). |
| Розробник | Editor & Visualization Plugin | `Godot Editor UI` | Інтерактивне редагування полів `Custom Resource` та аналіз візуалізованих парабол. |
| GitHub Actions CI | Headless Verification CLI | `OS Process / CLI Args` | Запуск консольного виконуваного файлу з параметрами вибірки, Seed та режиму тестування; повернення коду виходу (`Exit Code 0` при успіху). |
| Runtime Integration Host | Локальна ФС | `System.IO (Async File I/O)` | Зчитування та валідація конфігів (`Schema 2020-12`), перевірка цілісності `Fallback Cache` (`CRC32`/`SHA-256`), неблокуючий запис логів помилок та експорт знеособленого `TelemetrySnapshot`. |
| Editor & Visualization Plugin | Локальна ФС | `System.IO (File I/O)` | Зчитування, валідація (`MaxDepth ≤ 16`) та збереження конфігурацій у форматах `.tres` та `.json`. |
| Headless Verification CLI | Локальна ФС | `System.IO (File I/O)` | Валідація вхідних JSON-конфігурацій, зчитування контрольних Seed-наборів та збереження звітів верифікації з SHA-256 хешами. |

# 2.2 Компонентне моделювання критичного сервісу (C4 Model: Component)

## C4 Level 3 (Component Diagram)

```mermaid
flowchart TB
    %% Стилізація під нотацію C4
    classDef ext fill:#6c757d,stroke:#495057,color:#ffffff,stroke-width:2px
    classDef comp fill:#438dd5,stroke:#2e6295,color:#ffffff,stroke-width:1.5px
    classDef core fill:#2b6cb0,stroke:#1a4373,color:#ffffff,stroke-width:1.5px

    %% Зовнішні сутності
    godot_runtime["<b>Godot 2D Runtime</b><br/><i>[External System: C++ / GodotSharp 4.3+]</i><br/>Цикл _PhysicsProcess (120 Гц), TileMapLayer"]:::ext
    local_fs[("<b>Локальна ФС</b><br/><i>[External Storage: user://, res://]</i><br/>JSON-конфіги, Fallback Cache, логи")]:::ext

    %% Контейнер
    subgraph runtime_host ["Godot Runtime Integration Host [Container: C# / .NET 8.0]"]
        direction TB

        %% ШАР 1
        subgraph layer_integration ["Layer 1: Integration.Godot (Adapters & Fault Boundary)"]
            direction LR
            fault_bridge["<b>Godot Bridge & Fault Boundary</b><br/><i>[C# / Node]</i><br/>Вхід 120 Гц, фільтр NaN/Inf,<br/>перехоплення винятків"]:::comp
            quantized_instantiator["<b>Quantized Scene Instantiator</b><br/><i>[C# / TileMapLayer]</i><br/>Квантована побудова (K ≤ 5 кадрів,<br/>≤ 1.2 мс/кадр)"]:::comp
        end

        %% ШАР 2
        subgraph layer_infra ["Layer 2: Application & Infrastructure (Ports, Memory, Security)"]
            direction TB

            subgraph infra_runtime ["Оркестрація та пам'ять"]
                direction LR
                orchestrator["<b>Generation Orchestrator</b><br/><i>[C# / Task, Watchdog]</i><br/>Координація N+R (≤ 15 мс),<br/>залежність від портів (DIP)"]:::comp
                telemetry_buffer["<b>Telemetry Ring Buffer</b><br/><i>[C# / Lock-Free SPSC]</i><br/>3600 кадрів у RAM (0 B alloc),<br/>потокобезпечний зріз"]:::comp
                lookahead_cache["<b>Lookahead Cache</b><br/><i>[C# / ConcurrentQueue]</i><br/>Черга готових сегментів N+R<br/>(ArrayPool / ReadOnlyMemory)"]:::comp
                binary_codec["<b>Binary Codec & Verifier</b><br/><i>[C# / CRC32, Span]</i><br/>Серіалізація Little-Endian,<br/>перевірка Magic Bytes і CRC32"]:::comp
            end

            subgraph infra_io ["Конфігурація, резервування, метрики та I/O"]
                direction LR
                config_validator["<b>Config Schema Validator</b><br/><i>[C# / JsonSchema.Net]</i><br/>Draft 2020-12 (MaxDepth ≤ 16,<br/>g > 0) або еталонний профіль"]:::comp
                fallback_provider["<b>Fallback Template Provider</b><br/><i>[C# / Read-Only Store]</i><br/>Резервні бінарні шаблони<br/>при таймауті або збої"]:::comp
                diagnostics_logger["<b>SLA Metrics & PII-Free Logger</b><br/><i>[C# / Scrubber]</i><br/>Метрики SLA, видалення PII,<br/>формування логів"]:::comp
                sandbox_fs["<b>Sandboxed File Access</b><br/><i>[C# / Path Validator]</i><br/>Ізоляція user:// та res://,<br/>захист від Path Traversal"]:::comp
            end
        end

        %% ШАР 3
        subgraph layer_core ["Layer 3: Pure Domain Core (.NET 8.0, 0 залежностей від GodotSharp)"]
            direction LR
            core_kinematics["<b>Core.Kinematics Engine</b><br/><i>[C# / Q32.32 Fixed-Point]</i><br/>Semi-Implicit Euler (120 Гц),<br/>ReachabilityGraph, еталони"]:::core
            core_pcg["<b>Core.PCG Synthesizer</b><br/><i>[C# / Pure Logic]</i><br/>Синтез LevelGrid (100×50),<br/>перешкоди та чекпоінти"]:::core
            core_dda["<b>Core.DDA & Clamper</b><br/><i>[C# / Pure Logic]</i><br/>TrajectoryRMSE, адаптація Seed<br/>(≥ 150 мс, ≤ 5 дій/с)"]:::core
        end
    end

    %% Зовнішні зв'язки Godot
    godot_runtime -- "Стан 120 Гц (Godot API)" --> fault_bridge
    quantized_instantiator -- "Вузли (TileMapLayer)" --> godot_runtime

    %% Шар 1 -> Шар 2
    fault_bridge -- "Запис кадру (SPSC)" --> telemetry_buffer
    fault_bridge -- "Подія межі N (Async)" --> orchestrator
    fault_bridge -- "Запит N+1 (TryDequeue)" --> lookahead_cache
    fault_bridge -- "ReadOnlyMemory" --> quantized_instantiator
    fault_bridge -- "Помилки циклу" --> diagnostics_logger
    quantized_instantiator -- "Декод / CRC32" --> binary_codec

    %% Оркестратор -> Інфраструктура
    orchestrator -- "IConfigPort" --> config_validator
    orchestrator -- "Enqueue (N+R)" --> lookahead_cache
    orchestrator -- "IFallbackPort (>15 мс)" --> fallback_provider
    orchestrator -- "Метрики SLA" --> diagnostics_logger
    orchestrator -- "3. Пакування (Encode)" --> binary_codec

    %% Оркестратор -> Ядро (лінійно, без циклів)
    orchestrator -- "Адаптація Seed" --> core_dda
    orchestrator -- "1. Граф досяжності" --> core_kinematics
    orchestrator -- "2. Синтез LevelGrid" --> core_pcg

    %% Взаємодії Ядра
    core_dda -- "SPSC Snapshot" --> telemetry_buffer
    core_dda -- "Еталон RMSE" --> core_kinematics

    %% Ізольований I/O
    config_validator -- "Читає JSON" --> sandbox_fs
    fallback_provider -- "Читає шаблони" --> sandbox_fs
    diagnostics_logger -- "Пише логи" --> sandbox_fs
    sandbox_fs -- "Безпечний Async I/O" --> local_fs
```

### Layer 1: Integration.Godot (Adapters & Fault Boundary)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Godot Bridge & Fault Boundary** | C# / .NET 8.0, Godot.Node, GodotSharp 4.3+ | Єдина точка входу фізичного циклу _PhysicsProcess (120 Гц, Δt = 1/120 с). Виконує санітизацію вхідних векторів (відсіювання NaN/Infinity), перехоплює необроблені винятки C# (Fault Boundary) для захисту нативного рушія, фіксує перетин межі сегмента N та ініціює інстанціацію сегмента N + 1. | Вхід: P/Invoke / Godot API від Godot 2D Runtime. Вихід: Lock-Free запис кадру в Telemetry Ring Buffer; асинхронна подія (Async Event) у Generation Orchestrator; TryDequeue із Lookahead Cache; передача ReadOnlyMemory у Quantized Scene Instantiator; відправка подій збоїв у SLA Metrics & PII-Free Logger. |
| **Quantized Scene Instantiator** | C# / TileMapLayer, CollisionPolygon2D | Забезпечує розтягнуту в часі (квантовану) побудову ігрової геометрії без просідань FPS. Дотримується жорсткого бюджету: K ≤ 5 кадрів на сегмент, ≤ 1.2 мс/кадр. Після завершення інстанціації повертає орендований буфер пам'яті. | Вхід: ReadOnlyMemory від Godot Bridge & Fault Boundary. Вихід: синхронний виклик Binary Codec & Verifier для валідації CRC32 та декодування; виклики Godot API (SetCell, генерація полігонів) у Godot 2D Runtime. |

### Layer 2: Application & Infrastructure (Ports, Memory, Security)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Generation Orchestrator** | C# / Task, CancellationTokenSource, DIP-порти | Координує повний фоновий пайплайн синтезу сегмента N + R із жорстким таймаутом (Watchdog ≤ 15.0 мс). Реалізує лінійну оркестрацію без циклів; при перевищенні таймауту або збої ініціює деградацію на резервний шаблон. | Вхід: асинхронний сигнал межі сегмента N від Godot Bridge & Fault Boundary. Вихід: послідовні виклики через порти IConfigPort (Config Schema Validator) → Core.DDA & Clamper → Core.Kinematics Engine → Core.PCG Synthesizer → Binary Codec & Verifier → Enqueue у Lookahead Cache; при збої — IFallbackPort (Fallback Template Provider); передача таймінгів у SLA Metrics & PII-Free Logger. |
| **Telemetry Ring Buffer** | C# / Lock-Free SPSC, struct[] | Зберігає ковзне вікно останніх 3600 кадрів (30 с при 120 Гц) кінематичного стану гравця в RAM із циклічним перезаписом та нульовими алокаціями (0 B alloc/frame). Гарантує відсутність розриву даних між Main Thread і Background Thread. | Вхід: SPSC Write (120 Гц, Main Thread) від Godot Bridge & Fault Boundary. Вихід: потокобезпечний зріз (SPSC Snapshot) для Core.DDA & Clamper (Background Thread). |
| **Lookahead Cache** | C# / ConcurrentQueue, ArrayPool | Потокобезпечний буфер попередньої генерації, що утримує готові до інстанціації бінарні сегменти на відстані R попереду гравця, розв'язуючи швидкість фонового синтезу та частоту фізичного циклу. | Вхід: Enqueue серіалізованого сегмента N + R від Generation Orchestrator. Вихід: неблокуючий TryDequeue сегмента N + 1 за запитом Godot Bridge & Fault Boundary. |
| **Binary Codec & Verifier** | C# / BinaryPrimitives, Crc32, Span | Ізолює формат бінарного представлення від чистого ядра. Серіалізує LevelGrid у Little-Endian буфер із заголовком (Magic Bytes, версія, CRC32) та перевіряє цілісність і межі (Bounds Check) перед десеріалізацією. | Вхід: Encode(LevelGrid) від Generation Orchestrator; Decode & Verify(ReadOnlyMemory) від Quantized Scene Instantiator. Вихід: орендований бінарний буфер або валідована структура геометрії / виняток цілісності. |
| **Config Schema Validator** | C# / JsonSchema.Net (Draft 2020-12) | Завантажує та валідує зовнішні KinematicProfile та GenerationSeedConfig (обмеження вкладеності MaxDepth ≤ 16, фізичні інваріанти g > 0, заборона NaN). У разі невалідності повертає зашитий еталонний профіль. | Вхід: виклик через інтерфейс IConfigPort від Generation Orchestrator. Вихід: асинхронний запит на читання JSON до Sandboxed File Access; повернення незмінного (immutable) DTO профілю. |
| **Fallback Template Provider** | C# / Read-Only Store | Постачає заздалегідь верифіковані резервні бінарні шаблони сегментів зі стикованим вектором входу для безперервності ігрового процесу при таймауті генерації (> 15 мс). | Вхід: виклик через інтерфейс IFallbackPort від Generation Orchestrator. Вихід: асинхронне читання бінарних шаблонів через Sandboxed File Access; повернення готового ReadOnlyMemory. |
| **SLA Metrics & PII-Free Logger** | C# / Structured Logging, Regex Scrubber | Агрегує телеметрію продуктивності (час синтезу, бюджет кадру, частота Fallback) та системні помилки. Очищує записи від потенційного PII (шляхи ОС, імена користувачів, ідентифікатори хоста) перед збереженням. | Вхід: метрики SLA від Generation Orchestrator; події перехоплених винятків від Godot Bridge & Fault Boundary. Вихід: асинхронний запис знеособлених агрегованих логів через Sandboxed File Access. |
| **Sandboxed File Access** | C# / System.IO, Path Canonicalizer | Єдина точка доступу до файлової системи. Валідує та канонізує шляхи, обмежуючи всі операції читання/запису виключно директоріями user:// та res://, блокуючи атаки Path Traversal. | Вхід: асинхронні запити Read/Write від Config Schema Validator, Fallback Template Provider та SLA Metrics & PII-Free Logger. Вихід: ізольовані Async File I/O операції до Локальної ФС. |

### Layer 3: Pure Domain Core (.NET 8.0, 0 залежностей від GodotSharp)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Core.Kinematics Engine** | C# / .NET 8.0, Fixed-Point Int64 (Q32.32) | Детермінований фізико-математичний рушій. Виконує інтегрування методом Semi-Implicit Euler (Δt = 1/120 с), будує області досяжності (Reachability Envelopes), часові вікна та граф ReachabilityGraph із механізмом Backtracking. | Вхід: виклик BuildReachabilityGraph(Seed, Profile) у фоновому Task від Generation Orchestrator; запит еталонної траєкторії від Core.DDA & Clamper. Вихід: детермінований об'єкт ReachabilityGraph або масив еталонних точок (In-Memory). |
| **Core.PCG Synthesizer** | C# / .NET 8.0 (Pure Logic) | Синтезує двовимірну матрицю LevelGrid (100×50) на основі побудованого графа досяжності. Розміщує критичні перешкоди без перетину валідних траєкторій та розставляє чекпоінти відповідно до цільового коефіцієнта складності D. | Вхід: виклик Synthesize(ReachabilityGraph, SeedConfig) у фоновому Task від Generation Orchestrator. Вихід: чиста структура LevelGrid (In-Memory) назад у Generation Orchestrator для подальшого пакування. |
| **Core.DDA & Clamper** | C# / .NET 8.0 (Pure Logic) | Обчислює середньоквадратичне відхилення фактичної траєкторії гравця від еталонної (TrajectoryRMSE) та лічильники компенсаторних механік. Адаптує GenerationSeedConfig для сегмента N + R із жорстким обмеженням доступності (Hard-Clamping: вікно реакції ≥ 150 мс, інтенсивність ≤ 5 дій/с). | Вхід: запит адаптованого SeedConfig від Generation Orchestrator. Вихід: читання SPSC Snapshot із Telemetry Ring Buffer; запит еталонної траєкторії у Core.Kinematics Engine; повернення клампованого GenerationSeedConfig. |