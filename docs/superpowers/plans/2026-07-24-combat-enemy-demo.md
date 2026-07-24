# 攻击/受击/敌人演示功能 实现计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在主场景 Main.unity 中实现玩家攻击敌人（敌人扣血+受击动画+头顶血条）与敌人主动攻击玩家（玩家 HUD 扣血+震屏）的完整演示闭环。

**Architecture:** 轻量 `Health` 组件 + `HealthChanged` 事件总线事件构成统一伤害管线；敌人复用 `attack_A` 片段已烘焙的 `EnableHitbox/DisableHitbox` 动画事件驱动打击盒（与玩家同机制）；敌人定点待机+范围攻击 AI；头顶 World Space 血条受击闪现。

**Tech Stack:** Unity 2022 URP、C# MonoBehaviour、旧版 Input Manager、既有静态泛型 `EventBus`、Unity MCP（manage_script/script_apply_edits/manage_animation/manage_prefabs/manage_gameobject/manage_editor/manage_scene/read_console/refresh_unity）。

## Global Constraints

- 所有自产脚本放 `Assets/RPG/Scripts/` 下对应子目录，命名空间：`RPG.Gameplay`（Health/Enemy/EnemyHitboxTrigger/EnemyHealthBar）、`RPG.Player`（PlayerHealth）、`RPG.UI`（HUDPanel 改动）。
- 伤害值固定：玩家攻击 25，敌人攻击 10。敌人/玩家 MaxHP=100。
- 不做死亡逻辑：HP 到 0 后 `TakeDamage` 提前 return，不播 death、不销毁、不复活。
- 不新增 Layer、不动既有物理碰撞矩阵。打击盒全为 trigger、靠 tag 判定。
- 新增 Tag：`Enemy`。
- **验证标准（替代单测）**：每个脚本任务结束必须 `refresh_unity(compile=request, wait_for_ready=true)` + `read_console(types=[error])` 确认零红色编译错误；集成任务在 Play 模式按验收标准人工/MCP 验证。
- 不改动 `MeleeAttack.cs`、`GameState.cs`、`PlayerController.cs`、`CameraFollow.cs`、既有 `PlayerAnimator.controller`。
- 提交信息末尾附加 `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`。
- 设计依据：`docs/superpowers/specs/2026-07-24-combat-enemy-demo-design.md`。

---

## File Structure

| 文件 | 责任 | 任务 |
|---|---|---|
| `Assets/RPG/Scripts/Gameplay/Health.cs` | HP/MaxHP + TakeDamage + HealthChanged 事件 | Task 1 |
| `Assets/RPG/Scripts/Player/PlayerHealth.cs` | 桥接 GameState → HealthChanged，单例 | Task 2 |
| `Assets/RPG/Scripts/UI/HUDPanel.cs` | 改：订阅 HealthChanged 刷新玩家血条 | Task 2 |
| `Assets/RPG/Scripts/Player/WeaponHitbox.cs` | 改：OnTriggerEnter 增 Enemy 分支 + 新增 Enemy tag | Task 3 |
| `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs` | 敌人打击盒 trigger → 命中 Player 扣血 | Task 4 |
| `Assets/RPG/Scripts/Gameplay/Enemy.cs` | 定点 AI + EnableHitbox/DisableHitbox + 受击动画 | Task 5 |
| `Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs` | 头顶血条，受击闪现，2s 隐藏，billboard | Task 6 |
| `Assets/RPG/Animations/EnemyAnimator.controller` | combat_idle + Attack(trigger) + Damage(trigger) | Task 7 |
| `Assets/RPG/Prefabs/Enemy.prefab` | BRB_heavy_infantry_A + 全部组件 + 打击盒子物体 + 血条子物体 | Task 8 |
| `Assets/RPG/Scenes/Main.unity` | 放置 1 个敌人实例 | Task 9 |

---

