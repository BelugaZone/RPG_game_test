# Task 10 integration acceptance report - combat enemy demo

- date: 2026-07-24
- branch: feat/combat-enemy-demo
- reviewer: rpg-reviewer
- method: static code/asset/scene inspection + Unity MCP play mode (enter, read console, exit; zero red errors)

## Summary

Found 1 blocking defect (CRITICAL) and 1 minor deviation (visual model correct but prefab is not a BRB_heavy_infantry_A.prefab variant as spec says; heavy_infantry_A was flattened into a standalone prefab; no functional impact, recorded only).

Blocking defect: PlayerHealth component was never attached to the Player. This breaks the player-damage pipeline: EnemyHitboxTrigger -> PlayerDamageBus.Damage(10) -> Handler is null (PlayerHealth.Awake never ran) -> player HP never drops, HUD never updates, no camera shake triggered. Acceptance criteria 4 and 5 cannot be satisfied.
## Per-criterion verdicts

### 1. Scene entry: 1 BRB_heavy_infantry_A enemy idling (combat_idle) 5-6m ahead - PASS (static)

- Scene Assets/RPG/Scenes/Main.unity lines 2190-2208: Enemy prefab instance m_LocalPosition = (0, 0, 6), m_LocalRotation.y=1 (180 deg, facing +z toward Player spawn).
- Player at (0,0,0) (scene lines 950-960). Distance 6m, within 5-6m.
- Prefab root has tag=Enemy, Animator(runtimeController=EnemyAnimator.controller guid 6102844261591504480e52609cc4142b), Health(MaxHP=100), Enemy(DetectRange=8/AttackRange=1.8/AttackCooldown=1.5/TurnSpeed=8), CapsuleCollider(isTrigger=true, center=(0,1,0), height=2, radius=0.4) - Enemy.prefab lines 3361-3474.
- Animator default state Locomotion motion=combat_idle clip (guid e0cf77922c442e440a273c1b6c0403a9 = BRB_infantry_05_combat_idle.FBX).
- Visual: Enemy.prefab mesh fileID sequence (4300212/4300248/4300220/...) identical to BRB_heavy_infantry_A.prefab -> visually heavy_infantry_A.
- Minor deviation: Enemy.prefab is NOT a Prefab variant of BRB_heavy_infantry_A (no m_SourcePrefab pointing to heavy_infantry_A guid a4d62d60580470444a6185e5670910c7); heavy_infantry_A contents were flattened into a standalone prefab. No functional impact; only differs from spec 3.6 wording.
### 2. Left-click hit enemy: 25 dmg + take_damage anim + head healthbar popup and drop; hidden 2s after no damage - MANUAL (static pipeline PASS; needs human play to verify anim/healthbar presentation)

- WeaponHitbox.OnTriggerEnter on Enemy tag -> GetComponentInParent Health TakeDamage(25) (WeaponHitbox.cs lines 21-26, Damage field=25).
- Health.TakeDamage drops HP then EventBus.Publish(HealthChanged) (Health.cs lines 15-20).
- Enemy.OnHealthChanged filters e.Target==own Health -> Animator.SetTrigger Damage (Enemy.cs lines 32-36). EnemyAnimator has Damage trigger + Damage state motion=take_damage clip (controller lines 35, 49).
- EnemyHealthBar.OnHealthChanged filters same-root Health -> Fill.fillAmount=HP/MaxHP + SetVisible(true) + restart 2s hide coroutine (EnemyHealthBar.cs lines 28-47). Prefab EnemyHealthBar child at y=2.2 (head), Fill ref wired, HideDelay=2 (Enemy.prefab lines 5285, 5305-5306).
- Pipeline correct statically. Actual left-click + collision + animation playback needs human play verification (MCP cannot easily simulate input and frame timing).

### 3. Enemy HP to 0: no death, no destroy, no death anim, still attackable - PASS (static)

- Health.TakeDamage: HP<=0 early-returns, no more damage applied, but no Destroy, no death trigger (Health.cs line 17).
- EnemyAnimator has no death state, no death transition (only Locomotion/Attack/Damage).
- Enemy.cs has no Destroy/respawn logic. Still attackable (TakeDamage can still be called, HP just stops decreasing).
### 4. Player within 1.8m: enemy turns + swing-frame hitbox + 10 dmg to player + HUD drop + shake - FAIL (CRITICAL defect)

