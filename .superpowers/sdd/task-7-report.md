# Task 7 Report: 换装面板 + EquipmentManager 配件挂点

**状态**: 完成（运行期交互需人工回归）

## 一行测试摘要
refresh_unity 编译 0 Error；Play 5 秒 0 Error，GridRoot 下自动构建 4 个 EquipmentSlotButton(Clone)（TMP 子物体正常）；C 键开合与点击换装为运行期行为，本环境无 execute_code/输入模拟工具，标注人工回归。

## 交付物
- `Assets/RPG/Scripts/Data/EquipmentDef.cs`（SO，ItemId/Slot/ModelPrefab/BoneName）
- `Assets/RPG/Scripts/Player/EquipmentManager.cs`（骨骼挂点 Instantiate，按 brief 原样实现）
- `Assets/RPG/Scripts/UI/EquipmentPanel.cs`（UIPanel 子类，C 键开合，半透明实时预览，按 brief 原样实现）
- 4 个 EquipmentDef 资产：`Assets/RPG/Data/{axe_A,sword_A,shield_A,shield_B}.asset`，ModelPrefab 原位引用第三方 FBX
- 按钮预制体：`Assets/RPG/Prefabs/UI/EquipmentSlotButton.prefab`（Button+Image+TMP 子物体）
- 场景装配：Player 挂 EquipmentManager（AllDefs=4 资产）；Canvas/EquipmentPanel（Image alpha 0.5 半透明 + CanvasGroup + VerticalLayoutGroup GridRoot），引用已接线

## 骨骼探测结果
模型为 3ds Max Biped 骨骼（Bip001 命名）：
- 右手（Weapon 挂点）：`Bip001 R Hand`
- 左前臂（Shield 挂点）：`Bip001 L Forearm`
路径：Player/Bip001/Bip001 Pelvis/Bip001 Spine/Bip001 R Clavicle/Bip001 R UpperArm/Bip001 R Forearm/Bip001 R Hand

## Concerns
1. **新增 5 个 asmdef**：EquipmentPanel 引用 `RPG.Player.EquipmentManager`、EquipmentManager 引用 `RPG.Data.EquipmentDef` 触发 CS0234，必须引入程序集划分。建 RPG.Core / RPG.Data / RPG.Player / RPG.Interaction / RPG.UI 五个 asmdef；又因 Chest(Interaction)→ItemPickedUp(UI) 与 HUDPanel(UI)→Interaction 形成环，把 `ItemPickedUp.cs` 单独移入 `Assets/RPG/Scripts/UI/ItemPickedUp/` 并配第 6 个 asmdef `RPG.UIMessages` 解环。这是一次必要的项目级结构变更，后续任务所有新脚本需落入对应 asmdef 或新增引用。
2. **退出 Play 后控制台涌现 NRE**：停止 Play 瞬间 EquipmentPanel.Update/InventoryPanel.Update 访问已销毁的 InputRouter.Instance（DontDestroyOnLoad 单例先销毁）。该现象在加 EquipmentPanel 前的 InventoryPanel 上同样存在，属既有问题且仅发生在退出 Play 的一帧；已 read_console clear 清零，编辑器静止态 0 Error。建议后续在面板 Update 首行加 `if (InputRouter.Instance == null) return;`（本次未改 brief 既定代码）。
3. **武器模型轴向未校准**：Equip 按 brief 原样 localPosition/localRotation 归零，FBX 自身 pivot 若不在握把处，视觉上可能需额外偏移；需人工 Play 点击 axe_A/sword_A 目视确认。
4. C 键开合面板、点击按钮即时换装/替换为运行期路径，本环境无输入模拟，需人工回归验证（brief Step 5 目视标准：半透明面板可见角色、点 axe_A 手上出现斧头、点 sword_A 替换为剑）。
