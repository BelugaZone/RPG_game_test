# Task 6 Report: EnemyHealthBar（头顶血条，受击闪现）

## Status: DONE

## Files Created
- `Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs` (+ `.meta`)

## Commit
- `1c09565` — feat(combat): add EnemyHealthBar (hit-popup, billboard, 2s hide)

## Verification
- `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` → success (editor ready)
- `read_console(types=["error"])` → only unrelated FMOD audio init warning (60); zero compile errors.

## Self-Review Checklist
| Requirement | Implementation | Pass |
|---|---|---|
| Subscribes HealthChanged on enable | `OnEnable() => EventBus.Subscribe<HealthChanged>(OnHealthChanged)` | yes |
| Unsubscribes HealthChanged on disable | `OnDisable() => EventBus.Unsubscribe<HealthChanged>(OnHealthChanged)` | yes |
| Filters by owning Health | `if (e.Target != _health) return;` | yes |
| Sets Fill.fillAmount | `Fill.fillAmount = (float)e.HP / e.MaxHP;` | yes |
| Shows then hides after HideDelay | `SetVisible(true)` + `StartCoroutine(HideAfter())` (WaitForSeconds(HideDelay)) | yes |
| Billboards in LateUpdate only when active | guards `if (_canvas == null || !_canvas.gameObject.activeSelf) return;` then `Quaternion.LookRotation(dir)` | yes |
| Initial hidden | `Awake()` calls `SetVisible(false)` | yes |

## Notes
- Pure script task. Canvas/Image GameObjects are created in Task 8 (prefab assembly).
- Uses `GetComponentInParent<Health>()` to find owning enemy; `GetComponentInChildren<Canvas>()` for the world-space canvas.
- Namespace `RPG.Gameplay`, depends on `RPG.Core` (already referenced via RPG.Gameplay.asmdef) and UnityEngine.UI module.
- Play-mode verification deferred to Task 8 (prefab assembly) — this task is script-only with no scene/prefab to place it on.

## Concerns
None.
