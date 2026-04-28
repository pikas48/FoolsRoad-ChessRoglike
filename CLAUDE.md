# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**FoolsRoad** is a chess roguelike built in Unity. Players fight through a series of 30 escalating battles against an AI opponent (Fairy-Stockfish), purchasing and upgrading chess pieces between battles. At battles 4 and 9, the player picks a "king class" which shapes their army and unlocks synergistic pieces.

- **Company:** Rowd Entertainment
- **Unity Packages:** TextMeshPro 3.0.6, Cinemachine 2.10.3, Timeline 1.6.5, Unity Purchasing 4.9.3, Unity Ads 4.4.2

## Technology Stack

- **Engine**: Unity 2021.3.45f2
- **Language**: C#
- **Build System**: Unity Build Pipeline
- **Asset Pipeline**: Unity Asset Import Pipeline

## Engine Version Reference

@docs/engine-reference/unity/VERSION.md

## Building & Running

This is a Unity project — there are no CLI build/test commands. All development happens through the Unity Editor:

- Open the project in Unity Editor and press Play to run.
- Build via **File > Build Settings**.
- Tests run via **Window > General > Test Runner** (Unity Test Framework package is included).
- The project targets Windows x86-64 (the Fairy-Stockfish binary is `Assets/StreamingAssets/stockfish/fairy-stockfish-largeboard_x86-64.exe`).

## Dev Tools (In-Editor)

- **F2** in Play mode toggles dev mode ("sv_cheats 1") via [DevTools.cs](Assets/Scripts/DevTools.cs).
- Dev mode shows: AI toggle (enable/disable Black AI), class unlock panel.
- The [DevToolsEditor.cs](Assets/Editor/DevToolsEditor.cs) custom inspector on the `DevTools` component lets you read/write/unlock class saves directly from the Inspector without entering Play mode.
- `DLog.EditorAndDev()` is the logging utility — only prints in Editor or Development builds.

## Scene Flow

Everything runs in a single scene: **`Main x2 size.unity`**. Other scenes (`start.unity`, `st2.unity`, `GameOverScene.unity`, `VictoryScene.unity`) are leftover from early development and are not used.

## Architecture

### Core Game Loop

**[GameController.cs](Assets/Scripts/GameController.cs)** (~6500+ lines) is the central orchestrator:
- `WhiteTurn` bool controls whose turn it is.
- `IsInShopPhase` bool activates the shop between battles.
- `StartingFEN` / `MoveHistory` track board state in UCI notation.
- Spawns black pieces based on `BattleCount` using `BlackPrefabs` list.
- Calls `StockfishAI` for the AI move, then applies it.
- Manages all special king abilities (CommandKing command points, SurvKing bushes, BMKing traps/dogs/cage).

**[PieceController.cs](Assets/Scripts/PieceController.cs)** (~1500+ lines) handles individual piece behavior:
- `ValidateMovement()` checks legal moves.
- Manages special piece states: stealth (AssaP), rooted, shielded, retaliation.
- Handles promotion and move animations.

**[OpeningSequenceController.cs](Assets/Scripts/OpeningSequenceController.cs)** manages pre-battle UI:
- Fade-in, camera transitions (idle → battle cam).
- Forced class selection UI at BattleCount 4 (main king) and 9 (subclass).
- Loads the chosen class's starting piece layout onto the board.

### AI Opponent — Fairy-Stockfish

**[StockfishClient.cs](Assets/Scripts/StockfishClient.cs)** wraps the engine as a subprocess via UCI protocol:
- Executable: `Assets/StreamingAssets/stockfish/fairy-stockfish-largeboard_x86-64.exe`
- Custom piece rules loaded from `variants.ini` in the same folder.
- Automatically switches chess variant based on which king type is active:
  - `chess` → RegularKing
  - `commandking`, `jesterking`, `bmking`, `upwarking`, `warking` → respective kings
- Configurable: `Depth` (default 3), `LimitStrengthByElo` (default enabled), `Elo` (default 1600, range 1320–3190).
- Parses `variants.ini` to determine which FEN letters are valid for each variant, filtering out illegal captures.

### Save & Progress System

Three-tier persistence in `Assets/Scripts/Progress/`:

| Class | File | Purpose |
|---|---|---|
| `ProgressTracker` | in-memory singleton | Runtime access to progress; auto-unlocks JesterKing at BattleCount ≥ 20 |
| `ProgressStorage` | `progress.json` | Long-term run stats (battleCount, coins, unlockedClassMask) |
| `SaveSystem` | `savegame.json` | Current run state (board layout, shop state, achievements) |