## Task 1: Health 组件与 HealthChanged 事件

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/Health.cs`

**Interfaces:**
- Consumes: `RPG.Core.EventBus.Publish<T>(T)`（既有）
- Produces: `struct RPG.Gameplay.HealthChanged { Component Target; int HP; int MaxHP; }`；`class RPG.Gameplay.Health : MonoBehaviour`，`public int MaxHP`、`public int HP { get; }`、`public void TakeDamage(int)`

- [ ] **Step 1: 创建 Health.cs**

用 `mcp__UnityMCP__create_script`（path=`Assets/RPG/Scripts/Gameplay/Health.cs`）创建：

```csharp
using UnityEngine;
using RPG.Core;

namespace RPG.Gameplay
{
    public struct HealthChanged { public Component Target; public int HP; public int MaxHP; }

    public class Health : MonoBehaviour
    {
        public int MaxHP = 100;
        public int HP { get; private set; }

        void Awake() { HP = MaxHP; }

        public void TakeDamage(int dmg)
        {
            if (dmg <= 0 || HP <= 0) return;
            HP = Mathf.Max(0, HP - dmg);
            EventBus.Publish(new HealthChanged { Target = this, HP = HP, MaxHP = MaxHP });
        }
    }
}
```

- [ ] **Step 2: 编译并确认零红色**

Run: `mcp__UnityMCP__refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` 然后 `mcp__UnityMCP__read_console(types=["error"])`
Expected: console 无 error（Health.cs 仅依赖既有 EventBus/UnityEngine）

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/Health.cs Assets/RPG/Scripts/Gameplay/Health.cs.meta
git commit -m "feat(combat): add Health component and HealthChanged event

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 2: PlayerHealth 桥接 + HUDPanel 订阅刷新

**Files:**
- Create: `Assets/RPG/Scripts/Player/PlayerHealth.cs`
- Modify: `Assets/RPG/Scripts/UI/HUDPanel.cs`（整文件替换）

**Interfaces:**
- Consumes: `RPG.Gameplay.HealthChanged`（Task 1）、`RPG.Core.GameState.Instance.PlayerHP/PlayerMaxHP`（既有）、`RPG.Core.EventBus`（既有）
- Produces: `class RPG.Player.PlayerHealth : MonoBehaviour`，`public static PlayerHealth Instance`、`public void TakeDamage(int)`

- [ ] **Step 1: 创建 PlayerHealth.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Player/PlayerHealth.cs`）：

```csharp
using UnityEngine;
using RPG.Core;
using RPG.Gameplay;

namespace RPG.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        public static PlayerHealth Instance { get; private set; }

        void Awake() { Instance = this; }

        public void TakeDamage(int dmg)
        {
            var gs = GameState.Instance;
            if (gs == null || gs.PlayerHP <= 0) return;
            gs.PlayerHP = Mathf.Max(0, gs.PlayerHP - dmg);
            EventBus.Publish(new HealthChanged { Target = this, HP = gs.PlayerHP, MaxHP = gs.PlayerMaxHP });
        }
    }
}
```

- [ ] **Step 2: 替换 HUDPanel.cs**

用 `create_script` 覆盖或 `script_apply_edits` 整体替换为：

```csharp
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.Core;
using RPG.Interaction;
using RPG.Player;
using RPG.Gameplay;

namespace RPG.UI
{
    public class HUDPanel : MonoBehaviour
    {
        public Image HealthFill;
        public TMP_Text PlayerName;
        public TMP_Text HintText;

        void Start()
        {
            PlayerName.text = "旅行者";
            EventBus.Subscribe<InteractHintChanged>(OnHint);
            EventBus.Subscribe<HealthChanged>(OnHealthChanged);
            UpdateHealth();
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<InteractHintChanged>(OnHint);
            EventBus.Unsubscribe<HealthChanged>(OnHealthChanged);
        }

        void OnHint(InteractHintChanged e) { HintText.text = e.Hint; }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target is PlayerHealth) UpdateHealth();
        }

        public void UpdateHealth()
        {
            HealthFill.fillAmount = (float)GameState.Instance.PlayerHP / GameState.Instance.PlayerMaxHP;
        }
    }
}
```

- [ ] **Step 3: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/Player/PlayerHealth.cs Assets/RPG/Scripts/Player/PlayerHealth.cs.meta Assets/RPG/Scripts/UI/HUDPanel.cs
git commit -m "feat(combat): add PlayerHealth bridge, HUD subscribes to HealthChanged

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 3: WeaponHitbox 命中敌人 + 新增 Enemy tag