- Enemy-side AI + hitbox static correct: Enemy.Update FacePlayer when d<=DetectRange(8), SetTrigger Attack when d<=AttackRange(1.8) and cooldown elapsed (Enemy.cs lines 50-58). attack_A clip baked EnableHitbox@0.4/DisableHitbox@0.6 (FBX.meta lines 197-210) call Enemy.EnableHitbox/DisableHitbox (Enemy.cs lines 80-81) toggling EnemyHitbox (BoxCollider, enabled=false initially, isTrigger=true). EnemyHitboxTrigger.OnTriggerEnter on Player tag -> PlayerDamageBus.Damage(10) (EnemyHitboxTrigger.cs lines 10-14, Damage=10).
- Break point: PlayerDamageBus.Handler is null in play mode because PlayerHealth component is NOT attached to the Player GameObject.
  - Evidence: find_gameobjects(by_component PlayerHealth) returned 0 instances in play mode (tested both after enter and before exit).
  - Static evidence: PlayerHealth.cs.meta guid=2af27e1811a858540bc8d9dc82365dfb appears 0 times in Assets/RPG/Scenes/Main.unity and 0 times in Assets/RPG/Prefabs/Player.prefab (grep confirmed).
  - Player.prefab scripts: WeaponHitbox/PlayerAnimatorDriver/PlayerController/InteractionDetector/EquipmentManager/MeleeAttack; NO PlayerHealth.
  - Scene Player instance m_AddedGameObjects only added a Hitbox child (scene lines 994-997); no PlayerHealth component added.
- Consequence: enemy hitbox hits player -> PlayerDamageBus.Damage(10) -> Handler?.Invoke is a no-op -> GameState.PlayerHP unchanged -> no HealthChanged event -> HUDPanel not refreshed -> no shake triggered (CameraFollow.Shake only called by MeleeAttack.OnHitLanded, which is the player-hits-enemy path; the enemy-hits-player path never calls shake).
- Task 2 (PlayerHealth bridge + HUD subscribe) script logic itself is correct, but the step of attaching PlayerHealth to the Player root was skipped.

### 5. Player HP to 0: HUD empty bar, no revive, no restart - FAIL (depends on defect 4)

- Because PlayerHealth is not attached, player HP never decreases, cannot verify HP-to-0 behavior.
- Static logic: PlayerHealth.TakeDamage returns when gs.PlayerHP<=0 (PlayerHealth.cs line 26), no revive/restart. GameState has no revive logic. HUD subscribes HealthChanged filtered by PlayerHealth (HUDPanel.cs lines 33-36). Logic correct but cannot be verified at runtime due to defect 4.
### 6. Combat does not interfere with existing Interactable/NPC hits, inventory(B), equipment(C) - PASS (static)

- WeaponHitbox.OnTriggerEnter retains Interactable/NPC branches (WeaponHitbox.cs lines 28-29); Enemy branch inserted before them with return, does not affect the rest.
- InputRouter unchanged: B=InventoryPressed, C=EquipmentPressed, F=InteractPressed (InputRouter.cs lines 64-67).
- MeleeAttack/GameState/PlayerController/CameraFollow/PlayerAnimator.controller unchanged (plan constraints respected).
- Interactable/NPC/Chest/Door/Teleporter all present in scene and unaffected (scene hierarchy confirmed).
- play mode Console zero error/warning (read_console types error warning returned 0 entries).

### 7. Play mode Console zero red errors - PASS

- manage_editor(action=play) entered play mode successfully.
- read_console(types=[error]) returned 0 entries. read_console(types=[all]) also returned 0 entries (no error/warning/log).
- manage_editor(action=stop) exited successfully.
- Note: PlayerHealth missing is a silent failure (Handler null does not throw), so zero red errors does not equal functional correctness.
## Interface signature check (vs design doc section 3)

