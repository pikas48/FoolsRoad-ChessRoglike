---
status: reverse-documented
source: Assets/Scripts/
date: 2026-04-09
verified-by: pikas48
---

# FoolsRoad — Game Concept

> Reverse-engineered from the shipped implementation (Unity 2021.3.45f2, Steam release).

## Overview

FoolsRoad is a single-player chess roguelike. The player fights 30 escalating battles
against a Fairy-Stockfish AI, building their army through a shop between battles. At
key milestone battles the player selects a king class that defines their playstyle and
unlocks synergistic pieces for the rest of the run.

- **Genre**: Chess roguelike / strategy
- **Platform**: PC (Windows x86-64, Steam)
- **Developer**: Rowd Entertainment
- **Run length**: 30 battles (6 acts × 5 chapters)

## Game Pillars

1. **Chess with Roguelite Depth** — Standard chess rules are the entry point; army
   evolution through the shop is the hook. Familiarity lowers the barrier; build
   variety keeps runs fresh.

2. **King Class Identity** — The chosen king class changes special abilities, piece
   pool access, and upgrade options. No two classes play alike.

3. **Spoils Economy** — Every decision has a Spoils (coin) cost or reward. Managing
   the economy across 30 battles — when to buy, upgrade, or reroll — is the primary
   meta-game skill.

## Core Loop

```
[Battle] → [Win?] → [Shop Phase] → [Next Battle]
```

1. **Battle**: Player (white) vs Fairy-Stockfish (black). Standard chess rules apply
   with custom piece variants per king class variant loaded into Stockfish via UCI.
2. **Shop Phase**: Spend Spoils to buy pieces, upgrade pieces, or reroll options.
   King special ability resources (bushes, traps, commands, dog uses) refill here.
3. **Repeat**: BattleCount advances, AI difficulty scales, black army grows stronger.

## Game Structure

| Act | Chapters (Battles) | Key Event |
|-----|--------------------|-----------|
| 1 | 1–5 | Chapter 5: Boss battle + King class selection (shop) |
| 2 | 6–10 | Chapter 5: Boss battle + Subclass upgrade selection (shop) |
| 3 | 11–15 | Chapter 5: Boss battle; 3rd-rank placement unlocked at shop |
| 4 | 16–20 | Chapter 5: Boss battle |
| 5 | 21–25 | JesterKing auto-unlocks; no new class content |
| 6 | 26–30 | Endgame+ — hardest difficulty, all boss modifier types possible |

Acts 1–4 are the main campaign with structured boss encounters. Acts 5–6 are the
endgame/endless phase — JesterKing is the only new unlock, and the game scales
difficulty without introducing new mechanics.

## Player Fantasy

"Build a custom chess army around your king's identity, and use it to outplay an AI
opponent that grows stronger with every battle."

## Acceptance Criteria

- [ ] A full run of 30 battles can be completed without crashes or soft-locks
- [ ] King class selection appears correctly at Battle 5 and Battle 10
- [ ] Acts 1–4 each present a boss modifier on chapter 5
- [ ] JesterKing unlocks automatically when BattleCount reaches 20
- [ ] Acts 5–6 continue indefinitely with no new unlock gates
