# Task 7 Report: EnemyAnimator.controller (combat_idle + Attack + Damage)

## Status: DONE

## Commits
- `d2d84c1` feat(combat): add EnemyAnimator controller (idle/attack/damage)
  (on branch `feat/combat-enemy-demo`)

## Deliverable
`Assets/RPG/Animations/EnemyAnimator.controller`

## Implementation

Created via `manage_animation` (`controller_*` actions). The `add_state` action uses
`AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath)` which resolves FBX sub-asset
clips correctly (same mechanism used by the existing `NPCAnimator.controller`).

### Parameters (2 triggers, names exact-match Enemy.cs expectations)
- `Attack` (Trigger)
- `Damage` (Trigger)

### States (3)
| State | Motion (clip sub-asset) | Loop | Default |
|-------|-------------------------|------|---------|
| Locomotion | BRB_infantry_05_combat_idle | loopTime=1 (FBX import) | yes |
| Attack | BRB_infantry_07_attack_A | non-loop | no |
| Damage | BRB_infantry_09_take_damage | non-loop | no |

### Transitions (5)
| From | To | Condition | hasExitTime | exitTime | duration |
|------|----|-----------|-------------|----------|----------|
| Locomotion | Attack | Attack (If) | false | - | 0.15 |
| Attack | Locomotion | - | true | 0.9 | 0.15 |
| Locomotion | Damage | Damage (If) | false | - | 0.10 |
| Damage | Locomotion | - | true | 0.9 | 0.15 |
| Attack | Damage | Damage (If) | false | - | 0.10 |

The Attack->Damage transition allows a hit to interrupt an attack.

## Verification

### Contents read back via `manage_animation controller_get_info` (not trusted on silent success)
The read-back returned the full structure, confirming:
- `parameterCount: 2` — Attack (Trigger), Damage (Trigger)
- `stateCount: 3` — Locomotion (isDefault=true, motionName=BRB_infantry_05_combat_idle),
  Attack (motionName=BRB_infantry_07_attack_A), Damage (motionName=BRB_infantry_09_take_damage)
- All 5 transitions present with correct destination/conditions/exitTime/duration.

This is the load-bearing verification: a fresh `AssetDatabase.LoadAssetAtPath` +
serialization introspection, not just the write call's return value.

### attack_A baked events confirmed intact
`BRB_infantry_07_attack_A.FBX.meta` still contains the AnimationEvents:
- `time: 0.4, functionName: EnableHitbox`
- `time: 0.6, functionName: DisableHitbox`
The clip was used as-is (not modified); these events will fire on the enemy's
`Enemy.cs` `EnableHitbox()`/`DisableHitbox()` methods during the Attack state.

### combat_idle loop confirmed
`BRB_infantry_05_combat_idle.FBX.meta` has `loopTime: 1` in import settings, so the
Locomotion state loops without additional state-level configuration.

### Console / refresh
- `refresh_unity(scope=assets, wait_for_ready=true)` -> success, resulting_state idle.
- `read_console(types=["error"], count=50)` -> 0 entries.

### Note on Play verification
A live Play-mode verification requires an enemy GameObject with Animator + Enemy.cs +
a rigged infantry mesh in the scene; that scene setup is outside this task's file
scope (controller asset only). The controller's structural correctness was verified
by reading back the serialized state machine via the Unity API.

## Self-review
- [x] Params named exactly `Attack` and `Damage` (Enemy.cs uses
  `Animator.StringToHash("Attack")/("Damage")`).
- [x] attack_A clip used as Attack state motion so its baked
  EnableHitbox@0.4 / DisableHitbox@0.6 events fire on the enemy.
- [x] Locomotion is the default state with combat_idle (loop).
- [x] Attack->Damage interrupt transition present.
- [x] No errors in console after refresh.
- [x] Controller + .meta committed; other modified files left unstaged.

## Concerns
None.