**Files:**
- Modify: `Assets/RPG/Scripts/Player/WeaponHitbox.cs`（OnTriggerEnter 方法替换）

**Interfaces:**
- Consumes: `RPG.Gameplay.Health.TakeDamage(int)`（Task 1）、既有 `MeleeAttack.OnHitLanded(Vector3)`
- Produces: 无新公开接口

- [ ] **Step 1: 新增 Enemy tag**

Run: `mcp__UnityMCP__manage_editor(action="add_tag", tag_name="Enemy")`
Expected: 成功（若已存在则忽略错误）

- [ ] **Step 2: 替换 WeaponHitbox.OnTriggerEnter**

用 `script_apply_edits`（name=`WeaponHitbox`, path=`Assets/RPG/Scripts/Player`）op=`replace_method`，className=`WeaponHitbox`, methodName=`OnTriggerEnter`，replacement：

```csharp
void OnTriggerEnter(Collider other)
{
    if (_owner == null) return;
    if (other.CompareTag("Enemy"))
    {
        var hp = other.GetComponentInParent<RPG.Gameplay.Health>();
        if (hp != null) hp.TakeDamage(Damage);
        _owner.OnHitLanded(other.ClosestPoint(transform.position));
        return;
    }
    if (other.CompareTag("Interactable") || other.CompareTag("NPC"))
        _owner.OnHitLanded(other.ClosestPoint(transform.position));
}
```

并在类中新增字段（用 `anchor_insert` 在 `public BoxCollider HitBox;` 之后插入）：

```csharp
public int Damage = 25;
```

> 完整 WeaponHitbox.cs 顶部需 `using RPG.Gameplay;` 不必要——用全限定名 `RPG.Gameplay.Health`。其余 using 保持原样。

- [ ] **Step 3: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scripts/Player/WeaponHitbox.cs Assets/ProjectSettings/TagManager.asset
git commit -m "feat(combat): WeaponHitbox damages Enemy tag targets; add Enemy tag

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 4: EnemyHitboxTrigger（敌人打击盒命中玩家）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs`

**Interfaces:**
- Consumes: `RPG.Player.PlayerHealth.Instance.TakeDamage(int)`（Task 2）
- Produces: `class RPG.Gameplay.EnemyHitboxTrigger : MonoBehaviour`，`public int Damage = 10`

- [ ] **Step 1: 创建 EnemyHitboxTrigger.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs`）：

```csharp
using UnityEngine;
using RPG.Player;

namespace RPG.Gameplay
{
    public class EnemyHitboxTrigger : MonoBehaviour
    {
        public int Damage = 10;

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.TakeDamage(Damage);
        }
    }
}
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs.meta
git commit -m "feat(combat): add EnemyHitboxTrigger to damage player on hit

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 5: Enemy（定点 AI + 动画事件打击盒 + 受击反应）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/Enemy.cs`

**Interfaces:**
- Consumes: `RPG.Gameplay.HealthChanged`/`RPG.Gameplay.Health`（Task 1）、`RPG.Player.PlayerController.Instance.transform`（既有）、`RPG.Core.EventBus`（既有）、`UnityEngine.Animator`
- Produces: `class RPG.Gameplay.Enemy : MonoBehaviour`，公开字段 `DetectRange/AttackRange/AttackCooldown/EnemyHitbox/TurnSpeed`，公开方法 `EnableHitbox()`/`DisableHitbox()`（供 attack_A 片段已烘焙的动画事件调用）

- [ ] **Step 1: 创建 Enemy.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/Enemy.cs`）：

```csharp
using UnityEngine;
using RPG.Core;
using RPG.Player;

namespace RPG.Gameplay
{
    public class Enemy : MonoBehaviour
    {
        public float DetectRange = 8f;
        public float AttackRange = 1.8f;
        public float AttackCooldown = 1.5f;
        public float TurnSpeed = 8f;
        public BoxCollider EnemyHitbox;

        Animator _anim;
        Health _health;
        Transform _player;
        float _cd;

