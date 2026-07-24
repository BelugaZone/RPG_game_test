# 换装系统重构设计

- 日期：2026-07-24
- 状态：已批准（待复核）
- 范围：修复换装系统两个 bug 并重构为模块化网格切换

## 1. 背景与问题

玩家角色是模块化 BRB 资产，所有武器/盾牌网格**已烘焙在角色预制体内**，作为骨骼容器的子物体：

| 容器（骨骼子节点） | 内置网格 |
|---|---|
| `R_hand_container`（右手） | axe_A/B/C、Dagger、hammer_A/B、spear、sword_A/B |
| `L_hand_container`（左手） | bow、staff_A/B/C |
| `L_shield_container`（左前臂侧） | Shield_A/B/C/D |

### 问题 #1：换装叠加而非替换
`EquipmentManager.Equip()` 调用 `Instantiate(def.ModelPrefab)` 把外部预制体挂到骨骼上，而内置网格仍全部可见。例如 `axe_a` 的 `ModelPrefab` 是 `Axe_A_Equipped.prefab`，该预制体含一整份重复 `Bip` 骨骼 + 斧头网格 + `WeaponHitbox`。结果：内置斧头 + 外部预制体 = 双重武器 + 重复骨架。

### 问题 #2：换装后预览栏不实时更新
预览相机 cullingMask 只渲染 `Preview` 层（layer 11）。打开背包时 `SetLayerRecursively` 把玩家整棵树挪到 Preview 层，但只在打开时执行。之后换装新 `Instantiate` 的装备实例是 layer 0（Default），不在预览相机里 → 预览不更新。主相机 cullingMask 全开，故游戏视图反而能看到。

### 根因
同一架构错配：用「实例化外部预制体」而非「切换内置模块化网格」。

## 2. 决策

1. 换装机制：**切换内置网格显隐**（禁用同槽位所有网格，启用选中那一个）。
2. 装备范围：**只修现有 4 件**（axe_A、sword_A、shield_A、shield_B）。
3. 打击盒：**右手常驻单一打击盒**（`R_hand_container` 下的常驻 `Hitbox` 子物体）。

## 3. 设计

### 3.1 数据层 — `EquipmentDef.cs`
移除 `ModelPrefab` 与 `BoneName`，新增 `MeshName`（要启用的内置网格子物体名）。保留 `Slot`。

```csharp
[CreateAssetMenu(menuName = "RPG/Equipment")]
public class EquipmentDef : ItemDef
{
    public string Slot;      // "Weapon" | "Shield"
    public string MeshName;  // 内置网格子物体名，如 BRB_weapon_axe_A
}
```

### 3.2 逻辑层 — `EquipmentManager.cs` 重写
- 静态槽位→容器映射：`Weapon → R_hand_container`，`Shield → L_shield_container`。
- `Start()`：隐藏所有容器内全部武器/盾牌网格（初始空手）。
- `Equip(def)`：
  1. 校验 `def.MeshName` 非空、`def.Slot` 有效。
  2. 找到该槽位容器（`FindBone(root, containerName)`）。
  3. 禁用容器内所有子物体的 `MeshRenderer`（含 `Renderer`）。
  4. 启用名为 `def.MeshName` 的子物体的 `MeshRenderer`。
  5. `Current[def.Slot] = def.ItemId`。
  6. `EventBus.Publish(new EquipmentChanged { Slot = def.Slot, Def = def })`。
- `Unequip(slot)`：禁用该容器内所有网格 → `Current.Remove(slot)` → 发事件（`Def = null`）。
- 不再 `Instantiate`/`Destroy` 任何预制体。
- 保留：`AllDefs`、`Current`、`FindDef`、`EquipmentChanged` 事件结构体。
- 移除：`_instances` 字典、`FindBone` 保留（用于查找容器）。

