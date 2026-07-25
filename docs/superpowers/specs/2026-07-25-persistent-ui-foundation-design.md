# 跨场景持久化 UI 系统（地基）— 设计规格

- 日期: 2026-07-25
- 分支: feat/combat-enemy-demo
- 子项目: 1（地基）——先于"药水+宝箱"功能子项目
- 关联: 修复 UI 与 Main 场景绑死的架构缺陷，使所有场景（Main/Forest/MainMenu）共享同一份持久 UI

## 1. 目标

当前全部 Screen-Space UI（UIManager/InventoryModel/各玩法面板/EventSystem/Canvas）是 Main 场景的局部对象。进入 Forest 后 B/C/Esc/F 对话/开箱全部失效，背包内容随 Main 销毁而丢失。本子项目把 UI 抽成 Bootstrap 实例化、`DontDestroyOnLoad` 的持久预制体，所有场景共享，为后续"药水效果+宝箱浏览面板"（子项目 2）等任意场景功能打地基。

## 2. 现状摘要

- [Bootstrap.cs](Assets/RPG/Scripts/Core/Bootstrap.cs) 用 `RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` + `DontDestroyOnLoad` 创建持久 Core 系统（GameState/InputRouter/SaveSystem/SceneLoader），反射挂 SaveApplier。UI 未被 Bootstrap 化。
- Main 场景拥有：`Canvas`（ScreenSpaceOverlay）及其全部子物体——`UIManager`（GameObject 206054005，**同时挂 InventoryModel**，含 AllItemDefs 注册表+StartingItems）、`Tooltip`、`PauseMenuPanel`、`InventoryPanel`、`HUD`、`EquipmentPanel`、`DragGhost`、`DialoguePanel`、`SaveSlotPanel`、`ConfirmDialog`、`LoadingPanel`、`EventSystem`。
- Forest 场景只有：`Canvas`（仅含 LoadingPanel 子物体）、`EventSystem`、`Main Camera`、`SpawnPoint`、`Teleporter`、`Ground`、`Ambience`、`Directional Light`。**无 UIManager/InventoryModel/任何玩法面板**。
- [InventoryModel](Assets/RPG/Scripts/UI/InventoryModel.cs) 无单例守卫，挂在场景对象上，场景切换即销毁。
- [InventoryPanel.SetupPreview](Assets/RPG/Scripts/UI/InventoryPanel.cs) 在 `Start` 绑 `PlayerController.Instance`，持久化后在玩家存在前会失败。
- [SceneLoader.LoadRoutine](Assets/RPG/Scripts/Core/SceneLoader.cs) 加载前 push Loading 上下文；`UIManager.CloseAllPanels()` 已存在但未在场景切换前调用。
- [PauseMenuTrigger](Assets/RPG/Scripts/UI/PauseMenuTrigger.cs) 在场景里，引用 PausePanel。
- 场景层（NPC/SavePoint/Chest）与面板通过 EventBus 通信（DialogueRequested/SavePointTriggered/InteractHintChanged/HealthChanged/ItemPickedUp），无场景内直接引用。

## 3. 方案选型

**选定：Bootstrap 实例化的持久 UISystem 预制体 + DontDestroyOnLoad。**

- 优点: 与现有 Bootstrap 模式一致；UI 跨场景唯一；背包/注册表天然保留；事件驱动解耦使迁移零改动。
- 否决方案 A（每个场景复制一份 UI）: 重复、漂移、InventoryModel 单例冲突、背包跨场景丢失。
- 否决方案 B（UI 作为附加场景 additively 加载）: 编排更复杂，Bootstrap 预制体更简单且与既有 Core 持久化模式统一。

## 4. 详细设计

### 4.1 架构总览

| 层 | 内容 | 生命周期 |
|---|---|---|
| 持久层（Bootstrap 创建，DontDestroyOnLoad） | UIManager、InventoryModel、Canvas(ScreenSpaceOverlay)、EventSystem、全部玩法面板（HUD/InventoryPanel/EquipmentPanel/PauseMenuPanel/DialoguePanel/SaveSlotPanel/ConfirmDialog/Tooltip/DragGhost/LoadingPanel） | 跨场景唯一 |
| 场景层（每场景自带） | Player、Chest、Door、Teleporter、NPC、SavePoint、SpawnPoint、地形、灯光、Main Camera、世界空间 Canvas（EnemyHealthBar）、MainMenu 的 Canvas+MainMenuPanel | 随场景加载/销毁 |

Bootstrap 扩展：