        static readonly int DamageTrigger = Animator.StringToHash("Damage");
        static readonly int AttackTrigger = Animator.StringToHash("Attack");

        void Awake()
        {
            _anim = GetComponent<Animator>();
            _health = GetComponent<Health>();
            if (EnemyHitbox != null) EnemyHitbox.enabled = false;
        }

        void OnEnable()  { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            if (_anim != null) _anim.SetTrigger(DamageTrigger);
        }

        void Update()
        {
            if (PlayerController.Instance == null) return;
            if (_player == null) _player = PlayerController.Instance.transform;

            _cd -= Time.deltaTime;
            float d = HorizontalDistance(_player.position);

            if (d <= DetectRange)
            {
                FacePlayer();
                if (d <= AttackRange && _cd <= 0f)
                {
                    if (_anim != null) _anim.SetTrigger(AttackTrigger);
                    _cd = AttackCooldown;
                }
            }
        }

        float HorizontalDistance(Vector3 p)
        {
            Vector3 a = transform.position; a.y = 0f;
            Vector3 b = p; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        void FacePlayer()
        {
            Vector3 p = _player.position; p.y = transform.position.y;
            Vector3 dir = p - transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                var target = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, TurnSpeed * Time.deltaTime);
            }
        }

        // 由 attack_A 片段已烘焙的动画事件（EnableHitbox@0.4 / DisableHitbox@0.6）调用
        public void EnableHitbox()  { if (EnemyHitbox != null) EnemyHitbox.enabled = true; }
        public void DisableHitbox() { if (EnemyHitbox != null) EnemyHitbox.enabled = false; }
    }
}
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/Enemy.cs Assets/RPG/Scripts/Gameplay/Enemy.cs.meta
git commit -m "feat(combat): add Enemy AI (idle+range attack) reusing attack_A anim events

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 6: EnemyHealthBar（头顶血条，受击闪现）

**Files:**
- Create: `Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs`

**Interfaces:**
- Consumes: `RPG.Gameplay.HealthChanged`（Task 1）、`Component.GetComponentInParent<Health>()`、`UnityEngine.UI.Image`、`UnityEngine.Canvas`
- Produces: `class RPG.Gameplay.EnemyHealthBar : MonoBehaviour`，公开字段 `Fill`(Image)、`HideDelay`(float)

- [ ] **Step 1: 创建 EnemyHealthBar.cs**

