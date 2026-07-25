# Task 4 Report: EnemyHitboxTrigger

## Status: DONE

## Commit
- `b067dc0` — feat(combat): add EnemyHitboxTrigger to damage player on hit

## Verification
`refresh_unity(force, scope=all, compile=request, wait_for_ready=true)` followed by `read_console(types=["error"])` returned **0 error entries**. Compilation clean.

## Files
- `Assets/RPG/Scripts/Core/PlayerDamageBus.cs` (new) — static dispatcher in `RPG.Core`.
- `Assets/RPG/Scripts/Core/PlayerDamageBus.cs.meta` (new).
- `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs` (new) — `RPG.Gameplay.EnemyHitboxTrigger : MonoBehaviour`, `public int Damage = 10`, `OnTriggerEnter` filters by `"Player"` tag and routes damage through `PlayerDamageBus.Damage`.
- `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs.meta` (new).
- `Assets/RPG/Scripts/Player/PlayerHealth.cs` (modified) — subscribes `PlayerDamageBus.Handler = TakeDamage` in `Awake`, clears in `OnDestroy`.

## Deviation from Brief (justified)
The brief's literal code called `RPG.Player.PlayerHealth.Instance.TakeDamage(Damage)` from inside `RPG.Gameplay.EnemyHitboxTrigger`. That requires `RPG.Gameplay.asmdef` to reference `RPG.Player`. However, `RPG.Player.asmdef` already references `RPG.Gameplay` (because `PlayerHealth` uses `RPG.Gameplay.HealthChanged`). Adding the reverse reference would create a **circular assembly dependency** (Gameplay <-> Player), which Unity rejects.

**Resolution (cycle-free):** Introduced a tiny static dispatcher `RPG.Core.PlayerDamageBus` in the shared lower layer `RPG.Core` (already referenced by both assemblies):
- `PlayerHealth.Awake` assigns `PlayerDamageBus.Handler = TakeDamage` (and clears it in `OnDestroy`).
- `EnemyHitboxTrigger.OnTriggerEnter` calls `PlayerDamageBus.Damage(Damage)`.

Resulting dependency edges:
- `RPG.Gameplay` -> `RPG.Core` only (unchanged asmdef).
- `RPG.Player` -> `RPG.Core`, `RPG.Gameplay` (unchanged asmdef).

No cycle. Behavior is identical to the brief: enemy hitbox trigger -> player takes `Damage` damage. `RPG.Gameplay.asmdef` was NOT modified (still references only `RPG.Core`).

## Self-Review
- Tag filter uses `CompareTag("Player")` — assumes player GameObject/tag configured at scene level (out of scope for this script).
- `PlayerDamageBus.Handler` is a single-cast delegate; if multiple `PlayerHealth` instances exist, last-Awake wins. Acceptable for a singleton player.
- `OnDestroy` guard (`Handler == TakeDamage`) prevents clearing a handler owned by a different instance.
- No `using RPG.Player;` introduced in Gameplay; no asmdef change; cycle avoided.