**Class unlock system:** `UnlockedClassMask` is a bitmask (index 2 = RegularKing is unlocked by default). JesterKing (index 5) auto-unlocks at battle 20. The `DevTools` inspector can override the mask directly.

### Shop / Upgrade System

**Shop data** is defined via ScriptableObject-like serialized entries in `GameController`:
- `shopPiecePool` (`List<ShopPieceEntry>`) — pieces available to buy; filtered by `minBattleToAppear` and king type.
- `upgradePool` (`List<UpgradePieceEntry>`) — upgrade choices with `baseName`, `upgradedPrefab`, cost, reward coins.
- `forcedBattle4Pool` / `forcedBattle9Pool` — 3-choice king selection at key battles.

Weights are per-king via `perKingWeights[]`, allowing different synergies per class. Shop mode: drag pieces onto board. Upgrade mode: select an existing piece to upgrade.

### King Classes

The game has 12 king types (`RequiredKingType` enum): `Any`, `RegularKing`, `SurvKing`, `CommandKing`, `WarKing`, `SorcKing`, `NecroKing`, `ArtiKing`, `GodKing`, `DuduKing`, `BmKing`, `JesterKing`.

Each king has a base and upgraded form (e.g. `WarKing` / `UPWarKing`) with unique mechanics:
- **CommandKing**: Command Points, OrderButton (Attack/Defend commands)
- **SurvKing**: Hiding bushes (placement mode)
- **BMKing**: HdogPawn followers, Root/Kill traps, Vet healing (revive via `VetReviveRegistry`), cage mechanics

### Custom Piece Components

- **[ExtraPieces/PieceId.cs](Assets/Scripts/ExtraPieces/PieceId.cs)** — Tags pieces with a `PieceKind` enum for revival/tracking.
- **[ExtraPieces/VetReviveRegistry.cs](Assets/Scripts/ExtraPieces/VetReviveRegistry.cs)** — Singleton stack of captured piece kinds; BMKing pops from it to revive.
- **[ExtraPieces/CamoufRController.cs](Assets/Scripts/ExtraPieces/CamoufRController.cs)** — Camouflage Rook: spawns visual bush prefabs adjacent to the rook that follow it.
- **[ExtraPieces/CapturedPieceReporter.cs](Assets/Scripts/ExtraPieces/CapturedPieceReporter.cs)** — Auto-registers captures with `VetReviveRegistry` on `OnDisable`/`OnDestroy`.

### UI & Sound

- **Tooltips** in `Assets/Scripts/Tooltips/` — `TooltipController`, `TooltipUI`, `UpgradeTooltipSimple`, `ClassButtonTooltip`.
- **Sound** in `Assets/Scripts/Sound&Music/` — `GameMusicDirector`, `BattleMusicCrossfader`, `SeamlessShopLooper`, `UIClickSfx`/`UIClickSfxAutoBind`.
- **Achievements** — `AchievementManager`, `AchievementStorage`, `AchievementsOverlayPaged`.
- UI uses **TextMeshPro** throughout.

## Key File Locations

| What | Where |
|---|---|
| Main game logic | [Assets/Scripts/GameController.cs](Assets/Scripts/GameController.cs) |
| Piece movement/rules | [Assets/Scripts/PieceController.cs](Assets/Scripts/PieceController.cs) |
| AI engine wrapper | [Assets/Scripts/StockfishClient.cs](Assets/Scripts/StockfishClient.cs) |
| Pre-battle UI/flow | [Assets/Scripts/OpeningSequenceController.cs](Assets/Scripts/OpeningSequenceController.cs) |
| Save/progress | [Assets/Scripts/Progress/](Assets/Scripts/Progress/) |
| Shop data types | [Assets/Scripts/ShopHelpers/](Assets/Scripts/ShopHelpers/) |
| Custom piece logic | [Assets/Scripts/ExtraPieces/](Assets/Scripts/ExtraPieces/) |
| Dev tools | [Assets/Scripts/DevTools.cs](Assets/Scripts/DevTools.cs), [Assets/Editor/DevToolsEditor.cs](Assets/Editor/DevToolsEditor.cs) |
| Fairy-Stockfish binary | `Assets/StreamingAssets/stockfish/` |
| Piece prefabs | `Assets/Prefabs/Pıeces/` (~128 prefabs) |
