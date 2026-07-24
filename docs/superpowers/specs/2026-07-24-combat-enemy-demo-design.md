# 攻击/受击/敌人演示功能设计

- 日期：2026-07-24
- 状态：已批准（待复核）
- 范围：在主场景 Main.unity 中实现玩家攻击敌人、敌人受击反应、敌人头顶血条，以及敌人主动攻击玩家使玩家掉血的完整演示闭环

## 1. 背景与现有资产盘点

### 已有
- **玩家攻击**：`MeleeAttack`（左键 → Animator Trigger "Attack"）+ `WeaponHitbox`（手部 trigger 碰撞体，动画事件开关）。但 `WeaponHitbox.OnTriggerEnter` 只判 `Interactable`/`NPC` tag，调用 `OnHitLanded`（音效+震屏），**不施加任何伤害**。
- **玩家血量**：`GameState.PlayerHP/PlayerMaxHP`（100/100）为真源；`HUDPanel.HealthFill.fillAmount` 读取它，但 `UpdateHealth()` 仅在 `Start()` 调一次，**没有任何东西扣玩家血**。
- **敌人**：不存在。无伤害管线、无受击反应、无敌人血条。
- **动画资产**：infantry 系列自带 `idle`/`combat_idle`/`attack_A`/`attack_B`/`take_damage`/`death_A`/`death_B` 片段。
- **可复用模型**：`BRB_heavy_infantry_A.prefab`（与玩家 `BRB_worker` 视觉区分）。

### 关键发现：动画事件烘焙在共享 FBX 片段里
玩家攻击的 `EnableHitbox`(time 0.4)/`DisableHitbox`(time 0.6) 事件**烘焙在 `BRB_infantry_07_attack_A.FBX.meta` 的片段导入设置中**（非 controller、非独立 .anim）。事件按方法名在 Animator 所在 GameObject 的组件上调用。

**结论**：敌人只要复用同一 `attack_A` 片段，并在根上提供同名 `EnableHitbox()`/`DisableHitbox()` 方法，即可用**完全相同的机制**驱动敌人打击盒——无需在敌人 Animator 里手工添加动画事件。

## 2. 决策

1. **伤害管线**：新增轻量 `Health` 组件 + `HealthChanged` 事件总线事件（方案 A，非 IDamageable 抽象，避免过度设计）。
2. **玩家血量真源**：保持 `GameState.PlayerHP/PlayerMaxHP`，用 `PlayerHealth` 桥接组件发 `HealthChanged`，`HUDPanel` 改为订阅刷新。
3. **敌人攻击伤害落地**：动画事件驱动——复用 `attack_A` 片段已烘焙的 `EnableHitbox/DisableHitbox` 事件，敌人根实现同名方法开关手部打击盒。
4. **敌人 AI**：定点待机 + 范围攻击，不移动、不追击。玩家进入检测范围转身面向，进入攻击范围挥砍。
5. **受击反应**：仅动画（`take_damage` 片段）+ 血条扣血。玩家受击 = HUD 扣血 + 既有震屏。无击退、无无敌帧。
6. **敌人血条**：头顶 World Space 血条，受击闪现，无伤害 2s 隐藏。
7. **死亡**：不做。敌人和玩家血量可降到 0，不播 death、不销毁、不复活，便于重复演示。
8. **伤害值**：玩家每次攻击 25（4 击清空 100）；敌人每次攻击 10（玩家 100 血）。
9. **物理矩阵**：不新增 Layer、不动既有碰撞矩阵。打击盒全为 trigger、靠 tag 判定。

## 3. 设计

### 3.1 伤害管线 — `Health.cs`
新增 `RPG.Gameplay` 命名空间。挂在敌人根与玩家根（玩家通过 `PlayerHealth` 间接复用事件）。

```csharp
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
```

- **敌人**：`Health(MaxHP=100)` 直接挂敌人根。受击 → 扣血 → 发事件 → 头顶血条与受击动画订阅。
- **HP==0**：`TakeDamage` 提前 return（不再扣），但敌人不销毁、不播 death，继续可被攻击（动画仍播 damage）。即血量到底后伤害无效，演示可重复。

### 3.2 玩家血量桥接 — `PlayerHealth.cs`
玩家血量真源仍是 `GameState`（HUD 已读）。新增桥接组件挂玩家根：

```csharp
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
```