### 3.3 打击盒 — Player 预制体
在 `R_hand_container` 下新增常驻子物体 `Hitbox`：
- 组件：`BoxCollider`（`isTrigger = true` 以便触发 `OnTriggerEnter`，尺寸覆盖挥砍范围）+ `WeaponHitbox` 脚本。
- `WeaponHitbox.Awake` 已将 `HitBox.enabled = false`。
- `MeleeAttack.Hitbox` 用 `GetComponentInChildren<WeaponHitbox>(true)` 从 Player 根找到它 → 任何武器都能打出伤害。
- `MeleeAttack.cs` 不改动。

### 3.4 预览实时更新 — `InventoryPanel.cs`
**由架构切换自动修复，零代码改动。**
预览相机只渲染 Preview 层；`InventoryPanel.Update` 每帧确保玩家整棵树（含所有内置网格）在 Preview 层。换装只是 `MeshRenderer.enabled` 翻转，被影响网格本就在 Preview 层 → 下一帧 `LateUpdate` 的 `_previewCam.Render()` 立即捕获。不再有「新实例化 layer-0 物体不在预览里」问题。

### 3.5 资产与场景整理
- 更新 4 个 `.asset` 的 `MeshName`，清掉已移除字段：
  - `axe_A.asset` → `BRB_weapon_axe_A`
  - `sword_A.asset` → `BRB_weapon_sword_A`
  - `shield_A.asset` → `BRB_Shield_A`
  - `shield_B.asset` → `BRB_Shield_B`
- 删除 `Assets/RPG/Prefabs/Axe_A_Equipped.prefab`（不再被引用，含重复骨骼）。
- Player 预制体加 `Hitbox` 子物体。

## 4. 数据流

```
点击背包物品 → InventoryPanel.OnBackpackItemClicked
  → Model.Remove(item)
  → em.Equip(eqDef)
  → EquipmentManager: 禁用同槽网格 / 启用 MeshName
  → EventBus: EquipmentChanged
  → InventoryPanel.OnEqChanged → Refresh()（右侧装备栏文字更新）
  → 预览相机下一帧 Render() 捕获显隐变化（预览实时更新）
```

## 5. 涉及文件

| 文件 | 改动 |
|---|---|
| `Assets/RPG/Scripts/Data/EquipmentDef.cs` | 移除 ModelPrefab/BoneName，新增 MeshName |
| `Assets/RPG/Scripts/Player/EquipmentManager.cs` | 重写 Equip/Unequip 为网格切换；Start 隐藏全部 |
| `Assets/RPG/Prefabs/Player.prefab` | R_hand_container 下加 Hitbox 子物体 |
| `Assets/RPG/Data/axe_A.asset` | MeshName = BRB_weapon_axe_A |
| `Assets/RPG/Data/sword_A.asset` | MeshName = BRB_weapon_sword_A |
| `Assets/RPG/Data/shield_A.asset` | MeshName = BRB_Shield_A |
| `Assets/RPG/Data/shield_B.asset` | MeshName = BRB_Shield_B |
| `Assets/RPG/Prefabs/Axe_A_Equipped.prefab` | 删除 |
| `Assets/RPG/Scripts/UI/InventoryPanel.cs` | 不改动 |
| `Assets/RPG/Scripts/Player/MeleeAttack.cs` | 不改动 |

## 6. 验收标准

1. 初始进入场景：玩家空手，无任何武器/盾牌网格显示，无重复骨骼。
2. 背包点击 axe_A/sword_A：右手只显示对应那一把武器，其它武器网格隐藏，无叠加。
3. 装备盾牌 shield_A/B：左臂只显示对应盾牌。
4. 同槽位换装：新装备替换旧装备（旧的隐藏，不残留）。
5. 卸下装备（点击装备槽）：对应网格隐藏，回背包。
6. 背包打开状态下换装：左侧预览栏实时反映装备变化。
7. 攻击（鼠标左键）仍能通过常驻 Hitbox 命中 Interactable/NPC。
8. Console 零红色错误。

## 7. 不在范围内

- 不接入其余 ~13 件内置装备。
- 不改主相机 cullingMask（Preview 层仍被主相机渲染，属既有行为）。
- 不改存档系统对接（起始空手）。
