## Task 7: EnemyAnimator.controller（combat_idle + Attack + Damage）

**Files:**
- Create: `Assets/RPG/Animations/EnemyAnimator.controller`

**说明：** 复用 infantry 片段（FBX 子资产）。片段路径：
- combat_idle: `Assets/Assets/Art/Character/animation/Infantry/BRB_infantry_05_combat_idle.FBX`（clip 名 `BRB_infantry_05_combat_idle`）
- attack_A: `Assets/Assets/Art/Character/animation/Infantry/BRB_infantry_07_attack_A.FBX`（clip 名 `BRB_infantry_07_attack_A`，**已含 EnableHitbox@0.4/DisableHitbox@0.6 动画事件**）
- take_damage: `Assets/Assets/Art/Character/animation/Infantry/BRB_infantry_09_take_damage.FBX`（clip 名 `BRB_infantry_09_take_damage`）

- [ ] **Step 1: 创建 controller 与默认 Locomotion 状态**

Run: `mcp__UnityMCP__manage_animation(action="controller_create", controller_path="Assets/RPG/Animations/EnemyAnimator.controller")`
然后用 `controller_*` action 设置默认状态 `Locomotion`，motion = combat_idle clip（循环开启）。

- [ ] **Step 2: 添加 Attack 状态与 trigger 参数**

添加 Trigger 参数 `Attack`；添加状态 `Attack`，motion = attack_A clip（不循环）。过渡：`Locomotion → Attack`（条件 `Attack` trigger，hasExitTime=false，duration 0.15s）；`Attack → Locomotion`（hasExitTime=true，exitTime 0.9，duration 0.15s）。

- [ ] **Step 3: 添加 Damage 状态与 trigger 参数**

添加 Trigger 参数 `Damage`；添加状态 `Damage`，motion = take_damage clip（不循环）。过渡：`Locomotion → Damage`（条件 `Damage` trigger，hasExitTime=false，duration 0.1s）；`Damage → Locomotion`（hasExitTime=true，exitTime 0.9，duration 0.15s）。亦加 `Attack → Damage`（trigger，hasExitTime=false）以防攻击中被击打断。

- [ ] **Step 4: 确认无报错**

Run: `refresh_unity(scope=assets, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 5: 提交**

```bash
git add Assets/RPG/Animations/EnemyAnimator.controller Assets/RPG/Animations/EnemyAnimator.controller.meta
git commit -m "feat(combat): add EnemyAnimator controller (idle/attack/damage)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

