# Task 5 Report — Enemy AI + Anim-Event Hitbox + Hit Reaction

## Status: DONE

## Files
- Created: `Assets/RPG/Scripts/Gameplay/Enemy.cs` (+ `.meta`)

## Commit
- `d0e735a` — feat(combat): add Enemy AI (idle+range attack) reusing attack_A anim events
- Branch: `feat/combat-enemy-demo`

## Verification
- `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` → success (recovered from disconnect, editor ready).
- `read_console(types=["error"], count=50)` → 0 error entries.

## Self-Review

### AI Logic
- `Update()` lazily caches `_player` via `GameObject.FindWithTag("Player")` (engine API, no assembly ref).
- Returns early if no player found (safe in scenes without a tagged player).
- Cooldown `_cd` decremented each frame; within `DetectRange` the enemy slerp-turns toward the player (`TurnSpeed`); within `AttackRange` and off-cooldown it fires the `Attack` trigger and resets `_cd = AttackCooldown`.
- `HorizontalDistance` flattens Y so pitch/slope doesn't inflate range.

### Animator Triggers
- `Animator.StringToHash("Attack")` → `AttackTrigger`
- `Animator.StringToHash("Damage")` → `DamageTrigger`
- Names match the brief's required controller params (`Attack`, `Damage`) — the same trigger names Task 7 will wire into the Enemy animator controller.

### Hit Reaction
- Subscribes to `RPG.Core.EventBus<HealthChanged>` on OnEnable, unsubscribes on OnDisable.
- Filters `e.Target != _health` so it only reacts to its own `Health` component. (`HealthChanged.Target` is `Component`; `Health : MonoBehaviour` is a `Component`, so reference equality is correct.)
- Fires `Damage` trigger on hit.

### Anim-Event Hitbox
- `EnableHitbox()` / `DisableHitbox()` are public methods matching the names baked into the `attack_A` FBX clip's animation events (EnableHitbox@0.4 / DisableHitbox@0.6).
- `EnemyHitbox` (BoxCollider) is disabled in Awake to prevent per-frame hit detection outside the attack active window.

## Deviation Note (pre-authorized)

The brief's code used `RPG.Player.PlayerController.Instance.transform` to locate the player. That would force `RPG.Gameplay.asmdef` to add a reference to `RPG.Player`, creating a **circular assembly reference**: `RPG.Player` already references `RPG.Gameplay` (for `HealthChanged`, per Task 4).

Per the pre-authorized deviation, replaced the player lookup with `GameObject.FindWithTag("Player")` (engine API, no assembly reference), cached on first use in `_player`. `RPG.Gameplay.asmdef` remains referencing only `RPG.Core` — verified unchanged.

This is the same cycle-break pattern Task 4 applied with `RPG.Core.PlayerDamageBus` — routing cross-assembly player access through engine APIs or the shared core assembly rather than a direct reference.

## Asmdef Confirmation
`RPG.Gameplay.asmdef` references list unchanged: `["RPG.Core"]` only. No `RPG.Player` reference introduced.
