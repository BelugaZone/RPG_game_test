## Task 8: Enemy.prefab 组装

**Files:**
- Create: `Assets/RPG/Prefabs/Enemy.prefab`（基于 `Assets/Assets/Art/Character/Prefabs/BRB_heavy_infantry_A.prefab`）

**目标结构：**
```
Enemy (tag=Enemy)
├─ Animator(runtimeAnimatorController=EnemyAnimator.controller)
├─ Health(MaxHP=100)
├─ Enemy(DetectRange=8, AttackRange=1.8, AttackCooldown=1.5, EnemyHitbox→引用)
├─ CapsuleCollider(isTrigger=true, 作为可命中体积, tag 由根继承=Enemy)
├─ EnemyHealthBar 子物体（World Space Canvas: BG Image + Fill Image）
└─ <右手骨骼>/EnemyHitbox 子物体
   ├─ BoxCollider(isTrigger=true, enabled=false)
   └─ EnemyHitboxTrigger(Damage=10)
```

- [ ] **Step 1: 定位右手骨骼**

用 `manage_prefabs(action="get_hierarchy", prefab_path="Assets/Assets/Art/Character/Prefabs/BRB_heavy_infantry_A.prefab")` 或 `find_gameobjects` 找到右手骨骼节点名（BRB 骨架常见为 `Bip001 R Hand` 或 `R_hand_container` 之类；以实际层级为准）。

- [ ] **Step 2: 从 BRB_heavy_infantry_A 创建 Enemy.prefab**

用 `manage_prefabs(action="create_from_gameobject")` 或 `manage_asset(action="duplicate")` 把 `BRB_heavy_infantry_A.prefab` 复制为 `Assets/RPG/Prefabs/Enemy.prefab`。

- [ ] **Step 3: 设置根组件**

用 `manage_prefabs(action="modify_contents", prefab_path="Assets/RPG/Prefabs/Enemy.prefab")`：
- 根 tag 设为 `Enemy`。
- 确保 `Animator` 组件存在，`runtimeAnimatorController` = `Assets/RPG/Animations/EnemyAnimator.controller`。
- 添加组件 `Health`，`MaxHP=100`。
- 添加组件 `Enemy`，字段 `DetectRange=8`、`AttackRange=1.8`、`AttackCooldown=1.5`、`TurnSpeed=8`（`EnemyHitbox` 引用在 Step 5 后回填）。
- 添加 `CapsuleCollider`：`isTrigger=true`，center/height 覆盖躯干（如 center=(0,1,0), height=2, radius=0.4）。

- [ ] **Step 4: 创建 EnemyHitbox 子物体（敌人打击盒）**

用 `manage_prefabs(action="modify_contents", create_child=...)` 在右手骨骼下添加子物体 `EnemyHitbox`：
- `BoxCollider(isTrigger=true, enabled=false)`，size 覆盖挥砍范围（如 size=(0.6,0.6,0.8)）。
- 组件 `EnemyHitboxTrigger`，`Damage=10`。

- [ ] **Step 5: 创建 EnemyHealthBar 子物体（头顶血条）**

在根下添加子物体 `EnemyHealthBar`：
- World Space `Canvas`（`renderMode=World`，width/height≈1×0.15，缩放 0.01，position 在头顶 y+2.2）。
- Canvas 下两个 `Image`：`BG`（全宽，颜色深灰）、`Fill`（`rectTransform` 锚左，`imageType=Filled, fillMethod=Horizontal, fillAmount=1`，颜色红）。
- 在 `EnemyHealthBar` 节点挂 `EnemyHealthBar` 脚本，`Fill` 字段引用 `Fill` Image。

- [ ] **Step 6: 回填 Enemy.EnemyHitbox 引用**

`Enemy` 组件的 `EnemyHitbox` 字段引用 Step 4 的 `EnemyHitbox` 子物体的 `BoxCollider`。

- [ ] **Step 7: 保存预制体并验证**

Run: `refresh_unity(scope=assets, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error；预制体在 Project 窗口可见。

- [ ] **Step 8: 提交**

```bash
git add Assets/RPG/Prefabs/Enemy.prefab Assets/RPG/Prefabs/Enemy.prefab.meta
git commit -m "feat(combat): assemble Enemy prefab from BRB_heavy_infantry_A

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