```csharp
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
static void Init()
{
    if (GameState.Instance == null)   // 首次：建 Core 系统 + UI 预制体
    {
        var sys = new GameObject("Systems");
        sys.AddComponent<GameState>(); sys.AddComponent<InputRouter>();
        sys.AddComponent<SaveSystem>(); sys.AddComponent<SceneLoader>();
        // 反射挂 SaveApplier（既有逻辑不动）
        var t = System.Type.GetType("RPG.Player.SaveApplier, RPG.Player");
        if (t != null) { var m = t.GetMethod("CreateOnSystems", ...); m?.Invoke(null, null); }
        else Debug.LogWarning("[Bootstrap] 反射找不到 RPG.Player.SaveApplier，存档恢复功能将不可用。");

        // 新增：实例化持久 UI 预制体
        var uiPrefab = UnityEngine.Resources.Load<GameObject>("UISystem");
        if (uiPrefab != null)
        {
            var ui = UnityEngine.Object.Instantiate(uiPrefab);
            ui.name = "UISystem";
            UnityEngine.Object.DontDestroyOnLoad(ui);
        }
        else Debug.LogWarning("[Bootstrap] UISystem 预制体缺失，UI 将不可用。");
    }
}
```

- 复用 `GameState.Instance == null` 作"首次创建"判据（GameState 持久，跨场景不重建）。UI 预制体随之只创建一次。
- 预制体路径 `Assets/Resources/UISystem.prefab`，`Resources.Load("UISystem")`。
- 事件驱动解耦：场景层 NPC/SavePoint/Chest 与持久层面板经 EventBus 通信，无场景内直接引用。`ChestPanel.Instance`（子项目 2）等单例在持久层，任意场景可调。

### 4.2 InventoryModel 持久化 + 单例守卫

```csharp
public class InventoryModel : MonoBehaviour
{
    public static InventoryModel Instance { get; private set; }
    // 字段不变：StartingItems / Items / AllItemDefs
    void Start()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        EventBus.Subscribe<ItemPickedUp>(OnPick);
        // StartingItems 注入逻辑不变（Start 仅在持久层跑一次）
        ...
    }
    void OnDestroy() { if (Instance == this) Instance = null; EventBus.Unsubscribe<ItemPickedUp>(OnPick); }
    // FindById / Add / Remove 不变
}
```

- `AllItemDefs` 随预制体配置一次，跨场景可用 → 任意场景的 Chest/ChestPanel 可解析。
- 背包 `Items` 跨场景保留。
- `Instance` 在 `Start` 设置（非 Awake）；其它脚本须在 Start 之后访问。InventoryPanel 在 `Start` 建，OK；如遇 Awake 期访问需调整（实现时核对）。

### 4.3 InventoryPanel 预览相机懒重绑

`SetupPreview` 拆为 `TryBindPreview`，在 `LateUpdate` 懒绑当前场景 Player：

```csharp
void LateUpdate()
{
    if (IsOpen)
    {
        if (_playerModel == null) TryBindPreview();          // 懒绑
        if (_previewCam != null && _playerModel != null) { /* 既有渲染 */ }
    }
}
void TryBindPreview()
{
    var pc = PlayerController.Instance;
    if (pc == null) return;
    _playerModel = pc.transform;
    // 解析 Preview Layer / 建 RT / 建预览相机（既有 SetupPreview 主体拆出）
    ...
    _restoreLayer = pc.gameObject.layer;
}
```

- 跨场景玩家切换时 `_playerModel` 因场景卸载变为 null（Unity 销毁后 `== null` 为真），`LateUpdate` 自动触发重绑。
- `TeardownPreview` 在 `OnDestroy` 清理（既有逻辑）。
- `SetupPreview` 在 `Start` 的调用改为不主动绑定（仅置 `_built` 标志或留空），实际绑定延迟到 `LateUpdate`。

### 4.4 EventSystem 唯一性

持久预制体含一个 EventSystem。清除 Main/Forest/MainMenu 场景里各自的 EventSystem。Bootstrap 不再额外创建 EventSystem（预制体自带）。

### 4.5 场景切换前面板栈排空

[SceneLoader.LoadRoutine](Assets/RPG/Scripts/Core/SceneLoader.cs) 开头新增 `UIManager.Instance?.CloseAllPanels()`：

```csharp
IEnumerator LoadRoutine(string scene, string spawnPoint)
{
    UIManager.Instance?.CloseAllPanels();                      // 新增
    if (InputRouter.Instance != null) InputRouter.Instance.PushContext(InputContext.Loading);
    ... // 既有逻辑
}
```

排空残留打开面板与 UI 上下文，避免跨场景悬空。

### 4.6 PauseMenuTrigger 归属

[PauseMenuTrigger](Assets/RPG/Scripts/UI/PauseMenuTrigger.cs) 迁入持久预制体（挂在 UIManager 或独立 GameObject），`PausePanel` 引用变为预制体内部。`Update` 监听 `EscapePressed` 不变——持久层在任意场景都收得到。

### 4.7 其它面板（仅迁移归属，逻辑不动）

HUD/EquipmentPanel/DialoguePanel/SaveSlotPanel/ConfirmDialog/Tooltip/DragGhost/LoadingPanel 全部迁入持久预制体，内部引用不变，经 EventBus 与场景层通信，迁移零逻辑改动。

## 5. 预制体组装与场景清理

### 5.1 组装 `Assets/Resources/UISystem.prefab`

