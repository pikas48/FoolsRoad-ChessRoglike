# Adoption Plan

> **Generated**: 2026-04-09
> **Project phase**: Production (auto-detected — 64 C# source files, shipped Steam game)
> **Engine**: Unity 2021.3.45f2
> **Template version**: v1.0+

Work through these steps in order. Check off each item as you complete it.
Re-run `/adopt` anytime to check remaining gaps.

---

## Step 1: Fix High-Priority Gaps

No BLOCKING gaps found. Start here with HIGH-priority items.

### 1a. Add Acceptance Criteria to game-concept.md

**Problem**: `design/gdd/game-concept.md` is missing a `## Acceptance Criteria` section.
`/create-stories` reads this section to generate story acceptance criteria. Without it,
story generation will skip or fail for this GDD.

**Fix**: Run `/design-system retrofit design/gdd/game-concept.md`
Or add manually:
```markdown
## Acceptance Criteria
- [ ] A full run of 30 battles can be completed without crashes or soft-locks
- [ ] King class selection appears correctly at Battle 5 and Battle 10
- [ ] Acts 1–4 each present a boss modifier on chapter 5
- [ ] JesterKing unlocks automatically when BattleCount reaches 20
```
**Time**: 5 min
- [ ] `## Acceptance Criteria` added to game-concept.md

---

### 1b. Add Acceptance Criteria to shop-economy.md

**Problem**: `design/gdd/shop-economy.md` is missing `## Acceptance Criteria`.

**Fix**: Run `/design-system retrofit design/gdd/shop-economy.md`
Or add manually:
```markdown
## Acceptance Criteria
- [ ] Store pieces appear at correct prices (Pawn=1, Knight/Bishop=3, Rook=5, Queen=9)
- [ ] Upgrade costs match the tier table (Pawn=1, Knight/Bishop=2, Rook=3, Queen=4)
- [ ] Reroll costs 1 coin in both Store and Upgrade modes
- [ ] JesterKing battle win reward is exactly 2× the base reward
- [ ] Shop slot contents survive a save/quit/continue cycle unchanged
- [ ] Forced king selection replaces shop at Battle 5 and Battle 10 (except JesterKing)
```
**Time**: 5 min
- [ ] `## Acceptance Criteria` added to shop-economy.md

---

### 1c. Add Acceptance Criteria to king-classes.md

**Problem**: `design/gdd/king-classes.md` is missing `## Acceptance Criteria`.

**Fix**: Run `/design-system retrofit design/gdd/king-classes.md`
Or add manually:
```markdown
## Acceptance Criteria
- [ ] WarKing can move to any knight-reachable square in addition to normal king moves
- [ ] UPWarKing can additionally move to any rook+knight (Chancellor) square
- [ ] CommandKing attack order places a friendly pawn onto an enemy-occupied square adjacent to the king
- [ ] CommandKing defend order places a friendly pawn onto an empty square adjacent to the king
- [ ] Both CommandKing orders are blocked if the selected pawn's departure would leave any king in check
- [ ] SurvKing bushes are placed during battle and removed/refilled at each shop
- [ ] BMKing Kill Trap only appears as an option when HunterBUP is on the board
- [ ] JesterKing bypasses all king-type piece filters in the store and upgrade pool
- [ ] JesterKing skips the forced king selection event at Battle 5 and Battle 10
```
**Time**: 5 min
- [ ] `## Acceptance Criteria` added to king-classes.md

---

### 1d. Add Acceptance Criteria to progression-system.md

**Problem**: `design/gdd/progression-system.md` is missing `## Acceptance Criteria`.

**Fix**: Run `/design-system retrofit design/gdd/progression-system.md`
Or add manually:
```markdown
## Acceptance Criteria
- [ ] BattleCount increments correctly after each battle win
- [ ] progress.json persists across game sessions and launches
- [ ] UnlockedClassMask bit 5 is set automatically when BattleCount reaches 20
- [ ] savegame.json is only written during shop phase, never during battle
- [ ] Loading a save restores board layout, shop slots, and coin balance exactly
- [ ] All 17 achievement triggers fire at the correct conditions (see achievement table)
```
**Time**: 5 min
- [ ] `## Acceptance Criteria` added to progression-system.md

---

### 1e. Bootstrap the TR Registry

**Problem**: `docs/architecture/tr-registry.yaml` does not exist. This file gives each
GDD requirement a stable ID (e.g. `TR-shop-001`). Without it, ADRs and stories can't
reference requirements, and `/story-readiness` can't check traceability.

**Fix**: Run `/architecture-review`
This command reads existing GDDs and ADRs and bootstraps the TR registry. Run it even
before any ADRs exist — it will create a minimal registry from the 4 GDDs.
**Time**: 1 session
- [ ] `docs/architecture/tr-registry.yaml` created

---

### 1f. Create the Control Manifest

**Problem**: `docs/architecture/control-manifest.md` does not exist. This file defines
layer rules (what types of code belong where) used by `/dev-story` and `/code-review`
to enforce architectural boundaries.

**Fix**: Run `/create-control-manifest` (requires architecture docs to exist first)
Note: This should be run after Step 3a (ADRs for major decisions).
**Time**: 30 min
- [ ] `docs/architecture/control-manifest.md` created

---

## Step 2: Bootstrap Infrastructure (in order)

Run these in sequence — each step depends on the previous.

### 2a. Record key architectural decisions

The project has no ADRs yet. Create ADRs for the 3 most load-bearing decisions:

1. **Why Fairy-Stockfish + UCI protocol?**
   Run: `/architecture-decision` → describe the AI engine choice
   - [ ] `docs/architecture/adr-0001-fairy-stockfish-uci.md` created

2. **Why a 3-tier save system (ProgressTracker / ProgressStorage / SaveSystem)?**
   Run: `/architecture-decision` → describe the save architecture
   - [ ] `docs/architecture/adr-0002-save-system-design.md` created

3. **Why a monolithic GameController (~6500 lines) rather than split systems?**
   Run: `/architecture-decision` → document the trade-off
   - [ ] `docs/architecture/adr-0003-gamecontroller-architecture.md` created

**Time**: ~30 min each

---

### 2b. Run `/architecture-review` (bootstraps TR registry)

After ADRs are created, run `/architecture-review` to:
- Validate ADR coverage against GDDs
- Create `docs/architecture/tr-registry.yaml`
- Create `docs/architecture/architecture-traceability.md`

**Time**: 1 session
- [ ] `docs/architecture/tr-registry.yaml` created
- [ ] `docs/architecture/architecture-traceability.md` created

---

### 2c. Create the control manifest

Run `/create-control-manifest` after ADRs and the architecture review exist.

**Time**: 30 min
- [ ] `docs/architecture/control-manifest.md` created with Manifest Version stamp

---

### 2d. Create sprint tracking

Run `/sprint-plan` to create an initial sprint plan and produce `production/sprint-status.yaml`.

**Time**: 30 min
- [ ] `production/sprint-status.yaml` created

---

### 2e. Set authoritative project stage

Run `/gate-check production` to confirm Production phase readiness and write
`production/stage.txt` authoritatively (so `/project-stage-detect` reads it directly
instead of auto-detecting).

**Time**: 5 min
- [ ] `production/stage.txt` written

---

## Step 3: Medium-Priority GDD Gaps

These sections are missing from all 4 GDDs. Each gap degrades the quality of story
generation and design-review outputs but does not break functionality.

Fill these by running `/design-system retrofit design/gdd/[filename].md` for each file,
or edit manually section by section.

### 3a. Missing sections in game-concept.md

- [ ] Add `## Game Pillars` (deeper than the current 3-line list — expand each pillar with design implications)
- [ ] Add `## Detailed Design` (current structure covers loop and acts; add edge cases like what happens if player loses all pieces, stalemate handling, etc.)
- [ ] Add `## Edge Cases` (e.g. forced shop events on JesterKing, save corruption handling, BattleCount overflow past 30)
- [ ] Add `## Dependencies` (depends on: shop-economy.md, king-classes.md, progression-system.md)
- [ ] Add `## Tuning Knobs` (AI difficulty scaling curve, reward scaling table, boss modifier pool composition)
- [ ] Add `**Status**: Approved` to the frontmatter block

**Time**: 30 min

---

### 3b. Missing sections in shop-economy.md

- [ ] Add `## Player Fantasy` (e.g. "spending the right coins at the right moment to build an unstoppable army")
- [ ] Add `## Detailed Design` (shop tab switching logic, how piece weights are normalized, how the 3-choice forced event selects from the pool)
- [ ] Add `## Formulas` (coin earn formula by battle range; weight normalization for pool selection)
- [ ] Add `## Edge Cases` (what if player has 0 coins and can't reroll; what if all pool entries are filtered out; what happens to unsaved shop slots on crash)
- [ ] Add `## Dependencies` (depends on: king-classes.md for pool filtering, progression-system.md for BattleCount gating)
- [ ] Add `## Tuning Knobs` (reroll cost, base prices, reward scaling bands)
- [ ] Add `**Status**: Approved` to frontmatter

**Time**: 30 min

---

### 3c. Missing sections in king-classes.md

- [ ] Add `## Player Fantasy` per class or as a section header (the emotional experience of playing each class)
- [ ] Add `## Detailed Design` (class selection flow, how classes modify the Stockfish variant, how ability uses are refilled)
- [ ] Add `## Formulas` (CommandKing CP per turn = 3 + Vizier count; BMKing release slots = CageR×1 + CageRUP×1)
- [ ] Add `## Edge Cases` (CommandKing: what if no eligible pawn exists for Attack/Defend; BMKing: what if VetReviveRegistry is empty; JesterKing at Battle 5/10)
- [ ] Add `## Dependencies` (depends on: shop-economy.md for pool access rules, progression-system.md for unlock gates)
- [ ] Add `## Tuning Knobs` (CommandKing base CP, SurvKing bush uses per battle, BMKing trap/release/vet uses per battle, WarKing material values)
- [ ] Add `**Status**: Approved` to frontmatter

**Time**: 45 min

---

### 3d. Missing sections in progression-system.md

This file has the most gaps — none of the 8 required section headings are present.
The current content is correct but uses non-standard section names.

- [ ] Rename `## Run Structure` to `## Overview` (or add an `## Overview` above it)
- [ ] Add `## Player Fantasy` (the feeling of watching the king unlock, hitting THE_END)
- [ ] Add `## Detailed Design` (BattleCount increment timing, exactly when IncrementBattle is called relative to GoToShop; how CheckAndApplyProgressUnlocks interacts with save timing)
- [ ] Add `## Formulas` (UnlockedClassMask bitmask formula: `1 << index`)
- [ ] Add `## Edge Cases` (what if save file is corrupted; what if BattleCount is modified externally; what happens to achievements if unlocked offline)
- [ ] Add `## Dependencies` (depends on: game-concept.md for act structure, king-classes.md for unlock thresholds)
- [ ] Add `## Tuning Knobs` (JesterKing unlock threshold currently = 20; achievement trigger counts)
- [ ] Add `## Acceptance Criteria` (from Step 1d)
- [ ] Add `**Status**: Approved` to frontmatter

**Time**: 30 min

---

### 3e. Create systems-index.md

`design/gdd/systems-index.md` is the master registry of all game systems. Without it,
`/create-epics`, `/gate-check`, and `/architecture-review` can't enumerate systems
automatically.

**Fix**: Run `/map-systems` to decompose the game concept and generate this file.
**Time**: 30 min
- [ ] `design/gdd/systems-index.md` created

---

## Step 4: Optional Improvements (LOW)

No LOW-priority gaps were identified. The infrastructure gaps in Step 2 are the primary
remaining work after GDD sections are filled.

---

## What to Expect from Existing Stories

No stories exist yet. When you run `/create-stories` after completing Steps 1 and 2,
the generated stories will have TR-ID references and manifest version stamps from the start.

---

## Re-run

Run `/adopt` again after completing Step 2b (`/architecture-review`) to verify all
HIGH gaps are resolved and the infrastructure is correctly bootstrapped.
