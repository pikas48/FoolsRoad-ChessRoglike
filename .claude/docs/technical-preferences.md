# Technical Preferences

<!-- Populated by /setup-engine. Updated as the user makes decisions throughout development. -->
<!-- All agents reference this file for project-specific standards and conventions. -->

## Engine & Language

- **Engine**: Unity 2021.3.45f2
- **Language**: C#
- **Rendering**: Unity Built-in Render Pipeline (no URP/HDRP — lightweight 2D game)
- **Physics**: Unity 2D Physics (Rigidbody2D / PolygonCollider2D as needed)

## Input & Platform

<!-- Written by /setup-engine. Read by /ux-design, /ux-review, /test-setup, /team-ui, and /dev-story -->
<!-- to scope interaction specs, test helpers, and implementation to the correct input methods. -->

- **Target Platforms**: PC (Windows x86-64, Steam)
- **Input Methods**: Keyboard/Mouse
- **Primary Input**: Mouse (click/drag piece interaction)
- **Gamepad Support**: None
- **Touch Support**: None
- **Platform Notes**: Chess-based drag-and-drop UI; no hover-only interactions required but no gamepad/touch input paths exist.

## Naming Conventions

- **Classes**: PascalCase (e.g., `GameController`)
- **Public fields/properties**: PascalCase (e.g., `MoveSpeed`)
- **Private fields**: _camelCase (e.g., `_moveSpeed`)
- **Methods**: PascalCase (e.g., `TakeDamage()`)
- **Files**: PascalCase matching class (e.g., `GameController.cs`)
- **Scenes/Prefabs**: PascalCase (e.g., `Main x2 size.unity`)
- **Constants**: PascalCase or UPPER_SNAKE_CASE

## Performance Budgets

- **Target Framerate**: Uncapped (lightweight 2D game — runs on any modern hardware)
- **Frame Budget**: N/A
- **Draw Calls**: N/A
- **Memory Ceiling**: N/A

## Testing

- **Framework**: NUnit via Unity Test Framework (Window > General > Test Runner)
- **Minimum Coverage**: [TO BE CONFIGURED]
- **Required Tests**: Piece movement validation (ValidateMovement), shop logic, save/load round-trips

## Forbidden Patterns

<!-- Add patterns that should never appear in this project's codebase -->
- [None configured yet — add as architectural decisions are made]

## Allowed Libraries / Addons

- TextMeshPro 3.0.6
- Cinemachine 2.10.3
- Timeline 1.6.5
- Unity Purchasing 4.9.3
- Unity Ads 4.4.2

## Architecture Decisions Log

<!-- Quick reference linking to full ADRs in docs/architecture/ -->
- [No ADRs yet — use /architecture-decision to create one]

## Engine Specialists

<!-- Written by /setup-engine when engine is configured. -->
<!-- Read by /code-review, /architecture-decision, /architecture-review, and team skills -->
<!-- to know which specialist to spawn for engine-specific validation. -->

- **Primary**: unity-specialist
- **Language/Code Specialist**: unity-specialist (C# review — primary covers it)
- **Shader Specialist**: unity-shader-specialist (Shader Graph, HLSL, URP/HDRP materials)
- **UI Specialist**: unity-ui-specialist (UI Toolkit UXML/USS, UGUI Canvas, runtime UI)
- **Additional Specialists**: unity-addressables-specialist (asset loading, memory management, content catalogs)
- **Routing Notes**: Invoke primary for architecture and general C# code review. Invoke shader specialist for rendering and visual effects. Invoke UI specialist for all interface implementation. Invoke Addressables specialist for asset management systems.

### File Extension Routing

<!-- Skills use this table to select the right specialist per file type. -->

| File Extension / Type | Specialist to Spawn |
|-----------------------|---------------------|
| Game code (.cs files) | unity-specialist |
| Shader / material files (.shader, .shadergraph, .mat) | unity-shader-specialist |
| UI / screen files (.uxml, .uss, Canvas prefabs) | unity-ui-specialist |
| Scene / prefab / level files (.unity, .prefab) | unity-specialist |
| Native extension / plugin files (.dll, native plugins) | unity-specialist |
| General architecture review | unity-specialist |
