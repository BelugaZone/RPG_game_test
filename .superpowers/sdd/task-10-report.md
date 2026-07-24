# Task 10 报告：存档系统（PlayerPrefs JSON）

## 状态
完成

## 实现摘要
- **文件**:
  - `Assets/RPG/Scripts/Core/SaveSystem.cs` — SaveData DTO + PlayerPrefs JSON 读写（RPG.Core 程序集）
  - `Assets/RPG/Scripts/Player/SaveApplier.cs` — 玩家数据采集/恢复桥接（RPG.Player 程序集）
  - 修改 `Assets/RPG/Scripts/Core/Bootstrap.cs` — Systems 物体自动挂 SaveSystem（SaveApplier 经反射挂接）
  - 修改 `Assets/RPG/Scripts/Player/CameraFollow.cs` — 新增 `SyncYaw(float yaw)` 供存档恢复调用
- **架构决策**: 采用方案 (a) + 反射兜底。
  - `SaveData` / `SaveSystem` 放 `RPG.Core`（纯数据 + PlayerPrefs IO，不依赖 Player）。
  - `SaveApplier` 放 `RPG.Player`（命名空间 `RPG.Player`），负责 `PlayerController` / `EquipmentManager` / `GameState` 的数据捕获与恢复。
  - `Bootstrap.Init` 用 `Type.GetType("RPG.Player.SaveApplier, RPG.Player")` 反射调用 `SaveApplier.CreateOnSystems()`，避免 Core ↔ Player 程序集成环。
- **API**:
  - `SaveSystem.Instance.HasSave()` / `Load()` / `Write(SaveData)` / `Clear()`
  - `SaveApplier.Instance.Save(string scene)` / `Apply(SaveData d)`
  - `OnApplicationQuit` 自动保存当前场景名（`SaveApplier` 捕获数据，`SaveSystem` 补场景名并写盘）。
- **Dictionary 序列化调整**: 按需求将 `equipped: Dictionary<string,string>` 改为两个平行数组 `equipSlots[]` / `equipIds[]`，`Apply` 时按 ItemId 反查 `AllDefs` 并 `Equip`。
- **相机同步**: 恢复位置后同步 `CameraFollow.yaw`，避免视角瞬间甩头。

## 测试结果
- refresh_unity 编译：**0 Error**
- Play 3 秒：**0 Error**
- 存档/读档链路：**冒烟测试 PASS**（临时脚本 `_SaveLoadSmokeTest` 验证：Teleport → Save → 移走 → Load → Apply → 位置/朝向/HP 完全恢复，dist=0）；测试脚本已删除。
- OnApplicationQuit 自动写入：编辑器停止 Play 时触发，PlayerPrefs 已真实写入（`HasSave=True` 在二次 Play 验证通过）。
- 场景已保存。

## Concerns
- **主菜单"继续游戏"接入待 Task 12**：`MainMenuPanel` 尚不存在，本次仅提供 `SaveSystem.Load()` / `SaveApplier.Apply(d)` API；按钮接线需 Task 12 完成。
- **跨场景恢复未验证**：`SceneLoader.LoadScene` 当前为占位版（直接 `SceneManager.LoadScene`），Task 11 换完整版后需在场景加载完成回调中调用 `SaveApplier.Apply`。
- **装备恢复依赖 AllDefs**：若 `EquipmentManager.AllDefs` 未包含存档中的 ItemId，该装备会被跳过（仅警告，不报错）。
- **PlayerPrefs 无加密/版本号**：当前为明文 JSON，后续如需防篡改或存档版本迁移需额外设计。
