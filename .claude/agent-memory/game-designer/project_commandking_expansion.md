---
name: CommandKing piece expansion — design session
description: 5 new custom piece concepts proposed for CommandKing to fill out the 30-battle run; developer confirmed fully separate class pools (no inheritance)
type: project
---

Developer decision: CommandKing and WarKing keep fully separate piece pools (no shared/inherited pieces) to preserve class identity.

CommandKing had 8 custom pieces before this session. 5 new base+UP pairs proposed:
- HeraldP / HeraldPUP (pawn) — extends command range to a second hub on the board
- SigB / SigBUP (bishop) — diagonal line-of-sight refunds CP on Defend Orders
- QMasterR / QMasterRUP (rook) — flat +1/+2 CP income per turn; UP adds Supply Run ability
- VanguardK / VanguardKUP (knight) — captures refund CP; UP can receive Attack Orders directly
- FortP / FortPUP (pawn) — Defend Order adjacency triggers capture immunity (Fortified status)

**Why:** Pool needed 4-5 more pieces for a full 30-battle run. Gaps addressed: CP income beyond Vizier (queen-only), Defend Order underuse, fixed command range.

**How to apply:** When discussing CommandKing balance or new pieces, reference these as the candidate expansion set. Developer has not yet confirmed which (if any) to implement — this was a brainstorm pitch, not a final decision.