- 伤害值 10 配置在敌人侧（`EnemyHitboxTrigger.Damage`），`PlayerHealth.TakeDamage` 接收任意值。
- `HUDPanel` 改为订阅 `HealthChanged`，按 `Target is PlayerHealth` 过滤玩家刷新（敌人的 `HealthChanged` 不影响 HUD）。
- 玩家 HP==0：`TakeDamage` return，HUD 显示空血条，不复活不重启。

### 3.3 玩家攻击命中敌人 — `WeaponHitbox.cs` 改动
`OnTriggerEnter` 增 `Enemy` tag 分支：

```csharp
void OnTriggerEnter(Collider other)
{
    if (_owner == null) return;
    if (other.CompareTag("Enemy"))
    {
        var hp = other.GetComponentInParent<Health>();
        if (hp != null) hp.TakeDamage(25); // 玩家伤害 25
        _owner.OnHitLanded(other.ClosestPoint(transform.position));
        return;
    }
    if (other.CompareTag("Interactable") || other.CompareTag("NPC"))
        _owner.OnHitLanded(other.ClosestPoint(transform.position));
}
```

新增 `Enemy` tag。命中敌人 → `GetComponentInParent<Health>` → `TakeDamage(25)` + 既有音效/震屏。`MeleeAttack` 不改动。

### 3.4 敌人受击反应 + 头顶血条

**`Enemy.cs`**（敌人根）订阅 `HealthChanged`，`Target==自身 Health` 时：
1. `Animator.SetTrigger("Damage")` → 播 `take_damage`，播完自动回 idle。
2. 通知头顶血条显血。

**`EnemyHealthBar.cs`**（敌人根下 World Space Canvas 子物体）：
- 两层 `Image`（BG + Fill）。初始 `gameObject.SetActive(false)`。
- 订阅 `HealthChanged` 且 `Target` 属于同根 `Health` → `SetActive(true)`、`Fill.fillAmount = HP/MaxHP`、重启 2s 隐藏协程。
- billboard：每帧 `LateUpdate` 朝向 `Camera.main`（仅当 active）。
- 零 Update 轮询血量；事件驱动。

### 3.5 敌人攻击玩家（动画事件驱动）

**`Enemy.cs` AI（定点待机 + 范围攻击，不移动）**，`Update`：
1. 与玩家水平距离 `d`。
2. `d <= DetectRange(8m)` → Slerp 转身面向玩家（复用 `PlayerController` 转向风格）。
3. `d <= AttackRange(1.8m)` 且 `_cd <= 0` → `Animator.SetTrigger("Attack")` + `_cd = AttackCooldown(1.5s)`。
4. `_cd -= Time.deltaTime`。脱战不回原位（定点）。

**伤害落地（复用动画事件）**：敌人 Animator 的 Attack 状态用 `BRB_infantry_07_attack_A` 片段（自带 `EnableHitbox@0.4`/`DisableHitbox@0.6` 事件）。事件调用敌人根同名方法：

```csharp
public BoxCollider EnemyHitbox; // 手部子物体上的 trigger 碰撞体
public void EnableHitbox()  { if (EnemyHitbox != null) EnemyHitbox.enabled = true; }
public void DisableHitbox() { if (EnemyHitbox != null) EnemyHitbox.enabled = false; }
```

**`EnemyHitboxTrigger.cs`**（挂在 `EnemyHitbox` 子物体上）：`public int Damage = 10;`，`OnTriggerEnter` 命中 `Player` tag → `PlayerHealth.Instance.TakeDamage(Damage)`。打击盒平时 `enabled=false`，仅挥砍帧 0.4–0.6s 开启 → 与玩家同机制，打击感一致、不隔空伤害。

**敌人 Animator**：新建 `EnemyAnimator.controller`：
- 状态：`Locomotion`（combat_idle 循环）⇄ `Attack`（Trigger 驱动，播 `attack_A`，无退出时间回 Locomotion）⇄ `Damage`（Trigger 驱动，播 `take_damage`，回 Locomotion）。
- 参数：`Attack`、`Damage`（均 Trigger）。
- 不需要手工加动画事件——复用 FBX 片段已烘焙的 `EnableHitbox/DisableHitbox`。

### 3.6 敌人预制体与场景放置

**`Enemy.prefab`**（`Assets/RPG/Prefabs/Enemy.prefab`，基于 `BRB_heavy_infantry_A`）：
- 根：`Enemy` tag + `Enemy` 组件（DetectRange/AttackRange/AttackCooldown + `EnemyHitbox` 引用）+ `Health(MaxHP=100)` + `Animator`(`EnemyAnimator.controller`)。
- 手部骨骼子物体下挂 `EnemyHitbox` 子物体：`BoxCollider(isTrigger=true, enabled=false)` + `EnemyHitboxTrigger` 脚本。
- 头顶挂 `EnemyHealthBar` 子物体（World Space Canvas，BG+Fill，初始隐藏）。

