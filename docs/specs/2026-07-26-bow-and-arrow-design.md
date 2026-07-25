# Bow and Arrow Mechanic Design (2026-07-26)

## 1. 装备互斥逻辑 (Equipment Exclusivity)
- **数据结构**: 在 `EquipmentDef` ScriptableObject 中新增字段 `public bool IsTwoHanded;`。
- **管理逻辑**: 修改 `EquipmentManager.Equip()` 方法。
  - **装备弓箭（双手）时**: 检查 `Shield` 槽位，若有装备则调用 `Unequip("Shield")`，将其自动退回背包。
  - **装备盾牌时**: 检查当前 `Weapon` 是否为 `IsTwoHanded`，若是则调用 `Unequip("Weapon")` 退回弓箭。
- **UI同步**: 依赖现有的事件分发机制，当装备被自动卸下时，自动更新 Inventory UI，无需改动拖拽逻辑。

## 2. 输入与动画状态控制 (Input & Animation State)
- **输入映射**: 在 `InputRouter`（或现有的输入类）中，支持“长按”检测（如长按鼠标左键/右键蓄力，松开发射）。
- **移动与动画融合 (Upper-body Masking)**:
  - 角色在**蓄力时保持正常移动速度，不减速**。
  - **Animator 设置**: 为了让蓄力拉弓动作与下半身的移动（走/跑）动画兼容，需要设置一个 **上半身动画层 (Upper Body Layer)** 和相应的 Avatar Mask。
  - 这样当下半身在播放混合树 (Locomotion) 时，上半身可以独立播放 `Draw_Bow` (拉弓蓄力) 和 `Release_Bow` (射击) 动画。

## 3. 箭矢与战斗 (Arrow & Combat)
- **弹药管理**: 箭矢为无限使用，不消耗背包物品。
- **箭矢实体 (`ArrowProjectile.cs`)**:
  - 挂载在箭矢预制体上，包含 `Rigidbody`（用于触发器检测或飞行）和 `Collider`（勾选 IsTrigger）。
  - 发射后，沿准星或角色正前方直线（或极小下坠）飞行。
  - **命中检测**: 触发 `OnTriggerEnter` 时，判断目标是否为 `Enemy` 标签或是否拥有 `Health` 相关组件。
  - 若命中敌人，调用其受击/扣血接口，并在碰撞点生成击中特效 (Hit VFX)，随后销毁箭矢自身。
