# Local patches — hsbg-kifu fork

Fork of [kumatch/hsbg-kifu](https://github.com/kumatch/hsbg-kifu); branch `local-patches` is based on upstream `main` at `85a0b0c`.

Local changes:

- `PlayerCounters` / `CounterStatsTracker` capture during-game counters (for example `automaton_count`) from player enchantments and expose them in `events.jsonl`, the schema, and turn records.
- Buff-stat tracking updates in `PlayerBuffs`, `GameRecorder`, `GameLog`, `TurnRecord`, and the tests.
- Schema and `docs/log-schema.md` updates for the new fields (schema 1.12.0 line).
- Hidden combat-start state (`turns[].hidden`, schema 1.14.0, `hidden_buff.reflected` in 1.15.0): `Capture/HiddenState.cs`, `Capture/HiddenCombatPatcher.cs`, `Capture/HiddenTracker.cs`, `Model/HiddenRecord.cs`, `Cards/HiddenCardData.cs`, plus `CardDb`, `PowerLogParser`, `PowerGameListener`, `TagNames`, `GameRecorder`, schema, docs, and tests. Mirrors the reference Python reconstruction (`LocalBattleground/server/target/recon_state.py` / `recon_patch.py`). Schema 1.15.0 attaches the minion referenced by `BG37_Giant_825e` / `BG37_Giant_825_Ge` (Fading Reflection) and `BG37_321e` (Cunning) to the buff row as `reflected`. Schema 1.15.1 resolves every hidden Deathrattle token (including golden tokens) to its engine card id in `hidden_minion.deathrattles`. Schema 1.16.0 adds optional `hidden_stats.spells_cast` and `hidden_stats.gold_spent_total` when the player-entity counter tags are available.

Used by `HsbgReplay/Produce-Replays.ps1` (pinned source checkout) to export Battlegrounds replays.