用 `create_script`（path=`Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs`）：

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.Gameplay
{
    public class EnemyHealthBar : MonoBehaviour
    {
        public Image Fill;
        public float HideDelay = 2f;

        Health _health;
        Canvas _canvas;
        Coroutine _hideRoutine;

        void Awake()
        {
            _canvas = GetComponentInChildren<Canvas>();
            _health = GetComponentInParent<Health>();
            if (Fill != null) Fill.fillAmount = 1f;
            SetVisible(false);
        }

        void OnEnable()  { EventBus.Subscribe<HealthChanged>(OnHealthChanged); }
        void OnDisable() { EventBus.Unsubscribe<HealthChanged>(OnHealthChanged); }

        void OnHealthChanged(HealthChanged e)
        {
            if (e.Target != _health) return;
            if (Fill != null) Fill.fillAmount = (float)e.HP / e.MaxHP;
            SetVisible(true);
            if (_hideRoutine != null) StopCoroutine(_hideRoutine);
            _hideRoutine = StartCoroutine(HideAfter());
        }

        IEnumerator HideAfter()
        {
            yield return new WaitForSeconds(HideDelay);
            SetVisible(false);
            _hideRoutine = null;
        }

        void SetVisible(bool v)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(v);
        }

        void LateUpdate()
        {
            if (_canvas == null || !_canvas.gameObject.activeSelf) return;
            if (Camera.main != null)
            {
                Vector3 dir = Camera.main.transform.position - _canvas.transform.position;
                if (dir.sqrMagnitude > 0.0001f)
                    _canvas.transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
```

- [ ] **Step 2: 编译并确认零红色**

Run: `refresh_unity(scope=scripts, compile=request, wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 3: 提交**

```bash
git add Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs Assets/RPG/Scripts/Gameplay/EnemyHealthBar.cs.meta
git commit -m "feat(combat): add EnemyHealthBar (hit-popup, billboard, 2s hide)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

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

## Task 9: 主场景放置敌人

**Files:**
- Modify: `Assets/RPG/Scenes/Main.unity`

- [ ] **Step 1: 定位玩家出生点**

用 `find_gameobjects(search_method="by_name", search_term="SpawnPoint")` 或读取 Player 当前位置，确定放置基准。

- [ ] **Step 2: 实例化 Enemy 到主场景**

用 `manage_gameobject(action="create", ...)` 或 `manage_scene` 在 `Main.unity` 中实例化 `Assets/RPG/Prefabs/Enemy.prefab`，位置 = 玩家出生点前方 5–6m（如 Player 位置 + forward*6），旋转面向玩家。

- [ ] **Step 3: 保存场景**

Run: `manage_scene(action="save")` 然后 `refresh_unity(wait_for_ready=true)` + `read_console(types=["error"])`
Expected: 无 error

- [ ] **Step 4: 提交**

```bash
git add Assets/RPG/Scenes/Main.unity
git commit -m "feat(combat): place Enemy instance in Main scene

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Task 10: 集成验收（rpg-reviewer）

**Files:** 无（仅验证）

- [ ] **Step 1: Play 模式启动**

Run: `manage_editor(action="play")`，等待数秒后 `read_console(types=["error"])`。Expected: 无 error。

- [ ] **Step 2: 验收玩家攻击敌人**

（MCP 或人工）让玩家面向敌人左键攻击 4 次：
- 每次命中敌人扣血 25、播 `take_damage` 动画、头顶血条闪现并按比例下降。
- 无伤害 2s 后血条隐藏。
- 4 次后敌人血量 0，不死亡/不销毁，继续可被攻击。
Run: `read_console(types=["error"])` Expected: 无 error。

- [ ] **Step 3: 验收敌人攻击玩家**

让玩家靠近敌人 ≤1.8m：
- 敌人转身面向玩家、挥砍动画在挥砍帧开启打击盒、命中玩家扣血 10/次 + HUD 血条下降 + 震屏。
- 玩家血量到 0 后 HUD 显示空血条、不复活不重启。
Run: `read_console(types=["error"])` Expected: 无 error。

- [ ] **Step 4: 回归验证既有功能**

确认 Interactable/NPC 命中、背包(B)、换装(C)仍正常，未被本改动破坏。`manage_editor(action="stop")`。

- [ ] **Step 5: 验收通过后提交（如有场景/预制体微调）**

```bash
git add -A
git commit -m "chore(combat): final verification tweaks

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```
（若无改动则跳过本步）

---

## Self-Review

**1. Spec coverage：** 逐条对照 spec §3/§6：
- §3.1 Health → Task 1 ✓
- §3.2 PlayerHealth + HUDPanel 订阅 → Task 2 ✓
- §3.3 WeaponHitbox Enemy 分支 + Enemy tag → Task 3 ✓
- §3.4 Enemy 受击动画 + EnemyHealthBar → Task 5 + Task 6 ✓
- §3.5 敌人 AI + 复用动画事件 + EnemyHitboxTrigger + EnemyAnimator → Task 4/5/7 ✓
- §3.6 Enemy.prefab + 场景放置 → Task 8/9 ✓
- 验收标准 1–7 → Task 10 ✓

**2. Placeholder scan：** 无 TBD/TODO；每个代码步骤含完整代码；命令含期望输出。

**3. Type consistency：** `HealthChanged.Target`/`HP`/`MaxHP`、`Health.TakeDamage(int)`、`PlayerHealth.Instance.TakeDamage(int)`、`Enemy.EnableHitbox()/DisableHitbox()`、`EnemyHitboxTrigger.Damage`、`EnemyHealthBar.Fill` 在各任务间命名一致；动画 trigger 名 `Attack`/`Damage` 与 Enemy.cs 的 `Animator.StringToHash` 一致；`HealthChanged` 过滤分别用 `e.Target is PlayerHealth`（HUD）与 `e.Target != _health`（Enemy/EnemyHealthBar），无冲突。
