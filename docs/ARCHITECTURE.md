# Architecture

`LevelUp.Domain` contains only data models. `LevelUp.Core` contains interfaces and the weekly planning rules. `LevelUp.Infrastructure` owns persistence (JSON now, SQL Server later). `LevelUp.UI` is a WPF presentation layer with MVVM binding and no storage logic.

Rules implemented in `PlannerService`:

- A single active Monday-to-Sunday week is generated automatically.
- The weekly pattern is fixed: bike Mon/Thu; strength Tue/Fri/Sat; light recovery Wed; recovery Sun.
- Strength and bike tasks are never moved to another day. Completing them controls future progression.
- Programming topic tasks explicitly stay on the current topic until completed.
- A 45-minute daily reserve block is marked separately for missed study work.
