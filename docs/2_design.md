## 2.1 Контекстне та контейнерне моделювання системи (C4 Model: Context & Container)

### C4 Level 1 (System Context)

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
    UpdateRelStyle(player, godot_engine, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="-60", $offsetY="-20")
    UpdateRelStyle(developer, godot_engine, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-30")
    UpdateRelStyle(ci_pipeline, pcg_system, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="20", $offsetY="-20")
    UpdateRelStyle(godot_engine, pcg_system, $textColor="##e0e0e0", $lineColor="#888888", $offsetY="-40")
    UpdateRelStyle(pcg_system, godot_engine, $textColor="##e0e0e0", $lineColor="#888888", $offsetY="30")
    UpdateRelStyle(pcg_system, local_fs, $textColor="##e0e0e0", $lineColor="#888888", $offsetY="-35")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

#### Опис вузлів та акторів (Level 1)

- **Гравець (Person):** Кінцевий користувач, який керує ігровим персонажем у двовимірному просторі. Взаємодіє із системою опосередковано через ігровий рушій; патерни його руху та спрацювання компенсаторних механік формують вхідну телеметрію для модуля динамічної адаптації складності (DDA).
- **Розробник / Геймдизайнер (Person):** Інженер-проєктувальник, який задає фізичні константи руху (`KinematicProfile`), налаштовує криві розподілу складності (`DifficultyCurve`) та візуально верифікує розрахункові траєкторії в редакторі (SRS-FUN-12, SRS-FUN-13).
- **CI/CD Конвеєр — GitHub Actions (External System):** Зовнішнє середовище автоматизації, яке ініціює пакетну генерацію рівнів, бенчмарки продуктивності (`BenchmarkDotNet`) та матричну перевірку побітового детермінізму (`Linux` / `Windows`) у headless-режимі (SRS-FUN-14, SRS-FUN-15, SRS-NFR-INFR-1).
- **Godot Engine v4.3+ (External System):** Хост-середовище (Runtime та Editor), що виконує 2D-фізичну симуляцію з фіксованим кроком $\Delta t = 1/120\text{ с}$, рендеринг сцени та надає графічний інтерфейс редагування ресурсів.
- **Система кінематичної PCG та DDA (Target System):** Цільова програмна підсистема, що здійснює детермінований синтез 2D-сегментів (`100 × 50` комірок) на базі арифметики з фіксованою комою `Q32.32`, гарантує досяжність шляхом побудови `ReachabilityGraph` та асинхронно адаптує складність на основі телеметрії.
- **Локальна файлова система (External Storage):** Файлове сховище ОС для зберігання конфігураційних файлів (`.json`, `.tres`), попередньо верифікованих резервних шаблонів (`Fallback Cache`), локальних логів помилок, знеособлених зрізів телеметрії (без PII) та звітів верифікації.

#### Протоколи та канали взаємодії (Level 1)

| **Джерело** | **Призначення** | **Протокол / Механізм** | **Призначення взаємодії та вимоги SRS** |
| --- | --- | --- | --- |
| Гравець | Godot Engine | `OS Input Events (HID)` | Передача сигналів керування актором «Гравець» із пристроїв вводу. |
| Розробник | Godot Engine | `Godot Editor UI / Custom Resource` | Редагування параметрів `KinematicProfile` і `DifficultyCurve` без зміни коду (SRS-FUN-12). |
| Godot Engine | Система PCG та DDA | `GodotSharp P/Invoke / .NET 8.0 API` | Передача просторово-часових кадрів гравця (120 Гц), подій перетину меж сегментів та оновлених конфігурацій (SRS-FUN-9, SRS-FUN-11). |
| Система PCG та DDA | Godot Engine | `Little-Endian Buffer / In-Process API` | Передача серіалізованого `Binary Segment Buffer` для квантованої інстанціації геометрії та масивів точок парабол для візуалізації в редакторі (SRS-FUN-7, SRS-FUN-8, SRS-FUN-13). |
| CI/CD (GitHub Actions) | Система PCG та DDA | `OS Process / CLI (Headless Mode)` | Запуск консольного раннера без графічної підсистеми з аргументами командного рядка (SRS-FUN-14, SRS-NFR-PERF-4). |
| Система PCG та DDA | Локальна ФС | `System.IO (File I/O)` | Валідація конфігурацій за JSON Schema Draft 2020-12, завантаження `Fallback Cache`, запис логів критичних збоїв, експорт агрегованих `TelemetrySnapshot` (0 PII) та SHA-256 звітів (SRS-NFR-SEC-1, SRS-NFR-SEC-2, SRS-NFR-INFR-2). |

### C4 Level 2 (Container Diagram)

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

        Container(runtime_host, "Godot Runtime Integration Host", "C## / .NET 8.0 + GodotSharp v4.3+", "Виконуваний модуль у процесі гри. Об'єднує Integration.Godot, ядро (Core.Kinematics, Core.PCG, Core.DDA), Watchdog (≤15 мс), кеші та адаптери інфраструктури.")

        Container(editor_plugin, "Godot Editor & Visualization Plugin", "C## / Godot EditorPlugin", "Окремий процес у Godot Editor. Custom Resource інспектор для профілів, валідація (JSON Schema 2020-12) та візуалізація парабол ≤16.6 мс (SRS-FUN-12..13).")

        Container(qa_cli, "Headless Verification & Benchmark CLI", "C## / .NET 8.0 Console, NUnit", "Окремий консольний процес. Пакетна генерація (≥500 сегм./с), перевірка графів досяжності, SHA-256 детермінізму та алокацій (SRS-FUN-14..15).")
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
    UpdateRelStyle(player, godot_runtime, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="10", $offsetY="-15")
    UpdateRelStyle(godot_runtime, runtime_host, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="-130", $offsetY="-35")
    UpdateRelStyle(runtime_host, godot_runtime, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-35")

    UpdateRelStyle(developer, editor_plugin, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-60")
    UpdateRelStyle(ci_pipeline, qa_cli, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="15", $offsetY="-60")

    UpdateRelStyle(runtime_host, local_fs, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="-120", $offsetY="10")
    UpdateRelStyle(editor_plugin, local_fs, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="10", $offsetY="10")
    UpdateRelStyle(qa_cli, local_fs, $textColor="##e0e0e0", $lineColor="#888888", $offsetX="20", $offsetY="10")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

#### Опис виконуваних контейнерів (Level 2)

| **Контейнер** | **Стек та середовище виконання** | **Зона відповідальності та трасування SRS** |
| --- | --- | --- |
| **Godot Runtime Integration Host** | `C## / .NET 8.0`, `GodotSharp v4.3+` (In-Process усередині клієнта гри) | Основний runtime-контейнер. Інкапсулює ізольоване математичне ядро (`Core.Kinematics`, `Core.PCG`, `Core.DDA` — 0 посилань на `GodotSharp`), шар інтеграції (`Integration.Godot`), буфери `Lookahead Cache` / `Fallback Cache`, таймер переривання `Watchdog` ($\le 15.0\text{ мс}$) та інфраструктурні адаптери (`ConfigValidator`, `Storage`, `Diagnostics`). Забезпечує `Zero-Allocation` у ядрі та квантовану інстанціацію (SRS-FUN-1..11, SRS-NFR-PERF-1..3, SRS-NFR-INFR-2..3). |
| **Godot Editor & Visualization Plugin** | `C## / Godot EditorPlugin` (окремий процес `Godot Editor`) | Контейнер середовища розробки. Реалізує інспектор `Custom Resource` для редагування `KinematicProfile` і `DifficultyCurve`, виконує попередню валідацію конфігурацій за `JSON Schema Draft 2020-12` та викликає `Core.Kinematics` для рендерингу зон досяжності в реальному часі із затримкою $\le 16.6\text{ мс}$ (SRS-FUN-12, SRS-FUN-13, SRS-NFR-DC-2). |
| **Headless Verification & Benchmark CLI** | `C## / .NET 8.0 Console`, `NUnit`, `BenchmarkDotNet` (автономний процес ОС) | Автономний консольний контейнер без графічної підсистеми. Виконує пакетну генерацію ($\ge 500\text{ сегм./с}$ на 4 vCPU), валідацію зв'язності графів `ReachabilityGraph`, перевірку побітового збігу SHA-256 хешів між ОС та профілювання алокацій пам'яті в CI (SRS-FUN-14, SRS-FUN-15, SRS-NFR-PERF-4, SRS-NFR-INFR-1). |

#### Протоколи та канали взаємодії (Level 2)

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

## 2.2 Компонентне моделювання критичного сервісу (C4 Model: Component)

### C4 Level 3 (Component Diagram)

```mermaid
flowchart TB
    %% Стилізація під нотацію C4
    classDef ext fill:##6c757d,stroke:#495057,color:#ffffff,stroke-width:2px
    classDef comp fill:##438dd5,stroke:#2e6295,color:#ffffff,stroke-width:1.5px
    classDef core fill:##2b6cb0,stroke:#1a4373,color:#ffffff,stroke-width:1.5px

    %% Зовнішні сутності
    godot_runtime["<b>Godot 2D Runtime</b><br/><i>[External System: C++ / GodotSharp 4.3+]</i><br/>Цикл _PhysicsProcess (120 Гц), TileMapLayer"]:::ext
    local_fs[("<b>Локальна ФС</b><br/><i>[External Storage: user://, res://]</i><br/>JSON-конфіги, Fallback Cache, логи")]:::ext

    %% Контейнер
    subgraph runtime_host ["Godot Runtime Integration Host [Container: C## / .NET 8.0]"]
        direction TB

        %% ШАР 1
        subgraph layer_integration ["Layer 1: Integration.Godot (Adapters & Fault Boundary)"]
            direction LR
            fault_bridge["<b>Godot Bridge & Fault Boundary</b><br/><i>[C## / Node]</i><br/>Вхід 120 Гц, фільтр NaN/Inf,<br/>перехоплення винятків"]:::comp
            quantized_instantiator["<b>Quantized Scene Instantiator</b><br/><i>[C## / TileMapLayer]</i><br/>Квантована побудова (K ≤ 5 кадрів,<br/>≤ 1.2 мс/кадр)"]:::comp
        end

        %% ШАР 2
        subgraph layer_infra ["Layer 2: Application & Infrastructure (Ports, Memory, Security)"]
            direction TB

            subgraph infra_runtime ["Оркестрація та пам'ять"]
                direction LR
                orchestrator["<b>Generation Orchestrator</b><br/><i>[C## / Task, Watchdog]</i><br/>Координація N+R (≤ 15 мс),<br/>залежність від портів (DIP)"]:::comp
                telemetry_buffer["<b>Telemetry Ring Buffer</b><br/><i>[C## / Lock-Free SPSC]</i><br/>3600 кадрів у RAM (0 B alloc),<br/>потокобезпечний зріз"]:::comp
                lookahead_cache["<b>Lookahead Cache</b><br/><i>[C## / ConcurrentQueue]</i><br/>Черга готових сегментів N+R<br/>(ArrayPool / ReadOnlyMemory)"]:::comp
                binary_codec["<b>Binary Codec & Verifier</b><br/><i>[C## / CRC32, Span]</i><br/>Серіалізація Little-Endian,<br/>перевірка Magic Bytes і CRC32"]:::comp
            end

            subgraph infra_io ["Конфігурація, резервування, метрики та I/O"]
                direction LR
                config_validator["<b>Config Schema Validator</b><br/><i>[C## / JsonSchema.Net]</i><br/>Draft 2020-12 (MaxDepth ≤ 16,<br/>g > 0) або еталонний профіль"]:::comp
                fallback_provider["<b>Fallback Template Provider</b><br/><i>[C## / Read-Only Store]</i><br/>Резервні бінарні шаблони<br/>при таймауті або збої"]:::comp
                diagnostics_logger["<b>SLA Metrics & PII-Free Logger</b><br/><i>[C## / Scrubber]</i><br/>Метрики SLA, видалення PII,<br/>формування логів"]:::comp
                sandbox_fs["<b>Sandboxed File Access</b><br/><i>[C## / Path Validator]</i><br/>Ізоляція user:// та res://,<br/>захист від Path Traversal"]:::comp
            end
        end

        %% ШАР 3
        subgraph layer_core ["Layer 3: Pure Domain Core (.NET 8.0, 0 залежностей від GodotSharp)"]
            direction LR
            core_kinematics["<b>Core.Kinematics Engine</b><br/><i>[C## / Q32.32 Fixed-Point]</i><br/>Semi-Implicit Euler (120 Гц),<br/>ReachabilityGraph, еталони"]:::core
            core_pcg["<b>Core.PCG Synthesizer</b><br/><i>[C## / Pure Logic]</i><br/>Синтез LevelGrid (100×50),<br/>перешкоди та чекпоінти"]:::core
            core_dda["<b>Core.DDA & Clamper</b><br/><i>[C## / Pure Logic]</i><br/>TrajectoryRMSE, адаптація Seed<br/>(≥ 150 мс, ≤ 5 дій/с)"]:::core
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

#### Layer 1: Integration.Godot (Adapters & Fault Boundary)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Godot Bridge & Fault Boundary** | C## / .NET 8.0, Godot.Node, GodotSharp 4.3+ | Єдина точка входу фізичного циклу _PhysicsProcess (120 Гц, Δt = 1/120 с). Виконує санітизацію вхідних векторів (відсіювання NaN/Infinity), перехоплює необроблені винятки C# (Fault Boundary) для захисту нативного рушія, фіксує перетин межі сегмента N та ініціює інстанціацію сегмента N + 1. | Вхід: P/Invoke / Godot API від Godot 2D Runtime. Вихід: Lock-Free запис кадру в Telemetry Ring Buffer; асинхронна подія (Async Event) у Generation Orchestrator; TryDequeue із Lookahead Cache; передача ReadOnlyMemory у Quantized Scene Instantiator; відправка подій збоїв у SLA Metrics & PII-Free Logger. |
| **Quantized Scene Instantiator** | C## / TileMapLayer, CollisionPolygon2D | Забезпечує розтягнуту в часі (квантовану) побудову ігрової геометрії без просідань FPS. Дотримується жорсткого бюджету: K ≤ 5 кадрів на сегмент, ≤ 1.2 мс/кадр. Після завершення інстанціації повертає орендований буфер пам'яті. | Вхід: ReadOnlyMemory від Godot Bridge & Fault Boundary. Вихід: синхронний виклик Binary Codec & Verifier для валідації CRC32 та декодування; виклики Godot API (SetCell, генерація полігонів) у Godot 2D Runtime. |

#### Layer 2: Application & Infrastructure (Ports, Memory, Security)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Generation Orchestrator** | C## / Task, CancellationTokenSource, DIP-порти | Координує повний фоновий пайплайн синтезу сегмента N + R із жорстким таймаутом (Watchdog ≤ 15.0 мс). Реалізує лінійну оркестрацію без циклів; при перевищенні таймауту або збої ініціює деградацію на резервний шаблон. | Вхід: асинхронний сигнал межі сегмента N від Godot Bridge & Fault Boundary. Вихід: послідовні виклики через порти IConfigPort (Config Schema Validator) → Core.DDA & Clamper → Core.Kinematics Engine → Core.PCG Synthesizer → Binary Codec & Verifier → Enqueue у Lookahead Cache; при збої — IFallbackPort (Fallback Template Provider); передача таймінгів у SLA Metrics & PII-Free Logger. |
| **Telemetry Ring Buffer** | C## / Lock-Free SPSC, struct[] | Зберігає ковзне вікно останніх 3600 кадрів (30 с при 120 Гц) кінематичного стану гравця в RAM із циклічним перезаписом та нульовими алокаціями (0 B alloc/frame). Гарантує відсутність розриву даних між Main Thread і Background Thread. | Вхід: SPSC Write (120 Гц, Main Thread) від Godot Bridge & Fault Boundary. Вихід: потокобезпечний зріз (SPSC Snapshot) для Core.DDA & Clamper (Background Thread). |
| **Lookahead Cache** | C## / ConcurrentQueue, ArrayPool | Потокобезпечний буфер попередньої генерації, що утримує готові до інстанціації бінарні сегменти на відстані R попереду гравця, розв'язуючи швидкість фонового синтезу та частоту фізичного циклу. | Вхід: Enqueue серіалізованого сегмента N + R від Generation Orchestrator. Вихід: неблокуючий TryDequeue сегмента N + 1 за запитом Godot Bridge & Fault Boundary. |
| **Binary Codec & Verifier** | C## / BinaryPrimitives, Crc32, Span | Ізолює формат бінарного представлення від чистого ядра. Серіалізує LevelGrid у Little-Endian буфер із заголовком (Magic Bytes, версія, CRC32) та перевіряє цілісність і межі (Bounds Check) перед десеріалізацією. | Вхід: Encode(LevelGrid) від Generation Orchestrator; Decode & Verify(ReadOnlyMemory) від Quantized Scene Instantiator. Вихід: орендований бінарний буфер або валідована структура геометрії / виняток цілісності. |
| **Config Schema Validator** | C## / JsonSchema.Net (Draft 2020-12) | Завантажує та валідує зовнішні KinematicProfile та GenerationSeedConfig (обмеження вкладеності MaxDepth ≤ 16, фізичні інваріанти g > 0, заборона NaN). У разі невалідності повертає зашитий еталонний профіль. | Вхід: виклик через інтерфейс IConfigPort від Generation Orchestrator. Вихід: асинхронний запит на читання JSON до Sandboxed File Access; повернення незмінного (immutable) DTO профілю. |
| **Fallback Template Provider** | C## / Read-Only Store | Постачає заздалегідь верифіковані резервні бінарні шаблони сегментів зі стикованим вектором входу для безперервності ігрового процесу при таймауті генерації (> 15 мс). | Вхід: виклик через інтерфейс IFallbackPort від Generation Orchestrator. Вихід: асинхронне читання бінарних шаблонів через Sandboxed File Access; повернення готового ReadOnlyMemory. |
| **SLA Metrics & PII-Free Logger** | C## / Structured Logging, Regex Scrubber | Агрегує телеметрію продуктивності (час синтезу, бюджет кадру, частота Fallback) та системні помилки. Очищує записи від потенційного PII (шляхи ОС, імена користувачів, ідентифікатори хоста) перед збереженням. | Вхід: метрики SLA від Generation Orchestrator; події перехоплених винятків від Godot Bridge & Fault Boundary. Вихід: асинхронний запис знеособлених агрегованих логів через Sandboxed File Access. |
| **Sandboxed File Access** | C## / System.IO, Path Canonicalizer | Єдина точка доступу до файлової системи. Валідує та канонізує шляхи, обмежуючи всі операції читання/запису виключно директоріями user:// та res://, блокуючи атаки Path Traversal. | Вхід: асинхронні запити Read/Write від Config Schema Validator, Fallback Template Provider та SLA Metrics & PII-Free Logger. Вихід: ізольовані Async File I/O операції до Локальної ФС. |

#### Layer 3: Pure Domain Core (.NET 8.0, 0 залежностей від GodotSharp)

| **Компонент** | **Технологічний стек** | **Роль та зона відповідальності** | **Протокол взаємодії та контракти** |
| --- | --- | --- | --- |
| **Core.Kinematics Engine** | C## / .NET 8.0, Fixed-Point Int64 (Q32.32) | Детермінований фізико-математичний рушій. Виконує інтегрування методом Semi-Implicit Euler (Δt = 1/120 с), будує області досяжності (Reachability Envelopes), часові вікна та граф ReachabilityGraph із механізмом Backtracking. | Вхід: виклик BuildReachabilityGraph(Seed, Profile) у фоновому Task від Generation Orchestrator; запит еталонної траєкторії від Core.DDA & Clamper. Вихід: детермінований об'єкт ReachabilityGraph або масив еталонних точок (In-Memory). |
| **Core.PCG Synthesizer** | C## / .NET 8.0 (Pure Logic) | Синтезує двовимірну матрицю LevelGrid (100×50) на основі побудованого графа досяжності. Розміщує критичні перешкоди без перетину валідних траєкторій та розставляє чекпоінти відповідно до цільового коефіцієнта складності D. | Вхід: виклик Synthesize(ReachabilityGraph, SeedConfig) у фоновому Task від Generation Orchestrator. Вихід: чиста структура LevelGrid (In-Memory) назад у Generation Orchestrator для подальшого пакування. |
| **Core.DDA & Clamper** | C## / .NET 8.0 (Pure Logic) | Обчислює середньоквадратичне відхилення фактичної траєкторії гравця від еталонної (TrajectoryRMSE) та лічильники компенсаторних механік. Адаптує GenerationSeedConfig для сегмента N + R із жорстким обмеженням доступності (Hard-Clamping: вікно реакції ≥ 150 мс, інтенсивність ≤ 5 дій/с). | Вхід: запит адаптованого SeedConfig від Generation Orchestrator. Вихід: читання SPSC Snapshot із Telemetry Ring Buffer; запит еталонної траєкторії у Core.Kinematics Engine; повернення клампованого GenerationSeedConfig. |

## 2.3 Документування архітектурних рішень (Architecture Decision Records)

Деталі першого екземпляру Architecture Decision Records знаходяться у файлі: [adr/0001-choice-of-technology.md](./adr/0001-choice-of-technology.md)

## 2.4 Проєктування та документування моделей даних

```mermaid
classDiagram
    direction TB

    %% ==========================================
    %% 0. ПЕРЕЛІКИ (ENUMERATIONS)
    %% ==========================================
    class EdgeType {
        <<enumeration>>
        Ballistic = 0
        RunAccel = 1
        Decel = 2
    }

    class AuditErrorCode {
        <<enumeration>>
        NONE
        CRITICAL_CACHE_CORRUPT
        EXIT_UNREACHABLE
        BIT_MISMATCH
        LATENCY_SLA_BREACH
    }

    class OsPlatform {
        <<enumeration>>
        Linux
        Windows
    }

    %% ==========================================
    %% 1. КОНФІГУРАЦІЇ (Immutable JSON Documents / Godot CustomResource)
    %% ==========================================
    class KinematicProfile {
        <<Collection / Immutable JSON>>
        +UUID profile_id [PK, HashIndex]
        +String contract_version "SemVer"
        +Int64 max_horizontal_velocity_q32 "JSON String, > 0"
        +Int64 run_accel_q32 "JSON String, > 0"
        +Int64 jump_impulse_q32 "JSON String, > 0"
        +UInt16 coyote_time_ticks "0..120"
        +Int64 gravity_q32 "JSON String, > 0"
        +Int64 static_friction_q32 "JSON String, >= 0"
        +Int64 kinetic_friction_q32 "JSON String, 0 <= k <= s"
        +UInt16 fixed_delta_hz "Domain: 60 | 120 | 240"
        +String profile_sha256 [UniqueIndex, 64 hex]
        +String created_at_utc "ISO 8601"
        +Boolean is_archived "Soft Deprecation"
    }

    class DifficultyCurve {
        <<Collection / Immutable JSON>>
        +UUID curve_id [PK, HashIndex]
        +String contract_version "SemVer"
        +CurvePoint[] control_points "Embedded, Monotonic, Len >= 2"
        +Float64 min_reaction_window_ms "Hard-Clamp >= 150.0 (ACC-1)"
        +Float64 max_actions_per_sec "Hard-Clamp <= 5.0 (ACC-1)"
        +String created_at_utc "ISO 8601"
    }

    class CurvePoint {
        <<Embedded Struct>>
        +Float64 difficulty_d "[0.0 .. 1.0]"
        +Float64 hazard_density "[0.0 .. 1.0]"
        +UInt16 checkpoint_node_interval ">= 1"
    }

    class GenerationSeedConfig {
        <<Collection / JSON Document>>
        +UInt64 seed [PK, CompositePK, JSON String]
        +String generator_version [PK, CompositePK, SemVer]
        +UUID kinematic_profile_id [FK]
        +UUID difficulty_curve_id [FK]
        +Float64 initial_difficulty_d "[0.0 .. 1.0]"
        +UInt16 lookahead_radius "R >= 1"
        +String created_at_utc "ISO 8601"
    }

    %% ==========================================
    %% 2. МАТЕМАТИЧНЕ ЯДРО ТА БІНАРНІ АРТЕФАКТИ (Little-Endian, Q32.32)
    %% ==========================================
    class ReachabilityGraph {
        <<Artifact / Content-Addressable Graph>>
        +Byte[32] graph_sha256 [PK, UniqueIndex]
        +UInt64 seed [CompositeFK]
        +String generator_version [CompositeFK]
        +UInt32 segment_index [CompositeIndex]
        +Int64 applied_difficulty_d_q32 "Q32.32"
        +Byte[32] profile_sha256 "Immutable Verification Hash"
        +UInt16 entry_node_id [LocalRef]
        +UInt16 exit_node_id [LocalRef, != entry]
        +TrajectoryNode[] nodes "Embedded (1..35)"
        +TrajectoryEdge[] edges "Embedded (1..128)"
    }

    class TrajectoryNode {
        <<Embedded Struct / Pack=1 / Q32.32>>
        +Int64 pos_x_q32
        +Int64 pos_y_q32
        +Int64 min_entry_vx_q32
        +Int64 max_entry_vx_q32 "min_vx <= max_vx"
        +Int64 min_entry_vy_q32
        +Int64 max_entry_vy_q32 "min_vy <= max_vy"
        +UInt16 node_id [LocalKey]
        +UInt8 flags "Bitmask: bit0=is_checkpoint"
    }

    class TrajectoryEdge {
        <<Embedded Struct / Pack=1>>
        +UInt32 t_start_ticks "t_start <= t_end"
        +UInt32 t_end_ticks
        +UInt16 from_node_id [LocalRef]
        +UInt16 to_node_id [LocalRef]
        +EdgeType motion_type "UInt8"
        +UInt8 allows_backtracking "Boolean"
    }

    class GeneratedSegmentArtifact {
        <<Binary Segment Buffer / Little-Endian>>
        +Byte[16] segment_uuid [PK]
        +Byte[32] graph_sha256 [FK]
        +Byte[16] fallback_template_id [FK, Nullable]
        +Byte[16] binary_header "Ver(2B), W(2B), H(2B), Flags(2B: bit0=is_fallback), MetaLen(4B), CRC32(4B)"
        +Int64 entry_vector_vx_q32
        +Int64 entry_vector_vy_q32
        +Int64 exit_vector_vx_q32 [SpatialIndex]
        +Int64 exit_vector_vy_q32 [SpatialIndex]
        +Byte[] level_grid_matrix "5000B (UInt8, v1)"
    }

    class FallbackTemplateCache {
        <<Local Storage / Static Pool>>
        +Byte[16] template_id [PK]
        +Byte[16] kinematic_profile_id [FK]
        +Int64 min_entry_vx_q32 [Spatial2DIndex]
        +Int64 max_entry_vx_q32 [Spatial2DIndex]
        +Int64 min_entry_vy_q32 [Spatial2DIndex]
        +Int64 max_entry_vy_q32 [Spatial2DIndex]
        +Int64 exit_vector_vx_q32
        +Int64 exit_vector_vy_q32
        +Byte[] preverified_binary_buffer "Header + Grid"
        +Byte[32] integrity_sha256
    }

    %% ==========================================
    %% 3. ТЕЛЕМЕТРІЯ (Zero-PII) ТА АУДИТ ВЕРИФІКАЦІЇ (NDJSON)
    %% ==========================================
    class AggregatedTelemetryReport {
        <<Export JSON / Zero-PII (SEC-1)>>
        +UUID anonymized_batch_id [PK]
        +UInt64 seed [CompositeFK, JSON String]
        +String generator_version [CompositeFK, SemVer]
        +UInt32 last_segment_index
        +UInt32 ring_buffer_window_frames "Default: 3600 (30s @ 120Hz)"
        +Float64 trajectory_rmse "Error <= 0.001"
        +UInt32 coyote_time_triggers
        +UInt32 jump_buffer_triggers
        +UInt32 corner_correction_triggers
        +UInt32 death_count
        +Float64 adjusted_difficulty_d "Post Hard-Clamping [0.0..1.0]"
        +String collected_at_utc [Index, ISO 8601]
    }

    class VerificationAuditLog {
        <<CI/CD Headless Report / NDJSON>>
        +UUID audit_run_id [PK]
        +UInt64 tested_seed [CompositeFK, JSON String]
        +String generator_version [CompositeFK, SemVer]
        +String graph_sha256 [FK, 64 hex]
        +String git_commit_sha [Index, 40 hex]
        +OsPlatform os_platform
        +Boolean is_exit_reachable "SRS-FUN-15"
        +Boolean is_cross_os_bit_identical "Linux == Windows SHA256"
        +Float64 gen_latency_p50_ms "Target <= 8.0 ms"
        +Float64 gen_latency_p99_ms "Target <= 12.0 ms"
        +UInt32 managed_alloc_bytes_per_frame "Target: 0 bytes"
        +AuditErrorCode error_code
        +String executed_at_utc [Index, ISO 8601]
    }

    %% ==========================================
    %% ЗВ'ЯЗКИ ТА КРАТНІСТЬ
    %% ==========================================
    DifficultyCurve "1" *-- "2..*" CurvePoint : embeds
    GenerationSeedConfig "0..*" --> "1" KinematicProfile : references (FK)
    GenerationSeedConfig "0..*" --> "1" DifficultyCurve : references (FK)

    ReachabilityGraph "1" *-- "1..35" TrajectoryNode : embeds
    ReachabilityGraph "1" *-- "1..128" TrajectoryEdge : embeds
    ReachabilityGraph "1..*" --> "1" GenerationSeedConfig : derived from (Composite FK)
    TrajectoryEdge --> EdgeType : uses

    GeneratedSegmentArtifact "1" --> "1" ReachabilityGraph : serialized from (SHA256)
    GeneratedSegmentArtifact "0..*" ..> "0..1" FallbackTemplateCache : fallback on timeout > 15ms
    FallbackTemplateCache "0..*" --> "1" KinematicProfile : validated for (FK)

    AggregatedTelemetryReport "0..*" --> "1" GenerationSeedConfig : adapts next segment (Composite FK)
    VerificationAuditLog "0..*" --> "1" ReachabilityGraph : validates determinism (SHA256)
    VerificationAuditLog "0..*" --> "1" GenerationSeedConfig : audits config (Composite FK)
    VerificationAuditLog --> AuditErrorCode : uses
    VerificationAuditLog --> OsPlatform : uses
```

## 2.5 Специфікація міжсервісних контрактів (API Contracts)

### IF-01 Обмін профілями кінематики та кривими складності

Інтерфейс реалізовано за патерном *Shared Data Contract* між контейнерами рівня C4 Level 2:

- **Продюсер:** `Godot Editor & Visualization Plugin (editor_plugin)` — формує, валідує за схемою JSON Schema 2020-12 та атомарно записує конфігураційні файли.
- **Транспортне середовище:** `Локальна файлова система (local_fs)` — забезпечує асинхронну передачу артефактів у форматі UTF-8 JSON.
- **Консюмери:** `Godot Runtime Integration Host (runtime_host)` (зчитує та кешує профіль у пам'яті під час ініціалізації) та `Headless Verification & Benchmark CLI (qa_cli)` (використовує профіль як еталонні вхідні параметри для регресійного тестування та бенчмаркінгу).

Текстовий файл інтерфейсу: [kinematics-profile.v1.schema.json](api/kinematics-profile.v1.schema.json)

### IF-02 **Високочастотний обмін станом та квантована побудова сцени**

Інтерфейс реалізовано як двонапрямний синхронний *In-process IPC* (120 Hz, zero-allocation) безпосередньо між двома контейнерами:

- **Напрямок `godot_runtime → runtime_host` (`IRuntimeTelemetrySink`):** контейнер `Godot 2D Runtime & SceneTree (godot_runtime)` у кожному фізичному кадрі (`_PhysicsProcess`) передає blittable-структуру `PlayerTelemetryFrame` за посиланням (`in`) до контейнера `Godot Runtime Integration Host (runtime_host)`.
- **Напрямок `runtime_host → godot_runtime` (`ISceneQuantizedBuilder`):** контейнер `Godot Runtime Integration Host (runtime_host)` заповнює попередньо алокований буфер викликача (`Span<TilePlacementCommand>`) для квантованої інстанціації чанків `TileMapLayer` у контейнері `Godot 2D Runtime & SceneTree (godot_runtime)` з дотриманням обмеження не більше 5 чанків за кадр.

Текстовий файл інтерфейсу: [ipc.cs](api/ipc.cs)

## 2.6. Моделювання логіки критичних вузлів системи

### Алгоритм 1. Координація фонового синтезу сегмента та відмовостійкість (Generation Orchestrator)

- **Вхідні дані:** індекс поточного сегмента N, радіус попередньої генерації R, вхідний вектор стану V_entry, ідентифікатор конфігурації ConfigId.
- **Вихідні дані:** орендований буфер SegmentLease у черзі LookaheadCache.

```
ПОЧАТОК Алгоритм_Координації_Синтезу(N, R, V_entry, ConfigId)
1.  TargetIndex := UInt32(N + R)
2.  StartTimeMs := GetMonotonicClockMs()
3.  WatchdogLimitMs := 15.0
4.  IsFallbackUsed := FALSE
5.  SegmentLease := NULL

6.  RawConfig := IConfigPort.LoadWithTimeout(ConfigId, 3.0)
7.  IsConfigValid := ConfigSchemaValidator.Validate(RawConfig)
8.  ЯКЩО IsConfigValid AND RawConfig != NULL
        AND RawConfig.Kinematics.GravityQ32 > 0
        AND RawConfig.Kinematics.RunAccelQ32 > 0 ТОДІ
        ActiveProfile := RawConfig.Kinematics
        ActiveCurve := RawConfig.DdaCurve
    ІНАКШЕ
        ActiveProfile := EmbeddedReferenceProfile
        ActiveCurve := EmbeddedReferenceCurve
        DiagnosticsLogger.LogWarning("CONFIG_FALLBACK_APPLIED")
    КІНЕЦЬ ЯКЩО

9.  TelemetryWindow[0..3599] := TelemetryRingBuffer.ReadSnapshotSPSC()
10. ClampedSeedConfig := CoreDDA.AdaptAndClamp(TelemetryWindow, ActiveCurve, TargetIndex)

11. ElapsedMs := GetMonotonicClockMs() - StartTimeMs
12. ЯКЩО ElapsedMs < WatchdogLimitMs ТОДІ
        GraphResult := CoreKinematics.BuildReachabilityGraph(ClampedSeedConfig, ActiveProfile, V_entry)
    ІНАКШЕ
        GraphResult.IsSuccess := FALSE
    КІНЕЦЬ ЯКЩО

13. ElapsedMs := GetMonotonicClockMs() - StartTimeMs
14. ЯКЩО GraphResult.IsSuccess AND GraphResult.ExitReachable AND ElapsedMs < WatchdogLimitMs ТОДІ
        LevelGrid[0..99][0..49] := CorePCG.SynthesizeGrid(GraphResult.Graph, ClampedSeedConfig)
        MetadataList := CorePCG.ExtractMetadata(GraphResult.Graph)
        SegmentLease := BinaryCodec.EncodeLittleEndian(LevelGrid, MetadataList, FALSE)
    ІНАКШЕ
        IsFallbackUsed := TRUE
    КІНЕЦЬ ЯКЩО

15. ElapsedMs := GetMonotonicClockMs() - StartTimeMs
16. ЯКЩО IsFallbackUsed OR ElapsedMs >= WatchdogLimitMs ТОДІ
        IsFallbackUsed := TRUE
        ЯКЩО SegmentLease != NULL ТОДІ
            SegmentLease.Dispose()
        КІНЕЦЬ ЯКЩО
        ProfileIdBytes[0..15] := UuidToBigEndianBytes(ActiveProfile.ProfileId)
        TemplatePool := IFallbackPort.GetTemplatesForProfile(ProfileIdBytes)
        M := Length(TemplatePool)
        SelectedTemplate := NULL
        i := 0
        ПОКИ i < M AND SelectedTemplate = NULL ВИКОНУВАТИ
            CondVx := V_entry.Vx >= TemplatePool[i].MinEntryVx AND V_entry.Vx <= TemplatePool[i].MaxEntryVx
            CondVy := V_entry.Vy >= TemplatePool[i].MinEntryVy AND V_entry.Vy <= TemplatePool[i].MaxEntryVy
            HashCheck := SHA256(TemplatePool[i].Buffer) = TemplatePool[i].IntegritySha256
            ЯКЩО CondVx AND CondVy AND HashCheck ТОДІ
                SelectedTemplate := TemplatePool[i]
            КІНЕЦЬ ЯКЩО
            i := i + 1
        КІНЕЦЬ ПОКИ
        ЯКЩО SelectedTemplate = NULL ТОДІ
            SelectedTemplate := EmbeddedEmergencyTemplate
        КІНЕЦЬ ЯКЩО
        SegmentLease := MemoryPool.RentAndCopy(SelectedTemplate.Buffer)
    КІНЕЦЬ ЯКЩО

17. LookaheadCache.Enqueue(TargetIndex, SegmentLease)
18. TotalLatencyMs := GetMonotonicClockMs() - StartTimeMs
19. DiagnosticsLogger.RecordSlaMetric(TargetIndex, TotalLatencyMs, IsFallbackUsed)
КІНЕЦЬ
```

#### Блок-схема (Mermaid)

```mermaid
flowchart TD
    Start(["Початок"]) --> Input[/"Ввід: N, R, V_entry, ConfigId"/]
    Input --> Init["TargetIndex := UInt32(N + R)<br/>StartTimeMs := GetMonotonicClockMs()<br/>WatchdogLimitMs := 15.0<br/>IsFallbackUsed := FALSE<br/>SegmentLease := NULL"]
    Init --> LoadCfg[["RawConfig := IConfigPort.LoadWithTimeout(ConfigId, 3.0)"]]
    LoadCfg --> ValCfg[["IsConfigValid := ConfigSchemaValidator.Validate(RawConfig)"]]
    ValCfg --> CfgCheck{"IsConfigValid AND RawConfig != NULL<br/>AND RawConfig.Kinematics.GravityQ32 > 0<br/>AND RawConfig.Kinematics.RunAccelQ32 > 0"}

    CfgCheck -- "Так" --> CfgOk["ActiveProfile := RawConfig.Kinematics<br/>ActiveCurve := RawConfig.DdaCurve"]
    CfgCheck -- "Ні" --> CfgFail["ActiveProfile := EmbeddedReferenceProfile<br/>ActiveCurve := EmbeddedReferenceCurve"]
    CfgFail --> LogWarn[["DiagnosticsLogger.LogWarning('CONFIG_FALLBACK_APPLIED')"]]

    CfgOk --> ReadTel[["TelemetryWindow := TelemetryRingBuffer.ReadSnapshotSPSC()"]]
    LogWarn --> ReadTel

    ReadTel --> DDA[["ClampedSeedConfig := CoreDDA.AdaptAndClamp(TelemetryWindow, ActiveCurve, TargetIndex)"]]
    DDA --> El1["ElapsedMs := GetMonotonicClockMs() - StartTimeMs"]
    El1 --> Wd1{"ElapsedMs < WatchdogLimitMs"}

    Wd1 -- "Так" --> BuildGraph[["GraphResult := CoreKinematics.BuildReachabilityGraph(ClampedSeedConfig, ActiveProfile, V_entry)"]]
    Wd1 -- "Ні" --> GraphFail["GraphResult.IsSuccess := FALSE"]

    BuildGraph --> El2["ElapsedMs := GetMonotonicClockMs() - StartTimeMs"]
    GraphFail --> El2

    El2 --> PcgCheck{"GraphResult.IsSuccess AND GraphResult.ExitReachable<br/>AND ElapsedMs < WatchdogLimitMs"}

    PcgCheck -- "Так" --> Synth[["LevelGrid := CorePCG.SynthesizeGrid(GraphResult.Graph, ClampedSeedConfig)"]]
    Synth --> Meta[["MetadataList := CorePCG.ExtractMetadata(GraphResult.Graph)"]]
    Meta --> Encode[["SegmentLease := BinaryCodec.EncodeLittleEndian(LevelGrid, MetadataList, FALSE)"]]

    PcgCheck -- "Ні" --> SetFb["IsFallbackUsed := TRUE"]

    Encode --> El3["ElapsedMs := GetMonotonicClockMs() - StartTimeMs"]
    SetFb --> El3

    El3 --> FbCheck{"IsFallbackUsed OR ElapsedMs >= WatchdogLimitMs"}
    FbCheck -- "Ні" --> Enqueue

    FbCheck -- "Так" --> ForceFb["IsFallbackUsed := TRUE"]
    ForceFb --> LeaseCheck{"SegmentLease != NULL"}
    LeaseCheck -- "Так" --> DisposeLease[["SegmentLease.Dispose()"]]
    LeaseCheck -- "Ні" --> ConvUuid
    DisposeLease --> ConvUuid["ProfileIdBytes := UuidToBigEndianBytes(ActiveProfile.ProfileId)"]
    ConvUuid --> GetPool[["TemplatePool := IFallbackPort.GetTemplatesForProfile(ProfileIdBytes)"]]

    GetPool --> InitLoop["M := Length(TemplatePool)<br/>SelectedTemplate := NULL<br/>i := 0"]
    InitLoop --> LoopCond{"i < M AND SelectedTemplate = NULL"}

    LoopCond -- "Так" --> EvalCond["CondVx, CondVy, HashCheck := Перевірка TemplatePool[i]"]
    EvalCond --> MatchCheck{"CondVx AND CondVy AND HashCheck"}
    MatchCheck -- "Так" --> SelectTpl["SelectedTemplate := TemplatePool[i]"]
    MatchCheck -- "Ні" --> IncI
    SelectTpl --> IncI["i := i + 1"]
    IncI --> LoopCond

    LoopCond -- "Ні" --> TplNull{"SelectedTemplate = NULL"}
    TplNull -- "Так" --> EmergTpl["SelectedTemplate := EmbeddedEmergencyTemplate"]
    TplNull -- "Ні" --> RentCopy
    EmergTpl --> RentCopy[["SegmentLease := MemoryPool.RentAndCopy(SelectedTemplate.Buffer)"]]
    RentCopy --> Enqueue

    Enqueue[["LookaheadCache.Enqueue(TargetIndex, SegmentLease)"]] --> Latency["TotalLatencyMs := GetMonotonicClockMs() - StartTimeMs"]
    Latency --> RecordSla[["DiagnosticsLogger.RecordSlaMetric(TargetIndex, TotalLatencyMs, IsFallbackUsed)"]]
    RecordSla --> Output[/"Вивід: SegmentLease (у LookaheadCache)"/]
    Output --> Stop(["Кінець"])
```

### Алгоритм 2. Побудова детермінованого графа досяжності в Q32.32 (Core.Kinematics Engine)

- **Вхідні дані:** конфігурація SeedConfig, фізичний профіль Profile (у форматі Q32.32), початковий стан S_entry.
- **Вихідні дані:** кортеж (Graph, ExitReached), де Graph містить масиви Nodes[0..34], Edges[0..127], індекс виходу ExitNodeId та хеш GraphSha256.

```
ПОЧАТОК Алгоритм_Побудови_Графа_Досяжності(SeedConfig, Profile, S_entry)
// Примітка: усі просторові межі та кінематика задані в тайлах (tiles, tiles/s, tiles/s^2) у системі Y-up.
1.  ЯКЩО Profile.FixedDeltaHz <= 0 ТОДІ
        ПОВЕРНУТИ (NULL, FALSE)
    КІНЕЦЬ ЯКЩО

2.  DtQ32 := FixedPointQ32.FromRatio(1, Profile.FixedDeltaHz)
3.  BoundMaxX := FixedPointQ32.FromInt(100)
4.  BoundMaxY := FixedPointQ32.FromInt(50)
5.  ExitThresholdX := FixedPointQ32.FromInt(95)
6.  ZeroQ32 := FixedPointQ32.FromInt(0)

7.  Nodes[0] := CreateNode(0, S_entry.PosX, S_entry.PosY, S_entry.Vx, S_entry.Vx, S_entry.Vy, S_entry.Vy)
8.  NodeCount := 1
9.  EdgeCount := 0
10. OpenQueue[0] := 0
11. QueueHead := 0
12. QueueTail := 1
13. ExitReached := FALSE
14. ExitNodeId := 0xFFFF   // UInt16.MaxValue (sentinel: вихід не знайдено)
15. PrngState := SeedConfig.Seed

16. ПОКИ QueueHead < QueueTail AND NodeCount < 35 AND EdgeCount < 128 AND NOT ExitReached ВИКОНУВАТИ
        CurrIdx := OpenQueue[QueueHead]
        QueueHead := QueueHead + 1
        CurrNode := Nodes[CurrIdx]

        ActionIdx := 0
        ПОКИ ActionIdx < 3 AND NodeCount < 35 AND EdgeCount < 128 AND NOT ExitReached ВИКОНУВАТИ
            MotionType := ActionIdx
            PosX := CurrNode.PosX
            PosY := CurrNode.PosY
            Vx := CurrNode.MinEntryVxQ32
            ЯКЩО MotionType = 0 ТОДІ
                Vy := Profile.JumpImpulseQ32
            ІНАКШЕ
                Vy := ZeroQ32
            КІНЕЦЬ ЯКЩО

            Tick := 0
            MaxTicks := 180
            ValidLanding := FALSE

            ПОКИ Tick < MaxTicks AND NOT ValidLanding ВИКОНУВАТИ
                Vy := Vy - FixedPointQ32.Mul(Profile.GravityQ32, DtQ32)
                ЯКЩО MotionType = 1 AND Vx < Profile.MaxHorizontalVelocityQ32 ТОДІ
                    Vx := Min(Profile.MaxHorizontalVelocityQ32, Vx + FixedPointQ32.Mul(Profile.RunAccelQ32, DtQ32))
                КІНЕЦЬ ЯКЩО
                ЯКЩО MotionType = 2 AND Vx > ZeroQ32 ТОДІ
                    Vx := Max(ZeroQ32, Vx - FixedPointQ32.Mul(Profile.KineticFrictionQ32, DtQ32))
                КІНЕЦЬ ЯКЩО

                PosX := PosX + FixedPointQ32.Mul(Vx, DtQ32)
                PosY := PosY + FixedPointQ32.Mul(Vy, DtQ32)
                Tick := Tick + 1

                InBounds := PosX >= ZeroQ32 AND PosX <= BoundMaxX AND PosY >= ZeroQ32 AND PosY <= BoundMaxY
                ЯКЩО NOT InBounds ТОДІ
                    Tick := MaxTicks
                ІНАКШЕ
                    IsSurface := CheckValidPlatformAnchor(PosX, PosY, PrngState)
                    ЯКЩО IsSurface AND Vy <= ZeroQ32 ТОДІ
                        ValidLanding := TRUE
                    КІНЕЦЬ ЯКЩО
                КІНЕЦЬ ЯКЩО
            КІНЕЦЬ ПОКИ

            ЯКЩО ValidLanding ТОДІ
                NewNodeIdx := UInt16(NodeCount)
                Nodes[NewNodeIdx] := CreateNode(NewNodeIdx, PosX, PosY, Vx, Vx, Vy, Vy)
                NodeCount := NodeCount + 1

                Edges[EdgeCount] := CreateEdge(CurrIdx, NewNodeIdx, 0, Tick, MotionType)
                EdgeCount := EdgeCount + 1

                OpenQueue[QueueTail] := NewNodeIdx
                QueueTail := QueueTail + 1

                ЯКЩО PosX >= ExitThresholdX ТОДІ
                    ExitReached := TRUE
                    ExitNodeId := NewNodeIdx
                КІНЕЦЬ ЯКЩО
            КІНЕЦЬ ЯКЩО

            ActionIdx := ActionIdx + 1
        КІНЕЦЬ ПОКИ
    КІНЕЦЬ ПОКИ

17. Graph.Nodes := Nodes[0..NodeCount-1]
18. Graph.Edges := Edges[0..EdgeCount-1]
19. Graph.ExitNodeId := ExitNodeId
20. Graph.GraphSha256 := ComputeCanonicalSha256(Graph)
21. ПОВЕРНУТИ (Graph, ExitReached)
КІНЕЦЬ
```

#### Блок-схема (Mermaid)

```mermaid
flowchart TD
    Start(["Початок"]) --> Input[/"Ввід: SeedConfig, Profile, S_entry (tiles, Y-up)"/]
    Input --> CheckHz{"Profile.FixedDeltaHz <= 0"}
    CheckHz -- "Так" --> RetNull[/"Вивід: (NULL, FALSE)"/]
    RetNull --> StopEarly(["Кінець"])

    CheckHz -- "Ні" --> Init["DtQ32 := FromRatio(1, FixedDeltaHz)<br/>BoundMaxX := 100, BoundMaxY := 50 (tiles, Y-up)<br/>ExitThresholdX := 95, ZeroQ32 := 0<br/>Nodes[0] := CreateNode(0, PosX, PosY, Vx, Vx, Vy, Vy)<br/>NodeCount := 1, EdgeCount := 0<br/>OpenQueue[0] := 0, QueueHead := 0, QueueTail := 1<br/>ExitReached := FALSE, ExitNodeId := 0xFFFF<br/>PrngState := SeedConfig.Seed"]

    Init --> BfsLoop{"QueueHead < QueueTail<br/>AND NodeCount < 35<br/>AND EdgeCount < 128<br/>AND NOT ExitReached"}

    BfsLoop -- "Так" --> PopNode["CurrIdx := OpenQueue[QueueHead]<br/>QueueHead := QueueHead + 1<br/>CurrNode := Nodes[CurrIdx]<br/>ActionIdx := 0"]

    PopNode --> ActLoop{"ActionIdx < 3<br/>AND NodeCount < 35<br/>AND EdgeCount < 128<br/>AND NOT ExitReached"}

    ActLoop -- "Ні" --> BfsLoop
    ActLoop -- "Так" --> InitState["MotionType := ActionIdx<br/>PosX := CurrNode.PosX<br/>PosY := CurrNode.PosY<br/>Vx := CurrNode.MinEntryVxQ32"]

    InitState --> JumpCheck{"MotionType = 0"}
    JumpCheck -- "Так" --> SetJump["Vy := Profile.JumpImpulseQ32"]
    JumpCheck -- "Ні" --> SetZeroVy["Vy := ZeroQ32"]

    SetJump --> InitSim["Tick := 0<br/>MaxTicks := 180<br/>ValidLanding := FALSE"]
    SetZeroVy --> InitSim

    InitSim --> SimLoop{"Tick < MaxTicks<br/>AND NOT ValidLanding"}

    SimLoop -- "Так" --> StepPhys["Інтегрування Vy (гравітація)<br/>Клампінг Vx (RunAccelQ32 / тертя)<br/>Оновлення PosX, PosY<br/>Tick := Tick + 1"]
    StepPhys --> BoundsCheck{"PosX in [0..100] AND<br/>PosY in [0..50]"}
    BoundsCheck -- "Ні" --> ForceEndSim["Tick := MaxTicks"]
    ForceEndSim --> SimLoop

    BoundsCheck -- "Так" --> CheckAnchor[["IsSurface := CheckValidPlatformAnchor(PosX, PosY, PrngState)"]]
    CheckAnchor --> LandCheck{"IsSurface AND Vy <= ZeroQ32"}
    LandCheck -- "Так" --> SetLand["ValidLanding := TRUE"]
    LandCheck -- "Ні" --> SimLoop
    SetLand --> SimLoop

    SimLoop -- "Ні" --> ValidCheck{"ValidLanding"}
    ValidCheck -- "Так" --> AddGraph["NewNodeIdx := UInt16(NodeCount)<br/>Nodes[NewNodeIdx] := CreateNode(NewNodeIdx, PosX, PosY, Vx, Vx, Vy, Vy)<br/>NodeCount := NodeCount + 1<br/>Edges[EdgeCount] := CreateEdge(CurrIdx, NewNodeIdx, 0, Tick, MotionType)<br/>EdgeCount := EdgeCount + 1<br/>OpenQueue[QueueTail] := NewNodeIdx<br/>QueueTail := QueueTail + 1"]

    AddGraph --> ExitCheck{"PosX >= ExitThresholdX"}
    ExitCheck -- "Так" --> SetExit["ExitReached := TRUE<br/>ExitNodeId := NewNodeIdx"]
    ExitCheck -- "Ні" --> IncAct
    SetExit --> IncAct
    ValidCheck -- "Ні" --> IncAct["ActionIdx := ActionIdx + 1"]
    IncAct --> ActLoop

    BfsLoop -- "Ні" --> BuildOut["Graph.Nodes := Nodes[0..NodeCount-1]<br/>Graph.Edges := Edges[0..EdgeCount-1]<br/>Graph.ExitNodeId := ExitNodeId"]
    BuildOut --> CalcHash[["Graph.GraphSha256 := ComputeCanonicalSha256(Graph)"]]
    CalcHash --> Output[/"Вивід: (Graph, ExitReached)"/]
    Output --> Stop(["Кінець"])
```

### Алгоритм 3. Десеріалізація Binary Segment Buffer та квантована інстанціація (Quantized Scene Instantiator)

- **Вхідні дані:** орендований буфер SegmentLease, поточний індекс клітинки-курсора StartCellIdx (0 <= StartCellIdx < 5000), цільовий буфер команд BatchBuffer[0..999].
- **Вихідні дані:** кортеж (BatchApplyStatus, CommandsWritten, NextCellIdx).

```
ПОЧАТОК Алгоритм_Квантованої_Інстанціації(SegmentLease, StartCellIdx, BatchBuffer)
1.  ЯКЩО SegmentLease = NULL OR StartCellIdx < 0 OR StartCellIdx >= 5000 ТОДІ
        ПОВЕРНУТИ (BatchApplyStatus.InvalidArgument, 0, StartCellIdx)
    КІНЕЦЬ ЯКЩО

2.  FrameStartMs := GetMonotonicClockMs()
3.  MaxFrameBudgetMs := 1.2
4.  CommandsWritten := 0
5.  MaxCommands := Length(BatchBuffer)
6.  TotalLen := SegmentLease.Memory.Length
7.  RawSpan[0..TotalLen-1] := SegmentLease.Memory.Span

8.  ЯКЩО TotalLen < 5016 ТОДІ
        SegmentLease.Dispose()
        ПОВЕРНУТИ (BatchApplyStatus.BufferTooSmall, 0, StartCellIdx)
    КІНЕЦЬ ЯКЩО

9.  Flags := BinaryPrimitives.ReadUInt16LittleEndian(RawSpan[6..7])
10. IsFallback := (Flags AND 1) != 0

11. ЯКЩО StartCellIdx = 0 ТОДІ
        ProtoVer := BinaryPrimitives.ReadUInt16LittleEndian(RawSpan[0..1])
        GridW := BinaryPrimitives.ReadUInt16LittleEndian(RawSpan[2..3])
        GridH := BinaryPrimitives.ReadUInt16LittleEndian(RawSpan[4..5])
        MetaLen := BinaryPrimitives.ReadUInt32LittleEndian(RawSpan[8..11])
        ExpectedCrc := BinaryPrimitives.ReadUInt32LittleEndian(RawSpan[12..15])

        HeaderValid := ProtoVer = 1 AND GridW = 100 AND GridH = 50
        ЯКЩО NOT HeaderValid ТОДІ
            SegmentLease.Dispose()
            DiagnosticsLogger.LogError("BINARY_HEADER_FAIL")
            ПОВЕРНУТИ (BatchApplyStatus.InvalidSegmentHeader, 0, 0)
        КІНЕЦЬ ЯКЩО

        ActualLen := 16 + (GridW * GridH) + MetaLen
        ActualCrc := Crc32.Compute(RawSpan[16..TotalLen-1])
        ЯКЩО TotalLen != ActualLen OR ActualCrc != ExpectedCrc ТОДІ
            SegmentLease.Dispose()
            DiagnosticsLogger.LogError("BINARY_CRC_OR_BOUNDS_FAIL")
            ПОВЕРНУТИ (BatchApplyStatus.InvalidSegmentCrc, 0, 0)
        КІНЕЦЬ ЯКЩО
    КІНЕЦЬ ЯКЩО

12. CellsPerChunk := 1000
13. EndCellIdx := Min(StartCellIdx + CellsPerChunk, 5000)
14. GridOffset := 16
15. i := StartCellIdx

16. ПОКИ i < EndCellIdx AND CommandsWritten < MaxCommands AND (GetMonotonicClockMs() - FrameStartMs) < MaxFrameBudgetMs ВИКОНУВАТИ
        CellValue := RawSpan[GridOffset + i]
        ЯКЩО CellValue != 0 ТОДІ
            CellX := i MOD 100
            CellY := i DIV 100
            GodotY := 49 - CellY   // Трансформація Y-up (ядро) -> Y-down (Godot TileMapLayer)
            BatchBuffer[CommandsWritten] := CreateTileCommand(CellX, GodotY, CellValue)
            CommandsWritten := CommandsWritten + 1
        КІНЕЦЬ ЯКЩО
        i := i + 1
    КІНЕЦЬ ПОКИ

17. ЯКЩО i >= 5000 ТОДІ
        SegmentLease.Dispose()
        ЯКЩО IsFallback ТОДІ
            ПОВЕРНУТИ (BatchApplyStatus.WatchdogFallbackActive, CommandsWritten, i)
        ІНАКШЕ
            ПОВЕРНУТИ (BatchApplyStatus.SegmentCompleted, CommandsWritten, i)
        КІНЕЦЬ ЯКЩО
    ІНАКШЕ
        ПОВЕРНУТИ (BatchApplyStatus.Ok, CommandsWritten, i)
    КІНЕЦЬ ЯКЩО
КІНЕЦЬ
```

#### Блок-схема (Mermaid)

```mermaid
flowchart TD
    Start(["Початок"]) --> Input[/"Ввід: SegmentLease, StartCellIdx, BatchBuffer"/]
    Input --> ArgCheck{"SegmentLease = NULL<br/>OR StartCellIdx < 0<br/>OR StartCellIdx >= 5000"}

    ArgCheck -- "Так" --> RetArg[/"Вивід: (InvalidArgument, 0, StartCellIdx)"/]
    RetArg --> Stop1(["Кінець"])

    ArgCheck -- "Ні" --> Init["FrameStartMs := GetMonotonicClockMs()<br/>MaxFrameBudgetMs := 1.2<br/>CommandsWritten := 0<br/>MaxCommands := Length(BatchBuffer)<br/>TotalLen := SegmentLease.Memory.Length<br/>RawSpan := SegmentLease.Memory.Span"]

    Init --> LenCheck{"TotalLen < 5016"}
    LenCheck -- "Так" --> DispSmall[["SegmentLease.Dispose()"]]
    DispSmall --> RetSmall[/"Вивід: (BufferTooSmall, 0, StartCellIdx)"/]
    RetSmall --> Stop2(["Кінець"])

    LenCheck -- "Ні" --> ReadFlags["Flags := ReadUInt16LE(RawSpan[6..7])<br/>IsFallback := (Flags AND 1) != 0"]
    ReadFlags --> FirstStep{"StartCellIdx = 0"}
    FirstStep -- "Ні" --> SetupLoop

    FirstStep -- "Так" --> ReadHdr["Читання заголовка (Little-Endian):<br/>ProtoVer, GridW, GridH, MetaLen, ExpectedCrc"]
    ReadHdr --> HdrCheck{"ProtoVer = 1 AND<br/>GridW = 100 AND GridH = 50"}

    HdrCheck -- "Ні" --> DispHdr[["SegmentLease.Dispose()<br/>LogError('BINARY_HEADER_FAIL')"]]
    DispHdr --> RetHdr[/"Вивід: (InvalidSegmentHeader, 0, 0)"/]
    RetHdr --> Stop3(["Кінець"])

    HdrCheck -- "Так" --> CalcCrc[["ActualLen := 16 + (GridW * GridH) + MetaLen<br/>ActualCrc := Crc32.Compute(RawSpan[16..TotalLen-1])"]]
    CalcCrc --> CrcCheck{"TotalLen != ActualLen<br/>OR ActualCrc != ExpectedCrc"}

    CrcCheck -- "Ні" --> SetupLoop["CellsPerChunk := 1000<br/>EndCellIdx := Min(StartCellIdx + CellsPerChunk, 5000)<br/>GridOffset := 16<br/>i := StartCellIdx"]

    CrcCheck -- "Так" --> DispCrc[["SegmentLease.Dispose()<br/>LogError('BINARY_CRC_OR_BOUNDS_FAIL')"]]
    DispCrc --> RetCrc[/"Вивід: (InvalidSegmentCrc, 0, 0)"/]
    RetCrc --> Stop4(["Кінець"])

    SetupLoop --> LoopCond{"i < EndCellIdx<br/>AND CommandsWritten < MaxCommands<br/>AND (GetMonotonicClockMs() - FrameStartMs) < MaxFrameBudgetMs"}

    LoopCond -- "Так" --> ReadCell["CellValue := RawSpan[GridOffset + i]"]
    ReadCell --> CellCheck{"CellValue != 0"}
    CellCheck -- "Так" --> WriteCmd["CellX := i MOD 100<br/>CellY := i DIV 100<br/>GodotY := 49 - CellY<br/>BatchBuffer[CommandsWritten] := CreateTileCommand(CellX, GodotY, CellValue)<br/>CommandsWritten := CommandsWritten + 1"]
    CellCheck -- "Ні" --> IncI
    WriteCmd --> IncI["i := i + 1"]
    IncI --> LoopCond

    LoopCond -- "Ні" --> DoneCheck{"i >= 5000"}
    DoneCheck -- "Так" --> DispDone[["SegmentLease.Dispose()"]]
    DispDone --> FbDoneCheck{"IsFallback"}
    FbDoneCheck -- "Так" --> RetFb[/"Вивід: (WatchdogFallbackActive, CommandsWritten, i)"/]
    FbDoneCheck -- "Ні" --> RetDone[/"Вивід: (SegmentCompleted, CommandsWritten, i)"/]
    RetFb --> Stop5(["Кінець"])
    RetDone --> Stop5

    DoneCheck -- "Ні" --> RetOk[/"Вивід: (Ok, CommandsWritten, i)"/]
    RetOk --> Stop6(["Кінець"])
```

## 2.7 Інтеграційний аудит та верифікація цілісності доменів

Перед переходом до етапу програмної реалізації проведено наскрізний інтеграційний аудит проєктних артефактів нижнього рівня: моделі даних (підрозділ 2.4), специфікації міжсервісних контрактів `IF-01` та `IF-02` (підрозділ 2.5) і логіки критичних алгоритмів (підрозділ 2.6). Метою аудиту є виявлення та усунення розбіжностей у типах даних, одиницях виміру, бінарних макетах пам'яті та інваріантах предметної області, які могли б спричинити дефекти інтеграції або порушення кросплатформного детермінізму (`SRS-NFR-INFR-1`).

### 2.7.1 Верифікація узгодженості контрактів та моделей даних (API-to-Data)

У межах перевірки відповідності між зовнішніми контрактами (`JSON Schema Draft 2020-12`, C# IPC) та сутностями ERD-діаграми верифіковано та узгоджено такі інтеграційні вузли:

| **Область перевірки** | **Артефакти** | **Результат верифікації та прийняті заходи** |
| --- | --- | --- |
| **Детермінізм фізичних параметрів** | `IF-01` ↔ `KinematicProfile` | Усі кінематичні величини (`gravity_q32`, `max_horizontal_velocity_q32`, `run_accel_q32`, `jump_impulse_q32`, коефіцієнти тертя) представлено в JSON як рядки `Int64` у форматі `Q32.32`, що виключає розбіжності округлення IEEE-754 між Linux і Windows. |
| **Структура кривої складності** | `IF-01 (dda_curve)` ↔ `DifficultyCurve` | Узгоджено вкладений масив `control_points` (`Len ≥ 2`) та жорсткі обмеження доступності ACC-1 (`min_reaction_window_ms ≥ 150.0`, `max_actions_per_sec ≤ 5.0`). |
| **Повнота профілю та домен частоти** | `IF-01 (kinematics)` ↔ `KinematicProfile` | Додано атрибути `run_accel_q32` та `coyote_time_ticks` (`0..120`); домен `fixed_delta_hz` синхронізовано як `{60, 120, 240}` Гц. |
| **Повнота Zero-Alloc телеметрії** | `IF-02 (PlayerStateFlags)` ↔ `AggregatedTelemetryReport` | Бітову маску `PlayerStateFlags` розширено до `ushort` (додано `Death`, `CoyoteTrigger`, `JumpBufferTrigger`, `CornerCorrection`), що забезпечує пряму агрегацію всіх лічильників звіту зі збереженням 32-байтного вирівнювання `PlayerTelemetryFrame`. |
| **Типізація індексів сегментів** | `IF-02` ↔ `ReachabilityGraph` | Ідентифікатори `CurrentSegmentId` та `segmentId` приведено до беззнакового типу `uint` відповідно до `UInt32` у схемі даних. |

### 2.7.2 Верифікація узгодженості алгоритмічної логіки та доменних артефактів (Logic-to-API/Data)

Наскрізна перевірка трьох критичних алгоритмів підтвердила повну відповідність імен сутностей, типів даних і граничних умов:

- **Алгоритм 1 (`Generation Orchestrator`):** валідація конфігурації звертається безпосередньо до вкладених секцій `RawConfig.Kinematics` і `RawConfig.DdaCurve` із перевіркою фізичних інваріантів (`GravityQ32 > 0`, `RunAccelQ32 > 0`); перед пошуком резервних шаблонів у `FallbackTemplateCache` виконується явне перетворення `ActiveProfile.ProfileId` (`UUID`) у 16-байтний масив формату RFC 4122 Big-Endian (`UuidToBigEndianBytes`).
- **Алгоритм 2 (`Core.Kinematics Engine`):** зафіксовано єдину тайлову систему координат (`100 × 50` тайлів, вісь **Y-up**), узгоджену з `KinematicProfile`; для `ReachabilityGraph.exit_node_id` (`UInt16`) використано коректне sentinel-значення `0xFFFF` замість знакового `-1`; створення вузлів `TrajectoryNode` узгоджено з інтервальним зберіганням вхідних швидкостей (`min_entry_vx_q32 .. max_entry_vy_q32`).
- **Алгоритм 3 (`Quantized Scene Instantiator`):** усі статуси повернення (`InvalidArgument`, `InvalidSegmentHeader`, `InvalidSegmentCrc`, `WatchdogFallbackActive`, `SegmentCompleted`, `Ok`, `BufferTooSmall`) синхронізовано з переліком `BatchApplyStatus`; реалізовано зчитування біта `is_fallback` із заголовка (`RawSpan[6..7]`) та явну трансформацію осі Y у систему координат Godot 2D (`GodotY = 49 - CellY`) на межі адаптера `Integration.Godot`.

### 2.7.3 Чек-ліст готовності специфікацій до реалізації (Production Readiness)

| **Критерій аудиту** | **Статус** | **Підстава верифікації та трасування SRS** |
| --- | --- | --- |
| **Ізоморфність моделей даних і контрактів** | ✅ PASS | 100% відповідність полів, обмежень і типів між ERD, `IF-01` та `IF-02`. |
| **Кросплатформний детермінізм** | ✅ PASS | Арифметика `Q32.32`, Little-Endian буфер, SHA-256 графа (`SRS-NFR-INFR-1`). |
| **Бюджет продуктивності та пам'яті** | ✅ PASS | Watchdog `≤ 15.0 мс`, квантування `≤ 1.2 мс/кадр` (`K ≤ 5`), `0 B/frame` у ядрі (`SRS-NFR-PERF-1..3`). |
| **Узгодженість координатних систем** | ✅ PASS | Тайлова система `Y-up` у ядрі з ізольованою інверсією в `Y-down` на рівні `Integration.Godot`. |
| **Ізоляція ядра та безпека I/O** | ✅ PASS | 0 залежностей від `GodotSharp` у `Core.*`, Zero-PII телеметрія (`SRS-NFR-SEC-1`, `SRS-NFR-INFR-3`). |
| **Відмовостійкість і цілісність буферів** | ✅ PASS | Валідація `CRC32` і меж буфера, деградація на `FallbackTemplateCache` (`SRS-NFR-INFR-2`). |

За результатами інтеграційного аудиту критичних блокерів (Showstoppers) не виявлено. Специфікації моделі даних, міжсервісних інтерфейсів та алгоритмів є повністю узгодженими та готовими до передачі на етап програмної реалізації та тестування.