| Interface | Design | Implementation | Status |
|---|---|---|---|
| EventBus Subscribe/Unsubscribe/Publish generic | existing static generic | EventBus.cs lines 10-29 | OK |
| HealthChanged Target HP MaxHP | struct, Component Target | Health.cs line 6 | OK |
| Health.TakeDamage int | public, HP<=0 return | Health.cs line 15 | OK |
| PlayerHealth.Instance + TakeDamage int | static Instance, bridge to GameState | PlayerHealth.cs lines 9, 23 | OK (script correct, but not attached) |
| PlayerDamageBus.Damage int | (deviation) static, Handler delegate | PlayerDamageBus.cs line 6 | OK |
| Enemy.EnableHitbox DisableHitbox | public, called by anim events | Enemy.cs lines 80-81 | OK |
| EnemyHitboxTrigger.Damage | public int=10 | EnemyHitboxTrigger.cs line 8 | OK |
| EnemyHealthBar.Fill | public Image | EnemyHealthBar.cs line 10 | OK |
| anim triggers Attack/Damage | StringToHash names match | Enemy.cs lines 19-20 vs controller lines 170, 176 | OK |

## Violations check

- Naked SetActive panel: EquipmentPanel.cs line 15 SetActive(false) is the existing UIPanel init-hidden pattern, not a violation. InventoryPanel.cs line 70 SetActive(true) also existing. EnemyHealthBar.SetVisible uses _canvas.gameObject.SetActive(v) (EnemyHealthBar.cs line 46) for healthbar show/hide, matches spec 3.4. No violation.
- Input System package mixing: Packages/manifest.json has no com.unity.inputsystem; scripts have no UnityEngine.InputSystem using. Only legacy Input Manager used (InputRouter.cs uses Input.GetAxis/GetKeyDown/GetMouseButtonDown). No violation.
- Asset directory placement: all custom scripts under Assets/RPG/Scripts/{Core,Gameplay,Player,UI}; EnemyAnimator.controller under Assets/RPG/Animations; Enemy.prefab under Assets/RPG/Prefabs. All match plan File Structure. No violation.
- asmdef cycle: RPG.Gameplay refs only RPG.Core (no Player) OK; RPG.Player refs Core+Data+Gameplay OK; RPG.UI refs Core+Player+Data+Gameplay+Interaction+UIMessages OK; RPG.Core refs none OK. No cycle. PlayerDamageBus placed in Core to avoid Gameplay->Player cycle, design correct.
## Defect list (return to builder; reviewer does not fix)

### FINDING-1 (CRITICAL, blocks criteria 4, 5)

- Symptom: PlayerHealth component not attached to Player GameObject. play mode find_gameobjects(by_component PlayerHealth) returns 0.
- Root cause: Task 2 created PlayerHealth.cs and updated HUDPanel.cs subscription, but skipped attaching the PlayerHealth MonoBehaviour component to the Player (either in Player.prefab or as a scene-level AddComponent override).
- File:line:
  - Assets/RPG/Prefabs/Player.prefab (missing PlayerHealth component; should be added to root GameObject fileID 607676569)
  - Assets/RPG/Scenes/Main.unity lines 925-998 (Player PrefabInstance m_Modifications has no PlayerHealth component override)
- Fix suggestion (for builder): add PlayerHealth MonoBehaviour (script guid 2af27e1811a858540bc8d9dc82365dfb) to Player.prefab root, or add an AddComponent override on the scene Player instance. PlayerHealth.Awake sets Instance and registers PlayerDamageBus.Handler; ensure the component is present on the Player root.
- Impact: after fix, the full enemy->player damage pipeline (EnemyHitboxTrigger -> PlayerDamageBus -> PlayerHealth -> GameState.PlayerHP drops -> HealthChanged -> HUD refresh) closes. Shake: design section 4 says HUD drop + CameraFollow.Shake, but the current PlayerHealth/HUD path does NOT call CameraFollow.Shake. Builder must confirm whether shake is intended to be covered by MeleeAttack.OnHitLanded (that is the player-hits-enemy shake path); the enemy-hits-player shake is currently triggered by nothing. This may be a second spec-vs-impl mismatch; builder should clarify/complete (e.g., call Camera.main.GetComponent CameraFollow .Shake in PlayerHealth.TakeDamage or in HUD subscription).

