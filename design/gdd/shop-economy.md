---
status: reverse-documented
source: Assets/Scripts/GameController.cs, Assets/Scripts/ShopHelpers/
date: 2026-04-09
verified-by: pikas48
---

# Shop & Economy System

> Reverse-engineered from implementation. All prices confirmed by developer.

## Overview

The shop appears after every battle. Players spend Spoils (coins) to strengthen their
army. Two modes exist: **Store** (buy new pieces) and **Upgrade** (transform existing
pieces into stronger variants). King special ability resources also refill at the shop.

## Spoils (Coins)

### Earning Spoils

| Source | Amount | Notes |
|--------|--------|-------|
| Battle win reward | 2–5 | Scales by act (table below) |
| Checkmate bonus | 2–5 | Separate; stacks with win reward |
| Piece sell-back | Varies | Per upgrade entry's `rewardCoins` field |
| JesterKing multiplier | ×2 | Doubles win reward only; checkmate unaffected |

**Win reward by act:**

| Battles | Win Reward |
|---------|------------|
| 1–5 | 2 |
| 6–15 | 3 |
| 16–25 | 4 |
| 26+ | 5 |

**Checkmate bonus by act:**

| Battles | Checkmate Bonus |
|---------|-----------------|
| 1–10 | 2 |
| 11–20 | 3 |
| 21–25 | 4 |
| 26+ | 5 |

### Spending Spoils

**Reroll** (Store or Upgrade mode): **1 coin** — refreshes all 3 shop slots with a
new random selection. The first roll is free (no cost on shop entry).

## Store Mode — Buying Pieces

Only standard chess pieces are available for purchase in the Store. Pool is filtered by
king type, `minBattleToAppear` threshold, and per-king weight overrides. JesterKing
bypasses all king-type restrictions and can buy any piece.

| Piece | Cost |
|-------|------|
| Pawn | 1 |
| Knight | 3 |
| Bishop | 3 |
| Rook | 5 |
| Queen | 9 |

Custom/special pieces (king-class-specific variants) do not appear in the Store;
they are obtained exclusively through upgrades.

## Upgrade Mode — Transforming Pieces

The player selects an existing board piece; the shop shows weighted upgrade options
for that piece type. Upgrades replace the piece in-place with a stronger or specialized
variant.

**Base upgrade costs by piece tier:**

| Base Piece | Upgrade Cost |
|------------|--------------|
| Pawn | 1 |
| Knight | 2 |
| Bishop | 2 |
| Rook | 3 |
| Queen | 4 |

Individual upgrade entries may set a custom cost and/or a sell-back reward (`rewardCoins`).

## Milestone Shop Events

At two milestone battles the Shop is replaced with a forced 3-choice selection:

| Battle | Event | Pool |
|--------|-------|------|
| 5 (end of Act 1) | King class selection | `forcedBattle4Pool` |
| 10 (end of Act 2) | Subclass upgrade selection | `forcedBattle9Pool` |

JesterKing skips both forced events and receives a normal shop instead.

## Shop Persistence

Quitting during the shop saves the current slot contents (`shopState` in `savegame.json`).
On continue, the same slots are restored. This enforces a "no free reroll on quit" rule.

## Acceptance Criteria

- [ ] Store prices match the table: Pawn=1, Knight=3, Bishop=3, Rook=5, Queen=9
- [ ] Upgrade costs match the tier table: Pawn=1, Knight=2, Bishop=2, Rook=3, Queen=4
- [ ] Reroll costs 1 coin in both Store and Upgrade modes
- [ ] JesterKing battle win reward is exactly 2× the base reward (checkmate bonus unchanged)
- [ ] Shop slot contents survive a save/quit/continue cycle unchanged
- [ ] Forced king selection replaces shop at Battle 5 and Battle 10 for all classes except JesterKing
- [ ] If the player has 0 coins, the reroll button is visually disabled or produces no effect