从 Main 场景剪切以下对象到新预制体 `Assets/Resources/UISystem.prefab`，根节点命名 `UISystem`：
- `Canvas`（ScreenSpaceOverlay + CanvasScaler + GraphicRaycaster）
- 其下全部子物体：`UIManager`(含 InventoryModel)、`Tooltip`、`PauseMenuPanel`、`InventoryPanel`、`HUD`、`EquipmentPanel`、`DragGhost`、`DialoguePanel`、`SaveSlotPanel`、`ConfirmDialog`、`LoadingPanel`
- `EventSystem`

保留所有内部引用（面板间、面板→InventoryModel、PauseMenuTrigger→PausePanel）。`DontDestroyOnLoad` 由 Bootstrap 调，不写脚本。

### 5.2 Main 场景清理

移除迁出对象后保留：Player（含 PlayerController/PlayerHealth/EquipmentManager/PlayerAnimatorDriver/InteractionDetector/MeleeAttack/WeaponHitbox）、Chest、Door、Teleporter、SavePoint、SpawnPoint、Ground、Directional Light、Main Camera(CameraFollow)、InteractZone、Hitbox、世界空间 Canvas（若有）。**不保留** Main 的 Canvas/EventSystem/玩法面板。

### 5.3 Forest 场景清理

移除 `Canvas`（LoadingPanel 已在持久预制体）与 `EventSystem`。保留 `Main Camera`（CameraFollow 运行时兜底解析 Player，已验证）、SpawnPoint、Teleporter、Ground、Ambience、Directional Light。清理后 Forest 进入时持久 UI 自动存在，B/C/Esc/对话/开箱全部可用。

### 5.4 MainMenu 场景

保留自己的 `Canvas`+`MainMenuPanel`（标题专用）。移除自己的 `EventSystem`（共享持久 EventSystem）。Bootstrap 在 MainMenu 也创建持久 `UISystem`（玩法面板默认 `SetClosedImmediate` 隐藏，不干扰标题）。

## 6. 验收标准

1. **任意场景 UI 可用**：进入 Forest 后，B 开背包、C 开换装、Esc 开暂停菜单、F 近 NPC 开对话——全部响应（当前 Forest 全部失效）。
2. **跨场景背包保留**：Main 捡物品 → 传送至 Forest → 背包内容仍在。
3. **跨场景面板无残留**：Main 开着背包时传送 → 到 Forest 背包已关闭、无悬空 UI 上下文。
4. **预览相机跨场景重绑**：Main 开背包（预览正常）→ 传送 Forest → 开背包 → 预览绑定 Forest 的 Player（不报 NRE、不黑屏）。
5. **MainMenu 不受干扰**：标题正常显示，持久玩法面板隐藏不重叠；点"继续游戏"进 Main 后 UI 正常。
6. **EventSystem 唯一**：Console 无 "Multiple EventSystem" 警告。
7. **Console 0 红色**：跨场景传送往返无 NRE/红色错误。
8. **存档/读档回归**：保存→回 MainMenu→继续游戏 → 位置/HP/背包恢复（SaveApplier 链路不受影响）。

## 7. 范围限定（YAGNI）

- 不做 UI 预制体运行时热重载；一次性 Bootstrap 创建。
- 不改 SaveSystem 存储格式。
- 不改各面板视觉/交互逻辑（纯迁移 + 懒重绑）。
- 不重构 Player 预制体。
- 不引入新 UI 框架（仍用现有 UIManager 栈 + EventBus）。
- EnemyHealthBar（世界空间）继续随场景，不迁入持久层。
- 药水效果/宝箱浏览面板属子项目 2，本 spec 不含。

## 8. 影响面（改动清单）

| 文件/对象 | 改动 |
|---|---|
| `Core/Bootstrap.cs` | 加 `Resources.Load("UISystem")` 实例化 + `DontDestroyOnLoad` |
| `UI/InventoryModel.cs` | 加 `Instance` 单例守卫 |
| `UI/InventoryPanel.cs` | `SetupPreview` 拆 `TryBindPreview`，`LateUpdate` 懒重绑 |
| `Core/SceneLoader.cs` | `LoadRoutine` 开头 `CloseAllPanels()` |
| `Resources/UISystem.prefab` | 新增（从 Main 剪切组装） |
| `Scenes/Main.unity` | 移除 Canvas/EventSystem/玩法面板（已进预制体） |
| `Scenes/Forest.unity` | 移除 Canvas/EventSystem |
| `Scenes/MainMenu.unity` | 移除 EventSystem（保留 Canvas+MainMenuPanel） |
| `UI/PauseMenuTrigger.cs` | 迁入预制体（挂点调整，逻辑不动） |

## 9. 后续

本子项目验收后，进入子项目 2：药水效果（ConsumableDef/PlayerHealth.Heal/右键使用）+ 宝箱浏览面板（ChestPanel/ChestSlot/Chest.ItemIds[]），建于持久 UI 之上，支持任意场景放宝箱。原 spec `2026-07-25-potion-chest-design.md` 作为子项目 2 保留。
