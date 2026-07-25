# Task 3 Report: WeaponHitbox 命中敌人 + 新增 Enemy tag

## Status: DONE

## Commits
- `d8018af` — feat(combat): WeaponHitbox damages Enemy tag targets; add Enemy tag

## Changes
- `Assets/RPG/Scripts/Player/WeaponHitbox.cs`:
  - Added field `public int Damage = 25;` after `public BoxCollider HitBox;`.
  - Replaced `OnTriggerEnter` with the brief's version: new `Enemy` branch calls `other.GetComponentInParent<RPG.Gameplay.Health>().TakeDamage(Damage)` (null-guarded) then `_owner.OnHitLanded(...)` and returns; Interactable/NPC branch preserved.
- `ProjectSettings/TagManager.asset`: added `Enemy` tag via `manage_editor(action="add_tag", tag_name="Enemy")` (returned success).

## Verification
- `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` → success (recovered from a transient Unity disconnect; editor ready).
- `read_console(types=["error"])` → 0 entries (zero red).
- File re-read after edit confirms exact content matches the brief verbatim.

## Self-Review
- Enemy branch: `TakeDamage(Damage)` then `OnHitLanded` — correct order, returns after to avoid double-handling.
- Interactable/NPC branch: unchanged behavior.
- `Damage = 25` default — matches brief.
- Uses fully-qualified `RPG.Gameplay.Health` — no new using needed; Player asmdef already references `RPG.Gameplay` (Task 2). Compiles clean.
- MeleeAttack.cs and other files untouched.

## Notes / Path Correction
- The brief's commit step listed `Assets/ProjectSettings/TagManager.asset`; the correct Unity path is `ProjectSettings/TagManager.asset`. Committed the correct path.

## Report File
e:/Unity2022/New Unity Project/.superpowers/sdd/task-3-report.md
