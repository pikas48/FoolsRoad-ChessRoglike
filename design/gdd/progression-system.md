---
status: reverse-documented
source: Assets/Scripts/Progress/, Assets/Scripts/GameController.cs
date: 2026-04-09
verified-by: pikas48
---

# Progression & Save System

> Reverse-engineered from implementation.

## Run Structure

- **Total battles**: 30 (BattleCount 0–29 internally)
- **Structure**: 6 acts × 5 chapters each
- **Acts 1–4**: Main campaign — boss modifiers on chapter 5 of each act
- **Acts 5–6**: Endgame+ — no new unlocks; escalating difficulty only

### Milestone Battles

| Battle (0-indexed) | Player-facing # | Event |
|--------------------|-----------------|-------|
| 4 | Chapter 5, Act 1 | King class selection replaces shop |
| 9 | Chapter 5, Act 2 | Subclass upgrade replaces shop |
| 14 | Chapter 5, Act 3 | 3rd-rank white piece placement unlocked |
| 19 | Chapter 5, Act 4 | CLOWNING_TIME achievement hint |
| ≥ 20 | Act 5, Chapter 1 | JesterKing auto-unlocked (persistent) |
| 29 | Chapter 5, Act 6 | THE_END achievement — run complete |

## Save System (3-Tier)

| Layer | File | Scope | Contents |
|-------|------|-------|----------|
| `ProgressTracker` | in-memory static | Runtime | Fast access to BattleCount, Coins, UnlockedClassMask |
| `ProgressStorage` | `progress.json` | Cross-run persistent | Total battle count, coins, class unlock bitmask |
| `SaveSystem` | `savegame.json` | Current run | Board layout, shop slot state, achievements |

### Save Rules

- **Save is only allowed during shop phase.** Mid-battle save attempts are blocked.
- **Continue** restores board layout, shop slots, and coin balance exactly.
- Shop slot restoration enforces a "no free reroll on quit" rule — the same slots
  shown before quit are shown after resume.

### File Paths

Both JSON files are written to `Application.persistentDataPath` (Unity's per-user
save location on the target platform).

## Class Unlock System

Classes are tracked via a bitmask integer (`UnlockedClassMask`) stored in `progress.json`.
Each bit index corresponds to one class:

| Bit index | Class | Default state |
|-----------|-------|---------------|
| 2 | RegularKing | Always unlocked (default mask = `1 << 2`) |
| 5 | JesterKing | Unlocks when BattleCount ≥ 20 |
| Others | WarKing, CommandKing, SurvKing, BMKing | Available from run start (no unlock gate) |

`ProgressTracker.CheckAndApplyProgressUnlocks()` runs at startup and after every
battle increment. If the JesterKing threshold is met and the bit is not set, it is
set and saved automatically.

The DevTools inspector can override the bitmask directly without entering Play mode.

## Achievements (17 total)

Achievements are stored in `AchievementStorage` and persist across runs.

| ID | Trigger condition |
|----|-------------------|
| START_WITH_BASICS | Still using RegularKing when Battle 9 shop opens |
| COMMANDER_MOMENT | Select CommandKing at the king selection shop |
| PICK_UP_THE_BLADE | Select WarKing at the king selection shop |
| STEALTH_OPTION_BEST_OPTION | Select SurvKing at the king selection shop |
| DOG_PERSON | Select BMKing at the king selection shop |
| IS_THIS_A_BUG | Win a battle in which Black made 0 moves |
| NO_MAN_LEFT_BEHIND | Win a battle without losing any white pieces |
| KNIGHT_ARMY | Win a battle as WarKing with 6+ knights on the board |
| THEY_KNOW_WHAT_TO_DO | Win a battle as CommandKing without using any command action |
| TOOK_THE_BLADE | Win a battle as WarKing with 0 knights on the board |
| POWER_OF_MANY | Win a battle as CommandKing with 8+ pawns on the board |
| STEALTH_YOUR_WAY_TO_VICTORY | Win as SurvKing with 3+ queen promotions accumulated that run |
| CLOWNING_TIME | Reach Battle 19 |
| THE_END | Reach Battle 29 (complete a full run) |
| BUSHMASTER | Win a battle as SurvKing after placing 5+ bushes during that battle |
| RELEASE_THE_HOUNDS | Release 4+ dogs in a single battle as BMKing |
| VET_CLINIC | Win a battle as BMKing with VetQ, WHorsenK, and HdogPawn all alive |

## Acceptance Criteria

- [ ] BattleCount increments correctly after each battle win
- [ ] progress.json persists across game sessions and application launches
- [ ] UnlockedClassMask bit 5 is set automatically when BattleCount reaches 20
- [ ] savegame.json is only written during shop phase — mid-battle saves are blocked
- [ ] Loading a save restores board layout, shop slots, and coin balance exactly
- [ ] All 17 achievement triggers fire at the correct conditions per the table above
- [ ] THE_END achievement fires when BattleCount reaches 29