**主场景 `Main.unity`**：玩家出生点前方 5–6m 放 1 个敌人实例，面向玩家。

**Layer/物理矩阵**：敌人挂 Default 层。不新增 Layer，不动既有碰撞矩阵（打击盒全 trigger、靠 tag 判定）。

## 4. 数据流

```
玩家左键 → MeleeAttack → Animator Attack 触发
  → attack_A 片段事件 EnableHitbox@0.4 / DisableHitbox@0.6
  → WeaponHitbox 打击盒开启
  → OnTriggerEnter 命中 Enemy tag
  → enemy.Health.TakeDamage(25)
  → EventBus: HealthChanged{Target=enemy.Health}
  → Enemy: Animator.SetTrigger("Damage") 播 take_damage
  → EnemyHealthBar: 显现 + Fill 下降 + 2s 隐藏

玩家靠近敌人 ≤1.8m
  → Enemy.Update: SetTrigger("Attack") + 冷却
  → attack_A 片段事件 EnableHitbox@0.4 / DisableHitbox@0.6
  → EnemyHitbox 打击盒开启
  → EnemyHitboxTrigger.OnTriggerEnter 命中 Player tag
  → PlayerHealth.TakeDamage(10)
  → EventBus: HealthChanged{Target=PlayerHealth}
  → HUDPanel: HealthFill 下降 + CameraFollow.Shake 震屏
```

## 5. 涉及文件

**新增**
| 文件 | 说明 |
|---|---|
| `Assets/RPG/Scripts/Gameplay/Health.cs` | HP/MaxHP + TakeDamage + HealthChanged 事件 |
| `Assets/RPG/Scripts/Player/PlayerHealth.cs` | 桥接 GameState → HealthChanged，单例 Instance |
| `Assets/RPG/Scripts/Gameplay/Enemy.cs` | 定点 AI + EnableHitbox/DisableHitbox + 受击动画 |
| `Assets/RPG/Scripts/Gameplay/EnemyHitboxTrigger.cs` | 敌人打击盒 trigger → 命中 Player 扣血 |
| `Assets/RPG/Scripts/UI/EnemyHealthBar.cs` | 头顶血条，受击闪现，2s 隐藏，billboard |
| `Assets/RPG/Animations/EnemyAnimator.controller` | idle + Attack(trigger) + Damage(trigger) |
| `Assets/RPG/Prefabs/Enemy.prefab` | BRB_heavy_infantry_A + 上述组件 |

**改动**
| 文件 | 改动 |
|---|---|
| `Assets/RPG/Scripts/Player/WeaponHitbox.cs` | OnTriggerEnter 增 Enemy tag 分支 → Health.TakeDamage(25) |
| `Assets/RPG/Scripts/UI/HUDPanel.cs` | Start 订阅 HealthChanged，按 Target 过滤玩家；去掉只调一次的 UpdateHealth |
| `Assets/RPG/Scripts/Core/GameState.cs` | 不变（仍玩家血量真源） |

**新增 Tag**：`Enemy`

## 6. 验收标准

1. 主场景进入：前方 5–6m 处 1 个 BRB_heavy_infantry_A 敌人定点待机（combat_idle）。
2. 左键攻击命中敌人：敌人扣血 25/次 + 播 `take_damage` 动画 + 头顶血条闪现并按比例下降；无伤害 2s 后血条隐藏。
3. 敌人血量降到 0：不死亡、不销毁、不播 death，继续可被攻击（演示可重复）。
4. 玩家靠近敌人 1.8m 内：敌人转身面向玩家，挥砍动画在挥砍帧开启打击盒，命中玩家扣血 10/次 + HUD 血条下降 + 震屏。
5. 玩家血量降到 0：HUD 显示空血条，不复活不重启。
6. 攻击/受击与既有 Interactable/NPC 命中、背包、换装功能互不干扰。
7. Play 模式 Console 零红色错误。

## 7. 不在范围内

- 敌人移动/追击寻路。
- 死亡动画与销毁、玩家复活、玩家重启。
- 玩家无敌帧/击退、敌人击退。
- 多敌人、敌人之间仇恨/群体行为。
- 数值平衡、难度曲线（伤害值固定 25/10）。
