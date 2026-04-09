---
status: reverse-documented
source: Assets/Scripts/GameController.cs, Assets/Scripts/StockfishClient.cs
date: 2026-04-09
verified-by: pikas48
---

# King Classes

> Reverse-engineered from the shipped implementation. Only the 6 implemented/playable
> classes are documented here. SorcKing, NecroKing, ArtiKing, GodKing, and DuduKing
> are planned future classes with custom pieces — not documented in this file.

## Overview

The player selects a king class in the shop after Battle 5 (end of Act 1). A second
selection upgrades the class after Battle 10 (end of Act 2). The king class determines:

- Special abilities available during battle and at shop
- Which pieces appear (and at what weight) in the Store and Upgrade pools
- Which Fairy-Stockfish UCI variant is active (affects legal moves and AI evaluation)
- The king's own movement rules (some classes extend king mobility)

---

## RegularKing

**Stockfish variant**: `chess` (standard rules)
**Upgrade**: None — RegularKing does not have a subclass upgrade at Battle 10
**Material value**: standard king

The default class. No special abilities. Receives the Store mode shop (not Upgrade)
by default, since no class-specific upgrade pool is configured.

**Playstyle**: Pure chess. Army composition is entirely player-driven through Store
purchases. No resource management layer beyond Spoils.

**Achievement**: START_WITH_BASICS — still playing RegularKing at Battle 9. The game
explicitly rewards the decision to not specialize.

---

## WarKing

**Stockfish variant**: `warking` (king = King + Knight movement)
**Upgrade (UPWarKing)**: `upwarking` (king = King + Chancellor [Rook + Knight])
**Material value**: WarKing = 12, UPWarKing = 15

The WarKing can move as both a standard king AND a knight simultaneously. UPWarKing
extends this to Chancellor range (Rook + Knight), making the king one of the most
mobile and threatening pieces on the board.

**Playstyle**: Aggressor/frontliner. The king participates offensively rather than
staying safely hidden. Naturally synergizes with knight-heavy armies.

**Achievements**:
- PICK_UP_THE_BLADE — pick WarKing
- KNIGHT_ARMY — win with WarKing + 6 or more knights on the board
- TOOK_THE_BLADE — win with WarKing + 0 knights (rewards an alternative build path)

---

## CommandKing

**Stockfish variant**: `commandking`
**Upgrade (UPCommandKing)**: `commandking` (same variant; king gains enhanced stats)
**Material value**: CommandKing = 7, UPCommandKing = 12

**Resource**: Command Points (CP) — 3 per turn by default. Vizier pieces add bonus
CP up to a higher cap. Only one command action may be used per turn regardless of CP.

### Abilities

The CommandKing **cannot capture pieces by itself**. Instead it has two order options:

**Attack Order**:
- Player selects a friendly pawn from anywhere on the board
- That pawn teleports to capture an enemy piece adjacent to the CommandKing
- Constraint: the selected pawn's departure must not leave any king in check

**Defend Order**:
- Player selects a friendly pawn from anywhere on the board
- That pawn is placed on a tile adjacent to the CommandKing to block incoming
  threats (checks from rooks, bishops, queens)
- Constraint: the selected pawn's departure must not leave any king in check;
  placement must not check the enemy king

**Playstyle**: Tactical micro-management. Issuing orders to pawns each turn creates
a decision layer on top of standard chess moves. High CP output with Vizier pieces
enables more aggressive command sequencing.

**Achievements**:
- COMMANDER_MOMENT — pick CommandKing
- THEY_KNOW_WHAT_TO_DO — win with CommandKing without using any command action
- POWER_OF_MANY — win with CommandKing + 8 or more pawns on the board

---

## SurvKing

**Stockfish variant**: `chess` (standard rules — no custom king movement)
**Upgrade (UPSurvKing)**: enhanced king stats
**Material value**: SurvKing = 7, UPSurvKing = 12

**Resource**: Hiding Bush uses — refilled at every shop.

**Ability**: During battle, the player can enter Hiding Spot mode and place a bush
on any valid board tile. Pieces inside a bush gain stealth/camouflage, hiding them
from normal threat calculations.

