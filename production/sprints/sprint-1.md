# Sprint 1 — Route Map System

## Sprint Goal
Replace static chapter/act text with an interactive route selection map. Before each
act, players choose one of 3 randomly generated routes that determines shop type
(Recruit/Training) for each of the 4 battles in that act. Boss at act end remains shared.

## Capacity
Self-paced (no fixed timeline)

## Tasks

### Must Have (Critical Path)

| ID | Task | Agent/Owner | Est. | Dependencies | Acceptance Criteria |
|----|------|-------------|------|-------------|---------------------|
| S1-1 | Route Map design doc | designer | 0.5d | — | Node types defined (Normal, Recruit, Training, Boss); generation rules; shop type mapping; persistence contract |
| S1-2 | RouteNode & Route data model | programmer | 1d | S1-1 | `NodeType` enum; `Route` class with 4 nodes + 1 boss; random generation with configurable per-node-type weights |
| S1-3 | RouteMapState persistence | programmer | 1d | S1-2 | Selected route index + current node index serialised into savegame.json; survive save/quit/continue |
| S1-4 | Shop type driven by route node | programmer | 1d | S1-2, S1-3 | After each battle, shop mode (Store/Upgrade) matches current route node; node index advances; bypasses manual ShopMode selection |
| S1-5 | Route selection trigger | programmer | 0.5d | S1-3 | Route map appears before first battle of each act; battle cannot start until a route is confirmed |
| S1-6 | 3-lane route map UI | programmer | 2d | S1-2, S1-5 | 3 horizontal lanes; each shows 4 node icons + boss icon; click-to-select highlights lane; confirm button locks selection |

### Should Have

| ID | Task | Agent/Owner | Est. | Dependencies | Acceptance Criteria |
|----|------|-------------|------|-------------|---------------------|
| S1-7 | Node progress indicator | programmer | 0.5d | S1-4 | Current node in the active route is highlighted after each battle |
| S1-8 | Act boundary transitions | programmer | 0.5d | S1-5, S1-6 | Boss → next act route map flows cleanly; forced class selection (acts 1 and 2) is unaffected |

### Nice to Have

| ID | Task | Agent/Owner | Est. | Dependencies | Acceptance Criteria |
|----|------|-------------|------|-------------|---------------------|
| S1-9 | Loot node scaffold | programmer | 0.5d | S1-2 | `LootNode` type added to `NodeType` enum; placeholder behaviour (acts as normal battle shop until implemented) |

## Carryover from Previous Sprint
None — first sprint.

## Risks

| Risk | Probability | Impact | Mitigation |
|------|------------|--------|------------|
| Route state desyncs from BattleCount | Medium | High | Track node index independently; validate on load |
| Acts 1/2 forced class selection breaks under new flow | Medium | High | Explicit integration test for boss battles in acts 1 and 2 |
| New UI conflicts with existing camera/shop canvas | Medium | Medium | Build route UI on separate canvas layer; test scene transitions early (S1-6 first) |

## Dependencies on External Factors
- None

## Definition of Done for this Sprint
- [ ] Route selection appears before each act's first battle
- [ ] 3 routes generated randomly with at least 1 Recruit and 1 Training node each
- [ ] Shop mode after each battle matches the selected route's current node
- [ ] Route selection and node progress survive save/quit/continue
- [ ] Forced class selection at acts 1 and 2 boss still works correctly
- [ ] Static TMP chapter/act counter replaced or hidden
- [ ] All Must Have tasks completed
- [ ] No S1 or S2 bugs in delivered features

> ⚠️ **No QA Plan**: This sprint was started without a QA plan. Run `/qa-plan sprint`
> before the last story is implemented.
