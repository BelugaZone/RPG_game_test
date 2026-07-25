# Task 2 Report: PlayerHealth 桥接 + HUDPanel 订阅刷新

## Status: DONE

## Changes
- Created `Assets/RPG/Scripts/Player/PlayerHealth.cs` (namespace `RPG.Player`, verbatim from brief): `static PlayerHealth Instance`, `TakeDamage(int)` clamps via `GameState`, publishes `HealthChanged`.
- Replaced `Assets/RPG/Scripts/UI/HUDPanel.cs` verbatim from brief: subscribes `HealthChanged` + `InteractHintChanged`, filters by `e.Target is PlayerHealth`, unsubscribes in `OnDestroy`.
- `RPG.Player.asmdef`: added `RPG.Gameplay` reference (already had `RPG.Core`, `RPG.Data`).
- `RPG.UI.asmdef`: added `RPG.Gameplay` reference (already had `RPG.Core`, `RPG.Player`, `RPG.Interaction`, etc.).

## Verification
- `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` -> success.
- Initial compile surfaced 2 CS0234/CS0246 errors in HUDPanel (RPG.Gameplay not yet visible). Force refresh (`mode=force, scope=all`) resolved assembly reference import.
- Final `read_console(types=["error"])` -> 0 errors.

## Commits
- `9b5e2ac` feat(combat): add PlayerHealth bridge, HUD subscribes to HealthChanged

## Concerns
- None. No circular reference introduced: `RPG.Player` does not reference `RPG.UI`; `RPG.Gameplay` references only `RPG.Core`.
- Play-mode validation not executed (brief Step 3 only mandates zero-red console; no scene/prefab wiring specified for PlayerHealth in this task).