**Playstyle**: Positional/stealth. Hiding bushes create safe zones, protect key pieces,
or set up ambush positions. Pairs naturally with the Assassin Pawn (AssaP), which has
its own native stealth mechanic.

**Achievements**:
- STEALTH_OPTION_BEST_OPTION — pick SurvKing
- BUSHMASTER — win a battle after placing 5 or more bushes during that battle
- STEALTH_YOUR_WAY_TO_VICTORY — win with SurvKing + 3 or more queen promotions that run

---

## BMKing (Beast Master King)

**Stockfish variant**: `bmking`
**Upgrade (UPBmKing)**: `bmking` (same variant; king gains enhanced stats)
**Material value**: BmKing = 12, UPBmKing = 15

The most mechanically complex class. Manages four separate ability systems simultaneously,
all of which consume limited-use resources that refill at each shop.

### Ability: Traps

Accessed via TrapOrderButton → choose Root Trap or Kill Trap → place on any valid tile.

- **Root Trap**: Immobilizes any enemy piece that steps onto it for that turn
- **Kill Trap**: Instantly eliminates any enemy piece that steps onto it
- Kill Trap placement requires HunterBUP to be present on the board

### Ability: Release the Hounds

Accessed via ReleaseDoggosButton. Deploys HdogPawn (dog pawn) followers from the bench
onto the board. Uses per activation depend on cage pieces in the army:
- Basic CageRook (CageR): 1 placement per activation
- Upgraded CageRook (CageRUP): 2 placements per activation

### Ability: Cage

Accessed via CageOrderButton. Captures an enemy piece into a cage rather than removing
it from the game. Caged pieces contribute to the total capacity for dog releases.

### Ability: Vet Heal (Revive)

Accessed via VetOrderButton. Revives a previously captured white piece from the
VetReviveRegistry stack. CapturedPieceReporter automatically tracks all white pieces
lost during the battle. Limited uses per battle.

**Playstyle**: Multi-resource juggler. The player manages traps, dog deployment, cage
capacity, and the revive stack simultaneously. Highest ability ceiling of all classes.

**Achievements**:
- DOG_PERSON — pick BMKing
- RELEASE_THE_HOUNDS — release 4 or more dogs in a single battle
- VET_CLINIC — win a battle with VetQ, WHorsenK, and HdogPawn all alive on the board

---

## JesterKing

**Stockfish variant**: `chess` (standard rules — no custom king movement)
**Unlock condition**: Auto-unlocked when BattleCount ≥ 20 (persistent, cross-run)
**Material value**: 7

**Passive — Double Spoils**: Every battle win reward is multiplied by 2. The checkmate
bonus is not doubled.

**Shop behavior**: JesterKing bypasses all king-type piece restrictions — any piece
from any class pool can appear in the Store or Upgrade shop. JesterKing also skips
both forced milestone events (Battle 5 king selection, Battle 10 subclass upgrade) and
receives a normal shop instead.

**Playstyle**: Economy and flexibility. JesterKing compensates for having no active
special abilities by giving substantially more Spoils each battle and access to the
widest possible piece selection. Rewards players who want to free-build without class
restrictions.

**Achievement**: CLOWNING_TIME — reach Battle 19 (the battle immediately before
JesterKing unlocks — a teaser hint that the class is coming).

## Acceptance Criteria

- [ ] WarKing can legally move to any knight-reachable square in addition to normal king moves
- [ ] UPWarKing can additionally move to any Chancellor (rook+knight) square
- [ ] CommandKing attack order places a friendly pawn onto an enemy-occupied square adjacent to the king
- [ ] CommandKing defend order places a friendly pawn onto an empty square adjacent to the king
- [ ] Both CommandKing orders are blocked if the selected pawn's departure would leave any king in check
- [ ] CommandKing cannot directly capture pieces through normal movement
- [ ] SurvKing hiding bush uses are tracked and refilled to max at each shop
- [ ] BMKing Kill Trap option is only visible when HunterBUP is present on the board
- [ ] BMKing release slots = 1 per activation with CageR; 2 per activation with CageRUP
- [ ] JesterKing bypasses all king-type piece filters in the Store and Upgrade pool
- [ ] JesterKing skips the forced selection events at Battle 5 and Battle 10