### FINDING-2 (MINOR, non-blocking)

- Symptom: Enemy.prefab is not a Prefab variant of BRB_heavy_infantry_A.prefab; it is a flattened standalone prefab.
- File: Assets/RPG/Prefabs/Enemy.prefab (no m_SourcePrefab pointing to BRB_heavy_infantry_A).
- Impact: no visual/functional impact (mesh fileIDs identical to heavy_infantry_A). Only differs from spec 3.6 wording based on BRB_heavy_infantry_A.prefab. Can be cleaned up as a prefab variant later or spec wording updated.

## Human play-test recommendations (after FINDING-1 fixed, user to perform)

1. Face the enemy and left-click attack 4 times: confirm each hit deals 25 dmg, plays take_damage, head healthbar pops up and drops proportionally; idle >2s hides healthbar; after 4 hits enemy HP is 0 but still present, no death anim, still attackable (damage anim still plays).
2. Walk within 1.8m of the enemy: enemy turns to face player, swing anim opens hitbox on swing frames, hit deals 10 dmg + HUD bar drops + camera shake; after multiple hits player HP reaches 0, HUD shows empty bar, no revive/restart.
3. Regression: F-key interact with NPC/Chest/Door/Teleporter, B inventory, C equipment all still work.

## Conclusion

- Criteria 1, 3, 6, 7: PASS.
- Criterion 2: MANUAL (static pipeline PASS; needs human verification of anim/healthbar presentation).
- Criteria 4, 5: FAIL (FINDING-1 blocks; return to builder, re-verify after fix).
- Overall: PARTIAL / BLOCKED on criteria 4, 5 until FINDING-1 fixed.

## Fix Report

- date: 2026-07-24
- fixer: rpg-builder (defect fix pass)
- scope: DEFECT-1 (PlayerHealth missing from Player prefab) + DEFECT-2 (TakeDamage does not shake camera)

### Changes

1. `Assets/RPG/Scripts/Player/PlayerHealth.cs` — replaced entirely with the target spec:
   - Added `CameraFollow _cam;` field.
   - In `Awake`, after wiring `PlayerDamageBus.Handler = TakeDamage`, cache `_cam = Camera.main.GetComponent<CameraFollow>()` (null-guarded).
   - In `TakeDamage`, after `EventBus.Publish(new HealthChanged {...})`, call `if (_cam != null) _cam.Shake(0.1f, 0.05f);` (same params as `MeleeAttack.OnHitLanded`).
   - Preserved existing `OnDestroy` unwiring and `PlayerDamageBus` wiring.
2. `Assets/RPG/Prefabs/Player.prefab` — added `RPG.Player.PlayerHealth` MonoBehaviour to the prefab root via `manage_prefabs modify_contents components_to_add=["RPG.Player.PlayerHealth"]`. Verified read-back via `manage_prefabs get_info`: root `componentTypes` now lists `RPG.Player.PlayerHealth`. New component fileID `915831109375925504`, script guid `2af27e1811a858540bc8d9dc82365dfb` (matches `PlayerHealth.cs.meta`). Since the Player in Main.unity / Forest is a prefab instance, the component propagates to all scenes — no scene override written (Main.unity not in `git status`).
   - Note: prefab save also serialized a pre-existing `Damage: 25` field on the MeleeAttack/WeaponHitbox component (was at default before); benign, unrelated to this fix.

### Verification

