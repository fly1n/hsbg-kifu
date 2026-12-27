# Local patches — hsbg-kifu fork

Fork of [kumatch/hsbg-kifu](https://github.com/kumatch/hsbg-kifu); branch `local-patches` is based on upstream `main` at `85a0b0c`.

Local changes:

- `PlayerCounters` / `CounterStatsTracker` capture during-game counters (for example `automaton_count`) from player enchantments and expose them in `events.jsonl`, the schema, and turn records.
- Buff-stat tracking updates in `PlayerBuffs`, `GameRecorder`, `GameLog`, `TurnRecord`, and the tests.
- Schema and `docs/log-schema.md` updates for the new fields (schema 1.12.0 line).

Used by `HsbgReplay/Produce-Replays.ps1` (pinned source checkout) to export Battlegrounds replays.