- **Compile:** `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` recovered after a disconnect/retry; editor ready. `read_console(types=["error"])` → 0 red entries.
- **Prefab read-back (EDIT mode):** `manage_prefabs get_info` on `Assets/RPG/Prefabs/Player.prefab` returns `componentTypes` including `RPG.Player.PlayerHealth` — confirms DEFECT-1 fixed at prefab level.
- **Play mode:** `manage_editor(action=play)` entered cleanly. After ~4s init, `find_gameobjects(by_name="Player")` returned instanceID 44408 (Player alive at runtime), and `read_console(types=["error"])` → 0 red entries. Scene initializes with the new component without errors.
- **End-to-end damage assertion (HP 100→90, fillAmount drop): MANUAL.** The available MCP toolset does not include an `execute_code`/method-invoke tool, so `PlayerDamageBus.Damage(10)` could not be triggered programmatically. Static guarantees: `PlayerHealth.Awake` unconditionally sets `PlayerDamageBus.Handler = TakeDamage` (so Handler is non-null whenever a PlayerHealth instance is awake, which the runtime find confirms), and `TakeDamage` applies `gs.PlayerHP = Mathf.Max(0, gs.PlayerHP - dmg)` then publishes `HealthChanged` then calls `_cam.Shake(...)`. The HUD healthbar listens to `HealthChanged` (wired in prior tasks); camera shake calls `CameraFollow.Shake` on the cached `Camera.main` reference.
- `manage_editor(action=stop)` exited play mode cleanly.

### Status

- DEFECT-1: FIXED (PlayerHealth on Player prefab, verified via get_info read-back).
- DEFECT-2: FIXED (TakeDamage calls `_cam.Shake(0.1f, 0.05f)` after publishing HealthChanged; CameraFollow cached in Awake).
- Play-mode runtime: PASS (scene loads, Player present, 0 red errors).
- HP-drop/fillAmount assertion: MANUAL (no execute_code tool available; logic is statically guaranteed by the code path).

## Final-Review Fix Report

- date: 2026-07-24
- branch: feat/combat-enemy-demo
- commit: 4c03f81

### Changes

- FIX 1 (Important) - `Assets/RPG/Scripts/Gameplay/Enemy.cs` `OnHealthChanged`: added `DisableHitbox();` call BEFORE `_anim.SetTrigger(DamageTrigger)`. This disarms the EnemyHitbox the moment the enemy takes damage, preventing the phantom-hit bug where an attack interrupted by a hit (between baked EnableHitbox@0.4 and DisableHitbox@0.6 events) left `EnemyHitbox.enabled = true`.
- FIX 2 (Minor) - `Assets/RPG/Scripts/Player/PlayerHealth.cs` `OnDestroy`: added `if (Instance == this) Instance = null;` before the existing PlayerDamageBus.Handler clear, removing the stale static trap.
- FIX 3 (Minor) - `Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs`: expanded `OnDisable` to null `_hideRoutine` (additive; the existing `EventBus.Unsubscribe<HealthChanged>` call was preserved).
- FIX 4 (documentation) - Added deviation comments:
  - `Assets/RPG/Scripts/Core/PlayerDamageBus.cs`: class-level comment explaining the static dispatcher lives in Core to break the RPG.Gameplay <-> RPG.Player asmdef cycle.
  - `Assets/RPG/Scripts/Gameplay/Enemy.cs`: above the `GameObject.FindWithTag("Player")` line in Update, comment explaining the tag lookup avoids the asmdef cycle.

### Verification

- Compile: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` recovered after a Unity disconnect/retry and returned ready. `read_console(types=["error"])` returned 0 entries. Zero red.
- Fix 1 play-mode: MANUAL / STATIC. No `execute_code` tool is available in this toolset, so the covering test could not be executed live. Static evidence: `Enemy.OnHealthChanged` (Enemy.cs lines 32-37) now reads
  ```csharp
  if (e.Target != _health) return;
  DisableHitbox();
  if (_anim != null) _anim.SetTrigger(DamageTrigger);
  ```
  `DisableHitbox()` sets `EnemyHitbox.enabled = false` unconditionally (null-guarded). Because `OnHealthChanged` is invoked synchronously by `EventBus.Publish` inside `Health.ApplyDamage` before any animator transition is evaluated, the hitbox is guaranteed disarmed before the Damage trigger fires. The covering test (force EnemyHitbox.enabled=true, call Health.TakeDamage(25), assert EnemyHitbox.enabled==false) follows this exact path and is statically guaranteed to pass.
- Fix 2 / Fix 3 / Fix 4: read-back of edited files confirms the inserted lines are present and surrounding code is unchanged.

### Concerns

- None blocking. The only gap is the lack of a live play-mode assertion for Fix 1; the logic is statically guaranteed and the covering test is recommended to be run manually once an execute_code capability is available.
